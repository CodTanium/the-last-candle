// npm test       (the database must run: docker compose up -d postgres)
import { after, test } from 'node:test';
import assert from 'node:assert/strict';
import { base, db, stop, Visitor, tokenOf } from './start.js';

after(stop);
const runa = new Visitor(), bram = new Visitor();

test('health tells which database runs', async () => {
  const r = await new Visitor().ask('GET', '/api/health');
  assert.deepEqual(r.data, { ok: true, database: process.env.DB_TYPE ?? 'postgres' });
  assert.equal(r.headers.get('x-powered-by'), null);
});

test('register: 201, a cookie that JavaScript cannot read, no hash in the answer, "role" is ignored', async () => {
  await runa.open();
  const r = await runa.ask('POST', '/api/auth/register', { name: 'Runa', email: 'Runa@Test.example', password: 'a long sentence', role: 'admin' });
  assert.equal(r.status, 201);
  assert.match(runa.setCookie, /HttpOnly/); assert.match(runa.setCookie, /SameSite=Lax/);
  assert.equal(r.data.user.role, 'player');
  assert.equal(r.data.user.email, 'runa@test.example');
  assert.doesNotMatch(JSON.stringify(r.data), /hash|scrypt|long sentence/i);
  assert.match((await db.users.byLogin('runa')).passwordHash, /^scrypt\$/);
});

test('register: bad fields say what is wrong; a taken name or email is 409', async () => {
  const v = await new Visitor().open();
  const r = await v.ask('POST', '/api/auth/register', { name: '<b>', email: 'nope', password: '1' });
  assert.equal(r.status, 400); assert.deepEqual(Object.keys(r.data.fields).sort(), ['email', 'name', 'password']);
  assert.equal((await v.ask('POST', '/api/auth/register', { name: 'RUNA', email: 'x@test.example', password: 'a long sentence' })).status, 409);
  const e = await v.ask('POST', '/api/auth/register', { name: 'Other', email: 'runa@test.example', password: 'a long sentence' });
  assert.equal(e.status, 409); assert.ok(e.data.fields.email);
});

test('CSRF: without the secret text nothing changes', async () => {
  const v = await new Visitor().open(); v.csrf = '';
  assert.equal((await v.ask('POST', '/api/auth/login', { login: 'runa', password: 'a long sentence' })).status, 403);
  assert.equal((await v.ask('POST', '/api/auth/login', { login: 'runa', password: 'a long sentence' }, { 'X-CSRF-Token': 'x'.repeat(32) })).status, 403);
});

test('login: name or email; wrong name and wrong password sound the same; objects are no way in', async () => {
  const v = await new Visitor().open(), before = v.cookie;
  const a = await v.ask('POST', '/api/auth/login', { login: 'nobody', password: 'a long sentence' }), b = await v.ask('POST', '/api/auth/login', { login: 'runa', password: 'wrong wrong' });
  assert.equal(a.status, 401); assert.deepEqual(a.data, b.data);
  assert.equal((await v.ask('POST', '/api/auth/login', { login: { $gt: '' }, password: { $gt: '' } })).status, 401);
  assert.equal((await v.ask('POST', '/api/auth/login', { login: "' or 1=1 --", password: "' or 1=1 --" })).status, 401);
  assert.equal((await v.ask('POST', '/api/auth/login', { login: 'RUNA@test.example', password: 'a long sentence' })).status, 200);
  assert.notEqual(v.cookie, before, 'a new session id at login');
  assert.equal((await v.ask('POST', '/api/auth/logout')).status, 204);
  assert.equal((await v.ask('GET', '/api/heroes')).status, 401);
});

test('a hero of somebody else does not exist for you', async () => {
  assert.equal((await bram.register('Bram')).status, 201);
  const h = await db.heroes.create({ userId: (await db.users.byLogin('runa')).id, name: 'Isolde', calling: 'Lancer', look: '0,1,0,0' });
  assert.equal((await runa.ask('GET', `/api/heroes/${h.id}`)).data.hero.name, 'Isolde');
  assert.equal((await bram.ask('GET', `/api/heroes/${h.id}`)).status, 404);
  assert.equal((await bram.ask('DELETE', `/api/heroes/${h.id}`, { name: 'Isolde' })).status, 404);
  assert.equal((await runa.ask('GET', "/api/heroes/1'%20or%201=1")).status, 404);
  assert.equal((await runa.ask('DELETE', `/api/heroes/${h.id}`, { name: 'x' })).status, 400);
  assert.equal((await runa.ask('DELETE', `/api/heroes/${h.id}`, { name: 'Isolde' })).status, 204);
  assert.equal((await new Visitor().ask('GET', '/api/heroes/ladder')).status, 200);
});

