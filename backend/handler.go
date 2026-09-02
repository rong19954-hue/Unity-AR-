package main

import (
	"crypto/rand"
	"encoding/hex"
	"encoding/json"
	"errors"
	"log"
	"net/http"
	"strings"
	"time"
)

type API struct {
	store *JSONStore
}

type errorResponse struct {
	Error string `json:"error"`
}

func NewHandler(store *JSONStore) http.Handler {
	api := &API{store: store}
	mux := http.NewServeMux()
	mux.HandleFunc("GET /health", api.health)
	mux.HandleFunc("GET /api/issues", api.listIssues)
	mux.HandleFunc("POST /api/issues", api.createIssue)
	mux.HandleFunc("PATCH /api/issues/{id}/status", api.updateIssueStatus)
	return withCORS(withLogging(mux))
}

func (a *API) health(w http.ResponseWriter, _ *http.Request) {
	writeJSON(w, http.StatusOK, map[string]string{"status": "ok"})
}

func (a *API) listIssues(w http.ResponseWriter, _ *http.Request) {
	writeJSON(w, http.StatusOK, map[string][]Issue{"items": a.store.List()})
}

func (a *API) createIssue(w http.ResponseWriter, r *http.Request) {
	var request CreateIssueRequest
	if err := decodeJSON(r, &request); err != nil {
		writeError(w, http.StatusBadRequest, "invalid JSON body")
		return
	}
	request.Title = strings.TrimSpace(request.Title)
	if request.Title == "" {
		writeError(w, http.StatusBadRequest, "title is required")
		return
	}
	if !validPriority(request.Priority) {
		writeError(w, http.StatusBadRequest, "priority must be one of: low, medium, high")
		return
	}
	timestamp := nowUTC()
	issue := Issue{
		ID: newID(), Title: request.Title, Description: strings.TrimSpace(request.Description),
		Priority: request.Priority, Status: "open", Position: request.Position,
		CreatedAt: timestamp, UpdatedAt: timestamp,
	}
	if err := a.store.Create(issue); err != nil {
		log.Printf("persist issue: %v", err)
		writeError(w, http.StatusInternalServerError, "failed to save issue")
		return
	}
	writeJSON(w, http.StatusCreated, issue)
}

func (a *API) updateIssueStatus(w http.ResponseWriter, r *http.Request) {
	id := strings.TrimSpace(r.PathValue("id"))
	if id == "" {
		writeError(w, http.StatusBadRequest, "issue id is required")
		return
	}
	var request UpdateStatusRequest
	if err := decodeJSON(r, &request); err != nil {
		writeError(w, http.StatusBadRequest, "invalid JSON body")
		return
	}
	if !validStatus(request.Status) {
		writeError(w, http.StatusBadRequest, "status must be one of: open, in_progress, resolved")
		return
	}
	issue, err := a.store.UpdateStatus(id, request.Status)
	if errors.Is(err, errIssueNotFound) {
		writeError(w, http.StatusNotFound, "issue not found")
		return
	}
	if err != nil {
		log.Printf("update issue: %v", err)
		writeError(w, http.StatusInternalServerError, "failed to update issue")
		return
	}
	writeJSON(w, http.StatusOK, issue)
}

func decodeJSON(r *http.Request, destination any) error {
	decoder := json.NewDecoder(http.MaxBytesReader(nil, r.Body, 1<<20))
	decoder.DisallowUnknownFields()
	return decoder.Decode(destination)
}

func writeJSON(w http.ResponseWriter, status int, value any) {
	w.Header().Set("Content-Type", "application/json; charset=utf-8")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(value)
}

func writeError(w http.ResponseWriter, status int, message string) {
	writeJSON(w, status, errorResponse{Error: message})
}

func withCORS(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Access-Control-Allow-Origin", "*")
		w.Header().Set("Access-Control-Allow-Headers", "Content-Type")
		w.Header().Set("Access-Control-Allow-Methods", "GET, POST, PATCH, OPTIONS")
		if r.Method == http.MethodOptions {
			w.WriteHeader(http.StatusNoContent)
			return
		}
		next.ServeHTTP(w, r)
	})
}

func withLogging(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		started := time.Now()
		next.ServeHTTP(w, r)
		log.Printf("%s %s %s", r.Method, r.URL.Path, time.Since(started).Round(time.Millisecond))
	})
}

func newID() string {
	bytes := make([]byte, 12)
	if _, err := rand.Read(bytes); err != nil {
		return time.Now().UTC().Format("20060102150405.000000000")
	}
	return hex.EncodeToString(bytes)
}

func nowUTC() time.Time {
	return time.Now().UTC().Truncate(time.Millisecond)
}
