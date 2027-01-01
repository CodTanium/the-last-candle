// One thing in a slot: picture, colour of its rarity, count, and a card with its numbers (mouse or keyboard).
import { useId } from 'react';
import { COLOR, RARITY, sayMod, words } from '../lib/game.js';

const hide = (event) => { event.currentTarget.hidden = true; }; // no picture is better than a broken one

export default function Item({ item, game, label }) {
  const tipId = useId(); // a screen reader reads the name first, then the card (aria-describedby)

  if (!item) {
    return <div className="slot empty" role="group" aria-label={`${label}: empty`}><span>{label}</span></div>;
  }

  const info = game.items.get(item.itemId); // name and numbers from the wiki. Missing for a thing the wiki does not know
  const rarity = info?.rarity ?? 0;
  const name = info?.name ?? words(item.itemId);
  const set = game.sets.get(info?.set);

  return (
    <div className="slot" role="group" tabIndex={0} aria-label={label ? `${label}: ${name}` : name} aria-describedby={tipId} style={{ '--c': COLOR[rarity] }}>
      {info && <img src={`/wiki/img/items/${item.itemId}.png`} alt="" loading="lazy" onError={hide} />}
      {item.count > 1 && <b className="count">{item.count}</b>}
      <div className="tip" role="tooltip" id={tipId}>
        <strong>{name}</strong>
        <small>
          {RARITY[rarity]} {info?.class || info?.type}
          {item.rank > 0 && `, sharpened +${item.rank}`}
          {item.tier > 0 && `, reforged ${item.tier}`}
        </small>
        {info?.dmg > 0 && <span>{info.dmg} x damage</span>}
        {info?.def > 0 && <span>{Math.round(info.def * 1.5)} armour</span>}
        {info?.hp > 0 && <span>+{info.hp} health</span>}
        {item.mods.map((mod, i) => <span key={i} className="mod">{sayMod(mod)}</span>)}
        {item.enchant && <span className="mod">{words(item.enchant)} {item.enchantLevel}</span>}
        {set && <span className="setname">Set: {set.name}</span>}
        {info?.desc && <em>{info.desc}</em>}
      </div>
    </div>
  );
}
