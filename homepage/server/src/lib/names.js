// The rules for everything a person types. One place, so the website, the API and the game server agree.
export const text = (v, max) => (typeof v === 'string' && v.length <= max ? v.trim() : '');
export const isId = (v) => typeof v === 'string' && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(v);

export function nameError(name) {
  if (typeof name !== 'string' || !/^[\p{L}\p{N}][\p{L}\p{N} '-]{1,14}[\p{L}\p{N}]$/u.test(name)) return '3 to 16 letters or digits. Space, - and \' are fine in the middle.';
  return null;
}
export const emailError = (email) => (typeof email === 'string' && email.length <= 120 && /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email) ? null : 'This is not an email address.');
const COMMON = new Set(['password', 'passwort', 'password1', 'password12', 'password123', '1234567890', '0123456789', 'qwertyuiop', 'iloveyou12', 'thelastcandle', 'lastcandle']);
export function passwordError(password, name = '', email = '') {
  if (typeof password !== 'string' || password.length < 10) return 'At least 10 characters. A short sentence is good.';
  if (password.length > 128) return 'At most 128 characters.';
  const p = password.toLowerCase();
  if (COMMON.has(p) || new Set(p).size < 4 || p === name.toLowerCase() || p === email.toLowerCase()) return 'This password is too easy to guess.';
  return null;
}
