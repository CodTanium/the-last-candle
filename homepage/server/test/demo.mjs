// Fills an EMPTY demo database with example accounts and heroes, for screenshots and for showing the website.
//   SITE=http://localhost:5180 node test/demo.mjs        (docs/exam/TESTING.md says how to start the demo)
// It goes through the real API, like a visitor. It never runs against a site that has accounts of real people: see "guard".
import { checksum } from '../src/lib/save.js';

const site = process.env.SITE ?? 'http://localhost:5180', password = 'a long sentence';
if (!/^http:\/\/(localhost|127\.0\.0\.1):5180$/.test(site)) { console.log('guard: only for the demo on port 5180'); process.exit(1); }

async function visitor(name) {
  let cookie = '', csrf = '';
  const ask = async (method, path, body) => {
    const r = await fetch(site + path, { method, headers: { cookie, 'x-csrf-token': csrf, 'content-type': 'application/json' }, body: body && JSON.stringify(body) });
    const c = r.headers.getSetCookie().find((x) => x.startsWith('candle.sid=')); if (c) cookie = c.split(';')[0];
    const d = r.status === 204 ? {} : await r.json(); if (d.csrf) csrf = d.csrf;
    if (!r.ok) throw new Error(`${name} ${method} ${path}: ${r.status} ${JSON.stringify(d)}`);
    return d;
  };
  await ask('GET', '/api/auth/me');
  await ask('POST', '/api/auth/register', { name, email: `${name.toLowerCase()}@demo.example`, password });
  return ask;
}

const worn = { weapon: 'set_sun_hammer', shield: 'saga_ninth_shield', head: 'set_sun_head', chest: 'set_sun_chest', hands: 'starwoven_hands', legs: 'starwoven_legs', ring1: 'set_sun_ring', ring2: 'ring_void', amulet: 'sun_ankh', skill1: 'skill_judgement', skill2: 'skill_pulse', skill3: 'skill_spikes' };
const bag = ['potion_great:12', 'potion_ultimate:3', 'scroll_home:5', 'scroll_portal:2', 'abyssal_blade:1', 'widows_needle:1', 'ember_scythe:1', 'heart_of_forest:2', 'ore_ember:14', 'star_shard:6', 'dragonbone_lance:1', 'wyrm_plate:1'];
function save(level, look, share) {
  const body = ['version=2', `level=${level}`, `xp=${level * 40}`, 'points=2', 'health=0.92', 'map=Village', 'tree=honed_edge:2', 'quest=way_down|3:1', 'quest=four_doors|1:1,0,0,0,0',
    `pack=m|${level * 310}|${level * 150}`, `pack=d|${Math.ceil(level / 3)}`, `pack=look|${look}|x`, `pack=f|a|${Math.ceil(level / 4)}`, 'pack=k|club|214', 'pack=k|sword|40',
    ...Object.entries(worn).slice(0, share).map(([slot, id], i) => `pack=w|${slot}|${id}:1::0:1,${12 + i},0;0,${20 + i},0:2:1:0`),
    ...bag.slice(0, share).map((x, i) => `pack=b|${i}|${x}::0:`)].join('\n') + '\n';
  return `${body}checksum=${checksum(body)}\n`;
}
const people = [['Masoud', 'Runa Ember', 'Mason', '1,1,2,3', 34, 12], ['Gunmaj', 'Old Oswin', 'Pilgrim', '0,0,0,4', 12, 7], ['Elias', 'Nightfoot', 'Shade', '3,0,1,0', 21, 9], ['Sofia', 'Isolde', 'Lancer', '7,1,3,2', 27, 11]];
const lines = ['Good evening from the website!', 'Is anybody going to the second floor tonight?', 'I am. Bring potions, the frost halls are cold.', 'See you at the great candle in ten minutes.'];
for (const [i, [name, hero, calling, look, level, share]] of people.entries()) {
  const ask = await visitor(name), { hero: h } = await ask('POST', '/api/heroes', { name: hero, calling, look });
  await ask('POST', `/api/heroes/${h.id}/bring`, { text: save(level, look, share) });
  if (i === 0) await ask('POST', '/api/heroes', { name: 'Young Bram', calling: 'Pilgrim', look: '6,0,1,1' });
  await ask('POST', '/api/chat', { text: lines[i] });
  console.log(name, hero, level);
}
