// A custom hook: "load this address, tell me when it is there". Used by every page that shows data.
import { useCallback, useEffect, useState } from 'react';
import { api } from './api.js';

export function useLoad(path) {
  const [state, setState] = useState({ data: null, error: null });
  const [turn, setTurn] = useState(0);
  const again = useCallback(() => setTurn((t) => t + 1), []);
  useEffect(() => {
    const stop = new AbortController(); // another page is opened before the answer comes: forget the question
    api(path, { signal: stop.signal }).then((data) => setState({ data, error: null }), (error) => { if (error.name !== 'AbortError') setState({ data: null, error }); });
    return () => stop.abort();
  }, [path, turn]);
  return { ...state, again };
}
