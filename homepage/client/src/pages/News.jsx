// What was done before: every version of the game. The wiki builder writes website/data/news.json from CHANGELOG.md.
import { useEffect, useState } from 'react';

/** **bold** and `code` of the changelog. Text stays text: nothing here is put into the page as HTML. */
const rich = (t) => t.split(/(\*\*[^*]+\*\*|`[^`]+`)/).map((p, i) => (p.startsWith('**') ? <b key={i}>{p.slice(2, -2)}</b> : p.startsWith('`') ? <code key={i}>{p.slice(1, -1)}</code> : p));

export default function News() {
  const [news, setNews] = useState(null), [bad, setBad] = useState(false);
  useEffect(() => { fetch('/wiki/data/news.json').then((r) => (r.ok ? r.json() : Promise.reject())).then(setNews).catch(() => setBad(true)); }, []);
  return (
    <>
      <h1>What is new</h1>
      {bad && <p className="bad">The news cannot be read right now.</p>}
      {!news && !bad && <p className="soft">One moment...</p>}
      {news?.map((v, i) => (
        <details className="panel news" key={v.version} open={i === 0}>
          <summary><b>{v.version}</b> {v.title}<small>{v.date}</small></summary>
          {v.text.map((t, k) => <p key={k}>{rich(t)}</p>)}
          <ul>{v.points.map((t, k) => <li key={k}>{rich(t)}</li>)}</ul>
        </details>
      ))}
    </>
  );
}
