// Making a hero: the same rules on the website (routes/heroes.js) and in the game (hub.js).
import { nameError } from './names.js';
import { CALLINGS, isLook } from './save.js';

export const MAX_HEROES = 8;
export async function makeHero(db, userId, { name, calling, look } = {}) {
  const refuse = (status, message, fields) => { throw Object.assign(new Error(message), { status, expose: true, fields }); };
  const bad = nameError(name);
  if (bad) refuse(400, bad, { name: bad });
  if (!CALLINGS.includes(calling) || !isLook(look)) refuse(400, 'This hero is not possible.');
  if ((await db.heroes.ofUser(userId)).length >= MAX_HEROES) refuse(409, `${MAX_HEROES} heroes are enough.`);
  return db.heroes.create({ userId, name, calling, look }); // a taken name throws Taken
}
