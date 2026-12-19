---
name: blogopedia-identity-config
description: Registers and changes Blogopedia Identity Server configuration (clients, grant types, scopes, API resources, identity resources, redirect and CORS URIs, token lifetimes, client secrets) through the Identity console in the browser with the Chrome DevTools MCP, never through code. Use when a service, worker, Gateway, SPA, or mobile client needs a client_id, scope, audience, secret, redirect URI, or token setting, or when work would otherwise touch IdentityCatalog, the seeder, IdentityClientOptions, or ids_config_db.
---

# Blogopedia identity config

Identity Server configuration for new work is data in `ids_config_db`, managed from the Identity console at `http://localhost:5100/admin/identity`. Drive that console with the `user-chrome-devtools` MCP. Field names, templates, and validation rules are in [reference.md](reference.md).

## Hard rule

Never add or change clients, scopes, resources, grants, URIs, lifetimes, or secrets by:

- Editing `IdentityCatalog`, `IdentitySeeder`, `IdentityClientOptions`, or Identity Server / Seeder `appsettings*.json`
- Writing EF migrations, SQL, `psql`, or pgAdmin changes against `ids_config_db`
- Calling `IdentityConfigurationService` or `ConfigurationDbContext` from scripts, startup code, or hosted services
- Hardcoding a client secret in source, `appsettings*.json`, Dockerfiles, compose files, tests, or docs

`IdentityCatalog` stays the seeded baseline. Change it only when the user explicitly asks to change the baseline.

Integration tests may create `test-`-prefixed entries through the console and must delete them afterwards, following `IdentityConsoleTests`. Tests never create the entries a real service depends on.

## Before the browser

1. Read `docs/blogopedia-build-plan.md` ("Authentication and token model") and `Blogopedia.Contracts` `Clients` and `Scopes`. Use the planned `client_id`, scope, and audience names. Do not invent new ones; if the plan has no name for what you need, stop and ask.
2. Confirm the stack is up: `docker ps` shows `blogopedia-identity-server-1` healthy. The console only exists when `IdentityAdmin:Enabled` is true (Development). A 404 on `/admin/identity` means the flag is off.
3. Decide the entries, in this order: API scope, then API resource (audience) that includes it, then client.

## Console workflow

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

**Read codes.** Development logs every security code. Read only the code:

```bash
docker logs blogopedia-identity-server-1 2>&1 | rg -o "purpose Login channel \w+: \d{6}" | tail -1
docker logs blogopedia-identity-server-1 2>&1 | rg -o "purpose IdentityConfigChange channel \w+: \d{6}" | tail -1
```

When Identity Server runs with `dotnet run`, read the same line from its console output. Do not query `AspNetUserTokens` or brute-force code hashes.

**Unlock.** On any console page, click the unlock card's **Send code** button (`[data-resend]`), read the `IdentityConfigChange` code, fill `UnlockInput.Code`, and click **Unlock editing**. The unlock lasts 10 minutes for this browser session. "Editing is locked" means unlock again. Resend has a 60-second cooldown; five wrong codes void the code.

**Edit.** Use the pages and fields in [reference.md](reference.md). Prefer `fill_form` and `click` from a `take_snapshot`. Forms post with AJAX; a successful save navigates, which can end an `evaluate_script` call with "Execution context was destroyed". That is expected; take a snapshot or screenshot of the new page. Field errors render under each input; read and fix them rather than retrying blindly.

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

## Done when

- [ ] No code, migration, seed, or appsettings change was used to create identity configuration
- [ ] Entries use names from the plan and `Blogopedia.Contracts`
- [ ] Any secret lives only in gitignored local storage, with the empty key in `.env.example`
- [ ] The client was verified (token request or saved-page check)
- [ ] The slice records the console entries without secret values
