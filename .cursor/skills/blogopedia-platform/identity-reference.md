# Identity console reference

Base URL: `http://localhost:5100`. All pages need the `identity-admin` session. Writes also need the step-up unlock.

## Pages and form fields

| Page | Route | Fields |
|---|---|---|
| Admin login | `/admin/account/login` | `Input.Username`, `Input.Password` |
| Login 2FA | `/admin/account/login-with-2fa` | `Input.Code` |
| Overview and unlock | `/admin/identity` | `UnlockInput.Code`; **Send code** is `[data-resend]`; **Lock now** relocks |
| API scopes | `/admin/identity/api-scopes` | `Input.Name`, `Input.DisplayName`, `Input.Description`, `Input.UserClaims` (one per line), `Input.Enabled`, `Input.ShowInDiscoveryDocument`, `Input.Required`, `Input.Emphasize` |
| API scope edit | `/admin/identity/api-scopes/{id}` | Same as create except `Input.Name` is read-only; delete with `DeleteInput.ConfirmName` |
| API resources | `/admin/identity/api-resources` | `Input.Name` (the audience), `Input.DisplayName`, `Input.Description`, `Input.Scopes` (checkbox values), `Input.UserClaims`, `Input.Enabled`, `Input.ShowInDiscoveryDocument`, `Input.RequireResourceIndicator` |
| Identity resources | `/admin/identity/identity-resources` | Same shape as API scopes |
| Clients | `/admin/identity/clients` | List only; **New client** link |
| New client | `/admin/identity/clients/new` | `Input.Template` (radio), `Input.ClientId`, `Input.ClientName`, `Input.Tenant` (`admin`, `user`, or empty), `Input.Description`, `Input.RedirectUris`, `Input.PostLogoutRedirectUris` (one per line), `Input.AllowedScopes` (checkbox values), `Input.AllowOfflineAccess`, `Input.SecretDescription` |
| Client edit | `/admin/identity/clients/{id}` | `Settings.*` (`ClientName`, `Description`, `Tenant`, `Enabled`, `RequireClientSecret`, `RequireConsent`, `GrantTypes`, `AllowedScopes`, `RedirectUris`, `PostLogoutRedirectUris`, `AllowedCorsOrigins`, `AllowOfflineAccess`, `AccessTokenType`, the lifetimes, `RefreshTokenUsage`, `RefreshTokenExpiration`); secrets with `SecretInput.Description` and `SecretInput.ExpiresInDays`; **Revoke** per secret; delete with `DeleteInput.ConfirmName` |

Deletes require typing the exact name or client id. The page CSP blocks browser `confirm()` dialogs, so there is no dialog to accept.

## Client templates

| Need | Template | Grant | Secret | Tenant | Scopes |
|---|---|---|---|---|---|
| Angular SPA | `spa` | Authorization code + PKCE | None | `admin` or `user` | OIDC scopes, `blogopedia.api`, refresh tokens via the toggle |
| Mobile or desktop app | `native` | Authorization code + PKCE | None | `user` | Same as SPA; loopback or reverse-domain redirect |
| Server-rendered web app | `web` | Authorization code + PKCE | Yes | `admin` or `user` | OIDC scopes and user API scopes |
| Service or worker | `machine` | Client credentials | Yes | Empty | Only the `*.internal` scopes it needs |

Planned ids: `Blogopedia.Contracts.Constants.Clients` (`svc-*`, `worker-*`, `blogopedia-*`). Planned scopes: `Blogopedia.Contracts.Constants.Scopes` and the build plan's scope list.

## Validation rules the server enforces

- Grants offered: authorization code, client credentials, device code. Implicit, hybrid, and password grants are rejected.
- Public clients: no client credentials, no secret, no `*.internal` scope, one-time refresh tokens.
- Authorization code clients: at least one exact redirect URI and a tenant.
- Machine-only clients: no tenant, no identity scopes, no `blogopedia.api`, no refresh tokens, no redirect, logout, or CORS URIs.
- Redirect URIs: absolute, no wildcard or fragment, `https`, `http` only on `localhost` / loopback, reverse-domain private scheme only for native apps. CORS origins are bare origins such as `http://localhost:4300`.
- Lifetimes in seconds: access 60–86400, identity 60–3600, authorization code 30–600, refresh 0–7776000, sliding ≤ absolute.
- Names: scopes and resources match `^[a-z][a-z0-9._:-]{1,199}$`; client ids match `^[a-z0-9][a-z0-9._-]{2,99}$`. Both are immutable after create.
- Seeded entries can be edited but not deleted or disabled. Scopes in use cannot be deleted. A confidential client keeps at least one active secret.
- Secret expiry: 1–730 days or none.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| 404 on `/admin/identity` | `IdentityAdmin:Enabled` is false | Run Identity Server in Development; do not flip the flag in code for production |
| Access denied | Signed in as `admin` or `manager` | Log out and sign in as `identity-admin` |
| "Editing is locked" | No unlock, or 10 minutes passed | Send code and unlock again |
| "Resend code in Ns" | 60-second cooldown | Wait, then send again |
| No code in logs | Container restarted after issue, or not Development | Click **Send code** again and read the newest line |
| Saved SPA fails on refresh token usage | Older seeded row uses `ReUse` | Choose "One-time use (rotate)" and save |
