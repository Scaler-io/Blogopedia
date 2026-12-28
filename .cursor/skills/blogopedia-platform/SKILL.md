---
name: blogopedia-platform
description: Configures Blogopedia Identity Server clients, grant types, scopes, API and identity resources, redirect and CORS URIs, token lifetimes, and secrets in the Identity console; onboards service APIs into the YARP Gateway through the Gateway SPA portal with the Chrome DevTools MCP, never through code, SQL, appsettings, or scripted management writes; and maintains the Postman collections in docs/postman. Use when a service, worker, Gateway, SPA, or mobile client needs a client_id, scope, audience, secret, redirect URI, or token setting, when work would touch IdentityCatalog, the seeder, IdentityClientOptions, or ids_config_db, when an API is added, changed, or exposed, when routes, clusters, or subscriptions change, and after finishing any feature, endpoint, auth change, or service.
---

# Blogopedia platform

## Identity config

Identity Server configuration for new work is data in `ids_config_db`, managed from the Identity console at `http://localhost:5100/admin/identity`. Drive that console with the `user-chrome-devtools` MCP. Field names, templates, and validation rules are in [identity-reference.md](identity-reference.md).

### Hard rule

Never add or change clients, scopes, resources, grants, URIs, lifetimes, or secrets by:

- Editing `IdentityCatalog`, `IdentitySeeder`, `IdentityClientOptions`, or Identity Server / Seeder `appsettings*.json`
- Writing EF migrations, SQL, `psql`, or pgAdmin changes against `ids_config_db`
- Calling `IdentityConfigurationService` or `ConfigurationDbContext` from scripts, startup code, or hosted services
- Hardcoding a client secret in source, `appsettings*.json`, Dockerfiles, compose files, tests, or docs

`IdentityCatalog` stays the seeded baseline. Change it only when the user explicitly asks to change the baseline.

Integration tests may create `test-`-prefixed entries through the console and must delete them afterwards, following `IdentityConsoleTests`. Tests never create the entries a real service depends on.

### Before the browser

1. Read `docs/blogopedia-build-plan.md` ("Authentication and token model") and `Blogopedia.Contracts` `Clients` and `Scopes`. Use the planned `client_id`, scope, and audience names. Do not invent new ones; if the plan has no name for what you need, stop and ask.
2. Confirm the stack is up: `docker ps` shows `blogopedia-identity-server-1` healthy. The console only exists when `IdentityAdmin:Enabled` is true (Development). A 404 on `/admin/identity` means the flag is off.
3. Decide the entries, in this order: API scope, then API resource (audience) that includes it, then client.

### Console workflow

Copy this checklist:

```
- [ ] Sign in as identity-admin with 2FA
- [ ] Check the lists for existing entries and reuse them
- [ ] Unlock editing with a step-up code
- [ ] Create or edit the API scope
- [ ] Create or edit the API resource that carries the scope
- [ ] Register or edit the client
- [ ] Move any generated secret to local secret storage
- [ ] Verify the client
- [ ] Record the entries in the owning slice of the plan
```

**Sign in.** `list_pages`, then `navigate_page` to `http://localhost:5100/admin/account/login`. Fill `Input.Username` = `identity-admin`, `Input.Password` = `Blogopedia-Identity-1!`, and submit. Do not use `admin` or `manager`; they are forbidden from the console by design.

**Read codes.** Security codes are never logged. Open Mailtrap Local at `http://127.0.0.1:3550`, read the latest matching email or SMS capture for the signed-in account, and use only the six-digit code. Do not print the code in chat, commits, logs, or docs. Do not query `AspNetUserTokens` or brute-force code hashes.

**Unlock.** On any console page, click the unlock card's **Send code** button (`[data-resend]`), read the `IdentityConfigChange` code, fill `UnlockInput.Code`, and click **Unlock editing**. The unlock lasts 10 minutes for this browser session. "Editing is locked" means unlock again. Resend has a 60-second cooldown; five wrong codes void the code.

**Edit.** Use the pages and fields in [identity-reference.md](identity-reference.md). Prefer `fill_form` and `click` from a `take_snapshot`. Forms post with AJAX; a successful save navigates, which can end an `evaluate_script` call with "Execution context was destroyed". That is expected; take a snapshot or screenshot of the new page. Field errors render under each input; read and fix them rather than retrying blindly.

**Secrets.** Web and machine clients get a secret once, on the page after create or **Generate secret**, in `.bp-secret-value`. Immediately:

1. Put it in gitignored local storage: `deploy/.env` for compose, or `dotnet user-secrets` for `dotnet run`.
2. Add the key with an empty value to `deploy/.env.example` and pass it to the service through compose `environment` and the service's options binding.
3. Never print the secret in chat, commits, logs, test output, or docs. Say "secret stored in deploy/.env as `<KEY>`".

