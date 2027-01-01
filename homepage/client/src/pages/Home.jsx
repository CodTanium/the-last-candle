import { Link } from 'react-router-dom';
import { useUser } from '../lib/user.jsx';

export default function Home() {
  const { user } = useUser();
  return (
    <>
      <section className="hero">
        <img src="/wiki/img/weather/night.jpg" alt="Candlepeak at night, lanterns in the windows" />
        <div>
          <h1>The Last Candle</h1>
          <p>One village still has light. Under it, five halls do not.</p>
          {user ? <Link className="button big" to="/heroes">My heroes</Link> : <Link className="button big" to="/register">Create account</Link>}
        </div>
      </section>
      <h2>How to play online</h2>
      <ol className="steps">
        <li><b>Create an account</b> on this page.</li>
        <li><b>Make a hero</b> here or in the game. A hero you already have can come along.</li>
        <li><b>Start the game</b> and choose "Play online". Log in with the same name. The game saves by itself.</li>
        <li><b>Come back here</b> to see gear, quests and skills of your hero, and to talk with the others.</li>
      </ol>
      <div className="cards">
        <a className="card" href="/wiki/"><img src="/wiki/img/places/market.jpg" alt="" /><b>The wiki</b><span>Places, people, monsters, items, drops</span></a>
        <Link className="card" to="/ladder"><img src="/wiki/img/hero/sword.jpg" alt="" /><b>Hall of heroes</b><span>Who came the farthest</span></Link>
        <Link className="card" to="/chat"><img src="/wiki/img/places/station.jpg" alt="" /><b>Chat</b><span>With people here and in the game</span></Link>
        <Link className="card" to="/news"><img src="/wiki/img/weather/night.jpg" alt="" /><b>What is new</b><span>Every version since the first</span></Link>
        <a className="card" href="/wiki/play.html"><img src="/wiki/img/places/gate-frost.jpg" alt="" /><b>How to play</b><span>Keys, first steps, tips</span></a>
      </div>
    </>
  );
}
