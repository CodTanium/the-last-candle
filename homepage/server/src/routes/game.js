// Book ch. 26 (Authentication) - the login window of the GAME: /api/game/...
// No cookies here, so no CSRF either. The answer is a token; the game shows it to the game server (src/game.js).
import { Router } from 'express';
import { loginLimit } from '../middleware/limit.js';
import { newGameToken } from '../lib/token.js';
import { rightPassword } from './auth.js';

export default function gameRoutes(db, names) {
  const router = Router();
  router.post('/login', loginLimit(), names, async (req, res) => {
    const user = await rightPassword(db, req.body);
    await db.users.seen(user.id);
    res.json({ token: await newGameToken(db, user.id), name: user.name });
  });
  return router;
}
