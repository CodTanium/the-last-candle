// Starts the real app and the real game server on free ports with a TEST database. Never the real one.
import path from 'node:path';

process.env.NODE_ENV = 'test';
process.env.LOGIN_TRIES = '6';
process.env.NAME_TRIES = '9';
const type = process.env.DB_TYPE ?? 'postgres';
// Every test file has its own database (candle_test_chat, candle_test_game ...), so the files can run at the same time.
const testDb = `candle_test_${path.basename(process.argv[1] ?? 'x').split('.')[0].replace(/\W/g, '')}`;
if (type === 'postgres') {
  const url = new URL(process.env.POSTGRES_URL);
  const { default: pg } = await import('pg');
  const c = new pg.Client({ connectionString: url.href });
  await c.connect();
  if (!(await c.query("select 1 from pg_database where datname = $1", [testDb])).rowCount) await c.query(`create database ${testDb}`);
  await c.end();
  url.pathname = `/${testDb}`;
  process.env.POSTGRES_URL = url.href;
} else {
  const url = new URL(process.env.MONGO_URL);
  url.pathname = `/${testDb}`;
  process.env.MONGO_URL = url.href;
}
const { createServer } = await import('node:http');
const { openDb } = await import('../src/db/index.js');
const { createApp } = await import('../src/app.js');
const { createHub } = await import('../src/hub.js');
const { checksum } = await import('../src/lib/save.js');
const { WebSocket } = await import('ws');

export const db = await openDb();
await db.wipe();
const app = await createApp(db);
app.set('trust proxy', 1); // as behind nginx, so a test can come from another address (X-Forwarded-For)
const server = createServer(app), game = createServer();
const hub = createHub(game, db, { items: new Set(['falchion', 'potion_red']), tick: 20, ear: 40 });
await Promise.all([new Promise((ok) => server.listen(0, '127.0.0.1', ok)), new Promise((ok) => game.listen(0, '127.0.0.1', ok))]);
export const base = `http://127.0.0.1:${server.address().port}`;
export const wsUrl = `ws://127.0.0.1:${game.address().port}/ws`;
export async function stop() { await hub.close(); game.close(); server.closeAllConnections(); server.close(); await db.close(); setTimeout(() => process.exit(), 500).unref(); }

/** A visitor with a browser: keeps the cookie and the CSRF text. */
export class Visitor {
  cookie = ''; csrf = '';
  async ask(method, path, body, headers = {}) {
    const res = await fetch(base + path, { method, headers: { ...(this.cookie && { Cookie: this.cookie }), ...(this.csrf && { 'X-CSRF-Token': this.csrf }), ...(body !== undefined && { 'Content-Type': 'application/json' }), ...headers }, body: body === undefined ? undefined : typeof body === 'string' ? body : JSON.stringify(body) });
    const set = res.headers.getSetCookie().find((c) => c.startsWith('candle.sid=')); if (set) this.cookie = set.split(';')[0]; this.setCookie = set ?? this.setCookie;
    const text = await res.text(); const data = text ? JSON.parse(text) : null; if (data?.csrf) this.csrf = data.csrf;
    return { status: res.status, data, headers: res.headers };
  }
  async open() { await this.ask('GET', '/api/auth/me'); return this; }
  async register(name) { await this.open(); return this.ask('POST', '/api/auth/register', { name, email: `${name}@test.example`, password: 'a long sentence' }); }
}

/** A running game. */
export class Game {
  got = []; closed = 0; wait = [];
  static async open(token, options) {
    const g = new Game(); g.ws = new WebSocket(wsUrl, options);
    g.ws.on('message', (d) => { const m = JSON.parse(d); const i = g.wait.findIndex((w) => w.t === m.t); if (i >= 0) g.wait.splice(i, 1)[0].ok(m); else if (m.t !== 'steps') g.got.push(m); });
    g.ws.on('close', (code) => { g.closed = code; });
    await new Promise((ok, no) => { g.ws.on('open', ok); g.ws.on('error', no); });
    if (token) { g.send({ t: 'hello', token }); g.hello = await g.next('welcome'); }
    return g;
  }
  send(m) { this.ws.send(typeof m === 'string' ? m : JSON.stringify(m)); }
  next(t, ms = 5000) { const i = this.got.findIndex((m) => m.t === t); if (i >= 0) return Promise.resolve(this.got.splice(i, 1)[0]); return new Promise((ok, no) => { const w = { t, ok }; this.wait.push(w); setTimeout(() => no(new Error(`no "${t}" came, got ${JSON.stringify(this.got)}, closed ${this.closed}`)), ms).unref(); }); }
}
export const tokenOf = async (name) => (await new Visitor().ask('POST', '/api/game/login', { login: name, password: 'a long sentence' })).data.token;
export const sleep = (ms) => new Promise((ok) => setTimeout(ok, ms));

export function saveText(change = {}, extra = []) {
  const s = { version: 2, level: 7, xp: '183.505127', points: 6, gold: 0, materials: 0, health: '0.92', map: 'Village', ...change };
  const body = [...Object.entries(s).map(([k, v]) => `${k}=${v}`), 'tree=honed_edge:2', 'quest=way_down|3:1', 'quest=four_doors|0:0,0,0,0', 'pack=m|3954|10|0|0',
    'pack=w|weapon|falchion:1::0:12,1.20018291,0;1,14.5,0:2:1:0:0', 'pack=b|0|potion_red:7::0:', 'pack=k|sword|40', 'pack=f|a|3|1.5|0|0|0|0|0|0|0|wheat|0|0', 'pack=f|n|early:2', 'pack=d|2', 'pack=look|1,1,2,3|Runa', 'pack=hm|r|kettle:1|oak|white|gold|0', 'pack=hm|o|kettle:1|chair|1|0|1|0', ...extra].join('\n') + '\n';
  return `${body}checksum=${checksum(body)}\n`;
}
