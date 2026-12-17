---
name: blogopedia-shared
description: Places reusable Blogopedia .NET host helpers in the existing shared libraries. Use when adding or changing Serilog, OpenAPI/Swagger, health, correlation, exception middleware, envelopes, paging, constants, worker bootstrap, or any helper two hosts would otherwise copy.
---

# Blogopedia shared libraries

Reusable backend code stays in `src/backend/shared`. Read the three projects before adding a helper.

## Placement

- `Blogopedia.Contracts`: error envelope, paging, tenants, roles, permissions, clients, scopes, claims, correlation and identity header names, later event names. Keep this project dependency-free.
- `Blogopedia.Observability`: Serilog setup, enrichers, console sink, optional Elasticsearch sink, OpenTelemetry tracing to Jaeger, and logger helpers `Here()`, `MethodEntered()`, and `MethodExited()`.
- `Blogopedia.Hosting`: HTTP and worker bootstrap, OpenAPI/Swagger UI, `/health`, correlation, request logging, exception middleware. Hosting references Observability.

Hosts and workers reference `Blogopedia.Contracts` and `Blogopedia.Hosting`. They may also reference `Blogopedia.Observability` to inject `Serilog.ILogger` and call `Here()`. They still do not configure Serilog locally.

## Workflow

1. Search the three shared projects for an existing helper.
2. If the helper is missing and two hosts need it, add it to the matching shared project.
3. Call the helper from the owning host. Do not copy the implementation.
4. Keep host-specific DI, stores, and options in the owning service.
5. Add or update shared tests when shared types or host helpers change.

## Refuse

- A new `Blogopedia.Shared` or `Blogopedia.Infrastructure` project
- A local `LoggerConfig`, Swagger folder, or middleware copy inside a service
- Putting service entities, DbContexts, or store models in a shared project
- Changing Blogopedia envelopes or `/api/v1` to match another repo

## Done when

- [ ] The helper lives in Contracts, Observability, or Hosting
- [ ] Hosts call the shared helper
- [ ] No second copy of the helper exists in a service
