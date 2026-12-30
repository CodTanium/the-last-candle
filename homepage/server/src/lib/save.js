// Reads the save text of the game (src/game/Assets/Game/Core/SaveGame.cs) and makes the data for the tables.
// Nothing from a client is trusted: a wrong size, number or checksum stops here.
//
//   version=2 / level=7 / xp=183.5 / ... / quest=way_down|3:1 / tree=honed_edge:2 / pack=w|weapon|falchion:1::0:12,1.2,0
const MAX_TEXT = 400_000, MAX_LINES = 6000, MAX_LEVEL = 50, MAX_INT = 2_000_000_000;

// The order is the order of `enum StatId` in Core/Stats.cs
export const STATS = ['MaxHealth', 'Armor', 'Damage', 'CritChance', 'CritDamage', 'AttackSpeed', 'MoveSpeed', 'CooldownReduction', 'ResourceGen', 'DamageReduction', 'MaxPoise', 'Mass', 'HealthRegen', 'ResistPhysical', 'ResistFire', 'ResistCold', 'ResistLightning', 'ResistPoison', 'ResistShadow', 'ResistHoly', 'MaxMana', 'MaxStamina', 'SpellPower'];
const WORN = ['weapon', 'shield', 'head', 'chest', 'hands', 'legs', 'ring1', 'ring2', 'amulet', 'skill1', 'skill2', 'skill3'];
const BOX = { b: ['bag', 100], s: ['stash', 100], fb: ['farm_bag', 60], fs: ['farm_stash', 120] };
const MAPS = ['Village', 'Dungeon', 'Fortress', 'Jungle', 'Submarine', 'Arena', 'Colosseum', 'World'];

export class BadSave extends Error {}
const no = (why) => { throw new BadSave(why); };
const whole = (text, min = 0, max = MAX_INT) => { const n = Number(text); return Number.isInteger(n) && n >= min && n <= max ? n : no(`bad whole number "${String(text).slice(0, 20)}"`); };
const real = (text, min = 0, max = 1e9) => { const n = Number(text); return text !== '' && Number.isFinite(n) && n >= min && n <= max ? n : no(`bad number "${String(text).slice(0, 20)}"`); };
const id = (text) => (/^[A-Za-z0-9_-]{1,48}$/.test(text ?? '') ? text : no(`bad id "${String(text).slice(0, 20)}"`));

/** FNV-1a over UTF-16 units, the same as SaveData.Checksum in C#. It finds broken files, it is not a secret. */
export function checksum(body) {
  let h = 2166136261;
  for (let i = 0; i < body.length; i++) h = Math.imul(h ^ body.charCodeAt(i), 16777619);
  return (h >>> 0).toString(16).padStart(8, '0');
}

function item(box, slot, key) { // id:count:enchant:level:mods[:rank:tier:temper:lock]
  const p = key.split(':');
  if (p.length < 5) no('bad item');
  const mods = p[4] === '' ? [] : p[4].split(';').map((m) => { const q = m.split(','); return { stat: STATS[whole(q[0], 0, STATS.length - 1)], flat: real(q[1], -1e6, 1e6), pct: real(q[2], -100, 100) }; });
  if (mods.length > 12) no('too many mods');
  return { box, slot, itemId: id(p[0]), count: whole(p[1], 1, 100_000), enchant: p[2] === '' ? '' : id(p[2]), enchantLevel: whole(p[3], 0, 100), mods, rank: whole(p[5] ?? 0, 0, 100), tier: whole(p[6] ?? 0, 0, 100), temper: whole(p[7] ?? 0, 0, 100_000) };
}

