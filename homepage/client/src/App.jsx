// The map of the website: address -> page.
// Guard only hides pages; the real lock is on the server (needLogin, needAdmin).
import { useEffect, useRef } from 'react';
import { Link, Navigate, NavLink, Route, Routes, useLocation } from 'react-router-dom';
import { useUser } from './lib/user.jsx';
import Account from './pages/Account.jsx';
import Admin from './pages/Admin.jsx';
import Enter from './pages/Enter.jsx';
import Hero from './pages/Hero.jsx';
import Heroes from './pages/Heroes.jsx';
import Home from './pages/Home.jsx';
import Ladder from './pages/Ladder.jsx';
import NewHero from './pages/NewHero.jsx';
import Privacy from './pages/Privacy.jsx';

const TITLES = {
  '/login': 'Log in',
  '/register': 'Create account',
  '/ladder': 'Hall of heroes',
  '/heroes': 'My heroes',
  '/heroes/new': 'New hero',
  '/privacy': 'Privacy',
  '/account': 'Account',
  '/admin': 'Admin',
};

function titleOf(pathname) {
  if (TITLES[pathname]) return `${TITLES[pathname]} | The Last Candle`;
  if (pathname.startsWith('/heroes/')) return 'Hero | The Last Candle';
  return 'The Last Candle';
}

/** React changes the page without loading a new one, so a screen reader hears nothing. We set the title and move the focus. */
function usePageChange() {
  const { pathname } = useLocation();
  const lastPath = useRef(pathname);

  useEffect(() => {
    document.title = titleOf(pathname);
    if (lastPath.current === pathname) return; // the first page: leave the focus at the top
    lastPath.current = pathname;

    const isTyping = ['INPUT', 'SELECT', 'TEXTAREA'].includes(document.activeElement?.tagName);
    if (!isTyping) document.getElementById('main')?.focus();
  }, [pathname]);
}

/** Shows the page only to somebody who is logged in (and has the role). */
function Guard({ role, children }) {
  const { user } = useUser();
  const { pathname } = useLocation();

  if (user === undefined) return <p className="soft">One moment...</p>;
  if (user === null) return <Navigate to="/login" replace state={{ from: pathname }} />;
  if (role && user.role !== role) return <p className="bad">This page is only for admins.</p>;
  return children;
}

function Header() {
  const { user, leave } = useUser();

  return (
    <header className="top">
      <div className="wrap">
        <Link className="brand" to="/">The Last Candle</Link>
        <nav aria-label="Main">
          {user && <NavLink to="/heroes">My heroes</NavLink>}
          <NavLink to="/ladder">Hall of heroes</NavLink>
          <a href="/wiki/">Wiki</a>
          {user?.role === 'admin' && <NavLink to="/admin">Admin</NavLink>}
        </nav>
        {user && (
          <div className="me">
            <NavLink to="/account">{user.name}</NavLink>
            <button className="quiet" onClick={leave}>Log out</button>
          </div>
        )}
        {user === null && (
          <div className="me">
            <NavLink to="/login">Log in</NavLink>
            <Link className="button" to="/register">Create account</Link>
          </div>
        )}
      </div>
    </header>
  );
}

function Footer() {
  return (
    <footer>
      <div className="wrap">
        The Last Candle, an open source game. <Link to="/privacy">Privacy</Link> · <a href="/wiki/credits.html">Credits and licences</a> · <a href="https://github.com/CodTanium/the-last-candle">Source code</a>
      </div>
    </footer>
  );
}

function NotFound() {
  return (
    <>
      <h1>Too dark here</h1>
      <p>This page does not exist. <Link to="/">Back to the light</Link></p>
    </>
  );
}

export default function App() {
  usePageChange();

  return (
    <>
      <a className="skip" href="#main">To the page</a>
      <Header />
      <main id="main" className="wrap" tabIndex={-1}>
        <Routes>
          <Route path="/" element={<Home />} />
          <Route path="/login" element={<Enter key="login" way="login" />} />
          <Route path="/register" element={<Enter key="register" way="register" />} />
          <Route path="/ladder" element={<Ladder />} />
          <Route path="/privacy" element={<Privacy />} />
          <Route path="/heroes" element={<Guard><Heroes /></Guard>} />
          <Route path="/heroes/new" element={<Guard><NewHero /></Guard>} />
          <Route path="/heroes/:id" element={<Guard><Hero /></Guard>} />
          <Route path="/account" element={<Guard><Account /></Guard>} />
          <Route path="/admin" element={<Guard role="admin"><Admin /></Guard>} />
          <Route path="*" element={<NotFound />} />
        </Routes>
      </main>
      <Footer />
    </>
  );
}
