// Log in and create account: way = "login" or "register".
import { Link, Navigate, useLocation } from 'react-router-dom';
import Field from '../components/Field.jsx';
import Form from '../components/Form.jsx';
import { useUser } from '../lib/user.jsx';

export default function Enter({ way }) {
  const { user, enter } = useUser();
  const from = useLocation().state?.from ?? '/heroes'; // the page that asked for the login
  const isNew = way === 'register';
  const title = isNew ? 'Create account' : 'Log in';

  if (user) return <Navigate to={from} replace />;

  return (
    <section className="narrow panel">
      <h1>{title}</h1>
      <Form button={title} send={(values) => enter(way, values)}>
        {(errors) => (isNew ? <RegisterFields errors={errors} /> : <LoginFields />)}
      </Form>
      {isNew
        ? <p className="soft">You have one? <Link to="/login" state={{ from }}>Log in</Link></p>
        : <p className="soft">New here? <Link to="/register" state={{ from }}>Create account</Link></p>}
    </section>
  );
}

function RegisterFields({ errors }) {
  return (
    <>
      <Field label="Name" name="name" autoComplete="username" autoFocus error={errors.name} hint="3 to 16 letters. You log in with it, in the game too." />
      <Field label="Email" name="email" type="email" autoComplete="email" error={errors.email} hint="Only you and the admins see it." />
      <Field label="Password" name="password" type="password" autoComplete="new-password" error={errors.password} hint="At least 10 characters. A short sentence is good." />
    </>
  );
}

function LoginFields() {
  return (
    <>
      <Field label="Name or email" name="login" autoComplete="username" autoFocus />
      <Field label="Password" name="password" type="password" autoComplete="current-password" />
    </>
  );
}
