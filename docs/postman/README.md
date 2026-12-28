# Postman collections

Manual-test collections for the Blogopedia APIs. Each service has its own folder. Inside it, each scenario is its own collection, and one environment file holds that service's variables.

```text
docs/postman/
  <service>/
    <service>.local.postman_environment.json
    NN-<scenario>.postman_collection.json
```

| Service | Environment | Scenarios |
| --- | --- | --- |
| `identity-server` | `identity-server.local` | `01-discovery-and-health`, `02-machine-token`, `03-admin-login-authorization-code-pkce`, `04-user-register-confirm-signin`, `05-user-web-login-authorization-code`, `06-user-optional-2fa-pages` |
| `gateway` | `gateway.local` | `01-config-status-and-policies`, `02-import-and-publish-api`, `03-api-routes-and-clusters`, `04-subscriptions-and-keys`, `05-subscribe-and-call-through-gateway`, `06-management-access-control` |
| `media` | `media.local` | `01-upload-complete-and-read`, `02-failure-scenarios` |

Media scenario `01` uploads an Avatar through Gateway `/media/**` with `Api-Version: v1`, PUTs `fixtures/postman-avatar.png` to the Azurite write SAS, completes, waits for `Ready`, then reads the file and thumbnail redirects. A confirmed Reader token is enough. Cover and attachment uploads need `Content-Creator`. Scenario `02` covers the public failure cases a Reader can exercise, including Cover and attachment `403`. Set the global `otherUserAccessToken` to a different user to run the ownership cases, and `authorAccessToken` to a `Content-Creator` to run the attachment access cases. Those cases are skipped when the token is missing. Set `subscriptionKey` locally; it stays empty in the committed environment. Run Newman with `--working-dir docs/postman/media` so the PNG fixture resolves, and `--ignore-redirects` so the file and thumbnail `302` responses stay visible.

Files use Postman collection schema v2.1.0 and import into Postman or run with Newman.

## Import and run

1. In Postman, import the folder `docs/postman/<service>`. Pick the `*.local` environment in the top right.
2. Start the stack (`deploy/docker-compose.yml` with the override). Identity Server is on `5100`, Gateway on `5000`.
3. Run one scenario with the Collection Runner (keep the order) or request by request.

With Newman:

```bash
npx newman run docs/postman/gateway/01-config-status-and-policies.postman_collection.json \
  -e docs/postman/gateway/gateway.local.postman_environment.json -g globals.json
```

## Signing in (Identity Server)

Gateway management calls need a user token for a `Gateway-Admin` account. Run `identity-server/03-admin-login-authorization-code-pkce` once:

1. Run request 1. It creates `codeVerifier`, `oauthState` and `authorizeUrl` in the environment.
2. Open `authorizeUrl` in a browser and sign in with your staff account. Enter the 2FA code from the Mailtrap Local inbox at `http://127.0.0.1:3550`. Security codes are never written to Identity Server logs.
3. The browser then fails to open `http://localhost:4202/auth/callback?code=...`. That is expected, because nothing is served on `4202`. **Do not run `ng serve` on 4202**, or the SPA will consume the one-time code. Copy the full URL from the address bar, or from the failed request in DevTools.
4. Paste it into the environment variable `redirectedUrl`, then run requests 3 to 7: read the code, exchange it, call userinfo, refresh, revoke.

The tokens are written to Postman **globals** (`accessToken`, `refreshToken`) so every collection and environment sees them. The access token is short lived. Run request 6 to refresh it, or repeat the login. Request 7 revokes the refresh token, so skip it while you still want to use it.

For the service-to-service token (`02-machine-token`), set `machineClientId` and `machineClientSecret` in the environment. Take the secret from your local secret storage. It is stored as a secret-type variable and stays empty in these files. The result goes to the global `machineAccessToken`.

