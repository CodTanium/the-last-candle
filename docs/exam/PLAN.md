# The Last Candle Online

**Degree project, project plan**
Masoud Dehdar · Systemutvecklare · Medieinstitutet · Instructor: Jenni Litoreus · 2026-12-31

## Project idea summary
The Last Candle Online is a full stack website for my own 3D game. Players create an account, make a hero and see everything the hero carries. The website and the game use the same accounts and the same database, so a hero that finds a sword in the game shows it on the website. I build it with React, Node with Express, and nginx, and everything starts with one Docker command. The project is about the web part. The game is the client that makes the data real.

## Application flow
![Flow from the home page to log in, heroes, chat, account and admin](diagrams/flow.png)

1. A visitor lands on the home page and can read the wiki, the news and the hall of heroes without an account.
2. The visitor creates an account or logs in, and comes to **My heroes**.
3. From there they make a hero, open a hero page, chat, or change their account.
4. In the game they log in with the same name. The game saves, and the hero page shows the new state.
5. An admin has one page more, for players, heroes and the log.

## Purpose
I want to show that I can build and run a whole web system, not only a page. The data comes from a real program that sends it, sometimes wrong and sometimes late, so validation, security and error handling matter.

**The value:** players keep their heroes safe on a server and can look at them anywhere. For me it is a portfolio case with every layer: interface, API, database, proxy, containers, tests and hosting.

## Target audience
- **Players of the game** who want to save online, compare heroes and talk with others.
- **Admins** who must keep the place friendly and find cheated saves.
- **Developers and employers** who want to read, start and judge the code in a few minutes.

## Goal
After six weeks:
- A visitor can register, log in, make a hero and see gear, quests and skills from the database.
- Website and game share accounts, heroes and chat.
- `docker compose up` starts the whole system on a new computer.
- The API has automated tests that run on every push.
- The website is online, can be used with only a keyboard, and has no known WCAG A or AA errors in an automatic check.

**Not in scope:** payments, a mobile app, a filter for bad words, and shared monsters between players.

## Activity and time plan
The scale from the course: 1 SP = half a day, 3 SP = one day, 5 SP = half a week. Each sprint is ten working days. The numbers are estimates.

| Week, sprint | Objective | SP | Days |
|---|---|---|---|
| 1-2, sprint 1 | The foundation: Docker with nginx, API and database. A person can register and log in | 24 | 10 |
| 3-4, sprint 2 | The heart: heroes are made, saved by the game and shown on the website. First user test | 24 | 10 |
| 5-6, sprint 3 | Ready for others: chat, admin, security, accessibility, hosting, second user test, report | 27 | 10 |

![Board with the backlog of the three sprints and story points](diagrams/board.png)

**Biggest risks**

| Risk | What I do |
|---|---|
| The game sends broken or false data | Check every save on the server and mark strange ones for an admin |
| Hosting takes too long | Run the same containers locally from sprint 1, so hosting is only a new place |
| The scope grows | Chat and MongoDB come last and can be left out |

## Site map and technical breakdown
![Site map with the API calls of each page](diagrams/sitemap.png)

| Function | View (React) | API (Express) |
|---|---|---|
| Account | `Enter`, `Account` | `/api/auth`: register, login, logout, password, me |
| Heroes | `Heroes`, `NewHero`, `Hero` | `/api/heroes`: list, create, read, bring a save, delete |
| Hall of heroes | `Ladder` | `/api/heroes/ladder` |
| Chat | `Chat` | `/api/chat`: read, write, remove |
| Admin | `Admin` | `/api/admin`: numbers, users, heroes, log |
| Playing | the game | `/api/game` for the login, `/ws` for the live line |

Reusable React parts: `Field` (label, input, error), `Form` (busy, errors), `Item` (one thing in a slot), the hook `useLoad` (load data) and the context `useUser` (who is logged in).

