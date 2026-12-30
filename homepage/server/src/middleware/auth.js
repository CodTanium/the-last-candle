// Book ch. 12.8 (session), 26 (Authentication), 30.1 (CSRF), 30.2 (Permissions)
//   findUser      who is this?            (runs for every request)
//   needLogin     401 when nobody          "who are you?"      = authentication
//   needAdmin     403 when not an admin    "may you do this?"  = authorization
//   csrf          stops another website from pressing buttons in your name
import { randomBytes, timingSafeEqual } from 'node:crypto';
import { HttpError } from './errors.js';

export const findUser = (db) => async (req, _res, next) => {
  if (req.session.userId) {
    const user = await db.users.byId(req.session.userId);
    // The session says WHO. The database says what is true NOW: banned, new role, new password.
    if (user && !user.banned && user.loginVersion === req.session.loginVersion) req.user = user;
    else delete req.session.userId;
  }
  next();
};

export function needLogin(req, _res, next) {
  if (!req.user) throw new HttpError(401, 'Please log in.');
  next();
}

export function needAdmin(req, _res, next) {
  if (!req.user) throw new HttpError(401, 'Please log in.');
  if (req.user.role !== 'admin') throw new HttpError(403, 'Only for admins.');
  next();
}

/** The page gets a secret text with GET /api/auth/me and sends it back in a header. Another website cannot read it. */
export function csrf(req, _res, next) {
  req.session.csrf ??= randomBytes(24).toString('base64url');
  if (['GET', 'HEAD', 'OPTIONS'].includes(req.method)) return next();
  const sent = Buffer.from(req.get('X-CSRF-Token') ?? ''), real = Buffer.from(req.session.csrf);
  if (sent.length !== real.length || !timingSafeEqual(sent, real)) throw new HttpError(403, 'This page is too old. Load it again.');
  next();
}

/** A new session id at every login: a stolen or planted id from before is worth nothing (session fixation). */
export async function logIn(req, user) {
  await new Promise((ok, no) => req.session.regenerate((err) => (err ? no(err) : ok())));
  req.session.userId = user.id;
  req.session.loginVersion = user.loginVersion;
  req.session.csrf = randomBytes(24).toString('base64url');
}
export const logOut = (req) => new Promise((ok, no) => req.session.destroy((err) => (err ? no(err) : ok())));
