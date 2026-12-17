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

- `blogopedia-edge`: Identity Server, Gateway, Admin SPA, User SPA. Notification Service also joins this network so Mailtrap SMTP can resolve and leave the host. Local override may also attach Postgres, MongoDB, Redis, RabbitMQ, Elasticsearch, and Jaeger when host ports are published for tooling.
- `blogopedia-internal`: every app, worker, and platform container. Gateway, Identity Server, and Notification Service are dual-homed so they can reach APIs, stores, and outbound SMTP.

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

Place at `src/webapps/admin-spa/Dockerfile` or `src/webapps/user-spa/Dockerfile`. Context is `src/webapps`.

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

## Public vs internal ports

Publish in the override file:

- Identity Server
- Gateway
- Admin SPA
- User SPA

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
