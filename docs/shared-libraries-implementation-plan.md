# Shared libraries implementation plan

This tracker sits beside [`blogopedia-build-plan.md`](blogopedia-build-plan.md). The build plan stays the architecture and contract source. This file records shared-library work, host reuse, and later Identity Server sequencing.

## Rules and skills

Rules and skills now require shared-first backend work modeled on Groceteria host shape, without copying Groceteria duplication or contracts.

- Thin `Program.cs`
- Service DI stays in the owning host
- Reusable Serilog, OpenAPI/Swagger, health, correlation, request logging, exception middleware, envelopes, and constants live in:
  - `src/backend/shared/Blogopedia.Contracts`
  - `src/backend/shared/Blogopedia.Observability`
  - `src/backend/shared/Blogopedia.Hosting`
- Guidance lives in:
  - [`AGENTS.md`](../AGENTS.md)
  - [`.cursor/rules/backend-dotnet.mdc`](../.cursor/rules/backend-dotnet.mdc)
  - [`.cursor/skills/blogopedia-backend/SKILL.md`](../.cursor/skills/blogopedia-backend/SKILL.md)
  - [`.cursor/skills/blogopedia-shared/SKILL.md`](../.cursor/skills/blogopedia-shared/SKILL.md)

Do not add `Blogopedia.Shared` or `Blogopedia.Infrastructure`.

## Status

| Slice | Status |
|---|---|
| Rules and skills for shared reuse | Done |
| Shared Contracts, Observability, Hosting implementation | Done |
| Wire Identity Server, Gateway, APIs, and workers | Done |
| Identity Server first slice | Pending |

## Next implementation

1. Implement Identity Server with the shared helpers.
2. Continue with Gateway, Identity Service, and the remaining product APIs.

## Deferred

- Compose stack is in `deploy/`. Hosts enable Elasticsearch logging and Jaeger OTLP on the compose network.
- Gateway JWT validation and forwarded identity headers
- MassTransit logging enrichers
- Per-service Swagger success examples on product controllers. Shared Hosting already documents versioned OpenAPI, correlation headers, and Blogopedia error examples. Each API adds its own `IOpenApiExample<T>` classes when that API's controllers land.
- CI workflows
