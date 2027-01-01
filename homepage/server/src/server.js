// Book ch. 20.4 (app.listen) - program 1 of 2: the API of the website.  npm run api
import config from './config.js';
import { createApp } from './app.js';
import { openDb } from './db/index.js';
import { KEEP_DAYS } from './lib/talk.js';

const db = await openDb();
// A host without a command line (Render, free plan): ADMIN_NAME makes the FIRST admin. With an admin there it does nothing,
// so nobody can take over by using the name later. Register first, then set it. Elsewhere: scripts/make-admin.js
if (config.adminName && !(await db.users.admins())) {
  const user = await db.users.byLogin(config.adminName);
  if (user) { await db.users.setRole(user.id, 'admin'); await db.log.add('(server)', 'role admin', user.name); }
  console.log(user ? 'ADMIN_NAME: the first admin is set. Log in again.' : 'ADMIN_NAME: no such account yet. Register on the website, then restart.');
}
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
