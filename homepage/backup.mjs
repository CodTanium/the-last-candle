// Saves the whole database (accounts, heroes, chat) in one file, and puts it back.
//   node backup.mjs                          -> private/backups/candle-postgres-<date>.dump
//   node backup.mjs --restore <file> --yes   the database becomes what it was in that file: everything newer is gone
// The file holds e-mail addresses and password hashes: keep it private. git ignores the folder private/.
import { spawnSync } from 'node:child_process';
import { closeSync, mkdirSync, openSync, statSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const here = fileURLToPath(new URL('.', import.meta.url));
const folder = `${here}../private/backups`;

/** Runs a command inside the database container. */
function inDatabase(command, stdio) {
  return spawnSync('docker', ['compose', 'exec', '-T', 'postgres', ...command], { cwd: here, stdio }).status ?? 1;
}

function save() {
  mkdirSync(folder, { recursive: true });
  const date = new Date().toISOString().slice(0, 19).replace(/[:T]/g, '-');
  const name = `candle-postgres-${date}.dump`;
  const file = openSync(`${folder}/${name}`, 'w', 0o600);
  const code = inDatabase(['pg_dump', '-U', 'candle', '-Fc', 'candle'], ['ignore', file, 'inherit']);
  closeSync(file);
  if (code === 0) console.log(`Saved: private/backups/${name} (${Math.round(statSync(`${folder}/${name}`).size / 1024)} KB)`);
  return code;
}

function restore(path) {
  if (!process.argv.includes('--yes')) {
    console.log(`This puts the database back to ${path}. Everything newer is gone. Sure? Add --yes`);
    return 1;
  }
  const file = openSync(path, 'r');
  const command = ['pg_restore', '-U', 'candle', '-d', 'candle', '--clean', '--if-exists', '--single-transaction'];
  const code = inDatabase(command, [file, 'inherit', 'inherit']);
  closeSync(file);
  if (code === 0) console.log('The database is back.');
  return code;
}

const i = process.argv.indexOf('--restore');
const code = i > 0 ? restore(process.argv[i + 1]) : save();
if (code !== 0) console.log('Nothing was done, or it did not work. Read the lines above.');
process.exit(code);
