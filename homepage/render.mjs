// Makes the small repo for Render: only the website, the wiki, the API and the game line (about 60 MB). The game itself (4 GB) stays out:
// Render clones the whole repo for every build and stops at 16 GB.
//   node render.mjs                 writes dist/render-repo and commits there. Nothing goes online.
//   node render.mjs --push          and sends it to GitHub. Render sees that and updates the website by itself.
// First time: make an empty repo on GitHub, then  git -C ../dist/render-repo remote add origin <address>
import { execFileSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('..', import.meta.url)), out = path.join(root, 'dist', 'render-repo');
const git = (cwd, ...args) => execFileSync('git', args, { cwd, maxBuffer: 1 << 26, stdio: ['ignore', 'pipe', 'pipe'] }).toString();
const files = git(root, 'ls-files', '-co', '--exclude-standard', '-z', 'homepage', 'website', 'LICENSE', 'CREDITS.md', '.gitignore').split('\0').filter((f) => f && existsSync(path.join(root, f)));
const secret = files.filter((f) => /(^|\/)\.env$|\.db$|(^|\/)private\//.test(f));
if (secret.length) { console.log('STOP: these must not leave this PC:', secret.join(', ')); process.exit(1); }

mkdirSync(out, { recursive: true });
if (!existsSync(path.join(out, '.git'))) git(out, 'init', '-q', '-b', 'online');
git(out, 'config', 'core.autocrlf', 'false');
for (const f of files) { mkdirSync(path.dirname(path.join(out, f)), { recursive: true }); copyFileSync(path.join(root, f), path.join(out, f)); }
copyFileSync(path.join(root, 'homepage/render/render.yaml'), path.join(out, 'render.yaml'));
writeFileSync(path.join(out, 'README.md'), 'Made by `homepage/render.mjs` of [The Last Candle](https://github.com/CodTanium/the-last-candle). Do not change files here: change them there and run the script again.\n');

// The list decides what is in the commit: a file that is gone in the game repo is gone here too.
const list = path.join(out, '.git', 'list');
writeFileSync(list, [...files, 'render.yaml', 'README.md'].join('\0'));
git(out, 'read-tree', '--empty');
git(out, 'add', '-f', `--pathspec-from-file=${list}`, '--pathspec-file-nul');
const version = readFileSync(path.join(root, 'VERSION'), 'utf8').trim(), from = git(root, 'rev-parse', '--short', 'HEAD').trim();
let changed = true;
try { git(out, 'diff', '--cached', '--quiet', 'HEAD'); changed = false; } catch { git(out, 'commit', '-q', '-m', `Version ${version}, from ${from}`); }
console.log(`dist/render-repo: ${files.length + 2} files, ${changed ? 'new commit' : 'nothing changed'}`);
if (process.argv.includes('--push')) { git(out, 'push', '-q', 'origin', 'online'); console.log('Pushed. Render builds it now (a few minutes).'); }
