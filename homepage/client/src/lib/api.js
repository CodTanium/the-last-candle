// The ONE function that talks to the server. The browser sends the cookie by itself (same address),
// we only add the CSRF text that GET /api/auth/me gave us (server: middleware/auth.js).
let csrf = '';

export async function api(path, { method = 'GET', body, signal, again } = {}) {
  if (method !== 'GET' && !csrf) await api('/auth/me'); // somebody types faster than the page loads
  const res = await fetch(`/api${path}`, {
    method,
    signal,
    headers: { ...(body !== undefined && { 'Content-Type': 'application/json' }), ...(method !== 'GET' && { 'X-CSRF-Token': csrf }) },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  if (res.status === 403 && !again && method !== 'GET') { // the text is old (new login in another tab): get a new one, try once more
    const old = csrf;
    await api('/auth/me');
    if (csrf !== old) return api(path, { method, body, signal, again: true });
  }
  const data = res.status === 204 ? null : await res.json().catch(() => ({}));
  if (data?.csrf) csrf = data.csrf;
  if (!res.ok) throw Object.assign(new Error(data?.error ?? 'The server does not answer.'), { status: res.status, fields: data?.fields ?? {} });
  return data;
}
