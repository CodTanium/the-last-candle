// Program 2 of 2: the game server.  npm run game      What it does stands in hub.js.
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import config from './config.js';
import { openDb } from './db/index.js';
import { createHub } from './hub.js';

const db = await openDb();
const items = await readFile(`${config.wikiDir}/data/items.json`, 'utf8').then((t) => new Set(JSON.parse(t.replace(/^\uFEFF/, '')).items.map((i) => i.id)), () => new Set());
const server = createServer((req, res) => { res.writeHead(req.url === '/health' ? 200 : 404).end(); });
// Behind nginx every line comes from nginx; nginx writes the real address into this header.
const address = (req) => (config.production && req.headers['x-real-ip']) || req.socket.remoteAddress;
const hub = createHub(server, db, { items, address });
server.listen(config.gamePort, () => console.log(`Game server ready on port ${config.gamePort}, database: ${db.type}, ${items.size} known items`));

for (const signal of ['SIGINT', 'SIGTERM']) process.once(signal, async () => {
  setTimeout(() => process.exit(0), 8000).unref();
  await hub.close(); // the last saves go into the database first
  server.close(); await db.close();
  process.exit(0);
});
