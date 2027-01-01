// Book ch. 30 (Security) - the chat. One set of rules for the website (routes/chat.js) and for the game line (hub.js).
// Both programs write into the same table, so a word from the website arrives in the game and the other way round.
const LONGEST = 200, BUCKET = 5, REFILL = 4000; // five lines at once, then one line every 4 seconds
export const KEEP_DAYS = 30; // older lines are thrown away (server.js, once an hour)

/** One clean line: no control signs, no signs that turn the reading direction, no invisible signs, single spaces. */
export function cleanLine(text) {
  if (typeof text !== 'string' || text.length > 2000) return '';
  return text.normalize('NFC').replace(/[\p{Cc}\p{Zl}\p{Zp}]/gu, ' ').replace(/[\u061C\u200B\u200E\u200F\u202A-\u202E\u2060-\u206F\uFEFF]/g, '').replace(/\p{M}{4,}/gu, '').replace(/\s+/g, ' ').trim();
}

export function createTalk(db) {
  const buckets = new Map(); // user id -> { left, at, last }
  const refuse = (status, message) => { throw Object.assign(new Error(message), { status, expose: true }); };
  const sweep = setInterval(() => { for (const [id, b] of buckets) if (Date.now() - b.at > 60_000) buckets.delete(id); }, 60_000);
  sweep.unref();
  return {
    /** place: "web" or "game". Name: the account on the website, the hero in the game. Both come from the database. */
    async speak(userId, name, place, raw) {
      const line = cleanLine(raw), now = Date.now();
      if (!line) refuse(400, 'Write something first.');
      if (line.length > LONGEST) refuse(400, `At most ${LONGEST} letters.`);
      const b = buckets.get(userId) ?? { left: BUCKET, at: now, last: '' };
      b.left = Math.min(BUCKET, b.left + (now - b.at) / REFILL); b.at = now; buckets.set(userId, b);
      if (b.left < 1) refuse(429, 'Slowly. Wait a few seconds.');
      if (line === b.last) refuse(400, 'You said that already.');
      const user = await db.users.byId(userId); // fresh: an admin can silence somebody at any moment
      if (!user || user.banned) refuse(403, 'This account is closed.');
      if (user.muted) refuse(403, 'You cannot write now. An admin has switched your voice off.');
      b.left -= 1; b.last = line;
      return db.chat.add(userId, name, place, line);
    },
  };
}
