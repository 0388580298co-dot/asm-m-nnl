import { api, session, ApiError } from './api.js';
import { esc, $, $$, toast, md, courseCard, thumb, skeletonGrid, pager, empty, money, stars, LEVEL, ROLE, initials, debounce, showErr, setBusy, dateFmt } from './ui.js';
import { mountChat } from './chat.js';
import * as P from './pages.js';

const app = $('#app');
const ctx = { go: p => { location.hash = '#' + p; }, renderNav };

// ------------------------------------------------------------------ router
const routes = [
  [/^\/$/, home],
  [/^\/login$/, login],
  [/^\/register$/, register],
  [/^\/course\/(\d+)$/, course],
  [/^\/learn\/(\d+)$/, learn, { auth: true }],
  [/^\/dashboard$/, P.dashboard, { auth: true }],
  [/^\/ai(?:\/(\d+))?$/, P.aiPage, { auth: true }],
  [/^\/studio$/, P.studio, { auth: true, roles: ['Admin', 'Mentor'] }],
  [/^\/studio\/course\/(\d+)$/, P.studioCourse, { auth: true, roles: ['Admin', 'Mentor', 'Moderator'] }],
  [/^\/admin$/, P.admin, { auth: true, roles: ['Admin', 'Moderator'] }],
  [/^\/profile$/, P.profile, { auth: true }]
];

