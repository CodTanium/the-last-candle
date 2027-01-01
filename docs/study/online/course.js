// The text of the course. app.js draws it. Every code piece is shortened from the real file named above it; every "Real output" was run on 2026-12-31.
const START = `<h1>How The Last Candle plays online</h1>
<p class="lead">A full stack course about your own game: a file with one line, a game in Unity, a server in Node, a website in React and a database in PostgreSQL. How do they find each other, and how do they talk?</p>
<div class="key"><p>Playing online means: the game asks one server who you are, keeps one line open to it, and the server writes everything down in one database that the website reads too.</p><p>Remember: address, login, line, save, database, website.</p></div>
<h2>The whole system in one drawing</h2><div class="box">${'<!--map-->'}</div>
<p>Two programs of the player stand on the left. One door stands in the middle. Behind it stand two programs and one database. The game and the website never talk to each other. They meet in the database.</p>
<h2>What you can do at the end</h2><ul>
<li>Draw this map from memory and say what goes over each line.</li>
<li>Explain why the login is HTTP and playing is a WebSocket.</li>
<li>Say what the server believes from the game, and what it never believes.</li>
<li>Find any part of it in the code within a minute.</li>
<li>Build your own small version: page, API, line and database.</li></ul>
<h2>How to study</h2><ol>
<li><b>One lesson in one sitting.</b> Read the key in the frame first, then open the rest.</li>
<li><b>Run the lab.</b> Compare your output with the output on the page.</li>
<li><b>Answer the check question aloud,</b> then open the answer.</li>
<li><b>Next day:</b> do the quiz of yesterday again before the new lesson.</li>
<li><b>Mark a lesson as done</b> only when you can explain it without the page.</li></ol>
<h2>Before the labs</h2><p>The labs use the copy of the server on your own PC, not the live one. Start Docker Desktop, open a terminal in the folder of the repo, then (the first time also: <code>npm ci</code> in homepage/server and <code>node setup.mjs</code> in homepage):</p>
<pre tabindex="0"><code>cd homepage
docker compose --env-file .env up -d web api game
cd ..\\docs\\study\\online\\lab</code></pre><p>Open <code>http://localhost:8090</code>. You should see the website of the game. Run the labs in the order 1 to 5: lab 2 makes a test account and lab 5 removes it.</p>`;

