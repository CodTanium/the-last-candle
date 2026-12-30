# The Last Candle: website and game server

**What it is:** accounts, heroes, the hall of heroes, the wiki and the line between two players.
**Where it runs:** on your own PC, in Docker. Nothing is online until you host it.

## Start (2 commands)

```bash
cd homepage
node setup.mjs                  # once: makes .env with new random secrets
docker compose up -d --build    # website, API, game server, database
```

Open **http://localhost:8090**. You see the home page with the emblem. The wiki is at `/wiki/`.

| You want | Command |
|---|---|
| MongoDB in place of PostgreSQL (each keeps its own data) | `node setup.mjs --db mongo`, then the second command again |
| Yourself as admin (register on the website first) | `cd server && npm run make-admin -- YourName` |
| See what happens | `docker compose logs -f api game` |
| Stop (the data stays) | `docker compose stop` |

## How it hangs together

```
 browser ──┐                       ┌─> api   (Express 5)   website, accounts, admin
           ├──> web (nginx) :8090 ─┤                                   │
 the game ─┘    pages, wiki        └─> game  (WebSocket)   heroes, other players
                                                                       │
                                              postgres  OR  mongo  <───┘
```

| Folder | What is in it |
|---|---|
| `client/` | The website: React 19 + Vite. One file per page in `src/pages/` |
| `server/src/routes/` | The API: `auth`, `heroes`, `admin`, `game` |
| `server/src/hub.js` | The game line: play, save, see each other |
| `server/src/db/` | The two databases behind one door: `postgres.js`, `mongo.js` |
| `nginx/` | The front door: pages, wiki, headers, limits |
| `setup.mjs` | Makes `.env` |

## Where every piece of a hero is kept

The game writes one save text. `server/src/lib/save.js` reads it, checks it and cuts it into pieces. The database keeps both: the whole text (the game loads it again) and the pieces (the website shows them).

| Piece | Read by | PostgreSQL table | Shown on |
|---|---|---|---|
| Level, experience, ashes, bank, place, health, look | `readSave` | `characters` | My heroes, hero page, hall of heroes |
| Worn things, bag, stash, with bonuses and gems | `readSave` | `character_items` | Hero page: gear and bag |
| Quests and how far they are | `readSave` | `character_quests` | Hero page: quests |
| Skill tree, weapon skills, farmin skills | `readSave` | `character_skills` | Hero page: skills |
| Rented homes | `readSave` | `character_homes` | Hero page |
| Accounts, roles, what the admin did | `routes/auth.js`, `routes/admin.js` | `users`, `admin_log` | Account, Admin |

In MongoDB a hero is one document with the same pieces inside.

## Which chapter of the Express book stands where

| File | Chapter |
|---|---|
| `server/src/server.js` | 20.4 (app.listen) |
| `server/src/app.js` | 4 (Hello World), 7 (MVC Structure and Modules), 11 (Applying Middleware), 12 (Types of Middleware) |
| `server/src/config.js` | 8 (Configuration), 10 (Environments), 23 (Keys and Passwords) |
| `server/src/hub.js` | 31 (Socket.IO: talking in both directions). We use `ws`: the plain WebSocket that Unity speaks too. |
| `server/src/db/index.js` | 22 (Using Databases in Modules) |
| `server/src/db/mongo.js` | 22 (Using Databases in Modules) |
| `server/src/db/postgres.js` | 22 (Using Databases in Modules) |
| `server/src/lib/password.js` | 23 (Keys and Passwords), 26 (Authentication) |
| `server/src/lib/token.js` | 26 (Authentication) |
| `server/src/middleware/auth.js` | 12.8 (session), 26 (Authentication), 30.1 (CSRF), 30.2 (Permissions) |
| `server/src/middleware/errors.js` | 19 (Error Handling) |
| `server/src/middleware/limit.js` | 30 (Security) |
| `server/src/middleware/log.js` | 12.2 (logger) |
| `server/src/routes/admin.js` | 30.2 (Permissions) |
| `server/src/routes/auth.js` | 15 (Routing), 26 (Authentication) |
| `server/src/routes/game.js` | 26 (Authentication) |
| `server/src/routes/heroes.js` | 14 (Extracting Parameters), 15 (Routing), 18 (Response), 30.2 (Permissions) |

## Work on it

```bash
docker compose up -d                 # the database
cd server && npm run dev             # API with reload; npm run dev:game = game server
cd client && npm run dev             # website with reload
```

Stop the containers `api`, `game` and `web` first when a port is taken.

## Tests

```bash
cd server
npm test                             # the database from .env
DB_TYPE=mongo npm test               # the other one (its container must run)
```

The tests use their own database `candle_test`. Your accounts are never touched.
`node test/bot.mjs make | walk | clean` = a second player on the real server: make, walk a circle, clean up.

## Safe by design

| Danger | What stops it |
|---|---|
| A stolen database | Passwords are stored as scrypt with salt, never as text |
| Guessing passwords | 10 wrong tries per address in 15 minutes, 60 per name in an hour |
| Many logins at once | A queue of 40, then "try again in a moment" |
| Another website acts in your name | CSRF text, SameSite cookie, the game line refuses browser pages |
| Reading the hero of somebody else | The server answers "does not exist" |
| A changed save file | Checksum, limits, and a mark for the admin when a jump cannot be |
| Secrets on GitHub | `.env` is ignored by git |

## Put it online

1. `node setup.mjs --url https://your-address.example`. This also switches nginx to `front/https.conf`.
2. Put a proxy with a certificate in front of port 8090 (Caddy, Cloudflare Tunnel, Traefik). It must send `X-Forwarded-For` and `X-Forwarded-Proto`.
3. Keep `WEB_BIND=127.0.0.1`: only the proxy may reach nginx.
4. `docker compose up -d --build`
5. Check: log in, then look in the browser at Application > Cookies. `candle.sid` must have **Secure**.

The game takes the same address: start menu > Play online.
