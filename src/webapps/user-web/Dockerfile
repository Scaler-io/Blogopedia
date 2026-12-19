# syntax=docker/dockerfile:1
FROM node:24-alpine AS build
WORKDIR /src
COPY design-system ./design-system
COPY user-web/package.json user-web/package-lock.json ./user-web/
WORKDIR /src/user-web
RUN --mount=type=cache,id=blogopedia-npm,target=/root/.npm,sharing=locked \
    npm ci --no-audit --no-fund --maxsockets=3 --fetch-retries=5 --fetch-retry-mintimeout=10000
COPY user-web ./
ENV NEXT_TELEMETRY_DISABLED=1
RUN npm run build

FROM node:24-alpine AS final
WORKDIR /app
ENV NODE_ENV=production \
    NEXT_TELEMETRY_DISABLED=1 \
    PORT=8080 \
    HOSTNAME=0.0.0.0
COPY --from=build --chown=node:node /src/user-web/.next/standalone ./
COPY --from=build --chown=node:node /src/user-web/.next/static ./user-web/.next/static
COPY --from=build --chown=node:node /src/user-web/public ./user-web/public
USER node
EXPOSE 8080
CMD ["node", "user-web/server.js"]
