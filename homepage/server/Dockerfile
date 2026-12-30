# One image, two programs: src/server.js (API) and src/game.js (game server). See docker-compose.yml
FROM node:24-alpine
ENV NODE_ENV=production
WORKDIR /app
COPY homepage/server/package*.json ./
RUN npm ci --omit=dev --ignore-scripts
COPY homepage/server/src ./src
COPY website/data/items.json ./wiki/data/items.json
USER node
CMD ["node", "src/server.js"]
