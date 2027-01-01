// Makes homepage/.env with new random secrets. An existing .env keeps its secrets.
//   node setup.mjs                 PostgreSQL
//   node setup.mjs --db mongo      switch to MongoDB (and back: --db postgres). Each database keeps its own data.
//   node setup.mjs --url https://candle.example.org     the address when you host it
import { randomBytes } from 'node:crypto';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';

const file = new URL('.env', import.meta.url);
const arg = (name) => { const i = process.argv.indexOf(name); return i > 0 ? process.argv[i + 1] : undefined; };
const env = {};
if (existsSync(file)) for (const line of readFileSync(file, 'utf8').split(/\r?\n/)) { const i = line.indexOf('='); if (i > 0 && !line.startsWith('#')) env[line.slice(0, i)] = line.slice(i + 1); }

const db = arg('--db') ?? env.DB_TYPE ?? 'postgres';
if (!['postgres', 'mongo'].includes(db)) { console.log('--db postgres or --db mongo'); process.exit(1); }
env.DB_TYPE = db;
env.COMPOSE_PROFILES = db; // Docker starts only this database
env.SITE_URL = arg('--url') ?? env.SITE_URL ?? 'http://localhost:8090';
env.WEB_FRONT = env.SITE_URL.startsWith('https:') ? 'https' : 'direct'; // nginx/front/*.conf: does a proxy with a certificate stand in front?
env.WEB_PORT ??= '8090';
env.WEB_BIND ??= '127.0.0.1'; // only this PC. 0.0.0.0 = everybody who can reach this PC
env.SESSION_SECRET ??= randomBytes(48).toString('base64url');
env.DB_PASSWORD ??= randomBytes(24).toString('base64url');
env.POSTGRES_URL = `postgres://candle:${env.DB_PASSWORD}@127.0.0.1:5442/candle`; // for "npm run dev" outside Docker
env.MONGO_URL = `mongodb://candle:${env.DB_PASSWORD}@127.0.0.1:27042/candle?authSource=admin`;
writeFileSync(file, `# Made by setup.mjs. Secrets: never in git, never in a chat.\n${Object.entries(env).map(([k, v]) => `${k}=${v}`).join('\n')}\n`, { mode: 0o600 });
console.log(`homepage/.env is ready. Database: ${db}. Website: ${env.SITE_URL}`);
