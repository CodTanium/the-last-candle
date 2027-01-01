// LAB 3. Open the game line and speak with it like the game does.   node 3-line.mjs     (run lab 2 first)
import { createRequire } from 'node:module';
const { WebSocket } = createRequire(new URL('../../../../homepage/server/package.json', import.meta.url))('ws'); // the same package as our server
const site = 'http://localhost:8090', t0 = Date.now(), show = (way, m) => console.log(`${String(Date.now() - t0).padStart(5)} ms  ${way}  ${JSON.stringify(m).slice(0, 118)}`);

const { token } = await (await fetch(site + '/api/game/login', { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ login: 'LabRuna', password: 'seven small candles' }) })).json();
const line = new WebSocket(site.replace('http', 'ws') + '/ws');
const say = (m) => { show('game   -> server', m.token ? { ...m, token: m.token.slice(0, 6) + '...' } : m); line.send(JSON.stringify(m)); };

line.on('open', () => say({ t: 'hello', token }));
line.on('message', (d) => {
  const m = JSON.parse(d); show('server -> game  ', m);
  if (m.t === 'welcome' && !m.heroes.length) say({ t: 'create', name: 'Lab Isolde', calling: 'Lancer', look: '2,1,0,3' });
  else if (m.t === 'welcome') say({ t: 'play', id: m.heroes[0].id });
  else if (m.t === 'play') { say({ t: 'step', place: 'Village', weapon: 'spear', x: 1, y: 0, z: 2, yaw: 90, life: 1, blows: 0 }); say({ t: 'talk', text: 'Hello from lab 3' }); }
  else if (m.t === 'talk' && m.list.some((l) => l.Text === 'Hello from lab 3')) line.close(1000);
});
line.on('close', (code) => console.log('line closed, code', code));
