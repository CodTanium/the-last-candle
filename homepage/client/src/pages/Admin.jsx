// The admin page. Every button asks the server again "is this an admin?" (server: routes/admin.js).
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../lib/api.js';
import { day, time } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';
import { useUser } from '../lib/user.jsx';

const PAGE_SIZE = 50; // the same as on the server

export default function Admin() {
  const [tab, setTab] = useState('users');
  const numbers = useLoad('/admin/numbers');

  return (
    <>
      <h1>Admin</h1>
      {numbers.data && <Numbers numbers={numbers.data} />}
      <div className="tabs" role="group" aria-label="What to show">
        <button aria-pressed={tab === 'users'} onClick={() => setTab('users')}>Players</button>
        <button aria-pressed={tab === 'heroes'} onClick={() => setTab('heroes')}>Heroes</button>
        <button aria-pressed={tab === 'log'} onClick={() => setTab('log')}>Log</button>
      </div>
      {tab === 'users' && <List key="users" kind="users" hint="Name or email" Table={Players} onChange={numbers.again} />}
      {tab === 'heroes' && <List key="heroes" kind="heroes" hint="Hero or player" Table={HeroTable} onChange={numbers.again} />}
      {tab === 'log' && <Log />}
    </>
  );
}

function Numbers({ numbers }) {
  return (
    <dl className="facts row">
      <div><dt>Players</dt><dd>{numbers.users}</dd></div>
      <div><dt>Heroes</dt><dd>{numbers.heroes}</dd></div>
      <div><dt>Here today</dt><dd>{numbers.today}</dd></div>
      <div><dt>Strange saves</dt><dd>{numbers.flagged}</dd></div>
      <div><dt>Played together</dt><dd>{time(numbers.played)}</dd></div>
    </dl>
  );
}

/** Search field, table and page buttons. Table is the component that draws the rows. */
function List({ kind, hint, Table, onChange }) {
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(0);
  const [error, setError] = useState('');
  const { data, error: loadError, again } = useLoad(`/admin/${kind}?page=${page}&search=${encodeURIComponent(search)}`);
  const rows = data?.[kind] ?? [];

  /** Does one thing on the server and then loads the list again. */
  async function act(path, method, body) {
    setError('');
    try {
      await api(`/admin${path}`, { method, body });
      again();
      onChange();
    } catch (err) {
      setError(err.message);
    }
  }

  function changeSearch(event) {
    setSearch(event.target.value);
    setPage(0);
  }

  const problem = error || loadError?.message;
  return (
    <section>
      <input type="search" value={search} onChange={changeSearch} placeholder={hint} aria-label="Search" />
      {problem && <p className="bad" role="alert">{problem}</p>}
      <div className="scroll"><Table rows={rows} act={act} /></div>
      <p>
        {page > 0 && <button className="quiet" onClick={() => setPage(page - 1)}>Back</button>}
        {rows.length === PAGE_SIZE && <button className="quiet" onClick={() => setPage(page + 1)}>More</button>}
      </p>
    </section>
  );
}

function Players({ rows, act }) {
  return (
    <table>
      <thead>
        <tr><th>Name</th><th>Email</th><th className="n">Heroes</th><th>Last login</th><th>Role</th><th>Actions</th></tr>
      </thead>
      <tbody>{rows.map((player) => <Player key={player.id} player={player} act={act} />)}</tbody>
    </table>
  );
}

function Player({ player, act }) {
  const { user } = useUser();
  const isMe = player.id === user.id;
  const path = `/users/${player.id}`;
  const change = (body) => act(path, 'PATCH', body);

  function remove() {
    const name = prompt(`This deletes the player and all heroes. Write "${player.name}":`);
    if (name !== null) act(path, 'DELETE', { name });
  }

  return (
    <tr className={player.banned ? 'off' : ''}>
      <td>{player.name}{player.banned && ' (closed)'}{player.muted && ' (silent)'}</td>
      <td>{player.email}</td>
      <td className="n">{player.heroes}</td>
      <td>{day(player.seenAt)}</td>
      <td>
        <select aria-label={`Role of ${player.name}`} value={player.role} disabled={isMe} onChange={(event) => change({ role: event.target.value })}>
          <option>player</option>
          <option>admin</option>
        </select>
      </td>
      <td>
        {!isMe && (
          <>
            <button className="quiet" onClick={() => change({ muted: !player.muted })}>{player.muted ? 'Give voice' : 'Silence'}</button>
            <button className="quiet" onClick={() => change({ banned: !player.banned })}>{player.banned ? 'Open' : 'Close'}</button>
            <button className="quiet danger" onClick={remove}>Delete</button>
          </>
        )}
      </td>
    </tr>
  );
}

function HeroTable({ rows, act }) {
  return (
    <table>
      <thead>
        <tr><th>Hero</th><th>Player</th><th>Class</th><th className="n">Level</th><th className="n">Ashes</th><th>Last save</th><th>Strange</th></tr>
      </thead>
      <tbody>
        {rows.map((hero) => (
          <tr key={hero.id}>
            <td><Link to={`/heroes/${hero.id}`}>{hero.name}</Link></td>
            <td>{hero.owner}</td>
            <td>{hero.calling}</td>
            <td className="n">{hero.level}</td>
            <td className="n">{hero.ashes}</td>
            <td>{day(hero.savedAt)}</td>
            <td>
              {hero.flag && (
                <>
                  <span className="bad">{hero.flag}</span>{' '}
                  <button className="quiet" onClick={() => act(`/heroes/${hero.id}/clear`, 'POST')}>It is fine</button>
                </>
              )}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

function Log() {
  const { data } = useLoad('/admin/log');
  const lines = data?.log ?? [];
  return (
    <div className="scroll">
      <table>
        <thead><tr><th>When</th><th>Admin</th><th>What</th><th>Who</th></tr></thead>
        <tbody>
          {lines.map((line, i) => (
            <tr key={i}><td>{day(line.at)}</td><td>{line.admin}</td><td>{line.action}</td><td>{line.target}</td></tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
