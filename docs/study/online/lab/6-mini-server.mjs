// LAB 6. The whole system in one small file: page, API, game line, database (a JSON file).   node 6-mini-server.mjs     then open http://localhost:4300
import { createServer } from 'node:http';
import { createHash, randomBytes, scryptSync, timingSafeEqual } from 'node:crypto';
import { createRequire } from 'node:module';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
const { WebSocketServer } = createRequire(new URL('../../../../homepage/server/package.json', import.meta.url))('ws');

// 1. DATABASE: one JSON file. The real one: PostgreSQL, homepage/server/src/db/schema.sql
const file = new URL('./mini-db.json', import.meta.url);
const db = existsSync(file) ? JSON.parse(readFileSync(file)) : { users: {}, tokens: {}, heroes: {} };
const keep = () => writeFileSync(file, JSON.stringify(db, null, 1));
const sha = (t) => createHash('sha256').update(t).digest('hex');
const slow = (password, salt) => scryptSync(password, salt, 32).toString('hex');
if (!db.users.runa) { const salt = randomBytes(16).toString('hex'); db.users.runa = { salt, hash: slow('seven small candles', salt) }; keep(); }

// 2. API and PAGE: question and answer. The real ones: Express in app.js, React in homepage/client
const page = `<!doctype html><meta charset="utf-8"><title>Mini candle</title><h1>Heroes</h1><ul></ul><script>
const show = async () => { const list = await (await fetch('/api/heroes')).json(); document.querySelector('ul').replaceChildren(...list.map((h) => Object.assign(document.createElement('li'), { textContent: h.name + ', level ' + h.level }))); };
show(); setInterval(show, 3000);</script>`;
const web = createServer(async (req, res) => {
  const answer = (status, data) => { res.writeHead(status, { 'content-type': 'application/json' }); res.end(JSON.stringify(data)); };
  if (req.url === '/') { res.writeHead(200, { 'content-type': 'text/html' }); return res.end(page); }
  if (req.url === '/api/heroes') return answer(200, Object.entries(db.heroes).map(([name, h]) => ({ name, level: h.level })));
  if (req.url === '/api/login' && req.method === 'POST') {
    let text = ''; for await (const part of req) { text += part; if (text.length > 1000) return answer(413, { error: 'Too big.' }); }
    let m; try { m = JSON.parse(text); } catch { return answer(400, { error: 'Not JSON.' }); }
    const user = Object.hasOwn(db.users, String(m?.login)) ? db.users[m.login] : null;
    if (!user || !timingSafeEqual(Buffer.from(slow(String(m.password), user.salt)), Buffer.from(user.hash))) return answer(401, { error: 'Wrong name or password.' });
    const token = randomBytes(32).toString('base64url'); db.tokens[sha(token)] = m.login; keep();   // only the hash is kept
    return answer(200, { token });
  }
  answer(404, { error: 'There is nothing here.' });
});

// 3. GAME LINE: one open line for each player. The real one: homepage/server/src/hub.js
const lines = new WebSocketServer({ server: web, path: '/ws', maxPayload: 10_000 });
lines.on('connection', (ws) => {
  let me = null; const say = (m) => ws.send(JSON.stringify(m));
  ws.on('error', () => {});
  ws.on('message', (data) => {
    let m; try { m = JSON.parse(data); } catch { return ws.close(4002, 'not JSON'); }
    if (m?.t === 'hello') { me = db.tokens[sha(String(m.token))] ?? null; return me ? say({ t: 'welcome', name: me }) : ws.close(4001, 'no login'); }
    if (!me) return ws.close(4003, 'not now');
    if (m.t === 'save') {
      if (!Number.isInteger(m.level) || m.level < 1 || m.level > 50) return say({ t: 'error', message: 'Level must be 1 to 50.' });   // never trust the game
      db.heroes[me] = { level: m.level }; keep(); say({ t: 'saved' });
    }
  });
});
web.listen(4300, '127.0.0.1', () => console.log('Mini candle: http://localhost:4300'));
