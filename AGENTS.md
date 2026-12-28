# Blogopedia agent guide

Read `Docs/blogopedia-build-plan.md` before changing architecture, contracts, auth, or stores.

## Layout

- Backend: one solution at `src/backend/Blogopedia.Backend.sln`
- Shared .NET libraries: `src/backend/shared`
  - `Blogopedia.Contracts` — envelopes, shared result models (`Result<T>`, `ApiError`, `ApiException`), paging, cross-service constants and event names
  - `Blogopedia.Observability` — Serilog, enrichers, log sinks, logger helpers, and OpenTelemetry tracing to Jaeger
  - `Blogopedia.Hosting` — HTTP/worker bootstrap, OpenAPI/Swagger, health, correlation, and exception middleware
- Angular SPAs: `src/webapps/admin-spa` and `src/webapps/gateway-spa`
- User web: `src/webapps/user-web`, a Next.js App Router app with SSR, Redux Toolkit, and a server-side OIDC session. It replaces the Angular `src/webapps/user-spa` scaffold; see `docs/user-web-implementation-plan.md`
- Shared frontend theme: `src/webapps/design-system` (green Blogopedia theme for Admin SPA, Gateway SPA, User web, and Identity Server pages)
- Do not add webapps to the .NET solution
- Do not add `Blogopedia.Shared` or `Blogopedia.Infrastructure`. Reuse the three shared projects above.

## Always follow

- `.cursor/rules/` guardrails: `01-core.mdc`, `02-backend.mdc`, `03-frontend.mdc`, and `04-devops.mdc`
- `.cursor/skills/` workflows: `blogopedia-backend` (backend and shared libraries), `blogopedia-frontend` (Angular, User web, and design), `blogopedia-platform` (Identity config, Gateway onboarding, and Postman), `blogopedia-devops` (Compose and CI/CD), and `blogopedia-workflow` (change safety and verification)
- User web page designs come from the Stitch screens. Do not design User web pages before the matching screen is shared
- New Identity Server clients, scopes, resources, and secrets are created in the Identity console (`/admin/identity`) through the Chrome DevTools MCP with `blogopedia-platform`, never through code, seed data, or SQL
- New or changed service APIs are onboarded into Gateway (import, routes, clusters, publish, subscriptions) in the Gateway SPA portal through the Chrome DevTools MCP with `blogopedia-platform`, never through SQL, appsettings routes, or scripted management API writes
- After finishing any feature, endpoint, auth change, or service, create or update its Postman collections in `docs/postman/<service>/` (one environment plus one collection per scenario, Identity Server login included) with `blogopedia-platform`, and run them with Newman when the stack is up. Never commit tokens, keys, or secrets
- Start every feature on `feature/<id>-<slug>` cut from `develop`. Never push to `main` or `develop`. Open pull requests with GitHub MCP, using a title and body that name the feature or issue. Follow `docs/branching-and-releases.md` and `.cursor/rules/01-core.mdc`

## Backend host shape

- Follow `.cursor/rules/02-backend.mdc`. Domain services keep interfaces only in `Application/Abstractions`, application models in `Application/Models`, services in `Application/Services`, entities in `Domain/Entities`, and extension classes in each project's `Extensions/`.
- Follow `.cursor/rules/02-backend.mdc` for layer boundaries, SOLID, and design patterns.
- Keep `Program.cs` thin: shared host setup, service DI, shared pipeline, run
- Put service-specific DI in the owning host
- Put Serilog, Swagger, health, correlation, request logging, and exception middleware in shared Hosting and Observability
- Inject `Serilog.ILogger`. Every application log uses `Here()`. Methods that log also call `MethodEntered()` and `MethodExited()`
- Read the shared libraries before adding a host helper

## Ownership

- Each service owns its store and models
- Browser and mobile clients call Gateway only for Blogopedia business APIs. User web browser code calls its own Next.js server, which forwards to Gateway; it never calls a domain service. Media blob bytes use a Media Service SAS URL on Azurite or Azure Blob Storage after start, complete, and download auth go through Gateway
- Admin SPA and Gateway SPA use the admin tenant. User web and Mobile use the user tenant
- User web keeps tokens on its server. No token reaches the browser
- All webapps and Identity Server pages share one green visual theme from the design system
