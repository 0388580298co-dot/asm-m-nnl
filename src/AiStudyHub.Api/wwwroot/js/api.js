// API client: access token chỉ nằm trong bộ nhớ; refresh token nằm trong cookie HttpOnly (JS không đọc được).
export class ApiError extends Error {
  constructor(status, message, errors) { super(message); this.status = status; this.errors = errors; }
}

const S = { token: null, exp: 0, user: null, refreshing: null, onLost: () => {} };
export const session = {
  get user() { return S.user; },
  get isAuth() { return !!S.user; },
  hasRole: (...r) => !!S.user && S.user.roles.some(x => r.includes(x)),
  can: p => !!S.user && S.user.permissions.includes(p),
  onLost(fn) { S.onLost = fn; },
  setUser(u) { S.user = u; }
};

function apply(d) {
  S.token = d.accessToken;
  S.exp = new Date(d.accessTokenExpiresAt).getTime();
  S.user = d.user;
}
function clear() { S.token = null; S.exp = 0; S.user = null; }

/** Làm mới token (single-flight: nhiều request cùng hết hạn chỉ gọi refresh 1 lần). */
export function refresh() {
  if (!S.refreshing) {
    S.refreshing = fetch('/api/auth/refresh-token', {
      method: 'POST', credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json' }, body: '{}'
    }).then(async r => {
      if (!r.ok) { clear(); return false; }
      apply(await r.json()); return true;
    }).catch(() => { clear(); return false; }).finally(() => { S.refreshing = null; });
  }
  return S.refreshing;
}

async function request(path, { method = 'GET', body, auth = true } = {}, retry = true) {
  // Chủ động refresh trước khi hết hạn để endpoint [AllowAnonymous] vẫn nhận được danh tính.
  if (auth && S.token && S.exp - Date.now() < 30000) await refresh();
  const headers = {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (auth && S.token) headers.Authorization = 'Bearer ' + S.token;

  let res;
  try {
    res = await fetch(path, { method, headers, credentials: 'same-origin', body: body === undefined ? undefined : JSON.stringify(body) });
  } catch {
    throw new ApiError(0, 'Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.');
  }

  if (res.status === 401 && auth && retry && S.user) {
    if (await refresh()) return request(path, { method, body, auth }, false);
    S.onLost();
  }
  if (res.status === 204) return null;
  let data = null;
  try { data = await res.json(); } catch { /* body rỗng */ }
  if (!res.ok) throw new ApiError(res.status, data?.message || `Lỗi ${res.status}`, data?.errors);
  return data;
}

export const api = {
  get: (p, o) => request(p, o),
  post: (p, body = {}, o) => request(p, { ...o, method: 'POST', body }),
  put: (p, body, o) => request(p, { ...o, method: 'PUT', body }),
  del: p => request(p, { method: 'DELETE' }),
  async login(email, password) { const d = await request('/api/auth/login', { method: 'POST', body: { email, password }, auth: false }); apply(d); return d.user; },
  async register(b) { const d = await request('/api/auth/register', { method: 'POST', body: b, auth: false }); apply(d); return d.user; },
  async logout() { try { await request('/api/auth/logout', { method: 'POST', body: {}, auth: false }); } finally { clear(); } },
  /** Auto re-login (JWT-05): dùng cookie refresh token khi mở lại trang. */
  async boot() { return refresh(); }
};
