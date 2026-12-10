import { api, session } from './api.js';
import { esc, $, $$, toast, modal, confirmBox, courseCard, thumb, pager, empty, money, stars, LEVEL, ROLE, initials, debounce, showErr, setBusy, dateFmt, skeletonGrid } from './ui.js';
import { mountChat } from './chat.js';

const hello = () => { const h = new Date().getHours(); return h < 12 ? 'Chào buổi sáng' : h < 18 ? 'Chào buổi chiều' : 'Chào buổi tối'; };
const stat = (ic, v, l) => `<div class="card stat"><div class="ic">${ic}</div><b>${v}</b><span>${l}</span></div>`;

// ================================================================== DASHBOARD
export async function dashboard(root) {
  const u = session.user;
  const isStudent = session.hasRole('Student');
  const canAnalytics = session.can('Analytics.View');
  const [mine, analytics, top, ai] = await Promise.all([
    isStudent ? api.get('/api/enrollments/mine') : Promise.resolve([]),
    canAnalytics ? api.get('/api/analytics/overview') : Promise.resolve(null),
    api.get('/api/courses?sort=rating&pageSize=3'),
    api.get('/api/ai/status').catch(() => null)
  ]);
  const done = mine.reduce((s, c) => s + c.completedLessons, 0);
  const avg = mine.length ? Math.round(mine.reduce((s, c) => s + c.progressPercent, 0) / mine.length) : 0;

  root.innerHTML = `<div class="container">
    <div class="row between mb"><div><h1>${hello()}, ${esc(u.fullName.split(' ').slice(-1)[0])} 👋</h1>
      <p class="muted">${u.learningGoal ? '🎯 ' + esc(u.learningGoal) : 'Hãy đặt mục tiêu học tập trong hồ sơ của bạn.'}</p></div>
      <a class="btn primary" href="#/ai">✨ Hỏi gia sư AI</a></div>
    ${isStudent ? `<div class="grid cols-4 mb">${stat('📚', mine.length, 'Khóa học đang học')}${stat('✅', done, 'Bài đã hoàn thành')}${stat('📈', avg + '%', 'Tiến độ trung bình')}${stat('🤖', ai ? ai.tokensUsedToday.toLocaleString('vi-VN') : '–', 'Token AI hôm nay')}</div>
      <h2>Tiếp tục học</h2>
      ${mine.length ? `<div class="grid cols-3">${mine.map(c => `<a class="card course-card" href="#/${c.nextLessonId ? 'learn/' + c.nextLessonId : 'course/' + c.courseId}">${thumb({ id: c.courseId, title: c.title, thumbnail: c.thumbnail })}
        <div class="cc-body"><h3>${esc(c.title)}</h3><div class="muted small">👤 ${esc(c.mentorName)}</div><div class="progress"><i style="width:${c.progressPercent}%"></i></div>
        <div class="cc-meta"><span>${c.completedLessons}/${c.totalLessons} bài</span><b>${c.progressPercent}%</b></div></div></a>`).join('')}</div>`
        : empty('🎒', 'Bạn chưa ghi danh khóa học nào. Hãy khám phá bên dưới!')}` : ''}
    ${analytics ? `<h2 class="mt2">${analytics.scope === 'mine' ? 'Thống kê khóa học của bạn' : 'Thống kê hệ thống'}</h2><div id="an"></div>` : ''}
    <h2 class="mt2">Khóa học nổi bật</h2><div class="grid cols-3">${top.items.map(courseCard).join('')}</div></div>`;
  if (analytics) renderAnalytics($('#an', root), analytics);
}

