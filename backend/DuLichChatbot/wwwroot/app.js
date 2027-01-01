// Giao diện chat. Mọi nội dung từ người dùng và từ AI đều gán bằng textContent / createTextNode, không chèn HTML.
const log = document.getElementById('log');
const form = document.getElementById('form');
const input = document.getElementById('input');
const sendBtn = document.getElementById('send');
const countEl = document.getElementById('count');
const usageEl = document.getElementById('usage');
const about = document.getElementById('about');
const toEnd = document.getElementById('toEnd');
const historyList = document.getElementById('historyList');
const historyMsg = document.getElementById('historyMsg');
const clearBtn = document.getElementById('clearHistory');
const convTitle = document.getElementById('convTitle');
const side = document.getElementById('side');
const conv = document.querySelector('.conv');
const openMenu = document.getElementById('openMenu');
const MAX_LEN = 500;

let sessionToken = null; // mã cuộc trò chuyện đang mở; lịch sử nằm ở máy chủ, nhận ra trình duyệt bằng cookie HttpOnly
let busy = false;
let turns = [];          // các lượt hỏi đáp đang xem {hoi, dap, nguon}, để xuất ra file (không gồm lượt báo lỗi, lượt chỉ xin file)
let activeReveal = null; // câu trả lời đang hiện dần (để bỏ qua khi cần)

const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
const wide = window.matchMedia('(min-width: 901px)');

// ---------- Ngăn kéo danh sách trò chuyện (màn hình hẹp) và hộp thoại nguồn dữ liệu ----------
function setMenu(open) {
  document.body.classList.toggle('nav-open', open);
  openMenu.setAttribute('aria-expanded', open ? 'true' : 'false');
  conv.inert = open;                                // khi ngăn kéo mở, phím Tab không lạc ra phần phía sau
}
openMenu.addEventListener('click', () => { setMenu(true); document.getElementById('closeMenu').focus(); });
document.getElementById('closeMenu').addEventListener('click', () => { setMenu(false); openMenu.focus(); });
document.getElementById('scrim').addEventListener('click', () => setMenu(false));
side.addEventListener('keydown', e => {
  if (e.key === 'Escape' && !e.defaultPrevented && document.body.classList.contains('nav-open')) { setMenu(false); openMenu.focus(); }
});
document.getElementById('openAbout').addEventListener('click', () => { setMenu(false); about.showModal(); });
document.getElementById('closeAbout').addEventListener('click', () => about.close());
about.addEventListener('click', e => { if (e.target === about) about.close(); });   // bấm ra ngoài hộp thoại

// Màn hình hẹp: dùng gợi ý ngắn trong ô nhập
function fitWidth(isWide) {
  setMenu(false);
  input.placeholder = isWide ? 'Hỏi về điểm đến, lịch trình, món ăn hoặc nơi ở' : 'Nhập câu hỏi du lịch';
}
fitWidth(wide.matches);
wide.addEventListener('change', e => fitWidth(e.matches));

// ---------- Tiện ích DOM và chuyển động ----------
function el(tag, cls, text) {
  const e = document.createElement(tag);
  if (cls) e.className = cls;
  if (text != null) e.textContent = text;
  return e;
}
const wait = ms => new Promise(r => setTimeout(r, reduceMotion.matches ? 0 : ms));
// Cho phần tử mờ dần rồi mới gỡ (thời gian khớp với @keyframes out trong style.css)
async function leave(nodes, ms = 170) {
  for (const n of [].concat(nodes)) n.classList.add('leaving');
  await wait(ms);
}
function scrollToEnd(smooth = true) {
  log.scrollTo({ top: log.scrollHeight, behavior: smooth && !reduceMotion.matches ? 'smooth' : 'auto' });
}
// Nút "xuống cuối" chỉ hiện khi người dùng đang xem phần cũ của cuộc trò chuyện
function updateToEnd() {
  const far = log.scrollHeight - log.scrollTop - log.clientHeight > 160;
  toEnd.classList.toggle('show', far);
  toEnd.tabIndex = far ? 0 : -1;
  toEnd.setAttribute('aria-hidden', far ? 'false' : 'true');
}
log.addEventListener('scroll', updateToEnd, { passive: true });
toEnd.addEventListener('click', () => { if (activeReveal) activeReveal.finish(); scrollToEnd(); });

// ---------- Chi phí ----------
function fmtUsd(v) { return Number(v).toLocaleString('en-US', { maximumFractionDigits: 6 }) + ' USD'; }
function fmtVnd(v) { return Math.round(v).toLocaleString('vi-VN') + ' đ'; }
function costText(usd, u) {
  if (!u.priceConfigured) return '';
  let t = ', chi phí khoảng ' + fmtUsd(usd);
  if (u.usdToVnd) t += ' (khoảng ' + fmtVnd(usd * u.usdToVnd) + ')';
  return t;
}
const num = n => Number(n).toLocaleString('vi-VN');

