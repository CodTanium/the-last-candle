// The hall of heroes: the 50 best, open for everybody.
import { lookOf, time } from '../lib/game.js';
import { useLoad } from '../lib/useLoad.js';

export default function Ladder() {
  const { data, error } = useLoad('/heroes/ladder');
  const heroes = data?.heroes ?? [];

  return (
    <>
      <h1>Hall of heroes</h1>
      {error && <p className="bad">{error.message}</p>}
      {data && heroes.length === 0 && <p className="panel">The hall is still empty. Be the first.</p>}
      {heroes.length > 0 && (
        <div className="scroll">
          <table>
            <thead>
              <tr><th>#</th><th>Hero</th><th>Class</th><th className="n">Level</th><th className="n">Farm level</th><th className="n">Played</th></tr>
            </thead>
            <tbody>
              {heroes.map((hero, i) => (
                <tr key={hero.name}>
                  <td>{i + 1}</td>
                  <td className="who"><img src={lookOf(hero.look).picture} alt="" />{hero.name}</td>
                  <td>{hero.calling}</td>
                  <td className="n">{hero.level}</td>
                  <td className="n">{hero.farmLevel}</td>
                  <td className="n">{time(hero.played)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}