export function renderAnalytics(el, a) {
  const max = Math.max(1, ...a.enrollmentsLast7Days.map(d => d.count));
  el.innerHTML = `<div class="grid cols-4 mb">
    ${stat('📘', `${a.publishedCourses}/${a.totalCourses}`, 'Khóa học (đã xuất bản/tổng)')}${stat('🧩', a.totalLessons, 'Bài học')}${stat('🎓', a.totalEnrollments, 'Lượt ghi danh')}
    ${a.totalUsers != null ? stat('👥', `${a.totalUsers}${a.bannedUsers ? ` <small class="muted">(${a.bannedUsers} bị khóa)</small>` : ''}`, 'Người dùng') : ''}</div>
    <div class="grid" style="grid-template-columns:repeat(auto-fit,minmax(320px,1fr))">
      <div class="card"><h3>Ghi danh 7 ngày qua</h3><div class="bars mt">${a.enrollmentsLast7Days.map(d => `<div><span>${d.count}</span><i style="height:${Math.round(d.count * 100 / max)}%"></i><span>${d.date.slice(5)}</span></div>`).join('')}</div></div>
      <div class="card"><h3>Top khóa học</h3>${a.topCourses.length ? a.topCourses.map((c, i) => `<div class="row between" style="padding:8px 0;border-bottom:1px solid var(--border)"><span><b>${i + 1}.</b> <a href="#/course/${c.id}">${esc(c.title)}</a></span><span class="muted small">🎓 ${c.students} · ⭐ ${c.rating.toFixed(1)}</span></div>`).join('') : '<p class="muted">Chưa có dữ liệu.</p>'}</div>
      ${a.ai ? `<div class="card"><h3>🤖 Sử dụng AI (30 ngày)</h3><div class="grid cols-4 mt" style="grid-template-columns:1fr 1fr">${stat('💬', a.ai.requests30Days, 'Yêu cầu')}${stat('⚠️', a.ai.failures30Days, 'Lỗi')}${stat('🔢', a.ai.tokens30Days.toLocaleString('vi-VN'), 'Token')}${stat('⏱', a.ai.avgLatencyMs + ' ms', 'Độ trễ TB')}</div></div>` : ''}
    </div>`;
}

// ================================================================== AI PAGE
export async function aiPage(root, [sid]) {
  root.innerHTML = `<div class="container"><div class="ai-layout">
    <aside class="card" style="display:flex;flex-direction:column;gap:12px;overflow:hidden">
      <button class="btn primary" id="new">＋ Cuộc trò chuyện mới</button>
      <div class="field" style="margin:0"><label>Ngữ cảnh bài học</label>
        <select class="input" id="cc"><option value="">Không dùng bài học (hỏi tự do)</option></select>
        <select class="input hidden" id="ll" style="margin-top:6px"></select></div>
      <div class="muted small" style="font-weight:700">LỊCH SỬ</div><div class="sessions" id="ss"></div></aside>
    <div id="chat" style="min-height:0"></div></div></div>`;
  let chat, activeId = sid ? +sid : null;

  async function sessions() {
    const list = await api.get('/api/ai/sessions').catch(() => []);
    $('#ss', root).innerHTML = list.length ? list.map(s => `<div class="sess ${s.id === activeId ? 'active' : ''}" data-id="${s.id}"><span title="${esc(s.title)}">💬 ${esc(s.title)}</span><button class="icon-btn" data-del="${s.id}" style="width:28px;height:28px;font-size:.8rem" title="Xóa">✕</button></div>`).join('') : '<p class="muted small">Chưa có cuộc trò chuyện.</p>';
  }
  chat = mountChat($('#chat', root), { sessionId: activeId, onSession: id => { activeId = id; sessions(); }, onNew: () => { activeId = null; sessions(); } });
  sessions();

  $('#ss', root).onclick = async e => {
    const del = e.target.closest('[data-del]');
    if (del) { if (!await confirmBox('Xóa cuộc trò chuyện này?', 'Xóa')) return; await api.del('/api/ai/sessions/' + del.dataset.del).catch(x => toast(x.message, 'err')); if (activeId === +del.dataset.del) { activeId = null; chat.reset(); } return sessions(); }
    const s = e.target.closest('[data-id]'); if (s) { activeId = +s.dataset.id; await chat.load(activeId); sessions(); }
  };
  $('#new', root).onclick = () => { activeId = null; chat.reset(); sessions(); };

  // chọn khóa học -> bài học làm ngữ cảnh
  const courses = session.hasRole('Student') ? (await api.get('/api/enrollments/mine').catch(() => [])).map(c => ({ id: c.courseId, title: c.title }))
    : session.hasRole('Mentor') ? (await api.get('/api/courses/mine').catch(() => ({ items: [] }))).items : (await api.get('/api/courses?pageSize=50').catch(() => ({ items: [] }))).items;
  $('#cc', root).innerHTML += courses.map(c => `<option value="${c.id}">${esc(c.title)}</option>`).join('');
  $('#cc', root).onchange = async e => {
    const ll = $('#ll', root);
    if (!e.target.value) { ll.classList.add('hidden'); chat.setLesson(null); return; }
    const d = await api.get('/api/courses/' + e.target.value).catch(() => null); if (!d) return;
    ll.innerHTML = d.lessons.map(l => `<option value="${l.id}">${esc(l.title)}</option>`).join(''); ll.classList.remove('hidden');
    const pick = () => { const o = ll.selectedOptions[0]; chat.setLesson(+ll.value, o?.textContent); toast('Đã chọn ngữ cảnh: ' + o?.textContent); };
    ll.onchange = pick; if (d.lessons.length) pick();
  };
}