// ---------- Liên kết nguồn: chỉ nhận http(s) tới đúng tên miền dự kiến ----------
const SAFE_HOSTS = /^(?:[a-z]+\.)?wikivoyage\.org$|^creativecommons\.org$|^www\.openstreetmap\.org$|^www\.google\.com$|^www\.gov\.uk$|^www\.nationalarchives\.gov\.uk$/i;
function safeUrl(u) {
  try { const x = new URL(u); return (x.protocol === 'https:' || x.protocol === 'http:') && SAFE_HOSTS.test(x.hostname) ? x.href : null; }
  catch (_) { return null; }
}
function link(text, url, cls) {
  const href = safeUrl(url);
  const a = el(href ? 'a' : 'span', cls, text);
  if (href) { a.href = href; a.target = '_blank'; a.rel = 'noopener noreferrer'; }
  return a;
}
// Google Maps: nút cho từng nơi và đường đi trong ngày. Chỉ là đường dẫn mở trang Google Maps, chatbot không lấy dữ liệu từ Google.
const ICON_PIN = 'M12 21s7-6.1 7-11.5A7 7 0 0 0 5 9.5C5 14.9 12 21 12 21zM12 12a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5z';
const ICON_ROUTE = 'M6 19a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM18 9a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM8 17h7a3 3 0 0 0 0-6H9a3 3 0 0 1 0-6h7';
const MAPS_SHOWN = 6;
function mapLinks(places) {
  const box = el('div', 'maps');
  box.appendChild(el('p', null, 'Xem trên Google Maps (chỉ đường, giờ mở cửa, đánh giá)'));
  const row = el('div', 'links');
  places.forEach((s, i) => {
    const chip = link(s.label, s.url);
    chip.prepend(svgIcon(ICON_PIN, 'ic'));
    chip.hidden = i >= MAPS_SHOWN;
    row.appendChild(chip);
  });
  if (places.length > MAPS_SHOWN) {
    const more = el('button', 'more', `Thêm ${places.length - MAPS_SHOWN} nơi`);
    more.type = 'button';
    more.addEventListener('click', () => { const first = row.children[MAPS_SHOWN]; for (const c of row.children) c.hidden = false; more.remove(); first.focus(); });
    row.appendChild(more);
  }
  box.appendChild(row);
  return box;
}
// Quán trong danh sách: bấm tên để mở quán trên Google Maps; "Ghim vị trí" mở thẳng tọa độ, dùng khi Google Maps không có quán đó.
// Trả về những nơi chưa gắn được vào chữ, để hiện thành nút như các nơi khác.
function eateryLinks(body, places) {
  const names = [...body.querySelectorAll('strong')], rows = new Map();
  const rest = places.filter(s => {
    const i = s.ghim ? names.findIndex(b => b.textContent.trim() === s.label) : -1;
    if (i < 0) return true;
    const b = names.splice(i, 1)[0], a = link('', s.url, 'eat'), row = b.closest('li, p');
    b.replaceWith(a);
    a.appendChild(b);
    rows.set(row, [...(rows.get(row) || []), s]);
    return false;
  });
  for (const [row, list] of rows) {
    if (list.length > 1) continue;                     // nhiều quán trong một dòng: chỉ gắn link vào tên
    const pin = link('Ghim vị trí', list[0].ghim, 'pin-link');
    pin.setAttribute('aria-label', 'Ghim vị trí ' + list[0].label + ' trên Google Maps');
    pin.prepend(svgIcon(ICON_PIN, 'ic'));
    row.append(' ', pin);
  }
  return rest;
}
// Đường đi qua các nơi của một ngày, theo thứ tự trong lịch. Trình duyệt điện thoại chỉ nhận 3 điểm giữa nên lấy tối đa 5 nơi.
function dayRoutes(body, places) {
  const low = t => t.normalize('NFC').toLowerCase();
  for (const sec of body.querySelectorAll('.day')) {
    const t = low(sec.querySelector('.stops').textContent);
    const stops = places.map(p => ({ q: p.banDo, at: t.indexOf(low(p.label)) })).filter(x => x.at >= 0).sort((a, b) => a.at - b.at).slice(0, 5).map(x => x.q);
    if (stops.length < 2) continue;
    const mid = stops.slice(1, -1);
    const url = 'https://www.google.com/maps/dir/?api=1&origin=' + encodeURIComponent(stops[0]) + '&destination=' + encodeURIComponent(stops[stops.length - 1]) +
      (mid.length ? '&waypoints=' + encodeURIComponent(mid.join('|')) : '');
    const a = link('Đường đi trên Google Maps', url, 'route');
    a.prepend(svgIcon(ICON_ROUTE, 'ic'));
    sec.appendChild(a);
  }
}
function sourceLinks(sources) {
  const box = el('div', 'links');
  for (const s of sources) {
    const chip = link(s.label, s.url);
    chip.appendChild(el('span', 'lic', s.license));
    box.appendChild(chip);
  }
  return box;
}

// ---------- Hiển thị câu trả lời (markdown đơn giản, dựng bằng DOM) ----------
// Định dạng trong dòng: **đậm**, *nghiêng*
function inline(parent, text) {
  const re = /\*\*([^*]+)\*\*|\*([^*\s][^*]*?)\*/g;
  let last = 0, m;
  while ((m = re.exec(text)) !== null) {
    if (m.index > last) parent.appendChild(document.createTextNode(text.slice(last, m.index)));
    parent.appendChild(el(m[1] != null ? 'strong' : 'em', null, m[1] != null ? m[1] : m[2]));
    last = re.lastIndex;
  }
  if (last < text.length) parent.appendChild(document.createTextNode(text.slice(last)));
  return parent;
}
const plain = s => s.replace(/\*\*|__/g, '').replace(/^\*(.*)\*$/, '$1').trim();

// Dòng do hệ thống thêm ở cuối câu trả lời: ghi nguồn và ngày cập nhật
const ATTR_RE = /^(Thông tin nhà hàng|Nguồn: Wikivoyage|Nguồn: dữ liệu nhóm tự biên soạn|Nguồn: địa chỉ, bản đồ|Nguồn: danh bạ|Địa điểm tham quan của .+ (phỏng dịch|lấy) từ Wikivoyage|Thông tin về .+ từ Wikivoyage)/;
const DATE_RE = /^(Ngày cập nhật trên Wikivoyage|Wikivoyage không ghi ngày cập nhật cho)/;
const DAY_RE = /^(Ngày\s+\d+)\s*(?:[:.\-–—]\s*)?(.*)$/i;
const SLOT_RE = /^((?:Buổi\s+)?(?:Sáng|Trưa|Chiều|Tối|Đêm|Cả ngày))\s*[:\-–]\s*(.*)$/i;
// Mỗi buổi một biểu tượng: mặt trời mọc, mặt trời đứng bóng, mặt trời lặn, trăng
const SLOTS = {
  'sáng': ['slot-sang', 'M3 18h18M7 18a5 5 0 0 1 10 0M12 4v5M9.5 6.5 12 4l2.5 2.5M4.5 11.5l1.5 1.5M19.5 11.5 18 13'],
  'trưa': ['slot-trua', 'M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM12 2.5v2M12 19.5v2M2.5 12h2M19.5 12h2M5.3 5.3l1.4 1.4M17.3 17.3l1.4 1.4M5.3 18.7l1.4-1.4M17.3 6.7l1.4-1.4'],
  'chiều': ['slot-chieu', 'M3 18h18M7 18a5 5 0 0 1 10 0M12 4v5M9.5 6.5 12 9l2.5-2.5M4.5 11.5l1.5 1.5M19.5 11.5 18 13'],
  'tối': ['slot-toi', 'M20 14.5A8.5 8.5 0 0 1 9.5 4 8.5 8.5 0 1 0 20 14.5z'],
  'đêm': ['slot-toi', 'M20 14.5A8.5 8.5 0 0 1 9.5 4 8.5 8.5 0 1 0 20 14.5z'],
  'cả ngày': ['slot-ngay', 'M5 5.5h14a1 1 0 0 1 1 1V19a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V6.5a1 1 0 0 1 1-1zM4 10h16M8 3.5v4M16 3.5v4'],
};
const ICON_INFO = 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zM12 11v5M12 7.8v.2';
const BULLET_RE = /^(\s*)(?:[-*•+]|(\d+)[.)])\s+(.*)$/;

