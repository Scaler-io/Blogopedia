# Branching and releases

Blogopedia uses GitFlow-lite. `main` is the released line. `develop` is the integration line. Every feature starts on its own branch from `develop`.

## Branches

| Branch | Lifetime | Created from | Merges into |
|---|---|---|---|
| `main` | Long-lived | — | — |
| `develop` | Long-lived | `main` (once) | — |
| `feature/<id>-<slug>` | Short-lived | `develop` | `develop` |
| `release/vX.Y.Z` | Short-lived | `develop` | `main`, then back-merge `main` into `develop` |
| `hotfix/<slug>` | Short-lived | `main` | `main`, then back-merge `main` into `develop` |

Examples: `feature/f03-user-web-sign-in`, `feature/f21-ci-cd`, `release/v0.1.0`, `hotfix/identity-login`.

Do not commit or push directly to `main` or `develop`. Open a pull request. CI must pass before merge.

Agents open pull requests with the GitHub MCP `create_pull_request` tool. The title names the feature or issue. The body includes the feature or issue id, summary, scope, and test plan.

A direct `develop` → `main` pull request is allowed for a simple release when `VERSION` is already set to the version being shipped. Prefer `release/vX.Y.Z` when the next version needs a freeze.

## Start a feature

```bash
git checkout develop
git pull
git checkout -b feature/f03-user-web-sign-in
```

## Tags and GitHub Releases

- Tags use `vMAJOR.MINOR.PATCH`. The first release is `v0.1.0`.
- Root [`VERSION`](../VERSION) holds the version being shipped. A release or hotfix pull request must set `VERSION` to that version.
- After CI succeeds on a push to `main`, the pipeline creates tag `v$(VERSION)` and a GitHub Release when that tag does not already exist.
- If the tag already exists, the GitHub Release step is skipped. A documentation-only `main` merge does not create another release.
- Do not retag or move a published `v*` tag.

## Docker Hub

GitHub Release creation does not push images. After `vX.Y.Z` exists, run **Actions → Docker Build & Push → Run workflow** from `main`.

- `tag`: the existing release tag, for example `v0.1.0`
- `images`: `all`, or a comma-separated list of changed images, for example `blogopedia-gateway,blogopedia-content`

Use `all` when a shared library, base image, or repo-wide change affects every container. Use a subset when only those services changed. The workflow builds the selected images from that tag and pushes each one as `:vX.Y.Z` and `:latest`. Unchanged services keep their previous Docker Hub tags. There is no cluster, SSH, or compose deploy step.

Required GitHub secrets: `DOCKER_USERNAME`, `DOCKER_PASSWORD`.
Optional vars: `DOCKER_REGISTRY` (default `docker.io`), `DOCKERHUB_NAMESPACE`.
The Docker push job uses the `Docker` environment.

Until those secrets exist, CI and GitHub Releases still run. A manual Docker Hub publish fails until the secrets are present.

Create the `Docker` environment in the GitHub repository settings and store the Docker Hub token as `DOCKER_PASSWORD`. Do not put the token in this repository.

## CI triggers

Pull requests and non-`main` pushes run build, test, code analysis, and container validation.

A push to `main` runs the same CI, then creates the GitHub Release when `VERSION` names a new tag. Docker Hub publish stays manual.

Compose E2E tests and User web Playwright stay out of the default pipeline. They need the full stack and remain a later F21 follow-up.

## Branch protection

Protect `main` and `develop`: require a pull request, require the `CI Gate` check, and block force-push.
