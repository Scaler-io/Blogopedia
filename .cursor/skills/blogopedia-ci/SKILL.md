---
name: blogopedia-ci
description: Creates and updates Blogopedia GitHub Actions CI and CD. Use when adding workflows, pipeline jobs, tests in CI, code analysis, GitHub releases, Docker Hub image pushes, or when a new service image must join the release matrix.
---

# Blogopedia CI and CD

Read [reference.md](reference.md) for workflow templates. Follow the reusable-workflow split used by Blogsphere IdentityService, then extend it for this monorepo. Branching and tags follow `docs/branching-and-releases.md`.

## When to use

- First GitHub Actions setup under `.github/workflows/`
- Build, test, analysis, compose validation, or Dockerfile checks
- GitHub release and Docker Hub publish
- A new deployable image after compose or Dockerfile work

## Workflow files

- `.github/workflows/pipeline.yml` — entry workflow and job graph
- `.github/workflows/build.yml` — restore, build, publish artifacts
- `.github/workflows/test.yml` — backend and SPA tests
- `.github/workflows/code-analysis.yml` — vulnerable packages, analyzers, format, dependency listing
- `.github/workflows/container-validate.yml` — compose config and Dockerfile build without push
- `.github/workflows/github-release.yml` — tag and GitHub Release from root `VERSION`
- `.github/workflows/docker-build-push.yml` — Docker Hub build and push

Reusable workflows use `workflow_call`. `pipeline.yml` is the only workflow with `push`, `pull_request`, and `workflow_dispatch`.

## Triggers

- Push: `main`, `develop`, `feature/**`, `release/**`, `hotfix/**`
- Pull request into `develop` or `main`: opened, synchronize, reopened, ready_for_review
- Manual `workflow_dispatch`
- `concurrency` group per ref, cancel in progress
- Default `permissions: contents: read`

Use `global.json` for the .NET SDK. Use Node 24 for every SPA.

## CI job order

1. Build backend solution, Admin SPA, Gateway SPA, and User web (`npm run build`). Upload artifacts.
2. Test: start Postgres 16, create the databases from `deploy/postgres/init/01-create-databases.sql`, then `dotnet test src/backend/Blogopedia.Backend.sln --filter "Category!=E2E"`, `ng test` for Admin SPA and Gateway SPA, and `npm run lint`, `npm run typecheck`, `npm test` for User web. Fail the pipeline on test failure. E2E tests, including User web Playwright, run only in a job that starts the compose stack. That compose E2E job is a later F21 follow-up and is not in the default pipeline.
3. Code analysis after a successful build.
4. Container validate: `docker compose ... config` and build each Dockerfile. Do not push.
5. `CI Gate` is a plain job in `pipeline.yml`. Branch protection requires that check.

Pull requests and non-main pushes stop after CI.

## CD on `main` push only

CD is limited to a GitHub Release and a Docker Hub push. There is no cluster, SSH, or compose deploy step.

After CI succeeds on `push` to `main`:

1. Read root `VERSION` (`MAJOR.MINOR.PATCH`).
2. If tag `v$(VERSION)` does not exist, create that GitHub Release.
3. If a new release was created, push every Blogopedia image to Docker Hub tagged with that release tag and `latest`.
4. If the tag already exists, skip CD.

Required secrets: `DOCKER_USERNAME`, `DOCKER_PASSWORD`.
Optional vars: `DOCKER_REGISTRY` default `docker.io`, `DOCKERHUB_NAMESPACE` for the image prefix.

Release workflow permissions: `contents: write`. Docker job uses the `Docker` environment, matching Blogsphere.

## Image matrix

One image per runnable Blogopedia container this repo builds:

- `blogopedia-identity-server`
- `blogopedia-gateway`
- `blogopedia-identity-service`
- `blogopedia-content`
- `blogopedia-media`
- `blogopedia-comments`
- `blogopedia-engagement`
- `blogopedia-search`
- `blogopedia-notifications`
- `blogopedia-settings`
- `blogopedia-audit`
- `blogopedia-search-indexer`
- `blogopedia-notification-dispatcher`
- `blogopedia-media-processor`
- `blogopedia-engagement-aggregator`
- `blogopedia-audit-projector`
- `blogopedia-admin-spa`
- `blogopedia-user-web` (replaces `blogopedia-user-spa`)
- `blogopedia-gateway-spa`
- `blogopedia-mailtrap-local`

When compose adds a new built image, add it to container validate and the Docker Hub matrix in the same change. Platform images such as Postgres stay upstream and are not pushed.

## Adding CI later

- Extend the existing workflow files. Do not create a second pipeline entry workflow.
- Keep secrets out of workflow files.
- Keep CD gated on `github.ref == 'refs/heads/main' && github.event_name == 'push'`, and skip when `v$(VERSION)` already exists.

## Done when

- [ ] `pipeline.yml` runs build, test, analysis, and container validate
- [ ] `main` push creates a tagged GitHub Release from `VERSION` when the tag is new, then pushes Docker Hub images with that tag
- [ ] New Dockerfiles are in the validate and push matrices
- [ ] No deploy target beyond GitHub Release and Docker Hub