// Máy chủ ghi kèm mã dòng dữ liệu để kiểm tra; khách chỉ cần thấy tên nơi
const clean = text => text.replace(/, mã (diem_den:\d+ .*)\.$/gm, (_, l) => ' (' + [...l.matchAll(/diem_den:\d+ \((.*?)\)(?=, diem_den|$)/g)].map(m => m[1]).join(', ') + ').');

function renderAnswer(text) {
  const wrap = el('div', 'body');
  const lines = text.replace(/\r/g, '').split('\n');
  const notes = [], attrs = [];
  while (lines.length) {
    const l = lines[lines.length - 1].trim();
    if (!l) { lines.pop(); continue; }
    if (DATE_RE.test(l)) { notes.unshift(l); lines.pop(); continue; }
    if (ATTR_RE.test(l)) { attrs.unshift(l); lines.pop(); continue; }
    break;
  }

  let para = null;        // đoạn văn đang mở
  let lists = [];         // ngăn xếp danh sách: {el, indent, ordered}
  let day = null;         // chặng (ngày) đang mở trong lịch trình
  const closePara = () => { para = null; };
  const closeLists = () => { lists = []; };
  const closeDay = () => { day = null; };

  function startDay(no, sub) {
    closePara(); closeLists();
    const sec = el('section', 'day');
    const h = el('h3', 'day-title');
    h.appendChild(el('span', 'day-no', no));
    sub = (sub || '').replace(/[:：]\s*$/, '').trim().replace(/^\((.*)\)$/, '$1');
    if (sub) h.appendChild(el('span', 'day-sub', sub));
    sec.appendChild(h);
    const ol = el('ol', 'stops');
    sec.appendChild(ol);
    wrap.appendChild(sec);
    day = { ol, lastLi: null, slot: null, baseIndent: null, gap: false };
  }

  function addStop(indent, content) {
    if (day.baseIndent === null) day.baseIndent = indent;
    if (indent > day.baseIndent && day.lastLi) {     // chi tiết phụ của điểm dừng trước
      const what = day.lastLi.querySelector('.what');
      let ul = what.lastElementChild;
      if (!ul || ul.tagName !== 'UL') { ul = el('ul'); what.appendChild(ul); }
      ul.appendChild(inline(el('li'), content));
      return;
    }
    const m = plain(content).match(SLOT_RE);
    const name = m ? m[1].replace(/^Buổi\s+/i, '').toLowerCase() : null;
    const text = m ? content.replace(/^\s*(?:\*\*\s*(?:Buổi\s+)?(?:Sáng|Trưa|Chiều|Tối|Đêm|Cả ngày)\s*(?:[:\-–]\s*\*\*|\*\*\s*[:\-–])|(\*\*)?\s*(?:Buổi\s+)?(?:Sáng|Trưa|Chiều|Tối|Đêm|Cả ngày)\s*[:\-–])\s*/i, '$1') : content;
    if (name && name === day.slot) {                 // hai nơi cùng một buổi: gộp vào một hàng
      day.lastLi.querySelector('.what').appendChild(inline(el('p', 'stop'), text));
      return;
    }
    const li = el('li', m ? null : 'no-slot');
    if (m) {
      const s = el('span', 'slot ' + (SLOTS[name] || SLOTS['cả ngày'])[0]);
      s.append(svgIcon((SLOTS[name] || SLOTS['cả ngày'])[1], 'ic'), document.createTextNode(m[1].replace(/^Buổi\s+/i, '').replace(/^./, c => c.toUpperCase())));
      li.appendChild(s);
    }
    const what = el('div', 'what');
    what.appendChild(inline(el('p', 'stop'), text));
    li.appendChild(what);
    day.ol.appendChild(li);
    day.lastLi = li;
    day.slot = name;
  }

  function addListItem(indent, ordered, content) {
    closePara();
    while (lists.length && indent < lists[lists.length - 1].indent) lists.pop();
    let top = lists[lists.length - 1];
    if (top && indent === top.indent && top.ordered !== ordered) { lists.pop(); top = lists[lists.length - 1]; }
    if (!top || indent > top.indent) {
      const list = el(ordered ? 'ol' : 'ul');
      const parentLi = top ? top.el.lastElementChild : null;     // danh sách con nằm trong mục cha
      (parentLi || wrap).appendChild(list);
      top = { el: list, indent, ordered };
      lists.push(top);
    }
    top.el.appendChild(inline(el('li'), content));
  }

  for (const raw of lines) {
    const line = raw.replace(/\s+$/, '');
    if (!line.trim()) { closePara(); if (day) day.gap = true; continue; }
    const bm = line.match(BULLET_RE);
    const indent = bm ? bm[1].replace(/\t/g, '    ').length : 0;
    const content = bm ? bm[3] : line.trim();

    const head = line.match(/^\s*(#{1,4})\s+(.*)$/);
    if (head) {
      closePara(); closeLists(); closeDay();
      const dm = plain(head[2]).match(DAY_RE);
      if (dm) { startDay(dm[1], dm[2]); continue; }
      wrap.appendChild(inline(el(head[1].length <= 2 ? 'h3' : 'h4'), head[2]));
      continue;
    }
    const dm = plain(content).match(DAY_RE);
    if (dm && (!bm || indent === 0)) { startDay(dm[1], dm[2]); continue; }
    // Sau một dòng trống, gạch đầu dòng không phải "Sáng/Chiều/Tối" là danh sách mới, không thuộc ngày trước
    if (day && bm && day.gap && day.lastLi && !SLOT_RE.test(plain(content))) closeDay();
    if (day && bm) { day.gap = false; addStop(indent, content); continue; }
    if (day && !bm && SLOT_RE.test(plain(content))) { addStop(0, content); continue; }   // "Sáng: ..." không có gạch đầu dòng
    if (day && !bm) closeDay();

    if (bm) { addListItem(indent, bm[2] != null, content); continue; }

    closeLists();
    const t = line.trim();
    const isAside = /^\*[^*].*\*$/.test(t) || /^_.*_$/.test(t);
    if (isAside) { closePara(); wrap.appendChild(el('p', 'aside', t.slice(1, -1))); continue; }
    if (para) para.appendChild(el('br'));
    else { para = el('p'); wrap.appendChild(para); }
    inline(para, t);
  }

  const extras = [];
  for (const n of notes) { const p = el('p', 'note', n); p.prepend(svgIcon(ICON_INFO, 'ic')); extras.push(p); }
  if (attrs.length) {
    const foot = el('div', 'foot');
    for (const a of attrs) foot.appendChild(el('p', null, a));
    extras.push(foot);
  }
  return { body: wrap, extras };
}

// ---------- Câu trả lời hiện dần ----------
// Câu trả lời đã được máy chủ kiểm tra trọn vẹn (giá, giờ, nguồn) rồi mới gửi về, nên đây chỉ là hiệu ứng hiển thị:
// chữ hiện theo từng cụm từ, tối đa khoảng 1,8 giây dù câu trả lời dài; bấm vào câu trả lời hoặc nhấn Esc để hiện ngay.
const BLOCKS = 'p, li, h3, h4, section, ul, ol';
function reveal(box, body, extras) {
  const show = e => { e.classList.remove('rv-wait'); e.classList.add('rv-in'); };
  const items = [];
  const walker = document.createTreeWalker(body, NodeFilter.SHOW_TEXT);
  for (let n = walker.nextNode(); n; n = walker.nextNode()) if (n.data) items.push({ n, full: n.data });
  const total = items.reduce((s, it) => s + it.full.length, 0);

  const userRow = box.previousElementSibling;
  let userScrolled = false, finished = false, raf = 0, i = 0, pos = 0;
  const stopFollow = () => { userScrolled = true; };
  // Giữ câu hỏi ở mép trên khi câu trả lời dài dần, không đẩy phần đầu câu trả lời ra khỏi màn hình
  function follow() {
    if (userScrolled) return;
    const lr = log.getBoundingClientRect();
    const anchor = (userRow || box).getBoundingClientRect();
    const room = anchor.top - lr.top - 16;
    const overflow = box.getBoundingClientRect().bottom - lr.bottom + 12;
    if (overflow > 0 && room > 0) log.scrollTop += Math.min(overflow, room);
    updateToEnd();
  }
  function finish() {
    if (finished) return;
    finished = true;
    cancelAnimationFrame(raf);
    for (const it of items) it.n.data = it.full;
    body.querySelectorAll('.rv-wait').forEach(show);
    extras.forEach((e, k) => { e.classList.remove('rv-wait'); e.style.setProperty('--k', k); e.classList.add('rv-after'); });
    box.removeAttribute('aria-busy');
    box.removeEventListener('click', finish);
    document.removeEventListener('keydown', onKey);
    document.removeEventListener('visibilitychange', finish);
    log.removeEventListener('wheel', stopFollow);
    log.removeEventListener('touchstart', stopFollow);
    if (activeReveal && activeReveal.finish === finish) activeReveal = null;
    follow();
    setTimeout(follow, 320);   // sau khi ghi chú và nguồn hiện xong
  }
  function onKey(e) { if (e.key === 'Escape') finish(); }

  if (reduceMotion.matches || total === 0) { finish(); return; }

  body.querySelectorAll(BLOCKS).forEach(e => e.classList.add('rv-wait'));
  extras.forEach(e => e.classList.add('rv-wait'));
  for (const it of items) it.n.data = '';
  const secs = Math.min(1.8, Math.max(0.5, total / 1500));
  const perFrame = Math.max(3, Math.ceil(total / (secs * 60)));

  function step() {
    let budget = perFrame;
    while (budget > 0 && i < items.length) {
      const it = items[i];
      if (pos === 0) {
        for (let e = it.n.parentElement; e && e !== body; e = e.parentElement)
          if (e.classList.contains('rv-wait')) show(e);
      }
      let end = Math.min(it.full.length, pos + budget);
      if (end < it.full.length) {                       // dừng ở hết một từ, không cắt giữa chữ
        const ws = it.full.slice(end).search(/\s/);
        end = ws < 0 ? it.full.length : end + ws;
      }
      budget -= end - pos;
      it.n.data = it.full.slice(0, end);
      pos = end;
      if (pos >= it.full.length) { i++; pos = 0; }
    }
    follow();
    if (i < items.length) raf = requestAnimationFrame(step); else finish();
  }

  box.setAttribute('aria-busy', 'true');
  box.addEventListener('click', finish);
  document.addEventListener('keydown', onKey);
  document.addEventListener('visibilitychange', finish);
  log.addEventListener('wheel', stopFollow, { passive: true });
  log.addEventListener('touchstart', stopFollow, { passive: true });
  activeReveal = { finish };
  raf = requestAnimationFrame(step);
}

// ---------- Tin nhắn ----------
function addUser(text) {
  const row = el('div', 'msg-user');
  row.appendChild(el('p', null, text));
  log.appendChild(row);
}
function addBotPending() {
  const box = el('article', 'msg-bot');
  box.setAttribute('aria-busy', 'true');
  const typing = el('div', 'typing');
  typing.setAttribute('role', 'status');
  const trip = el('span', 'trip');                 // chấm đi dọc tuyến đường tới điểm đến
  trip.setAttribute('aria-hidden', 'true');
  trip.appendChild(el('i'));
  const label = el('span', 'typing-text', 'Đang soạn câu trả lời');
  const time = el('span', 'typing-time');
  time.setAttribute('aria-hidden', 'true');
  typing.append(trip, label, time);
  box.appendChild(typing);
  log.appendChild(box);
  scrollToEnd();
  updateToEnd();

  const t0 = performance.now();
  const timer = setInterval(() => {
    const s = Math.floor((performance.now() - t0) / 1000);
    if (s >= 3) time.textContent = `${s} giây`;
    if (s === 12) {                                   // gọi lại Gemini khi quá tải có thể mất thêm vài giây
      label.classList.add('swap');
      setTimeout(() => { label.textContent = 'Câu trả lời dài hoặc máy chủ AI đang bận, chờ thêm chút'; label.classList.remove('swap'); }, 160);
    }
  }, 1000);
  return { box, typing, stop: () => clearInterval(timer) };
}

const ICON_COPY = 'M8 8h11v12H8zM5 16V4h11';
const ICON_OK = 'M5 12.5l4.5 4.5L19 7.5';
function svgIcon(d, cls) {
  const ns = 'http://www.w3.org/2000/svg';
  const s = document.createElementNS(ns, 'svg');
  s.setAttribute('viewBox', '0 0 24 24');
  s.setAttribute('aria-hidden', 'true');
  s.setAttribute('class', cls);
  const p = document.createElementNS(ns, 'path');
  p.setAttribute('d', d);
  s.appendChild(p);
  return s;
}
async function copyText(text) {
  if (navigator.clipboard && window.isSecureContext) { await navigator.clipboard.writeText(text); return; }
  const ta = el('textarea');                         // mở trang qua địa chỉ http không phải localhost
  ta.value = text;
  ta.setAttribute('readonly', '');
  ta.className = 'sr-only';
  document.body.appendChild(ta);
  ta.select();
  const ok = document.execCommand('copy');
  ta.remove();
  if (!ok) throw new Error('copy');
}
function copyButton(text) {
  const b = el('button', 'copy');
  b.type = 'button';
  const label = el('span', null, 'Sao chép');
  b.append(svgIcon(ICON_COPY, 'doc'), svgIcon(ICON_OK, 'ok'), label);
  let timer = 0;
  b.addEventListener('click', async e => {
    e.stopPropagation();
    try { await copyText(text); label.textContent = 'Đã chép'; b.classList.add('done'); }
    catch (_) { label.textContent = 'Không chép được, hãy bôi đen để chép'; }
    clearTimeout(timer);
    timer = setTimeout(() => { label.textContent = 'Sao chép'; b.classList.remove('done'); }, 1800);
  });
  return b;
}

// ---------- Xuất ra file PDF, Word, văn bản ----------
const ICON_DOWN = 'M12 4v11M7 10.5l5 5 5-5M5 20h14';
const DANG = { pdf: 'PDF', docx: 'Word', txt: 'Văn bản' };
// loai: 'tat-ca' (từ đầu tới lượt thứ i), 'lich-trinh' hoặc 'tra-loi' (chỉ lượt thứ i)
async function exportFile(loai, dang, i) {
  const chon = loai === 'tat-ca' ? turns.slice(0, i + 1) : turns.slice(i, i + 1);
  const messages = chon.flatMap(t => [{ role: 'user', content: t.hoi }, { role: 'assistant', content: t.dap, sources: t.nguon }]);
  let res;
  try {
    res = await fetch('/api/xuat', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ dang, loai, tieuDe: convTitle.textContent, messages })
    });
  } catch (_) { throw new Error('Không kết nối được tới máy chủ. Thử lại sau ít phút.'); }
  if (!res.ok) {
    let msg = res.status === 429 ? 'Bạn tải quá nhanh. Chờ một phút rồi thử lại.' : res.status === 413 ? 'Cuộc trò chuyện quá dài để xuất một lần.' : 'Chưa tạo được file. Thử lại sau ít phút.';
    try { const err = await res.json(); if (err.error) msg = err.error; } catch (_) {}
    throw new Error(msg);
  }
  const ten = (res.headers.get('Content-Disposition') || '').match(/filename=([^;]+)/);
  const a = el('a');
  a.href = URL.createObjectURL(await res.blob());
  a.download = ten ? ten[1].replace(/"/g, '') : 'travelowkey.' + dang;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(a.href), 60000);
}
// Hàng nút chọn dạng file. dang: dạng đứng đầu là dạng khách muốn
function exportButtons(loai, dang, index) {
  const row = el('div', 'export');
  const msg = el('span', 'export-msg');
  msg.setAttribute('role', 'status');
  const run = async d => {
    if (row.dataset.busy) return;
    row.dataset.busy = '1';
    msg.textContent = `Đang tạo file ${DANG[d]}`;
    try { await exportFile(loai, d, index()); msg.textContent = `Đã tải file ${DANG[d]}`; }
    catch (e) { msg.textContent = e.message; }
    delete row.dataset.busy;
  };
  dang.forEach((d, k) => {
    const b = el('button', 'export-btn' + (k === 0 ? ' first' : ''), DANG[d]);
    b.type = 'button';
    b.setAttribute('aria-label', `Tải file ${DANG[d]}`);
    b.prepend(svgIcon(ICON_DOWN, 'ic'));
    b.addEventListener('click', e => { e.stopPropagation(); run(d); });
    row.appendChild(b);
  });
  row.appendChild(msg);
  row.start = () => run(dang[0]);
  return row;
}
function exportToggle(loai, index) {                 // nút "Tải về" dưới câu trả lời, bấm vào mới hiện các dạng file
  const b = el('button', 'copy');
  b.type = 'button';
  b.setAttribute('aria-expanded', 'false');
  b.append(svgIcon(ICON_DOWN, 'doc'), el('span', null, loai === 'lich-trinh' ? 'Tải lịch trình' : 'Tải về'));
  let row = null;
  b.addEventListener('click', e => {
    e.stopPropagation();
    if (row) { row.remove(); row = null; }
    else { row = exportButtons(loai, ['pdf', 'docx', 'txt'], index); b.parentElement.after(row); row.scrollIntoView({ block: 'nearest', behavior: reduceMotion.matches ? 'auto' : 'smooth' }); }
    b.setAttribute('aria-expanded', row ? 'true' : 'false');
  });
  return b;
}
// Nút ở thanh trên: tải cả cuộc trò chuyện
const exportAll = document.getElementById('exportAll');
const exportMenu = document.getElementById('exportMenu');
function setExportMenu(open) {
  exportMenu.hidden = !open;
  exportAll.setAttribute('aria-expanded', open ? 'true' : 'false');
  if (open) { exportMenu.replaceChildren(el('p', null, 'Tải cả cuộc trò chuyện'), exportButtons('tat-ca', ['pdf', 'docx', 'txt'], () => turns.length - 1)); exportMenu.querySelector('button').focus(); }
}
const showExportAll = () => { exportAll.hidden = turns.length === 0; if (!turns.length) setExportMenu(false); };
exportAll.addEventListener('click', () => setExportMenu(exportMenu.hidden));
exportMenu.addEventListener('keydown', e => { if (e.key === 'Escape') { e.stopPropagation(); setExportMenu(false); exportAll.focus(); } });
document.addEventListener('click', e => { if (!exportMenu.hidden && !exportMenu.contains(e.target) && !exportAll.contains(e.target)) setExportMenu(false); });

