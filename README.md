<div align="center">

# The Last Candle Online

**Degree project by Masoud Dehdar · Systemutvecklare, Medieinstitutet**

A full stack website where players of my own 3D game make an account, build a hero and see everything the hero carries.

[**Open the live website**](https://the-last-candle-r3el.onrender.com) · [Project plan](docs/exam/PLAN.md) · [Final report](docs/exam/REPORT.md) · [Tests](docs/exam/TESTING.md)

[![web](https://github.com/CodTanium/the-last-candle/actions/workflows/web.yml/badge.svg?branch=main)](https://github.com/CodTanium/the-last-candle/actions/workflows/web.yml)
![React 19](https://img.shields.io/badge/React-19-0b1020?logo=react)
![Express 5](https://img.shields.io/badge/Express-5-0b1020?logo=express)
![nginx](https://img.shields.io/badge/nginx-1.31-0b1020?logo=nginx)
![Docker](https://img.shields.io/badge/Docker-Compose-0b1020?logo=docker)
![PostgreSQL 18](https://img.shields.io/badge/PostgreSQL-18-0b1020?logo=postgresql&logoColor=white)

<img src="docs/exam/images/hero-item.jpg" width="100%" alt="The page of a hero, with gear, picture and numbers. A card shows the details of a hammer">

</div>

The live website is on a free host and sleeps when nobody uses it. The first visit can take a minute.

## In short

| | |
|---|---|
| **What** | Accounts, heroes, a hall of heroes, an admin page and a wiki. The website and the game share one database |
| **Why** | To build and run a whole web system with data from a real program |
| **My part** | Interface, API, database, proxy, containers, tests and hosting, with Claude Code as AI assistant |
| **Result** | Online, with automated tests on two databases and no findings in the automatic accessibility check |

## Screenshots

| Home | Create account: the text says what is wrong |
|---|---|
| <img src="docs/exam/images/home.jpg" alt="The home page with a picture of the village and a button to create an account"> | <img src="docs/exam/images/register-errors.jpg" alt="The form with an error text under each field"> |
| **New hero** | **My heroes** |
| <img src="docs/exam/images/new-hero.jpg" alt="Choose name, class and look"> | <img src="docs/exam/images/heroes.jpg" alt="Two heroes as cards"> |
| **Hall of heroes** | **Admin** |
| <img src="docs/exam/images/ladder.jpg" alt="Table with the best heroes"> | <img src="docs/exam/images/admin.jpg" alt="Players with role, silence, close and delete"> |

<details>
<summary>On a phone, and the hall of heroes</summary>

| Home | Hero | Hall of heroes |
|---|---|---|
| <img src="docs/exam/images/mobile-home.jpg" width="240" alt="The home page on a phone"> | <img src="docs/exam/images/mobile-hero.jpg" width="240" alt="A hero on a phone"> | <img src="docs/exam/images/ladder.jpg" alt="A table with the best heroes"> |

</details>

The people in the screenshots are example data.

## How it works
![nginx in front of the API and the game server, with the database behind](docs/exam/diagrams/architecture.png)

nginx is the only open door. It gives out the React website and sends API calls and the live line of the game on to Node.

| Part | Technology | Code |
|---|---|---|
| Website | React 19, React Router, Vite | [`homepage/client`](homepage/client/src) |
| Components | `Field`, `Form`, `Item`, hook `useLoad` | [`components`](homepage/client/src/components), [`lib`](homepage/client/src/lib) |
| API | Node, Express 5 | [`homepage/server`](homepage/server/src) |
| Game server | Node, WebSocket | [`hub.js`](homepage/server/src/hub.js) |
| Database | PostgreSQL | [`db`](homepage/server/src/db) |
| Proxy | nginx | [`homepage/nginx`](homepage/nginx) |
| Containers | Docker Compose | [`docker-compose.yml`](homepage/docker-compose.yml) |
| Pipeline | GitHub Actions | [`web.yml`](.github/workflows/web.yml) |

**Worth a look:** passwords with scrypt, CSRF protection and rate limits, checks for false save files, read-only containers, and an API where a hero of somebody else answers like a hero that does not exist. The list is in the [guide of the server](homepage/README.md#safe-by-design).

## Start it yourself
You need Docker and Node 22 or newer. The game files are large, so this gets only the web part:

```bash
git clone --filter=blob:none --sparse https://github.com/CodTanium/the-last-candle.git
cd the-last-candle
git sparse-checkout set homepage website
cd homepage
node setup.mjs                  # makes .env with new random secrets
docker compose up -d --build    # website, API, game server, database
```

Open **http://localhost:8090**. More commands and hosting: [homepage/README.md](homepage/README.md).

## Where is what
```
the-last-candle/
├─ README.md              you are here
├─ homepage/              THE EXAM PROJECT
│  ├─ client/             website (React)
│  │  └─ src/
│  │     ├─ App.jsx       which address shows which page
│  │     ├─ pages/        one file for each page
│  │     ├─ components/   Field, Form, Item
│  │     └─ lib/          talk to the API, who is logged in, game texts
│  ├─ server/             API and game server (Node, Express)
│  │  ├─ src/
│  │  │  ├─ app.js        the order of everything in the API
│  │  │  ├─ routes/       auth, heroes, admin, game, chat
│  │  │  ├─ middleware/   login check, limits, errors
│  │  │  ├─ db/           postgres.js (all SQL), schema.sql (all tables)
│  │  │  └─ hub.js        the live line of the game
│  │  └─ test/            automated tests
│  ├─ nginx/              the front door
│  └─ docker-compose.yml  starts everything
├─ website/               the wiki (finished HTML pages)
├─ docs/
│  ├─ exam/               plan, report, tests, PDF, diagrams, screenshots
│  └─ study/              a course about this project
├─ src/game/              the 3D game (Unity)
└─ tools/                 scripts that make 3D models and sounds
```

## Documents and assets

| | |
|---|---|
| **Exam** | [Plan](docs/exam/PLAN.md) ([PDF](docs/exam/PLAN.pdf)) · [Report](docs/exam/REPORT.md) ([PDF](docs/exam/REPORT.pdf)) · [Tests](docs/exam/TESTING.md) · [Diagrams](docs/exam/diagrams) · [Screenshots](docs/exam/images) |
| **Game** | [About the game](docs/GAME.md) · [Library with every map, monster and item](docs/library/README.md) · [Download for Windows](https://github.com/CodTanium/the-last-candle/releases/latest) |
| **Assets** | [Pictures](docs/images) · [Icons and pictures of the website](website/img) · [3D models](src/game/Assets/Game/Models) · [Scripts that make the 3D models](tools/blender) |
| **Rights** | [Sources and licences of all assets](CREDITS.md) · [MIT licence](LICENSE) |

## The game behind it
The Last Candle is my open source 3D action RPG, made with Unity. It is the second part of this repository: it gives the website its players, heroes and items. [Read more about the game](docs/GAME.md).

<img src="docs/images/village.jpg" width="100%" alt="The village of Candlepeak by night, around the great candle">
