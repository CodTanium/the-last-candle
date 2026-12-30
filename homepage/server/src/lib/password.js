// Book ch. 23 (Keys and Passwords), 26 (Authentication)
// A password is never stored. We store scrypt(password, salt): easy to check, very slow to guess.
// scrypt is part of Node, so no package is needed. Numbers: OWASP Password Storage Cheat Sheet (N=2^16, r=8, p=2).
import { randomBytes, scrypt, timingSafeEqual } from 'node:crypto';
import { promisify } from 'node:util';

const run = promisify(scrypt);
const COST = { N: 2 ** 16, r: 8, p: 2, maxmem: 160 * 1024 * 1024 };
const MOST = 40; let waiting = 0; // about 10 seconds of work; who comes later hears "busy" and the server stays awake
let busy = Promise.resolve(); // one after the other: each one needs 64 MB, and many logins at once must not eat the memory

function hash(password, salt) {
  if (waiting >= MOST) throw Object.assign(new Error('Many people are logging in. Try again in a moment.'), { status: 429, expose: true });
  waiting++;
  const work = busy.then(() => run(password.normalize('NFKC'), salt, 32, COST));
  busy = work.catch(() => {}).finally(() => { waiting--; });
  return work;
}

export async function hashPassword(password) {
  const salt = randomBytes(16);
  return `scrypt$${salt.toString('base64')}$${(await hash(password, salt)).toString('base64')}`;
}

const nobody = `scrypt$${Buffer.alloc(16).toString('base64')}$${Buffer.alloc(32).toString('base64')}`;

/** Also does the slow work when there is no such user, so the time of the answer does not tell which names exist. */
export async function checkPassword(password, stored) {
  const [, salt, key] = (stored ?? nobody).split('$');
  const same = timingSafeEqual(await hash(password, Buffer.from(salt, 'base64')), Buffer.from(key, 'base64'));
  return same && Boolean(stored);
}
