# Identity Server implementation plan

This tracker sits beside [`blogopedia-build-plan.md`](blogopedia-build-plan.md). The build plan stays the architecture and contract source. This file records Identity Server slices, what is done, and what is deferred.

## Rules

- Identity Server stays a Duende host at `src/backend/identity-server/src/IdentityServer.Host`.
- Shared logging, health, correlation, and exception handling come from `Blogopedia.Hosting` and `Blogopedia.Observability`.
- Admin staff accounts are created by the seeder. Admin SPA has no public registration.
- Persistence is Postgres only: `ids_config_db`, `ids_operational_db`, `admin_users_db`. `user_users_db` waits for the user-tenant slice.
- Admin 2FA and password-reset now publish `AdminTwoFactorCodeIssued` and `AdminPasswordResetRequested`. Development still logs the plaintext code and reset URL as a local fallback.

## Status

| Slice | Status |
|---|---|
| Admin tenant: Duende host, Postgres stores, default UI, admin login, generated 2FA codes, forgot/reset password, seeder, claims, Serilog, Jaeger | Done |
| User tenant login, register, and user 2FA | Pending |
| Account-management write APIs | Pending |
| Gateway JWT validation and SPA OIDC | Pending |

## Admin tenant slice

Deliver:

- Duende IdentityServer 8.1 with EF configuration and operational stores
- Official Duende default protocol pages
- Admin pages under `Areas/Admin`:
  - `/admin/account/login`
  - `/admin/account/login-with-2fa`
  - `/admin/account/forgot-password`
  - `/admin/account/reset-password`
  - `/admin/account/logout`
- `IdentityServer.Seeder` migrates stores and seeds clients, admin roles, permission maps, and bootstrap `ADMIN` and `Content-Manager` accounts. After those rows exist, later seeder runs migrate only and leave existing data unchanged
- Admin access tokens carry `tenant`, `role`, and `permission`
- Structured auth logs and OpenTelemetry traces to Jaeger
- Identity Server pages use the shared green design-system theme, including the home page

Admin 2FA is implemented in this slice even though the architecture plan still lists two-factor authentication as deferred. That architecture note stays unchanged; this tracker records the slice decision.

After a successful admin password check, Identity Server generates a six-digit code, stores a hash for five minutes, and starts the 2FA challenge. Identity Server publishes `AdminTwoFactorCodeIssued` so Notification Service can email the code. Forgot-password publishes `AdminPasswordResetRequested` with the reset URL. Publish failures are logged and do not fail login. Development also logs the plaintext code and reset URL as a local fallback. Authenticator enrollment and recovery codes are not used.

## Deferred

- User tenant store, `/user/account/**`, register, and user 2FA
- Account-event publishing beyond admin 2FA and password-reset email events
- Full machine-client secret catalog
- Account-management write APIs, including ADMIN-initiated reset
- Gateway JWT validation and forwarded identity headers
- Admin SPA and User SPA OIDC wiring
- Production certificate and Duende license key