// ================================================================== STUDIO (mentor/admin)
export async function studio(root, _, ctx) {
  const [cats, list] = await Promise.all([api.get('/api/categories'), api.get('/api/courses/mine?pageSize=50')]);
  root.innerHTML = `<div class="container"><div class="row between mb"><div><h1>🎬 Studio giảng viên</h1><p class="muted">Tạo và quản lý khóa học của bạn.</p></div><button class="btn primary" id="nc">＋ Tạo khóa học</button></div>
    <div class="card"><div class="table-wrap">${list.items.length ? `<table><thead><tr><th>Khóa học</th><th>Trạng thái</th><th>Học viên</th><th>Giá</th><th></th></tr></thead><tbody>
    ${list.items.map(c => `<tr><td><a href="#/course/${c.id}"><b>${esc(c.title)}</b></a><div class="muted small">${esc(c.category)} · ${LEVEL[c.level]}</div></td>
      <td>${c.isPublished ? '<span class="badge ok">Đã xuất bản</span>' : '<span class="badge warn">Bản nháp</span>'}</td><td>${c.totalStudents}</td><td>${money(c.price)}</td>
      <td class="row" style="justify-content:flex-end"><a class="btn sm" href="#/studio/course/${c.id}">Quản lý</a>
      ${session.can('Course.Publish') ? `<button class="btn sm" data-pub="${c.id}" data-on="${c.isPublished}">${c.isPublished ? 'Gỡ' : 'Xuất bản'}</button>` : ''}
      <button class="btn sm danger" data-del="${c.id}">Xóa</button></td></tr>`).join('')}</tbody></table>` : empty('🎬', 'Bạn chưa có khóa học nào.')}</div></div></div>`;

  $('#nc', root).onclick = () => courseForm(cats, null, () => studio(root, _, ctx));
  root.onclick = async e => {
    const pub = e.target.closest('[data-pub]'), del = e.target.closest('[data-del]');
    try {
      if (pub) { await api.post(`/api/courses/${pub.dataset.pub}/${pub.dataset.on === 'true' ? 'unpublish' : 'publish'}`); toast('Đã cập nhật trạng thái', 'ok'); studio(root, _, ctx); }
      if (del && await confirmBox('Xóa khóa học này? Hành động không thể hoàn tác.', 'Xóa')) { await api.del('/api/courses/' + del.dataset.del); toast('Đã xóa khóa học', 'ok'); studio(root, _, ctx); }
    } catch (x) { toast(x.message, 'err'); }
  };
}

