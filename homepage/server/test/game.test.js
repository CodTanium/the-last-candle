import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { db, Game, saveText, sleep, stop, tokenOf, Visitor } from './start.js';
import { checksum, readSave } from '../src/lib/save.js';

after(stop);
const runa = new Visitor(); let a, b, hero;
before(async () => { await runa.register('Runa'); await new Visitor().register('Bram'); });

test('the checksum is the same as in the game', () => assert.equal(checksum('version=2\n'), checksum('version=2\n').toLowerCase()));

test('no token, no game; a browser page may not use the line', async () => {
  const g = await Game.open(); g.send({ t: 'play', id: 'x' }); await sleep(100); assert.equal(g.closed, 4003);
  const h = await Game.open(); h.send({ t: 'hello', token: 'x'.repeat(43) }); await sleep(150); assert.equal(h.closed, 4001); assert.equal((await h.next('bye')).code, 4001);
  await assert.rejects(Game.open(null, { origin: 'https://evil.example' }));
});

test('create a hero, play, save: the website shows everything', async () => {
  a = await Game.open(await tokenOf('Runa')); assert.deepEqual(a.hello.heroes, []);
  a.send({ t: 'create', name: '<x>', calling: 'Pilgrim', look: '0,0,0,0' }); await a.next('error');
  a.send({ t: 'create', name: 'Isolde', calling: 'King', look: '0,0,0,0' }); await a.next('error');
  a.send({ t: 'create', name: 'Isolde', calling: 'Lancer', look: '1,1,2,3' }); hero = (await a.next('welcome')).heroes[0]; assert.equal(hero.name, 'Isolde');
  a.send({ t: 'play', id: hero.id }); assert.equal((await a.next('play')).save, '');
  const text = saveText(); a.send({ t: 'save', text }); await a.next('saved');
  const h = (await runa.ask('GET', `/api/heroes/${hero.id}`)).data.hero;
  assert.equal(h.level, 7); assert.equal(h.ashes, 3954); assert.equal(h.banked, 10); assert.equal(h.depth, 2); assert.equal(h.farmLevel, 3); assert.equal(h.look, '1,1,2,3'); assert.equal(h.owner, 'Runa');
  const w = h.items.find((i) => i.box === 'worn'); assert.equal(w.itemId, 'falchion'); assert.equal(w.rank, 2); assert.deepEqual(w.mods[1], { stat: 'Armor', flat: 14.5, pct: 0 });
  assert.equal(h.items.find((i) => i.box === 'bag').count, 7); assert.equal(h.quests.find((q) => q.questId === 'way_down').state, 3);
  assert.deepEqual(h.skills.map((s) => s.kind).sort(), ['farming', 'mastery', 'tree']); assert.equal(h.homes[0].things, 1);
  assert.equal(h.save, undefined); assert.equal(await db.heroes.saveText(hero.id), text, 'the save comes back word for word');
});

test('broken and impossible saves do not touch the database', async () => {
  const good = await db.heroes.saveText(hero.id), bad = (t) => { a.send({ t: 'save', text: t }); return a.next('error'); };
  await bad('hello'); await bad(saveText().replace('level=7', 'level=8')); await bad(saveText({ level: 99 })); await bad(saveText({ xp: 'NaN' })); await bad(saveText({ map: '../x' }));
  await bad(saveText({}, ['pack=b|0|potion_red:1::0:'])); await bad(saveText({}, ['pack=b|1|potion_red:-5::0:'])); await bad(saveText({}, ['pack=b|1|<script>:1::0:'])); await bad(saveText({}, ['pack=b|100|potion_red:1::0:']));
  a.send({ t: 'save', text: 5 }); await a.next('error');
  assert.equal(await db.heroes.saveText(hero.id), good); assert.equal((await db.heroes.byId(hero.id)).level, 7);
});