If a secret is lost, generate a new one, update local storage, then revoke the old one.

**Verify.**

- Machine client: `POST http://localhost:5100/connect/token` with `grant_type=client_credentials`, the `client_id`, the secret from local storage, and the scope. Expect 200 and an access token whose `aud` is the API resource and whose `scope` contains the scope.
- Interactive client: reopen `/admin/identity/clients/{id}` and confirm grant types, tenant, scopes, exact redirect URIs, and CORS origins. After the SPA OIDC work exists, sign in through the SPA.
- User web uses the confidential web app template (`blogopedia-user-web`, tenant `user`, PKCE plus secret, no CORS origins). Its secret goes to `deploy/.env`; the settings are listed in `docs/user-web-implementation-plan.md`.
- Take a screenshot of the saved client page.

**Record.** The database is not in source control. Add the entries to the owning slice's todos in the plan: names, templates, grants, scopes, audience, redirect/post-logout/CORS URIs, and the secret's env key name. Never record secret values.

### Done when

- [ ] No code, migration, seed, or appsettings change was used to create identity configuration
- [ ] Entries use names from the plan and `Blogopedia.Contracts`
- [ ] Any secret lives only in gitignored local storage, with the empty key in `.env.example`
- [ ] The client was verified (token request or saved-page check)
- [ ] The slice records the console entries without secret values

## Gateway onboarding

Gateway routes, clusters, and subscriptions are data in `gateway_db`, managed from the Gateway SPA. Drive the SPA with the `user-chrome-devtools` MCP. The background refresh job loads published config into YARP within `Gateway:ConfigRefresh:IntervalSeconds` (10 by default).

### Hard rule

Never create or change Gateway APIs, routes, clusters, or subscriptions by SQL, migrations, seed code, Gateway `appsettings*.json` routes, compose files, or scripted `POST`/`PUT`/`DELETE` calls to `/api/v1/gateway/**`. Read-only management API calls are fine for verification.

### Before the browser

1. Read the routing contract in `docs/blogopedia-build-plan.md`. Use the planned public prefix (`/api/v1/content`, `/media`, ...). Do not invent prefixes; if the plan has none, stop and ask. Media public routes use `/media` and callers send `Api-Version: v1`.
2. Confirm the service exposes its OpenAPI JSON at `http://<compose-service>:8080/openapi/v1.json` and that `docker ps` shows the service, `blogopedia-gateway-1`, `blogopedia-gateway-spa-1`, and `blogopedia-identity-server-1` healthy.
3. Confirm the service host is in `Gateway:OpenApiImport:AllowedHosts`. Adding a planned compose service name there is a normal code change; it is the SSRF guard, not onboarding data.
4. Check the APIs list in the portal first. If the API already exists, use **Re-import** on its page instead of importing again.

### Portal workflow

```
- [ ] Sign in as gateway-admin with 2FA
- [ ] Import from OpenAPI and review the draft
- [ ] Save as draft, then adjust routes and cluster
- [ ] Publish and verify Live config
- [ ] Create subscriptions for callers, if any
- [ ] Verify a proxied call
- [ ] Record the onboarding in the owning slice
```

**Sign in.** `list_pages`, then `navigate_page` to `http://localhost:${GATEWAY_SPA_PORT}` (read the port from `deploy/.env`, default 4202). The SPA redirects to `/admin/account/login`. Use `gateway-admin` / `Blogopedia-Gateway-1!`. Read the 2FA code from Mailtrap Local at `http://127.0.0.1:3550`. Never read it from Identity Server logs, and never print it.

**Import.** APIs → **Import from OpenAPI**.

- Source document: OpenAPI URL, name, slug, route mode (`Operation` for per-operation routes and policies, `Prefix` for one catch-all route), the planned public prefix, and the default auth policy.
- Review draft: check every route's path and policy. Import suggests `anonymous` for `security: []`, `tenant:admin` for `/admin/` paths, and the default policy otherwise. Set `tenant:<tenant>|perm:<permission>` where the plan requires a permission. Untick routes that must not be public. Check the cluster id, load-balancing policy, and destination `http://<compose-service>:8080/`.
- **Save as draft.** A validation alert lists YARP errors; fix them rather than retrying.

**Adjust.** On the API page, edit routes (match, transforms, CORS, rate limit, timeout, output cache, metadata) and the cluster (destinations, health checks, affinity, HTTP client). Use **Validate** in the route editor before saving.

**Publish.** Click **Publish** and confirm. Open APIs → **Live config** and confirm the routes appear and the dashboard shows "in sync".

