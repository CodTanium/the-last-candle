// What a stranger can try against the login (security scan 2026-12-30)
import { after, test } from 'node:test';
import assert from 'node:assert/strict';
import { stop, Visitor, Game, saveText, tokenOf, db, sleep } from './start.js';
import { checkPassword } from '../src/lib/password.js';

after(stop);

test('one name guessed from many addresses: 429 for that name, on the website and in the game; others still get in', async () => {
  const from = (n) => ({ 'X-Forwarded-For': `10.0.0.${n}` });
  assert.equal((await new Visitor().register('Wren')).status, 201); assert.equal((await new Visitor().register('Alder')).status, 201);
  const codes = [];
  for (let n = 1; n <= 10; n++) codes.push((await new Visitor().ask('POST', '/api/game/login', { login: n % 2 ? 'wren' : ' WREN ', password: 'wrong wrong' }, from(n))).status);
  assert.deepEqual(codes, [...Array(9).fill(401), 429]);
  const v = await new Visitor().open();
  assert.equal((await v.ask('POST', '/api/auth/login', { login: 'wren', password: 'wrong wrong' }, from(50))).status, 429);
  assert.equal((await v.ask('POST', '/api/auth/login', { login: 'alder', password: 'a long sentence' }, from(51))).status, 200);
});

test('a flood of logins hears "busy" (429); afterwards everything works again', async () => {
  const all = await Promise.allSettled(Array.from({ length: 60 }, () => checkPassword('x', null)));
  const no = all.filter((r) => r.status === 'rejected');
  assert.equal(no.length, 20); assert.equal(no[0].reason.status, 429);
  assert.equal(await checkPassword('x', null), false);
});

test('the line closes in the middle of a save or a choice: the hero is not stuck', async () => {
  const user = await db.users.byLogin('alder'), hero = await db.heroes.create({ userId: user.id, name: 'Quick', calling: 'Lancer', look: '0,1,0,0' });
  for (let i = 0; i < 5; i++) {
    const g = await Game.open(await tokenOf('alder'));
    g.send({ t: 'play', id: hero.id }); if (i % 2) { await g.next('play'); g.send({ t: 'save', text: saveText() }); }
    g.ws.terminate(); await sleep(30);
  }
  const g = await Game.open(await tokenOf('alder'));
  g.send({ t: 'play', id: hero.id });
  assert.ok(await g.next('play')); g.ws.close();
});
