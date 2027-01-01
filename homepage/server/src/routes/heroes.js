// Book ch. 14 (Extracting Parameters), 15 (Routing), 18 (Response), 30.2 (Permissions) - /api/heroes/...
import { Router } from 'express';
import { csrf, needLogin } from '../middleware/auth.js';
import { HttpError } from '../middleware/errors.js';
import { isId } from '../lib/names.js';
import { makeHero } from '../lib/heroes.js';
import { BadSave, readSave } from '../lib/save.js';

/** Reads the save file of the game. A broken file becomes a friendly 400. */
function readSaveFile(text) {
  try {
    return readSave(text);
  } catch (err) {
    if (err instanceof BadSave) throw new HttpError(400, `This is not a whole save file of the game (${err.message}).`);
    throw err;
  }
}

function needOwner(req, _res, next) {
  if (req.hero.userId !== req.user.id) throw new HttpError(403, 'Not your hero.');
  next();
}

export default function heroRoutes(db) {
  const router = Router();

  // The hall of heroes is for everybody, so it says little: no owner, no id.
  router.get('/ladder', async (_req, res) => {
    const list = await db.heroes.ladder(50);
    const heroes = list.map((hero) => ({
      name: hero.name,
      calling: hero.calling,
      look: hero.look,
      level: hero.level,
      farmLevel: hero.farmLevel,
      played: hero.played,
    }));
    res.json({ heroes });
  });

  // From here on you must be logged in.
  router.use(needLogin, csrf);

  // Ch. 14: runs before every route with :heroId. It finds the hero AND asks "is it yours?".
  router.param('heroId', async (req, _res, next, id) => {
    const hero = isId(id) ? await db.heroes.full(id) : null;
    const maySee = hero && (hero.userId === req.user.id || req.user.role === 'admin');
    // Somebody else's hero gives the same 404 as no hero: do not tell which ids exist.
    if (!maySee) throw new HttpError(404, 'No such hero.');
    req.hero = hero;
    next();
  });

  router.get('/', async (req, res) => {
    res.json({ heroes: await db.heroes.ofUser(req.user.id) });
  });

  router.post('/', async (req, res) => {
    const hero = await makeHero(db, req.user.id, req.body);
    res.status(201).json({ hero: { id: hero.id, name: hero.name } });
  });

  // Bring a save file of the offline game into a new, empty online hero.
  // Nobody can know how that save was made, so the hero gets a mark and stays out of the hall of heroes until an admin says "it is fine".
  router.post('/:heroId/bring', needOwner, async (req, res) => {
    if (req.hero.savedAt) throw new HttpError(409, 'This hero has played already. Make a new hero for the old save.');
    const save = readSaveFile(req.body?.text);
    await db.heroes.save(req.hero.id, save, req.body.text, 'brought from an offline game', 0);
    res.status(204).end();
  });

  router.get('/:heroId', (req, res) => {
    const { userId, ...hero } = req.hero; // everything except the id of the account
    res.json({ hero });
  });

  router.delete('/:heroId', needOwner, async (req, res) => {
    if (req.body?.name !== req.hero.name) {
      throw new HttpError(400, 'Write the name of the hero to say goodbye.', { name: 'This is not the name.' });
    }
    await db.heroes.remove(req.hero.id);
    res.status(204).end();
  });

  return router;
}
