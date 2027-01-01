// Starts nginx, the API and the game server in one container. If one of them stops, all stop, and Render starts the container again.
import { spawn } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';

// Render says in PORT where it knocks. nginx.conf has the names and the port of docker-compose.yml.
const port = Number(process.env.PORT) || 10000;
writeFileSync('/tmp/nginx.conf', readFileSync('/etc/nginx/nginx.conf', 'utf8')
  .replace('listen 8080;', `listen ${port};`).replace('worker_processes auto;', 'worker_processes 1;')
  .replaceAll('http://api:', 'http://127.0.0.1:').replaceAll('http://game:', 'http://127.0.0.1:'));

const run = (name, file, ...args) => { const p = spawn(file, args, { stdio: 'inherit' }); p.on('exit', (code) => stop(`${name} stopped (${code})`, 1)); p.on('error', (err) => stop(`${name}: ${err.message}`, 1)); return p; };
let ending = false;
const all = [run('game', 'node', 'src/game.js'), run('api', 'node', 'src/server.js'), run('nginx', 'nginx', '-c', '/tmp/nginx.conf', '-g', 'daemon off;')];

function stop(why, code) {
  if (ending) return;
  ending = true;
  console.log(`${why}: closing everything`);
  // First the two programs: the game server says goodbye to the players and writes the last saves. nginx holds their lines, so it goes last.
  const end = (p) => new Promise((ok) => { if (!p.pid || p.exitCode !== null || p.signalCode !== null) return ok(); p.once('exit', ok); p.kill('SIGTERM'); });
  Promise.all([end(all[0]), end(all[1])]).then(() => end(all[2])).then(() => process.exit(code));
  setTimeout(() => process.exit(code), 12_000).unref();
}
for (const s of ['SIGINT', 'SIGTERM', 'SIGQUIT']) process.on(s, () => stop(s, 0));
