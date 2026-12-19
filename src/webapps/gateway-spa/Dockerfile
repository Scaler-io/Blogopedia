# syntax=docker/dockerfile:1
FROM node:24-alpine AS build
WORKDIR /src
COPY design-system ./design-system
COPY gateway-spa/package.json gateway-spa/package-lock.json ./gateway-spa/
WORKDIR /src/gateway-spa
RUN --mount=type=cache,id=blogopedia-npm,target=/root/.npm,sharing=locked npm ci
COPY gateway-spa ./
RUN npm run build -- --configuration production

FROM nginx:1.27-alpine AS final
COPY gateway-spa/nginx.conf /etc/nginx/nginx.conf
COPY --from=build --chown=nginx:nginx /src/gateway-spa/dist/gateway-spa/browser /usr/share/nginx/html
USER nginx
EXPOSE 8080
CMD ["nginx", "-g", "daemon off;"]