function courseForm(cats, c, done) {
  modal(`<h2>${c ? 'Chỉnh sửa khóa học' : 'Tạo khóa học mới'}</h2><form id="cf" novalidate>
    <div class="field"><label>Tiêu đề *</label><input class="input" id="t" maxlength="200" required value="${esc(c?.title)}"></div>
    <div class="field"><label>Mô tả</label><textarea class="input" id="d" maxlength="4000">${esc(c?.description)}</textarea></div>
    <div class="form-grid"><div class="field"><label>Giá (VND) *</label><input class="input" id="p" type="number" min="1" step="1000" value="${c?.price ?? 199000}"></div>
    <div class="field"><label>Cấp độ *</label><select class="input" id="l">${Object.entries(LEVEL).map(([k, v]) => `<option value="${k}" ${c?.level === k ? 'selected' : ''}>${v}</option>`).join('')}</select></div>
    <div class="field"><label>Danh mục *</label><select class="input" id="g">${cats.map(x => `<option value="${x.id}" ${c?.categoryId === x.id ? 'selected' : ''}>${esc(x.name)}</option>`).join('')}</select></div>
    <div class="field"><label>Ảnh bìa (URL, tuỳ chọn)</label><input class="input" id="u" type="url" value="${esc(c?.thumbnailUrl)}" placeholder="https://…"></div></div>
    <div class="err hidden" id="err" role="alert"></div>
    <div class="row" style="justify-content:flex-end"><button type="button" class="btn" data-close>Hủy</button><button class="btn primary" type="submit">Lưu</button></div></form>`,
    (m, close) => $('#cf', m).onsubmit = async e => {
      e.preventDefault(); const b = $('button[type=submit]', m); setBusy(b, true);
      const body = { title: $('#t', m).value, description: $('#d', m).value || null, price: +$('#p', m).value, level: $('#l', m).value, categoryId: +$('#g', m).value, thumbnailUrl: $('#u', m).value || null };
      try { c ? await api.put('/api/courses/' + c.id, body) : await api.post('/api/courses', body); toast('Đã lưu khóa học', 'ok'); close(); done(); }
      catch (x) { showErr($('#err', m), x); setBusy(b, false); }
    });
}

export async function studioCourse(root, [id], ctx) {
  const [c, cats] = await Promise.all([api.get('/api/courses/' + id), api.get('/api/categories')]);
  const canCreate = c.isOwner || session.hasRole('Admin');
  const canEditCourse = canCreate;
  root.innerHTML = `<div class="container"><a class="small" href="#/${session.hasRole('Moderator') ? 'admin' : 'studio'}">← Quay lại</a>
    <div class="row between mt mb"><div><h1>${esc(c.title)}</h1><span class="badge ${c.isPublished ? 'ok' : 'warn'}">${c.isPublished ? 'Đã xuất bản' : 'Bản nháp'}</span> <span class="muted small">${esc(c.mentorName)}</span></div>
      <div class="row"><a class="btn" href="#/course/${c.id}">Xem trang khóa học</a>${canEditCourse ? '<button class="btn" id="ec">✏️ Sửa thông tin</button>' : ''}
      ${canEditCourse && session.can('Course.Publish') ? `<button class="btn primary" id="pb">${c.isPublished ? 'Gỡ xuất bản' : 'Xuất bản'}</button>` : ''}</div></div>
    <div class="card"><div class="row between mb"><h2 style="margin:0">Bài học (${c.lessons.length})</h2>${canCreate && session.can('Lesson.Edit') ? '<button class="btn primary sm" id="nl">＋ Thêm bài học</button>' : ''}</div>
      ${c.lessons.length ? c.lessons.map(l => `<div class="lesson-item"><span class="num">${l.order}</span><div class="grow"><b>${esc(l.title)}</b><div class="muted small">${l.durationMinutes} phút</div></div>
        <button class="btn sm" data-edit="${l.id}">Sửa</button><button class="btn sm danger" data-del="${l.id}">Xóa</button></div>`).join('') : empty('🧩', 'Chưa có bài học.')}</div></div>`;
  const reload = () => studioCourse(root, [id], ctx);
  $('#ec', root)?.addEventListener('click', () => courseForm(cats, c, reload));
  $('#pb', root)?.addEventListener('click', async () => { try { await api.post(`/api/courses/${id}/${c.isPublished ? 'unpublish' : 'publish'}`); toast('Đã cập nhật', 'ok'); reload(); } catch (x) { toast(x.message, 'err'); } });
  $('#nl', root)?.addEventListener('click', () => lessonForm(id, null, reload));
  root.onclick = async e => {
    const ed = e.target.closest('[data-edit]'), del = e.target.closest('[data-del]');
    try {
      if (ed) lessonForm(id, await api.get('/api/lessons/' + ed.dataset.edit), reload);
      if (del && await confirmBox('Xóa bài học này?', 'Xóa')) { await api.del('/api/lessons/' + del.dataset.del); toast('Đã xóa bài học', 'ok'); reload(); }
    } catch (x) { toast(x.message, 'err'); }
  };
}