function fillBot(box, data, animate = true, hoi = '') {
  box.textContent = '';
  const reply = clean(data.reply || '');
  const { body, extras } = renderAnswer(reply);
  box.appendChild(body);
  const xuat = data.xuat;
  const coNoiDung = !data.loi && !(xuat && xuat.lenh);
  if (coNoiDung) { turns.push({ hoi, dap: data.reply || '', nguon: data.sources || null }); showExportAll(); }
  const viTri = turns.length - 1 - (xuat ? xuat.lui : 0);
  const links = Array.isArray(data.sources) ? data.sources : [];
  const places = links.filter(s => s.banDo), credits = links.filter(s => !s.banDo);
  dayRoutes(body, places);
  const rest = eateryLinks(body, places);
  if (rest.length) extras.unshift(mapLinks(rest));
  if (credits.length) {
    let foot = extras.find(e => e.classList.contains('foot'));
    if (!foot) { foot = el('div', 'foot'); extras.push(foot); }
    foot.appendChild(sourceLinks(credits));
  }
  const actions = el('div', 'actions');
  if (!xuat || !xuat.lenh) actions.appendChild(copyButton(reply));
  let nut = null;
  if (xuat && xuat.dang.length && viTri >= 0) { nut = exportButtons(xuat.loai, xuat.dang, () => viTri); extras.push(nut); }
  else if (coNoiDung) actions.appendChild(exportToggle(body.querySelector('.stops > li') ? 'lich-trinh' : 'tra-loi', () => viTri));
  const u = data.usage;
  if (u) {
    usageEl.textContent = `Câu trả lời gần nhất: ${num(u.promptTokens + u.completionTokens)} token (vào ${num(u.promptTokens)}, ra ${num(u.completionTokens)})${costText(u.costUsd, u)}. ` +
      `Cả cuộc trò chuyện: ${num(u.sessionTokens)} token${costText(u.sessionCostUsd, u)}.`;
  }
  if (actions.children.length) extras.push(actions);
  for (const e of extras) box.appendChild(e);
  if (animate) reveal(box, body, extras);
  if (animate && nut && xuat.tuTai) nut.start();
}
function failBot(box, text) {
  box.textContent = '';
  box.removeAttribute('aria-busy');
  box.appendChild(el('p', 'error', text));
  box.scrollIntoView({ block: 'nearest', behavior: reduceMotion.matches ? 'auto' : 'smooth' });
}

