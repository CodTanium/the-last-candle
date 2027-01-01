// Book ch. 31 (Socket.IO: talking in both directions). We use `ws`: the plain WebSocket that Unity speaks too.
// THE GAME SERVER. One open line for each player:
//
//   game -> server                              server -> game
//   hello  { token }                            welcome { name, heroes }
//   create { name, calling, look }              welcome { name, heroes }
//   drop   { id, name }                         welcome { name, heroes }
//   play   { id }                               play    { hero, save }
//   step   { place, x, y, z, yaw, ... }  12/s   steps   { list }   everybody in the same place, 12/s
//   save   { text }                             saved   { }        or   error { message }
//   leave  { }                                  welcome { name, heroes }
//   talk   { text }                             talk    { list, gone }   the chat, together with the website
//                                               bye     { code }         the last word before the server closes the line
import { WebSocketServer } from 'ws';
import { makeHero } from './lib/heroes.js';
import { BadSave, readSave, strange } from './lib/save.js';
import { createTalk } from './lib/talk.js';
import { userOfToken } from './lib/token.js';

const MAX_LINES = 300, MAX_PER_ADDRESS = 12, MAX_SEEN = 40, MAX_MESSAGE = 500_000;
const WEAPONS = ['', 'sword', 'axe', 'club', 'dagger', 'spear'];
const num = (v, max) => (typeof v === 'number' && Math.abs(v) <= max ? Math.round(v * 100) / 100 : null);

/** Some hosts (Render) swallow the number of the goodbye: the game then hears only silence. So the reason goes as a normal message first. */
function bye(ws, code, why) {
  if (ws.readyState === 1) ws.send(JSON.stringify({ t: 'bye', code }));
  ws.close(code, why);
}

