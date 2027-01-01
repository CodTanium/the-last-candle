# The Last Candle: website and game server

**What it is:** accounts, heroes, news, chat, the hall of heroes, the wiki and the line between two players.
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
| `server/src/routes/` | The API: `auth`, `heroes`, `chat`, `admin`, `game` |
| `server/src/hub.js` | The game line: play, save, see each other |
| `server/src/db/` | The two databases behind one door: `postgres.js`, `mongo.js` |
| `nginx/` | The front door: pages, wiki, headers, limits |
| `setup.mjs` | Makes `.env` |
| `pack.mjs` | Packs all a server needs into one file |
| `render.mjs` | Makes the small repo for Render |
| `backup.mjs` | Saves the database and puts it back |

## What people can do on the website

| Page | What |
|---|---|
| News | What is new in the game. It is read from `CHANGELOG.md` when the wiki is built (`cd website && dotnet run Build.cs`) |
| My heroes > New hero | Name, class and look. The hero waits in the game under Play online |
| My heroes > Bring your hero | Choose `save.json` of the offline game: level, gear, bag, quests, skills and homes come along. The hero gets the mark "brought from an offline game", so an admin can look at it |
| Chat | One room for the website and the game (Enter in the game). 200 letters a line, 5 lines at once and then one every 4 seconds |
| Admin | Look at accounts, roles, marks; silence or close an account; remove chat lines |

**Not there:** a filter for bad words. An admin removes lines by hand.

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
| `server/src/routes/chat.js` | 14 (Extracting Parameters), 15 (Routing), 30.2 (Permissions) |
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

Every test file has its own database (`candle_test_chat`, `candle_test_game` ...), so the files run at the same time. Your accounts are never touched.
`bash tools/test-online.sh` (from the root of the repo, with Unity open) plays online for real: login, chat, a second player, a restart of the server.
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
| Code in a chat line | A line is shown as text only, in the browser and in the game |
| Somebody floods the chat | A limit per account, and an admin can silence it |
| Old chat lines | Lines older than 30 days are removed |

## Put it online with Render

**What you get:** the website, the wiki, the chat and the game line at `https://<name>.onrender.com`, with a certificate, in Frankfurt.
**What it costs:** `render.yaml` asks for the free plans.

| | Free (now) | Paid ([prices](https://render.com/pricing), 2026-12-31) |
|---|---|---|
| A month | $0 | web service $7 + database $6 + $0.30 for 1 GB = about $13.30 |
| Awake | Sleeps after 15 quiet minutes, wakes in about a minute | Always |
| Accounts and heroes | Stop after 30 days, **deleted 14 days later** | Stay, and you can go back 3 days |
| Traffic | 5 GB a month | 5 GB, then $0.15 for each GB |

**Keep it:** change the plans in `render/render.yaml` as its first lines say, before the 30 days are over. The accounts stay.

| File | Does |
|---|---|
| `render/render.yaml` | The order for Render: one web service, one database, the secrets are made there |
| `render/Dockerfile`, `render/start.mjs` | nginx, API and game server in one container, so one bill |
| `nginx/front/render.conf` | Reads the real address of a visitor behind Render |
| `render.mjs` | Makes the small repo for Render in `dist/render-repo` (65 MB). The game repo is too big: Render stops a build at 16 GB |

**1. Once: the small repo.** Make an empty repo on GitHub (private is fine), then:
```bash
cd homepage
node render.mjs
git -C ../dist/render-repo remote add origin https://github.com/<you>/<small-repo>.git
node render.mjs --push
```
**2. Once: Render.** [Log in with GitHub](https://dashboard.render.com) > **New** > **Blueprint** > choose the small repo > branch `online` > **Apply**. The first build takes some minutes. The address stands at the top of the service `the-last-candle`.

**3. Once: you as admin.** Register on the new website. Then in Render: service > **Environment** > add `ADMIN_NAME` = your name > save. The server restarts and makes you the first admin; log in again. (Paid plan: service > **Shell** > `node src/scripts/make-admin.js YourName`.)

**4. The game.** A file `server.txt` with one line, `https://<name>.onrender.com`, beside `TheLastCandle.exe`.

**Update:** `node render.mjs --push`. Render builds it and changes over; players get "the server restarts" and their last save is kept.
**Own domain:** service > Settings > Custom Domains, then Environment > `SITE_URL` = `https://your-domain`.
**Backup:** only the paid database has one: it can go back to a moment of the last 3 days ([how](https://render.com/docs/postgresql-backups)). `backup.mjs` is only for the Docker version below.

## Put it online on your own Linux server

**You need:** a Linux server with Docker (2 GB memory is enough to start), and an address (a domain) that points to it.

**1. On your PC: pack and upload**
```bash
cd homepage
node pack.mjs                                             # dist/last-candle-server.tar.gz, about 54 MB, without your .env
scp ../dist/last-candle-server.tar.gz you@your-server:    # or the upload window of your host
```

**2. On the server: unpack and start**
```bash
mkdir -p candle && tar -xzf last-candle-server.tar.gz -C candle && cd candle/homepage
node setup.mjs --url https://your-address.example         # new secrets, made on the server
docker compose up -d --build
```
No Node on the server? `docker run --rm -v "$PWD":/w -w /w node:24-alpine node setup.mjs --url https://your-address.example`

**3. The certificate.** Put a proxy in front of port 8090. With [Caddy](https://caddyserver.com/docs/quick-starts/reverse-proxy) installed on the server the whole file `/etc/caddy/Caddyfile` is:
```
your-address.example {
    reverse_proxy 127.0.0.1:8090
}
```
Caddy gets the certificate itself and sends `X-Forwarded-For` and `X-Forwarded-Proto`. Keep `WEB_BIND=127.0.0.1` in `.env`: only the proxy may reach nginx. Open only the ports 80 and 443 in the firewall.

**4. Yourself as admin.** Register on the website, then:
```bash
docker compose exec api npm run make-admin -- YourName
```

**5. The game.** Put a file `server.txt` with one line, `https://your-address.example`, beside `TheLastCandle.exe`. Everybody who gets that folder plays on your server. Without the file the game looks on its own PC.

**6. Check**

| Look | Right is |
|---|---|
| `https://your-address.example/api/health` | `"ok":true` |
| Log in, then in the browser: Application > Cookies | `candle.sid` has **Secure** |
| Write in Chat, press Enter in the game | The line is in both |

## Backup

```bash
node backup.mjs                               # private/backups/candle-postgres-<date>.dump
node backup.mjs --restore <file> --yes        # everything newer than the file is gone
```
The file holds e-mail addresses and password hashes: keep it private. Make one before every update.

**Update:** pack again, upload, unpack over the old folder, `docker compose up -d --build`. `.env` and the database stay.

**People in the EU:** you keep names, e-mail addresses and chat lines. Say so on your website, and remove an account when somebody asks (Account > Delete does it at once).
