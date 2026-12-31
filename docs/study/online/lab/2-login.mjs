// LAB 2. Log in like the game: one HTTP question, one answer.   node 2-login.mjs
// Works on YOUR PC only (http://localhost:8090). The account is made here and removed by lab 5.
const site = 'http://localhost:8090', name = 'LabRuna', password = 'seven small candles';
const post = (path, body, headers = {}) => fetch(site + path, { method: 'POST', headers: { 'content-type': 'application/json', ...headers }, body: JSON.stringify(body) });

// Make the account the way the WEBSITE does: a cookie and a CSRF text belong together.
const me = await fetch(site + '/api/auth/me'), cookie = me.headers.getSetCookie()[0].split(';')[0], { csrf } = await me.json();
const made = await post('/api/auth/register', { name, email: 'lab@test.example', password }, { cookie, 'x-csrf-token': csrf });
console.log('website, register :', made.status, made.status === 201 ? 'Created' : (await made.json()).error);

// Log in the way the GAME does: no cookie, the answer is a token.
const bad = await post('/api/game/login', { login: name, password: 'wrong wrong wrong' });
console.log('game, wrong word  :', bad.status, await bad.json());
const good = await post('/api/game/login', { login: name, password }), { token } = await good.json();
console.log('game, right word  :', good.status, `token of ${token.length} signs: ${token.slice(0, 6)}...`);