**Subscriptions.** Subscriptions → **New subscription**, pick the APIs, **Create and show keys**. Material select options do not appear in accessibility snapshots; select them with `evaluate_script` clicking `mat-option`, then screenshot to confirm. If a service or client needs the key, store it in gitignored `deploy/.env`, add the empty key to `deploy/.env.example`, and say "key stored in deploy/.env as `<KEY>`". Never print a key.

**Verify.** From the SPA page with `evaluate_script`, `fetch` a proxied route with the key header `X-Blogopedia-Subscription-Key` and the session token, returning only status codes. Expect 200 with key and token, 401 `gateway.subscription_key_missing` without a key, and 401 `unauthorized` without a token on protected routes. Take a screenshot of the published API page.

**Record.** `gateway_db` is not in source control. Add the onboarding to the service's slice in the plan or tracker: API slug, public prefix, route mode, policies that differ from the default, cluster id, and subscription names. Never record keys.

### Done when

- [ ] No SQL, migration, appsettings route, or scripted management write was used
- [ ] The API uses the planned prefix and is published
- [ ] Live config shows the routes and Gateway is in sync
- [ ] A proxied call was verified
- [ ] Keys live only in gitignored local storage, and the slice records the onboarding without keys

## Postman collections

Collections live in `docs/postman/`. Read `docs/postman/README.md` and one existing folder (`gateway` is the fullest example) before writing a new one. Match their request names, test style, and variables.

### Layout

```text
docs/postman/<service>/<service>.local.postman_environment.json
docs/postman/<service>/NN-<scenario>.postman_collection.json
```

- One folder per service, named like the service (`identity-server`, `gateway`, `content`, `comment`, and so on).
- One collection per scenario, numbered in the order a person should run them. A scenario is one story, for example `02-post-publishing`, not one controller.
- One environment per service for local use. Extra environments (`docker`, `staging`) only when a real target exists.
- Schema v2.1.0. Name the collection `<Service> / <NN Scenario title>`.

### What to put in a scenario

1. Start with a cleanup request that removes leftovers from a failed earlier run. Test data uses the `postman-` prefix.
2. Create its own data, exercise the endpoints, and delete the data at the end.
3. Each request has a `Status is ...` test, and the response envelope or fields that matter. Failure cases check the `code` from the shared `{ traceId, code, message, details }` envelope.
4. Use collection-level bearer auth with `{{accessToken}}`. Use `noauth` on requests that must be anonymous.
5. Include negative cases: missing or invalid token, wrong role or permission, validation failure, conflict.
6. For eventually consistent work (for example Gateway config refresh), wait with a pre-request `setTimeout` on a variable. Do not busy-loop.
7. A test that depends on an optional variable must skip when it is missing (`pm.test.skip`), so an empty value cannot pass as a different status.

### Variables and secrets

- Base URLs come from the environment (`{{gatewayUrl}}`, `{{identityUrl}}`). Domain services are called through Gateway, so use `{{gatewayUrl}}` and the public `/api/v1/<service>` prefix.
- Tokens are shared through Postman globals: `accessToken`, `refreshToken`, `machineAccessToken`.
- Client secrets, keys, verifiers, and codes are variables of `"type": "secret"` with an empty value. Never write one into a file, a test, a README, or chat output.
- Do not paste real IDs or tokens from your run into the collection.

### Identity Server login

`docs/postman/identity-server/` is the source of the login flow. Update it when a client, scope, audience, redirect URI, claim, tenant rule, or login step changes. The browser step cannot be scripted, so the flow stays: generate the PKCE URL, sign in in the browser, paste `redirectedUrl`, exchange the code. Keep the no-`ng serve`-on-4202 warning in the README.

### After you write them

1. Validate the JSON loads, then run the touched collections with Newman when the stack is up:
   `npx newman run <collection> -e <environment> -g <globals>`. For an authenticated flow, sign in once through the browser steps above and keep the tokens in a temporary Newman globals file outside the repo. Delete it afterwards.
2. Fix wrong assertions. A collection that was not run is reported as not run.
3. Update `docs/postman/README.md` (service table, scenarios, variables).
4. Confirm no token, key, or secret is in `docs/postman` (search the files for long values and for `"type": "default"` entries that should be secret).

### Gateway write requests

The Gateway scenarios call management `POST`/`PUT`/`DELETE` only for throwaway test data they clean up. Never use a collection to onboard, publish, or subscribe a real service. Do that in the Gateway SPA portal with [Gateway onboarding](#gateway-onboarding). When a new service is onboarded, add its own folder here; do not add its routes to the Gateway collections.

### Done when

- The service folder has an environment and one collection per scenario, each with cleanup, tests, and negative cases.
- Identity login collections still match the current clients and scopes.
- Touched collections were run with Newman, or the report says they were not and why.
- The README tables are current and the folder contains no secret value.
