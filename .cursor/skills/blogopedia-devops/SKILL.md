---
name: blogopedia-devops
description: Creates and updates Blogopedia Docker Compose, networks, volumes, multi-stage Dockerfiles, and GitHub Actions CI and CD. Use when adding compose files, Dockerfiles, container networks, local container setup, workflows, pipeline jobs, tests in CI, code analysis, GitHub releases, or Docker Hub image pushes, or when a new service, worker, SPA, or platform dependency must join the stack or the release matrix.
---

# Blogopedia devops

## Docker and Compose

Read [compose-reference.md](compose-reference.md) for Dockerfile, compose service, and network templates.

### When to use

- First compose setup under `deploy/`
- A new runnable host, worker, SPA, or infrastructure container
- Dockerfile, `.dockerignore`, healthcheck, or network changes

Do not invent services or databases the plan does not define. Read `Docs/blogopedia-build-plan.md` first.

### Files

- `deploy/docker-compose.yml` — base stack: services, named network(s), named volumes, healthchecks
- `deploy/docker-compose.override.yml` — local ports, bind mounts, Development env
- `deploy/.env.example` — documented variables; no real secrets
- One multi-stage `Dockerfile` beside each runnable host
- `.dockerignore` next to each Dockerfile context root

.NET image context is `src/backend`. SPA image context is `src/webapps` so `design-system` is available.

### Initial setup

If `deploy/docker-compose.yml` is missing or still empty, create the full stack from the plan:

Platform: Postgres, MongoDB, Redis, RabbitMQ, Elasticsearch, Jaeger, Mailtrap Local.

Apps: Identity Server, Gateway, Identity Service, Content, Media, Comment, Engagement, Search, Notification, Settings, Audit.

Workers: Search Indexer, Notification Dispatcher, Media Processor, Engagement Aggregator, Audit Projector.

Clients: Admin SPA, Gateway SPA, User web (`user-web`, replacing `user-spa`). Mobile is out of compose until that client exists.

Then add a Dockerfile for every image this repo builds. Platform images stay official upstream images.

### Adding a service later

