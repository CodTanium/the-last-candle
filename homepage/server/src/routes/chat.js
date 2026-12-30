// Book ch. 14 (Extracting Parameters), 15 (Routing), 30.2 (Permissions) - /api/chat
// The page asks again every 3 seconds and always gets the newest lines. So a line that an admin removed is gone for everybody.
import { Router } from 'express';
import { csrf, needLogin } from '../middleware/auth.js';
import { HttpError } from '../middleware/errors.js';
import { createTalk } from '../lib/talk.js';

export default function chatRoutes(db) {
  const router = Router(), talk = createTalk(db);
  router.use(needLogin, csrf);

  router.get('/', async (req, res) => {
    const admin = req.user.role === 'admin';
    res.json({ lines: (await db.chat.latest(80)).map(({ userId, account, ...l }) => ({ ...l, mine: userId === req.user.id, ...(admin && { account, userId }) })) });
  });

  router.post('/', async (req, res) => {
    const { id } = await talk.speak(req.user.id, req.user.name, 'web', req.body?.text);
    res.status(201).json({ id });
  });

  // Your own line, or any line for an admin. Somebody else's line gives the same 404 as no line.
  router.delete('/:lineId', async (req, res) => {
    const id = /^\d{1,15}$/.test(req.params.lineId) ? await db.chat.byId(Number(req.params.lineId)) : null;
    if (!id || (id.userId !== req.user.id && req.user.role !== 'admin')) throw new HttpError(404, 'No such line.');
    await db.chat.remove(id.id);
    if (id.userId !== req.user.id) await db.log.add(req.user.name, 'remove chat line', id.account);
    res.status(204).end();
  });

  return router;
}
