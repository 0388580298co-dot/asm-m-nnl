// Tiện ích giao diện: escape HTML, toast, modal, markdown an toàn, thẻ khóa học...
export const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
export const $ = (sel, root = document) => root.querySelector(sel);
export const $$ = (sel, root = document) => [...root.querySelectorAll(sel)];
export const money = v => v >= 0 ? new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 }).format(v) : '';
export const dateFmt = d => new Date(d).toLocaleDateString('vi-VN');
export const LEVEL = { Beginner: 'Cơ bản', Intermediate: 'Trung cấp', Advanced: 'Nâng cao' };
export const ROLE = { Admin: 'Quản trị viên', Moderator: 'Kiểm duyệt viên', Mentor: 'Mentor', Student: 'Học viên' };
export const initials = n => (n || '?').trim().split(/\s+/).slice(-2).map(w => w[0]).join('').toUpperCase();
export const stars = v => { const n = Math.round(v || 0); return '<span class="stars" title="' + (v || 0).toFixed(1) + '/5">' + '★'.repeat(n) + '☆'.repeat(5 - n) + '</span>'; };
export const debounce = (fn, ms = 350) => { let t; return (...a) => { clearTimeout(t); t = setTimeout(() => fn(...a), ms); }; };

export function toast(msg, type = '') {
  const el = document.createElement('div');
  el.className = 'toast ' + type; el.textContent = msg; el.setAttribute('role', 'status');
  $('#toasts').append(el);
  setTimeout(() => el.remove(), type === 'err' ? 6000 : 3500);
}

export function modal(html, onMount) {
  const ov = document.createElement('div');
  ov.className = 'overlay';
  ov.innerHTML = '<div class="modal" role="dialog" aria-modal="true">' + html + '</div>';
  const close = () => { ov.remove(); document.removeEventListener('keydown', key); };
  const key = e => { if (e.key === 'Escape') close(); };
  ov.addEventListener('mousedown', e => { if (e.target === ov) close(); });
  document.addEventListener('keydown', key);
  document.body.append(ov);
  $$('[data-close]', ov).forEach(b => b.addEventListener('click', close));
  onMount?.(ov.firstElementChild, close);
  return close;
}

export function confirmBox(message, okLabel = 'Xác nhận') {
  return new Promise(res => {
    let done = false;
    const close = modal(`<h3>Xác nhận</h3><p>${esc(message)}</p>
      <div class="row" style="justify-content:flex-end"><button class="btn" data-close>Hủy</button><button class="btn danger" id="ok">${esc(okLabel)}</button></div>`,
      (m, cl) => { $('#ok', m).onclick = () => { done = true; cl(); res(true); }; });
    new MutationObserver((_, o) => { if (!document.querySelector('.overlay')) { o.disconnect(); if (!done) res(false); } })
      .observe(document.body, { childList: true });
  });
}

