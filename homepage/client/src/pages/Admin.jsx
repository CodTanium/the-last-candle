// The admin page. Every button asks the server again "is this an admin?" (server: routes/admin.js).
import { useDeferredValue, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../lib/api.js';
import { day, time } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';
import { useUser } from '../lib/user.jsx';

export default function Admin() {
  const [tab, setTab] = useState('users'), numbers = useLoad('/admin/numbers');
  const n = numbers.data;
  return (
    <>
      <h1>Admin</h1>
      {n && <dl className="facts row">{[['Players', n.users], ['Heroes', n.heroes], ['Here today', n.today], ['Strange saves', n.flagged], ['Played together', time(n.played)], ['Database', n.database]].map(([k, v]) => <div key={k}><dt>{k}</dt><dd>{v}</dd></div>)}</dl>}
      <div className="tabs" role="group" aria-label="What to show">{[['users', 'Players'], ['heroes', 'Heroes'], ['log', 'Log']].map(([k, t]) => <button key={k} aria-pressed={tab === k} onClick={() => setTab(k)}>{t}</button>)}</div>
      {tab === 'log' ? <Log /> : <List key={tab} kind={tab} changed={numbers.again} />}
    </>
  );
}

function List({ kind, changed }) {
  const [search, setSearch] = useState(''), [page, setPage] = useState(0), [error, setError] = useState(''), late = useDeferredValue(search);
  const { data, error: loadError, again } = useLoad(`/admin/${kind}?page=${page}&search=${encodeURIComponent(late)}`), { user } = useUser();
  async function act(path, method, body) { setError(''); try { await api(`/admin${path}`, { method, body }); again(); changed(); } catch (e) { setError(e.message); } }
  const list = data?.[kind] ?? [];
  return (
    <section>
      <input type="search" value={search} onChange={(e) => { setSearch(e.target.value); setPage(0); }} placeholder={kind === 'users' ? 'Name or email' : 'Hero or player'} aria-label="Search" />
      {(error || loadError) && <p className="bad" role="alert">{error || loadError.message}</p>}
      <div className="scroll"><table>
        {kind === 'users' ? <>
          <thead><tr><th>Name</th><th>Email</th><th className="n">Heroes</th><th>Last login</th><th>Role</th><th>Actions</th></tr></thead>
          <tbody>{list.map((u) => <tr key={u.id} className={u.banned ? 'off' : ''}><td>{u.name}{u.banned && ' (closed)'}{u.muted && ' (silent)'}</td><td>{u.email}</td><td className="n">{u.heroes}</td><td>{day(u.seenAt)}</td>
            <td><select aria-label={`Role of ${u.name}`} value={u.role} disabled={u.id === user.id} onChange={(e) => act(`/users/${u.id}`, 'PATCH', { role: e.target.value })}><option>player</option><option>admin</option></select></td>
            <td>{u.id !== user.id && <><button className="quiet" onClick={() => act(`/users/${u.id}`, 'PATCH', { muted: !u.muted })}>{u.muted ? 'Give voice' : 'Silence'}</button><button className="quiet" onClick={() => act(`/users/${u.id}`, 'PATCH', { banned: !u.banned })}>{u.banned ? 'Open' : 'Close'}</button><button className="quiet danger" onClick={() => { const name = prompt(`This deletes the player and all heroes. Write "${u.name}":`); if (name !== null) act(`/users/${u.id}`, 'DELETE', { name }); }}>Delete</button></>}</td></tr>)}</tbody>
        </> : <>
          <thead><tr><th>Hero</th><th>Player</th><th>Class</th><th className="n">Level</th><th className="n">Ashes</th><th>Last save</th><th>Strange</th></tr></thead>
          <tbody>{list.map((h) => <tr key={h.id}><td><Link to={`/heroes/${h.id}`}>{h.name}</Link></td><td>{h.owner}</td><td>{h.calling}</td><td className="n">{h.level}</td><td className="n">{h.ashes}</td><td>{day(h.savedAt)}</td><td>{h.flag && <><span className="bad">{h.flag}</span> <button className="quiet" onClick={() => act(`/heroes/${h.id}/clear`, 'POST')}>It is fine</button></>}</td></tr>)}</tbody>
        </>}
      </table></div>
      <p>{page > 0 && <button className="quiet" onClick={() => setPage(page - 1)}>Back</button>} {list.length === 50 && <button className="quiet" onClick={() => setPage(page + 1)}>More</button>}</p>
    </section>
  );
}

function Log() {
  const { data } = useLoad('/admin/log');
  return <div className="scroll"><table><thead><tr><th>When</th><th>Admin</th><th>What</th><th>Who</th></tr></thead><tbody>{data?.log.map((l, i) => <tr key={i}><td>{day(l.at)}</td><td>{l.admin}</td><td>{l.action}</td><td>{l.target}</td></tr>)}</tbody></table></div>;
}