const LESSONS = [
{ id: 'address', t: 'server.txt: finding the server', can: 'say which address the game uses, and why',
  goal: 'The game is a program on your PC. The server is somewhere on the internet. One line of text connects them.',
  def: 'server.txt is a text file beside the .exe that holds one line: the address of the server the game must ask.',
  mem: 'saved address first, then server.txt, then this PC.',
  l1: ['The address is not written inside the game. It is in a file.', 'So the server can move, and nobody needs a new game.', 'After the first login the game remembers the address itself.'],
  pic: '<p>Think of a phone. <b>server.txt</b> is a note with a phone number on it. The <b>saved address</b> is the number in your contacts. Once it is in your contacts, you do not look at the note any more.</p>',
  art: `
TheLastCandle/
  TheLastCandle.exe          the game
  TheLastCandle_Data/        its pictures, sounds and code
  server.txt                 https://the-last-candle-r3el.onrender.com
`,
  walk: ['You open the online page. The game asks for <code>Online.Server</code>.', 'It looks in its own memory (Unity: <code>PlayerPrefs</code>, name <code>online_server</code>). Is there an address, and is it not just this PC? Then that is the one.', 'If not, it reads <code>server.txt</code>. One line, shorter than 200 signs.', 'No file? Then <code>http://localhost:8090</code>: the server on your own PC.', '<code>Safe()</code> looks at the address. Over the internet it must begin with <code>https://</code>.', 'You press log in. The address is saved for next time.'],
  code: [{ cap: 'src/game/Assets/Game/Runtime/Online.cs (shortened)', text: `
const string Here = "http://localhost:8090";

public static string Home { get {
    var f = Path.Combine(Application.dataPath, "..", "server.txt");
    if (!Application.isEditor && File.Exists(f)) {
        var t = File.ReadAllText(f).Trim();
        if (t.Length is > 0 and < 200) return t;      // the file decides
    }
    return Here;                                      // no file: this PC
} }

public static string Server { get {
    _server = PlayerPrefs.GetString("online_server", Home);   // the saved address wins
    if (_server == Here) _server = Home;                      // but "this PC" does not count
    return _server;
} }` }],
  tool: 'address',
  lab: [{ t: 'Lab 1: which address?', p: 'The same rule in 10 lines of Node. SAVED plays the part of the memory of the game. The second line is for Git Bash.', cmd: `node 1-address.mjs
SAVED=http://192.168.1.20:8090 node 1-address.mjs`, out: `server.txt says : https://the-last-candle-r3el.onrender.com
saved last time : (nothing)
the game asks   : https://the-last-candle-r3el.onrender.com
game line       : wss://the-last-candle-r3el.onrender.com/ws

server.txt says : https://the-last-candle-r3el.onrender.com
saved last time : http://192.168.1.20:8090
the game asks   : http://192.168.1.20:8090
game line       : ws://192.168.1.20:8090/ws`, v: 'the second run ignores server.txt.' }],
  l2: `<p>This idea has a name: <b>configuration outside the code</b>. The same program runs at home, in a test and on the internet. Only the setting differs. The server does it too, with environment variables: <code>PORT</code>, <code>DB_TYPE</code>, <code>SITE_URL</code>.</p><p>One address is enough for everything, because one door (nginx) stands in front. From the one line the game builds both:</p>${`<div class="tw"><table><thead><tr><th scope="col">For</th><th scope="col">Address</th></tr></thead><tbody><tr><td>Login</td><td><code>https://…/api/game/login</code></td></tr><tr><td>Playing</td><td><code>wss://…/ws</code></td></tr></tbody></table></div>`}<p><code>http</code> becomes <code>ws</code>, and <code>https</code> becomes <code>wss</code>. The s means the same in both: nobody on the way can read along.</p>`,
  traps: [['I changed server.txt, so the game now uses the new server.', 'Only if it never saved another address. The saved one wins. Write the new address in the Server field on the login page.'], ['server.txt holds a secret.', 'No. It is a public address, like the address of a shop. Secrets stay in .env on the server.'], ['It works in the Unity editor too.', 'No. In the editor the file is skipped on purpose, so tests use your own PC.']],
  check: ['A friend gets your zip, with server.txt in it, and starts the game for the first time. Which of the three steps decides the address, and why?', 'Step 2, server.txt. The memory of a new PC is empty, so step 1 gives nothing. The file is there, so step 3 is not needed.'],
  quiz: [['The game saved address A. server.txt says B. Which one is used?', 'A', 'B', 'localhost', 'The saved address comes first, unless it is only this PC.'], ['Why is the address in a file and not in the code?', 'The server can move without a new game', 'A file is faster to read', 'Unity cannot hold addresses', 'Configuration stays outside the code.'], ['Which address does Safe() refuse?', 'http://my-server.example', 'http://localhost:8090', 'https://my-server.example', 'On the internet the password must travel over https. At home http is allowed.']] },

{ id: 'http', t: 'HTTP: one question, one answer', can: 'read a request and its status code',
  goal: 'The login is the first thing the game sends over the internet. It uses the same language as every website.',
  def: 'HTTP is a protocol where the client sends one request and the server sends back one response with a status code.',
  mem: 'one question, one answer, then it is over.',
  l1: ['The game sends your name and password one time.', 'The answer is a token, or an error with a number.', 'HTTPS is the same language in a closed envelope.'],
  pic: '<p>HTTP is a letter. You write a question, you get one answer, and the case is closed. The server cannot write to you first.</p>',
  art: `
game                                        server
 |  POST /api/game/login                       |
 |  {"login":"LabRuna","password":"..."}   ->  |   request
 |                                             |
 |  <-  200 OK                                 |   response
 |      {"token":"yiz9FY...","name":"LabRuna"} |`,
  walk: ['The game makes JSON text from your name and password.', 'It sends <code>POST /api/game/login</code> to the address from lesson 1.', 'nginx sees <code>/api/</code> and passes it to the API, port 4100.', 'Express walks from top to bottom: health, limits, JSON reader, then the game routes.', 'Is it the right password? The API makes a token and answers 200.', 'Is it wrong? 401, with the text you see on the screen.', 'Does the host answer 502, 503 or 504? Then the server still sleeps. The game asks again every 3 seconds, up to 90 seconds.'],
  code: [{ cap: 'Online.cs: the game asks (shortened)', text: `
using var r = await http.PostAsync(new Uri(_base, "/api/game/login"), body);

if ((int)r.StatusCode is 502 or 503 or 504 && clock.Elapsed.TotalSeconds < Patience) {
    await Task.Delay(3000);        // the door is there, the server behind it not yet
    continue;
}` }, { cap: 'homepage/server/src/routes/game.js: the API answers', text: `
router.post('/login', loginLimit(), names, async (req, res) => {
  const user = await rightPassword(db, req.body);
  await db.users.seen(user.id);
  res.json({ token: await newGameToken(db, user.id), name: user.name });
});` }],
  lab: [{ t: 'Lab 2: log in like the game', cmd: 'node 2-login.mjs', out: `website, register : 201 Created
game, wrong word  : 401 { error: 'Wrong name or password.' }
game, right word  : 200 token of 43 signs: yiz9FY...`, v: 'you see 201, 401 and 200, and the token has 43 signs.' }],
  l2: `<p>The first digit of the status code tells who must act.</p><div class="tw"><table><thead><tr><th scope="col">Code</th><th scope="col">Means</th><th scope="col">In our system</th></tr></thead><tbody>
<tr><td>200, 201, 204</td><td>Good</td><td>Answer, made, nothing to say</td></tr><tr><td>400</td><td>I do not understand you</td><td>An empty chat line</td></tr><tr><td>401</td><td>Who are you?</td><td>Wrong password, no login</td></tr><tr><td>403</td><td>I know you, but no</td><td>Not an admin, wrong CSRF text</td></tr><tr><td>429</td><td>Too many tries</td><td>10 wrong logins in 15 minutes</td></tr><tr><td>500</td><td>My mistake</td><td>A bug in the server</td></tr><tr><td>502, 503, 504</td><td>The program behind the door is not there</td><td>The free server is waking up</td></tr></tbody></table></div>
<p>The game never follows a redirect. If the server says "go to that other address", the password would travel there too. So <code>AllowAutoRedirect = false</code>.</p>`,
  traps: [['401 and 403 are the same.', '401 = I do not know who you are. 403 = I know, and you may not.'], ['POST hides the password.', 'It only moves it from the address into the body. HTTPS is what hides it on the way.'], ['An error 503 means that the server is broken.', 'On a free host it often means: wait a minute. That is why the game tries again.']],
  check: ['Why does the game try again after a 503, but not after a 401?', '503 is about the server: it can be awake in a few seconds, and the same question then works. 401 is about you: the same wrong password stays wrong, and every try counts for the limit.'],
  quiz: [['Who may begin in HTTP?', 'Only the client', 'Only the server', 'Both', 'The server can only answer. That is why playing needs something else: lesson 4.'], ['You type a wrong password. Which code?', '401', '403', '503', '401 asks: who are you?'], ['What does the game do after a 503?', 'Ask again every 3 seconds, up to 90 seconds', 'Show "wrong password"', 'Ask another server', 'A sleeping server needs about a minute.']] },

{ id: 'auth', t: 'Who are you? Passwords, tokens, cookies', can: 'compare a token with a cookie session',
  goal: 'You type your password once. After that something else proves who you are.',
  def: 'Authentication is proving who you are; the server then gives you a random secret that proves it again next time.',
  mem: 'password once, then a ticket. The game gets a token, the website gets a cookie.',
  l1: ['The database never holds your password, only a slow hash of it.', 'The game gets a token: 43 random signs, good for 24 hours.', 'The browser gets a cookie with the id of a session.'],
  pic: '<p>A concert. At the entrance you show your passport: that is the <b>password</b>. You get a wristband: that is the <b>token</b>. Inside, everybody looks only at the wristband. The staff keep a list of wristbands, but in secret writing: that is the <b>hash</b>.</p>',
  walk: ['The API finds the account by its name.', 'It runs scrypt over the password you sent and the salt in the database. This is slow on purpose.', 'It compares the result with the stored hash. Same? Then it is you.', 'It makes 32 random bytes and writes them as 43 signs: the token.', 'The database gets only the SHA-256 of the token, with your user id and an end time.', 'The game keeps the token in memory and shows it to the game server (lesson 4).'],
  code: [{ cap: 'homepage/server/src/lib/token.js', text: `
export async function newGameToken(db, userId) {
  const token = randomBytes(32).toString('base64url');                        // 43 signs
  await db.tokens.create(hashToken(token), userId, new Date(Date.now() + DAY)); // only the hash is stored
  return token;
}` }, { cap: 'Real rows from lab 5', out: true, text: `
password_hash : scrypt$B7PDG2g5g6Nxwt8...
token_hash    : 529460656c98...` }],
  l2: `<div class="tw"><table><thead><tr><th scope="col"></th><th scope="col">The game</th><th scope="col">The website</th></tr></thead><tbody>
<tr><td>Ticket</td><td>Token in the memory of the game</td><td>Cookie <code>candle.sid</code></td></tr><tr><td>Who sends it</td><td>Our code, on purpose</td><td>The browser, by itself, every time</td></tr><tr><td>Good for</td><td>24 hours</td><td>7 days</td></tr><tr><td>Danger</td><td>Somebody steals it</td><td>Another website uses it: CSRF</td></tr><tr><td>Protection</td><td>https, only the hash is stored</td><td>https, httpOnly, sameSite, CSRF text</td></tr></tbody></table></div>
<h3>What is CSRF?</h3><p>The browser sends the cookie by itself, even when an evil website starts the request. So our page must also send a secret text in the header <code>X-CSRF-Token</code>. Another website cannot read that text. The game has no cookie, so it has no CSRF problem.</p>
<h3>Why two kinds of hash?</h3><p>People choose weak passwords, so guessing must be slow: scrypt. A token is 32 random bytes. Nobody can guess that, so the fast SHA-256 is fine.</p>
<h3>login_version</h3><p>Every account has a number. A new password or a ban raises it. Every session and every open game line with the old number then ends, at the latest after 30 seconds.</p>`,
  traps: [['We encrypt the passwords.', 'We hash them. Encrypted text can be opened again with a key. A hash cannot.'], ['A salt must be secret.', 'It stands beside the hash. It only makes sure that two equal passwords get different hashes.'], ['Authentication and authorization are the same.', 'Authentication: who are you? Authorization: what may you do?']],
  check: ['A thief copies the whole database. Can this thief log in as you?', 'Not with what stands there. The token table holds hashes, and the server wants the token itself. The password is a scrypt hash with a salt, so it must be guessed slowly. A weak password can still be found, so a leak always means: new passwords.'],
  quiz: [['What does the database keep of a game token?', 'Its SHA-256 hash', 'The token itself', 'Nothing', 'So a stolen table opens no door.'], ['Why does the game need no CSRF text?', 'It uses no cookies', 'It is written in C#', 'It uses https', 'CSRF abuses cookies that a browser sends by itself.'], ['Why is scrypt slow on purpose?', 'So guessing many passwords takes too long', 'Because of old computers', 'To save memory', 'One login does not notice it. A thief with a billion guesses does.']] },

{ id: 'line', t: 'WebSocket: the open line', can: 'explain the messages between game and server',
  goal: 'You walk, and your friend sees it at once. A letter for each step would be too slow. So the game calls the server and does not hang up.',
  def: 'A WebSocket is one connection that stays open, on which both sides may send messages at any time.',
  mem: 'HTTP is a letter, WebSocket is a phone call.',
  l1: ['One line for each player, at <code>/ws</code>.', 'Every message is JSON with a <code>t</code> that says what it is.', 'The first word must be hello, with the token.'],
  pic: '<p>You call, and say who you are: <b>hello</b>. The other side says <b>welcome</b>. From then on both may speak whenever they want. If you are silent about who you are, the other side hangs up after 10 seconds.</p>',
  art: `
game   -> server     what for                        server -> game
hello  { token }     who am I                        welcome { name, heroes }
create { name, .. }  a new hero                      welcome
play   { id }        I choose this hero              play { hero, save }  + talk
step   { x, y, z }   where I stand,   12 a second    steps { list }  the others, 12 a second
talk   { text }      chat                            talk { list, gone }
save   { text }      keep my hero                    saved     or   error { message }
leave  { }           back to the list of heroes      welcome
                     the server hangs up             bye { code }`,
  walk: ['The game opens <code>wss://…/ws</code>. It begins as HTTP and is then <b>upgraded</b> to a WebSocket.', 'It says <code>hello</code> with the token. The server looks up the hash of it.', 'The server says <code>welcome</code> with your heroes, from the database.', 'You choose one: <code>play</code>. The server sends the save text, and the game loads the map.', '12 times a second the game sends <code>step</code>: place, x, y, z, direction, life, weapon.', '12 times a second the server sends <code>steps</code>: everybody else in the same place, at most the 40 nearest.', 'The game draws the others and moves them smoothly.'],
  code: [{ cap: 'homepage/server/src/hub.js: every message goes through here (shortened)', text: `
ws.on('message', (data, binary) => {
  if (binary || (me.budget -= 1) < 0) return ws.close(4008, 'too fast');
  let m;
  try { m = JSON.parse(data); } catch { return ws.close(4002, 'not JSON'); }
  if (m.t === 'step') return step(me, m);                    // no database: at once
  const act = Object.hasOwn(acts, m.t) ? acts[m.t] : null;
  if (!act || (m.t !== 'hello' && !me.user)) return ws.close(4003, 'not now');
  me.work = me.work.then(() => act(me, m));                  // one after the other
});` }],
  lab: [{ t: 'Lab 3: speak on the line yourself', p: 'A program of 20 lines does what the game does. The time is counted from the start of the program.', cmd: 'node 3-line.mjs', out: `  442 ms  game   -> server  {"t":"hello","token":"l2zupv..."}
  557 ms  server -> game    {"t":"welcome","name":"LabRuna","heroes":[]}
  558 ms  game   -> server  {"t":"create","name":"Lab Isolde","calling":"Lancer","look":"2,1,0,3"}
  572 ms  server -> game    {"t":"welcome","name":"LabRuna","heroes":[{"id":"981d722b-...
  572 ms  game   -> server  {"t":"play","id":"981d722b-cf18-4f10-8a1a-9d6731b82682"}
  577 ms  server -> game    {"t":"play","hero":{"id":"981d722b-...
  577 ms  game   -> server  {"t":"step","place":"Village","weapon":"spear","x":1,"y":0,"z":2, ...}
  577 ms  game   -> server  {"t":"talk","text":"Hello from lab 3"}
  592 ms  server -> game    {"t":"talk","list":[{"Id":7,"Name":"Lab Isolde","Web":false,"Text":"Hello from lab 3"}],"gone":[]}
line closed, code 1000`, v: 'your chat line comes back from the server. Open the Chat page of the local website: it is there too.' }],
  l2: `<h3>Every goodbye has a number</h3><div class="tw"><table><thead><tr><th scope="col">Code</th><th scope="col">Why</th><th scope="col">What the game does</th></tr></thead><tbody>
<tr><td>1000</td><td>Normal end</td><td>Nothing</td></tr><tr><td>1012</td><td>The server restarts</td><td>Tries again by itself</td></tr><tr><td>4001</td><td>No login, or the login has ended</td><td>Back to the login page</td></tr><tr><td>4002</td><td>Not JSON</td><td>Never happens in the real game</td></tr><tr><td>4003</td><td>A message that does not fit now</td><td>Never happens in the real game</td></tr><tr><td>4008</td><td>Too many messages</td><td>Never happens in the real game</td></tr><tr><td>4010</td><td>This hero is now played in another place</td><td>Back to the first page</td></tr></tbody></table></div>
<h3>A real fault: the lost goodbye</h3><p>At home the number arrives. On the public server it did not: the host swallowed it, and the game only heard 20 seconds of silence. So it thought that the line was broken, and took the hero back from the second PC. The fix in 2.1.2: the server says the reason as a normal message first, <code>{"t":"bye","code":4010}</code>, and then hangs up. The lesson: test on the real host too.</p>
<h3>The bucket</h3><p>Each line has a bucket with 80 drops. Every message takes one. 40 new drops come each second. The game sends about 13 messages a second, so it never runs dry. A program that floods the server is out within seconds.</p>
<h3>Positions are never written down</h3><p>Where you stand is only in the memory of the game server. Twelve writes a second for each player would be useless work for the database.</p>
<h3>Is the line still alive?</h3><p>A cut cable says nothing. So the server sends a <code>ping</code> every 30 seconds. No <code>pong</code> before the next one? Then the line is dead and is closed.</p>`,
  traps: [['WebSocket is a different door.', 'It uses the same address and the same port. It begins as an HTTP request and is then upgraded.'], ['The players are connected to each other.', 'No. Everybody talks only to the server. The server passes it on.'], ['The game tells the server its name.', 'Only the place. Name, look and level come from the database. Otherwise anybody could walk around as you.']],
  check: ['Ten players stand in the village. How many step messages does the server receive each second, and how many steps messages does it send?', 'It receives 10 × 12 = 120. It sends 10 × 12 = 120 too, one to each player, but each holds a list of the 9 others. So the work grows with the square of the players: 9 × 120 = 1080 positions a second. That is why the list stops at the 40 nearest.'],
  quiz: [['Why is the login HTTP, but playing a WebSocket?', 'Login is one question; playing needs messages both ways all the time', 'WebSocket is not safe', 'Unity has no HTTP', 'Use the simple tool where one answer is enough.'], ['What must be the first message on the line?', 'hello with the token', 'step with the place', 'save', 'Before hello the server knows nobody. After 10 seconds it hangs up.'], ['Where does the server keep your position?', 'Only in its memory', 'In the table characters', 'In server.txt', 'It is old after 1/12 second. Nobody needs it later.']] },

{ id: 'save', t: 'The save: from text to tables', can: 'follow one save from the game to the rows',
  goal: 'Your hero is a text. The game writes it, the server reads it, and the website can show your sword.',
  def: 'A save is the whole state of a hero written as text (serialized), with a checksum at the end that shows if a sign has changed.',
  mem: 'text for the game, tables for the website.',
  l1: ['Every 60 seconds the game sends the save. Also when you save yourself or quit.', 'The server checks the text, then writes text and tables together.', 'If the line is gone, the save waits in the game and goes out later.'],
  pic: '<p>A moving box with a packing list. The <b>text</b> is the closed box: the game gets it back exactly as it was. The <b>tables</b> are the list on the outside: the website can read what is inside without opening it. The <b>checksum</b> is the seal.</p>',
  walk: ['The game collects everything: level, bag, quests, homes. It writes one line for each.', 'It counts a checksum over the text (FNV-1a) and puts it at the end.', 'It sends <code>{"t":"save","text":"…"}</code>.', '<code>readSave()</code>: is it too big, is the checksum right, is every number possible?', '<code>strange()</code>: compared with the last save, is this much gold in one minute possible? If not, the hero gets a flag and an admin sees it.', 'One transaction writes the text and all tables. All of it, or nothing.', 'The server says <code>saved</code>. Now the game may forget its copy.'],
  code: [{ cap: 'homepage/server/src/lib/save.js: the same sum as in C#', text: `
export function checksum(body) {
  let h = 2166136261;
  for (let i = 0; i < body.length; i++) h = Math.imul(h ^ body.charCodeAt(i), 16777619);
  return (h >>> 0).toString(16).padStart(8, '0');
}` }, { cap: 'homepage/server/src/hub.js: a save arrives (shortened)', text: `
const s = readSave(m.text);                              // a bad text stops here
const flag = strange(hero, s, seconds, items);           // possible, but is it likely?
await db.heroes.save(hero.id, s, m.text, flag, seconds); // text + tables, one transaction
say(l, { t: 'saved' });` }],
  tool: 'save',
  lab: [{ t: 'Lab 4: try to cheat', cmd: 'node 4-save.mjs', out: `checksum=f8d8f729

server reads: {
  level: 7,
  ashes: 3954,
  map: 'Village',
  items: [ 'weapon: falchion' ],
  quests: [ { questId: 'way_down', state: 3, progress: [Array] } ]
}

999999 ashes, old checksum -> BadSave: checksum
999999 ashes, new checksum -> 999999 is read! So a checksum finds BROKEN files, it does not stop cheaters. strange() does that part.`, v: 'the first try is refused, the second is read.' }],
  l2: `<h3>Three walls, three jobs</h3><div class="tw"><table><thead><tr><th scope="col">Wall</th><th scope="col">Asks</th><th scope="col">Then</th></tr></thead><tbody><tr><td>Checksum</td><td>Is the text whole?</td><td>Refused</td></tr><tr><td><code>readSave()</code></td><td>Is every value possible? Level 1 to 50, a known map, no place in the bag twice</td><td>Refused</td></tr><tr><td><code>strange()</code></td><td>Is the step since the last save likely?</td><td>Saved with a flag, an admin looks</td></tr></tbody></table></div>
<p>Why only a flag? The fights are counted on the PC of the player. So the server cannot prove a cheat, and an honest player must not lose a hero because of a wrong guess. A game with a server that counts every blow (an <b>authoritative server</b>) can be stricter, but it costs much more.</p>
<h3>Two saves never cross</h3><p>Each player has a queue. A save that arrives while the last one is being written waits its turn. And if you open the same hero on a second PC, the first PC is closed with 4010 and its last save is written first.</p>
<h3>When the line is gone</h3><p>You keep playing. The newest save waits in the game (<code>_late</code>). The game tries again after 2, 4, 6 … up to 30 seconds. When it is back, the waiting save goes out.</p>`,
  traps: [['The checksum stops cheaters.', 'The rule is in the game, so anybody can count it. It finds broken text. It is not a secret.'], ['Saving the text is enough.', 'For the game, yes. The website could then not ask: who has the highest level? For that you need columns.'], ['The save is stored in two places, so it is safe.', 'Text and tables are in the same database. Safe means a backup in another place: homepage/backup.mjs.']],
  check: ['The server stops in the middle of writing: the text is new, but the items are still old. Can that happen?', 'No. Text and tables are written in one transaction. If it does not reach the end, the database takes everything back, and the old save is still whole. The game got no "saved", so it still has its copy and sends it again.'],
  quiz: [['A sign in the save changed on the way. What finds it?', 'The checksum', 'strange()', 'The cookie', 'The sum over the text no longer fits.'], ['Why does the server write tables too, not only the text?', 'So the website can search and show the hero', 'The text is too long', 'Unity needs tables', 'A database can sort by a column, not by a line inside a text.'], ['The line breaks while you play. What happens to your save?', 'It waits in the game and is sent later', 'It is lost', 'It goes into server.txt', 'Only "saved" from the server lets the game forget its copy.']] },

{ id: 'data', t: 'The database: one memory for all', can: 'read the tables and their relations',
  goal: 'The game server and the website are two programs. They know the same heroes because they share one database.',
  def: 'A relational database keeps data in tables, and links rows of different tables with keys.',
  mem: 'one user, many heroes; one hero, many items.',
  l1: ['Each table is about one kind of thing: users, characters, items, chat.', 'A foreign key says which row it belongs to.', 'Delete the user, and everything of that user goes too.'],
  pic: '<p>A library with card boxes. On every hero card stands the number of its owner. On every item card stands the number of its hero. You never copy the owner onto the item. You follow the numbers.</p>',
  art: `
users ──1──n── characters ──1──n── character_items
  │                 ├───────1──n── character_quests
  │                 ├───────1──n── character_skills
  │                 └───────1──n── character_homes
  ├──1──n── game_tokens
  └──1──n── chat                     admin_log  (stands alone)`,
  walk: ['The game server wants to save the hero <code>981d…</code>.', '<code>BEGIN</code>: the transaction starts.', 'The row in <code>characters</code> gets the new level, the new text, and keeps the text before it in <code>save_before</code>.', 'The rows of the items, quests, skills and homes are replaced by the new ones.', '<code>COMMIT</code>: from this moment everybody sees the new hero.', 'A visitor opens the page of the hero. The API reads the same rows. The new sword is there.'],
  code: [{ cap: 'homepage/server/src/db/schema.sql (shortened)', text: `
create table if not exists characters (
  id       uuid primary key,
  user_id  uuid not null references users(id) on delete cascade,
  name     text not null,
  name_key text not null unique,        -- "Runa" and "runa" are the same name
  level    integer not null default 1,
  save     text not null default ''     -- the save of the game, word for word
);
create index if not exists characters_ladder on characters(level desc, xp desc);` }],
  lab: [{ t: 'Lab 5: look into the tables', p: 'Run it after lab 3, in Git Bash. It removes the test account at the end.', cmd: 'bash 5-tables.sh', out: `candle=> select u.name as account, c.name as hero, c.calling, c.level from users u join characters c on c.user_id = u.id where u.name = 'LabRuna'
 account |    hero    | calling | level
---------+------------+---------+-------
 LabRuna | Lab Isolde | Lancer  |     1

candle=> delete from users where name = 'LabRuna'
DELETE 1

candle=> select count(*) as heroes_left from characters where name = 'Lab Isolde'
 heroes_left
-------------
           0`, v: 'you deleted one user, and the hero is gone too. That is on delete cascade.' }],
  l2: `<h3>Four words you need</h3><div class="tw"><table><thead><tr><th scope="col">Word</th><th scope="col">Does</th><th scope="col">Here</th></tr></thead><tbody><tr><td>Primary key</td><td>Names one row</td><td><code>users.id</code></td></tr><tr><td>Foreign key</td><td>Points to a row in another table</td><td><code>characters.user_id</code></td></tr><tr><td>Index</td><td>Finds rows without reading all of them</td><td>The Hall of Heroes, sorted by level</td></tr><tr><td>Transaction</td><td>All or nothing</td><td>One save</td></tr></tbody></table></div>
<h3>SQL or MongoDB?</h3><p>The server can use both: <code>DB_TYPE</code> chooses. The rest of the code only calls <code>db.heroes.save()</code> and does not know what is behind it. That layer is <code>db/postgres.js</code> and <code>db/mongo.js</code>. The live server uses PostgreSQL.</p>
<h3>SQL injection</h3><p>The text of a player is never glued into a question. It is sent apart: <code>where name_key = $1</code>. So a hero with the name <code>'; drop table</code> is only a strange name.</p>`,
  traps: [['The game reads the database.', 'Never. Only the two programs on the server know its password. A game on the PC of a player can be opened and read.'], ['name must be unique, so I make the name the key.', 'Names can change, and keys must not. So there is an id, and beside it a name_key that is unique.'], ['More indexes are always better.', 'Every index must be updated at each write. Make one for a question you really ask.']],
  check: ['Why does character_items hold a character_id and not the name of the player?', 'The item belongs to the hero, and the hero knows its user. Written once, it can never be different in two places. You reach the player with a join.'],
  quiz: [['What links a hero to its account?', 'The foreign key user_id', 'The same name', 'The token', 'characters.user_id points to users.id.'], ['What does a transaction promise?', 'All of it or nothing', 'That it is fast', 'That it is secret', 'So a half save cannot exist.'], ['You delete a user. What happens to the heroes?', 'They are deleted too', 'They stay without an owner', 'The database refuses', 'on delete cascade.']] },

{ id: 'website', t: 'The website: React and Express', can: 'follow a click from the button to the table and back',
  goal: 'The website shows the same heroes, has the same accounts and hears the same chat. It never speaks to the game.',
  def: 'The website is a React program that runs in the browser and gets its data as JSON from an Express API.',
  mem: 'React draws, Express decides, the database remembers.',
  l1: ['nginx sends the finished React files to the browser.', 'React asks <code>/api/…</code> for data and draws it.', 'The API checks who asks, then reads or writes the database.'],
  pic: '<p>A restaurant. <b>React</b> is the table with the menu: nice to look at. <b>Express</b> is the waiter, who also says no. The <b>database</b> is the kitchen store. Guests never walk into the store.</p>',
  art: `
click                     browser                 server
  |                          |                       |
 Hall of Heroes  ->  React Router shows the page     |
                     api('/heroes')  ----- GET ----> Express -> middleware -> route -> database
                     useState(list)  <---- JSON ----           
                     React draws the rows            |`,
  walk: ['You make an account. React sends <code>POST /api/auth/register</code> with the CSRF text in the header.', 'The middleware runs first: limits, JSON, session, <code>findUser</code>, CSRF.', 'The route checks the fields, hashes the password and writes the row in <code>users</code>.', '201, and a cookie. You are logged in.', 'Now you start the game and use the same name and password. It is the same row in <code>users</code>.', 'You play and save. You load the page of your hero again: the new level is there.'],
  code: [{ cap: 'homepage/client/src/lib/api.js: the one function that talks to the server (shortened)', text: `
export async function api(path, { method = 'GET', body } = {}) {
  if (method !== 'GET' && !csrf) await api('/auth/me');      // first get the CSRF text
  const res = await fetch('/api' + path, { method, headers, body: JSON.stringify(body) });
  const data = res.status === 204 ? null : await res.json();
  if (!res.ok) throw Object.assign(new Error(data.error), { status: res.status });
  return data;
}` }, { cap: 'homepage/server/src/app.js: the order is the logic (shortened)', text: `
app.use('/api', apiLimit());                    // 1. not too often
app.use(express.json({ limit: '20kb' }));       // 2. text becomes req.body
app.use('/api/game', gameRoutes(db, names));    // 3. the game: no cookie, so before the session
app.use('/api', session({ ... }));              // 4. the website: cookie
app.use('/api', findUser(db));                  // 5. who is this?
app.use('/api/heroes', heroRoutes(db));
app.use(errorHandler);                          // 6. errors, always last` }],
  l2: `<h3>The chat: one table, two ways to listen</h3><div class="tw"><table><thead><tr><th scope="col"></th><th scope="col">Website</th><th scope="col">Game</th></tr></thead><tbody><tr><td>Speak</td><td><code>POST /api/chat</code></td><td><code>talk</code> on the line</td></tr><tr><td>Listen</td><td>The page asks every 3 seconds (<b>polling</b>)</td><td>The game server looks every second and sends new lines (<b>push</b>)</td></tr><tr><td>Rules</td><td colspan="2">The same file for both: <code>lib/talk.js</code>. At most 200 letters, five lines at once, then one every 4 seconds</td></tr></tbody></table></div>
<p>Two programs, one table. That is why a word from the website arrives in the game after about a second.</p>
<h3>Where do the names and pictures come from?</h3><p>The database holds only <code>falchion</code>. The full name and the picture stand in the wiki, in <code>/wiki/data/items.json</code>, which is made from the data of the game. Things that are the same for everybody do not belong in the row of each player.</p>
<h3>An offline hero moves in</h3><p>On the page for a new hero you can bring the save file of your offline hero. It goes through the same <code>readSave()</code> as a save from the game line. One rule, one place.</p>`,
  traps: [['React checks it, so the API does not have to.', 'Anybody can call the API without your page. React checks to be friendly, Express checks to be safe.'], ['The website asks the game who is playing.', 'They never talk to each other. They meet in the database.'], ['The order of app.use() is a matter of taste.', 'It is the logic. An error handler in the first place catches nothing.']],
  check: ['You write "hello" in the chat of the website. Which stations does it pass before a player sees it in the game?', 'React, nginx, API, table chat. Then the game server looks into the table (once a second), sends talk on the open line through nginx, and the game shows it.'],
  quiz: [['Where does the game meet the website?', 'In the database', 'In server.txt', 'In the browser', 'Two programs, one memory.'], ['Why must Express check again what React checked?', 'Anybody can call the API without the page', 'React is slow', 'Express cannot read JSON', 'Never trust the client.'], ['How does the chat page hear something new?', 'It asks every 3 seconds', 'The server calls it', 'By reloading the page', 'That is polling.']] },

{ id: 'deploy', t: 'Going online: Docker, nginx, Render', can: 'explain what runs where, at home and live',
  goal: 'It works on your PC. Now it must work for a friend in another town, while your PC is off.',
  def: 'Deployment is putting the built program on a computer that is always reachable, with its own settings and its own database.',
  mem: 'image = the recipe baked, container = the running cake, nginx = the only door.',
  l1: ['Docker packs the program with everything it needs.', 'nginx is the only door and looks at the path.', 'Render runs it, gives it https and an address.'],
  pic: '<p>nginx is a doorman in a big house with one door. He looks at the path on the envelope and sends it to the right room.</p>',
  art: `
https://the-last-candle-r3el.onrender.com
        |
     Render: https, certificate, wakes the container
        |
     nginx   /          -> files of the React website
             /wiki/     -> files of the wiki
             /api/...   -> API          port 4100 ─┐
             /ws        -> game server  port 4200 ─┴─> PostgreSQL`,
  walk: ['<code>node render.mjs --push</code> collects the needed files and pushes them to the private repo.', 'Render sees the push and builds the image with the Dockerfile.', 'It starts the container. <code>start.mjs</code> starts three programs: game server, API, nginx.', 'Render asks <code>/api/health</code>. The API asks the database. All good? 200.', 'Only now visitors go to the new container.', 'The old one gets SIGTERM: the game server says 1012 to the players and writes the last saves. Then nginx closes.', 'The games try again by themselves and are back.'],
  code: [{ cap: 'homepage/nginx/nginx.conf: the doorman (shortened)', text: `
location /api/ { proxy_pass http://api:4100; }
location = /ws {
  proxy_pass http://game:4200;
  proxy_set_header Upgrade $http_upgrade;        # without these two lines
  proxy_set_header Connection $connection_upgrade;  # no WebSocket gets through
  proxy_read_timeout 90s;
}
location / { try_files $uri /index.html; }       # React Router reads the address` }],
  lab: [{ t: 'Look at both worlds', p: 'The same question to your PC and to the live server. The live one can need a minute when it sleeps.', cmd: `curl http://localhost:8090/api/health
curl https://the-last-candle-r3el.onrender.com/api/health`, v: 'both answer {"ok":true,"database":"postgres"}.' }],
  l2: `<div class="tw"><table><thead><tr><th scope="col"></th><th scope="col">At home</th><th scope="col">Live (Render)</th></tr></thead><tbody><tr><td>Address</td><td><code>http://localhost:8090</code></td><td><code>https://…onrender.com</code></td></tr><tr><td>Containers</td><td>Four: web, api, game, postgres</td><td>One, with three programs in it</td></tr><tr><td>Database</td><td>A container with a volume</td><td>A database of Render</td></tr><tr><td>Settings</td><td><code>.env</code></td><td>The page Environment at Render</td></tr><tr><td>Sleeps</td><td>With your PC</td><td>After 15 minutes without a visitor</td></tr></tbody></table></div>
<h3>Why one container on Render?</h3><p>The free plan gives one web service. So nginx, the API and the game server share it. If one of them stops, <code>start.mjs</code> stops all three, and Render starts a fresh container.</p>
<h3>The free plan has an end</h3><p>The free database was made on 2026-12-31. It stops after 30 days and is deleted 14 days later. Before that: make a backup or take a paid plan.</p>
<h3>And with a thousand players?</h3><p>The game server keeps all positions in its memory. Two game servers would not see each other's players. You would need one server for each map, or a shared memory such as Redis. The API has no such problem: its sessions are in the database, so you can start more of them. Only the counters for wrong logins are in its memory.</p>`,
  traps: [['Docker makes the site public.', 'Docker only packs and runs it. The address, https and the open door come from the host.'], ['An image and a container are the same.', 'One image, many containers. The image never changes. A container lives and dies.'], ['Data in a container is safe.', 'A new container starts empty. That is why the database has a volume, or lives outside.']],
  check: ['A visitor opens /ws in a normal browser page. Why does the game server refuse?', 'A browser always sends an Origin header with a WebSocket, and the game never does. The game server refuses every line with an Origin (403). So no strange website can use the line in your name.'],
  quiz: [['Who decides if a request goes to the API or to the game server?', 'nginx, by the path', 'The database', 'server.txt', '/api/ goes to port 4100, /ws to port 4200.'], ['Why does the server get SIGTERM and some seconds?', 'To write the last saves first', 'To cool down', 'To send an e-mail', 'Without that a restart would cost the players their last minute.'], ['What is an image?', 'The packed program a container starts from', 'A picture of the website', 'A running program', 'Image: the recipe baked. Container: it runs.']] },

{ id: 'safe', t: 'Security: what do you believe?', can: 'say for each value who may decide it',
  goal: 'Everything on the PC of a player belongs to the player. They can change every byte that the game sends.',
  def: 'A trust boundary is the line in a system behind which nothing is believed until it has been checked.',
  mem: 'the client asks, the server decides.',
  l1: ['The game and the browser stand outside. nginx is the border.', 'Who you are and what belongs to you comes from the database.', 'Everything that comes in has a limit: size, speed, form.'],
  pic: '<p>An airport. It does not matter how honest you look: everybody goes through the same check. Behind the check people can move freely.</p>',
  walk: ['A changed game sends: <code>{"t":"play","id":"&lt;the hero of somebody else&gt;"}</code>.', 'The server knows from the token who you are. It does not ask the message.', 'It loads the hero and compares: is <code>userId</code> of the hero the same as yours?', 'No. The answer is "No such hero." It does not even tell you that the hero exists.'],
  code: [{ cap: 'homepage/server/src/hub.js: is it really yours?', text: `
const myHero = async (l, id) => {
  const h = typeof id === 'string' && id.length === 36 ? await db.heroes.byId(id) : null;
  return h?.userId === l.user.id ? h : refuse('No such hero.');
};` }],
  l2: `<div class="tw"><table><thead><tr><th scope="col">Value</th><th scope="col">Believed?</th><th scope="col">Why, or what checks it</th></tr></thead><tbody>
<tr><td>Who you are</td><td>No</td><td>The token is looked up, a ban is checked every 30 seconds</td></tr>
<tr><td>Name, look and level that others see</td><td>No</td><td>From the database</td></tr>
<tr><td>Which hero you play</td><td>No</td><td><code>myHero()</code></td></tr>
<tr><td>Position</td><td>Partly</td><td>Must be a number of a possible size. A jump is not noticed</td></tr>
<tr><td>Save</td><td>Partly</td><td><code>readSave()</code> refuses the impossible, <code>strange()</code> flags the unlikely</td></tr>
<tr><td>Chat text</td><td>No</td><td><code>cleanLine()</code>, 200 letters, not too often. React shows it as text, never as HTML</td></tr>
<tr><td>Your address (IP)</td><td>Only from our proxy</td><td>A header that the visitor writes is thrown away</td></tr></tbody></table></div>
<h3>What is honestly not solved</h3><p>Fights are counted on the PC of the player. A skilled cheater who stays below the limits of <code>strange()</code> is not found. For playing with friends that is a fair price. For a game with prizes it would not be.</p>
<h3>Limits</h3><div class="tw"><table><thead><tr><th scope="col">What</th><th scope="col">Limit</th></tr></thead><tbody><tr><td>Wrong logins from one address</td><td>10 in 15 minutes</td></tr><tr><td>Wrong logins for one name, from anywhere</td><td>60 in an hour</td></tr><tr><td>New accounts from one address</td><td>20 in an hour</td></tr><tr><td>Open lines</td><td>300, and 12 from one address</td></tr><tr><td>One message</td><td>500 000 bytes</td></tr></tbody></table></div>`,
  traps: [['Nobody can read my game, it is compiled.', 'It can be opened and changed. Never put a secret in it.'], ['HTTPS makes it safe.', 'It protects the way, not the ends. The player at the end can still lie.'], ['We check it in the game already.', 'That helps honest players. The other ones have changed the game.']],
  check: ['You add a shop: the game sends {"t":"buy","item":"axe","price":10}. What is wrong?', 'The price comes from the client. Somebody will send price 0. The game may only say which item it wants. The server looks up the price and the money, and does both changes in one transaction.'],
  quiz: [['Where does the name above your hero come from, for the others?', 'From the database', 'From the message of your game', 'From server.txt', 'Otherwise anybody could walk around with your name.'], ['Where may you store the password of the database?', 'In the settings of the server', 'In the game', 'In the React code', 'What goes to the player is not secret.'], ['What does HTTPS not do?', 'Stop a player from sending wrong numbers', 'Hide the password on the way', 'Show that the server is the real one', 'It protects the way, not the honesty of the ends.']] },

{ id: 'whole', t: 'All together: one evening online', can: 'tell the whole story and find a fault',
  goal: 'Nine parts. Now one story, from the double click to the page of the hero.',
  def: 'A full stack system is a chain of programs in which each one does one job and trusts only what it has checked itself.',
  mem: 'address, login, line, save, database, website.',
  l1: ['Read the address, log in over HTTPS, get a token.', 'Open the line, choose a hero, play and save.', 'The website shows it from the same database.'],
  pic: '<p>Tell it as a journey. Better: open <a href="#map">the live map</a> beside it and press Next while you talk.</p>',
  walk: ['Double click. The game reads <b>server.txt</b>.', 'You log in. <b>HTTPS</b>, <code>POST /api/game/login</code>. The server may still be asleep: the game waits.', 'The <b>API</b> checks the password with scrypt and gives a <b>token</b>.', 'The game opens the <b>WebSocket</b> and says hello with the token.', 'The <b>game server</b> sends your heroes. You choose one and get its save.', 'You walk. 12 steps a second go out, the steps of the others come in.', 'Every minute a <b>save</b>: checked, written as text and tables in one transaction.', 'A friend without the game opens the <b>website</b>. React asks the API, and the API reads the same rows.', 'The friend writes in the chat. The game server finds the line in the table and sends it to you.', 'You quit. The last save goes out, the line closes with 1000.'],
  code: [{ cap: 'Where to look in the repo', out: true, text: `
src/game/Assets/Game/Runtime/Online.cs    the game: address, login, line, saves
src/game/Assets/Game/Core/SaveGame.cs     the save text and its checksum
homepage/server/src/app.js                the API, the order of the middleware
homepage/server/src/game.js, hub.js       the game server and its messages
homepage/server/src/lib/                  passwords, tokens, saves, chat rules
homepage/server/src/db/                   tables, PostgreSQL, MongoDB
homepage/client/src/                      the React website
homepage/nginx/, docker-compose.yml       the door and the containers
homepage/render/                          the live server
homepage/server/test/                     the tests` }],
  l2: `<h3>Find the fault</h3><p>Begin at the player and walk along the chain. The first link that does not answer is the fault.</p><div class="tw"><table><thead><tr><th scope="col">You see</th><th scope="col">Look at</th><th scope="col">Lesson</th></tr></thead><tbody><tr><td>"The server does not answer"</td><td>The address on the login page. Open it in the browser</td><td><a href="#address">1</a></td></tr><tr><td>"The server is waking up"</td><td>Nothing. Wait a minute</td><td><a href="#http">2</a></td></tr><tr><td>"Too many tries"</td><td>Wait 15 minutes</td><td><a href="#safe">9</a></td></tr><tr><td>Login works, playing does not</td><td>The upgrade lines for <code>/ws</code> in nginx</td><td><a href="#deploy">8</a></td></tr><tr><td>"The server cannot read this save"</td><td>Game and server have different versions</td><td><a href="#save">5</a></td></tr><tr><td>The website shows an old level</td><td>Did the game say saved? Load the page again</td><td><a href="#website">7</a></td></tr></tbody></table></div>`,
  traps: [['The server runs the game.', 'The game runs on your PC. The server knows who you are, where everybody stands and what you own.'], ['If the website works, the game works.', 'They use different programs behind the door. Check /api/health and the game line.'], ['It is too big to understand.', 'It is six small ideas in a row. You have just learned each one.']],
  check: ['Say the whole chain in one breath, without looking.', 'server.txt gives the address. HTTPS carries the login. The token opens the WebSocket. Steps, chat and saves run over it. The game server checks and writes into the database. The website reads the same database through the API.'],
  quiz: [['Login works, but the line does not open. Where do you look first?', 'nginx: the upgrade for /ws', 'The table users', 'server.txt', 'The address and the password are fine, otherwise the login would fail.'], ['Which program writes your save into the database?', 'The game server', 'The game', 'React', 'The game has no access to the database.'], ['What do the game and the website share?', 'The accounts and the database', 'The cookie', 'The WebSocket', 'One account for both. The tickets are different.']] },
];

