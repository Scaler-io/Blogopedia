---
name: blogopedia-verify
description: Verifies Blogopedia backend and frontend changes before finishing. Use after API, worker, Gateway, SPA, styling, shared-library, Serilog, OpenAPI/Swagger, health, or host-bootstrap edits.
---

# Blogopedia verify

## Backend

1. `dotnet build src/backend/Blogopedia.Backend.sln`
2. Run tests for the touched projects
3. Confirm the change stayed inside the owning service unless a consumer update was required
4. After host or shared-library work, confirm `Program.cs` calls shared Hosting helpers and does not copy Serilog, Swagger, or middleware
5. After HTTP host work, confirm `/health` responds. For Gateway and domain APIs, confirm Development Swagger at `/swagger`
6. After Identity Server form work, confirm field errors render under the inputs, AJAX validation does not require a full refresh, antiforgery is still posted, and 2FA resend stays blocked for 60 seconds
7. When the work needed a client, scope, audience, or secret, confirm it was created in the Identity console with `blogopedia-identity-config`, verify the client (client-credentials token or saved client page), and confirm the diff has no `IdentityCatalog`, seeder, `ids_config_db` migration, or secret value

## Frontend

1. Build the touched SPA with `ng build`
2. If both SPAs share a token or class change, build both
3. Open the changed screens in the browser and check layout, theme, empty/error states, and navigation
4. Confirm Admin and User still share the same palette, type, and Material theme

## Compose and CI

1. If Dockerfiles or compose changed, follow `blogopedia-compose` and run compose config validation when Docker is available.
2. If workflows changed, follow `blogopedia-ci` and keep the release plus Docker Hub matrix aligned with built images.

## Do not finish if

- The solution or SPA build fails
- A contract consumer was left stale
- A host copies a shared logger, Swagger, or middleware helper
- A screen introduces a local color or spacing system
- Compose, Dockerfiles, or workflows were changed and the matching skill checks were skipped
- Identity Server clients, scopes, resources, or secrets were added through code, seed data, migrations, or SQL instead of the Identity console, or a client secret appears in the diff
