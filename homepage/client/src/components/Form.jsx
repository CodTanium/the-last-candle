// A form that knows: am I busy, what went wrong, at which field.
import { useState } from 'react';

export default function Form({ send, button, danger, children }) {
  const [busy, setBusy] = useState(false), [error, setError] = useState(null);
  async function submit(e) {
    e.preventDefault();
    const form = e.currentTarget;
    setBusy(true); setError(null);
    try { await send(Object.fromEntries(new FormData(form)), form); } catch (err) { setError(err); } finally { setBusy(false); }
  }
  return (
    <form onSubmit={submit} noValidate>
      {children(error?.fields ?? {})}
      {error && <p className="bad" role="alert">{error.message}</p>}
      <button className={danger ? 'danger' : undefined} disabled={busy}>{busy ? 'One moment...' : button}</button>
    </form>
  );
}
