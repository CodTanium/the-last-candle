// Names, pictures and texts of things. They come from the wiki files that the GAME writes (website/data/*.json).
// The database knows only ids ("falchion"); this file turns an id into a name and a picture.
import { useEffect, useState } from 'react';

let promise;
const file = (name) => fetch(`/wiki/data/${name}.json`).then((r) => r.json());
const byId = (list) => new Map(list.map((x) => [x.id, x]));

export function useGameData() {
  const [data, setData] = useState(null);
  useEffect(() => {
    promise ??= Promise.all([file('items'), file('game')]).then(([i, g]) => ({ items: byId(i.items), sets: byId(i.sets), quests: byId(g.quests), tree: byId(g.tree) }));
    promise.then(setData, () => { promise = undefined; setData({ items: new Map(), sets: new Map(), quests: new Map(), tree: new Map() }); });
  }, []);
  return data;
}

export const RARITY = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary', 'Gold'];
export const COLOR = ['#c7c2b8', '#66d966', '#669eff', '#cc73ff', '#ffb833', '#ffe680'];
export const OUTFITS = ['Warden of the Candle', 'Crimson Oath', 'White Vow', 'Nightwatch', 'Forest Ranger', 'Rust Outlaw', 'Village Hero', 'Northern Walker', 'Bell Smith', 'Road Scholar'];
export const SLOTS = { weapon: 'Weapon', shield: 'Shield', head: 'Head', chest: 'Chest', hands: 'Hands', legs: 'Legs', ring1: 'Ring', ring2: 'Ring', amulet: 'Amulet', skill1: 'Spell Q', skill2: 'Spell E', skill3: 'Spell R' };
export const QUEST = ['Not begun', 'Active', 'Ready to hand in', 'Done'];
export const XP = (level) => Math.round(100 * level ** 1.6);

export function lookOf(look) { const [wear, woman] = look.split(','); return { outfit: OUTFITS[wear] ?? '', picture: `/wiki/img/looks/${wear}-${woman}.png` }; }
export const words = (id) => id.replace(/_/g, ' ').replace(/^./, (c) => c.toUpperCase());

const PERCENT = new Set(['CritChance', 'CritDamage', 'AttackSpeed', 'MoveSpeed', 'CooldownReduction', 'DamageReduction', 'ResistPhysical', 'ResistFire', 'ResistCold', 'ResistLightning', 'ResistPoison', 'ResistShadow', 'ResistHoly', 'SpellPower']);
export function sayMod({ stat, flat, pct }) {
  const name = stat.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase(), n = (v) => `${v > 0 ? '+' : ''}${Math.round(v * 10) / 10}`;
  return [flat && (PERCENT.has(stat) ? `${n(flat * 100)}% ${name}` : `${n(flat)} ${name}`), pct && `${n(pct * 100)}% ${name}`].filter(Boolean).join(', ');
}
export function time(seconds) { const h = Math.floor(seconds / 3600), m = Math.floor((seconds % 3600) / 60); return h ? `${h} h ${m} min` : `${m} min`; }
export const day = (d) => (d ? new Date(d).toLocaleString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }) : 'never');
