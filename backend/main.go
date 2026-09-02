package main

import (
	"log"
	"net/http"
	"os"
)

func main() {
	address := envOrDefault("ADDR", ":8080")
	dataFile := envOrDefault("DATA_FILE", "./data/issues.json")
	store, err := NewJSONStore(dataFile)
	if err != nil {
		log.Fatalf("initialize store: %v", err)
	}
	server := &http.Server{Addr: address, Handler: NewHandler(store)}
	log.Printf("inspection API listening on %s (data: %s)", address, dataFile)
	if err := server.ListenAndServe(); err != nil && err != http.ErrServerClosed {
		log.Fatal(err)
	}
}

func envOrDefault(name, fallback string) string {
	if value := os.Getenv(name); value != "" {
		return value
	}
	return fallback
}
