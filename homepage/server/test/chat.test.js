// The chat between website and game, heroes made on the website, and old saves that come online.
import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { db, Game, saveText, sleep, stop, tokenOf, Visitor } from './start.js';
import { cleanLine } from '../src/lib/talk.js';

after(stop);
const runa = new Visitor(), bram = new Visitor(), root = new Visitor(); let g, hero;
const lines = async (v) => (await v.ask('GET', '/api/chat')).data.lines, say = (v, text) => v.ask('POST', '/api/chat', { text });
before(async () => { await runa.register('Runa'); await bram.register('Bram'); await root.register('Root'); await db.users.setRole((await db.users.byLogin('root')).id, 'admin'); await root.ask('POST', '/api/auth/login', { login: 'Root', password: 'a long sentence' }); });

test('clean lines: no tricks with invisible signs', () => {
  assert.equal(cleanLine('  a \n\t b\u0000c '), 'a b c'); assert.equal(cleanLine('\u202Eevil\u200B'), 'evil'); assert.equal(cleanLine('Å é \u{1F56F}'), 'Å é \u{1F56F}'); assert.equal(cleanLine(5), ''); assert.equal(cleanLine('\u200B \u2066'), '');
});

test('a hero from the website', async () => {
  assert.equal((await new Visitor().open().then((v) => v.ask('POST', '/api/heroes', {}))).status, 401);
  assert.equal((await runa.ask('POST', '/api/heroes', { name: '<b>', calling: 'Lancer', look: '1,1,2,3' })).data.fields.name.length > 5, true);
  assert.equal((await runa.ask('POST', '/api/heroes', { name: 'Isolde', calling: 'King', look: '1,1,2,3' })).status, 400);
  assert.equal((await runa.ask('POST', '/api/heroes', { name: 'Isolde', calling: 'Lancer', look: '99' })).status, 400);
  const r = await runa.ask('POST', '/api/heroes', { name: 'Isolde', calling: 'Lancer', look: '1,1,2,3' }); assert.equal(r.status, 201); hero = r.data.hero.id;
  assert.equal((await bram.ask('POST', '/api/heroes', { name: 'isolde', calling: 'Mason', look: '1,1,2,3' })).status, 409);
});

test('an old save comes online once, with a mark, and the game loads it', async () => {
  const text = saveText();
  assert.equal((await bram.ask('POST', `/api/heroes/${hero}/bring`, { text })).status, 404, 'somebody else');
  assert.equal((await runa.ask('POST', `/api/heroes/${hero}/bring`, { text: text.replace('level=7', 'level=8') })).status, 400);
  assert.equal((await runa.ask('POST', `/api/heroes/${hero}/bring`, {})).status, 400);
  assert.equal((await runa.ask('POST', `/api/heroes/${hero}/bring`, { text: 'x'.repeat(700_000) })).status, 413);
  assert.equal((await runa.ask('POST', '/api/heroes', { name: 'x'.repeat(30_000) })).status, 413, 'everything else stays small');
  const big = saveText({}, Array.from({ length: 900 }, (_, i) => `pack=x|${i}|${'y'.repeat(50)}`)); assert.ok(big.length > 40_000);
  assert.equal((await runa.ask('POST', `/api/heroes/${hero}/bring`, { text: big })).status, 204);
  assert.equal((await runa.ask('POST', `/api/heroes/${hero}/bring`, { text })).status, 409, 'only into an empty hero');
  const h = (await runa.ask('GET', `/api/heroes/${hero}`)).data.hero; assert.equal(h.level, 7); assert.match(h.flag, /offline/); assert.equal((await db.heroes.ladder(5)).length, 0);
  g = await Game.open(await tokenOf('Runa')); g.send({ t: 'talk', text: 'too early' }); g.send({ t: 'play', id: hero }); assert.equal((await g.next('play')).save, big); assert.deepEqual((await g.next('talk')).list, []);
});