const PROJECT = { intro: `<h1>Your project: a mini candle</h1><p class="lead">You know it when you have built it. This is the same system in two small files: page, API, line and database. Run it, read it, then change it.</p>
<div class="key"><p>A full stack feature is one change that goes through every layer: message, check, table, API and page.</p><p>Remember: work from the data to the screen, and test each layer before the next.</p></div>
<div class="tw"><table><thead><tr><th scope="col">Part</th><th scope="col">Mini candle</th><th scope="col">The Last Candle</th></tr></thead><tbody><tr><td>Address</td><td><code>mini-server.txt</code></td><td><code>server.txt</code></td></tr><tr><td>Game</td><td><code>6-mini-game.mjs</code></td><td>Unity</td></tr><tr><td>API and page</td><td><code>node:http</code></td><td>Express, React</td></tr><tr><td>Line</td><td><code>ws</code></td><td><code>ws</code></td></tr><tr><td>Database</td><td><code>mini-db.json</code></td><td>PostgreSQL</td></tr></tbody></table></div><h2>Missions</h2>`,
  missions: [
  { t: 'Mission 1: run it', p: 'Two terminals in docs/study/online/lab. Open http://localhost:4300 beside them.', cmd: `node 6-mini-server.mjs      # terminal 1
node 6-mini-game.mjs 7      # terminal 2`, out: `1 address   http://localhost:4300
2 login     200 token AWF5CS...
3 server    {"t":"welcome","name":"runa"}
3 server    {"t":"saved"}
4 website   [{"name":"runa","level":7}]`, v: 'the page shows "runa, level 7" within 3 seconds, without a reload.' },
  { t: 'Mission 2: cheat', cmd: 'node 6-mini-game.mjs 99', out: `3 server    {"t":"error","message":"Level must be 1 to 50."}
4 website   [{"name":"runa","level":7}]`, v: 'the page still says 7. Find the line in the server that said no.' },
  { t: 'Mission 3: use the address file', p: 'Make mini-server.txt with a wrong port. Run the game and read the error. Then write the right address.', v: 'the first line of the output shows the address from your file.' },
  { t: 'Mission 4: add ashes', p: 'Let the save also hold ashes. Change the message, the check, the database and the page.', v: 'the page shows "runa, level 7, 120 ashes", and -5 ashes are refused.' },
  { t: 'Mission 5: add a chat', p: 'A message talk with a text. The server sends it to every open line. At most 200 letters.', v: 'two games are open, and both see the word.' },
  { t: 'Mission 6: a token must end', p: 'Our tokens live 24 hours, the tokens of the mini candle live forever. Store an end time and check it at hello.', v: 'with an end time of 5 seconds, a hello after 6 seconds closes with 4001.' },
  { t: 'Mission 7: move into the real code', p: 'Read hub.js from top to bottom. Find your missions 2, 5 and 6 in it.', v: 'you can point at refuse(), acts.talk and userOfToken().' }],
  end: `<h2>Ready for the big one?</h2><p>A good first feature for the real game: show on the website how many players are online now. The game server knows the number (<code>playing.size</code>), but the API does not. How do you bring it across? Think first: which place do both programs share?</p><details><summary>One good answer</summary><p>The database. The game server writes the number and the time every 30 seconds, and the API reads it. If the time is older than a minute, the page says that the game server is away.</p></details>` };