test('admin: closed for players; role, ban and delete work and are written down', async () => {
  for (const path of ['numbers', 'users', 'heroes', 'log']) { assert.equal((await runa.ask('GET', `/api/admin/${path}`)).status, 403); assert.equal((await new Visitor().ask('GET', `/api/admin/${path}`)).status, 401); }
  const me = await db.users.byLogin('runa'), him = await db.users.byLogin('bram');
  await db.users.setRole(me.id, 'admin');
  assert.equal((await runa.ask('GET', '/api/admin/users')).status, 401, 'a new role ends the old login');
  await runa.open(); await runa.ask('POST', '/api/auth/login', { login: 'runa', password: 'a long sentence' });
  const list = await runa.ask('GET', '/api/admin/users?search=ram');
  assert.deepEqual(list.data.users.map((u) => u.name), ['Bram']); assert.doesNotMatch(JSON.stringify(list.data), /scrypt/);
  assert.equal((await runa.ask('GET', '/api/admin/users?search=%25.*&page=-5')).data.users.length, 0);
  assert.equal((await runa.ask('PATCH', `/api/admin/users/${me.id}`, { banned: true })).status, 409);
  assert.equal((await runa.ask('PATCH', `/api/admin/users/${him.id}`, { role: 'king' })).status, 400);
  const token = await tokenOf('Bram'); assert.ok(token);
  assert.equal((await runa.ask('PATCH', `/api/admin/users/${him.id}`, { banned: true })).data.user.banned, true);
  assert.equal((await bram.ask('GET', '/api/heroes')).status, 401, 'a ban ends the login at once');
  assert.equal((await new Visitor().ask('POST', '/api/game/login', { login: 'bram', password: 'a long sentence' })).status, 403);
  await runa.ask('PATCH', `/api/admin/users/${him.id}`, { banned: false });
  const n = (await runa.ask('GET', '/api/admin/numbers')).data; assert.equal(n.users, 2);
  assert.equal((await runa.ask('DELETE', `/api/admin/users/${him.id}`, { name: 'Bram' })).status, 204);
  assert.deepEqual((await runa.ask('GET', '/api/admin/log')).data.log.map((l) => l.action), ['delete player', 'unban', 'ban']);
});

test('a new password ends every other login', async () => {
  const other = await new Visitor().open(); await other.ask('POST', '/api/auth/login', { login: 'runa', password: 'a long sentence' });
  assert.equal((await runa.ask('POST', '/api/auth/password', { old: 'wrong wrong', password: 'another sentence' })).status, 400);
  assert.equal((await runa.ask('POST', '/api/auth/password', { old: 'a long sentence', password: 'another sentence' })).status, 200);
  assert.equal((await runa.ask('GET', '/api/heroes')).status, 200);
  assert.equal((await other.ask('GET', '/api/heroes')).status, 401);
  assert.equal((await runa.ask('DELETE', '/api/auth/me', { password: 'another sentence' })).status, 409, 'the last admin stays');
});

test('strange requests get a short answer and never a stack', async () => {
  for (const [body, status] of [['{"a":', 400], [JSON.stringify({ login: 'x'.repeat(30_000) }), 413]]) { const r = await runa.ask('POST', '/api/auth/login', body); assert.equal(r.status, status); assert.doesNotMatch(JSON.stringify(r.data), /at .*\.js/); }
  assert.equal((await runa.ask('GET', '/api/nothing')).status, 404);
  assert.equal((await fetch(`${base}/wiki/..%2f..%2fhomepage/.env`)).status, 404);
});

test('too many wrong logins: 429', async () => {
  let last; for (let i = 0; i < 8; i++) last = await new Visitor().ask('POST', '/api/game/login', { login: 'runa', password: `wrong ${i}` });
  assert.equal(last.status, 429);
});
