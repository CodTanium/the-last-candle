// Log in and create account: the same page with one field more.
import { Link, Navigate, useLocation } from 'react-router-dom';
import Field from '../components/Field.jsx';
import Form from '../components/Form.jsx';
import { useUser } from '../lib/user.jsx';

export default function Enter({ way }) {
  const { user, enter } = useUser(), from = useLocation().state?.from ?? '/heroes', isNew = way === 'register';
  if (user) return <Navigate to={from} replace />;
  return (
    <section className="narrow panel">
      <h1>{isNew ? 'Create account' : 'Log in'}</h1>
      <Form button={isNew ? 'Create account' : 'Log in'} send={(body) => enter(way, body)}>
        {(bad) => (isNew ? <>
          <Field label="Name" name="name" autoComplete="username" autoFocus error={bad.name} hint="3 to 16 letters. You log in with it, in the game too." />
          <Field label="Email" name="email" type="email" autoComplete="email" error={bad.email} hint="Only you and the admins see it." />
          <Field label="Password" name="password" type="password" autoComplete="new-password" error={bad.password} hint="At least 10 characters. A short sentence is good." />
        </> : <>
          <Field label="Name or email" name="login" autoComplete="username" autoFocus />
          <Field label="Password" name="password" type="password" autoComplete="current-password" />
        </>)}
      </Form>
      <p className="soft">{isNew ? <>You have one? <Link to="/login" state={{ from }}>Log in</Link></> : <>New here? <Link to="/register" state={{ from }}>Create account</Link></>}</p>
    </section>
  );
}
