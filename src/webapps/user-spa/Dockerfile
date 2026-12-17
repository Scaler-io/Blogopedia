# syntax=docker/dockerfile:1
FROM node:24-alpine AS build
WORKDIR /src
COPY design-system ./design-system
COPY user-spa/package.json user-spa/package-lock.json ./user-spa/
WORKDIR /src/user-spa
RUN --mount=type=cache,id=blogopedia-npm,target=/root/.npm,sharing=locked npm ci
COPY user-spa ./
RUN npm run build -- --configuration production

FROM nginx:1.27-alpine AS final
COPY user-spa/nginx.conf /etc/nginx/nginx.conf
COPY --from=build --chown=nginx:nginx /src/user-spa/dist/user-spa/browser /usr/share/nginx/html
USER nginx
EXPOSE 8080
CMD ["nginx", "-g", "daemon off;"]
