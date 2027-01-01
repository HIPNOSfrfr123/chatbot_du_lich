-- Các truy vấn mẫu chatbot dùng (chạy được trên du_lich.db)

-- Q1. Tháng 12 nên đi đâu trong nước? (điểm đến "rất nên đi")
SELECT d.ten, d.vung, t.ghi_chu
FROM thang_du_lich t JOIN diem_den d ON d.diem_den_id = t.diem_den_id
WHERE t.thang = 12 AND t.muc_do = 3 AND d.pham_vi = 'trong_nuoc'
ORDER BY d.ten;

-- Q2. Địa điểm tham quan ở Đà Lạt theo mức ưu tiên và khu vực (đầu vào cho xếp lịch trình)
SELECT x.ten, x.khu_vuc, x.thoi_luong_gio, x.buoi, x.uu_tien, x.ngoai_thanh
FROM dia_diem x JOIN diem_den d ON d.diem_den_id = x.diem_den_id
WHERE d.ma = 'da_lat'
ORDER BY x.uu_tien, x.khu_vuc;

-- Q3. Món nên thử ở Hội An
SELECT m.ten, m.loai, m.mo_ta, m.goi_y_noi_an
FROM mon_an m JOIN diem_den d ON d.diem_den_id = m.diem_den_id
WHERE d.ma = 'hoi_an';

-- Q4. Nơi ở tiết kiệm (mức giá 1) ở các điểm đến miền Bắc
SELECT d.ten, l.khu_vuc, l.loai_hinh, l.phu_hop
FROM luu_tru l JOIN diem_den d ON d.diem_den_id = l.diem_den_id
WHERE l.muc_gia = 1 AND d.vung = 'Miền Bắc'
ORDER BY d.ten;

-- Q5. Điểm đến nước ngoài có biển, rất nên đi vào tháng 7
SELECT d.ten, d.quoc_gia, t.ghi_chu
FROM diem_den d JOIN thang_du_lich t ON t.diem_den_id = d.diem_den_id
WHERE d.pham_vi = 'nuoc_ngoai' AND d.loai_hinh LIKE '%bien%' AND t.thang = 7 AND t.muc_do = 3;

-- Q6. Nhận diện điểm đến từ cách gọi của khách ("sai gon")
SELECT d.ten FROM ten_goi_khac a JOIN diem_den d ON d.diem_den_id = a.diem_den_id WHERE a.cach_goi = 'Sài Gòn';

-- Q7. Tổng thời gian tham quan gợi ý mỗi điểm đến (để ước lượng số ngày)
SELECT d.ten, ROUND(SUM(x.thoi_luong_gio), 1) AS tong_gio, d.so_ngay_tu, d.so_ngay_den
FROM diem_den d JOIN dia_diem x ON x.diem_den_id = d.diem_den_id
GROUP BY d.diem_den_id ORDER BY tong_gio DESC LIMIT 5;

-- Q8. Ghi công nguồn: điểm đến lấy từ nguồn giấy phép mở (Wikivoyage, CC BY-SA) kèm đường dẫn trang gốc
SELECT d.ten, d.quoc_gia, n.giay_phep, d.nguon_url
FROM diem_den d JOIN nguon_du_lieu n ON n.nguon_id = d.nguon_id
WHERE n.loai = 'giay_phep_mo' ORDER BY d.pham_vi, d.ten;

-- Q9. Cửa hàng lặn, tour, spa ở Ko Tao kèm điện thoại, giờ, giá (Wikivoyage bản 12/2026, mục mới sửa xếp trước; có thể đã thay đổi)
SELECT c.ten, c.khu_vuc, c.dien_thoai, c.gio_mo_cua, c.gia, c.ngay_cap_nhat, c.nguon_url
FROM co_so_tham_khao c JOIN diem_den d ON d.diem_den_id = c.diem_den_id
WHERE d.ma = 'ko_tao' AND c.loai = 'hoat_dong' ORDER BY c.ngay_cap_nhat IS NULL, c.ngay_cap_nhat DESC, c.ten LIMIT 10;

-- Q10. Số cơ sở tham khảo theo loại ở mỗi quốc gia (10 quốc gia nhiều nhất)
SELECT d.quoc_gia, COUNT(*) AS so_co_so,
       SUM(c.loai = 'an_uong') AS an_uong, SUM(c.loai = 'luu_tru') AS luu_tru, SUM(c.loai = 'hoat_dong') AS hoat_dong
FROM co_so_tham_khao c JOIN diem_den d ON d.diem_den_id = c.diem_den_id
GROUP BY d.quoc_gia ORDER BY so_co_so DESC LIMIT 10;

-- Q11. Nguồn và giấy phép của từng địa điểm tham quan (mỗi dòng dia_diem có nguồn riêng)
SELECT n.nguon_id, n.ten AS nguon, n.giay_phep, COUNT(*) AS so_dia_diem, SUM(dd.nguon_url IS NOT NULL) AS co_duong_dan
FROM dia_diem dd JOIN nguon_du_lieu n ON n.nguon_id = dd.nguon_id
GROUP BY n.nguon_id ORDER BY n.nguon_id;

-- Q12. 34 tỉnh, thành sau sáp nhập kèm tỉnh cũ gộp vào và các điểm đến thuộc tỉnh
SELECT t.ten, t.gom_tinh_cu, GROUP_CONCAT(d.ten, ', ') AS diem_den
FROM tinh_thanh t LEFT JOIN tinh_thanh_diem_den x ON x.tinh_id = t.tinh_id LEFT JOIN diem_den d ON d.diem_den_id = x.diem_den_id
GROUP BY t.tinh_id ORDER BY t.tinh_id;

-- Q13. Số địa điểm theo nguồn (nguồn 6: cẩm nang 34 tỉnh thành, chưa kiểm chứng từng điểm)
SELECT n.nguon_id, n.ten, COUNT(*) AS so_dia_diem
FROM dia_diem a JOIN nguon_du_lieu n ON n.nguon_id = a.nguon_id GROUP BY n.nguon_id, n.ten;
