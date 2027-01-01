// The hero page: everything about one hero.
// All of it comes from ONE request, GET /api/heroes/:id, and that reads the database (server: db/postgres.js, function full).
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import Field from '../components/Field.jsx';
import Form from '../components/Form.jsx';
import Item from '../components/Item.jsx';
import { api } from '../lib/api.js';
import { day, lookOf, MAX_LEVEL, QUEST, SLOTS, time, useGameData, words, XP } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';
import { useUser } from '../lib/user.jsx';

export default function Hero() {
  const { id } = useParams();
  const { data, error, again } = useLoad(`/heroes/${id}`);
  const game = useGameData();

  if (error) return <p className="bad">{error.message}</p>;
  if (!data || !game) return <p className="soft">One moment...</p>;

  const hero = data.hero;
  const look = lookOf(hero.look);
  const worn = new Map(); // slot -> item, for example "weapon" -> the hammer
  for (const item of hero.items) {
    if (item.box === 'worn') worn.set(item.slot, item);
  }

  return (
    <>
      <Head hero={hero} onReload={again} />

      <div className="doll">
        <section className="gear" aria-label="Gear">
          {Object.entries(SLOTS).map(([slot, label]) => <Item key={slot} item={worn.get(slot)} label={label} game={game} />)}
        </section>
        <figure>
          <img src={look.picture} alt={`${hero.name}: ${look.outfit}`} />
          <figcaption>{look.outfit}</figcaption>
        </figure>
        <dl className="facts">
          <Fact name="Ashes" value={hero.ashes.toLocaleString('en')} />
          <Fact name="In the bank" value={hero.banked.toLocaleString('en')} />
          <Fact name="Health" value={`${Math.round(hero.health * 100)}%`} />
          <Fact name="Place" value={hero.map === 'Dungeon' ? `The halls, floor ${hero.depth}` : words(hero.map)} />
          <Fact name="Skill points" value={hero.skillPoints} />
          <Fact name="Farm level" value={hero.farmLevel} />
          <Fact name="Played" value={time(hero.played)} />
          <Fact name="Last save" value={day(hero.savedAt)} />
        </dl>
      </div>

      <Sets worn={worn} game={game} />
      <Box title="Bag" box="bag" hero={hero} game={game} />
      <Box title="Stash" box="stash" hero={hero} game={game} />
      <Box title="Farm bag" box="farm_bag" hero={hero} game={game} />
      <Box title="Farm stash" box="farm_stash" hero={hero} game={game} />
      <Skills skills={hero.skills} game={game} />
      <Quests quests={hero.quests} game={game} />
      <Homes homes={hero.homes} />
      <Farewell hero={hero} />
    </>
  );
}

/** Name, level and the bar with the experience. */
function Head({ hero, onReload }) {
  const isHighest = hero.level >= MAX_LEVEL;
  const needed = XP(hero.level);
  const percent = Math.min(100, Math.round((hero.xp / needed) * 100));

  return (
    <>
      <header className="herohead">
        <div>
          <h1>{hero.name}</h1>
          <p className="lead">{hero.calling}, level {hero.level}{!isHighest && ` (${percent}% to ${hero.level + 1})`}</p>
        </div>
        <button className="quiet" onClick={onReload}>Load again</button>
      </header>
      {!isHighest && (
        <div className="bar" role="progressbar" aria-label="Experience" aria-valuenow={Math.round(hero.xp)} aria-valuemin={0} aria-valuemax={needed}>
          <i style={{ width: `${percent}%` }} />
        </div>
      )}
      {!hero.savedAt && <p className="panel">This hero has not been in the game yet.</p>}
    </>
  );
}

function Fact({ name, value }) {
  return <div><dt>{name}</dt><dd>{value}</dd></div>;
}

/** One bag or stash. An empty one is not shown. */
function Box({ title, box, hero, game }) {
  const items = hero.items.filter((item) => item.box === box);
  if (items.length === 0) return null;
  items.sort((a, b) => a.slot - b.slot);
  return (
    <section>
      <h2>{title} <small>{items.length}</small></h2>
      <div className="grid">{items.map((item) => <Item key={item.slot} item={item} game={game} />)}</div>
    </section>
  );
}