test('website to game and back; names come from the database', async () => {
  assert.equal((await new Visitor().open().then((v) => v.ask('GET', '/api/chat'))).status, 401);
  assert.equal((await say(bram, 'Is the train here? <script>')).status, 201);
  const heard = (await g.next('talk')).list; assert.equal(heard.length, 1); assert.deepEqual({ ...heard[0], Id: 0 }, { Id: 0, Name: 'Bram', Web: true, Text: 'Is the train here? <script>' });
  g.send({ t: 'talk', text: 'Yes, ten minutes', name: 'Faker' }); const own = (await g.next('talk')).list; assert.equal(own.at(-1).Name, 'Isolde'); assert.equal(own.at(-1).Web, false);
  const l = await lines(bram); assert.deepEqual(l.map((x) => [x.name, x.place, x.mine]), [['Bram', 'web', true], ['Isolde', 'game', false]]); assert.equal(l[1].account, undefined); assert.equal(l[1].userId, undefined);
  assert.equal((await lines(root))[1].account, 'Runa', 'an admin sees who it is');
});

test('empty, long, the same again, too fast', async () => {
  assert.equal((await say(bram, ' \u200B ')).status, 400); assert.equal((await say(bram, 'x'.repeat(201))).status, 400); assert.equal((await say(bram, 5)).status, 400);
  assert.equal((await say(bram, 'one')).status, 201); assert.equal((await say(bram, 'one')).status, 400);
  const all = []; for (let i = 0; i < 6; i++) all.push((await say(bram, `n${i}`)).status); assert.ok(all.includes(429), all.join());
});

test('remove a line: your own, or any as admin; the game takes it back', async () => {
  const l = await lines(runa), theirs = l.find((x) => x.name === 'Bram').id, mine = l.find((x) => x.mine).id;
  assert.equal((await runa.ask('DELETE', `/api/chat/${theirs}`)).status, 404); assert.equal((await runa.ask('DELETE', '/api/chat/x')).status, 404);
  assert.equal((await runa.ask('DELETE', `/api/chat/${mine}`)).status, 204);
  assert.equal((await root.ask('DELETE', `/api/chat/${theirs}`)).status, 204);
  const gone = []; for (let i = 0; i < 30 && !gone.includes(theirs); i++) gone.push(...(await g.next('talk')).gone); assert.ok(gone.includes(mine));
  assert.ok(!(await lines(bram)).some((x) => x.id === theirs || x.id === mine)); assert.equal((await db.log.list(1))[0].action, 'remove chat line');
});

test('silence: an admin switches a voice off and on', async () => {
  const id = (await db.users.byLogin('runa')).id;
  assert.equal((await bram.ask('PATCH', `/api/admin/users/${id}`, { muted: true })).status, 403); assert.equal((await root.ask('PATCH', `/api/admin/users/${id}`, { muted: 'yes' })).status, 400);
  assert.equal((await root.ask('PATCH', `/api/admin/users/${id}`, { muted: true })).data.user.muted, true);
  assert.equal((await say(runa, 'hello?')).status, 403); g.send({ t: 'talk', text: 'hello?' }); assert.match((await g.next('error')).message, /voice/); assert.equal((await runa.ask('GET', '/api/heroes')).status, 200, 'still logged in');
  assert.equal((await root.ask('PATCH', `/api/admin/users/${id}`, { muted: false })).status, 200); assert.equal((await say(runa, 'hello again')).status, 201);
});

test('old lines and lines of a deleted account are gone', async () => {
  await db.chat.clean(30); assert.ok((await lines(bram)).length > 0);
  assert.equal((await runa.ask('DELETE', '/api/auth/me', { password: 'a long sentence' })).status, 204); assert.ok(!(await lines(bram)).some((l) => l.name === 'Runa'));
  await sleep(20); await db.chat.clean(0); assert.equal((await lines(bram)).length, 0);
});