async function route() {
  const path = (location.hash.replace(/^#/, '') || '/').split('?')[0];
  renderNav();
  for (const [re, fn, opt] of routes) {
    const m = path.match(re);
    if (!m) continue;
    if (opt?.auth && !session.isAuth) { sessionStorage.setItem('next', location.hash); return ctx.go('/login'); }
    if (opt?.roles && !session.hasRole(...opt.roles)) return mount(denied());
    const view = mount('<div class="container">' + skeletonGrid(3) + '</div>');
    window.scrollTo(0, 0);
    try { await fn(view, m.slice(1), ctx); } catch (e) { fail(view, e); }
    return;
  }
  mount(`<div class="container denied"><div class="big">🧭</div><h2>Không tìm thấy trang</h2><a class="btn primary" href="#/">Về trang chủ</a></div>`);
}
function mount(html) { const v = document.createElement('div'); v.innerHTML = html; app.replaceChildren(v); return v; }
const denied = () => `<div class="container denied"><div class="big">🔒</div><h2>Access Denied</h2><p class="muted">Bạn không có quyền truy cập nội dung này.</p><a class="btn primary" href="#/dashboard">Về bảng điều khiển</a></div>`;
function fail(view, e) {
  if (e instanceof ApiError && e.status === 401) { sessionStorage.setItem('next', location.hash); return ctx.go('/login'); }
  if (e instanceof ApiError && e.status === 403) { view.innerHTML = e.message && !/quyền thực hiện/.test(e.message) ? `<div class="container denied"><div class="big">🔒</div><h2>Access Denied</h2><p class="muted">${esc(e.message)}</p><a class="btn primary" href="#/dashboard">Về bảng điều khiển</a></div>` : denied(); return; }
  if (e instanceof ApiError && e.status === 404) { view.innerHTML = `<div class="container denied"><div class="big">🔎</div><h2>Không tìm thấy</h2><p class="muted">${esc(e.message)}</p><a class="btn primary" href="#/">Về trang chủ</a></div>`; return; }
  console.error(e);
  view.innerHTML = `<div class="container denied"><div class="big">⚠️</div><h2>Đã có lỗi</h2><p class="muted">${esc(e.message || 'Không rõ nguyên nhân')}</p><button class="btn primary" id="rl">Thử lại</button></div>`;
  $('#rl', view).onclick = () => location.reload();
}

// ------------------------------------------------------------------ navbar
function renderNav() {
  const u = session.user, h = location.hash || '#/';
  const link = (href, label, show = true) => show ? `<a href="${href}" class="${h === href || (href !== '#/' && h.startsWith(href)) ? 'active' : ''}">${label}</a>` : '';
  $('#nav').innerHTML = `
    <a class="logo" href="#/"><i>AI</i> Study Hub</a>
    <nav class="nav-links" id="links">
      ${link('#/', 'Khóa học')}${link('#/dashboard', 'Bảng điều khiển', !!u)}${link('#/ai', '✨ Trợ lý AI', !!u)}
      ${link('#/studio', 'Studio', session.hasRole('Admin', 'Mentor'))}${link('#/admin', 'Quản trị', session.hasRole('Admin', 'Moderator'))}
    </nav>
    <span class="grow"></span>
    <button class="icon-btn" id="theme" title="Đổi giao diện sáng/tối" aria-label="Đổi giao diện">${document.documentElement.dataset.theme === 'dark' ? '☀️' : '🌙'}</button>
    ${u ? `<button class="avatar" id="avatar" aria-label="Tài khoản">${u.avatarUrl && /^https?:/.test(u.avatarUrl) ? `<img src="${esc(u.avatarUrl)}" alt="" referrerpolicy="no-referrer">` : esc(initials(u.fullName))}</button>`
      : `<a class="btn sm" href="#/login">Đăng nhập</a><a class="btn sm primary" href="#/register">Đăng ký</a>`}
    <button class="icon-btn burger" id="burger" aria-label="Menu">☰</button>`;
  $('#theme').onclick = () => { const t = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark'; document.documentElement.dataset.theme = t; try { localStorage.setItem('theme', t); } catch { } renderNav(); };
  $('#burger').onclick = () => $('#links').classList.toggle('open');
  $$('#links a').forEach(a => a.addEventListener('click', () => $('#links').classList.remove('open')));
  const av = $('#avatar');
  if (av) av.onclick = e => {
    e.stopPropagation(); if ($('.menu')) return $('.menu').remove();
    const m = document.createElement('div'); m.className = 'menu';
    m.innerHTML = `<div class="who"><b>${esc(u.fullName)}</b><div class="muted small">${esc(u.email)}</div><span class="badge pri" style="margin-top:6px">${esc(ROLE[u.roles[0]] || u.roles[0])}</span></div>
      <a href="#/profile">👤 Hồ sơ cá nhân</a><a href="#/ai">✨ Trợ lý AI</a><button id="logout">🚪 Đăng xuất</button>`;
    document.body.append(m);
    $('#logout', m).onclick = async () => { m.remove(); await api.logout(); toast('Đã đăng xuất', 'ok'); renderNav(); ctx.go('/'); };
    setTimeout(() => document.addEventListener('click', () => m.remove(), { once: true }));
  };
}

// ------------------------------------------------------------------ home / catalog
const hs = { keyword: '', categoryId: '', level: '', sort: 'newest', page: 1 };
async function home(root) {
  const cats = await api.get('/api/categories');
  root.innerHTML = `<div class="container">
    <section class="hero"><span class="badge" style="background:rgba(255,255,255,.2);color:#fff">✨ AI Study Hub 2026</span>
      <h1 class="mt">Học thông minh hơn cùng gia sư AI</h1>
      <p>Khóa học chất lượng từ mentor thực chiến, kèm trợ lý AI giải thích, tóm tắt và ra quiz ngay trong từng bài học.</p>
      <form class="search" id="sf"><input id="kw" placeholder="Tìm khóa học: AI, .NET, Vue…" value="${esc(hs.keyword)}" aria-label="Từ khóa"><button class="btn primary" type="submit">Tìm kiếm</button></form>
    </section>
    <div class="row between mt2 mb"><div class="chips" id="cats"><button class="chip" data-c="">Tất cả</button>${cats.map(c => `<button class="chip" data-c="${c.id}">${esc(c.name)}</button>`).join('')}</div>
      <div class="row"><select class="input" id="lv" style="width:auto" aria-label="Cấp độ"><option value="">Mọi cấp độ</option>${Object.entries(LEVEL).map(([k, v]) => `<option value="${k}">${v}</option>`).join('')}</select>
      <select class="input" id="so" style="width:auto" aria-label="Sắp xếp"><option value="newest">Mới nhất</option><option value="rating">Đánh giá cao</option><option value="popular">Phổ biến</option></select></div></div>
    <div id="res">${skeletonGrid()}</div></div>`;
  $('#lv', root).value = hs.level; $('#so', root).value = hs.sort;
  const markCats = () => $$('#cats .chip', root).forEach(c => c.classList.toggle('active', c.dataset.c === String(hs.categoryId)));
  async function load() {
    markCats();
    const q = new URLSearchParams({ page: hs.page, pageSize: 9, sort: hs.sort });
    if (hs.keyword) q.set('keyword', hs.keyword); if (hs.categoryId) q.set('categoryId', hs.categoryId); if (hs.level) q.set('level', hs.level);
    const res = $('#res', root);
    try {
      const d = await api.get('/api/courses?' + q);
      res.innerHTML = d.items.length ? `<p class="muted small">${d.totalItems} khóa học</p><div class="grid cols-3">${d.items.map(courseCard).join('')}</div>${pager(d)}` : empty('🔍', 'Không tìm thấy khóa học phù hợp.');
      $$('[data-page]', res).forEach(b => b.onclick = () => { hs.page = +b.dataset.page; load(); window.scrollTo({ top: 380, behavior: 'smooth' }); });
    } catch (e) { res.innerHTML = empty('⚠️', e.message); }
  }
  $('#sf', root).onsubmit = e => { e.preventDefault(); hs.keyword = $('#kw', root).value.trim(); hs.page = 1; load(); };
  $('#kw', root).oninput = debounce(() => { hs.keyword = $('#kw', root).value.trim(); hs.page = 1; load(); });
  $('#cats', root).onclick = e => { const c = e.target.closest('[data-c]'); if (!c) return; hs.categoryId = c.dataset.c; hs.page = 1; load(); };
  $('#lv', root).onchange = e => { hs.level = e.target.value; hs.page = 1; load(); };
  $('#so', root).onchange = e => { hs.sort = e.target.value; hs.page = 1; load(); };
  load();
}

// ------------------------------------------------------------------ auth pages
const DEMOS = [['Admin', 'admin@studyhub.vn'], ['Moderator', 'moderator@studyhub.vn'], ['Mentor', 'mentor@studyhub.vn'], ['Học viên', 'student@studyhub.vn']];
function afterAuth() { const n = sessionStorage.getItem('next'); sessionStorage.removeItem('next'); renderNav(); ctx.go(n ? n.replace(/^#/, '') : '/dashboard'); }

async function login(root) {
  if (session.isAuth) return ctx.go('/dashboard');
  root.innerHTML = `<div class="auth-wrap"><form class="card auth-card" id="f" novalidate>
    <h1>Chào mừng trở lại 👋</h1><p class="muted">Đăng nhập để tiếp tục học tập.</p>
    <div class="field"><label for="em">Email</label><input class="input" id="em" type="email" autocomplete="username" required></div>
    <div class="field"><label for="pw">Mật khẩu</label><input class="input" id="pw" type="password" autocomplete="current-password" required></div>
    <div class="err hidden" id="err" role="alert"></div>
    <button class="btn primary" style="width:100%" type="submit">Đăng nhập</button>
    <p class="center small muted mt">Chưa có tài khoản? <a href="#/register">Đăng ký</a></p>
    <div class="small muted mt">Tài khoản demo (mật khẩu mặc định <code>Study@2026</code>):</div>
    <div class="demo">${DEMOS.map(([l, e]) => `<button type="button" class="chip" data-e="${e}">${l}</button>`).join('')}</div></form></div>`;
  $$('.demo .chip', root).forEach(b => b.onclick = () => { $('#em', root).value = b.dataset.e; $('#pw', root).value = 'Study@2026'; });
  $('#f', root).onsubmit = async e => {
    e.preventDefault(); const btn = $('button[type=submit]', root); const err = $('#err', root); err.classList.add('hidden');
    setBusy(btn, true);
    try { await api.login($('#em', root).value.trim(), $('#pw', root).value); toast('Đăng nhập thành công', 'ok'); afterAuth(); }
    catch (x) { showErr(err, x); setBusy(btn, false); }
  };
}

async function register(root) {
  if (session.isAuth) return ctx.go('/dashboard');
  root.innerHTML = `<div class="auth-wrap"><form class="card auth-card" id="f" novalidate>
    <h1>Tạo tài khoản 🚀</h1><p class="muted">Bắt đầu hành trình học tập cùng AI.</p>
    <div class="field"><label for="fn">Họ và tên</label><input class="input" id="fn" autocomplete="name" required></div>
    <div class="field"><label for="em">Email</label><input class="input" id="em" type="email" autocomplete="username" required></div>
    <div class="field"><label for="pw">Mật khẩu</label><input class="input" id="pw" type="password" autocomplete="new-password" required><span class="muted small">Tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và số.</span></div>
    <div class="field"><label for="lg">Mục tiêu học tập (tuỳ chọn)</label><input class="input" id="lg" maxlength="500"></div>
    <div class="err hidden" id="err" role="alert"></div>
    <button class="btn primary" style="width:100%" type="submit">Đăng ký</button>
    <p class="center small muted mt">Đã có tài khoản? <a href="#/login">Đăng nhập</a></p></form></div>`;
  $('#f', root).onsubmit = async e => {
    e.preventDefault(); const btn = $('button[type=submit]', root); const err = $('#err', root); err.classList.add('hidden');
    setBusy(btn, true);
    try { await api.register({ fullName: $('#fn', root).value, email: $('#em', root).value.trim(), password: $('#pw', root).value, learningGoal: $('#lg', root).value || null }); toast('Tạo tài khoản thành công!', 'ok'); afterAuth(); }
    catch (x) { showErr(err, x); setBusy(btn, false); }
  };
}

// ------------------------------------------------------------------ course detail
async function course(root, [id], c) {
  const [d, reviews] = await Promise.all([api.get('/api/courses/' + id), api.get(`/api/courses/${id}/reviews`).catch(() => [])]);
  const h = ((d.id) * 47) % 360;
  const firstTodo = d.lessons.find(l => !l.isCompleted) || d.lessons[0];
  const canLearn = d.isEnrolled || d.isOwner || session.hasRole('Admin', 'Moderator');
  const isStudent = session.hasRole('Student');
  let cta;
  if (!session.isAuth) cta = `<a class="btn primary" href="#/login">Đăng nhập để ghi danh</a>`;
  else if (canLearn && firstTodo) cta = `<a class="btn primary" href="#/learn/${firstTodo.id}">▶ ${d.isEnrolled && d.lessons.some(l => l.isCompleted) ? 'Tiếp tục học' : 'Vào học'}</a>`;
  else if (isStudent) cta = `<button class="btn primary" id="enroll">Ghi danh học ngay</button>`;
  else cta = '';
  const manage = (d.isOwner || session.hasRole('Admin', 'Moderator')) ? `<a class="btn" href="#/studio/course/${d.id}">⚙ Quản lý khóa học</a>` : '';

  root.innerHTML = `<div class="container">
    <div class="banner" style="background:linear-gradient(135deg,hsl(${h} 70% 48%),hsl(${(h + 50) % 360} 75% 38%))">
      <div class="row"><span class="badge" style="background:rgba(255,255,255,.2);color:#fff">${esc(d.category)}</span><span class="badge" style="background:rgba(255,255,255,.2);color:#fff">${LEVEL[d.level] || d.level}</span>${d.isPublished ? '' : '<span class="badge warn">Bản nháp</span>'}</div>
      <h1 class="mt">${esc(d.title)}</h1>
      <div class="row" style="opacity:.95"><span>👤 ${esc(d.mentorName)}</span><span>🎓 ${d.totalStudents} học viên</span><span>📚 ${d.totalLessons} bài</span><span>${stars(d.ratingAverage)} (${d.ratingCount})</span></div>
      <div class="row mt">${cta}${manage}<span style="font-size:1.4rem;font-weight:800;margin-left:auto">${money(d.price)}</span></div>
    </div>
    <div class="two-col mt2"><div>
      <div class="card mb"><h2>Giới thiệu</h2><div class="prose">${md(d.description || 'Chưa có mô tả.')}</div></div>
      <div class="card"><h2>⭐ Đánh giá</h2>
        ${d.isEnrolled ? `<form id="rf" class="mb"><div class="row"><select class="input" id="rs" style="width:auto">${[5, 4, 3, 2, 1].map(n => `<option value="${n}">${'★'.repeat(n)}</option>`).join('')}</select>
          <input class="input grow" id="rc" maxlength="1000" placeholder="Chia sẻ cảm nhận của bạn…"><button class="btn primary sm" type="submit">Gửi</button></div></form>` : ''}
        ${reviews.length ? reviews.map(r => `<div style="padding:12px 0;border-top:1px solid var(--border)"><div class="row between"><b>${esc(r.userName)}</b>${stars(r.stars)}</div><div class="muted small">${dateFmt(r.createdAt)}</div><p>${esc(r.comment || '')}</p></div>`).join('') : '<p class="muted">Chưa có đánh giá nào.</p>'}
      </div></div>
      <aside class="card"><h3>Nội dung khóa học</h3>${d.lessons.length ? d.lessons.map((l, i) => {
        const inner = `<span class="num ${l.isCompleted ? 'done' : ''}">${l.isCompleted ? '✓' : i + 1}</span><div class="grow"><div>${esc(l.title)}</div><div class="muted small">${l.durationMinutes} phút</div></div>${canLearn ? '' : '🔒'}`;
        return canLearn ? `<a class="lesson-item" href="#/learn/${l.id}">${inner}</a>` : `<div class="lesson-item">${inner}</div>`;
      }).join('') : '<p class="muted">Chưa có bài học.</p>'}</aside></div></div>`;

  $('#enroll', root)?.addEventListener('click', async e => {
    setBusy(e.target, true);
    try { await api.post(`/api/courses/${id}/enroll`); toast('Ghi danh thành công! Chúc bạn học tốt 🎉', 'ok'); course(root, [id], c); }
    catch (x) { toast(x.message, 'err'); setBusy(e.target, false); }
  });
  $('#rf', root)?.addEventListener('submit', async e => {
    e.preventDefault();
    try { await api.post(`/api/courses/${id}/reviews`, { stars: +$('#rs', root).value, comment: $('#rc', root).value || null }); toast('Cảm ơn đánh giá của bạn!', 'ok'); course(root, [id], c); }
    catch (x) { toast(x.message, 'err'); }
  });
}

// ------------------------------------------------------------------ learn
async function learn(root, [id]) {
  const l = await api.get('/api/lessons/' + id);
  const c = await api.get('/api/courses/' + l.courseId);
  const isStudent = session.hasRole('Student');
  root.innerHTML = `<div class="container" style="max-width:1500px"><div class="learn">
    <aside class="card"><a class="small" href="#/course/${c.id}">← ${esc(c.title)}</a>
      <div class="progress mt"><i style="width:${c.totalLessons ? Math.round(c.lessons.filter(x => x.isCompleted).length * 100 / c.totalLessons) : 0}%"></i></div>
      <p class="small muted mt">${c.lessons.filter(x => x.isCompleted).length}/${c.totalLessons} bài hoàn thành</p>
      ${c.lessons.map((x, i) => `<a class="lesson-item ${x.id === l.id ? 'current' : ''}" href="#/learn/${x.id}"><span class="num ${x.isCompleted ? 'done' : ''}">${x.isCompleted ? '✓' : i + 1}</span><span>${esc(x.title)}</span></a>`).join('')}</aside>
    <article class="card"><div class="row between"><span class="badge pri">Bài ${l.order} · ${l.durationMinutes} phút</span>${l.canEdit ? `<a class="btn sm" href="#/studio/course/${c.id}">✏️ Chỉnh sửa</a>` : ''}</div>
      <h1 class="mt">${esc(l.title)}</h1>
      ${l.videoUrl && /^https?:\/\//.test(l.videoUrl) ? `<p><a class="btn sm" href="${esc(l.videoUrl)}" target="_blank" rel="noopener noreferrer">▶ Xem video bài giảng</a></p>` : ''}
      <div class="prose">${md(l.content)}</div>
      <div class="row between mt2" style="border-top:1px solid var(--border);padding-top:18px">
        ${l.prevLessonId ? `<a class="btn" href="#/learn/${l.prevLessonId}">← Bài trước</a>` : '<span></span>'}
        ${isStudent ? `<button class="btn ${l.isCompleted ? '' : 'primary'}" id="done" ${l.isCompleted ? 'disabled' : ''}>${l.isCompleted ? '✓ Đã hoàn thành' : 'Đánh dấu hoàn thành'}</button>` : ''}
        ${l.nextLessonId ? `<a class="btn" href="#/learn/${l.nextLessonId}">Bài tiếp →</a>` : '<span></span>'}</div></article>
    <div class="ai-col" id="ai"></div></div></div>`;
  mountChat($('#ai', root), { lessonId: l.id, lessonTitle: l.title });
  $('#done', root)?.addEventListener('click', async e => {
    setBusy(e.target, true);
    try { await api.post(`/api/lessons/${id}/complete`); toast('Đã hoàn thành bài học 🎯', 'ok'); learn(root, [id]); }
    catch (x) { toast(x.message, 'err'); setBusy(e.target, false); }
  });
}

// ------------------------------------------------------------------ boot
session.onLost(() => { toast('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.', 'err'); renderNav(); ctx.go('/login'); });
window.addEventListener('hashchange', route);
(async () => { await api.boot(); route(); })();