function lessonForm(courseId, l, done) {
  modal(`<h2>${l ? 'Sửa bài học' : 'Thêm bài học'}</h2><form id="lf" novalidate>
    <div class="field"><label>Tiêu đề *</label><input class="input" id="t" maxlength="200" required value="${esc(l?.title)}"></div>
    <div class="form-grid"><div class="field"><label>Thứ tự</label><input class="input" id="o" type="number" min="0" value="${l?.order ?? ''}" placeholder="Tự động"></div>
    <div class="field"><label>Thời lượng (phút)</label><input class="input" id="m" type="number" min="0" value="${l?.durationMinutes ?? 10}"></div></div>
    <div class="field"><label>Video (URL, tuỳ chọn)</label><input class="input" id="v" type="url" value="${esc(l?.videoUrl)}"></div>
    <div class="field"><label>Nội dung * <span class="muted small">(hỗ trợ **đậm**, danh sách, \`code\`) – AI dựa vào nội dung này</span></label><textarea class="input" id="c" rows="10" required>${esc(l?.content)}</textarea></div>
    <div class="err hidden" id="err" role="alert"></div>
    <div class="row" style="justify-content:flex-end"><button type="button" class="btn" data-close>Hủy</button><button class="btn primary" type="submit">Lưu</button></div></form>`,
    (m, close) => $('#lf', m).onsubmit = async e => {
      e.preventDefault(); const b = $('button[type=submit]', m); setBusy(b, true);
      const o = $('#o', m).value;
      const base = { title: $('#t', m).value, content: $('#c', m).value, videoUrl: $('#v', m).value || null, durationMinutes: +$('#m', m).value || 0 };
      try { l ? await api.put('/api/lessons/' + l.id, { ...base, order: o === '' ? l.order : +o }) : await api.post(`/api/courses/${courseId}/lessons`, { ...base, order: o === '' ? null : +o }); toast('Đã lưu bài học', 'ok'); close(); done(); }
      catch (x) { showErr($('#err', m), x); setBusy(b, false); }
    });
}