![nginx in front of the API and the game server, with the database behind](diagrams/architecture.png)

nginx is the only door. It gives out the built React files and sends `/api` and `/ws` on to Node. The database is on an inner network.

## Database structure
![Database diagram: users own characters, characters own items, quests, skills and homes](diagrams/database.png)

One user has many characters. One character has many items, quests, skills and homes. When a user is deleted, everything that belongs to the user goes too (`on delete cascade`).

## User stories
### Persona 1: Elias, 24, the player
Elias plays in the evening and wants to show a friend his new hammer. On the bus he opens the website on his phone, logs in, opens his hero and reads the numbers of the hammer. Then he looks at the hall of heroes to see who is ahead.
*As a player I want to see my hero without starting the game, so that I can plan what to do next.*

### Persona 2: Sofia, 31, the admin
Sofia looks after the community. Somebody floods the chat and one hero went from level 3 to 50 in a minute. She opens the admin page, silences the account and looks at the marked hero. The log shows what she did.
*As an admin I want to see strange saves and stop bad behaviour, so that the place stays fair.*

### Persona 3: Gun-Maj, 58, the recruiting manager
Gun-Maj has ten applications and five minutes for each. She opens the repository, sees screenshots and a short summary, clicks the live website and sees that the tests are green. She sends the link to a developer, who starts the project with two commands.
*As an employer I want to understand the project quickly, so that I can decide on an interview.*

## Accessibility
The European Accessibility Act applies from June 2025. I use WCAG 2.2, level AA, as my target.

- **Not only colour:** a wrong field has a text that says what is wrong, not only a red border. All fields in a form are required.
- **Keyboard:** everything works with Tab, Enter and the arrow keys. The focus is always visible, and the first Tab stop is a link to the content.
- **Screen readers:** real labels, headings and landmarks. Errors use `role="alert"`, and every page has its own title.
- **Contrast and size:** at least 4.5:1 for text. The page works at a width of 390 pixels.

I check with axe-core, with only the keyboard, and with the checklist of the A11Y Project.

## Test plan
**Automated, on every push:** tests of the API and the game line against a real database, a build of the website, and a start of the whole Docker system.

**User tests:** one round after week 4 and one in week 6, with three people each. They get these tasks and no help:
1. Create an account and make a hero.
2. Find out which weapon the hero carries and what it does.
3. Write a line in the chat and remove it again.

After that I ask what was hard, what they expected but did not find, and what they would change first. The form is in [TESTING.md](TESTING.md).

## Tech stack
I chose one language, JavaScript, for both the website and the server, because I can share knowledge and move fast. React, Express, nginx and Docker are common at work, so the project trains what employers ask for.

| Part | Choice |
|---|---|
| Website | React 19, React Router 7, Vite 8 |
| Server | Node 24, Express 5, WebSocket (`ws`) |
| Data | PostgreSQL 18. MongoDB 8 as alternative, chosen with one setting |
| Security | Sessions in cookies, scrypt, CSRF token, rate limits, Helmet |
| Tests | The test runner in Node, axe-core for accessibility |
| Deployment | Docker Compose, nginx, GitHub Actions, Render |
| Graphics | Pictures from my own game. Fonts Cinzel and Pirata One. Sources in [CREDITS.md](../../CREDITS.md) |
| Tools | VS Code, Git and GitHub, Claude Code as AI assistant |
| Documentation | README, this plan, the report and a guide for running the server |

## References
- [React documentation](https://react.dev)
- [Express documentation](https://expressjs.com)
- [nginx documentation](https://nginx.org/en/docs/)
- [Docker Compose documentation](https://docs.docker.com/compose/)
- [OWASP Cheat Sheet Series](https://cheatsheetseries.owasp.org)
- [The A11Y Project checklist](https://www.a11yproject.com/checklist/)
- [European Accessibility Act](https://en.wikipedia.org/wiki/European_Accessibility_Act)
