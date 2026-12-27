# Blogopedia compose reference

## Networks

```yaml
networks:
  blogopedia-edge:
    name: blogopedia-edge
  blogopedia-internal:
    name: blogopedia-internal
    internal: true
```

- `blogopedia-edge`: Identity Server, Gateway, Admin SPA, Gateway SPA, User web. Notification Service also joins this network. Local override may also attach Postgres, MongoDB, Redis, RabbitMQ, Elasticsearch, Jaeger, and Mailtrap Local when host ports are published for tooling. Mailtrap Local host ports bind to `127.0.0.1` because the sandbox refuses Docker Desktop connections that arrive from the VM gateway. The `blogopedia-mailtrap-local` image keeps Mailtrap on an internal HTTP port and publishes a preview proxy on `3550`, which drops `Origin: null` only for inline part GETs so Chrome can render sandboxed email images.
- `blogopedia-internal`: every app, worker, and platform container. Gateway, Identity Server, Notification Service, and User web are dual-homed. User web needs the internal network for Redis sessions and the internal Gateway and Identity Server URLs.

Internal HTTP uses service DNS, for example `http://identity-service:8080`.

## Base compose skeleton

```yaml
name: blogopedia

services:
  postgres:
    image: postgres:16
    restart: unless-stopped
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U ${POSTGRES_USER}"]
      interval: 5s
      timeout: 5s
      retries: 10
    networks:
      - blogopedia-internal

  gateway:
    image: ${DOCKER_REGISTRY:-}blogopedia-gateway:${IMAGE_TAG:-local}
    build:
      context: ../src/backend
      dockerfile: gateway/src/Gateway.Api/Dockerfile
    restart: unless-stopped
    depends_on:
      identity-server:
        condition: service_healthy
      redis:
        condition: service_healthy
    networks:
      - blogopedia-edge
      - blogopedia-internal
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
      interval: 10s
      timeout: 5s
      retries: 10

volumes:
  postgres_data:

networks:
  blogopedia-edge:
    name: blogopedia-edge
  blogopedia-internal:
    name: blogopedia-internal
    internal: true
```

Override file publishes only public or local-dev ports:

```yaml
services:
  gateway:
    ports:
      - "5000:8080"
    environment:
      ASPNETCORE_ENVIRONMENT: Development
```

## .dockerignore

.NET context `src/backend`:

```text
**/bin/
**/obj/
**/.vs/
**/*.user
**/TestResults/
```

SPA context `src/webapps`:

```text
**/node_modules/
**/dist/
**/.angular/
```

## .NET HTTP host Dockerfile

Place next to the host project, for example `src/backend/gateway/src/Gateway.Api/Dockerfile`. Context is `src/backend`.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY shared/Blogopedia.Contracts/Blogopedia.Contracts.csproj shared/Blogopedia.Contracts/
COPY shared/Blogopedia.Hosting/Blogopedia.Hosting.csproj shared/Blogopedia.Hosting/
COPY shared/Blogopedia.Observability/Blogopedia.Observability.csproj shared/Blogopedia.Observability/
COPY gateway/src/Gateway.Api/Gateway.Api.csproj gateway/src/Gateway.Api/
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet restore gateway/src/Gateway.Api/Gateway.Api.csproj
COPY . .
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish gateway/src/Gateway.Api/Gateway.Api.csproj \
      -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Gateway.Api.dll"]
```

Copy every project reference the host actually needs. Domain services also copy their Api, Application, Domain, and Infrastructure projects.

## .NET worker Dockerfile

Same restore/publish pattern. Runtime image is `mcr.microsoft.com/dotnet/runtime:10.0`. No ASP.NET runtime unless the worker hosts HTTP.

## SPA Dockerfile

For the Angular apps. Place at `src/webapps/admin-spa/Dockerfile` or `src/webapps/gateway-spa/Dockerfile`. Context is `src/webapps`.

```dockerfile
FROM node:24-alpine AS build
WORKDIR /src
COPY design-system ./design-system
COPY admin-spa/package.json admin-spa/package-lock.json ./admin-spa/
WORKDIR /src/admin-spa
RUN --mount=type=cache,target=/root/.npm npm ci
COPY admin-spa ./
RUN npm run build -- --configuration production

FROM nginx:1.27-alpine AS final
COPY admin-spa/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/admin-spa/dist/admin-spa/browser /usr/share/nginx/html
EXPOSE 80
```

Confirm the real `dist` output path from `angular.json` before writing the `COPY` line. nginx proxies `/api` to `http://gateway:8080`. SPAs still send OIDC browser redirects to the Identity Server public URL.

## User web Dockerfile

Place at `src/webapps/user-web/Dockerfile`. Context is `src/webapps` so the design system resolves. Requires `output: 'standalone'` in `next.config.ts`.

```dockerfile
FROM node:24-alpine AS build
WORKDIR /src
COPY design-system ./design-system
COPY user-web/package.json user-web/package-lock.json ./user-web/
WORKDIR /src/user-web
RUN --mount=type=cache,id=blogopedia-npm,target=/root/.npm,sharing=locked npm ci
COPY user-web ./
ENV NEXT_TELEMETRY_DISABLED=1
RUN npm run build

FROM node:24-alpine AS final
WORKDIR /app
ENV NODE_ENV=production NEXT_TELEMETRY_DISABLED=1 PORT=8080 HOSTNAME=0.0.0.0
COPY --from=build --chown=node:node /src/user-web/.next/standalone ./
COPY --from=build --chown=node:node /src/user-web/.next/static ./user-web/.next/static
COPY --from=build --chown=node:node /src/user-web/public ./user-web/public
USER node
EXPOSE 8080
CMD ["node", "user-web/server.js"]
```

With `turbopack.root` and `outputFileTracingRoot` set to `src/webapps`, `.next/standalone` places `server.js` under `user-web/`, so `.next/static` and `public` copy into `./user-web/` beside it. Secrets (OIDC client secret, session secret, Redis password) come from compose `environment` backed by `deploy/.env`, never build args. Healthcheck: `wget -q -O /dev/null http://127.0.0.1:8080/api/health`.

## Public vs internal ports

Publish in the override file:

- Identity Server
- Gateway
- Admin SPA
- Gateway SPA
- User web

Keep unpublished in the base file:

- Domain APIs
- Workers
- Internal `/internal/v1` routes

Local override may publish platform ports for desktop tools. Those ports are development convenience, not the product API surface.

## Adding one service later

```yaml
  content-service:
    image: ${DOCKER_REGISTRY:-}blogopedia-content:${IMAGE_TAG:-local}
    build:
      context: ../src/backend
      dockerfile: services/content-service/src/ContentService.Api/Dockerfile
    restart: unless-stopped
    depends_on:
      postgres:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
    networks:
      - blogopedia-internal
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
      interval: 10s
      timeout: 5s
      retries: 10
```

Do not change existing service names, networks, or volumes unless the new container cannot start without that change.
