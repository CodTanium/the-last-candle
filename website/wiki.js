// Search box (index in search.js, so it also works from the disk) and the filter buttons on list pages.
(() => {
  const root = document.documentElement.dataset.root, box = document.querySelector('.find input'), out = document.querySelector('.hits');
  let on = -1;
  const plain = s => s.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f’']/g, '');
  const close = () => { out.hidden = true; on = -1; };
  box.addEventListener('input', () => {
    const words = plain(box.value).split(/\s+/).filter(Boolean); out.textContent = ''; on = -1;
    if (!words.length) return close();
    const rank = e => { const n = plain(e[0]); return n.startsWith(words[0]) ? 0 : n.includes(words[0]) ? 1 : 2; };
    const found = window.WIKI.filter(e => { const t = plain(e[0] + ' ' + e[1]); return words.every(w => t.includes(w)); }).sort((a, b) => rank(a) - rank(b)).slice(0, 12);
    for (const [name, kind, link, img] of found) {
      const a = document.createElement('a'), i = document.createElement('img'), d = document.createElement('div'), s = document.createElement('small');
      a.href = root + link; i.src = root + img; i.alt = ''; d.textContent = name; s.textContent = kind; d.append(s); a.append(i, d); out.append(a);
    }
    if (!found.length) { const p = document.createElement('p'); p.textContent = 'Nothing found. Try one word, such as sword or husk.'; out.append(p); }
    out.hidden = false;
  });
  box.addEventListener('keydown', e => {
    const all = [...out.querySelectorAll('a')];
    if (e.key === 'Escape') close();
    else if (e.key === 'Enter' && all.length) location.href = all[Math.max(on, 0)].href;
    else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); on = (on + (e.key === 'ArrowDown' ? 1 : all.length - 1) + all.length) % all.length || 0; all.forEach((a, i) => a.classList.toggle('on', i === on)); all[on]?.scrollIntoView({ block: 'nearest' }); }
  });
  document.addEventListener('click', e => { if (!e.target.closest('.find')) close(); });
  document.addEventListener('keydown', e => { if (e.key === '/' && !/INPUT|TEXTAREA/.test(document.activeElement.tagName)) { e.preventDefault(); box.focus(); } });
  for (const bar of document.querySelectorAll('.filters')) bar.addEventListener('click', e => {
    const b = e.target.closest('button'); if (!b) return;
    bar.querySelectorAll('button').forEach(x => x.setAttribute('aria-pressed', x === b));
    document.querySelectorAll('[data-k]').forEach(s => s.hidden = b.dataset.f !== '*' && !s.dataset.k.split(' ').includes(b.dataset.f));
  });
})();
