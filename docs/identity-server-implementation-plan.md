# Identity Server implementation plan

This tracker sits beside [`blogopedia-build-plan.md`](blogopedia-build-plan.md) and is the central status record for Identity Server work. The build plan stays the architecture and contract source. This file records Identity Server slices, what is done, what is next, and what is deferred.

## Rules

- Identity Server stays a Duende host at `src/backend/identity-server/src/IdentityServer.Host`.
- Shared logging, health, correlation, and exception handling come from `Blogopedia.Hosting` and `Blogopedia.Observability`.
- Admin staff accounts are created by the seeder. Admin SPA has no public registration.
- Persistence is Postgres only: `ids_config_db`, `ids_operational_db`, `admin_users_db`. `user_users_db` waits for the user-tenant slice.
- Admin 2FA and password-reset publish `AdminTwoFactorCodeIssued` and `AdminPasswordResetRequested`. Development still logs the plaintext code and reset URL as a local fallback.
- Identity Server pages use the shared design system (`bp-*` classes, Titillium Web). Field errors render under the input with `bp-field-error`, not in a banner.
- Account forms post with antiforgery and validate on the server. jQuery AJAX (`wwwroot/js/auth-portal.js`) avoids full page refreshes but never replaces server checks. Store access goes through ASP.NET Identity or EF parameters only.
- Every security code expires after 5 minutes and cannot be resent for 60 seconds. The server enforces the cooldown; the page timer only reflects it.
- Login 2FA, password change, phone verification, and 2FA enable/disable all use the same generated six-digit code pipeline (hashed, stored, published, and delivered by email or SMS). Authenticator apps, TOTP, and ASP.NET Identity token-provider codes are not used.
- Account Center pages require a signed-in admin-tenant session. Sensitive changes re-verify with the current password or a fresh code.
- SMS delivery goes through a pluggable `ISmsSender` in Notification Service. Mailtrap is the first provider. Identity Server never calls an SMS or email provider directly.

## Status

| Slice | Status |
|---|---|
| Admin tenant: Duende host, Postgres stores, default UI, admin login, generated 2FA codes, forgot/reset password, seeder, claims, Serilog, Jaeger | Done |
| Admin auth UX: shared design system, field errors, AJAX forms, 60-second resend cooldown | Done |
| Admin email delivery through Notification Service (Mailtrap SMTP) | Done |
| Admin Account Center: change password, phone verification, 2FA settings, SMS delivery | Done |
| User tenant login, register, and user 2FA | Pending (next) |
| Account-management write APIs | Pending |
| Gateway JWT validation and SPA OIDC | Pending |

Progress: 4 of 7 slices done.

## Done

- ~~Duende IdentityServer 8.1 with EF configuration and operational stores on Postgres~~
- ~~Official Duende default protocol pages restyled on the Blogopedia theme~~
- ~~Admin pages: `/admin/account/login`, `/admin/account/login-with-2fa`, `/admin/account/forgot-password`, `/admin/account/reset-password`, `/admin/account/logout`~~
- ~~`IdentityServer.Seeder` seeds clients, admin roles, permission maps, and bootstrap `ADMIN` and `Content-Manager` accounts; later runs migrate only~~
- ~~Admin access tokens carry `tenant`, `role`, and `permission`~~
- ~~Generated six-digit admin 2FA code, hashed, five-minute lifetime~~
- ~~`AdminTwoFactorCodeIssued` and `AdminPasswordResetRequested` events; Notification Service consumes them and sends Mailtrap email~~
- ~~Serilog `Here()` logging, OpenTelemetry traces to Jaeger, `/health`~~
- ~~Compose service and container image, host port 5100~~
- ~~Stitch auth layout (desktop and mobile) on the shared design system, Titillium Web~~
- ~~Field errors under inputs; validation summary banner removed~~
- ~~jQuery AJAX form posts with antiforgery, JSON field errors, safe redirects, non-AJAX fallback~~
- ~~60-second 2FA resend cooldown enforced on the server with a page countdown~~
- ~~Tests: admin login, 2FA, resend cooldown, forgot/reset, AJAX validation, injection-style credentials, page smoke tests~~
- ~~Admin Account Center pages: `/admin/account/manage`, `/admin/account/manage/change-password`, `/admin/account/manage/phone`, `/admin/account/manage/two-factor`~~
- ~~`AdminSecurityCodeService` unified 6-digit SHA-256 code pipeline (`Login`, `PasswordChange`, `PhoneVerify`, `TwoFactorToggle`) over `Email` and `Sms` with 5-minute expiry, 60-second cooldown, and 5-attempt invalidation~~
- ~~`AdminSecurityCodeIssued` and `AdminAccountSecurityChanged` events; Notification Service `ISmsSender` (`MailtrapSmsSender` + Development fallback), channel history, and templates~~

## Admin tenant slice

Delivered:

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

