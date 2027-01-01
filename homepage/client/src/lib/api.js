// The ONE function that talks to the server. The browser sends the cookie by itself (same address),
// we only add the CSRF text that GET /api/auth/me gave us (server: middleware/auth.js).
let csrf = '';

export async function api(path, { method = 'GET', body, signal, isRetry } = {}) {
  const isChange = method !== 'GET';
  if (isChange && !csrf) await api('/auth/me'); // somebody types faster than the page loads

  const headers = {};
  if (isChange) headers['X-CSRF-Token'] = csrf;
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const res = await fetch(`/api${path}`, { method, signal, headers, body: JSON.stringify(body) });

  // The CSRF text is old (new login in another tab): get a new one and try once more.
  if (res.status === 403 && isChange && !isRetry) {
    const old = csrf;
    await api('/auth/me');
    if (csrf !== old) return api(path, { method, body, signal, isRetry: true });
  }

  if (res.status === 204) return null; // 204 = done, nothing to say
  const data = await res.json().catch(() => ({}));
  if (data.csrf) csrf = data.csrf;
  if (!res.ok) {
    const error = new Error(data.error ?? 'The server does not answer.');
    error.status = res.status;
    error.fields = data.fields ?? {};
    throw error;
  }
  return data;
}