export function readSave(text) {
  if (typeof text !== 'string' || text.length > MAX_TEXT) no('too big');
  if (text.includes('\0')) no('bad sign');
  const at = text.lastIndexOf('checksum=');
  if (at < 0 || checksum(text.slice(0, at)) !== text.slice(at + 9).trim()) no('checksum');
  const lines = text.slice(0, at).split('\n').filter(Boolean);
  if (lines.length > MAX_LINES) no('too many lines');

  const s = { level: 1, xp: 0, skillPoints: 0, ashes: 0, banked: 0, map: 'Village', depth: 1, health: 1, farmLevel: 1, look: '0,0,0,1', items: [], quests: [], skills: [], homes: [] };
  const seen = new Set(); // every place in the bag, every quest ... only once
  const once = (key) => { if (seen.has(key)) no(`twice: ${key.slice(0, 40)}`); seen.add(key); };
  const skill = (kind, name, rank) => { once(`${kind} ${name}`); s.skills.push({ kind, skillId: id(name), rank: whole(rank, 0, 1_000_000) }); };

  for (const line of lines) {
    const eq = line.indexOf('='), key = line.slice(0, eq), v = line.slice(eq + 1);
    if (key === 'level') s.level = whole(v, 1, MAX_LEVEL);
    else if (key === 'xp') s.xp = real(v);
    else if (key === 'points') s.skillPoints = whole(v, 0, 10_000);
    else if (key === 'health') s.health = real(v, 0, 1);
    else if (key === 'map') s.map = MAPS.includes(v) || /^Dungeon\w{0,20}$/.test(v) ? v : no('unknown map');
    else if (key === 'tree') { const [name, rank] = v.split(':'); skill('tree', name, rank); }
    else if (key === 'quest') {
      const [name, state] = v.split('|'), [n, have = ''] = (state ?? '').split(':');
      once(`quest ${name}`);
      s.quests.push({ questId: id(name), state: whole(n, 0, 9), progress: have === '' ? [] : have.split(',').slice(0, 20).map((x) => whole(x)) });
    } else if (key === 'pack') pack(v.split('|'));
  }
  return s;

  function pack(p) {
    if (p[0] === 'm') { s.ashes = whole(p[1]); s.banked = whole(p[2]); }
    else if (p[0] === 'w') { if (!WORN.includes(p[1])) no('unknown slot'); once(`w ${p[1]}`); s.items.push(item('worn', p[1], p[2] ?? '')); }
    else if (BOX[p[0]]) { const [box, size] = BOX[p[0]], n = whole(p[1], 0, size - 1); once(`${box} ${n}`); s.items.push(item(box, String(n), p[2] ?? '')); }
    else if (p[0] === 'k' && p[1]) skill('mastery', p[1], p[2]);
    else if (p[0] === 'f' && p[1] === 'a') s.farmLevel = whole(p[2], 1, 1000);
    else if (p[0] === 'f' && p[1] === 'n') for (const n of p[2].split(';')) { const [name, rank] = n.split(':'); skill('farming', name, rank); }
    else if (p[0] === 'd') s.depth = whole(p[1], 1, 100_000);
    else if (p[0] === 'look') s.look = isLook(p[1]) ? p[1] : no('bad look');
    else if (p[0] === 'hm' && p[1] === 'r') { once(`home ${p[2]}`); s.homes.push({ homeId: p[2].slice(0, 60), floor: (p[3] ?? '').slice(0, 40), wall: (p[4] ?? '').slice(0, 40), things: 0 }); }
    else if (p[0] === 'hm' && p[1] === 'o') { const h = s.homes.find((x) => x.homeId === p[2]?.slice(0, 60)); if (h) h.things++; }
    // other lines (market, scars, beds ...) stay in the save text only
  }
}

export const isLook = (v) => typeof v === 'string' && /^[0-9],[01],[0-4],[0-4]$/.test(v);
export const CALLINGS = ['Pilgrim', 'Reaver', 'Shade', 'Mason', 'Lancer'];

const xpTo = (level) => { let sum = 0; for (let i = 1; i < level; i++) sum += Math.round(100 * i ** 1.6); return sum; };

/** The game runs on the PC of the player, so the server cannot see every blow. It can see what is impossible. Returns the reason or ''. */
export function strange(before, s, seconds, items) {
  const minutes = Math.max(1, seconds / 60);
  if (s.level < before.level) return `level went down from ${before.level} to ${s.level}`;
  const xp = xpTo(s.level) + s.xp - xpTo(before.level) - before.xp;
  if (xp > 3000 + minutes * 4000) return `${Math.round(xp)} experience in ${Math.round(minutes)} min`;
  const ashes = s.ashes + s.banked - before.ashes - before.banked;
  if (ashes > 20_000 + minutes * 10_000) return `${ashes} ashes in ${Math.round(minutes)} min`;
  const unknown = items.size ? s.items.find((i) => !items.has(i.itemId)) : null;
  if (unknown) return `unknown item ${unknown.itemId}`;
  return '';
}
