# Blogopedia agent guide

Read `Docs/blogopedia-build-plan.md` before changing architecture, contracts, auth, or stores.

## Layout

- Backend: one solution at `src/backend/Blogopedia.Backend.sln`
- Shared .NET libraries: `src/backend/shared`
  - `Blogopedia.Contracts` — envelopes, shared result models (`Result<T>`, `ApiError`, `ApiException`), paging, cross-service constants and event names
  - `Blogopedia.Observability` — Serilog, enrichers, log sinks, logger helpers, and OpenTelemetry tracing to Jaeger
  - `Blogopedia.Hosting` — HTTP/worker bootstrap, OpenAPI/Swagger, health, correlation, and exception middleware
- SPAs: `src/webapps/admin-spa` and `src/webapps/user-spa`
- Shared frontend theme: `src/webapps/design-system` (green Blogopedia theme for both SPAs and Identity Server pages)
- Do not add Angular apps to the .NET solution
- Do not add `Blogopedia.Shared` or `Blogopedia.Infrastructure`. Reuse the three shared projects above.

## Always follow

- `.cursor/rules/` guardrails
- `.cursor/skills/` workflows for backend, shared libraries, frontend, design, change safety, verification, compose, CI/CD, and Identity Server configuration
- New Identity Server clients, scopes, resources, and secrets are created in the Identity console (`/admin/identity`) through the Chrome DevTools MCP with `blogopedia-identity-config`, never through code, seed data, or SQL
- New or changed service APIs are onboarded into Gateway (import, routes, clusters, publish, subscriptions) in the Gateway SPA portal through the Chrome DevTools MCP with `blogopedia-gateway-onboarding`, never through SQL, appsettings routes, or scripted management API writes
- After finishing any feature, endpoint, auth change, or service, create or update its Postman collections in `docs/postman/<service>/` (one environment plus one collection per scenario, Identity Server login included) with `blogopedia-postman`, and run them with Newman when the stack is up. Never commit tokens, keys, or secrets

## Backend host shape

- Follow `.cursor/rules/04-backend-directory-structure.mdc`. Domain services keep interfaces in `Application/Abstractions`, services in `Application/Services`, and entities in `Domain/Entities`.
- Keep `Program.cs` thin: shared host setup, service DI, shared pipeline, run
- Put service-specific DI in the owning host
- Put Serilog, Swagger, health, correlation, request logging, and exception middleware in shared Hosting and Observability
- Inject `Serilog.ILogger`. Every application log uses `Here()`. Methods that log also call `MethodEntered()` and `MethodExited()`
- Read the shared libraries before adding a host helper

## Ownership

- Each service owns its store and models
- Browser and mobile clients call Gateway only
- Admin SPA uses the admin tenant. User SPA uses the user tenant
- Both SPAs and Identity Server pages share one green visual theme from the design system
