// The engine of the study site: menu, pages, simulator, tools, quiz. The lessons stand in course.js.
const $ = (s, at = document) => at.querySelector(s), $$ = (s, at = document) => [...at.querySelectorAll(s)];
const esc = (t) => String(t).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
let mem = {}; try { mem = JSON.parse(localStorage.getItem('candle-course')) ?? {}; } catch { /* first visit */ }
mem.done ??= {};
const keep = () => { try { localStorage.setItem('candle-course', JSON.stringify(mem)); } catch { /* private window */ } };
const theme = () => { document.documentElement.dataset.theme = mem.theme ?? (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'); };
theme();

const code = (t, out) => `<pre${out ? ' class="out"' : ''} tabindex="0"><code>${esc(t.replace(/^\n+|\s+$/g, '')).replace(/(^|\s)((?:\/\/|#|--) .*)$/gm, out ? '$&' : '$1<span class="c">$2</span>')}</code></pre>`;
const table = (rows) => `<div class="tw"><table><thead><tr>${rows[0].map((c) => `<th scope="col">${c}</th>`).join('')}</tr></thead><tbody>${rows.slice(1).map((r) => `<tr>${r.map((c) => `<td>${c}</td>`).join('')}</tr>`).join('')}</tbody></table></div>`;
const codes = (list) => (list ?? []).map((c) => `<p class="cap">${c.cap}</p>${code(c.text, c.out)}`).join('');

// ---- the map of the system
const NODE = { file: [20, 20, 'server.txt', 'the address', 'game'], game: [20, 125, 'The game', 'Unity, C#', 'game'], web: [20, 270, 'Browser', 'React website', 'web'], door: [270, 198, 'nginx', 'the only door', 'door'], hub: [510, 125, 'Game server', 'Node, ws', 'hub'], api: [510, 270, 'API', 'Node, Express', 'api'], db: [740, 198, 'Database', 'PostgreSQL', 'db'] };
const EDGE = [['file', 'game'], ['game', 'door'], ['web', 'door'], ['door', 'hub'], ['door', 'api'], ['hub', 'db'], ['api', 'db']];
const mid = (k) => [NODE[k][0] + 75, NODE[k][1] + 33];
const map = () => `<div class="mapw"><svg class="map" viewBox="0 0 910 355" role="img" aria-label="Map: server.txt goes to the game. The game and the browser both talk to nginx. nginx passes on to the game server and to the API. Both use the database.">
${EDGE.map(([a, b]) => { const [x, y] = mid(a), [u, v] = mid(b); return `<line data-e="${a} ${b}" x1="${x}" y1="${y}" x2="${u}" y2="${v}"/>`; }).join('')}
${Object.entries(NODE).map(([k, [x, y, t, s, c]]) => `<g class="n" data-n="${k}"><rect x="${x}" y="${y}" width="150" height="66" rx="10" stroke="var(--${c})"/><text x="${x + 75}" y="${y + 29}">${t}</text><text class="s" x="${x + 75}" y="${y + 50}">${s}</text></g>`).join('')}
<circle class="dot" r="9"/></svg></div>`;
function light(from, to) {
  $$('.map .hot').forEach((e) => e.classList.remove('hot'));
  for (const k of [from, to]) $(`[data-n=${k}]`)?.classList.add('hot');
  const line = $$('.map line').find((l) => [`${from} ${to}`, `${to} ${from}`].includes(l.dataset.e)), dot = $('.map .dot');
  line?.classList.add('hot'); dot.classList.toggle('go', Boolean(line)); if (!line) return;
  const [a, b] = [mid(from), mid(to)], still = matchMedia('(prefers-reduced-motion: reduce)').matches, put = (t) => { dot.setAttribute('cx', a[0] + (b[0] - a[0]) * t); dot.setAttribute('cy', a[1] + (b[1] - a[1]) * t); };
  const run = light.run = (light.run ?? 0) + 1; if (still) return put(.5);
  const t0 = performance.now(), go = (now) => { if (run !== light.run) return; const t = Math.min(1, Math.max(0, (now - t0) / 650)); put(.3 + t * .25); if (t < 1) requestAnimationFrame(go); }; put(.3); requestAnimationFrame(go);
}
function simulator() {
  let trip = 0, at = 0;
  const draw = () => {
    const j = JOURNEYS[trip], s = j.steps[at]; light(s.from, s.to);
    $('#trips').innerHTML = JOURNEYS.map((x, i) => `<button class="btn ${i === trip ? '' : 'ghost'}" aria-pressed="${i === trip}" data-trip="${i}">${x.name}</button>`).join('');
    $('#stage').innerHTML = `<p class="who">Step ${at + 1} of ${j.steps.length}: ${NODE[s.from][2]}${s.to !== s.from ? ` &rarr; ${NODE[s.to][2]}` : ''}</p>${code(s.msg)}<p>${s.note}</p><p class="cap" style="margin:0">Code: <code>${s.file}</code></p>`;
    $('#back').disabled = at === 0; $('#next').disabled = at === j.steps.length - 1;
  };
  $('#trips').onclick = (e) => { const b = e.target.closest('[data-trip]'); if (b) { trip = +b.dataset.trip; at = 0; draw(); $(`[data-trip="${trip}"]`).focus(); } };
  $('#next').onclick = () => { at++; draw(); }; $('#back').onclick = () => { at--; draw(); }; draw();
}

// ---- tools
const TOOL = {
  address: ['<label for="t-file">Text in server.txt (empty = no file)</label><input id="t-file" value="https://the-last-candle-r3el.onrender.com"><label for="t-saved">Address the game saved last time (empty = never logged in)</label><input id="t-saved" value=""><div id="t-out" aria-live="polite"></div>', () => {
    const here = 'http://localhost:8090', go = () => {
      const f = $('#t-file').value.trim(), s = $('#t-saved').value.trim(), home = f && f.length < 200 ? f : here, use = s && s !== here ? s : home;
      const why = s && s !== here ? 'The saved address wins. server.txt is not used.' : f ? 'There is no saved address (or it is only this PC), so server.txt decides.' : 'No saved address and no file: the game asks this PC.';
      const full = use.includes('://') ? use : 'https://' + use; let u; try { u = new URL(full); } catch { /* shown below */ }
      const near = u && (u.hostname === 'localhost' || /^(127\.|10\.|192\.168\.|172\.(1[6-9]|2\d|3[01])\.)[\d.]+$/.test(u.hostname));
      const verdict = !u || !/^https?:$/.test(u.protocol) ? 'Refused: this is not an address.' : u.protocol === 'https:' || near ? `Allowed. Line for playing: ${u.protocol === 'https:' ? 'wss' : 'ws'}://${u.host}/ws` : 'Refused: a password may not travel over http on the internet.';
      $('#t-out').innerHTML = code(`the game asks : ${use}\nwhy           : ${why}\nSafe()        : ${verdict}`, true);
    }; $('#t-file').oninput = $('#t-saved').oninput = go; go();
  }],
  save: ['<label for="t-save">A small save. Change the 3954, then look what the server says.</label><textarea id="t-save" spellcheck="false"></textarea><div class="row"><button class="btn" id="t-fix">Make a new checksum</button><button class="btn ghost" id="t-reset">Start again</button></div><div id="t-out" aria-live="polite"></div>', () => {
    const fnv = (b) => { let h = 2166136261; for (let i = 0; i < b.length; i++) h = Math.imul(h ^ b.charCodeAt(i), 16777619); return (h >>> 0).toString(16).padStart(8, '0'); };
    const body = 'version=2\nlevel=7\nxp=183.5\nhealth=0.92\nmap=Village\nquest=way_down|3:1\npack=m|3954|10|0|0\npack=w|weapon|falchion:1::0:12,1.2,0\n', box = $('#t-save');
    const go = () => {
      const t = box.value, at = t.lastIndexOf('checksum='), have = at < 0 ? '(none)' : t.slice(at + 9).trim(), want = fnv(at < 0 ? t : t.slice(0, at)), ash = Number(/^pack=m\|(\d+)/m.exec(t)?.[1] ?? 0);
      $('#t-out').innerHTML = code(`checksum in the text : ${have}\nchecksum it must have: ${want}\nserver, readSave()   : ${have !== want ? 'BadSave: checksum. Nothing is written.' : 'The text is whole. It is read.'}${have === want ? `\nserver, strange()    : ${ash + 10 > 3964 + 20000 + 10000 ? `flag: "${ash + 10 - 3964} ashes in 1 min". Saved, and an admin sees it.` : 'nothing strange'}` : ''}`, true);
    };
    const reset = () => { box.value = body + 'checksum=' + fnv(body) + '\n'; go(); };
    box.oninput = go; $('#t-reset').onclick = reset; $('#t-fix').onclick = () => { const at = box.value.lastIndexOf('checksum='), b = at < 0 ? box.value.replace(/\n?$/, '\n') : box.value.slice(0, at); box.value = b + 'checksum=' + fnv(b) + '\n'; go(); }; reset();
  }],
};

// ---- quiz: the right answer stands first in course.js, here the order is mixed
const mix = (a) => { a = [...a]; for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; };
function quiz(box, list, end) {
  let right = 0, answered = 0;
  box.innerHTML = list.map(([q, ...rest], i) => { const why = rest.pop(); return `<div class="q" data-why="${esc(why).replace(/"/g, '&quot;')}"><p>${i + 1}. ${q}</p>${mix(rest.map((t, n) => [t, n === 0])).map(([t, ok]) => `<button data-ok="${ok ? 1 : ''}">${t}</button>`).join('')}<p class="why" aria-live="polite"></p></div>`; }).join('');
  box.onclick = (e) => {
    const b = e.target.closest('.q button'); if (!b || b.disabled) return; const q = b.closest('.q');
    $$('button', q).forEach((x) => { x.disabled = true; if (x.dataset.ok) x.classList.add('good'); }); if (b.dataset.ok) right++; else b.classList.add('bad');
    $('.why', q).innerHTML = `<b>${b.dataset.ok ? 'Right.' : 'Not this one.'}</b> ${q.dataset.why}`; if (++answered === list.length) end(right, list.length);
  };
}

// ---- pages
const PAGES = [{ id: 'start', t: 'Start here' }, { id: 'map', t: 'The live map' }, ...LESSONS.map((l, i) => ({ ...l, n: i + 1 })), { id: 'project', t: 'Your project' }, { id: 'exam', t: 'Exam' }, { id: 'words', t: 'Word list' }];
const steps = LESSONS.map((l) => l.id);
function menu(id) {
  const n = steps.filter((s) => mem.done[s]).length;
  $('nav').innerHTML = `<b class="t">How The Last Candle plays online</b><div class="bar"><span style="width:${n / steps.length * 100}%"></span></div><small>${n} of ${steps.length} lessons done</small><br><button class="btn ghost menu" aria-expanded="false">Lessons</button><div class="links"><hr>${PAGES.map((p) => `${p.id === 'project' ? '<hr>' : ''}<a href="#${p.id}" class="${p.id === id ? 'on' : ''} ${mem.done[p.id] ? 'done' : ''}" ${p.id === id ? 'aria-current="page"' : ''}><i>${mem.done[p.id] ? '✓' : p.n ?? ''}</i>${p.t}</a>`).join('')}<hr><button class="btn ghost" id="theme">Light / dark</button></div>`;
  $('#theme').onclick = () => { mem.theme = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark'; keep(); theme(); };
  $('.menu').onclick = (e) => { const o = $('nav').classList.toggle('open'); e.target.setAttribute('aria-expanded', o); };
}
const lesson = (p) => `<h1>${p.n}. ${p.t}</h1><p class="lead">${p.goal}</p>
<div class="key"><p>${p.def}</p><p>Remember: ${p.mem}</p></div>
<div class="box"><h3 style="margin-top:0">Level 1: the short answer</h3><ul class="short">${p.l1.map((x) => `<li>${x}</li>`).join('')}</ul></div>
<h2>Picture</h2>${p.pic}${p.art ? code(p.art, true) : ''}
<h2>One run, step by step</h2><ol class="walk">${p.walk.map((x) => `<li>${x}</li>`).join('')}</ol>
<h2>Code from the game</h2>${codes(p.code)}
${p.tool ? `<h2>Try it here</h2><div class="box">${TOOL[p.tool][0]}</div>` : ''}
${p.lab ? `<h2>Lab</h2>${p.lab.map(mission).join('')}` : ''}
<h2>Level 2: the depth</h2>${p.l2}
<h2>Traps</h2>${p.traps.map(([a, b]) => `<div class="trap"><p><b>Myth:</b> ${a}</p><p><b>Fixed:</b> ${b}</p></div>`).join('')}
<h2>Check question</h2><div class="box"><p>${p.check[0]}</p><details><summary>Show the answer</summary><p>${p.check[1]}</p></details></div>
<h2>Quiz</h2><div id="quiz"></div><div class="row"><button class="btn" id="done">${mem.done[p.id] ? 'Done. Mark as not done' : 'I can explain this: mark as done'}</button></div>`;
const mission = (m) => `<div class="mission"><h3>${m.t}</h3>${m.p ? `<p>${m.p}</p>` : ''}${m.cmd ? code(m.cmd) : ''}${m.out ? `<p class="cap">Real output</p>${code(m.out, true)}` : ''}<p class="v"><b>Verify:</b> ${m.v}</p></div>`;
const VIEW = {
  start: () => START.replace("<!--map-->", map()) + `<h2>The ten lessons</h2>${table([['', 'Lesson', 'After it you can'], ...LESSONS.map((l, i) => [i + 1, `<a href="#${l.id}">${l.t}</a>`, l.can])])}`,
  map: () => `<h1>The live map</h1><p class="lead">Pick a journey and press Next. You follow one message through the whole system.</p><div class="row" id="trips"></div><div class="box">${map()}</div><div class="box stage" id="stage" aria-live="polite"></div><div class="row"><button class="btn ghost" id="back">Back</button><button class="btn" id="next">Next</button></div>`,
  project: () => PROJECT.intro + PROJECT.missions.map(mission).join('') + PROJECT.end,
  exam: () => `<h1>Exam</h1><p class="lead">Fifteen questions, taken from all lessons. Twelve right answers is a pass. A new try gives new questions.</p>${mem.exam ? `<p>Best result so far: <b>${mem.exam} of 15</b>.</p>` : ''}<div id="quiz"></div><div id="result" aria-live="polite"></div>`,
  words: () => `<h1>Word list</h1><p class="lead">One line for each word. The lesson has the rest.</p><label for="find">Search</label><input id="find" type="search"><div id="list"></div>`,
};
const AFTER = {
  map: simulator,
  exam: () => quiz($('#quiz'), mix(LESSONS.flatMap((l) => l.quiz)).slice(0, 15), (r) => { mem.exam = Math.max(mem.exam ?? 0, r); if (r >= 12) mem.done.exam = true; keep(); menu('exam'); $('#result').innerHTML = `<div class="key"><p>${r} of 15. ${r >= 12 ? 'Passed.' : 'Not yet: read the lessons of the red answers again.'}</p></div><button class="btn" id="again">New questions</button>`; $('#again').onclick = show; }),
  words: () => { const go = () => { const f = $('#find').value.toLowerCase(), l = WORDS.filter((w) => w.join(' ').toLowerCase().includes(f)); $('#list').innerHTML = l.length ? table([['Word', 'What it is', 'Lesson'], ...l.map(([a, b, c]) => [`<b>${a}</b>`, b, `<a href="#${LESSONS[c - 1].id}">${c}</a>`])]) : '<p>No such word here.</p>'; }; $('#find').oninput = go; go(); },
};
function show() {
  const id = location.hash.slice(1), i = Math.max(0, PAGES.findIndex((p) => p.id === id)), p = PAGES[i], prev = PAGES[i - 1], next = PAGES[i + 1];
  light.run = (light.run ?? 0) + 1; menu(p.id); $('nav').classList.remove('open'); document.title = `${p.t} | The Last Candle online`;
  $('#main').innerHTML = (VIEW[p.id] ?? (() => lesson(p)))() + `<div class="foot">${prev ? `<a class="btn ghost" href="#${prev.id}">Back: ${prev.t}</a>` : '<span></span>'}${next ? `<a class="btn" href="#${next.id}">Next: ${next.t}</a>` : ''}</div>`;
  AFTER[p.id]?.(); if (p.tool) TOOL[p.tool][1]();
  if (p.quiz) { quiz($('#quiz'), p.quiz, () => {}); $('#done').onclick = (e) => { mem.done[p.id] = !mem.done[p.id]; keep(); menu(p.id); e.target.textContent = mem.done[p.id] ? 'Done. Mark as not done' : 'I can explain this: mark as done'; }; }
  scrollTo({ top: 0, behavior: 'instant' });
}
addEventListener('hashchange', () => { show(); $('#main').focus({ preventScroll: true }); }); show();
