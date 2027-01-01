// Book ch. 26 (Authentication)
// The website remembers you with a cookie + session. The game has no cookies: it gets a TOKEN (a long random text).
// The database keeps only the SHA-256 of it.
import { createHash, randomBytes } from 'node:crypto';

const DAY = 864e5;
export const hashToken = (token) => createHash('sha256').update(token).digest('hex');

export async function newGameToken(db, userId) {
  const token = randomBytes(32).toString('base64url');
  await db.tokens.create(hashToken(token), userId, new Date(Date.now() + DAY));
  return token;
}

export async function userOfToken(db, token) {
  if (typeof token !== 'string' || token.length !== 43) return null;
  const user = await db.tokens.find(hashToken(token));
  return user && !user.banned ? user : null;
}
