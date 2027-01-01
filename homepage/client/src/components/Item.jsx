// One thing in a slot: picture, colour of its rarity, count, and a card with its numbers (mouse or keyboard).
import { useId } from 'react';
import { COLOR, RARITY, sayMod, words } from '../lib/game.js';

export default function Item({ item, game, label }) {
  const tip = useId(); // a screen reader reads the name first, then the card (aria-describedby)
  if (!item) return <div className="slot empty" role="group" aria-label={`${label}: empty`}><span>{label}</span></div>;
  const def = game.items.get(item.itemId), rarity = def?.rarity ?? 0, name = def?.name ?? words(item.itemId), set = game.sets.get(def?.set);
  return (
    <div className="slot" role="group" tabIndex={0} aria-describedby={tip} style={{ '--c': COLOR[rarity] }} aria-label={`${label ? `${label}: ` : ''}${name}`}>
      {def ? <img src={`/wiki/img/items/${item.itemId}.png`} alt="" loading="lazy" onError={(e) => { e.currentTarget.hidden = true; }} /> : null}
      {item.count > 1 && <b className="count">{item.count}</b>}
      <div className="tip" role="tooltip" id={tip}>
        <strong>{name}</strong>
        <small>{RARITY[rarity]} {def?.class || def?.type}{item.rank > 0 && `, sharpened +${item.rank}`}{item.tier > 0 && `, reforged ${item.tier}`}</small>
        {def?.dmg > 0 && <span>{def.dmg} x damage</span>}
        {def?.def > 0 && <span>{Math.round(def.def * 1.5)} armour</span>}
        {def?.hp > 0 && <span>+{def.hp} health</span>}
        {item.mods.map((m, i) => <span key={i} className="mod">{sayMod(m)}</span>)}
        {item.enchant && <span className="mod">{words(item.enchant)} {item.enchantLevel}</span>}
        {set && <span className="setname">Set: {set.name}</span>}
        {def?.desc && <em>{def.desc}</em>}
      </div>
    </div>
  );
}
