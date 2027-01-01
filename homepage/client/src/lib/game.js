// Names, pictures and texts of things. They come from the wiki files that the GAME writes (website/data/*.json).
// The database knows only ids ("falchion"); this file turns an id into a name and a picture.
import { useEffect, useState } from 'react';

export const RARITY = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary', 'Gold'];
export const COLOR = ['#c7c2b8', '#66d966', '#669eff', '#cc73ff', '#ffb833', '#ffe680'];
export const OUTFITS = [
  'Warden of the Candle', 'Crimson Oath', 'White Vow', 'Nightwatch', 'Forest Ranger',
  'Rust Outlaw', 'Village Hero', 'Northern Walker', 'Bell Smith', 'Road Scholar',
];
export const SLOTS = {
  weapon: 'Weapon', shield: 'Shield', head: 'Head',
  chest: 'Chest', hands: 'Hands', legs: 'Legs',
  ring1: 'Ring', ring2: 'Ring', amulet: 'Amulet',
  skill1: 'Spell Q', skill2: 'Spell E', skill3: 'Spell R',
};
export const QUEST = ['Not begun', 'Active', 'Ready to hand in', 'Done'];
export const MAX_LEVEL = 50;

const EMPTY = { items: new Map(), sets: new Map(), quests: new Map(), tree: new Map() };
const byId = (list) => new Map(list.map((thing) => [thing.id, thing]));

async function readWiki(name) {
  const res = await fetch(`/wiki/data/${name}.json`);
  return res.json();
}

async function loadGameData() {
  const items = await readWiki('items');
  const game = await readWiki('game');
  return { items: byId(items.items), sets: byId(items.sets), quests: byId(game.quests), tree: byId(game.tree) };
}

let loading; // the files are loaded once and then kept for all pages

/** null while it loads. Without the wiki files the page still works, but shows ids and not names. */
export function useGameData() {
  const [data, setData] = useState(null);
  useEffect(() => {
    loading ??= loadGameData();
    loading.then(setData).catch(() => {
      loading = undefined; // try again at the next page
      setData(EMPTY);
    });
  }, []);
  return data;
}

/** How much experience a level needs. */
export const XP = (level) => Math.round(100 * level ** 1.6);

/** The look "1,0,2,3" = outfit 1, man (0) or woman (1), hair, hair colour. */
export function lookOf(look) {
  const [outfit, woman] = look.split(',');
  return { outfit: OUTFITS[outfit] ?? '', picture: `/wiki/img/looks/${outfit}-${woman}.png` };
}

/** "iron_cudgel" -> "Iron cudgel" */
export function words(id) {
  const text = id.replaceAll('_', ' ');
  return text.charAt(0).toUpperCase() + text.slice(1);
}

// These numbers are parts of 1 in the game: 0.05 = 5%.
const PERCENT = new Set([
  'CritChance', 'CritDamage', 'AttackSpeed', 'MoveSpeed', 'CooldownReduction', 'DamageReduction', 'SpellPower',
  'ResistPhysical', 'ResistFire', 'ResistCold', 'ResistLightning', 'ResistPoison', 'ResistShadow', 'ResistHoly',
]);

function signed(number) {
  const rounded = Math.round(number * 10) / 10;
  return number > 0 ? `+${rounded}` : `${rounded}`;
}

/** One bonus of an item as text: "+5% crit chance" */
export function sayMod({ stat, flat, pct }) {
  const name = stat.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase(); // CritChance -> crit chance
  const parts = [];
  if (flat && PERCENT.has(stat)) parts.push(`${signed(flat * 100)}% ${name}`);
  else if (flat) parts.push(`${signed(flat)} ${name}`);
  if (pct) parts.push(`${signed(pct * 100)}% ${name}`);
  return parts.join(', ');
}

/** 3900 seconds -> "1 h 5 min" */
export function time(seconds) {
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  return hours > 0 ? `${hours} h ${minutes} min` : `${minutes} min`;
}

export function day(date) {
  if (!date) return 'never';
  return new Date(date).toLocaleString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' });
}
