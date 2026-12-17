# syntax=docker/dockerfile:1
FROM node:24-alpine AS build
WORKDIR /src
COPY design-system ./design-system
COPY admin-spa/package.json admin-spa/package-lock.json ./admin-spa/
WORKDIR /src/admin-spa
RUN --mount=type=cache,id=blogopedia-npm,target=/root/.npm,sharing=locked npm ci
COPY admin-spa ./
RUN npm run build -- --configuration production

FROM nginx:1.27-alpine AS final
COPY admin-spa/nginx.conf /etc/nginx/nginx.conf
COPY --from=build --chown=nginx:nginx /src/admin-spa/dist/admin-spa/browser /usr/share/nginx/html
USER nginx
EXPOSE 8080
CMD ["nginx", "-g", "daemon off;"]
