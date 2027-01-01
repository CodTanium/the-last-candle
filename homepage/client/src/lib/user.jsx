// Who is logged in? One answer for all pages (React context). The truth is on the server: GET /api/auth/me.
import { createContext, useContext, useEffect, useMemo, useState } from 'react';
import { api } from './api.js';

const Context = createContext(null);
export const useUser = () => useContext(Context);

export function UserProvider({ children }) {
  const [user, setUser] = useState(undefined); // undefined = not known yet, null = nobody
  useEffect(() => { api('/auth/me').then((d) => setUser(d.user), () => setUser(null)); }, []);
  const value = useMemo(() => ({
    user,
    async enter(way, body) { const d = await api(`/auth/${way}`, { method: 'POST', body }); setUser(d.user); return d.user; }, // way: login or register
    async leave() { await api('/auth/logout', { method: 'POST' }); await api('/auth/me'); setUser(null); },
    async remove(password) { await api('/auth/me', { method: 'DELETE', body: { password } }); await api('/auth/me'); setUser(null); },
  }), [user]);
  return <Context value={value}>{children}</Context>;
}
