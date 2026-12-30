// Book ch. 20.4 (app.listen) - program 1 of 2: the API of the website.  npm run api
import config from './config.js';
import { createApp } from './app.js';
import { openDb } from './db/index.js';
import { KEEP_DAYS } from './lib/talk.js';

const db = await openDb();
const server = (await createApp(db)).listen(config.apiPort, (err) => {
  if (err) throw err;
  console.log(`API ready on port ${config.apiPort}, database: ${db.type}`);
});
const clean = setInterval(() => Promise.all([db.tokens.clean(), db.chat.clean(KEEP_DAYS)]).catch((err) => console.error(err.message)), 3600e3);

// Ctrl+C or "docker stop": finish the open requests, then close the database.
for (const signal of ['SIGINT', 'SIGTERM']) process.once(signal, () => {
  clearInterval(clean);
  server.close(async () => { await db.close(); process.exit(0); });
  setTimeout(() => process.exit(0), 5000).unref();
});
