---
name: blogopedia-backend
description: Implements consistent Blogopedia .NET backend work in the single solution. Use when adding or changing APIs, workers, Gateway, Identity Server, shared libraries, contracts, persistence, host bootstrap, Serilog, OpenAPI/Swagger, middleware, or backend tests.
---

# Blogopedia backend

Read [reference.md](reference.md) for host, DI, pipeline, shared placement, and appsettings templates.

## Before coding

1. Read `Docs/blogopedia-build-plan.md` for the owning service, route family, store, and auth rule.
2. Open `src/backend/Blogopedia.Backend.sln` context and the target project files.
3. Read `Blogopedia.Contracts`, `Blogopedia.Observability`, and `Blogopedia.Hosting` before adding a host helper.
4. Confirm the change belongs to one owner: Identity Server, Gateway, a domain service, a worker, or `shared`.
5. Follow `.cursor/skills/blogopedia-shared/SKILL.md` when the helper is reusable across hosts.

## Implementation rules

- Keep Api / Application / Domain / Infrastructure boundaries.
- Follow `.cursor/rules/04-backend-directory-structure.mdc`. Put interfaces in `Application/Abstractions`, application services in `Application/Services`, entities in `Domain/Entities`, stores in `Infrastructure/Persistence`, and consumers in `Infrastructure/Messaging`.
- Keep `Program.cs` thin: shared host setup, service DI, shared pipeline, run.
- Put service-specific controllers, stores, and options in the owning host DI extensions.
- Put shared envelopes, paging, and cross-service contracts in `Blogopedia.Contracts`.
- Put Serilog, log sinks, logger extensions, and OpenTelemetry/Jaeger tracing in `Blogopedia.Observability`.
- Application code injects `Serilog.ILogger`. Every log statement uses `Here()`. Methods that log also call `MethodEntered()` and `MethodExited()`.
- Put HTTP/worker bootstrap, OpenAPI/Swagger, `/health`, correlation, request logging, and exception middleware in `Blogopedia.Hosting`.
- Do not copy `LoggerConfig`, Swagger folders, or middleware into a service.
- Do not add `Blogopedia.Shared` or `Blogopedia.Infrastructure`.
- Do not share entities or databases across services.
- Public routes stay under the plan's `/api/v1/...` Gateway paths. Later API versions keep the same path style, for example `/api/v2/...`.
- Internal routes stay off YARP and require machine tokens.
- Keep the Blogopedia error envelope. Do not switch to Groceteria `ApiResponse` or `api/v{version}` routes.
- Shared OpenAPI filters, versioned documents, and error examples live in Hosting. A service adds its own success examples through `IOpenApiExample<T>`.
- Add or update tests in the owning `*.Tests` project.
- Identity Server account forms keep antiforgery tokens, server-side validation, and parameterized Identity or EF calls. Browser AJAX may skip a full page refresh, but it must not replace those server checks.
- Identity Server 2FA resend stays disabled for 60 seconds after a code is issued. Enforce that cooldown on the server, not only in the page script.
- When a service, worker, or Gateway needs a `client_id`, scope, audience, or client secret, register it in the Identity console through the Chrome DevTools MCP with `.cursor/skills/blogopedia-identity-config/SKILL.md`. Do not edit `IdentityCatalog`, the seeder, Identity Server appsettings, or `ids_config_db` for it, and never hardcode the secret. The service reads its client id and secret from configuration supplied by gitignored `deploy/.env` or user-secrets.

## Host workflow

1. Call shared Hosting setup from `Program.cs`.
2. Register only that host's services.
3. Map `/health` through Hosting.
4. Enable Development Swagger for Gateway and domain APIs.
5. Give Identity Server shared logging, correlation, health, and exception handling. Keep OIDC endpoints outside Swagger unless a later account-write API needs it.
6. Give workers shared Serilog through Hosting worker setup.

## Done when

- [ ] Change matches the plan and existing layer layout
- [ ] Reusable host helpers live in the shared projects
- [ ] Contracts remain compatible, or the user approved a break
- [ ] `dotnet build src/backend/Blogopedia.Backend.sln` succeeds
- [ ] Touched tests run
