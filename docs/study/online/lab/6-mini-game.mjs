// LAB 6, the game. It reads its own little server.txt, logs in and saves a hero.   node 6-mini-game.mjs [level]
import { existsSync, readFileSync } from 'node:fs';
const file = new URL('./mini-server.txt', import.meta.url);
const server = existsSync(file) ? readFileSync(file, 'utf8').trim() : 'http://localhost:4300';
console.log('1 address  ', server);
const r = await fetch(server + '/api/login', { method: 'POST', body: JSON.stringify({ login: 'runa', password: 'seven small candles' }) });
const { token, error } = await r.json(); console.log('2 login    ', r.status, error ?? `token ${token.slice(0, 6)}...`); if (!token) process.exit(1);
const line = new WebSocket(server.replace(/^http/, 'ws') + '/ws');
const say = (m) => line.send(JSON.stringify(m));
line.onopen = () => say({ t: 'hello', token });
line.onmessage = (e) => {
  const m = JSON.parse(e.data); console.log('3 server   ', e.data);
  if (m.t === 'welcome') say({ t: 'save', level: Number(process.argv[2] ?? 7) }); else line.close();
};
line.onclose = async () => console.log('4 website  ', JSON.stringify(await (await fetch(server + '/api/heroes')).json()));
