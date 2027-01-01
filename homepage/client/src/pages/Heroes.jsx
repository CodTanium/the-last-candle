import { Link } from 'react-router-dom';
import { day, lookOf, time } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';

export default function Heroes() {
  const { data, error } = useLoad('/heroes');
  if (error) return <p className="bad">{error.message}</p>;
  if (!data) return <p className="soft">One moment...</p>;
  return (
    <>
      <h1>My heroes</h1>
      {data.heroes.length === 0 && <div className="panel"><p>You have no hero yet. Make one here, then start the game, choose <b>Play online</b> and log in.</p></div>}
      {data.heroes.length < 8 && <p><Link className="button" to="/heroes/new">New hero</Link></p>}
      <div className="cards heroes">
        {data.heroes.map((h) => (
          <Link className="card" key={h.id} to={`/heroes/${h.id}`}>
            <img src={lookOf(h.look).picture} alt={lookOf(h.look).outfit} />
            <b>{h.name}</b><span>{h.calling}, level {h.level}</span><span className="soft">{h.savedAt ? `${time(h.played)} played, last seen ${day(h.savedAt)}` : 'Not in the game yet'}</span>
          </Link>
        ))}
      </div>
    </>
  );
}
