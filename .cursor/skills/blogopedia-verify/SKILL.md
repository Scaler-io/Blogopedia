---
name: blogopedia-verify
description: Verifies Blogopedia backend and frontend changes before finishing. Use after API, worker, Gateway, SPA, styling, shared-library, Serilog, OpenAPI/Swagger, health, or host-bootstrap edits.
---

# Blogopedia verify

## Backend

1. `dotnet build src/backend/Blogopedia.Backend.sln`
2. Run tests for the touched projects. Use `--filter "Category!=E2E"` unless the compose stack is running
3. Confirm the layer and folder shape: controllers in `Controllers/V{n}/` with `[ApiVersion]` and `api/v{version:apiVersion}/...` routes, data access only in Infrastructure repositories, logic in Application services, validators in `Application/Validators/<Feature>/`, profiles in `Mapping/`, Swagger examples in the service's `Api/OpenApi/Examples/V{n}/<Feature>/`, and tests in `Unit/`, `Integration/`, or `E2E/` with a `Category` trait
4. Confirm controllers only map, delegate, and return through `OkOrFailure`, `CreatedOrFailure`, or `NoContentOrFailure`. No repository, `DbContext`, validator, logging, or try/catch in a controller. Services return `Result<T>` / `Result` with shared `ApiError` failures, and error responses keep the `{ traceId, code, message, details }` envelope
5. Confirm the change stayed inside the owning service unless a consumer update was required
6. After host or shared-library work, confirm `Program.cs` calls shared Hosting helpers and does not copy Serilog, Swagger, API versioning, or middleware
7. After HTTP host work, confirm `/health` responds. For Gateway and domain APIs, confirm Development Swagger at `/swagger`, routes show `/api/v1/...` (not `v{version}`), and the service's request and response examples render
8. After Identity Server form work, confirm field errors render under the inputs, AJAX validation does not require a full refresh, antiforgery is still posted, and 2FA resend stays blocked for 60 seconds
9. When the work needed a client, scope, audience, or secret, confirm it was created in the Identity console with `blogopedia-identity-config`, verify the client (client-credentials token or saved client page), and confirm the diff has no `IdentityCatalog`, seeder, `ids_config_db` migration, or secret value
10. Confirm the feature or service has current Postman collections in `docs/postman/<service>/` (environment, one collection per scenario, Identity login still matching the clients and scopes), that touched collections were run with Newman or reported as not run, and that no token, key, or secret is in the folder (`blogopedia-postman`)

## Frontend

1. Build the touched Angular SPA with `ng build`
2. For User web, run `npm run lint`, `npm run typecheck`, `npm test`, and `npm run build` in `src/webapps/user-web`
3. If a design-system token or class changed, build Admin SPA, Gateway SPA, and User web
4. Open the changed screens in the browser and check layout, theme, empty/error states, and navigation
5. Confirm all webapps still share the same palette and type
6. For User web public pages, view the page source and confirm the content, `<title>`, description, canonical, Open Graph tags, and JSON-LD are in the server HTML. Run a mobile Lighthouse check on post detail when its rendering changed
7. For User web auth or proxy changes, confirm no token appears in page source, Redux DevTools, `localStorage`, or browser network responses

## Compose and CI

1. If Dockerfiles or compose changed, follow `blogopedia-compose` and run compose config validation when Docker is available.
2. If workflows changed, follow `blogopedia-ci` and keep the release plus Docker Hub matrix aligned with built images.
3. Confirm the work is on a `feature/<id>-<slug>` branch from `develop`, not on `main` or `develop`, and that nothing was pushed directly to those long-lived branches.

## Do not finish if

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
