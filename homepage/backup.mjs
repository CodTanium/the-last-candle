// Saves the whole database (accounts, heroes, chat) in one file, and puts it back.
//   node backup.mjs                          -> private/backups/candle-<database>-<date>.dump
//   node backup.mjs --restore <file> --yes   the database becomes what it was in that file: everything newer is gone
// The file holds e-mail addresses and password hashes: keep it private. git ignores the folder private/.
import { spawnSync } from 'node:child_process';
import { mkdirSync, openSync, closeSync, readFileSync, statSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const here = fileURLToPath(new URL('.', import.meta.url));
const env = Object.fromEntries(readFileSync(`${here}.env`, 'utf8').split(/\r?\n/).filter((l) => /^\w+=/.test(l)).map((l) => [l.slice(0, l.indexOf('=')), l.slice(l.indexOf('=') + 1)]));
const db = env.DB_TYPE, i = process.argv.indexOf('--restore'), from = i > 0 ? process.argv[i + 1] : null;
// the passwords stay inside the container: the shell there reads its own variables
const jobs = {
  postgres: { save: 'pg_dump -U candle -Fc candle', load: 'pg_restore -U candle -d candle --clean --if-exists --single-transaction' },
  mongo: { save: 'mongodump --quiet --archive --gzip -u candle -p "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin -d candle', load: 'mongorestore --quiet --archive --gzip --drop -u candle -p "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin' },
};
const run = (cmd, stdio) => spawnSync('docker', ['compose', 'exec', '-T', db, 'sh', '-c', cmd], { cwd: here, stdio }).status;

if (from) {
  if (!process.argv.includes('--yes')) { console.log(`This puts the ${db} database back to ${from}. Everything newer is gone. Sure? Add --yes`); process.exit(1); }
  const f = openSync(from, 'r'), code = run(jobs[db].load, [f, 'inherit', 'inherit']); closeSync(f);
  console.log(code === 0 ? 'The database is back.' : 'That did not work; read the lines above.'); process.exit(code ?? 1);
}
mkdirSync(`${here}../private/backups`, { recursive: true });
const file = `${here}../private/backups/candle-${db}-${new Date().toISOString().slice(0, 19).replace(/[:T]/g, '-')}.dump`, f = openSync(file, 'w', 0o600), code = run(jobs[db].save, ['ignore', f, 'inherit']); closeSync(f);
console.log(code === 0 ? `Saved: private/backups/${file.split('/').pop()} (${Math.round(statSync(file).size / 1024)} KB)` : 'That did not work; read the lines above.'); process.exit(code ?? 1);
