# Blogopedia agent guide

Read `Docs/blogopedia-build-plan.md` before changing architecture, contracts, auth, or stores.

## Layout

- Backend: one solution at `src/backend/Blogopedia.Backend.sln`
- Shared .NET libraries: `src/backend/shared`
  - `Blogopedia.Contracts` — envelopes, paging, cross-service constants and event names
  - `Blogopedia.Observability` — Serilog, enrichers, log sinks, logger helpers, and OpenTelemetry tracing to Jaeger
  - `Blogopedia.Hosting` — HTTP/worker bootstrap, OpenAPI/Swagger, health, correlation, and exception middleware
- SPAs: `src/webapps/admin-spa` and `src/webapps/user-spa`
- Shared frontend theme: `src/webapps/design-system`
- Do not add Angular apps to the .NET solution
- Do not add `Blogopedia.Shared` or `Blogopedia.Infrastructure`. Reuse the three shared projects above.

## Always follow

- `.cursor/rules/` guardrails
- `.cursor/skills/` workflows for backend, shared libraries, frontend, design, change safety, verification, compose, and CI/CD

## Backend host shape

- Keep `Program.cs` thin: shared host setup, service DI, shared pipeline, run
- Put service-specific DI in the owning host
- Put Serilog, Swagger, health, correlation, request logging, and exception middleware in shared Hosting and Observability
- Inject `Serilog.ILogger`. Every application log uses `Here()`. Methods that log also call `MethodEntered()` and `MethodExited()`
- Read the shared libraries before adding a host helper

## Ownership

- Each service owns its store and models
- Browser and mobile clients call Gateway only
- Admin SPA uses the admin tenant. User SPA uses the user tenant
- Both SPAs share one visual theme from the design system
