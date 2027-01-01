# The Last Candle Online

**Degree project, final report**
Masoud Dehdar · Systemutvecklare · Medieinstitutet · Instructor: Jenni Litoreus · 2026-12-31

## Reflection
<!-- MASOUD WRITES THIS PART. Replace each line in *( )* with your own words. -->

**Did I estimate the time correctly?**
*(to be written by Masoud)*

**Was the scope well planned?**
*(to be written by Masoud)*

**What was easier than planned?**
*(to be written by Masoud)*

**What took longer than planned?**
*(to be written by Masoud)*

**Other reflections**
*(to be written by Masoud)*

## Project summary
I have built The Last Candle Online, a full stack website for my own 3D game. Players create an account, make a hero and see everything the hero carries. The website and the game use the same accounts and the same database. The website is made with React, the server with Node and Express, and nginx stands in front. Everything starts with Docker. The website is [online on Render](https://the-last-candle-r3el.onrender.com).

![The hero page with gear and the card of a weapon](images/hero-item.jpg)

## Outcome compared with the goal

| Goal in the plan | Outcome | Evidence |
|---|---|---|
| Register, log in, make a hero, see gear, quests and skills | Done | [Pages](../../homepage/client/src/pages), [API](../../homepage/server/src/routes) |
| Website and game share accounts and heroes | Done | Test `game.test.js` |
| One Docker command starts everything | Done | [docker-compose.yml](../../homepage/docker-compose.yml) |
| Automated tests on every push | Done | [GitHub Actions](https://github.com/CodTanium/the-last-candle/actions/workflows/web.yml) |
| Online, keyboard, no WCAG A or AA errors in the automatic check | Done. 19 views checked on my computer. The 6 public pages were also checked online, before the last changes | [TESTING.md](TESTING.md) |
| Two rounds of user tests | **Not done yet** | The form is ready in [TESTING.md](TESTING.md) |

## Time

| Sprint | Planned | What came out of it | Actual days |
|---|---|---|---|
| 1, foundation | 24 SP, 10 days | Docker, nginx, Express, database, accounts | *(Masoud)* |
| 2, heroes | 24 SP, 10 days | Heroes, save files, hero page, game server. No user test | *(Masoud)* |
| 3, finish | 24 SP, 10 days | Chat in the game, admin, security, accessibility, hosting, CI, report. No user test | *(Masoud)* |

The dates of all changes are in the [commit history](https://github.com/CodTanium/the-last-candle/commits/main/homepage).

## Application flow
![Flow from the home page to log in, heroes, account and admin](diagrams/flow.png)

A visitor can read the wiki and the hall of heroes without an account. After the login they come to **My heroes**, and from there to every other page. The game saves to the same database, so the hero page shows the newest state.

| Create account, with errors | New hero |
|---|---|
| ![The form shows a text under each wrong field](images/register-errors.jpg) | ![Class and look of a new hero](images/new-hero.jpg) |
| **Hall of heroes** | **Admin** |
| ![Table with the best heroes](images/ladder.jpg) | ![Admin page with players and actions](images/admin.jpg) |

## Purpose and target audience
I wanted to show that I can build and run a whole web system. The data comes from a real program and not from a made-up list, so I had to handle wrong, late and false data. The project is for players, for the admins who look after them, and for developers and employers who want to read the code.

## Technical solution
![nginx in front of the API and the game server, with the database behind](diagrams/architecture.png)

| Part | How I have solved it |
|---|---|
| **nginx** | The only open door. It gives out the React files, sends `/api` and `/ws` to Node, limits requests and sets security headers |
| **React** | One file per page. Shared parts: `Field`, `Form`, `Item`, the hook `useLoad` and the context `useUser` |
| **Express** | Routes, middleware and database code are separated. The order of the middleware decides what a request may do |
| **Game server** | A second Node program with WebSocket. It has the same image as the API but its own container, so one can restart without the other |
| **Docker** | The website is built in one stage and served from a small nginx image in the next. Containers are read-only and have no extra rights |

### Pages and API
![Site map with the API calls of each page](diagrams/sitemap.png)

### Database
![Database diagram: users own characters, characters own items, quests, skills and homes](diagrams/database.png)

The server keeps the save file of the game word for word, and also cuts it into tables. The game loads the file and the website reads the tables. The database is PostgreSQL, and all SQL is in one file, [`postgres.js`](../../homepage/server/src/db/postgres.js).

### What I took away
I first also built MongoDB as a second database, a chat page and a news page. They worked, but they made the project bigger without helping the goal. On 2027-01-01 I removed them, so the code is easier to read, test and explain. The chat is still in the game.

### Security

| Danger | What I have done |
|---|---|
| A stolen database | Passwords are stored with scrypt and a salt |
| Guessing passwords | Limits per address and per name |
| Another website acts in my user's name | CSRF token and a SameSite cookie |
| Reading somebody else's hero | The server answers 404, the same as for a hero that does not exist |
| A changed save file | Checksum, limits on every number, and a mark for the admin |

## User stories
- **Elias, the player**, can open his hero on the phone and read the numbers of his weapon.
- **Sofia, the admin**, can silence an account, look at marked heroes and see her actions in the log.
- **Gun-Maj, the recruiting manager**, finds a summary, screenshots, a live link and test results at the top of the README.

These are invented personas that guided the design. They are not test persons.

## Accessibility
I have checked the website with axe-core against WCAG 2.2 A and AA. The first run found problems in the gear slots, the chat list and a table header. I have fixed them, and the second run found none. After the last changes I checked 19 views again, with no findings. I have also given every page its own title and moved the focus when the page changes. Logging in works with only the keyboard. An automatic check cannot find every problem, so a test with a screen reader is still left to do.

## Tests
- **30 automated tests** pass against PostgreSQL. One more test is skipped, because it needs a real save file from a computer with the game. GitHub Actions runs them on every push.
- **The test files run at the same time**, each with its own database. That cut the run from 29 to 14 seconds.
- **User tests** are not done yet.

Details and commands are in [TESTING.md](TESTING.md).

## Tech stack
React 19, React Router 7, Vite 8, Node 24, Express 5, WebSocket, PostgreSQL 18, nginx, Docker Compose, GitHub Actions and Render.

I have used Claude Code as an AI assistant for code, tests and texts. Commits made with it say so in the commit message.

## What is left
1. User tests with three people, and changes after what they say.
2. A test with a screen reader.
3. A database that stays: the free one at Render stops after 30 days.

## References
- [React](https://react.dev), [Express](https://expressjs.com), [nginx](https://nginx.org/en/docs/), [Docker Compose](https://docs.docker.com/compose/)
- [OWASP Cheat Sheet Series](https://cheatsheetseries.owasp.org)
- [The A11Y Project checklist](https://www.a11yproject.com/checklist/)
- [Render documentation](https://render.com/docs)
