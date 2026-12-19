---
name: blogopedia-gateway-onboarding
description: Onboards Blogopedia domain service APIs into the YARP Gateway (import from OpenAPI, routes, clusters, auth policies, publish, subscriptions) through the Gateway SPA portal in the browser with the Chrome DevTools MCP, never through SQL, appsettings, or scripted management API writes. Use when a service API is added, changed, or needs to be exposed through Gateway, when routes or clusters need editing, or when a caller needs a subscription key.
---

# Blogopedia gateway onboarding

Gateway routes, clusters, and subscriptions are data in `gateway_db`, managed from the Gateway SPA. Drive the SPA with the `user-chrome-devtools` MCP. The background refresh job loads published config into YARP within `Gateway:ConfigRefresh:IntervalSeconds` (10 by default).

## Hard rule

Never create or change Gateway APIs, routes, clusters, or subscriptions by SQL, migrations, seed code, Gateway `appsettings*.json` routes, compose files, or scripted `POST`/`PUT`/`DELETE` calls to `/api/v1/gateway/**`. Read-only management API calls are fine for verification.

## Before the browser

1. Read the routing contract in `docs/blogopedia-build-plan.md`. Use the planned public prefix (`/api/v1/content`, `/api/v1/media`, ...). Do not invent prefixes; if the plan has none, stop and ask.
2. Confirm the service exposes its OpenAPI JSON at `http://<compose-service>:8080/openapi/v1.json` and that `docker ps` shows the service, `blogopedia-gateway-1`, `blogopedia-gateway-spa-1`, and `blogopedia-identity-server-1` healthy.
3. Confirm the service host is in `Gateway:OpenApiImport:AllowedHosts`. Adding a planned compose service name there is a normal code change; it is the SSRF guard, not onboarding data.
4. Check the APIs list in the portal first. If the API already exists, use **Re-import** on its page instead of importing again.

## Portal workflow

```
- [ ] Sign in as gateway-admin with 2FA
- [ ] Import from OpenAPI and review the draft
- [ ] Save as draft, then adjust routes and cluster
- [ ] Publish and verify Live config
- [ ] Create subscriptions for callers, if any
- [ ] Verify a proxied call
- [ ] Record the onboarding in the owning slice
```

**Sign in.** `list_pages`, then `navigate_page` to `http://localhost:${GATEWAY_SPA_PORT}` (read the port from `deploy/.env`, default 4202). The SPA redirects to `/admin/account/login`. Use `gateway-admin` / `Blogopedia-Gateway-1!`. Read only the 2FA code:

```bash
docker logs blogopedia-identity-server-1 2>&1 | rg -o "purpose Login channel \w+: \d{6}" | tail -1
```

**Import.** APIs → **Import from OpenAPI**.

- Source document: OpenAPI URL, name, slug, route mode (`Operation` for per-operation routes and policies, `Prefix` for one catch-all route), the planned public prefix, and the default auth policy.
- Review draft: check every route's path and policy. Import suggests `anonymous` for `security: []`, `tenant:admin` for `/admin/` paths, and the default policy otherwise. Set `tenant:<tenant>|perm:<permission>` where the plan requires a permission. Untick routes that must not be public. Check the cluster id, load-balancing policy, and destination `http://<compose-service>:8080/`.
- **Save as draft.** A validation alert lists YARP errors; fix them rather than retrying.

**Adjust.** On the API page, edit routes (match, transforms, CORS, rate limit, timeout, output cache, metadata) and the cluster (destinations, health checks, affinity, HTTP client). Use **Validate** in the route editor before saving.

**Publish.** Click **Publish** and confirm. Open APIs → **Live config** and confirm the routes appear and the dashboard shows "in sync".

**Subscriptions.** Subscriptions → **New subscription**, pick the APIs, **Create and show keys**. Material select options do not appear in accessibility snapshots; select them with `evaluate_script` clicking `mat-option`, then screenshot to confirm. If a service or client needs the key, store it in gitignored `deploy/.env`, add the empty key to `deploy/.env.example`, and say "key stored in deploy/.env as `<KEY>`". Never print a key.

**Verify.** From the SPA page with `evaluate_script`, `fetch` a proxied route with the key header `X-Blogopedia-Subscription-Key` and the session token, returning only status codes. Expect 200 with key and token, 401 `gateway.subscription_key_missing` without a key, and 401 `unauthorized` without a token on protected routes. Take a screenshot of the published API page.

**Record.** `gateway_db` is not in source control. Add the onboarding to the service's slice in the plan or tracker: API slug, public prefix, route mode, policies that differ from the default, cluster id, and subscription names. Never record keys.

## Done when

- [ ] No SQL, migration, appsettings route, or scripted management write was used
- [ ] The API uses the planned prefix and is published
- [ ] Live config shows the routes and Gateway is in sync
- [ ] A proxied call was verified
- [ ] Keys live only in gitignored local storage, and the slice records the onboarding without keys