// ================================================================== ADMIN
export async function admin(root) {
  const isAdmin = session.hasRole('Admin');
  const st = { tab: 'users', page: 1, keyword: '', role: '' };
  root.innerHTML = `<div class="container"><h1>🛡 Quản trị hệ thống</h1>
    <div class="tabs"><button class="tab active" data-t="users">👥 Người dùng</button><button class="tab" data-t="an">📊 Thống kê</button>
    <button class="tab" data-t="courses">📘 Khóa học</button></div><div id="tab"></div></div>`;
  $('.tabs', root).onclick = e => { const t = e.target.closest('[data-t]'); if (!t) return; st.tab = t.dataset.t; $$('.tab', root).forEach(x => x.classList.toggle('active', x === t)); draw(); };
  const box = $('#tab', root);

  async function draw() {
    box.innerHTML = skeletonGrid(2);
    try {
      if (st.tab === 'an') { const a = await api.get('/api/analytics/overview'); renderAnalytics(box, a); }
      else if (st.tab === 'courses') {
        const d = await api.get('/api/courses?pageSize=50&sort=newest');
        box.innerHTML = `<p class="muted">Kiểm duyệt nội dung: mở khóa học → "Quản lý" để chỉnh sửa bài học.</p><div class="card"><div class="table-wrap"><table><thead><tr><th>Khóa học</th><th>Mentor</th><th>Học viên</th><th></th></tr></thead><tbody>
          ${d.items.map(c => `<tr><td><a href="#/course/${c.id}">${esc(c.title)}</a></td><td>${esc(c.mentorName)}</td><td>${c.totalStudents}</td><td><a class="btn sm" href="#/studio/course/${c.id}">Quản lý</a></td></tr>`).join('')}</tbody></table></div></div>`;
      } else await users();
    } catch (e) { box.innerHTML = empty('⚠️', e.message); }
  }

  async function users() {
    const q = new URLSearchParams({ page: st.page, pageSize: 10 }); if (st.keyword) q.set('keyword', st.keyword); if (st.role && isAdmin) q.set('role', st.role);
    const d = await api.get('/api/users?' + q);
    box.innerHTML = `<div class="row mb"><input class="input grow" id="uk" placeholder="Tìm theo tên hoặc email…" value="${esc(st.keyword)}" style="max-width:340px">
      ${isAdmin ? `<select class="input" id="ur" style="width:auto"><option value="">Mọi vai trò</option>${Object.entries(ROLE).map(([k, v]) => `<option value="${k}" ${st.role === k ? 'selected' : ''}>${v}</option>`).join('')}</select>` : '<span class="badge pri">Hiển thị học viên</span>'}</div>
      <div class="card"><div class="table-wrap"><table><thead><tr><th>Người dùng</th><th>Vai trò</th><th>Trạng thái</th><th>Ngày tạo</th><th></th></tr></thead><tbody>
      ${d.items.map(u => `<tr><td><b>${esc(u.fullName)}</b><div class="muted small">${esc(u.email)}</div></td>
        <td>${isAdmin && u.id !== session.user.id ? `<select class="input" data-role="${u.id}" style="width:auto;padding:6px 10px">${Object.entries(ROLE).map(([k, v]) => `<option value="${k}" ${u.role === k ? 'selected' : ''}>${v}</option>`).join('')}</select>` : `<span class="badge pri">${esc(ROLE[u.role] || u.role)}</span>`}</td>
        <td>${u.isActive ? '<span class="badge ok">Hoạt động</span>' : '<span class="badge danger">Bị khóa</span>'}</td><td>${dateFmt(u.createdAt)}</td>
        <td style="text-align:right">${u.id === session.user.id || u.role === 'Admin' ? '' : `<button class="btn sm ${u.isActive ? 'danger' : ''}" data-ban="${u.id}" data-on="${u.isActive}">${u.isActive ? 'Khóa' : 'Mở khóa'}</button>`}</td></tr>`).join('')}</tbody></table></div>${pager(d)}</div>`;
    $('#uk', box).oninput = debounce(e => { st.keyword = e.target.value.trim(); st.page = 1; draw(); });
    $('#ur', box)?.addEventListener('change', e => { st.role = e.target.value; st.page = 1; draw(); });
    $$('[data-page]', box).forEach(b => b.onclick = () => { st.page = +b.dataset.page; draw(); });
    $$('[data-ban]', box).forEach(b => b.onclick = async () => {
      const lock = b.dataset.on === 'true';
      if (lock && !await confirmBox('Khóa tài khoản này? Người dùng sẽ bị đăng xuất khỏi mọi thiết bị.', 'Khóa')) return;
      try { await api.post(`/api/users/${b.dataset.ban}/${lock ? 'ban' : 'unban'}`); toast(lock ? 'Đã khóa tài khoản' : 'Đã mở khóa', 'ok'); draw(); } catch (x) { toast(x.message, 'err'); }
    });
    $$('[data-role]', box).forEach(s => s.onchange = async () => {
      if (!await confirmBox(`Đổi vai trò thành "${ROLE[s.value]}"? Người dùng sẽ phải đăng nhập lại.`, 'Đổi vai trò')) return draw();
      try { await api.put(`/api/users/${s.dataset.role}/role`, { role: s.value }); toast('Đã đổi vai trò', 'ok'); } catch (x) { toast(x.message, 'err'); }
      draw();
    });
  }
  draw();
}

