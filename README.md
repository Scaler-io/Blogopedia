# Blogopedia

Blogopedia is a multi-service blogging platform. Readers browse and search published posts. Content Creators write drafts and submit them for review. Content Managers publish work and moderate comments. Admins manage staff, settings, and the audit trail.

The repository is scaffolded. Feature APIs, login, compose, and GitHub Actions are still being filled in against `Docs/blogopedia-build-plan.md`.

## What it includes

- **User SPA** and a later mobile app for Readers and Content Creators
- **Admin SPA** for Content Managers and Admins
- **Gateway** as the only public API entry for browser and mobile clients
- **Duende Identity Server** with two tenants: `user` and `admin`
- Domain services for identity profiles, content, media, comments, engagement, search, notifications, settings, and audit
- Background workers for search indexing, notifications, media processing, engagement counts, and audit projection

Publishing rule: Content Creators submit drafts. Content Managers review and publish.

## Architecture

Browser and mobile clients talk to Gateway for business APIs. Login happens on Identity Server. Domain services keep their own stores. Internal service calls use client-credentials tokens.

```text
Admin SPA / User SPA / Mobile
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
Docs/blogopedia-build-plan.md     service catalog, contracts, auth, and stores
src/backend/                      .NET 10 solution
  Blogopedia.Backend.sln
  identity-server/
  gateway/
  services/
  workers/
  shared/
src/webapps/
  admin-spa/                      Angular 22, port 4200
  user-spa/                       Angular 22, port 4201
  design-system/                  shared theme and CSS
deploy/                           compose stack (planned)
.github/workflows/                CI and release workflows (planned)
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

- Gateway: `https://localhost:7000`
- Identity Server: `https://localhost:7100`
- Admin SPA: `http://localhost:4200`
- User SPA: `http://localhost:4201`

Start the SPAs:

```bash
cd src/webapps/admin-spa
npm install
npm start

cd src/webapps/user-spa
npm install
npm start
```

Both SPAs proxy `/api` to Gateway.

## Tests

```bash
dotnet test src/backend/Blogopedia.Backend.sln
```

```bash
cd src/webapps/admin-spa && npm test
cd src/webapps/user-spa && npm test
```

## Documentation

- Product services, auth, routes, and stores: [`Docs/blogopedia-build-plan.md`](Docs/blogopedia-build-plan.md)
- Agent and repo conventions: [`AGENTS.md`](AGENTS.md)

## License

Apache License 2.0. See [`LICENSE`](LICENSE).
