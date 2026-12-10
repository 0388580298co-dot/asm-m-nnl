// Thành phần chat AI dùng chung cho trang bài học và trang Trợ lý AI.
import { api } from './api.js';
import { esc, md, toast, $, $$ } from './ui.js';

export function mountChat(el, opts = {}) {
  const st = { sessionId: opts.sessionId || null, lessonId: opts.lessonId || null, mode: 'chat', busy: false, lessonTitle: opts.lessonTitle || '' };
  el.innerHTML = `
    <div class="chat">
      <div class="chat-head"><span class="dot" id="c-dot"></span>
        <div class="grow"><b>Gia sư AI</b><div class="muted small" id="c-meta">Đang kiểm tra…</div></div>
        <button class="btn sm ghost" id="c-new" title="Cuộc trò chuyện mới">＋ Mới</button></div>
      <div class="msgs" id="c-msgs" aria-live="polite"></div>
      <div class="chat-actions" id="c-actions"></div>
      <form class="chat-form" id="c-form">
        <textarea id="c-in" rows="1" maxlength="2000" placeholder="Hỏi bất cứ điều gì về bài học…" aria-label="Tin nhắn"></textarea>
        <button class="btn primary" id="c-send" type="submit">Gửi</button>
      </form>
    </div>`;
  const msgs = $('#c-msgs', el), input = $('#c-in', el), send = $('#c-send', el), actions = $('#c-actions', el);

  const scroll = () => { msgs.scrollTop = msgs.scrollHeight; };
  const add = (cls, html) => { const d = document.createElement('div'); d.className = 'msg ' + cls; d.innerHTML = html; msgs.append(d); scroll(); return d; };
  const welcome = () => add('sys', st.lessonId
    ? `Mình đã đọc bài <b>${esc(st.lessonTitle)}</b>. Hãy hỏi, nhờ tóm tắt hoặc tạo quiz nhé!`
    : 'Xin chào! Chọn một bài học để mình bám sát nội dung, hoặc hỏi tự do về kiến thức học tập.');

  function renderActions() {
    const lesson = !!st.lessonId;
    actions.innerHTML = [
      lesson ? '<button class="chip" data-a="summarize">📝 Tóm tắt bài</button>' : '',
      lesson ? '<button class="chip" data-a="quiz">🧠 Tạo quiz</button>' : '',
      `<button class="chip ${st.mode === 'explain' ? 'active' : ''}" data-a="explain">💡 Giải thích khái niệm</button>`
    ].join('');
  }
  renderActions();

  api.get('/api/ai/status').then(s => {
    $('#c-meta', el).textContent = s.isExternal ? `${s.provider} · ${s.model} · ${s.tokensUsedToday.toLocaleString('vi-VN')}/${s.dailyTokenLimit.toLocaleString('vi-VN')} token hôm nay`
      : 'Chế độ ngoại tuyến (chưa cấu hình API key)';
    if (!s.isExternal) { $('#c-dot', el).classList.add('off'); }
  }).catch(() => { $('#c-meta', el).textContent = 'Không lấy được trạng thái AI'; });

  async function ask(text, mode = 'chat') {
    if (st.busy) return;
    text = text.trim(); if (!text) return;
    st.busy = true; send.disabled = true;
    add('user', esc(text));
    const typing = add('ai', '<span class="typing"><i></i><i></i><i></i></span>');
    try {
      const r = await api.post('/api/ai/chat', { sessionId: st.sessionId, lessonId: st.lessonId, message: text, mode });
      st.sessionId = r.sessionId;
      typing.innerHTML = md(r.reply);
      opts.onSession?.(r.sessionId);
    } catch (e) {
      typing.className = 'msg error'; typing.textContent = '⚠ ' + e.message;
      if (e.status === 429) toast(e.message, 'err');
    } finally { st.busy = false; send.disabled = false; st.mode = 'chat'; input.placeholder = 'Hỏi bất cứ điều gì về bài học…'; renderActions(); scroll(); input.focus(); }
  }

  async function quiz() {
    if (st.busy) return; st.busy = true;
    const w = add('ai', '<span class="typing"><i></i><i></i><i></i></span> Đang tạo câu hỏi…');
    try {
      const r = await api.post('/api/ai/quiz', { lessonId: st.lessonId, count: 5 });
      renderQuiz(w, r);
    } catch (e) { w.className = 'msg error'; w.textContent = '⚠ ' + e.message; }
    finally { st.busy = false; scroll(); }
  }

  function renderQuiz(host, r) {
    host.className = 'msg quiz'; let score = 0, answered = 0; const total = r.questions.length;
    host.innerHTML = `<b>🧠 Quiz (${total} câu)</b>` + r.questions.map((q, i) => `
      <div class="q" data-i="${i}" style="margin-top:14px"><div><b>Câu ${i + 1}.</b> ${esc(q.question)}</div>
      ${q.options.map((o, j) => `<button class="q-opt" data-j="${j}">${String.fromCharCode(65 + j)}. ${esc(o)}</button>`).join('')}
      <div class="small muted hidden" style="margin-top:8px"></div></div>`).join('') + '<div class="mt" id="q-score"></div>';
    $$('.q', host).forEach(qEl => {
      const q = r.questions[+qEl.dataset.i];
      $$('.q-opt', qEl).forEach(btn => btn.onclick = () => {
        const j = +btn.dataset.j; const ok = j === q.correctIndex;
        $$('.q-opt', qEl).forEach((b, k) => { b.disabled = true; if (k === q.correctIndex) b.classList.add('right'); });
        if (!ok) btn.classList.add('wrong');
        const ex = qEl.lastElementChild; ex.classList.remove('hidden'); ex.textContent = (ok ? '✅ Chính xác. ' : '❌ Chưa đúng. ') + (q.explanation || '');
        if (ok) score++; answered++;
        if (answered === total) $('#q-score', host).innerHTML = `<b>Kết quả: ${score}/${total}</b> ${score === total ? '🎉 Tuyệt vời!' : score >= total / 2 ? '👍 Khá tốt, ôn lại các câu sai nhé.' : '📚 Hãy đọc lại bài học và thử lại.'}`;
        scroll();
      });
    });
    scroll();
  }

  actions.addEventListener('click', e => {
    const a = e.target.closest('[data-a]')?.dataset.a; if (!a) return;
    if (a === 'summarize') ask('Tóm tắt bài học', 'summarize');
    else if (a === 'quiz') quiz();
    else if (a === 'explain') { st.mode = st.mode === 'explain' ? 'chat' : 'explain'; input.placeholder = st.mode === 'explain' ? 'Nhập khái niệm cần giải thích…' : 'Hỏi bất cứ điều gì về bài học…'; renderActions(); input.focus(); }
  });
  $('#c-form', el).addEventListener('submit', e => { e.preventDefault(); const t = input.value; input.value = ''; input.style.height = ''; ask(t, st.mode); });
  input.addEventListener('keydown', e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); $('#c-form', el).requestSubmit(); } });
  input.addEventListener('input', () => { input.style.height = 'auto'; input.style.height = Math.min(input.scrollHeight, 120) + 'px'; });
  $('#c-new', el).onclick = () => { st.sessionId = null; msgs.innerHTML = ''; welcome(); opts.onNew?.(); };

  const api2 = {
    setLesson(id, title) { st.lessonId = id; st.lessonTitle = title || ''; renderActions(); },
    async load(sessionId) {
      msgs.innerHTML = ''; st.sessionId = sessionId;
      try {
        const s = await api.get('/api/ai/sessions/' + sessionId);
        st.lessonId = s.lessonId; renderActions();
        s.messages.forEach(m => m.role === 'user' ? add('user', esc(m.content)) : add('ai', md(m.content)));
      } catch (e) { add('error', esc(e.message)); }
    },
    reset() { st.sessionId = null; msgs.innerHTML = ''; welcome(); }
  };
  if (st.sessionId) api2.load(st.sessionId); else welcome();
  return api2;
}
