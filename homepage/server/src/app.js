// Book ch. 4 (Hello World), 7 (MVC Structure and Modules), 11 (Applying Middleware), 12 (Types of Middleware)
// Builds the Express app. It does not open a port, so the tests can use it too.
// A request walks from top to bottom. THE ORDER IS THE LOGIC.
import express from 'express';
import session from 'express-session';
import helmet from 'helmet';
import config from './config.js';
import adminRoutes from './routes/admin.js';
import authRoutes from './routes/auth.js';
import chatRoutes from './routes/chat.js';
import gameRoutes from './routes/game.js';
import heroRoutes from './routes/heroes.js';
import { findUser } from './middleware/auth.js';
import { errorHandler, notFound } from './middleware/errors.js';
import { apiLimit, nameLimit } from './middleware/limit.js';
import { log } from './middleware/log.js';

export async function createApp(db) {
  const app = express();

  // Ch. 9 Settings
  app.set('trust proxy', config.production ? 1 : false); // exactly ONE proxy (nginx) may tell us the address of the visitor
  app.disable('x-powered-by');

  // 1. for everybody
  app.use(helmet()); // ch. 30.3: safe headers
  if (!config.test) app.use(log);
  app.get('/api/health', async (_req, res) => {
    await db.ping();
    res.json({ ok: true, database: 'postgres' });
  });
  app.use('/api', apiLimit());
  app.use('/api/heroes/:heroId/bring', express.json({ limit: '600kb' })); // a whole save file (routes/heroes.js)
  app.use(express.json({ limit: '20kb' })); // ch. 12.3: JSON text -> req.body
  app.use('/api', (_req, res, next) => {
    res.set('Cache-Control', 'no-store');
    next();
  });

  // 2. the game: no cookie, no session
  const names = nameLimit(); // one counter for the website and the game
  app.use('/api/game', gameRoutes(db, names));

  // 3. the website: ch. 12.8 cookie + session. The cookie holds only an id, the data stays in the database.
  const secure = config.siteUrl.startsWith('https:');
  app.use('/api', session({
    name: 'candle.sid',
    secret: config.sessionSecret,
    store: db.sessionStore(session),
    resave: false,
    saveUninitialized: false,
    cookie: { httpOnly: true, sameSite: 'lax', secure, maxAge: 7 * 864e5 },
  }));
  app.use('/api', findUser(db));
  app.use('/api/auth', authRoutes(db, names));
  app.use('/api/heroes', heroRoutes(db));
  app.use('/api/chat', chatRoutes(db));
  app.use('/api/admin', adminRoutes(db));
  app.use('/api', notFound);

  // 4. ch. 12.10: files. In Docker nginx does this; here it is for "npm run dev".
  if (!config.production) app.use('/wiki', helmet({ contentSecurityPolicy: false }), express.static(config.wikiDir));

  // 5. ch. 19: errors, always last
  app.use(errorHandler);
  return app;
}
