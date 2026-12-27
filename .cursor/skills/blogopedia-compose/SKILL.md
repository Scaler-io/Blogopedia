---
name: blogopedia-compose
description: Creates and updates Blogopedia Docker Compose, networks, volumes, and multi-stage Dockerfiles. Use when adding compose files, Dockerfiles, container networks, local container setup, or when a new service, worker, SPA, or platform dependency must join the stack.
---

# Blogopedia compose

Read [reference.md](reference.md) for Dockerfile, compose service, and network templates.

## When to use

- First compose setup under `deploy/`
- A new runnable host, worker, SPA, or infrastructure container
- Dockerfile, `.dockerignore`, healthcheck, or network changes

Do not invent services or databases the plan does not define. Read `Docs/blogopedia-build-plan.md` first.

## Files

- `deploy/docker-compose.yml` — base stack: services, named network(s), named volumes, healthchecks
- `deploy/docker-compose.override.yml` — local ports, bind mounts, Development env
- `deploy/.env.example` — documented variables; no real secrets
- One multi-stage `Dockerfile` beside each runnable host
- `.dockerignore` next to each Dockerfile context root

.NET image context is `src/backend`. SPA image context is `src/webapps` so `design-system` is available.

## Initial setup

If `deploy/docker-compose.yml` is missing or still empty, create the full stack from the plan:

Platform: Postgres, MongoDB, Redis, RabbitMQ, Elasticsearch, Jaeger, Mailtrap Local.

Apps: Identity Server, Gateway, Identity Service, Content, Media, Comment, Engagement, Search, Notification, Settings, Audit.

Workers: Search Indexer, Notification Dispatcher, Media Processor, Engagement Aggregator, Audit Projector.

Clients: Admin SPA, Gateway SPA, User web (`user-web`, replacing `user-spa`). Mobile is out of compose until that client exists.

Then add a Dockerfile for every image this repo builds. Platform images stay official upstream images.

## Adding a service later

1. Read the current compose files. Extend them. Do not rewrite unrelated services.
2. Add the host Dockerfile only if this repo builds that image.
3. Attach the new service to the correct network, volumes, env, healthcheck, and `depends_on`.
4. Publish a host port only when the process is a public entry or a local debug port in the override file.
5. If CI already exists, add the new image to the Docker Hub matrix in the CI skill.

## Network and runtime rules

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

## Dockerfile rules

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

## Done when

- [ ] Compose still matches the plan catalog
- [ ] New or changed services use the named networks, healthchecks, and volumes
- [ ] Dockerfiles are multi-stage and produce a small runtime image
- [ ] `docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.override.yml config` succeeds when Docker is available
