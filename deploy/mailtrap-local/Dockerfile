FROM busybox:1.37.0-musl AS probe

FROM mailtrap/mailtrap-local:0.5.1
# The upstream image is distroless, so compose healthchecks need a static HTTP client.
COPY --from=probe --chmod=755 /bin/busybox /usr/local/bin/wget
