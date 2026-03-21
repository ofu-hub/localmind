FROM node:20-alpine AS build
WORKDIR /app

COPY ["src/LocalMind.Web/package.json", "src/LocalMind.Web/package-lock.json", "./"]
RUN npm ci

COPY ["src/LocalMind.Web/", "./"]
RUN npm run build

FROM nginx:1.27-alpine AS final
WORKDIR /usr/share/nginx/html
EXPOSE 80

COPY ["src/LocalMind.Web/nginx.conf", "/etc/nginx/conf.d/default.conf"]
COPY --from=build /app/dist ./
