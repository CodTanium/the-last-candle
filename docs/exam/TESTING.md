# Tests

[Exam project](../../README.md) · [Plan](PLAN.md) · [Report](REPORT.md)

## Automated tests
```bash
cd homepage
node setup.mjs && docker compose up -d
cd server && npm ci && npm test        # needs Node 22 or newer
```

| File | What it proves |
|---|---|
| [`website.test.js`](../../homepage/server/test/website.test.js) | Accounts, sessions, CSRF, rights, limits |
| [`game.test.js`](../../homepage/server/test/game.test.js) | Login of the game, saving, broken and impossible saves, two players |
| [`chat.test.js`](../../homepage/server/test/chat.test.js) | The chat of the game, heroes made on the website, bringing an old save, silencing |
| [`guard.test.js`](../../homepage/server/test/guard.test.js) | Password guessing, many logins at once, a lost connection |

**Result 2027-01-01:** 31 tests, 30 passed, 0 failed, 1 skipped (it needs a real save file). The Docker start is tested in [GitHub Actions](https://github.com/CodTanium/the-last-candle/actions/workflows/web.yml).

## Accessibility
axe-core with the rules for WCAG 2.0, 2.1 and 2.2, A and AA, and best practice, in Chromium, 2026-12-31. 17 views, among them two at 390 pixels width.

| Found in the first run | Fixed with |
|---|---|
| Gear slots had a label without a role | `role="group"`, and the card is linked with `aria-describedby` |
| The chat list lost its list items | The role `log` is now on a box around the list |
| An empty table header on the admin page | The header says "Actions" |
| Every page had the same title (found by hand) | Own title and moved focus at every page change |

**Second run:** 0 findings on all 17 views. **Online, 2026-12-31:** 0 findings on the 6 public pages of the live website, in the version of that day.

**After the website was made simpler, 2027-01-01:** 19 views, 0 findings, on my computer. The new version is online since the same day: 0 findings on its 5 public pages. The same run also made and deleted a hero, changed a password, silenced a player and searched in the admin page.

**Keyboard:** the first Tab stop is "To the page", and login works without a mouse. **Not tested yet:** a screen reader.

## Demo with example data
The screenshots use example accounts in their own database `candle_demo`. [`demo.mjs`](../../homepage/server/test/demo.mjs) makes them through the real API, and it only runs against port 5180.

1. Create the database `candle_demo`. Start the API with `POSTGRES_URL` ending in `/candle_demo` and `SITE_URL=http://localhost:5180`.
2. Start the website with `npm run dev` in `homepage/client`.
3. Run `node test/demo.mjs` in `homepage/server`.

## User tests
**Status: not done yet.** One form for each person. Do not help. Write what the person does, not what you hope.

| | Person 1 | Person 2 | Person 3 |
|---|---|---|---|
| Date | | | |
| Age, and how used to computers | | | |
| Task 1: create an account and make a hero (minutes, done?) | | | |
| Task 2: which weapon does the hero carry, and what does it do? | | | |
| Task 3: who is in first place in the hall of heroes? | | | |
| What was hard? | | | |
| What did you expect but not find? | | | |
| What would you change first? | | | |

**What I changed after the tests:**