Admin 2FA is implemented in this slice even though the architecture plan originally listed two-factor authentication as deferred. The build plan now defers only user-tenant 2FA.

After a successful admin password check, Identity Server generates a six-digit code, stores a hash for five minutes, and starts the 2FA challenge. Identity Server publishes `AdminTwoFactorCodeIssued` so Notification Service can email the code. Forgot-password publishes `AdminPasswordResetRequested` with the reset URL. Publish failures are logged and do not fail login. Development also logs the plaintext code and reset URL as a local fallback. Authenticator enrollment and recovery codes are not used.

## Admin Account Center slice

Delivered: signed-in admin self-service security pages in `Areas/Admin/Pages/Account/Manage/`, backed by `AdminSecurityCodeService` and Notification Service email/SMS delivery. `/admin/account/reset-password` without a token now redirects signed-in admins to `manage/change-password`, while anonymous visitors still go to forgot-password.

### Pages

Razor Pages in `Areas/Admin/Pages/Account/Manage/`. Each page requires an authenticated admin-tenant session (`[Authorize]` with an admin-tenant policy), uses `_AuthLayout` and `bp-*` classes, renders field errors under inputs, and posts through the AJAX form handler.

| Route | Purpose |
|---|---|
| `/admin/account/manage` | Overview: name, email, phone with verified badge, 2FA status and channel, last login, password last changed |
| `/admin/account/manage/change-password` | Change password with the current password, or with a code sent to email or a verified phone |
| `/admin/account/manage/phone` | Add or update a phone number and verify it with an SMS code |
| `/admin/account/manage/two-factor` | Enable or disable 2FA and choose the Email or SMS channel |

```mermaid
flowchart LR
  Overview[ManageOverview] --> ChangePwd[ChangePassword]
  Overview --> Phone[PhoneVerify]
  Overview --> TwoFactor[TwoFactorSettings]
  ChangePwd -->|"current password"| PwdDone[PasswordUpdated]
  ChangePwd -->|"email or SMS code"| PwdDone
  Phone -->|"SMS code"| PhoneOk[PhoneConfirmed]
  TwoFactor -->|"code on channel"| TfOk[TwoFactorUpdated]
  CodeSvc[AdminSecurityCodeService] --> Events[AdminSecurityCodeIssued]
  Events --> Notify[NotificationService]
  Notify --> Email[IEmailSender]
  Notify --> Sms["ISmsSender (Mailtrap)"]
```

### Flows

Change password:

- Method 1: current password, new password, confirm. Uses `UserManager.ChangePasswordAsync`.
- Method 2: choose email or verified phone, receive a `PasswordChange` code from `AdminSecurityCodeService`, verify it, then set the new password in the same request. The server applies the password with `RemovePasswordAsync` plus `AddPasswordAsync` inside one transaction. No Identity reset token or token-provider code is generated, sent, or shown.
- Both methods apply the Identity password rules and set `PasswordChangedAt`.

Phone number:

- Enter a phone number in E.164 format. Store it as pending until verified.
- Send a `PhoneVerify` code by SMS from `AdminSecurityCodeService`, verify it, then set `PhoneNumber` and `PhoneNumberConfirmed = true` with `SetPhoneNumberAsync` and `UpdateAsync`. Do not use `GenerateChangePhoneNumberTokenAsync` or `ChangePhoneNumberAsync`.
- Changing a verified phone keeps the old number active until the new one is verified. If 2FA uses SMS, the channel moves to the new number only after verification.

Two-factor settings:

- Enable: choose Email or SMS (SMS requires a verified phone), receive a `TwoFactorToggle` code on that channel, verify, then set `TwoFactorEnabled = true` and `TwoFactorChannel`.
- Switch channel: verify a `TwoFactorToggle` code on the new channel.
- Disable: requires the current password and a `TwoFactorToggle` code on the active channel.
- Do not use `GenerateTwoFactorTokenAsync`, `VerifyTwoFactorTokenAsync`, or authenticator keys.

Login:

- `AdminSignInService` starts the 2FA challenge only when `TwoFactorEnabled` is true, and sends the code on that admin's channel.
- `login-with-2fa` shows a masked destination, for example `a***@blogopedia.dev` or `+61 *** *** 234`.

Navigation:

- Signed-in admins see an "Account center" link in the header.
- `/admin/account/reset-password` without a token sends signed-in admins to `manage/change-password`. Anonymous visitors still go to forgot-password.

### Backend design