const WORDS = [['API', 'The addresses under /api/ where programs ask for data', 7], ['Authentication', 'Proving who you are', 3], ['Authorization', 'What you may do', 3], ['Checksum', 'A short number counted from a text; it shows if the text has changed', 5], ['Client', 'The side that asks: the game or the browser', 2], ['Container', 'A running program, packed with everything it needs', 8], ['Cookie', 'A small text that the browser sends back by itself', 3], ['CSRF', 'Another website that presses buttons in your name', 3], ['Deployment', 'Putting the program on a computer that others can reach', 8], ['Endpoint', 'One method with one path, such as POST /api/game/login', 2], ['Environment variable', 'A setting from outside the program', 1], ['Express', 'The program library for the API in Node', 7], ['Foreign key', 'A column that points to a row in another table', 6], ['Hash', 'A number from a text that nobody can turn back', 3], ['Health check', 'A small question that shows if the program lives', 8], ['HTTP / HTTPS', 'Question and answer; with s in a closed envelope', 2], ['Image (Docker)', 'The packed program that a container starts from', 8], ['Index', 'A sorted list that makes searching fast', 6], ['JSON', 'Data as text: {"t":"hello"}', 2], ['localhost', 'This PC itself', 1], ['Middleware', 'A station that every request passes', 7], ['nginx', 'The door: gives out files and passes requests on', 8], ['Ping / pong', 'Are you still there? Yes.', 4], ['PlayerPrefs', 'The small memory of a Unity game on your PC', 1], ['Polling', 'Asking again and again if there is something new', 7], ['Port', 'The number of a program on a computer', 8], ['Proxy', 'A program that takes a request and passes it on', 8], ['Push', 'The server sends without being asked', 7], ['Rate limit', 'How often you may knock', 9], ['React', 'Draws the page from data', 7], ['Salt', 'Random signs that make equal passwords look different', 3], ['scrypt', 'A slow hash for passwords', 3], ['Serialize', 'Writing the state of something as text', 5], ['Session', 'What the server remembers about a visitor', 3], ['Status code', 'The number of the answer: 200, 401, 503', 2], ['Token', 'A random text that proves who you are', 3], ['Transaction', 'All changes or none', 6], ['Trust boundary', 'Behind this line nothing is believed unchecked', 9], ['Upgrade', 'The step from HTTP to WebSocket', 4], ['WebSocket', 'An open line, both sides may speak', 4]];