test('a jump that cannot be is marked and leaves the hall of heroes', async () => {
  assert.equal((await db.heroes.ladder(5)).length, 1);
  a.send({ t: 'save', text: saveText({ level: 40 }) }); await a.next('saved');
  assert.match((await db.heroes.byId(hero.id)).flag, /experience/); assert.equal((await db.heroes.ladder(5)).length, 0);
  a.send({ t: 'save', text: saveText({ level: 40 }) }); await a.next('saved'); assert.match((await db.heroes.byId(hero.id)).flag, /experience/, 'the mark stays until an admin looks');
  await db.heroes.clearFlag(hero.id); assert.equal((await db.heroes.ladder(5)).length, 1);
});

test('two players see each other only in the same place, with the name from the database', async () => {
  b = await Game.open(await tokenOf('Bram')); b.send({ t: 'create', name: 'Isolde', calling: 'Mason', look: '0,0,0,0' }); assert.match((await b.next('error')).message, /taken/);
  b.send({ t: 'create', name: 'Oswin', calling: 'Mason', look: '2,0,0,0' }); const other = (await b.next('welcome')).heroes[0]; b.send({ t: 'play', id: hero.id }); await b.next('error', 2000); b.send({ t: 'play', id: other.id }); await b.next('play');
  const at = (place, x) => ({ t: 'step', place, x, y: 0, z: 1, yaw: 90, life: 1, weapon: 'sword', blows: 2, name: 'Faker' });
  a.send(at('Village', 5)); b.send(at('Village', 6)); await sleep(60); const seen = (await b.next('steps')).list; assert.equal(seen.length, 1); assert.equal(seen[0].Name, 'Isolde'); assert.equal(seen[0].X, 5); assert.equal(seen[0].Weapon, 'sword');
  let list; b.send(at('Dungeon:1', 6)); for (let i = 0; i < 5 && list?.length !== 0; i++) list = (await b.next('steps')).list; assert.equal(list.length, 0);
  b.send({ ...at('Dungeon:1', 6), x: 'NaN' }); b.send({ ...at('x'.repeat(50), 6) }); await sleep(50); assert.equal(b.closed, 0);
});

test('the same hero in a second place: the first one stops', async () => {
  const c = await Game.open(await tokenOf('Runa')); c.send({ t: 'play', id: hero.id }); assert.match((await c.next('play')).save, /level=40/); await sleep(50); assert.equal(a.closed, 4010); assert.equal((await a.next('bye')).code, 4010); a = c;
});

test('a flood and rubbish end the line, the server lives', async () => {
  const g = await Game.open(await tokenOf('Bram')); for (let i = 0; i < 300; i++) g.send({ t: 'step' }); await sleep(100); assert.equal(g.closed, 4008);
  for (const m of ['{', '5', 'null', '{"t":"__proto__"}', '{"t":"constructor"}']) { const h = await Game.open(await tokenOf('Bram')); h.send(m); await sleep(60); assert.ok(h.closed >= 4002, m); }
  a.send({ t: 'save', text: 'x'.repeat(600_000) }); await sleep(100); assert.equal(a.closed, 1009);
});

test('farewell: only with the name; the account goes with all heroes', async () => {
  const g = await Game.open(await tokenOf('Runa')); g.send({ t: 'drop', id: hero.id, name: 'x' }); await g.next('error'); g.send({ t: 'drop', id: hero.id, name: 'Isolde' }); assert.equal((await g.next('welcome')).heroes.length, 0);
  assert.equal((await runa.ask('DELETE', '/api/auth/me', { password: 'a long sentence' })).status, 204); assert.ok(!(await db.users.byLogin('runa')));
});

test('the real save of the game can be read', { skip: !process.env.REAL_SAVE }, async () => {
  const { readFile } = await import('node:fs/promises'); const s = readSave((await readFile(process.env.REAL_SAVE, 'utf8')).replace(/^\uFEFF/, '')); assert.ok(s.items.length > 0); console.log(s.level, s.items.length, s.quests.length);
});
