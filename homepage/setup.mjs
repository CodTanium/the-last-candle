// Makes homepage/.env with new random secrets. An existing .env keeps its secrets.
//   node setup.mjs
//   node setup.mjs --url https://candle.example.org     the address when you host it
import { randomBytes } from 'node:crypto';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';

const file = new URL('.env', import.meta.url);

// 1. Read the old .env, when there is one
const old = {};
if (existsSync(file)) {
  for (const line of readFileSync(file, 'utf8').split(/\r?\n/)) {
    const i = line.indexOf('=');
    if (i > 0 && !line.startsWith('#')) old[line.slice(0, i)] = line.slice(i + 1);
  }
}

// Settings of older versions, when MongoDB could be chosen
delete old.DB_TYPE;
delete old.COMPOSE_PROFILES;
delete old.MONGO_URL;

// 2. The address: from --url, from the old file, or this PC
const i = process.argv.indexOf('--url');
const siteUrl = (i > 0 && process.argv[i + 1]) || old.SITE_URL || 'http://localhost:8090';
const password = old.DB_PASSWORD ?? randomBytes(24).toString('base64url');

// 3. Write the new .env
const env = {
  ...old,
  SITE_URL: siteUrl,
  WEB_FRONT: siteUrl.startsWith('https:') ? 'https' : 'direct', // nginx/front/*.conf: does a proxy with a certificate stand in front?
  WEB_PORT: old.WEB_PORT ?? '8090',
  WEB_BIND: old.WEB_BIND ?? '127.0.0.1', // only this PC. 0.0.0.0 = everybody who can reach this PC
  SESSION_SECRET: old.SESSION_SECRET ?? randomBytes(48).toString('base64url'),
  DB_PASSWORD: password,
  POSTGRES_URL: `postgres://candle:${password}@127.0.0.1:5442/candle`, // for "npm run dev" outside Docker
};
const lines = Object.entries(env).map(([key, value]) => `${key}=${value}`);
writeFileSync(file, `# Made by setup.mjs. Secrets: never in git, never in a chat.\n${lines.join('\n')}\n`, { mode: 0o600 });
console.log(`homepage/.env is ready. Website: ${siteUrl}`);
