package main

import (
	"bytes"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"path/filepath"
	"testing"
)

func newTestHandler(t *testing.T) (http.Handler, string) {
	t.Helper()
	path := filepath.Join(t.TempDir(), "issues.json")
	store, err := NewJSONStore(path)
	if err != nil {
		t.Fatal(err)
	}
	return NewHandler(store), path
}

func performJSON(t *testing.T, handler http.Handler, method, path string, body any) *httptest.ResponseRecorder {
	t.Helper()
	var payload bytes.Buffer
	if body != nil {
		if err := json.NewEncoder(&payload).Encode(body); err != nil {
			t.Fatal(err)
		}
	}
	request := httptest.NewRequest(method, path, &payload)
	request.Header.Set("Content-Type", "application/json")
	response := httptest.NewRecorder()
	handler.ServeHTTP(response, request)
	return response
}

func TestIssueLifecycleAndPersistence(t *testing.T) {
	handler, path := newTestHandler(t)
	created := performJSON(t, handler, http.MethodPost, "/api/issues", CreateIssueRequest{
		Title: "入口墙面破损", Priority: "high", Position: Position{X: .42, Y: .03, Z: 1.26},
	})
	if created.Code != http.StatusCreated {
		t.Fatalf("create status = %d, body = %s", created.Code, created.Body.String())
	}
	var issue Issue
	if err := json.Unmarshal(created.Body.Bytes(), &issue); err != nil {
		t.Fatal(err)
	}
	if issue.ID == "" || issue.Status != "open" {
		t.Fatalf("unexpected issue: %+v", issue)
	}
	updated := performJSON(t, handler, http.MethodPatch, "/api/issues/"+issue.ID+"/status", UpdateStatusRequest{Status: "resolved"})
	if updated.Code != http.StatusOK {
		t.Fatalf("update status = %d, body = %s", updated.Code, updated.Body.String())
	}
	reloaded, err := NewJSONStore(path)
	if err != nil {
		t.Fatal(err)
	}
	items := reloaded.List()
	if len(items) != 1 || items[0].Status != "resolved" {
		t.Fatalf("persistence failed: %+v", items)
	}
}

func TestValidationAndCORS(t *testing.T) {
	handler, _ := newTestHandler(t)
	tests := []struct {
		name string
		body CreateIssueRequest
	}{
		{"empty title", CreateIssueRequest{Priority: "low"}},
		{"invalid priority", CreateIssueRequest{Title: "x", Priority: "urgent"}},
	}
	for _, test := range tests {
		t.Run(test.name, func(t *testing.T) {
			response := performJSON(t, handler, http.MethodPost, "/api/issues", test.body)
			if response.Code != http.StatusBadRequest {
				t.Fatalf("status = %d", response.Code)
			}
		})
	}
	request := httptest.NewRequest(http.MethodOptions, "/api/issues", nil)
	response := httptest.NewRecorder()
	handler.ServeHTTP(response, request)
	if response.Code != http.StatusNoContent || response.Header().Get("Access-Control-Allow-Origin") == "" {
		t.Fatalf("CORS preflight failed: %d, %v", response.Code, response.Header())
	}
}
