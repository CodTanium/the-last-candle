import { lookOf, time } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';

export default function Ladder() {
  const { data, error } = useLoad('/heroes/ladder');
  return (
    <>
      <h1>Hall of heroes</h1>
      {error && <p className="bad">{error.message}</p>}
      {data?.heroes.length === 0 && <p className="panel">The hall is still empty. Be the first.</p>}
      {data?.heroes.length > 0 && <div className="scroll"><table>
        <thead><tr><th>#</th><th>Hero</th><th>Class</th><th className="n">Level</th><th className="n">Farm level</th><th className="n">Played</th></tr></thead>
        <tbody>{data.heroes.map((h, i) => <tr key={h.name}><td>{i + 1}</td><td className="who"><img src={lookOf(h.look).picture} alt="" />{h.name}</td><td>{h.calling}</td><td className="n">{h.level}</td><td className="n">{h.farmLevel}</td><td className="n">{time(h.played)}</td></tr>)}</tbody>
      </table></div>}
    </>
  );
}