// ---- Markdown an toàn (escape trước, sau đó mới dựng thẻ) ----
export function md(text) {
  const blocks = [];
  let s = esc(text).replace(/```(\w*)\n?([\s\S]*?)```/g, (_, _l, code) => { blocks.push(code); return `\u0000${blocks.length - 1}\u0000`; });
  const inline = t => t.replace(/`([^`\n]+)`/g, '<code>$1</code>').replace(/\*\*([^*\n]+)\*\*/g, '<strong>$1</strong>')
    .replace(/(^|[\s(])_([^_\n]+)_(?=[\s).,;:!?]|$)/g, '$1<em>$2</em>').replace(/(^|[\s(])\*([^*\n]+)\*(?=[\s).,;:!?]|$)/g, '$1<em>$2</em>');
  const out = []; let list = null; let para = [];
  const flushP = () => { if (para.length) { out.push('<p>' + inline(para.join('<br>')) + '</p>'); para = []; } };
  const flushL = () => { if (list) { out.push(`<${list.t}>${list.items.map(i => '<li>' + inline(i) + '</li>').join('')}</${list.t}>`); list = null; } };
  for (const line of s.split('\n')) {
    let m;
    if ((m = line.match(/^\s*[-*•]\s+(.*)$/))) { flushP(); if (!list || list.t !== 'ul') { flushL(); list = { t: 'ul', items: [] }; } list.items.push(m[1]); }
    else if ((m = line.match(/^\s*\d+[.)]\s+(.*)$/))) { flushP(); if (!list || list.t !== 'ol') { flushL(); list = { t: 'ol', items: [] }; } list.items.push(m[1]); }
    else if ((m = line.match(/^(#{1,4})\s+(.*)$/))) { flushP(); flushL(); const n = Math.min(m[1].length + 1, 4); out.push(`<h${n}>${inline(m[2])}</h${n}>`); }
    else if (!line.trim()) { flushP(); flushL(); }
    else { flushL(); para.push(line); }
  }
  flushP(); flushL();
  return out.join('').replace(/\u0000(\d+)\u0000/g, (_, i) => `<pre><code>${blocks[+i]}</code></pre>`);
}

// ---- Thành phần dùng chung ----
export function thumb(c, tag) {
  const h = ((c.id || 1) * 47) % 360;
  const bg = `background:linear-gradient(135deg,hsl(${h} 75% 56%),hsl(${(h + 45) % 360} 78% 42%))`;
  const url = c.thumbnail || c.thumbnailUrl;
  const inner = url && /^https?:\/\//.test(url) ? `<img src="${esc(url)}" alt="" loading="lazy" referrerpolicy="no-referrer">` : esc(initials(c.title).slice(0, 2));
  return `<div class="thumb" style="${bg}">${inner}${tag ? `<span class="tag">${esc(tag)}</span>` : ''}</div>`;
}

export function courseCard(c) {
  return `<a class="card course-card" href="#/course/${c.id}">
    ${thumb(c, c.category)}
    <div class="cc-body">
      <div class="row between"><span class="badge pri">${LEVEL[c.level] || esc(c.level)}</span>${c.isPublished === false ? '<span class="badge warn">Bản nháp</span>' : stars(c.ratingAverage)}</div>
      <h3>${esc(c.title)}</h3>
      <div class="muted small">👤 ${esc(c.mentorName)}</div>
      <div class="cc-meta"><span>🎓 ${c.totalStudents} học viên</span><span class="price">${money(c.price)}</span></div>
    </div></a>`;
}

export const skeletonGrid = (n = 6) => `<div class="grid cols-3">${Array.from({ length: n }, () => '<div class="skeleton" style="height:300px"></div>').join('')}</div>`;

export function pager(p, attr = 'data-page') {
  if (!p || p.totalPages <= 1) return '';
  const pages = [];
  for (let i = 1; i <= p.totalPages; i++) if (i === 1 || i === p.totalPages || Math.abs(i - p.page) <= 1) pages.push(i); else if (pages[pages.length - 1] !== '…') pages.push('…');
  return '<div class="pager">' + `<button class="btn sm" ${attr}="${p.page - 1}" ${p.page <= 1 ? 'disabled' : ''}>‹</button>` +
    pages.map(i => i === '…' ? '<span class="muted">…</span>' : `<button class="btn sm ${i === p.page ? 'primary' : ''}" ${attr}="${i}">${i}</button>`).join('') +
    `<button class="btn sm" ${attr}="${p.page + 1}" ${p.page >= p.totalPages ? 'disabled' : ''}>›</button></div>`;
}

export const empty = (icon, text) => `<div class="empty"><b>${icon}</b>${esc(text)}</div>`;
export function showErr(el, e) { el.textContent = e?.message || 'Đã có lỗi xảy ra.'; el.classList.remove('hidden'); }
export function setBusy(btn, busy, label = 'Đang xử lý…') { if (busy) { btn.dataset.l = btn.textContent; btn.textContent = label; } else if (btn.dataset.l) btn.textContent = btn.dataset.l; btn.disabled = busy; }
