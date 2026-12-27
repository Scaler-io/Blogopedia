FROM golang:1.24-alpine AS proxy
WORKDIR /src
COPY proxy/go.mod proxy/main.go ./
RUN CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /mailtrap-preview-proxy .

FROM busybox:1.37.0-musl AS probe

FROM mailtrap/mailtrap-local:0.5.1
# The upstream image is distroless, so compose healthchecks need a static HTTP client.
COPY --from=probe --chmod=755 /bin/busybox /usr/local/bin/wget
# Chrome sends Origin: null for images inside Mailtrap's sandboxed HTML preview.
# The proxy drops that header only for inline part GETs so the logo and illustrations render.
COPY --from=proxy --chmod=755 /mailtrap-preview-proxy /usr/local/bin/mailtrap-preview-proxy
ENTRYPOINT ["/usr/local/bin/mailtrap-preview-proxy"]
CMD ["--unsafe-non-loopback", "--allow-attached-networks", "--http-listen", "0.0.0.0:3550", "--smtp-listen", "0.0.0.0:3535", "--db", "/var/lib/mailtrap-local/db.sqlite3"]
