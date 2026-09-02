package main

import (
	"encoding/json"
	"errors"
	"fmt"
	"os"
	"path/filepath"
	"sort"
	"sync"
)

var errIssueNotFound = errors.New("issue not found")

type JSONStore struct {
	mu     sync.RWMutex
	path   string
	issues []Issue
}

func NewJSONStore(path string) (*JSONStore, error) {
	store := &JSONStore{path: path, issues: []Issue{}}
	if err := store.load(); err != nil {
		return nil, err
	}
	return store, nil
}

func (s *JSONStore) load() error {
	data, err := os.ReadFile(s.path)
	if errors.Is(err, os.ErrNotExist) {
		return nil
	}
	if err != nil {
		return fmt.Errorf("read data file: %w", err)
	}
	if len(data) == 0 {
		return nil
	}
	if err := json.Unmarshal(data, &s.issues); err != nil {
		return fmt.Errorf("decode data file: %w", err)
	}
	return nil
}

func (s *JSONStore) List() []Issue {
	s.mu.RLock()
	defer s.mu.RUnlock()
	items := append([]Issue(nil), s.issues...)
	sort.Slice(items, func(i, j int) bool {
		return items[i].CreatedAt.After(items[j].CreatedAt)
	})
	return items
}

func (s *JSONStore) Create(issue Issue) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.issues = append(s.issues, issue)
	if err := s.persistLocked(); err != nil {
		s.issues = s.issues[:len(s.issues)-1]
		return err
	}
	return nil
}

func (s *JSONStore) UpdateStatus(id, status string) (Issue, error) {
	s.mu.Lock()
	defer s.mu.Unlock()
	for i := range s.issues {
		if s.issues[i].ID != id {
			continue
		}
		original := s.issues[i]
		s.issues[i].Status = status
		s.issues[i].UpdatedAt = nowUTC()
		if err := s.persistLocked(); err != nil {
			s.issues[i] = original
			return Issue{}, err
		}
		return s.issues[i], nil
	}
	return Issue{}, errIssueNotFound
}

func (s *JSONStore) persistLocked() error {
	if err := os.MkdirAll(filepath.Dir(s.path), 0o755); err != nil {
		return fmt.Errorf("create data directory: %w", err)
	}
	data, err := json.MarshalIndent(s.issues, "", "  ")
	if err != nil {
		return fmt.Errorf("encode issues: %w", err)
	}
	temporary, err := os.CreateTemp(filepath.Dir(s.path), "issues-*.tmp")
	if err != nil {
		return fmt.Errorf("create temporary data file: %w", err)
	}
	temporaryPath := temporary.Name()
	defer os.Remove(temporaryPath)
	if _, err := temporary.Write(data); err != nil {
		temporary.Close()
		return fmt.Errorf("write temporary data file: %w", err)
	}
	if err := temporary.Sync(); err != nil {
		temporary.Close()
		return fmt.Errorf("sync temporary data file: %w", err)
	}
	if err := temporary.Close(); err != nil {
		return fmt.Errorf("close temporary data file: %w", err)
	}
	if err := os.Rename(temporaryPath, s.path); err != nil {
		return fmt.Errorf("replace data file: %w", err)
	}
	return nil
}
