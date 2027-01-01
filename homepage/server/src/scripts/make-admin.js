// Makes an account an admin. Only somebody with the server in hand can do this: there is no button for it on the website.
//   docker compose exec api node src/scripts/make-admin.js <name>        (or: npm run make-admin -- <name>)
import { openDb } from '../db/index.js';

const db = await openDb();
const user = process.argv[2] ? await db.users.byLogin(process.argv[2]) : null;
if (!user) console.log('No such account. Register on the website first, then: make-admin.js <name>');
else {
  await db.users.setRole(user.id, 'admin');
  await db.log.add('(server)', 'role admin', user.name);
  console.log(`${user.name} is an admin now. Log in again.`);
}
await db.close();
process.exit(user ? 0 : 1);
