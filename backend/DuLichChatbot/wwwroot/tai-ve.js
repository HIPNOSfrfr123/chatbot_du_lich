// Trang tải: điền số phiên bản, dung lượng và danh sách thay đổi. Không lấy được thì nút tải vẫn dẫn tới bản mới nhất.
(async () => {
  try {
    const res = await fetch('/api/phien-ban');
    if (!res.ok) return;
    const d = await res.json();
    if (!d.moiNhat) return;
    const ngay = s => s.split('-').reverse().join('/');
    document.getElementById('taiChu').textContent = 'Tải bản ' + d.moiNhat;
    document.getElementById('thongTin').textContent =
      `${Math.round(d.dungLuongMB)} MB, phát hành ${ngay(d.lichSu[0].ngay)}. Windows 10 hoặc 11, 64-bit. Cần có mạng khi dùng.`;
    const box = document.getElementById('lichSu');
    for (const b of d.lichSu) {
      const sec = document.createElement('article');
      const h = document.createElement('h3');
      h.textContent = 'Bản ' + b.phienBan;
      const t = document.createElement('span');
      t.textContent = ngay(b.ngay);
      h.append(t);
      const ul = document.createElement('ul');
      for (const m of b.diemMoi) { const li = document.createElement('li'); li.textContent = m; ul.append(li); }
      sec.append(h, ul);
      box.append(sec);
    }
    document.getElementById('moi').hidden = false;
  } catch (_) { /* giữ nội dung có sẵn */ }
})();
