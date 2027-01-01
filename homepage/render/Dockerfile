# Everything in ONE container for Render (render.com): nginx in front, the API and the game server behind it. One service = one bill.
# At home docker-compose.yml runs the same three programs in three containers. nginx.conf is the same file in both places.
FROM node:24-alpine AS site
WORKDIR /site
COPY homepage/client/package*.json ./
RUN npm ci --ignore-scripts
COPY homepage/client ./
RUN npm run build

FROM node:24-alpine AS server
WORKDIR /app
COPY homepage/server/package*.json ./
RUN npm ci --omit=dev --ignore-scripts
COPY homepage/server/src ./src

FROM nginx:1.31-alpine
RUN apk add --no-cache libstdc++
COPY --from=server /usr/local/bin/node /usr/local/bin/node
COPY --from=server /app /app
COPY --from=site /site/dist /srv/site
COPY website /srv/wiki
COPY homepage/nginx/nginx.conf homepage/nginx/front/render.conf /etc/nginx/
RUN mv /etc/nginx/render.conf /etc/nginx/front.conf
COPY homepage/render/start.mjs /app/start.mjs
ENV NODE_ENV=production WIKI_DIR=/srv/wiki
WORKDIR /app
USER nginx
# The nginx image asks for SIGQUIT; Render and we use SIGTERM.
STOPSIGNAL SIGTERM
ENTRYPOINT []
CMD ["node", "start.mjs"]
