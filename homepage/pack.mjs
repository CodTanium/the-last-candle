// Packs everything a server needs (website, wiki, API, game line) into one small file: dist/last-candle-server.tar.gz.
//   node pack.mjs
// Your .env never goes in: the list comes from git, and git ignores it. The server makes its own secrets with setup.mjs.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, statSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('..', import.meta.url)), out = 'dist/last-candle-server.tar.gz';
const files = execFileSync('git', ['ls-files', '-co', '--exclude-standard', '-z', 'homepage', 'website'], { cwd: root, maxBuffer: 1 << 26 }).toString().split('\0').filter((f) => f && existsSync(root + f));
const secret = files.filter((f) => /(^|\/)\.env$|\.db$|(^|\/)private\//.test(f));
if (secret.length) { console.log('STOP: these must not leave this PC:', secret.join(', ')); process.exit(1); }
mkdirSync(`${root}dist`, { recursive: true });
writeFileSync(`${root}dist/pack.list`, files.join('\n'));
execFileSync('tar', ['-czf', out, '-T', 'dist/pack.list'], { cwd: root });
console.log(`${out}: ${files.length} files, ${(statSync(root + out).size / 1048576).toFixed(1)} MB`);
