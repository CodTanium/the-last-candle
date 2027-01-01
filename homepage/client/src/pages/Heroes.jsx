// All heroes of the player who is logged in.
import { Link } from 'react-router-dom';
import { day, lookOf, time } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';

const MAX_HEROES = 8; // the same as on the server

export default function Heroes() {
  const { data, error } = useLoad('/heroes');
  if (error) return <p className="bad">{error.message}</p>;
  if (!data) return <p className="soft">One moment...</p>;

  const heroes = data.heroes;
  return (
    <>
      <h1>My heroes</h1>
      {heroes.length === 0 && <p className="panel">You have no hero yet. Make one here, then start the game, choose <b>Play online</b> and log in.</p>}
      {heroes.length < MAX_HEROES && <p><Link className="button" to="/heroes/new">New hero</Link></p>}
      <div className="cards heroes">
        {heroes.map((hero) => <HeroCard key={hero.id} hero={hero} />)}
      </div>
    </>
  );
}

function HeroCard({ hero }) {
  const look = lookOf(hero.look);
  return (
    <Link className="card" to={`/heroes/${hero.id}`}>
      <img src={look.picture} alt={look.outfit} />
      <b>{hero.name}</b>
      <span>{hero.calling}, level {hero.level}</span>
      <span className="soft">{hero.savedAt ? `${time(hero.played)} played, last seen ${day(hero.savedAt)}` : 'Not in the game yet'}</span>
    </Link>
  );
}
