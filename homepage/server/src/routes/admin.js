// Book ch. 30.2 (Permissions) - /api/admin/...   Every route here stands behind needAdmin.
import { Router } from 'express';
import { csrf, needAdmin } from '../middleware/auth.js';
import { HttpError } from '../middleware/errors.js';
import { isId, text } from '../lib/names.js';

const PAGE = 50;
const shown = (u) => ({ id: u.id, name: u.name, email: u.email, role: u.role, banned: u.banned, muted: Boolean(u.muted), heroes: u.heroes, createdAt: u.createdAt, seenAt: u.seenAt });

export default function adminRoutes(db) {
  const router = Router();
  router.use(needAdmin, csrf);
  const ask = (req) => [text(req.query.search, 60), PAGE, PAGE * Math.min(10_000, Math.max(0, Math.trunc(Number(req.query.page)) || 0))];

  router.get('/numbers', async (_req, res) => res.json({ ...(await db.numbers()), database: db.type }));
  router.get('/log', async (_req, res) => res.json({ log: await db.log.list(100) }));
  router.get('/users', async (req, res) => res.json({ users: (await db.users.list(...ask(req))).map(shown) }));
  router.get('/heroes', async (req, res) => res.json({ heroes: await db.heroes.list(...ask(req)) }));

  router.param('userId', async (req, _res, next, id) => {
    req.target = isId(id) ? await db.users.byId(id) : null;
    if (!req.target) throw new HttpError(404, 'No such player.');
    next();
  });
  const notMe = (req, _res, next) => { if (req.target.id === req.user.id) throw new HttpError(409, 'Not on yourself: you could lock the door from outside.'); next(); };

  router.patch('/users/:userId', notMe, async (req, res) => {
    const { role, banned, muted } = req.body ?? {};
    if (role !== undefined && !['player', 'admin'].includes(role)) throw new HttpError(400, 'role is "player" or "admin".');
    if (banned !== undefined && typeof banned !== 'boolean') throw new HttpError(400, 'banned is true or false.');
    if (muted !== undefined && typeof muted !== 'boolean') throw new HttpError(400, 'muted is true or false.');
    if (muted !== undefined && muted !== Boolean(req.target.muted)) { await db.users.setMuted(req.target.id, muted); await db.log.add(req.user.name, muted ? 'silence' : 'voice back', req.target.name); }
    if (role !== undefined && role !== req.target.role) { await db.users.setRole(req.target.id, role); await db.log.add(req.user.name, `role ${role}`, req.target.name); }
    if (banned !== undefined && banned !== req.target.banned) { await db.users.setBanned(req.target.id, banned); await db.tokens.removeOf(req.target.id); await db.log.add(req.user.name, banned ? 'ban' : 'unban', req.target.name); }
    res.json({ user: shown(await db.users.byId(req.target.id)) });
  });

  router.delete('/users/:userId', notMe, async (req, res) => {
    if (req.body?.name !== req.target.name) throw new HttpError(400, 'Write the name of the player.');
    await db.users.remove(req.target.id);
    await db.log.add(req.user.name, 'delete player', req.target.name);
    res.status(204).end();
  });

  router.post('/heroes/:id/clear', async (req, res) => {
    const hero = isId(req.params.id) ? await db.heroes.byId(req.params.id) : null;
    if (!hero) throw new HttpError(404, 'No such hero.');
    await db.heroes.clearFlag(hero.id);
    await db.log.add(req.user.name, 'clear flag', hero.name);
    res.status(204).end();
  });

  return router;
}
