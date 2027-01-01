// Nền sáng hoặc tối. Chưa chọn thì theo cài đặt của máy; đã bấm nút thì nhớ lựa chọn trên trình duyệt này.
// Nạp trong <head>, trước style.css, để trang không nháy sai màu lúc mở.
(() => {
  const KHOA = 'nen';
  const may = window.matchMedia('(prefers-color-scheme: dark)');
  const goc = document.documentElement;
  const daChon = () => {
    try { const v = localStorage.getItem(KHOA); return v === 'toi' || v === 'sang' ? v : null; } catch (_) { return null; }
  };
  let chon = daChon();

  const apDung = () => {
    const toi = chon ? chon === 'toi' : may.matches;
    goc.dataset.nen = toi ? 'toi' : 'sang';
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', toi ? '#0e1a20' : '#ffffff');
    const nhan = toi ? 'Chuyển sang nền sáng' : 'Chuyển sang nền tối';
    for (const b of document.querySelectorAll('.doi-nen')) { b.setAttribute('aria-label', nhan); b.title = nhan; }
  };

  apDung();
  may.addEventListener('change', apDung);
  window.addEventListener('storage', e => { if (e.key === KHOA || e.key === null) { chon = daChon(); apDung(); } });
  document.addEventListener('DOMContentLoaded', () => {
    for (const b of document.querySelectorAll('.doi-nen')) {
      b.addEventListener('click', () => {
        chon = goc.dataset.nen === 'toi' ? 'sang' : 'toi';
        try { localStorage.setItem(KHOA, chon); } catch (_) { /* trình duyệt chặn lưu thì chỉ đổi cho lần mở này */ }
        apDung();
      });
    }
    apDung();
  });
})();
