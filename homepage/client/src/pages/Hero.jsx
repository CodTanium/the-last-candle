// THE character page: everything about one hero on one page.
// All of it comes from ONE request, GET /api/heroes/:id, and that reads the database (server: db/postgres.js or db/mongo.js, function full).
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import Field from '../components/Field.jsx';
import Form from '../components/Form.jsx';
import Item from '../components/Item.jsx';
import { api } from '../lib/api.js';
import { day, lookOf, QUEST, SLOTS, time, useGameData, words, XP } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';
import { useUser } from '../lib/user.jsx';

const BOXES = { bag: 'Bag', stash: 'Stash', farm_bag: 'Farm bag', farm_stash: 'Farm stash' };

export default function Hero() {
  const { id } = useParams(), { data, error, again } = useLoad(`/heroes/${id}`), game = useGameData();
  if (error) return <p className="bad">{error.message}</p>;
  if (!data || !game) return <p className="soft">One moment...</p>;
  const h = data.hero, look = lookOf(h.look), worn = new Map(h.items.filter((i) => i.box === 'worn').map((i) => [i.slot, i]));
  return (
    <>
      <header className="herohead">
        <div><h1>{h.name}</h1><p className="lead">{h.calling}, level {h.level}{h.level < 50 && ` (${Math.round((h.xp / XP(h.level)) * 100)}% to ${h.level + 1})`}</p></div>
        <button className="quiet" onClick={again}>Load again</button>
      </header>
      {h.level < 50 && <div className="bar" role="progressbar" aria-label="Experience" aria-valuenow={Math.round(h.xp)} aria-valuemin={0} aria-valuemax={XP(h.level)}><i style={{ width: `${Math.min(100, (h.xp / XP(h.level)) * 100)}%` }} /></div>}
      {!h.savedAt && <p className="panel">This hero has not been in the game yet.</p>}

      <div className="doll">
        <section className="gear" aria-label="Gear">
          {Object.entries(SLOTS).map(([slot, label]) => <Item key={slot} item={worn.get(slot)} label={label} game={game} />)}
        </section>
        <figure><img src={look.picture} alt={`${h.name}: ${look.outfit}`} /><figcaption>{look.outfit}</figcaption></figure>
        <dl className="facts">
          <Fact name="Ashes" value={h.ashes.toLocaleString('en')} /><Fact name="In the bank" value={h.banked.toLocaleString('en')} />
          <Fact name="Health" value={`${Math.round(h.health * 100)}%`} /><Fact name="Place" value={h.map === 'Dungeon' ? `The halls, floor ${h.depth}` : words(h.map)} />
          <Fact name="Skill points" value={h.skillPoints} /><Fact name="Farm level" value={h.farmLevel} />
          <Fact name="Played" value={time(h.played)} /><Fact name="Last save" value={day(h.savedAt)} />
        </dl>
      </div>

      <Sets worn={worn} game={game} />
      {Object.entries(BOXES).map(([box, title]) => <Box key={box} title={title} items={h.items.filter((i) => i.box === box)} game={game} />)}
      <Skills skills={h.skills} game={game} />
      <Quests quests={h.quests} game={game} />
      {h.homes.length > 0 && <section><h2>Homes</h2><ul className="plain">{h.homes.map((x) => <li key={x.homeId}><b>{words(x.homeId.split(':')[0])}</b> <span className="soft">{x.things} things inside</span></li>)}</ul></section>}
      <Farewell hero={h} />
    </>
  );
}

const Fact = ({ name, value }) => <div><dt>{name}</dt><dd>{value}</dd></div>;

function Box({ title, items, game }) {
  if (items.length === 0) return null;
  return <section><h2>{title} <small>{items.length}</small></h2><div className="grid">{items.toSorted((a, b) => a.slot - b.slot).map((i) => <Item key={i.slot} item={i} game={game} />)}</div></section>;
}

/** Which sets are worn, and which step is awake. */
function Sets({ worn, game }) {
  const parts = new Map();
  for (const i of worn.values()) { const set = game.items.get(i.itemId)?.set; if (set && game.sets.has(set)) parts.set(set, (parts.get(set) ?? new Set()).add(i.itemId)); }
  if (parts.size === 0) return null;
  return (
    <section><h2>Sets</h2>
      {[...parts].map(([id, on]) => { const s = game.sets.get(id); return <p key={id}><b>{s.name}</b> <span className={on.size >= s.pieces ? 'good' : 'soft'}>{on.size} of {s.pieces} pieces{on.size >= s.pieces && ', awake'}</span></p>; })}
    </section>
  );
}

function Skills({ skills, game }) {
  const groups = [['tree', 'Skill tree'], ['mastery', 'Kills by weapon'], ['farming', 'Farming skills']].map(([kind, title]) => [title, skills.filter((s) => s.kind === kind)]).filter(([, list]) => list.length);
  if (groups.length === 0) return null;
  return <section><h2>Skills</h2><div className="columns">{groups.map(([title, list]) => <div key={title}><h3>{title}</h3><ul className="plain">{list.map((s) => <li key={s.skillId}>{game.tree.get(s.skillId)?.name ?? words(s.skillId)} <b>{s.rank}</b></li>)}</ul></div>)}</div></section>;
}

function Quests({ quests, game }) {
  const open = quests.filter((q) => q.state > 0).toSorted((a, b) => a.state - b.state);
  if (open.length === 0) return null;
  return (
    <section><h2>Quests <small>{open.filter((q) => q.state === 3).length} done of {quests.length}</small></h2>
      <ul className="plain">{open.map((q) => { const d = game.quests.get(q.questId); return (
        <li key={q.questId}><b>{d?.title ?? words(q.questId)}</b> <span className={q.state === 3 ? 'good' : 'soft'}>{QUEST[q.state] ?? ''}</span>
          {q.state === 1 && d && <ul>{d.objectives.map((o, i) => <li key={i} className="soft">{o.text} ({q.progress[i] ?? 0}/{o.need})</li>)}</ul>}
        </li>); })}</ul>
    </section>
  );
}

function Farewell({ hero }) {
  const [open, setOpen] = useState(false), go = useNavigate(), { user } = useUser();
  if (hero.owner !== user.name) return null;
  if (!open) return <p className="farewell"><button className="quiet" onClick={() => setOpen(true)}>Say goodbye to this hero...</button></p>;
  return (
    <section className="panel narrow"><h2>Goodbye, {hero.name}</h2><p>The hero and everything in the bags will be gone. Nobody can bring them back.</p>
      <Form danger button="Delete this hero" send={async (body) => { await api(`/heroes/${hero.id}`, { method: 'DELETE', body }); go('/heroes'); }}>{(bad) => <Field label={`Write "${hero.name}"`} name="name" autoComplete="off" error={bad.name} />}</Form>
    </section>
  );
}
