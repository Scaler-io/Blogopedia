package main

import (
	"log"
	"net"
	"net/http"
	"net/http/httputil"
	"net/url"
	"os"
	"os/exec"
	"os/signal"
	"strings"
	"syscall"
	"time"
)

const (
	publicListen  = "0.0.0.0:3550"
	backendListen = "127.0.0.1:3551"
	mailtrapBin   = "/usr/local/bin/mailtrap-local"
)

func main() {
	args := rewriteHTTPListen(os.Args[1:], backendListen)
	cmd := exec.Command(mailtrapBin, args...)
	cmd.Stdout = os.Stdout
	cmd.Stderr = os.Stderr
	if err := cmd.Start(); err != nil {
		log.Fatalf("start mailtrap-local: %v", err)
	}

	done := make(chan error, 1)
	go func() { done <- cmd.Wait() }()

	if err := waitForBackend(backendListen, 20*time.Second); err != nil {
		_ = cmd.Process.Kill()
		log.Fatalf("mailtrap-local did not listen on %s: %v", backendListen, err)
	}

	target, err := url.Parse("http://" + backendListen)
	if err != nil {
		_ = cmd.Process.Kill()
		log.Fatalf("backend url: %v", err)
	}

	proxy := httputil.NewSingleHostReverseProxy(target)
	originalDirector := proxy.Director
	proxy.Director = func(req *http.Request) {
		originalDirector(req)
		// Mailtrap Local rejects Origin: null. Chrome sends that value for
		// image requests from the sandboxed HTML preview iframe.
		if dropOpaquePreviewOrigin(req) {
			req.Header.Del("Origin")
		}
	}

	server := &http.Server{
		Addr:              publicListen,
		Handler:           proxy,
		ReadHeaderTimeout: 10 * time.Second,
	}

	go func() {
		log.Printf("mailtrap preview proxy listening on %s", publicListen)
		if err := server.ListenAndServe(); err != nil && err != http.ErrServerClosed {
			log.Printf("preview proxy: %v", err)
			_ = cmd.Process.Kill()
		}
	}()

	signals := make(chan os.Signal, 1)
	signal.Notify(signals, syscall.SIGINT, syscall.SIGTERM)

	select {
	case err := <-done:
		_ = server.Close()
		if err != nil {
			log.Fatalf("mailtrap-local exited: %v", err)
		}
	case sig := <-signals:
		_ = server.Close()
		_ = cmd.Process.Signal(sig)
		select {
		case <-done:
		case <-time.After(5 * time.Second):
			_ = cmd.Process.Kill()
			<-done
		}
	}
}

func rewriteHTTPListen(args []string, listen string) []string {
	rewritten := make([]string, 0, len(args)+2)
	replaced := false
	for i := 0; i < len(args); i++ {
		arg := args[i]
		switch {
		case arg == "--http-listen" && i+1 < len(args):
			rewritten = append(rewritten, arg, listen)
			i++
			replaced = true
		case strings.HasPrefix(arg, "--http-listen="):
			rewritten = append(rewritten, "--http-listen="+listen)
			replaced = true
		default:
			rewritten = append(rewritten, arg)
		}
	}
	if !replaced {
		rewritten = append(rewritten, "--http-listen", listen)
	}
	return rewritten
}

func waitForBackend(addr string, timeout time.Duration) error {
	deadline := time.Now().Add(timeout)
	var last error
	for time.Now().Before(deadline) {
		conn, err := net.DialTimeout("tcp", addr, 200*time.Millisecond)
		if err == nil {
			_ = conn.Close()
			return nil
		}
		last = err
		time.Sleep(100 * time.Millisecond)
	}
	return last
}

func dropOpaquePreviewOrigin(req *http.Request) bool {
	if req.Header.Get("Origin") != "null" {
		return false
	}
	if req.Method != http.MethodGet && req.Method != http.MethodHead {
		return false
	}
	parts := strings.Split(strings.Trim(req.URL.Path, "/"), "/")
	return len(parts) == 6 &&
		parts[0] == "api" &&
		parts[1] == "v1" &&
		parts[2] == "message" &&
		parts[3] != "" &&
		parts[4] == "part" &&
		parts[5] != ""
}