// ================================================================== PROFILE
export async function profile(root) {
  const me = await api.get('/api/auth/me');
  root.innerHTML = `<div class="container" style="max-width:860px"><h1>👤 Hồ sơ cá nhân</h1>
    <div class="card mb"><div class="row"><div class="avatar" style="width:64px;height:64px;font-size:1.4rem;cursor:default">${esc(initials(me.fullName))}</div>
      <div><h2 style="margin:0">${esc(me.fullName)}</h2><div class="muted">${esc(me.email)}</div><div class="row mt" style="gap:6px">${me.roles.map(r => `<span class="badge pri">${esc(ROLE[r] || r)}</span>`).join('')}</div></div></div>
      ${me.permissions.length ? `<div class="mt"><span class="muted small">Quyền (claims):</span> ${me.permissions.map(p => `<span class="badge">${esc(p)}</span>`).join(' ')}</div>` : ''}</div>
    <form class="card mb" id="pf"><h3>Thông tin</h3>
      <div class="field"><label>Họ và tên</label><input class="input" id="fn" required maxlength="120" value="${esc(me.fullName)}"></div>
      <div class="field"><label>Ảnh đại diện (URL)</label><input class="input" id="av" type="url" value="${esc(me.avatarUrl)}" placeholder="https://…"></div>
      <div class="field"><label>Giới thiệu</label><textarea class="input" id="bio" maxlength="1000">${esc(me.bio)}</textarea></div>
      <div class="field"><label>Mục tiêu học tập</label><input class="input" id="lg" maxlength="500" value="${esc(me.learningGoal)}"></div>
      <div class="err hidden" id="e1"></div><button class="btn primary" type="submit">Lưu thay đổi</button></form>
    <form class="card" id="pw"><h3>Đổi mật khẩu</h3>
      <div class="form-grid"><div class="field"><label>Mật khẩu hiện tại</label><input class="input" id="cp" type="password" autocomplete="current-password" required></div>
      <div class="field"><label>Mật khẩu mới</label><input class="input" id="np" type="password" autocomplete="new-password" minlength="8" required></div></div>
      <div class="err hidden" id="e2"></div><button class="btn" type="submit">Đổi mật khẩu</button></form></div>`;
  $('#pf', root).onsubmit = async e => {
    e.preventDefault(); const b = $('button', e.target); setBusy(b, true); $('#e1', root).classList.add('hidden');
    try { const u = await api.put('/api/auth/me', { fullName: $('#fn', root).value, avatarUrl: $('#av', root).value || null, bio: $('#bio', root).value || null, learningGoal: $('#lg', root).value || null }); session.setUser(u); toast('Đã cập nhật hồ sơ', 'ok'); profile(root); }
    catch (x) { showErr($('#e1', root), x); } finally { setBusy(b, false); }
  };
  $('#pw', root).onsubmit = async e => {
    e.preventDefault(); const b = $('button', e.target); setBusy(b, true); $('#e2', root).classList.add('hidden');
    try { await api.post('/api/auth/change-password', { currentPassword: $('#cp', root).value, newPassword: $('#np', root).value }); toast('Đã đổi mật khẩu. Vui lòng đăng nhập lại.', 'ok'); await api.logout(); location.hash = '#/login'; }
    catch (x) { showErr($('#e2', root), x); setBusy(b, false); }
  };
}