// ---------- Màn hình chào ----------
const SUGGESTIONS = [
  ['Lên lịch trình 3 ngày ở Đà Lạt', 'Chia sẵn sáng, chiều, tối', SLOTS['cả ngày'][1]],
  ['Tháng 12 đi đâu trong nước?', 'Chọn nơi theo mùa đẹp nhất', SLOTS['trưa'][1]],
  ['Loanh quanh Hà Đông có quán ăn nào?', 'Tên, địa chỉ và vị trí trên bản đồ', ICON_PIN],
  ['Đi Phú Quốc nên ở khu nào?', 'So sánh các khu lưu trú', 'M3 19V6M3 16h18v3M21 16v-2.5a3 3 0 0 0-3-3h-7V16M7 10.2a1.8 1.8 0 1 0 0 3.6 1.8 1.8 0 0 0 0-3.6z'],
  ['Đi Nhật Bản nên đi đâu?', 'Điểm đến ở nước ngoài', 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zM3 12h18M12 3c2.5 2.5 3.8 5.5 3.8 9s-1.3 6.5-3.8 9c-2.5-2.5-3.8-5.5-3.8-9S9.5 5.5 12 3z'],
  ['Nên đi Đà Lạt hay Sa Pa?', 'So sánh để dễ quyết định', 'M12 4v16M8 20h8M5 7h14M5 7l-2.5 6a2.7 2.7 0 0 0 5 0zM19 7l-2.5 6a2.7 2.7 0 0 0 5 0z'],
];
function showWelcome() {
  const w = el('section', 'welcome intro');
  const hero = el('div', 'hero');
  hero.appendChild(document.getElementById('heroArt').content.cloneNode(true));
  const text = el('div', 'hero-text');
  text.appendChild(el('h1', null, 'Bạn định đi đâu?'));
  text.appendChild(el('p', 'lead', 'Gợi ý từ 1.500 địa điểm, 959 món ăn ở 235 điểm đến và 19.537 quán ăn, cà phê trong nước.'));
  hero.appendChild(text);
  w.appendChild(hero);
  w.appendChild(el('h2', 'ask-title', 'Thử một câu hỏi'));
  const ul = el('ul', 'cards');
  SUGGESTIONS.forEach(([q, sub, icon], i) => {
    const li = el('li');
    li.style.setProperty('--i', i);
    const b = el('button', 'suggest');
    b.type = 'button';
    const tile = el('span', 'tile');
    tile.appendChild(svgIcon(icon, 'ic'));
    const t = el('span', null, q);
    t.appendChild(el('small', null, sub));
    b.append(tile, t);
    b.addEventListener('click', () => send(q, li));
    li.appendChild(b);
    ul.appendChild(li);
  });
  w.appendChild(ul);
  log.appendChild(w);
  document.body.classList.add('at-welcome');
  convTitle.textContent = 'Travelowkey';
  log.scrollTop = 0;
  updateToEnd();
}

// ---------- Gửi câu hỏi ----------
function launch() {                                  // máy bay giấy bay đi khi gửi
  sendBtn.classList.remove('fly');
  void sendBtn.offsetWidth;
  sendBtn.classList.add('fly');
}
async function send(text, pickedLi) {
  text = (text || '').trim();
  if (!text || busy) return;
  if (activeReveal) activeReveal.finish();
  busy = true;
  sendBtn.disabled = true;
  launch();
  input.value = '';
  updateInput();

  const req = fetch('/api/chat', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ message: text, sessionToken })
  });
  req.catch(() => {});                               // lỗi được xử lý ở khối try bên dưới

  const welcome = log.querySelector('.welcome');
  if (welcome) {
    if (pickedLi) { pickedLi.classList.add('picked'); await wait(140); }
    await leave(welcome, 180);
    welcome.remove();
    document.body.classList.remove('at-welcome');
    convTitle.textContent = text;
  }
  addUser(text);
  const pending = addBotPending();

  try {
    const res = await req;
    let data = null, msg = null;
    if (res.ok) data = await res.json();
    else {
      msg = res.status === 429 ? 'Bạn gửi quá nhanh. Chờ vài giây rồi gửi lại.' : 'Máy chủ báo lỗi. Gửi lại câu hỏi sau ít phút.';
      try { const err = await res.json(); if (err.error) msg = err.error; } catch (_) {}
    }
    pending.stop();
    await leave(pending.typing, 150);
    if (data) { sessionToken = data.sessionToken; fillBot(pending.box, data, true, text); loadHistory(); }
    else failBot(pending.box, msg);
  } catch (_) {
    pending.stop();
    failBot(pending.box, ['localhost', '127.0.0.1'].includes(location.hostname)
      ? 'Không kết nối được tới máy chủ. Kiểm tra cửa sổ chạy chatbot còn mở rồi gửi lại.'
      : 'Không kết nối được tới máy chủ. Kiểm tra mạng rồi gửi lại.');
  } finally {
    busy = false;
    sendBtn.disabled = false;
    if (wide.matches) input.focus({ preventScroll: true });   // điện thoại: không bật bàn phím che câu trả lời
  }
}