1. Read the current compose files. Extend them. Do not rewrite unrelated services.
2. Add the host Dockerfile only if this repo builds that image.
3. Attach the new service to the correct network, volumes, env, healthcheck, and `depends_on`.
4. Publish a host port only when the process is a public entry or a local debug port in the override file.
5. If CI already exists, add the new image to the Docker Hub matrix in [CI and CD](#ci-and-cd).

### Network and runtime rules

- Use named networks. Public processes join `blogopedia-edge`. All app, worker, and platform containers join `blogopedia-internal`. Gateway and Identity Server join both.
- Use Docker DNS names on the compose network. Do not use `localhost` between containers.
- Domain APIs, workers, and internal routes stay off host port maps in the base file.
- Named volumes for durable data. No anonymous volumes for databases.
- `depends_on` with `condition: service_healthy` for Postgres, MongoDB, Redis, RabbitMQ, and Elasticsearch.
- Healthchecks on every long-running container.
- `restart: unless-stopped` for local stack services.
- Secrets and passwords come from env files or compose secrets. Do not bake them into images.
- Runtime containers run as a non-root user. .NET images use the official `app` user.
- Final images contain published output only. SDK, Node, and source stay in build stages.

### Dockerfile rules

- Multi-stage builds only.
- Copy `Blogopedia.Contracts`, `Blogopedia.Hosting`, and `Blogopedia.Observability` with the host. Do not bake a second copy of shared helpers into the service source.
- Copy project files and restore before copying the rest of the source, so dependency layers cache.
- Use BuildKit cache mounts for NuGet and npm.
- .NET HTTP hosts: `sdk` build stage, `aspnet` runtime stage.
- .NET workers: `sdk` build stage, `runtime` stage.
- Angular SPAs: Node build stage, nginx Alpine runtime stage. Copy production `dist` only.
- User web: Node build stage, Node 24 Alpine runtime stage running the Next.js `standalone` output (`node server.js`) as a non-root user on port 8080. Copy `.next/standalone`, `.next/static`, and `public` only. Healthcheck on `/api/health`. Joins `blogopedia-edge` and `blogopedia-internal` because the server reaches Gateway, Identity Server, and Redis. Client secret and session secret come from `deploy/.env`.
- Pin major runtime tags that match `global.json` / Angular 22 (`dotnet/sdk:10.0`, `dotnet/aspnet:10.0`, `dotnet/runtime:10.0`, current Node LTS).
- `EXPOSE` the container port the process actually listens on.

### Done when

- [ ] Compose still matches the plan catalog
- [ ] New or changed services use the named networks, healthchecks, and volumes
- [ ] Dockerfiles are multi-stage and produce a small runtime image
- [ ] `docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.override.yml config` succeeds when Docker is available

## CI and CD

Read [ci-reference.md](ci-reference.md) for workflow templates. Follow the reusable-workflow split used by Blogsphere IdentityService, then extend it for this monorepo. Branching and tags follow `docs/branching-and-releases.md`.

### When to use

- First GitHub Actions setup under `.github/workflows/`
- Build, test, analysis, compose validation, or Dockerfile checks
- GitHub release and Docker Hub publish
- A new deployable image after compose or Dockerfile work

### Workflow files

- `.github/workflows/pipeline.yml` — entry workflow and job graph
- `.github/workflows/build.yml` — restore, build, publish artifacts
- `.github/workflows/test.yml` — backend and SPA tests
- `.github/workflows/code-analysis.yml` — vulnerable packages, analyzers, format, dependency listing
- `.github/workflows/container-validate.yml` — compose config and Dockerfile build without push
- `.github/workflows/github-release.yml` — tag and GitHub Release from root `VERSION`
- `.github/workflows/docker-build-push.yml` — manual Docker Hub build and push

Reusable CI workflows use `workflow_call`. `pipeline.yml` is the CI and GitHub Release entry workflow. `docker-build-push.yml` is the only manual Docker Hub publish workflow.

### Triggers

- Push: `main`, `develop`, `feature/**`, `release/**`, `hotfix/**`
- Pull request into `develop` or `main`: opened, synchronize, reopened, ready_for_review
- Manual `workflow_dispatch`
- `concurrency` group per ref, cancel in progress
- Default `permissions: contents: read`

Use `global.json` for the .NET SDK. Use Node 24 for every SPA.

### CI job order

1. Build backend solution, Admin SPA, Gateway SPA, and User web (`npm run build`). Upload artifacts.
2. Test: start Postgres 16, create the databases from `deploy/postgres/init/01-create-databases.sql`, start Azurite for the Media SAS tests, then `dotnet test src/backend/Blogopedia.Backend.sln --filter "Category!=E2E"`, `ng test` for Admin SPA and Gateway SPA, and `npm run lint`, `npm run typecheck`, `npm test` for User web. Fail the pipeline on test failure. E2E tests, including User web Playwright, run only in a job that starts the compose stack. That compose E2E job is a later F21 follow-up and is not in the default pipeline.
3. Code analysis after a successful build.
4. Container validate: `docker compose ... config` and build each Dockerfile. Do not push.
5. `CI Gate` is a plain job in `pipeline.yml`. Branch protection requires that check.

Pull requests and non-main pushes stop after CI.

### CD on `main` push only

CD on `main` is limited to a GitHub Release. There is no cluster, SSH, or compose deploy step. Docker Hub publish is a separate manual workflow.

After CI succeeds on `push` to `main`:

1. Read root `VERSION` (`MAJOR.MINOR.PATCH`).
2. If tag `v$(VERSION)` does not exist, create that GitHub Release.
3. If the tag already exists, skip the release.

Do not push Docker Hub images from `pipeline.yml`. After the GitHub Release exists, run **Docker Build & Push** (`docker-build-push.yml`) from `main` with `workflow_dispatch`:

- `tag`: existing release tag, for example `v0.1.0`
- `images`: `all`, or a comma-separated list such as `blogopedia-gateway,blogopedia-content`

Use `all` after a shared library or repo-wide change. Use a subset when only those services changed. The workflow checks out that tag, builds only the selected images, and pushes each selected image as `:tag` and `:latest`.

Required secrets: `DOCKER_USERNAME`, `DOCKER_PASSWORD`.
Optional vars: `DOCKER_REGISTRY` default `docker.io`, `DOCKERHUB_NAMESPACE` for the image prefix.

Release workflow permissions: `contents: write`. Docker job uses the `Docker` environment, matching Blogsphere.

### Image matrix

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

### Adding CI later

- Extend the existing workflow files. Do not create a second CI pipeline entry workflow.
- Keep secrets out of workflow files.
- Keep GitHub Release gated on `github.ref == 'refs/heads/main' && github.event_name == 'push'`, and skip when `v$(VERSION)` already exists.
- Keep Docker Hub publish manual. Do not attach it to `main` push.

### Done when

- [ ] `pipeline.yml` runs build, test, analysis, and container validate
- [ ] `main` push creates a tagged GitHub Release from `VERSION` when the tag is new
- [ ] Docker Hub publish stays manual and can push all images or only the selected services
- [ ] New Dockerfiles are in the validate and push matrices
- [ ] No deploy target beyond GitHub Release and Docker Hub