export function createHub(server, db, { items = new Set(), address = (req) => req.socket.remoteAddress, tick = 83, ear = 1000 } = {}) {
  const wss = new WebSocketServer({ server, path: '/ws', maxPayload: MAX_MESSAGE, perMessageDeflate: false, verifyClient: ({ req, origin }, done) => {
    if (origin) return done(false, 403); // a browser always sends Origin, the game never does: no web page may use this line
    const from = address(req), same = [...lines].filter((l) => l.from === from).length;
    done(lines.size < MAX_LINES && same < MAX_PER_ADDRESS, 503);
  } });
  const talk = createTalk(db), told = ({ id, name, place, text }) => ({ Id: id, Name: name, Web: place === 'web', Text: text });
  let heard = null, hearing = false; // chat lines that the players have already
  const lines = new Set(); // all open lines
  const playing = new Map(); // hero id -> line. One hero plays in one place only.

  wss.on('connection', (ws, req) => {
    const me = { ws, from: address(req), user: null, hero: null, step: null, alive: true, budget: 60, at: Date.now(), saveAt: 0, work: Promise.resolve(), waiting: 0 };
    lines.add(me);
    const late = setTimeout(() => { if (!me.user) bye(ws, 4001, 'no login'); }, 10_000);
    ws.on('pong', () => { me.alive = true; });
    ws.on('error', () => {});
    ws.on('close', () => { clearTimeout(late); lines.delete(me); stop(me); });
    ws.on('message', (data, binary) => {
      const now = Date.now(); // a bucket that fills with 40 messages a second; an empty bucket ends the line
      me.budget = Math.min(80, me.budget + (now - me.at) * 0.04); me.at = now;
      if (binary || (me.budget -= 1) < 0) return bye(ws, 4008, 'too fast');
      let m;
      try { m = JSON.parse(data); } catch { return bye(ws, 4002, 'not JSON'); }
      if (typeof m !== 'object' || m === null) return bye(ws, 4002, 'not JSON');
      if (m.t === 'step') return step(me, m); // no database: at once
      const act = Object.hasOwn(acts, m.t) ? acts[m.t] : null;
      if (!act || (m.t !== 'hello' && !me.user)) return bye(ws, 4003, 'not now');
      if (++me.waiting > 10) return bye(ws, 4008, 'too fast');
      // one after the other for each player, so two saves never cross
      me.work = me.work.then(() => act(me, m)).catch((err) => {
        if (!err.expose && !(err instanceof BadSave)) console.error('game server:', err);
        say(me, { t: 'error', message: err.expose ? err.message : err instanceof BadSave ? `The server cannot read this save (${err.message}).` : 'The server had a problem.' });
      }).finally(() => { me.waiting--; });
    });
  });

  const say = (l, m) => { if (l.ws.readyState === 1 && l.ws.bufferedAmount < 1_000_000) l.ws.send(JSON.stringify(m)); };
  const refuse = (message) => { throw Object.assign(new Error(message), { expose: true }); };
  const stop = (l) => { if (l.hero && playing.get(l.hero.id) === l) playing.delete(l.hero.id); l.hero = null; l.step = null; };
  const welcome = async (l) => say(l, { t: 'welcome', name: l.user.name, heroes: (await db.heroes.ofUser(l.user.id)).map(({ id, name, calling, look, level, map, played }) => ({ id, name, calling, look, level, map, played })) });
  const myHero = async (l, id) => { const h = typeof id === 'string' && id.length === 36 ? await db.heroes.byId(id) : null; return h?.userId === l.user.id ? h : refuse('No such hero.'); };

  const acts = {
    async hello(l, m) {
      if (l.user) return;
      l.user = await userOfToken(db, m.token);
      if (!l.user) return bye(l.ws, 4001, 'no login');
      await welcome(l);
    },
    async create(l, m) {
      await makeHero(db, l.user.id, m);
      await welcome(l);
    },
    async drop(l, m) {
      const h = await myHero(l, m.id);
      if (m.name !== h.name) refuse('Write the name of the hero to say goodbye.');
      if (playing.has(h.id)) refuse('This hero is playing right now.');
      await db.heroes.remove(h.id);
      await welcome(l);
    },
    async play(l, m) {
      const h = await myHero(l, m.id);
      stop(l);
      const other = playing.get(h.id);
      if (other) { stop(other); bye(other.ws, 4010, 'playing in another place'); await other.work; } // its last save first
      const { id, name, calling, look, level } = h;
      const fresh = await db.heroes.byId(id);
      if (!lines.has(l)) return; // this line closed while the database worked
      if (!fresh || playing.has(id)) return say(l, { t: 'error', message: 'Try again in a moment.' }); // gone, or another line was faster
      l.hero = fresh; l.saveAt = Date.now(); playing.set(id, l);
      say(l, { t: 'play', hero: { id, name, calling, look, level }, save: await db.heroes.saveText(id) });
      say(l, { t: 'talk', list: (await db.chat.latest(20)).map(told), gone: [] });
    },
    async save(l, m) {
      const hero = l.hero; // the line can close while the database works
      if (!hero) return;
      const s = readSave(m.text), now = Date.now(), seconds = Math.min(86_400, Math.round((now - l.saveAt) / 1000));
      s.look = s.look ?? hero.look;
      const flag = strange(hero, s, seconds, items);
      if (flag) console.log(`strange save, hero ${hero.id}: ${flag}`);
      await db.heroes.save(hero.id, s, m.text, flag, seconds);
      l.saveAt = now; Object.assign(hero, { level: s.level, xp: s.xp, ashes: s.ashes, banked: s.banked, look: s.look });
      say(l, { t: 'saved' });
    },
    async talk(l, m) {
      if (!l.hero) return;
      await talk.speak(l.user.id, l.hero.name, 'game', m.text);
      await listen();
    },
    async leave(l) { stop(l); await welcome(l); },
  };

  // Where a player stands. Name, look and level come from the DATABASE: nobody can walk around with another name.
  function step(l, m) {
    if (!l.hero) return;
    const s = { X: num(m.x, 5000), Y: num(m.y, 5000), Z: num(m.z, 5000), Yaw: num(m.yaw, 1000), Life: num(m.life, 2), Blows: num(m.blows, 1e9) };
    if (Object.values(s).includes(null) || typeof m.place !== 'string' || m.place.length > 40 || !WEAPONS.includes(m.weapon)) return;
    l.step = { ...s, Weapon: m.weapon, place: m.place, at: Date.now() };
  }

  // 12 times a second: everybody hears about the others in the same place. The nearest ones when there are many.
  const beat = setInterval(() => {
    const places = new Map(), now = Date.now();
    for (const l of playing.values()) if (l.step && now - l.step.at < 5000) { if (!places.has(l.step.place)) places.set(l.step.place, []); places.get(l.step.place).push(l); }
    for (const l of playing.values()) {
      let near = (l.step ? places.get(l.step.place) ?? [] : []).filter((o) => o !== l);
      if (near.length === 0 && l.alone) continue; // nothing new to tell
      l.alone = near.length === 0;
      if (near.length > MAX_SEEN) { const d = (o) => (o.step.X - l.step.X) ** 2 + (o.step.Z - l.step.Z) ** 2; near = near.sort((a, b) => d(a) - d(b)).slice(0, MAX_SEEN); }
      say(l, { t: 'steps', list: near.map((o) => { const { place, at, ...s } = o.step; return { Id: o.hero.id, Name: o.hero.name, Look: o.hero.look, Level: o.hero.level, ...s }; }) });
    }
  }, tick);

  // The chat: once a second, only while somebody plays. New lines go out, removed lines are taken back.
  async function listen() {
    if (hearing || playing.size === 0) return;
    hearing = true;
    try {
      const now = await db.chat.latest(40), ids = new Set(now.map((l) => l.id)), from = now.length < 40 ? 0 : now[0].id; // older ones only left the window
      const list = now.filter((l) => !heard?.has(l.id)).map(told), gone = heard ? [...heard].filter((id) => !ids.has(id) && id >= from) : [];
      heard = ids;
      if (list.length || gone.length) for (const l of playing.values()) say(l, { t: 'talk', list, gone });
    } catch (err) { console.error('chat:', err.message); } finally { hearing = false; }
  }
  const ears = setInterval(listen, ear);

  // Every 30 s: is the line still there? And is the account still allowed to be here?
  const care = setInterval(async () => {
    for (const l of lines) {
      if (!l.alive) { l.ws.terminate(); continue; }
      l.alive = false; l.ws.ping();
      if (!l.user) continue;
      const u = await db.users.byId(l.user.id).catch(() => l.user);
      if (!u || u.banned || u.loginVersion !== l.user.loginVersion) bye(l.ws, 4001, 'login ended');
    }
  }, 30_000);

  return {
    playing: () => playing.size,
    async close() {
      clearInterval(beat); clearInterval(care); clearInterval(ears);
      const works = [...lines].map((l) => { bye(l.ws, 1012, 'the server restarts'); return l.work; });
      await Promise.allSettled(works);
      wss.close();
    },
  };
}