// ---------- Ô nhập ----------
function updateInput() {
  input.style.height = 'auto';
  input.style.height = Math.min(input.scrollHeight, 168) + 'px';
  const n = input.value.length;
  countEl.textContent = n >= 400 ? `${n}/${MAX_LEN}` : '';
  countEl.classList.toggle('near', n >= 480);
}
input.addEventListener('input', updateInput);
input.addEventListener('keydown', e => {
  if (e.key === 'Enter' && !e.shiftKey && !e.isComposing && e.keyCode !== 229) {
    e.preventDefault();
    send(input.value);
  }
});
form.addEventListener('submit', e => { e.preventDefault(); send(input.value); });

async function startNew() {
  if (busy) return;
  busy = true;
  if (activeReveal) activeReveal.finish();
  sessionToken = null;
  usageEl.textContent = 'Cuộc trò chuyện này chưa dùng token.';
  markCurrent();
  if (log.children.length && !log.querySelector('.welcome')) await leave([...log.children], 170);
  log.textContent = '';
  turns = [];
  showExportAll();
  showWelcome();
  busy = false;
  if (wide.matches) input.focus();
}
document.getElementById('newChat').addEventListener('click', () => { setMenu(false); startNew(); });
document.getElementById('newChatTop').addEventListener('click', startNew);

