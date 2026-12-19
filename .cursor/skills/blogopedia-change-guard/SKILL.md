---
name: blogopedia-change-guard
description: Protects Blogopedia from silent breaking changes and contextless edits. Use when a change touches APIs, auth, events, shared libraries, Gateway routes, SPA routes, design-system tokens, or reusable host helpers such as Serilog, OpenAPI, middleware, envelopes, or constants.
---

# Blogopedia change guard

## Workflow

1. Identify the surface: contract, auth, event, shared library, route, token, or host helper.
2. Read the current definition in the plan and in code.
3. Search consumers in backend projects, Admin SPA, Gateway SPA, and User web.
4. Classify the change:
   - Compatible: additive field, new optional query, new screen using existing tokens
   - Breaking: rename, remove, type change, path change, claim change, token rename
5. If breaking and the user did not ask for that break, stop and report it.
6. If compatible, keep old consumers working.

## Refuse

- Editing a DTO without checking SPA and service callers
- Changing Gateway paths to match a new local preference
- Renaming CSS tokens or utility classes without updating Admin SPA, Gateway SPA, and User web
- Changing a released User web public URL (post, category, tag, author) without a permanent redirect and the user's agreement
- Generating a second shared helper because the first one was not read
- Copying Serilog, Swagger, health, correlation, request logging, or exception middleware into a service
- Adding `Blogopedia.Shared` or `Blogopedia.Infrastructure` instead of using the existing shared projects
- Replacing the Blogopedia error envelope with Groceteria `ApiResponse`, or changing public URLs away from `/api/v1/<service>/...` (for example `v1.0` in the path). Asp.Versioning controllers use `api/v{version:apiVersion}/...`, which keeps those URLs
- Editing a V1 controller or contract to ship a breaking change. Add a V2 folder and keep V1 working
- Adding Identity Server clients, scopes, API resources, identity resources, redirect URIs, or secrets in `IdentityCatalog`, the seeder, appsettings, migrations, or SQL. Use the Identity console through `blogopedia-identity-config` unless the user explicitly asks to change the seeded baseline
- Editing or deleting a seeded identity entry in the console without first finding the services, workers, Gateway settings, and SPAs that use it
