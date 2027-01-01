// The first page: one picture, one text, two buttons.
import { Link } from 'react-router-dom';
import { useUser } from '../lib/user.jsx';

export default function Home() {
  const { user } = useUser();

  return (
    <section className="hero">
      <img src="/wiki/img/weather/night.jpg" alt="Candlepeak at night, lanterns in the windows" />
      <div>
        <h1>The Last Candle</h1>
        <p>Create an account, make a hero and play online. Here you see everything your hero carries.</p>
        {user ? (
          <div className="buttons">
            <Link className="button big" to="/heroes">My heroes</Link>
            <Link className="button quiet" to="/ladder">Hall of heroes</Link>
          </div>
        ) : (
          <div className="buttons">
            <Link className="button big" to="/register">Create account</Link>
            <Link className="button quiet" to="/login">Log in</Link>
          </div>
        )}
      </div>
    </section>
  );
}