// ---------- Lịch sử trò chuyện ----------
const ICON_TRASH = 'M5 7h14M10 7V4.5h4V7M7 7l1 12.5h8L17 7M10.5 10.5v5.5M13.5 10.5v5.5';
const dayOf = s => Date.UTC(+s.slice(0, 4), +s.slice(5, 7) - 1, +s.slice(8, 10)) / 864e5;
function groupName(updatedAt, now) {
  const d = dayOf(now) - dayOf(updatedAt);
  return d <= 0 ? 'Hôm nay' : d === 1 ? 'Hôm qua' : d <= 7 ? '7 ngày qua' : 'Cũ hơn';
}
function markCurrent() {
  for (const b of historyList.querySelectorAll('.h-open')) {
    if (b.dataset.id === sessionToken) { b.setAttribute('aria-current', 'true'); convTitle.textContent = b.title; } else b.removeAttribute('aria-current');
  }
}
let listSeq = 0;
async function loadHistory() {
  const seq = ++listSeq;
  try {
    const res = await fetch('/api/conversations');
    if (!res.ok) throw new Error(res.status);
    const data = await res.json();
    if (seq === listSeq) { historyMsg.textContent = ''; renderHistory(data); }
  } catch (_) {
    if (seq === listSeq) historyMsg.textContent = 'Không tải được lịch sử. Tải lại trang để thử lại.';
  }
}
function renderHistory({ conversations, now }) {
  historyList.textContent = '';
  clearBtn.hidden = conversations.length === 0;
  if (!conversations.length) {
    historyList.appendChild(el('p', 'history-empty', 'Chưa có cuộc trò chuyện nào. Gửi câu hỏi đầu tiên, nó sẽ được lưu ở đây.'));
    return;
  }
  let group = '', ul = null;
  for (const c of conversations) {
    const g = groupName(c.updatedAt, now);
    if (g !== group) {
      group = g;
      historyList.appendChild(el('p', 'h-group', g));
      ul = el('ul');
      historyList.appendChild(ul);
    }
    const li = el('li');
    const open = el('button', 'h-open', c.title);
    open.type = 'button';
    open.dataset.id = c.id;
    open.title = c.title;
    open.addEventListener('click', () => openConversation(c.id));
    const del = el('button', 'h-del');
    del.type = 'button';
    del.setAttribute('aria-label', 'Xóa cuộc trò chuyện: ' + c.title);
    del.title = 'Xóa';
    del.appendChild(svgIcon(ICON_TRASH, 'trash'));
    del.addEventListener('click', () => askDelete(li, c));
    li.append(open, del);
    ul.appendChild(li);
  }
  markCurrent();
}
// Hỏi lại ngay tại chỗ trước khi xóa, vì xóa rồi không lấy lại được
function askDelete(li, c) {
  const kept = [...li.children];
  const box = el('div', 'h-confirm');
  const yes = el('button', 'h-yes', 'Xóa'), no = el('button', null, 'Giữ lại');
  yes.type = no.type = 'button';
  yes.setAttribute('aria-label', 'Xóa hẳn: ' + c.title);
  const cancel = () => { li.replaceChildren(...kept); kept[1].focus(); };
  no.addEventListener('click', cancel);
  box.addEventListener('keydown', e => { if (e.key === 'Escape') { e.preventDefault(); cancel(); } });
  yes.addEventListener('click', () => removeHistory(c.id));
  box.append(el('span', null, 'Xóa cuộc này?'), yes, no);
  li.replaceChildren(box);
  no.focus();
}
async function removeHistory(id) {
  if (busy) { historyMsg.textContent = 'Chờ trả lời xong rồi xóa.'; return; }
  try {
    const res = await fetch('/api/conversations' + (id ? '/' + encodeURIComponent(id) : ''), { method: 'DELETE' });
    if (!res.ok && res.status !== 404) throw new Error(res.status);
    if (sessionToken && (!id || id === sessionToken)) await startNew();
    await loadHistory();
  } catch (_) { historyMsg.textContent = 'Chưa xóa được. Thử lại sau ít phút.'; }
}
let clearTimer = 0;
function resetClear() { clearTimeout(clearTimer); clearBtn.classList.remove('armed'); clearBtn.textContent = 'Xóa tất cả lịch sử'; }
clearBtn.addEventListener('click', () => {
  if (clearBtn.classList.contains('armed')) { resetClear(); removeHistory(null); return; }
  clearBtn.classList.add('armed');
  clearBtn.textContent = 'Bấm lần nữa để xóa tất cả';
  clearTimer = setTimeout(resetClear, 5000);
});
async function openConversation(id) {
  if (busy) { historyMsg.textContent = 'Chờ trả lời xong rồi mở cuộc khác.'; return; }
  if (id === sessionToken) { setMenu(false); return; }
  if (activeReveal) activeReveal.finish();
  busy = true;
  try {
    const res = await fetch('/api/conversations/' + encodeURIComponent(id));
    if (res.status === 404) { await loadHistory(); historyMsg.textContent = 'Cuộc trò chuyện này đã bị xóa.'; return; }
    if (!res.ok) throw new Error(res.status);
    const c = await res.json();
    await leave([...log.children], 170);
    log.textContent = '';
    document.body.classList.remove('at-welcome');
    turns = [];
    showExportAll();
    let hoi = '';
    for (const m of c.messages) {
      if (m.role === 'user') { addUser(m.content); hoi = m.content; continue; }
      const box = el('article', 'msg-bot');
      fillBot(box, { reply: m.content, sources: m.sources, xuat: m.xuat }, false, hoi);
      log.appendChild(box);
    }
    sessionToken = c.id;
    usageEl.textContent = c.tokens ? `Cả cuộc trò chuyện: ${num(c.tokens)} token.` : 'Cuộc trò chuyện này chưa dùng token.';
    historyMsg.textContent = '';
    markCurrent();
    setMenu(false);
    scrollToEnd(false);
    updateToEnd();
    if (wide.matches) input.focus({ preventScroll: true });
  } catch (_) { historyMsg.textContent = 'Không mở được cuộc trò chuyện. Tải lại trang rồi thử lại.'; }
  finally { busy = false; }
}

