// Book ch. 8 (Configuration), 10 (Environments), 23 (Keys and Passwords)
// One place reads process.env. All other files import `config`. Secrets come from homepage/.env, never from the code.
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const e = process.env;
const production = e.NODE_ENV === 'production';

const config = {
  production,
  test: e.NODE_ENV === 'test',
  apiPort: Number(e.API_PORT ?? 4100),
  gamePort: Number(e.GAME_PORT ?? 4200),
  siteUrl: (e.SITE_URL || e.RENDER_EXTERNAL_URL || 'http://localhost:8090').replace(/\/$/, ''),
  sessionSecret: e.SESSION_SECRET ?? '',
  dbType: e.DB_TYPE ?? 'postgres', // THE switch: "postgres" or "mongo"
  postgresUrl: e.POSTGRES_URL ?? '',
  mongoUrl: e.MONGO_URL ?? '',
  wikiDir: path.resolve(here, e.WIKI_DIR ?? '../../../website'),
  loginTries: Number(e.LOGIN_TRIES ?? 10), // wrong logins per 15 minutes from one address
  nameTries: Number(e.NAME_TRIES ?? 60), // wrong logins per hour for one name, from all addresses together
  adminName: e.ADMIN_NAME ?? '', // this account becomes admin at the start, but only while there is no admin (server.js)
  newAccounts: Number(e.NEW_ACCOUNTS ?? 20), // new accounts per hour from one address
};

// Fail at the start and not in the middle of the night.
if (!['postgres', 'mongo'].includes(config.dbType)) throw new Error('DB_TYPE must be "postgres" or "mongo"');
if (config.sessionSecret.length < 32) throw new Error('SESSION_SECRET is missing or short. Run: node setup.mjs (in homepage/)');

export default config;
