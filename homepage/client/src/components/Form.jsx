// A form that knows: am I busy, what went wrong, at which field.
//   send      runs when the button is pressed. It gets the values of all fields: { name: 'Runa', ... }
//   children  a function that gets the errors of the fields and draws the fields
import { useState } from 'react';

export default function Form({ send, button, danger, children }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);

  async function submit(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const values = Object.fromEntries(new FormData(form));
    setBusy(true);
    setError(null);
    try {
      await send(values, form);
    } catch (err) {
      setError(err);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form onSubmit={submit} noValidate>
      {children(error?.fields ?? {})}
      {error && <p className="bad" role="alert">{error.message}</p>}
      <button className={danger ? 'danger' : undefined} disabled={busy}>{busy ? 'One moment...' : button}</button>
    </form>
  );
}
