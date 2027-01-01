// A custom hook: "load this address, tell me when it is there". Used by every page that shows data.
//   const { data, error, again } = useLoad('/heroes');
import { useEffect, useState } from 'react';
import { api } from './api.js';

export function useLoad(path) {
  const [data, setData] = useState(null);
  const [error, setError] = useState(null);
  const [turn, setTurn] = useState(0); // +1 = load again

  useEffect(() => {
    const stop = new AbortController();

    async function load() {
      try {
        const answer = await api(path, { signal: stop.signal });
        setData(answer);
        setError(null);
      } catch (err) {
        if (stop.signal.aborted) return;
        setData(null);
        setError(err);
      }
    }

    load();
    return () => stop.abort(); // another page is opened before the answer comes: forget the question
  }, [path, turn]);

  const again = () => setTurn((old) => old + 1);
  return { data, error, again };
}
