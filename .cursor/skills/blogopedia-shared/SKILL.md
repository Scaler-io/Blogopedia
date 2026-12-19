---
name: blogopedia-shared
description: Places reusable Blogopedia .NET host helpers in the existing shared libraries. Use when adding or changing Serilog, OpenAPI/Swagger, health, correlation, exception middleware, envelopes, paging, constants, worker bootstrap, or any helper two hosts would otherwise copy.
---

# Blogopedia shared libraries

Reusable backend code stays in `src/backend/shared`. Read the three projects before adding a helper.

## Placement

- `Blogopedia.Contracts`: error envelope (`ErrorResponse`, `ErrorDetail`, `ErrorCodes`), shared result models (`Result`, `Result<T>`, `ApiError`, `ApiErrorType`, `ApiException`), paging, tenants, roles, permissions, clients, scopes, claims, correlation and identity header names, later event names. Keep this project dependency-free.
- `Blogopedia.Observability`: Serilog setup, enrichers, console sink, optional Elasticsearch sink, OpenTelemetry tracing to Jaeger, and logger helpers `Here()`, `MethodEntered()`, and `MethodExited()`.
- `Blogopedia.Hosting`: HTTP and worker bootstrap, Asp.Versioning registration (URL segment reader, `SubstituteApiVersionInUrl`), OpenAPI/Swagger UI, `/health`, correlation, request logging, exception middleware that maps `ApiException`, `FluentValidation.ValidationException`, and unhandled exceptions to the envelope, and the controller helpers `OkOrFailure`, `CreatedOrFailure`, `NoContentOrFailure`, and `Failure` in `Results/`. Hosting references Observability.
- Hosting OpenAPI owns the plumbing only: transformers, `[OpenApiHeader]`, `[OpenApiRequestExample]`, `[OpenApiResponseExample]`, `IOpenApiExample<T>`, the example catalog, and the shared error-envelope examples. Services document headers with `[OpenApiHeader]` and keep their own request and response examples in `Api/OpenApi/Examples/V{n}/<Feature>/`.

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
- Putting service entities, DbContexts, repositories, validators, AutoMapper profiles, or store models in a shared project
- Putting a service's Swagger request or response examples in Hosting or Contracts
- A per-service Asp.Versioning setup, OpenAPI transformer, or header filter
- Changing Blogopedia envelopes or `/api/v1` to match another repo
- A service-local `Result`, `ApiResponse`, `ApiError`, exception type, or `OkOrFailure` base controller instead of the shared models and helpers
- Service-specific error codes or catalogs in Contracts. They stay in the service's `Application/Errors/<Feature>/`

## Done when

- [ ] The helper lives in Contracts, Observability, or Hosting
- [ ] Hosts call the shared helper
- [ ] No second copy of the helper exists in a service
