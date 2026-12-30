# Stage 1 builds the React website, stage 2 is only nginx + the finished files (no Node, no source).
FROM node:24-alpine AS build
WORKDIR /site
COPY homepage/client/package*.json ./
RUN npm ci --ignore-scripts
COPY homepage/client ./
RUN npm run build

FROM nginx:1.31-alpine
COPY homepage/nginx/nginx.conf /etc/nginx/nginx.conf
COPY --from=build /site/dist /srv/site
COPY website /srv/wiki
USER nginx
