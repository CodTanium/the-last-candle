// Book ch. 14 (Extracting Parameters), 15 (Routing), 18 (Response), 30.2 (Permissions) - /api/heroes/...
import { Router } from 'express';
import { csrf, needLogin } from '../middleware/auth.js';
import { HttpError } from '../middleware/errors.js';
import { isId } from '../lib/names.js';

export default function heroRoutes(db) {
  const router = Router();

  // The hall of heroes is for everybody, so it says little: no owner, no id.
  router.get('/ladder', async (_req, res) => {
    const list = await db.heroes.ladder(50);
    res.json({ heroes: list.map(({ name, calling, look, level, farmLevel, played }) => ({ name, calling, look, level, farmLevel, played })) });
  });

  router.use(needLogin, csrf);

  // Ch. 14: app.param / router.param. The look-up AND the question "is it yours?" stand in ONE place, before every route with :heroId.
  router.param('heroId', async (req, _res, next, id) => {
    const hero = isId(id) ? await db.heroes.full(id) : null;
    // Somebody else's hero gives the same 404 as no hero: do not tell which ids exist.
    if (!hero || (hero.userId !== req.user.id && req.user.role !== 'admin')) throw new HttpError(404, 'No such hero.');
    req.hero = hero;
    next();
  });

  router.get('/', async (req, res) => res.json({ heroes: await db.heroes.ofUser(req.user.id) }));

  router.get('/:heroId', (req, res) => {
    const { userId, ...hero } = req.hero;
    res.json({ hero });
  });

  router.delete('/:heroId', async (req, res) => {
    if (req.hero.userId !== req.user.id) throw new HttpError(403, 'Not your hero.');
    if (req.body?.name !== req.hero.name) throw new HttpError(400, 'Write the name of the hero to say goodbye.', { name: 'This is not the name.' });
    await db.heroes.remove(req.hero.id);
    res.status(204).end();
  });

  return router;
}