User-tenant registration (`04-user-register-confirm-signin`) creates a `postman-` Reader, refuses sign-in until the email is confirmed, then confirms from the Development log link and signs in. Open register with the User web `returnUrl`. The confirmation link keeps a signed `rid` ticket so sign-in returns through User web `/auth/login` instead of Identity `/`. Copy that confirmation URL into `confirmationUrl`. Set `userPassword` locally; it stays empty in the committed environment.

User web login (`05-user-web-login-authorization-code`) uses the confidential `blogopedia-user-web` client. Set `userWebClientSecret` locally. Open `userWebAuthorizeUrl`, sign in with a confirmed user-tenant account, paste the callback URL into `userWebRedirectedUrl`, then exchange the code. Stop User web on `4301` while exchanging a pasted code so the app does not consume it. User 2FA is optional; when it is enabled, enter the code from the Mailtrap Local inbox. Security codes are never written to Identity Server logs.

Optional user 2FA pages (`06-user-optional-2fa-pages`) check that `/user/account/login-with-2fa`, phone, and two-factor settings stay behind the user login when no session is present.

## Variables

| Variable | Where | Purpose |
| --- | --- | --- |
| `identityUrl`, `clientId`, `redirectUri`, `scope` | Identity environment | Public issuer and the `blogopedia-gateway-spa` PKCE client |
| `userEmail`, `userPassword`, `confirmationUrl` | Identity environment | User-tenant Reader used by scenario 04. The password and confirmation URL stay empty or secret in the committed file |
| `userWebClientId`, `userWebClientSecret`, `userWebRedirectUri` | Identity environment | Confidential User web client. The secret stays empty in the committed file |
| `userWebCodeVerifier`, `userWebOauthState`, `userWebAuthorizeUrl`, `userWebRedirectedUrl`, `userWebAuthCode` | Identity environment | Temporary PKCE state for the User web login |
| `machineClientId`, `machineClientSecret`, `machineScope` | Identity environment | Client credentials login. The secret is never committed |
| `codeVerifier`, `oauthState`, `authorizeUrl`, `redirectedUrl`, `authCode` | Identity environment | Temporary PKCE state |
| `accessToken`, `refreshToken`, `machineAccessToken` | Globals | Tokens shared by all collections. Collections use `{{accessToken}}` as bearer auth |
| `gatewayUrl`, `importOpenApiUrl`, `refreshWaitMs` | Gateway environment | Gateway base URL, the OpenAPI document used by the import scenarios (it must be in `Gateway:OpenApiImport:AllowedHosts`), and the pause that lets the config refresh job publish changes |
| `subscriptionKey` | Gateway environment (secret) | A key created by scenario 05. Kept only for the run |
| `otherUserAccessToken`, `authorAccessToken` | Globals | Optional tokens for the Media ownership and attachment cases |
| `mediaId`, `attachmentId`, `uploadUrl` | Media environment | Temporary SAS upload state. The write URL is an Azurite address, not a Gateway route |
| `subscriptionKey` | Media environment (secret) | Gateway subscription key for Media Service. Stays empty in the committed file. Required on every Gateway call |

Never commit tokens, keys, client secrets, or a Postman export that contains them. The environment files in this folder hold only non-secret defaults. Clear the secret variables when you are done.

## Scenarios and test data

- Each scenario starts by removing leftovers from an earlier failed run, then creates its own test data and deletes it at the end. Test records use the slug or name prefix `postman-`.
- Gateway changes reach the proxy after the refresh job runs (10 seconds by default). Scenarios 02 and 05 wait `refreshWaitMs` before they check the live routes.
- `06-management-access-control` skips the service-token check until `machineAccessToken` exists.

## Collections are for testing, not onboarding

The Gateway scenarios write to the management API, but only to throwaway test records. **Onboarding a real service API, route, cluster or subscription still happens in the Gateway SPA portal** (`.cursor/skills/blogopedia-platform/SKILL.md#gateway-onboarding`). Do not use these collections to publish a real service.

## Keeping them current

After finishing a feature or service, add or update the matching folder here, following `.cursor/skills/blogopedia-platform/SKILL.md#postman-collections`.
