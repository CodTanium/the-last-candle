import { useState } from 'react';
import Field from '../components/Field.jsx';
import Form from '../components/Form.jsx';
import { api } from '../lib/api.js';
import { day } from '../lib/game.js';
import { useUser } from '../lib/user.jsx';

export default function Account() {
  const { user, remove } = useUser(), [done, setDone] = useState(false);
  return (
    <>
      <h1>{user.name}</h1>
      <p className="soft">{user.email}, here since {day(user.createdAt)}</p>
      <div className="columns">
        <section className="panel"><h2>New password</h2>
          <Form button="Change password" send={async (body, form) => { await api('/auth/password', { method: 'POST', body }); form.reset(); setDone(true); }}>
            {(bad) => <><Field label="Old password" name="old" type="password" autoComplete="current-password" error={bad.old} /><Field label="New password" name="password" type="password" autoComplete="new-password" error={bad.password} hint="At least 10 characters. All other logins end." /></>}
          </Form>
          {done && <p className="good" role="status">Changed.</p>}
        </section>
        <section className="panel"><h2>Leave for good</h2><p>Your account, your email and all your heroes are deleted. This cannot be undone.</p>
          <Form danger button="Delete my account" send={({ password }) => remove(password)}>{(bad) => <Field label="Password" name="password" type="password" autoComplete="current-password" error={bad.password} />}</Form>
        </section>
      </div>
    </>
  );
}
