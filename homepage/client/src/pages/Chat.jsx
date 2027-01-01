// The chat: people on this page and people in the game hear each other.
// It asks the server every 3 seconds, and rests while nobody looks at this tab.
import { useCallback, useEffect, useRef, useState } from 'react';
import { api } from '../lib/api.js';
import { useUser } from '../lib/user.jsx';

const clock = (d) => new Date(d).toLocaleString('en-GB', { weekday: 'short', hour: '2-digit', minute: '2-digit' });
const HIDDEN = 'chat-hidden';
const hiddenNames = () => { try { return JSON.parse(localStorage.getItem(HIDDEN)) ?? []; } catch { return []; } };

export default function Chat() {
  const { user } = useUser(), [lines, setLines] = useState(null), [error, setError] = useState(''), [text, setText] = useState(''), [busy, setBusy] = useState(false), [hidden, setHidden] = useState(hiddenNames);
  const list = useRef(null), low = useRef(true);
  const load = useCallback(() => api('/chat').then((d) => { setLines(d.lines); setError((e) => (e.startsWith('No answer') ? '' : e)); }, () => setError('No answer from the server. Trying again ...')), []);

  useEffect(() => {
    load();
    const beat = setInterval(() => { if (!document.hidden) load(); }, 3000);
    document.addEventListener('visibilitychange', load);
    return () => { clearInterval(beat); document.removeEventListener('visibilitychange', load); };
  }, [load]);
  useEffect(() => { if (low.current && list.current) list.current.scrollTop = list.current.scrollHeight; }, [lines]); // stay at the newest line, but not while somebody reads old ones

  async function send(e) {
    e.preventDefault();
    if (busy || !text.trim()) return;
    setBusy(true); setError('');
    try { await api('/chat', { method: 'POST', body: { text } }); setText(''); low.current = true; await load(); } catch (err) { setError(err.message); } finally { setBusy(false); }
  }
  async function remove(id) { try { await api(`/chat/${id}`, { method: 'DELETE' }); await load(); } catch (err) { setError(err.message); } }
  async function silence(l) { if (!confirm(`${l.account} may not write any more. Admin > Players gives the voice back.`)) return; try { await api(`/admin/users/${l.userId}`, { method: 'PATCH', body: { muted: true } }); setError(`${l.account} is silent now.`); } catch (err) { setError(err.message); } }
  const hide = (names) => { setHidden(names); localStorage.setItem(HIDDEN, JSON.stringify(names)); };

  const shown = lines?.filter((l) => l.mine || !hidden.includes(l.name));
  return (
    <>
      <h1>Chat</h1>
      <p className="soft">You talk with everybody here and with everybody who plays online. Lines stay for 30 days.</p>
      <div className="chat" ref={list} tabIndex={0} role="log" aria-label="Chat" onScroll={(e) => { const c = e.currentTarget; low.current = c.scrollHeight - c.scrollTop - c.clientHeight < 60; }}><ol>
        {!shown && <li className="soft">One moment...</li>}
        {shown?.length === 0 && <li className="soft">Quiet here. Say hello.</li>}
        {shown?.map((l) => (
          <li key={l.id} className={l.mine ? 'mine' : ''}>
            <span className="say"><b>{l.name}</b> <small>{l.place === 'game' ? 'in the game, ' : ''}{clock(l.at)}{l.account && l.account !== l.name && `, account ${l.account}`}</small><span>{l.text}</span></span>
            <span className="does">
              {!l.mine && <button className="quiet" onClick={() => hide([...hidden, l.name])} aria-label={`Hide everything from ${l.name}`}>Hide</button>}
              {(l.mine || user.role === 'admin') && <button className="quiet" onClick={() => remove(l.id)} aria-label={`Remove this line of ${l.name}`}>Remove</button>}
              {!l.mine && user.role === 'admin' && <button className="quiet" onClick={() => silence(l)}>Silence</button>}
            </span>
          </li>
        ))}
      </ol></div>
      <form className="talk" onSubmit={send}>
        <input value={text} onChange={(e) => setText(e.target.value)} maxLength={200} placeholder="Say something" aria-label="Your line" autoComplete="off" />
        <button disabled={busy || !text.trim()}>Send</button>
      </form>
      {error && <p className="bad" role="alert">{error}</p>}
      {hidden.length > 0 && <p className="soft">Hidden: {hidden.join(', ')} <button className="quiet" onClick={() => hide([])}>Show all again</button></p>}
    </>
  );
}
