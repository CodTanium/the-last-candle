// Book ch. 15 (Routing), 26 (Authentication) - account of the website: /api/auth/...
import { Router } from 'express';
import { csrf, logIn, logOut, needLogin } from '../middleware/auth.js';
import { HttpError } from '../middleware/errors.js';
import { accountLimit, loginLimit } from '../middleware/limit.js';
import { checkPassword, hashPassword } from '../lib/password.js';
import { emailError, nameError, passwordError, text } from '../lib/names.js';

const MAX_PASSWORD = 128;

// Only these fields ever leave the server. The password hash is not one of them.
function mine(user) {
  return { id: user.id, name: user.name, email: user.email, role: user.role, createdAt: user.createdAt };
}

/** A password from the body, or '' when it is not a text or too long. */
function readPassword(value) {
  return typeof value === 'string' && value.length <= MAX_PASSWORD ? value : '';
}

export default function authRoutes(db, nameLimit) {
  const router = Router();
  const tries = loginLimit();
  router.use(csrf);

  // Who am I? The website asks this when it opens.
  router.get('/me', (req, res) => {
    res.json({ user: req.user ? mine(req.user) : null, csrf: req.session.csrf });
  });

  router.post('/register', accountLimit(), async (req, res) => {
    const name = text(req.body?.name, 60);
    const email = text(req.body?.email, 200).toLowerCase();
    const password = req.body?.password;

    const fields = {};
    if (nameError(name)) fields.name = nameError(name);
    if (emailError(email)) fields.email = emailError(email);
    if (passwordError(password, name, email)) fields.password = passwordError(password, name, email);
    if (Object.keys(fields).length > 0) throw new HttpError(400, 'Look at the red lines.', fields);

    const passwordHash = await hashPassword(password);
    const user = await db.users.create({ name, email, passwordHash }); // "role" in the body is never read
    await logIn(req, user);
    res.status(201).json({ user: mine(user), csrf: req.session.csrf });
  });

  router.post('/login', tries, nameLimit, async (req, res) => {
    const user = await rightPassword(db, req.body);
    await logIn(req, user);
    await db.users.seen(user.id);
    res.json({ user: mine(user), csrf: req.session.csrf });
  });

  router.post('/logout', async (req, res) => {
    await logOut(req);
    res.clearCookie('candle.sid').status(204).end();
  });

  router.post('/password', needLogin, tries, async (req, res) => {
    const isRight = await checkPassword(readPassword(req.body?.old), req.user.passwordHash);
    if (!isRight) throw new HttpError(400, 'The old password is wrong.', { old: 'The old password is wrong.' });

    const problem = passwordError(req.body?.password, req.user.name, req.user.email);
    if (problem) throw new HttpError(400, 'Look at the red lines.', { password: problem });

    await db.users.setPassword(req.user.id, await hashPassword(req.body.password)); // every other login of this account ends now
    await db.tokens.removeOf(req.user.id);
    await logIn(req, await db.users.byId(req.user.id));
    res.json({ user: mine(req.user), csrf: req.session.csrf });
  });

  // Leave for good: the account and all its heroes.
  router.delete('/me', needLogin, tries, async (req, res) => {
    const isRight = await checkPassword(readPassword(req.body?.password), req.user.passwordHash);
    if (!isRight) throw new HttpError(400, 'The password is wrong.', { password: 'The password is wrong.' });

    const isLastAdmin = req.user.role === 'admin' && (await db.users.admins()) < 2;
    if (isLastAdmin) throw new HttpError(409, 'You are the last admin.');

    await db.users.remove(req.user.id);
    await logOut(req);
    res.clearCookie('candle.sid').status(204).end();
  });

  return router;
}

/** Used by the website and by the game. The same words for "no such name" and "wrong password": do not tell which names exist. */
export async function rightPassword(db, body) {
  const login = text(body?.login, 200);
  const user = login ? await db.users.byLogin(login) : null;
  const isRight = await checkPassword(readPassword(body?.password), user?.passwordHash);
  if (!isRight) throw new HttpError(401, 'Wrong name or password.');
  if (user.banned) throw new HttpError(403, 'This account is closed. Ask an admin.');
  return user;
}
