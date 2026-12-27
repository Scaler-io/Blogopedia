# Blogopedia

Blogopedia is a multi-service blogging platform. Readers browse and search published posts. Content Creators write drafts and submit them for review. Content Managers publish work and moderate comments. Admins manage staff, settings, and the audit trail.

The repository is scaffolded. Feature APIs and login are still being filled in against `Docs/blogopedia-build-plan.md`. GitHub Actions live under `.github/workflows/`. Branching and releases follow [`docs/branching-and-releases.md`](docs/branching-and-releases.md). The local Docker Compose stack is available under `deploy/`.

## What it includes

- **User web** (Next.js App Router with SSR and SEO) and a later mobile app for Readers and Content Creators
- **Admin SPA** and **Gateway SPA** for Content Managers and Admins
- **Gateway** as the only public API entry for browser and mobile clients
- **Duende Identity Server** with two tenants: `user` and `admin`
- Domain services for identity profiles, content, media, comments, engagement, search, notifications, settings, and audit
- Background workers for search indexing, notifications, media processing, engagement counts, and audit projection

Publishing rule: Content Creators submit drafts. Content Managers review and publish.

## Architecture

Browser and mobile clients talk to Gateway for business APIs. Login happens on Identity Server. Domain services keep their own stores. Internal service calls use client-credentials tokens.

```text
Admin SPA / Gateway SPA / User web / Mobile
        |  OIDC
        v
 Identity Server
        |
        |  API calls
        v
     Gateway
        |
        +-- Identity Service
        +-- Content, Media, Comments, Engagement
        +-- Search, Notifications, Settings, Audit
```

Identity Server owns credentials, roles, and permission maps. Identity Service owns Blogopedia profile data and reads the tenant user stores for account details. Runtime API checks use permission claims. Roles stay the assignment groups.

## Roles

| Tenant | Role | Purpose |
|--------|------|---------|
| `user` | `USER` | Reader: browse, comment, like, bookmark |
| `user` | `Content-Creator` | Reader plus drafts, media, and submit for review |
| `admin` | `Content-Manager` | Review, publish, moderate, manage taxonomy, view user list |
| `admin` | `ADMIN` | Content Manager actions plus staff, settings, roles, and audit |

A user-tenant account signs in through the User login page. An admin-tenant account signs in through the Admin login page. The same email may exist in both tenants as two separate accounts.

## Repository layout

```text
Docs/blogopedia-build-plan.md                 service catalog, contracts, auth, and stores
Docs/shared-libraries-implementation-plan.md  shared host helpers and reuse tracker
src/backend/                                  .NET 10 solution
  Blogopedia.Backend.sln
  identity-server/
  gateway/
  services/
  workers/
  shared/
src/webapps/
  admin-spa/                      Angular 22, port 4200
  gateway-spa/                    Angular 22, port 4202
  user-web/                       Next.js 16 (SSR + SEO), port 4201
  design-system/                  shared theme and CSS
deploy/                           compose stack, override ports, and env example
.github/workflows/                CI, GitHub Release, and Docker Hub workflows
VERSION                           semver shipped on the next main release
```

## Prerequisites

- [.NET SDK 10.0.405](https://dotnet.microsoft.com/download) or a later 10.0 feature band (`global.json`)
- Node.js 24 and npm
- Docker, when running the compose stack

## Local development

Build the backend:

```bash
dotnet build src/backend/Blogopedia.Backend.sln
```

Run Gateway and Identity Server:

```bash
dotnet run --project src/backend/gateway/src/Gateway.Api
dotnet run --project src/backend/identity-server/src/IdentityServer.Host
```

Default local URLs:

- Gateway: `http://localhost:5000`
- Identity Server: `http://localhost:5100`
- Admin SPA: `http://localhost:4200`
- User web: `http://localhost:4201`
- Gateway SPA: `http://localhost:4202`

Start the webapps:

```bash
cd src/webapps/admin-spa
npm install
npm start

cd src/webapps/user-web
npm install
npm run dev
```

Admin SPA and Gateway SPA proxy `/api` to Gateway. User web renders on the server and forwards API traffic to Gateway.

### Compose stack

Copy the example env file, then start the full stack:

```bash
cp deploy/.env.example deploy/.env
docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.override.yml up --build
```

The override file publishes Identity Server, Gateway, Admin SPA, Gateway SPA, User web, and local platform ports. Domain APIs and workers stay on the internal network.

Default compose URLs:

- Gateway: `http://localhost:5000`
- Identity Server: `http://localhost:5100`
- Admin SPA: `http://localhost:4200`
- User web: `http://localhost:4201`
- Gateway SPA: `http://localhost:4202`
- Jaeger UI: `http://localhost:16686`
- Kibana: `http://localhost:5601`
- RedisInsight: `http://localhost:5540`
- Mongo Express: `http://localhost:8081`
- pgAdmin: `http://localhost:5050`
- Mailtrap Local sandbox: `http://127.0.0.1:3550` (SMTP `127.0.0.1:3535`)

If another local stack already owns a default platform or SPA port, remap it in `deploy/.env`.

Validate the merged compose file with:

```bash
docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.override.yml config
```

## Branching

Work on a `feature/<id>-<slug>` branch cut from `develop`. Do not push to `main` or `develop`. Merge through a pull request whose title and body name the feature or issue. Releases land on `main` and are tagged `vMAJOR.MINOR.PATCH` from the root `VERSION` file. Details: [`docs/branching-and-releases.md`](docs/branching-and-releases.md).

## CI and releases

GitHub Actions run on `develop`, feature, release, and hotfix branches, and on pull requests into `develop` or `main`. A push to `main` creates a GitHub Release when `v$(VERSION)` is a new tag. Docker Hub publish is manual: run **Docker Build & Push** and choose `all` or only the images that changed.

Add repository secrets `DOCKER_USERNAME` and `DOCKER_PASSWORD` before the first Docker Hub publish. Optional variables: `DOCKER_REGISTRY` (default `docker.io`) and `DOCKERHUB_NAMESPACE`. The Docker push job uses the `Docker` environment. Do not commit those values.

## Tests

```bash
dotnet test src/backend/Blogopedia.Backend.sln
```

```bash
cd src/webapps/admin-spa && npm test
cd src/webapps/gateway-spa && npm test
cd src/webapps/user-web && npm run lint && npm run typecheck && npm test
```

## Documentation

- Product services, auth, routes, and stores: [`docs/blogopedia-build-plan.md`](docs/blogopedia-build-plan.md)
- User web implementation plan: [`docs/user-web-implementation-plan.md`](docs/user-web-implementation-plan.md)
- Shared libraries and host reuse: [`docs/shared-libraries-implementation-plan.md`](docs/shared-libraries-implementation-plan.md)
- Agent and repo conventions: [`AGENTS.md`](AGENTS.md)
- Branching, tags, and GitHub Releases: [`docs/branching-and-releases.md`](docs/branching-and-releases.md)

## License

Apache License 2.0. See [`LICENSE`](LICENSE).
