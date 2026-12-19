---
name: blogopedia-postman
description: Creates and updates the Blogopedia Postman collections and environments in docs/postman, split by service and by scenario, including the Identity Server login flow. Use after finishing any feature, endpoint, auth change, or service, and whenever an API contract, route, scope, client, or login step changes.
---

# Blogopedia Postman collections

Collections live in `docs/postman/`. Read `docs/postman/README.md` and one existing folder (`gateway` is the fullest example) before writing a new one. Match their request names, test style, and variables.

## Layout

```text
docs/postman/<service>/<service>.local.postman_environment.json
docs/postman/<service>/NN-<scenario>.postman_collection.json
```

- One folder per service, named like the service (`identity-server`, `gateway`, `content`, `comment`, and so on).
- One collection per scenario, numbered in the order a person should run them. A scenario is one story, for example `02-post-publishing`, not one controller.
- One environment per service for local use. Extra environments (`docker`, `staging`) only when a real target exists.
- Schema v2.1.0. Name the collection `<Service> / <NN Scenario title>`.

## What to put in a scenario

1. Start with a cleanup request that removes leftovers from a failed earlier run. Test data uses the `postman-` prefix.
2. Create its own data, exercise the endpoints, and delete the data at the end.
3. Each request has a `Status is ...` test, and the response envelope or fields that matter. Failure cases check the `code` from the shared `{ traceId, code, message, details }` envelope.
4. Use collection-level bearer auth with `{{accessToken}}`. Use `noauth` on requests that must be anonymous.
5. Include negative cases: missing or invalid token, wrong role or permission, validation failure, conflict.
6. For eventually consistent work (for example Gateway config refresh), wait with a pre-request `setTimeout` on a variable. Do not busy-loop.
7. A test that depends on an optional variable must skip when it is missing (`pm.test.skip`), so an empty value cannot pass as a different status.

## Variables and secrets

- Base URLs come from the environment (`{{gatewayUrl}}`, `{{identityUrl}}`). Domain services are called through Gateway, so use `{{gatewayUrl}}` and the public `/api/v1/<service>` prefix.
- Tokens are shared through Postman globals: `accessToken`, `refreshToken`, `machineAccessToken`.
- Client secrets, keys, verifiers, and codes are variables of `"type": "secret"` with an empty value. Never write one into a file, a test, a README, or chat output.
- Do not paste real IDs or tokens from your run into the collection.

## Identity Server login

`docs/postman/identity-server/` is the source of the login flow. Update it when a client, scope, audience, redirect URI, claim, tenant rule, or login step changes. The browser step cannot be scripted, so the flow stays: generate the PKCE URL, sign in in the browser, paste `redirectedUrl`, exchange the code. Keep the no-`ng serve`-on-4202 warning in the README.

## After you write them

1. Validate the JSON loads, then run the touched collections with Newman when the stack is up:
   `npx newman run <collection> -e <environment> -g <globals>`. For an authenticated flow, sign in once through the browser steps above and keep the tokens in a temporary Newman globals file outside the repo. Delete it afterwards.
2. Fix wrong assertions. A collection that was not run is reported as not run.
3. Update `docs/postman/README.md` (service table, scenarios, variables).
4. Confirm no token, key, or secret is in `docs/postman` (search the files for long values and for `"type": "default"` entries that should be secret).

## Gateway write requests

The Gateway scenarios call management `POST`/`PUT`/`DELETE` only for throwaway test data they clean up. Never use a collection to onboard, publish, or subscribe a real service. Do that in the Gateway SPA portal with `.cursor/skills/blogopedia-gateway-onboarding/SKILL.md`. When a new service is onboarded, add its own folder here; do not add its routes to the Gateway collections.

## Done when

- The service folder has an environment and one collection per scenario, each with cleanup, tests, and negative cases.
- Identity login collections still match the current clients and scopes.
- Touched collections were run with Newman, or the report says they were not and why.
- The README tables are current and the folder contains no secret value.
