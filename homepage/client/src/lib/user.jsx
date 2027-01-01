// Who is logged in? One answer for all pages (React context). The truth is on the server: GET /api/auth/me.
import { createContext, useContext, useEffect, useState } from 'react';
import { api } from './api.js';

const UserContext = createContext(null);
export const useUser = () => useContext(UserContext);

export function UserProvider({ children }) {
  const [user, setUser] = useState(undefined); // undefined = not known yet, null = nobody

  useEffect(() => {
    api('/auth/me')
      .then((data) => setUser(data.user))
      .catch(() => setUser(null));
  }, []);

  /** way: "login" or "register" */
  async function enter(way, body) {
    const data = await api(`/auth/${way}`, { method: 'POST', body });
    setUser(data.user);
  }

  async function leave() {
    await api('/auth/logout', { method: 'POST' });
    await api('/auth/me'); // a new CSRF text for the next login
    setUser(null);
  }

  async function remove(password) {
    await api('/auth/me', { method: 'DELETE', body: { password } });
    await api('/auth/me');
    setUser(null);
  }

  return <UserContext value={{ user, enter, leave, remove }}>{children}</UserContext>;
}
