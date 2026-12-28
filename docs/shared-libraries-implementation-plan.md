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
  - [`.cursor/rules/02-backend.mdc`](../.cursor/rules/02-backend.mdc)
  - [`.cursor/skills/blogopedia-backend/SKILL.md`](../.cursor/skills/blogopedia-backend/SKILL.md)
  - [`.cursor/skills/blogopedia-backend/SKILL.md#shared-libraries`](../.cursor/skills/blogopedia-backend/SKILL.md#shared-libraries)

Do not add `Blogopedia.Shared` or `Blogopedia.Infrastructure`.

## Status

| Slice | Status |
|---|---|
| Rules and skills for shared reuse | Done |
| Shared Contracts, Observability, Hosting implementation | Done |
| Wire Identity Server, Gateway, APIs, and workers | Done |
| Identity Server first slice | Done |
| F01 domain-service platform kit | Done |

## Next implementation

1. Feature F02 in the [build plan roadmap](blogopedia-build-plan.md#feature-roadmap): registration and email activation. Domain APIs opt into the F01 kit when their first endpoints land: `AddBlogopediaDomainApiAuthentication`, `AddBlogopediaClientCredentials`, and `AddBlogopediaRedisCache`.

F01 delivered shared bearer-token validation for domain APIs, `tenant:<tenant>|perm:<permission>` policies, `ICurrentUser`, machine-token checks on `/internal/v1/**`, a cached client-credentials `HttpClient` handler, and Redis cache registration. Gateway JWT validation and forwarded identity headers stay inside Gateway. The compose stack is in `deploy/`, and hosts enable Elasticsearch logging and Jaeger OTLP on the compose network.

## Deferred

- MassTransit logging enrichers
- Per-service Swagger success examples on product controllers. Shared Hosting already documents versioned OpenAPI, correlation headers, and Blogopedia error examples. Each API adds its own `IOpenApiExample<T>` classes when that API's controllers land.
- CI workflows