// ---------- Phiên bản: bản Windows cũ thì gợi ý tải bản mới, trang web thì có đường tới trang tải ----------
async function checkVersion() {
  try {
    const res = await fetch('/api/phien-ban');
    if (!res.ok) return;
    const v = await res.json();
    document.getElementById('phienBan').textContent = `Phiên bản ${v.hienTai}.`;
    document.getElementById('taiVe').hidden = v.banWindows || !v.moiNhat;   // chưa phát hành bản nào thì chưa có gì để tải
    if (!v.coBanMoi || !/^https:\/\//.test(v.trangTai) || sessionStorage.getItem('deSau') === v.moiNhat) return;
    document.getElementById('updateText').textContent = `Đã có bản ${v.moiNhat}, bạn đang dùng bản ${v.hienTai}. Key và lịch sử trò chuyện vẫn được giữ lại.`;
    document.getElementById('updateLink').href = v.trangTai;
    const bar = document.getElementById('update');
    bar.hidden = false;
    document.getElementById('updateLater').addEventListener('click', () => { bar.hidden = true; sessionStorage.setItem('deSau', v.moiNhat); });
  } catch (_) { /* không có mạng thì thôi, chatbot vẫn dùng được */ }
}

showWelcome();
loadHistory();
checkVersion();
if (wide.matches) input.focus();