const JOURNEYS = [
{ name: 'Log in and play', steps: [
  { from: 'file', to: 'game', msg: 'https://the-last-candle-r3el.onrender.com', note: 'The game reads one line: this is the server.', file: 'Online.cs, Home' },
  { from: 'game', to: 'door', msg: 'POST /api/game/login   {"login":"Runa","password":"..."}', note: 'Over HTTPS. The answer 502, 503 or 504 means: still asleep. The game waits.', file: 'Online.cs, LogIn' },
  { from: 'door', to: 'api', msg: '/api/...  ->  port 4100', note: 'nginx looks only at the path.', file: 'homepage/nginx/nginx.conf' },
  { from: 'api', to: 'db', msg: 'find the account, compare the scrypt hash, store SHA-256(token)', note: 'The password itself is never stored.', file: 'lib/password.js, lib/token.js' },
  { from: 'api', to: 'door', msg: '200   {"token":"yiz9FY...","name":"Runa"}', note: 'The answer goes back the same way.', file: 'routes/game.js' },
  { from: 'door', to: 'game', msg: '200   {"token":"yiz9FY...","name":"Runa"}', note: 'The game keeps the token in memory. HTTP is finished.', file: 'Online.cs, LogIn' },
  { from: 'game', to: 'door', msg: 'wss://.../ws   Upgrade: websocket', note: 'Now the phone call begins.', file: 'Online.cs, Open' },
  { from: 'door', to: 'hub', msg: '{"t":"hello","token":"yiz9FY..."}', note: 'nginx keeps the line open and passes every message on.', file: 'hub.js, acts.hello' },
  { from: 'hub', to: 'db', msg: 'whose is SHA-256(token)?   which heroes?', note: 'The API wrote it, the game server reads it. They share the database.', file: 'lib/token.js, userOfToken' },
  { from: 'hub', to: 'door', msg: '{"t":"welcome","name":"Runa","heroes":[...]}', note: 'You choose a hero. play goes out, and play comes back with the save.', file: 'hub.js, welcome' },
  { from: 'door', to: 'game', msg: '{"t":"play","hero":{...},"save":"version=2 ..."}', note: 'The game loads the map. You are in.', file: 'Online.cs, Hear' }] },
{ name: 'Walk together', steps: [
  { from: 'game', to: 'door', msg: '{"t":"step","place":"Village","weapon":"spear","x":1,"y":0,"z":2,"yaw":90,"life":1,"blows":0}', note: '12 times a second.', file: 'Online.cs, Update' },
  { from: 'door', to: 'hub', msg: 'the same message', note: 'The server checks that the numbers are possible and keeps them in memory. No database.', file: 'hub.js, step' },
  { from: 'hub', to: 'door', msg: '{"t":"steps","list":[{"Name":"Oswin","Level":9,"X":4,...}]}', note: 'Everybody else in the same place. Name and level come from the server.', file: 'hub.js, beat' },
  { from: 'door', to: 'game', msg: 'the same message', note: 'The game draws the others between two messages, so they walk smoothly.', file: 'Online.cs, Hear' }] },
{ name: 'Save the hero', steps: [
  { from: 'game', to: 'door', msg: '{"t":"save","text":"version=2\\nlevel=7\\n...checksum=f8d8f729"}', note: 'Every 60 seconds, and when you save or quit.', file: 'Online.cs, Store' },
  { from: 'door', to: 'hub', msg: 'readSave(text)   strange(before, now)', note: 'Is it whole? Is it possible? Is it likely?', file: 'lib/save.js' },
  { from: 'hub', to: 'db', msg: 'BEGIN ... characters, items, quests, skills, homes ... COMMIT', note: 'Text and tables together. All or nothing.', file: 'db/postgres.js' },
  { from: 'hub', to: 'door', msg: '{"t":"saved"}', note: 'Only now it is certain.', file: 'hub.js, acts.save' },
  { from: 'door', to: 'game', msg: '{"t":"saved"}', note: 'The game may forget its copy.', file: 'Online.cs, Hear' }] },
{ name: 'Look at the hero on the website', steps: [
  { from: 'web', to: 'door', msg: 'GET /', note: 'nginx gives the finished React files. No program is needed for that.', file: 'nginx.conf' },
  { from: 'web', to: 'door', msg: 'GET /api/heroes/...   Cookie: candle.sid=...', note: 'React wants the data. The browser adds the cookie by itself.', file: 'client/src/lib/api.js' },
  { from: 'door', to: 'api', msg: 'session  ->  findUser  ->  route', note: 'The middleware asks: who is this, and what may they see?', file: 'app.js' },
  { from: 'api', to: 'db', msg: 'select ... from characters, character_items ...', note: 'The rows that the game server wrote at the last save.', file: 'db/postgres.js' },
  { from: 'api', to: 'door', msg: '200   JSON', note: 'Only data, no HTML.', file: 'routes/heroes.js' },
  { from: 'door', to: 'web', msg: '200   JSON', note: 'React draws it. Names and pictures of the items come from the wiki.', file: 'client/src/pages/Hero.jsx' }] },
{ name: 'Chat: website to game', steps: [
  { from: 'web', to: 'door', msg: 'POST /api/chat   X-CSRF-Token: ...   {"text":"hello"}', note: 'With a cookie, so with a CSRF text.', file: 'client/src/pages/Chat.jsx' },
  { from: 'door', to: 'api', msg: 'cleanLine(), 200 letters, not too often', note: 'The same rules as for the game.', file: 'lib/talk.js' },
  { from: 'api', to: 'db', msg: 'insert into chat ...', note: 'place = web', file: 'routes/chat.js' },
  { from: 'db', to: 'hub', msg: 'the newest 40 lines', note: 'The game server looks once a second, while somebody plays.', file: 'hub.js, listen' },
  { from: 'hub', to: 'door', msg: '{"t":"talk","list":[{"Name":"...","Web":true,"Text":"hello"}],"gone":[]}', note: 'To every player.', file: 'hub.js, listen' },
  { from: 'door', to: 'game', msg: 'the same message', note: 'The word stands in the chat of the game.', file: 'Online.cs, Hear' }] },
];
