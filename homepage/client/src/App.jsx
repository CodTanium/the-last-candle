// The map of the website: address -> page. Guard only hides pages; the real lock is on the server (needLogin, needAdmin).
import { useEffect, useRef } from 'react';
import { Link, Navigate, NavLink, Route, Routes, useLocation } from 'react-router-dom';
import { useUser } from './lib/user.jsx';
import Account from './pages/Account.jsx';
import Admin from './pages/Admin.jsx';
import Chat from './pages/Chat.jsx';
import Enter from './pages/Enter.jsx';
import Hero from './pages/Hero.jsx';
import Heroes from './pages/Heroes.jsx';
import Home from './pages/Home.jsx';
import Ladder from './pages/Ladder.jsx';
import NewHero from './pages/NewHero.jsx';
import News from './pages/News.jsx';
import Privacy from './pages/Privacy.jsx';

const TITLES = { '/login': 'Log in', '/register': 'Create account', '/ladder': 'Hall of heroes', '/heroes': 'My heroes', '/heroes/new': 'New hero', '/chat': 'Chat', '/news': 'News', '/privacy': 'Privacy', '/account': 'Account', '/admin': 'Admin' };

/** A single page app never loads a new page, so a screen reader hears nothing. Give every address its own title and move the focus to the new page. */
function usePageChange() {
  const { pathname } = useLocation(), first = useRef(pathname);
  useEffect(() => {
    const title = TITLES[pathname] ?? (pathname.startsWith('/heroes/') ? 'Hero' : '');
    document.title = title ? `${title} | The Last Candle` : 'The Last Candle';
    if (first.current === pathname) return; // the first page: leave the focus at the top
    first.current = null;
    if (!/INPUT|SELECT|TEXTAREA/.test(document.activeElement?.tagName)) document.getElementById('main')?.focus();
  }, [pathname]);
}

function Guard({ role, children }) {
  const { user } = useUser(), here = useLocation();
  if (user === undefined) return <p className="soft">One moment...</p>;
  if (!user) return <Navigate to="/login" replace state={{ from: here.pathname }} />;
  if (role && user.role !== role) return <p className="bad">This page is only for admins.</p>;
  return children;
}

export default function App() {
  const { user, leave } = useUser();
  usePageChange();
  return (
    <>
      <a className="skip" href="#main">To the page</a>
      <header className="top">
        <div className="wrap">
          <Link className="brand" to="/">The Last Candle</Link>
          <nav aria-label="Main">
            {user && <NavLink to="/heroes">My heroes</NavLink>}
            <NavLink to="/chat">Chat</NavLink>
            <NavLink to="/news">News</NavLink>
            <NavLink to="/ladder">Hall of heroes</NavLink>
            <a href="/wiki/">Wiki</a>
            {user?.role === 'admin' && <NavLink to="/admin">Admin</NavLink>}
          </nav>
          <div className="me">
            {user ? <><NavLink to="/account">{user.name}</NavLink><button className="quiet" onClick={() => leave()}>Log out</button></>
              : user === null && <><NavLink to="/login">Log in</NavLink><Link className="button" to="/register">Create account</Link></>}
          </div>
        </div>
      </header>
      <main id="main" className="wrap" tabIndex={-1}>
        <Routes>
          <Route path="/" element={<Home />} />
          <Route path="/login" element={<Enter key="login" way="login" />} />
          <Route path="/register" element={<Enter key="register" way="register" />} />
          <Route path="/ladder" element={<Ladder />} />
          <Route path="/heroes" element={<Guard><Heroes /></Guard>} />
          <Route path="/heroes/new" element={<Guard><NewHero /></Guard>} />
          <Route path="/chat" element={<Guard><Chat /></Guard>} />
          <Route path="/news" element={<News />} />
          <Route path="/privacy" element={<Privacy />} />
          <Route path="/heroes/:id" element={<Guard><Hero /></Guard>} />
          <Route path="/account" element={<Guard><Account /></Guard>} />
          <Route path="/admin" element={<Guard role="admin"><Admin /></Guard>} />
          <Route path="*" element={<><h1>Too dark here</h1><p>This page does not exist. <Link to="/">Back to the light</Link></p></>} />
        </Routes>
      </main>
      <footer><div className="wrap">The Last Candle, an open source game. <Link to="/privacy">Privacy</Link> · <a href="/wiki/credits.html">Credits and licences</a> · <a href="https://github.com/CodTanium/the-last-candle">Source code</a></div></footer>
    </>
  );
}
