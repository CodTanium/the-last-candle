// Book ch. 30.2 (Permissions) - /api/admin/...   Every route here stands behind needAdmin.
import { Router } from 'express';
import { csrf, needAdmin } from '../middleware/auth.js';
import { HttpError } from '../middleware/errors.js';
import { isId, text } from '../lib/names.js';

const PAGE_SIZE = 50;
const MAX_PAGE = 10_000;

// Only these fields of a player are sent. The password hash is not one of them.
function shown(user) {
  return {
    id: user.id,
    name: user.name,
    email: user.email,
    role: user.role,
    banned: user.banned,
    muted: Boolean(user.muted),
    heroes: user.heroes,
    createdAt: user.createdAt,
    seenAt: user.seenAt,
  };
}

/** ?search=...&page=... from the address, made safe. */
function readSearch(req) {
  const search = text(req.query.search, 60);
  const page = Math.trunc(Number(req.query.page)) || 0;
  const safePage = Math.min(MAX_PAGE, Math.max(0, page));
  return { search, offset: safePage * PAGE_SIZE };
}

function notMyself(req, _res, next) {
  if (req.target.id === req.user.id) throw new HttpError(409, 'Not on yourself: you could lock the door from outside.');
  next();
}

export default function adminRoutes(db) {
  const router = Router();
  router.use(needAdmin, csrf);

  router.get('/numbers', async (_req, res) => {
    res.json(await db.numbers());
  });

  router.get('/log', async (_req, res) => {
    res.json({ log: await db.log.list(100) });
  });

  router.get('/users', async (req, res) => {
    const { search, offset } = readSearch(req);
    const users = await db.users.list(search, PAGE_SIZE, offset);
    res.json({ users: users.map(shown) });
  });

  router.get('/heroes', async (req, res) => {
    const { search, offset } = readSearch(req);
    res.json({ heroes: await db.heroes.list(search, PAGE_SIZE, offset) });
  });

  // Runs before every route with :userId and finds the player.
  router.param('userId', async (req, _res, next, id) => {
    req.target = isId(id) ? await db.users.byId(id) : null;
    if (!req.target) throw new HttpError(404, 'No such player.');
    next();
  });

  // Change the role, close the account or silence the player. Every change goes into the log.
  router.patch('/users/:userId', notMyself, async (req, res) => {
    const { role, banned, muted } = req.body ?? {};
    const target = req.target;
    if (role !== undefined && !['player', 'admin'].includes(role)) throw new HttpError(400, 'role is "player" or "admin".');
    if (banned !== undefined && typeof banned !== 'boolean') throw new HttpError(400, 'banned is true or false.');
    if (muted !== undefined && typeof muted !== 'boolean') throw new HttpError(400, 'muted is true or false.');

    if (muted !== undefined && muted !== Boolean(target.muted)) {
      await db.users.setMuted(target.id, muted);
      await db.log.add(req.user.name, muted ? 'silence' : 'voice back', target.name);
    }
    if (role !== undefined && role !== target.role) {
      await db.users.setRole(target.id, role);
      await db.log.add(req.user.name, `role ${role}`, target.name);
    }
    if (banned !== undefined && banned !== target.banned) {
      await db.users.setBanned(target.id, banned);
      await db.tokens.removeOf(target.id);
      await db.log.add(req.user.name, banned ? 'ban' : 'unban', target.name);
    }
    res.json({ user: shown(await db.users.byId(target.id)) });
  });

  router.delete('/users/:userId', notMyself, async (req, res) => {
    if (req.body?.name !== req.target.name) throw new HttpError(400, 'Write the name of the player.');
    await db.users.remove(req.target.id);
    await db.log.add(req.user.name, 'delete player', req.target.name);
    res.status(204).end();
  });

  // "It is fine": take the mark away from a strange save.
  router.post('/heroes/:id/clear', async (req, res) => {
    const hero = isId(req.params.id) ? await db.heroes.byId(req.params.id) : null;
    if (!hero) throw new HttpError(404, 'No such hero.');
    await db.heroes.clearFlag(hero.id);
    await db.log.add(req.user.name, 'clear flag', hero.name);
    res.status(204).end();
  });

  return router;
}