/** Which sets are worn, and how many pieces of each. */
function Sets({ worn, game }) {
  const pieces = new Map(); // set id -> the different items of it. Two equal rings count once
  for (const item of worn.values()) {
    const setId = game.items.get(item.itemId)?.set;
    if (!game.sets.has(setId)) continue;
    if (!pieces.has(setId)) pieces.set(setId, new Set());
    pieces.get(setId).add(item.itemId);
  }
  if (pieces.size === 0) return null;

  return (
    <section>
      <h2>Sets</h2>
      {[...pieces].map(([setId, items]) => {
        const set = game.sets.get(setId);
        const isWhole = items.size >= set.pieces;
        return (
          <p key={setId}>
            <b>{set.name}</b> <span className={isWhole ? 'good' : 'soft'}>{items.size} of {set.pieces} pieces{isWhole && ', awake'}</span>
          </p>
        );
      })}
    </section>
  );
}

function Skills({ skills, game }) {
  if (skills.length === 0) return null;
  return (
    <section>
      <h2>Skills</h2>
      <div className="columns">
        <SkillList title="Skill tree" kind="tree" skills={skills} game={game} />
        <SkillList title="Kills by weapon" kind="mastery" skills={skills} game={game} />
        <SkillList title="Farming skills" kind="farming" skills={skills} game={game} />
      </div>
    </section>
  );
}

function SkillList({ title, kind, skills, game }) {
  const list = skills.filter((skill) => skill.kind === kind);
  if (list.length === 0) return null;
  return (
    <div>
      <h3>{title}</h3>
      <ul className="plain">
        {list.map((skill) => <li key={skill.skillId}>{game.tree.get(skill.skillId)?.name ?? words(skill.skillId)} <b>{skill.rank}</b></li>)}
      </ul>
    </div>
  );
}

// The states of a quest: 0 not begun, 1 active, 2 ready to hand in, 3 done
function Quests({ quests, game }) {
  const begun = quests.filter((quest) => quest.state > 0);
  if (begun.length === 0) return null;
  begun.sort((a, b) => a.state - b.state);
  const done = begun.filter((quest) => quest.state === 3);
  return (
    <section>
      <h2>Quests <small>{done.length} done of {quests.length}</small></h2>
      <ul className="plain">{begun.map((quest) => <Quest key={quest.questId} quest={quest} info={game.quests.get(quest.questId)} />)}</ul>
    </section>
  );
}

function Quest({ quest, info }) {
  const isActive = quest.state === 1;
  const isDone = quest.state === 3;
  return (
    <li>
      <b>{info?.title ?? words(quest.questId)}</b> <span className={isDone ? 'good' : 'soft'}>{QUEST[quest.state] ?? ''}</span>
      {isActive && info && (
        <ul>
          {info.objectives.map((objective, i) => <li key={i} className="soft">{objective.text} ({quest.progress[i] ?? 0}/{objective.need})</li>)}
        </ul>
      )}
    </li>
  );
}

function Homes({ homes }) {
  if (homes.length === 0) return null;
  return (
    <section>
      <h2>Homes</h2>
      <ul className="plain">
        {homes.map((home) => <li key={home.homeId}><b>{words(home.homeId.split(':')[0])}</b> <span className="soft">{home.things} things inside</span></li>)}
      </ul>
    </section>
  );
}

/** Delete the hero. Only the owner sees this, not an admin. */
function Farewell({ hero }) {
  const [open, setOpen] = useState(false);
  const navigate = useNavigate();
  const { user } = useUser();
  if (hero.owner !== user.name) return null;

  async function remove(values) {
    await api(`/heroes/${hero.id}`, { method: 'DELETE', body: values });
    navigate('/heroes');
  }

  if (!open) {
    return <p className="farewell"><button className="quiet" onClick={() => setOpen(true)}>Say goodbye to this hero...</button></p>;
  }
  return (
    <section className="panel narrow">
      <h2>Goodbye, {hero.name}</h2>
      <p>The hero and everything in the bags will be gone. Nobody can bring them back.</p>
      <Form danger button="Delete this hero" send={remove}>
        {(errors) => <Field label={`Write "${hero.name}"`} name="name" autoComplete="off" error={errors.name} />}
      </Form>
    </section>
  );
}
