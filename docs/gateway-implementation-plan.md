# Gateway implementation plan

This tracker sits beside [`blogopedia-build-plan.md`](blogopedia-build-plan.md). The build plan stays the architecture and contract source. This file records Gateway control-plane slices, what is done, and what is deferred.

## Rules

- Gateway stays at `src/backend/gateway/src/Gateway.Api`, a host project. It keeps the host folders (`Controllers/V1`, `Contracts/V1`, `Services`, `Data`, `Validators`, `Mapping`, `Errors`, `Clients`, `Configuration`, `OpenApi/Examples/V1`).
- YARP routes, clusters, and subscriptions live in `gateway_db`. Nothing in `appsettings` defines a proxied route.
- The management API is `/api/v1/gateway/**`. It needs an admin-tenant token with a `gateway-*` permission. Machine tokens and user-tenant tokens are rejected.
- Subscription keys are shown once on create or regenerate. Gateway stores only a SHA-256 hash and the last four characters. The Gateway SPA never puts a key into NgRx state or actions.
- Identity Server clients and scopes are created in the Identity console (`/admin/identity`) through the Chrome DevTools MCP, never through code, seed data, or SQL.
- No Redis in this slice. Rate limiting and output cache are in-memory for one Gateway instance.
- Shared logging, OpenAPI, envelopes, and middleware come from `Blogopedia.Hosting`, `Blogopedia.Observability`, and `Blogopedia.Contracts`.

## Status

| Slice | Status |
|---|---|
| Contracts and Identity Server: `Gateway-Admin` role, `gateway-*` permissions, `blogopedia-gateway-spa` constant, tenant-based login redirect | Done |
| Gateway foundation: YARP, JWT bearer, dynamic authorization policy provider, named CORS, rate limiter, timeout, and output-cache policies | Done |
| `gateway_db` schema, EF Core migrations, repositories | Done |
| Config refresh job: polls `config_state`, validates, swaps YARP config and the subscription key store | Done |
| Subscription key middleware and error codes | Done |
| Management API: APIs, routes, clusters, subscriptions, policies, config status, effective config, validate | Done |
| OpenAPI import: preview, save, re-import diff, `Operation` and `Prefix` route modes, allow-listed hosts | Done |
| `blogopedia-gateway-spa` client in the Identity console | Done |
| Gateway SPA (`src/webapps/gateway-spa`) | Done |
| Compose: `gateway_db`, Gateway auth env, `gateway-spa` service | Done |
| `Gateway.Tests`: unit and integration | Done |

## How config reaches YARP

1. A management write changes `gateway_db` and bumps `config_state.version` in the same transaction.
2. `GatewayConfigRefreshService` polls `config_state` every `Gateway:ConfigRefresh:IntervalSeconds` (10 by default).
3. When the version changed, it loads published APIs with enabled routes, builds YARP `RouteConfig` and `ClusterConfig`, and validates them.
4. On success it updates the `InMemoryConfigProvider` and the subscription key store. On failure it keeps the last good config and records the error on `GET config/status`.

Route authorization policies are `anonymous`, `default`, or `tenant:<tenant>|perm:<permission>`. YARP reserves `anonymous` and `default`, so the Gateway policy provider never registers them by name. YARP maps `default` to the provider's default policy, a user token with a subject.

## OpenAPI import

- `POST apis/import/preview` fetches the document from an allow-listed host (`Gateway:OpenApiImport:AllowedHosts`, compose service names, plus `localhost` in Development) with a timeout and size cap, and returns a draft API, cluster, and routes. Nothing is stored.
- The SPA lets the user edit the draft, then `POST apis/import` saves it as a `Draft` API. Publishing is a separate step.
- `POST apis/{id}/reimport` compares the document with stored routes and can add the new ones. Removed operations are reported, not deleted.

## Identity console entries

Registered through the Identity console. No secret exists for this public client.

| Setting | Value |
|---|---|
| Client id | `blogopedia-gateway-spa` |
| Client type | Public, no client secret |
| Grant | `authorization_code` with PKCE required |
| Property | `tenant = admin` |
| Scopes | `openid`, `profile`, `email`, `roles`, `permissions`, `blogopedia.api`, `offline_access` |
| Redirect URIs | `http://localhost:4202/auth/callback`, `http://localhost:4302/auth/callback` |
| Post-logout redirect URIs | `http://localhost:4202`, `http://localhost:4302` |
| CORS origins | `http://localhost:4202`, `http://localhost:4302` |
| Access token lifetime | 3600 seconds |
| Consent | Not required |

Port 4202 is the `ng serve` port and the compose default (`GATEWAY_SPA_PORT`). Port 4302 is the remapped local compose port.

The seeded bootstrap account `gateway-admin@blogopedia.dev` holds `Gateway-Admin`. Its password comes from seed configuration, not this file.

## Compose

- `deploy/postgres/init/01-create-databases.sql` creates `gateway_db` on a fresh volume. Gateway also migrates it on startup (`Gateway:Database:MigrateOnStartup`).
- Gateway uses `http://identity-server:8080` as its authority and accepts the browser-facing issuer `http://localhost:${IDENTITY_SERVER_PORT}`.
- `gateway-spa` is an nginx image on `blogopedia-edge`. It proxies `/api/` to `gateway:8080`, so the browser makes same-origin API calls.
- `AUTOMAPPER_LICENSE_KEY` is optional and stays out of source control.

## Tests

`src/backend/gateway/tests/Gateway.Tests` runs with `dotnet test --filter "Category!=E2E"`.

- `Unit/`: OpenAPI route generation in both modes, policy names and the policy provider, key hashing, the subscription key store, validators, and AutoMapper configuration.
- `Integration/`: a `WebApplicationFactory` host on `gateway_tests_db` in the compose Postgres (dropped at the start of each run) and a loopback upstream service. Tests import, publish, refresh, subscribe, and proxy, then cover missing, unknown, wrong-API, and suspended keys, anonymous and default route policies, and management API rejection of user-tenant, permissionless, and machine tokens.
- Test tokens are signed with a per-run key that only the test host trusts. No Identity Server client or secret is involved.

## Deferred

- Multi-instance Gateway: distributed rate limiting and output cache, and push-based config change notification instead of polling
- Subscription usage metrics, quotas, and per-subscription rate limits
- Self-service subscription requests from the User SPA
- Onboarding the domain services' production routes (each service is imported once its API exists)
- GitHub Actions workflows. When they are added, `blogopedia-gateway-spa` joins the container validate and Docker Hub matrices with the other images
