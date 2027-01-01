// Trang tải: điền số phiên bản và dung lượng. Không lấy được thì nút tải vẫn dẫn tới bản mới nhất.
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
  } catch (_) { /* giữ nội dung có sẵn */ }
})();
