---
name: blogopedia-workflow
description: Guards Blogopedia changes against silent breaks and contextless edits, and verifies the result before finishing. Use when a change touches APIs, auth, events, shared libraries, Gateway routes, SPA routes, design-system tokens, or reusable host helpers such as Serilog, OpenAPI, middleware, envelopes, or constants, and after any API, worker, Gateway, SPA, styling, shared-library, Serilog, OpenAPI/Swagger, health, or host-bootstrap edit.
---

# Blogopedia workflow

## Change guard

### Workflow

1. Identify the surface: contract, auth, event, shared library, route, token, or host helper.
2. Read the current definition in the plan and in code.
3. Search consumers in backend projects, Admin SPA, Gateway SPA, and User web.
4. Classify the change:
   - Compatible: additive field, new optional query, new screen using existing tokens
   - Breaking: rename, remove, type change, path change, claim change, token rename
5. If breaking and the user did not ask for that break, stop and report it.
6. If compatible, keep old consumers working.

### Refuse

- Editing a DTO without checking SPA and service callers
- Changing Gateway paths to match a new local preference
- Renaming CSS tokens or utility classes without updating Admin SPA, Gateway SPA, and User web
- Changing a released User web public URL (post, category, tag, author) without a permanent redirect and the user's agreement
- Generating a second shared helper because the first one was not read
- Copying Serilog, Swagger, health, correlation, request logging, or exception middleware into a service
- Adding `Blogopedia.Shared` or `Blogopedia.Infrastructure` instead of using the existing shared projects
- Replacing the Blogopedia error envelope with Groceteria `ApiResponse`, or changing public URLs away from `/api/v1/<service>/...` (for example `v1.0` in the path). Asp.Versioning controllers use `api/v{version:apiVersion}/...`, which keeps those URLs
- Editing a V1 controller or contract to ship a breaking change. Add a V2 folder and keep V1 working
- Adding Identity Server clients, scopes, API resources, identity resources, redirect URIs, or secrets in `IdentityCatalog`, the seeder, appsettings, migrations, or SQL. Use the Identity console through [Identity config](../blogopedia-platform/SKILL.md#identity-config) unless the user explicitly asks to change the seeded baseline
- Editing or deleting a seeded identity entry in the console without first finding the services, workers, Gateway settings, and SPAs that use it

## Verification

### Backend

1. `dotnet build src/backend/Blogopedia.Backend.sln`
2. Run tests for the touched projects. Use `--filter "Category!=E2E"` unless the compose stack is running
3. Confirm `Abstractions/` holds interfaces only, extension classes are in `Extensions/`, namespaces match folders, and no `.cs` file except `Program.cs` is on a project root. Confirm the layer and folder shape: controllers in `Controllers/V{n}/` with `[ApiVersion]` and `api/v{version:apiVersion}/...` routes, data access only in Infrastructure repositories, logic in Application services, validators in `Application/Validators/<Feature>/`, profiles in `Mapping/`, Swagger examples in the service's `Api/OpenApi/Examples/V{n}/<Feature>/`, and tests in `Unit/`, `Integration/`, or `E2E/` with a `Category` trait
4. Confirm controllers only map, delegate, and return through `OkOrFailure`, `CreatedOrFailure`, or `NoContentOrFailure`. No repository, `DbContext`, validator, logging, or try/catch in a controller. Services return `Result<T>` / `Result` with shared `ApiError` failures, and error responses keep the `{ traceId, code, message, details }` envelope
5. Confirm the change stayed inside the owning service unless a consumer update was required
6. After host or shared-library work, confirm `Program.cs` calls shared Hosting helpers and does not copy Serilog, Swagger, API versioning, or middleware
7. After HTTP host work, confirm `/health` responds. For Gateway and domain APIs, confirm Development Swagger at `/swagger`, routes show `/api/v1/...` (not `v{version}`), and the service's request and response examples render
8. After Identity Server form work, confirm field errors render under the inputs, AJAX validation does not require a full refresh, antiforgery is still posted, and 2FA resend stays blocked for 60 seconds
9. When the work needed a client, scope, audience, or secret, confirm it was created in the Identity console with [Identity config](../blogopedia-platform/SKILL.md#identity-config), verify the client (client-credentials token or saved client page), and confirm the diff has no `IdentityCatalog`, seeder, `ids_config_db` migration, or secret value
10. Confirm the feature or service has current Postman collections in `docs/postman/<service>/` (environment, one collection per scenario, Identity login still matching the clients and scopes), that touched collections were run with Newman or reported as not run, and that no token, key, or secret is in the folder ([Postman collections](../blogopedia-platform/SKILL.md#postman-collections))

### Frontend

1. Build the touched Angular SPA with `ng build`
2. For User web, run `npm run lint`, `npm run typecheck`, `npm test`, and `npm run build` in `src/webapps/user-web`
3. If a design-system token or class changed, build Admin SPA, Gateway SPA, and User web
4. Open the changed screens in the browser and check layout, theme, empty/error states, and navigation
5. Confirm all webapps still share the same palette and type
6. For User web public pages, view the page source and confirm the content, `<title>`, description, canonical, Open Graph tags, and JSON-LD are in the server HTML. Run a mobile Lighthouse check on post detail when its rendering changed
7. For User web auth or proxy changes, confirm no token appears in page source, Redux DevTools, `localStorage`, or browser network responses

### Compose and CI

1. If Dockerfiles or compose changed, follow [Docker and Compose](../blogopedia-devops/SKILL.md#docker-and-compose) and run compose config validation when Docker is available.
2. If workflows changed, follow [CI and CD](../blogopedia-devops/SKILL.md#ci-and-cd) and keep the release plus Docker Hub matrix aligned with built images.
3. Confirm the work is on a `feature/<id>-<slug>` branch from `develop`, not on `main` or `develop`, and that nothing was pushed directly to those long-lived branches.

### Do not finish if

- The solution or SPA build fails
- A contract consumer was left stale
- A host copies a shared logger, Swagger, versioning, or middleware helper
- A controller reaches a repository or `DbContext`, or a service queries the store directly
- Service Swagger examples were added to Hosting or Contracts
- A screen introduces a local color or spacing system
- User web sends a token to the browser, calls a domain service directly, or renders user Markdown without the sanitizer
- Compose, Dockerfiles, or workflows were changed and the matching skill checks were skipped
- Identity Server clients, scopes, resources, or secrets were added through code, seed data, migrations, or SQL instead of the Identity console, or a client secret appears in the diff
- A feature or service was finished without creating or updating its `docs/postman/<service>/` collections, or a Postman file contains a token, key, or secret