- Generalize `Services/AdminTwoFactorCodeService.cs` into `AdminSecurityCodeService`. Every Account Center code uses the exact preparation and delivery path of the current 2FA login code:
  - Generate a six-digit code with `RandomNumberGenerator`
  - Store only a SHA-256 hash of account id, security stamp, purpose, and code as an Identity authentication token, with its expiry and `IssuedAt`
  - Verify with a fixed-time hash compare, then remove the code token
  - Publish `AdminSecurityCodeIssued` so Notification Service sends the code by email or SMS. Development also logs the code as the local fallback
  - `Purpose`: `Login`, `PasswordChange`, `PhoneVerify`, `TwoFactorToggle`
  - `Channel`: `Email`, `Sms`
  - Code tokens and `IssuedAt` scoped per purpose, so a code issued for one purpose never satisfies another
  - 5-minute expiry, 60-second resend cooldown, invalidate after 5 failed attempts
  - Pending phone number stored as an authentication token until verified
- No authenticator apps, TOTP, recovery codes, or ASP.NET Identity token-provider codes (`GenerateTwoFactorTokenAsync`, `GenerateChangePhoneNumberTokenAsync`, `GeneratePasswordResetTokenAsync`) in Account Center flows. Forgot-password keeps its existing emailed reset link.
- `Identity/AdminUser.cs`: add `TwoFactorChannel` and `PasswordChangedAt`. EF migration `AddAdminAccountSecurity` in `admin_users_db`. Existing admins default to `TwoFactorEnabled = true` and channel `Email`, so current behavior does not change.
- After a password or 2FA change: `UpdateSecurityStampAsync`, re-sign the current session, and publish `AdminAccountSecurityChanged` for a security-notice email.
- Safety: antiforgery on every POST, server-side validation, ASP.NET Identity or EF parameterized calls only, and `Here()` logs that never include codes or passwords outside the Development fallback.

### Contracts

Additive events in `Blogopedia.Contracts/Events`:

- `AdminSecurityCodeIssued { EventId, OccurredAt, CorrelationId, AccountId, Tenant, Purpose, Channel, Email?, PhoneNumber?, DisplayName, Code, ExpiresAt }`
- `AdminAccountSecurityChanged { EventId, OccurredAt, CorrelationId, AccountId, Tenant, Change, Email }` where `Change` is `PasswordChanged`, `PhoneVerified`, `TwoFactorEnabled`, `TwoFactorDisabled`, or `TwoFactorChannelChanged`

`AdminTwoFactorCodeIssued` stays unchanged for the existing email login consumer.

### Notification Service

- `NotificationService.Application/Abstractions/ISmsSender.cs`
- `NotificationService.Infrastructure/Sms/MailtrapSmsSender.cs`, configured through `SmsOptions` (supports Mailtrap Sandbox SMTP SMS capture using Mailtrap credentials, configurable HTTP endpoint/token, and `DevelopmentLoggingSmsSender` fallback when unconfigured in Development, since Mailtrap's platform API is email-only)
- Development logging SMS sender as a fallback when Mailtrap SMS is not configured
- `AdminSecurityCodeIssuedConsumer` routes by `Channel` to email or SMS. `AdminAccountSecurityChangedConsumer` sends the security-notice email
- SMS text templates and new email templates beside the existing ones; history records the delivery channel

### Todos

- [x] ~~Add `AdminSecurityCodeIssued` and `AdminAccountSecurityChanged` to `Blogopedia.Contracts`~~
- [x] ~~Generalize `AdminTwoFactorCodeService` into `AdminSecurityCodeService` with purpose, channel, and attempt limit, keeping the existing code generation, hashing, and publish path for every purpose~~
- [x] ~~Add `TwoFactorChannel` and `PasswordChangedAt` to `AdminUser`, plus migration `AddAdminAccountSecurity`~~
- [x] ~~Add the admin-tenant authorization policy for Account Center pages~~
- [x] ~~Build `/admin/account/manage` overview~~
- [x] ~~Build `/admin/account/manage/change-password` with current-password and code methods~~
- [x] ~~Build `/admin/account/manage/phone` with SMS verification~~
- [x] ~~Build `/admin/account/manage/two-factor` with enable, switch channel, and disable~~
- [x] ~~Make admin login honor `TwoFactorEnabled` and `TwoFactorChannel`, with masked destination~~
- [x] ~~Redirect signed-in admins from token-less reset-password to change-password; add the "Account center" nav link~~
- [x] ~~Security stamp refresh, session re-sign, and `AdminAccountSecurityChanged` publish after changes~~
- [x] ~~Notification Service: `ISmsSender`, `MailtrapSmsSender`, Development fallback, channel routing, templates~~
- [x] ~~Tests: each page's validation and AJAX errors, code expiry, cooldown, attempt limit, unauthorized access, login with 2FA disabled, SMS channel~~
- [x] ~~Rebuild the container and check desktop and mobile layouts in the browser~~

## Deferred

- User tenant store, `/user/account/**`, register, and user 2FA
- Account-event publishing beyond admin security-code, password-reset, and security-change events
- Full machine-client secret catalog
- Account-management write APIs, including ADMIN-initiated reset
- Gateway JWT validation and forwarded identity headers
- Admin SPA and User SPA OIDC wiring
- Authenticator apps and recovery codes
- Production certificate and Duende license key
