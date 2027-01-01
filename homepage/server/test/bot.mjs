// A second player for tests of the real server: makes the test accounts, walks a circle in the village, and cleans up.
//   node test/bot.mjs make | walk | steal (plays the hero of TestRuna in a second place) | clean        SITE=http://localhost:8090
const site = process.env.SITE ?? 'http://localhost:8090', password = 'a long sentence', names = ['TestRuna', 'TestOswin'];
async function visitor() {
  let cookie = '', csrf = '';
  const ask = async (method, path, body) => {
    const r = await fetch(site + path, { method, headers: { cookie, 'x-csrf-token': csrf, 'content-type': 'application/json' }, body: body && JSON.stringify(body) });
    const c = r.headers.getSetCookie().find((x) => x.startsWith('candle.sid=')); if (c) cookie = c.split(';')[0];
    const d = r.status === 204 ? {} : await r.json(); if (d.csrf) csrf = d.csrf; return { status: r.status, ...d };
  };
  await ask('GET', '/api/auth/me');
  return ask;
}
const what = process.argv[2];
if (what === 'make') for (const name of names) { const v = await visitor(); console.log(name, (await v('POST', '/api/auth/register', { name, email: `${name}@test.example`, password })).status); }
if (what === 'clean') for (const name of names) { const v = await visitor(); if ((await v('POST', '/api/auth/login', { login: name, password })).status === 200) console.log(name, 'removed', (await v('DELETE', '/api/auth/me', { password })).status); }
if (what === 'steal') {
  const { token } = await (await fetch(`${site}/api/game/login`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ login: names[0], password }) })).json();
  const { WebSocket } = await import('ws'), ws = new WebSocket(`${site.replace('http', 'ws')}/ws`);
  ws.on('open', () => ws.send(JSON.stringify({ t: 'hello', token }))); ws.on('message', (d) => { const m = JSON.parse(d); if (m.t === 'welcome') ws.send(JSON.stringify({ t: 'play', id: m.heroes.find((h) => h.name === 'Tst Isolde').id })); if (m.t === 'play' || m.t === 'bye') console.log('second place:', m.t, m.code ?? ''); });
  setTimeout(() => process.exit(), 30_000);
}
if (what === 'walk') {
  const { token } = await (await fetch(`${site}/api/game/login`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ login: names[1], password }) })).json();
  const { WebSocket } = await import('ws'), t0 = Date.now();
  const line = () => {
    const ws = new WebSocket(`${site.replace('http', 'ws')}/ws`); let on = false;
    ws.on('open', () => ws.send(JSON.stringify({ t: 'hello', token }))); ws.on('error', () => {});
    ws.on('message', (d) => { const m = JSON.parse(d); if (m.t === 'welcome') ws.send(JSON.stringify(m.heroes.length ? { t: 'play', id: m.heroes[0].id } : { t: 'create', name: 'Tst Oswin', calling: 'Reaver', look: '1,0,0,1' })); if (m.t === 'play') on = true; if (m.t === 'error') console.log(m.message); });
    const beat = setInterval(() => { if (!on || ws.readyState !== 1) return; const a = (Date.now() - t0) / 1500; ws.send(JSON.stringify({ t: 'step', place: 'Village', weapon: 'axe', x: -9 + 2.5 * Math.cos(a), y: 0, z: -9 + 2.5 * Math.sin(a), yaw: (-a * 180) / Math.PI % 360, life: 1, blows: Math.floor(a) })); }, 83);
    ws.on('close', () => { clearInterval(beat); setTimeout(line, 1500); });
  };
  const v = await visitor(); await v('POST', '/api/auth/login', { login: names[1], password }); await v('POST', '/api/chat', { text: `Good evening from the website, ${new Date().toLocaleTimeString('en-GB')}` });
  line(); setTimeout(() => process.exit(), 1000 * Number(process.argv[3] ?? 200));
}
