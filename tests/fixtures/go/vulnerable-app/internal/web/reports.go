// Package web serves reports.
package web

import (
	"net/http"
	"os"
	"os/exec"
	"path/filepath"
)

func Print(w http.ResponseWriter, r *http.Request) {
	out, err := exec.CommandContext(r.Context(), "sh", "-c", "print-report "+r.FormValue("name")).Output()
	if err != nil {
		http.Error(w, "not printed", http.StatusInternalServerError)
		return
	}
	_, _ = w.Write(out)
}

func PrintSafely(w http.ResponseWriter, r *http.Request) {
	if err := exec.CommandContext(r.Context(), "print-report", "--", r.FormValue("name")).Run(); err != nil {
		http.Error(w, "not printed", http.StatusInternalServerError)
	}
}

func Download(w http.ResponseWriter, r *http.Request) {
	data, err := os.ReadFile(filepath.Join("reports", r.URL.Query().Get("file")))
	if err != nil {
		http.NotFound(w, r)
		return
	}
	_, _ = w.Write(data)
}

func Back(w http.ResponseWriter, r *http.Request) {
	http.Redirect(w, r, r.FormValue("next"), http.StatusFound)
}

func Home(w http.ResponseWriter, r *http.Request) {
	http.Redirect(w, r, "/home", http.StatusFound)
}
