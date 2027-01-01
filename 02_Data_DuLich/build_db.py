# -*- coding: utf-8 -*-
"""Dựng du_lich.db từ schema.sql và các file CSV, rồi chạy kiểm tra dữ liệu.
Chạy: python build_db.py"""
import csv, os, sqlite3, sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "tools"))
from loc_dien_thoai import loc as loc_dien_thoai

BASE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(BASE, "du_lich.db")
TABLES = ["nguon_du_lieu", "diem_den", "dia_diem", "mon_an", "luu_tru", "thang_du_lich", "ten_goi_khac", "tai_lieu",
          "co_so_tham_khao", "tinh_thanh", "tinh_thanh_diem_den", "toa_do_diem_den", "vung_khi_hau", "so_khan_cap", "co_so_ho_tro", "quan_an", "khu_vuc", "chat_sessions", "chat_messages"]


def load(con, table):
    path = os.path.join(BASE, "csv", table + ".csv")
    with open(path, newline="", encoding="utf-8-sig") as f:
        rows = list(csv.DictReader(f))
    if not rows:
        return 0
    cols = list(rows[0].keys())
    con.executemany(f"INSERT INTO {table} ({','.join(cols)}) VALUES ({','.join('?' * len(cols))})",
                    [[None if r[c] == "" else r[c] for c in cols] for r in rows])
    return len(rows)


def main():
    if os.path.exists(DB):
        os.remove(DB)
    con = sqlite3.connect(DB)
    con.execute("PRAGMA foreign_keys = ON")
    con.executescript(open(os.path.join(BASE, "schema.sql"), encoding="utf-8").read())
    errors, warns = [], []
    try:
        for t in TABLES:
            load(con, t)
    except sqlite3.Error as e:
        print("LỖI khi nạp dữ liệu:", e); sys.exit(1)
    con.commit()

    q = lambda sql: con.execute(sql).fetchall()
    def need(cond, msg): (None if cond else errors.append(msg))
    def warn(cond, msg): (None if cond else warns.append(msg))

    need(not q("PRAGMA foreign_key_check"), "Có khóa ngoại không hợp lệ")
    bad = q("SELECT diem_den_id, COUNT(*) FROM thang_du_lich GROUP BY diem_den_id HAVING COUNT(*) <> 12")
    need(not bad, f"Điểm đến không đủ 12 tháng: {bad}")
    bad = q("SELECT d.ten FROM diem_den d LEFT JOIN dia_diem x ON x.diem_den_id = d.diem_den_id GROUP BY d.diem_den_id HAVING COUNT(x.dia_diem_id) < 3")
    need(not bad, f"Điểm đến có ít hơn 3 địa điểm tham quan: {bad}")
    bad = q("SELECT d.ten FROM diem_den d LEFT JOIN mon_an x ON x.diem_den_id = d.diem_den_id GROUP BY d.diem_den_id HAVING COUNT(x.mon_an_id) < 2")
    need(not bad, f"Điểm đến có ít hơn 2 món ăn: {bad}")
    bad = q("SELECT d.ten FROM diem_den d LEFT JOIN luu_tru x ON x.diem_den_id = d.diem_den_id GROUP BY d.diem_den_id HAVING COUNT(x.luu_tru_id) < 2")
    need(not bad, f"Điểm đến có ít hơn 2 khu lưu trú: {bad}")
    bad = q("SELECT d.ten FROM diem_den d WHERE NOT EXISTS (SELECT 1 FROM thang_du_lich t WHERE t.diem_den_id = d.diem_den_id AND t.muc_do = 3)")
    need(not bad, f"Điểm đến không có tháng nào 'rất nên đi': {bad}")
    bad = q("SELECT d.ten FROM diem_den d WHERE NOT EXISTS (SELECT 1 FROM dia_diem x WHERE x.diem_den_id = d.diem_den_id AND x.uu_tien = 1)")
    need(not bad, f"Điểm đến không có địa điểm ưu tiên 1: {bad}")
    # Dữ liệu nhóm tự biên soạn không ghi giá tiền cụ thể (chỉ mức chi phí tương đối).
    # Riêng dữ liệu Wikivoyage 2016 (nguon_id = 3) giữ nguyên giá, giờ mở cửa, điện thoại theo yêu cầu, luôn kèm ngày cập nhật.
    import re
    money = re.compile(r"\d[\d.,]*\s*(đ|đồng|vnđ|usd|\$|baht|yên|won|sgd|ringgit)\b", re.I)
    # Dòng lấy từ Wikivoyage bản 2026 (nguon_id 2, 4) chỉ được có giá khi kèm nhãn ngày "(Wikivoyage ..." trong ngoặc vuông.
    sql = {("dia_diem", "mo_ta"): "SELECT mo_ta FROM dia_diem WHERE nguon_id IN (1, 6) OR (nguon_id IN (2, 4) AND mo_ta NOT LIKE '%(Wikivoyage%')",
           ("tai_lieu", "noi_dung"): "SELECT noi_dung FROM tai_lieu WHERE nguon_id IN (1, 6) OR (nguon_id IN (2, 4) AND noi_dung NOT LIKE '%(Wikivoyage%')"}
    for table, col in [("dia_diem", "mo_ta"), ("dia_diem", "luu_y"), ("mon_an", "mo_ta"), ("luu_tru", "mo_ta"), ("tai_lieu", "noi_dung"), ("diem_den", "luu_y")]:
        rows = q(sql.get((table, col), f"SELECT {col} FROM {table} WHERE {col} IS NOT NULL"))
        hits = [r[0] for r in rows if r[0] and money.search(r[0])]
        need(not hits, f"{table}.{col} có giá tiền cụ thể: {hits[:2]}")
    bad = q("SELECT ten FROM co_so_tham_khao WHERE nguon_url IS NULL OR nguon_url = '' OR nguon_id <> 3")
    need(not bad, f"Cơ sở tham khảo thiếu nguồn: {bad[:3]}")
    bad = [r[:2] for r in q("SELECT c.ten, c.dien_thoai, d.ma FROM co_so_tham_khao c JOIN diem_den d USING (diem_den_id) "
                          "WHERE d.pham_vi = 'trong_nuoc' AND c.dien_thoai IS NOT NULL") if loc_dien_thoai(r[1], r[2]) != r[1]]
    need(not bad, f"Số điện thoại trong nước sai định dạng hiện nay (mã vùng cũ, thiếu số): {bad[:3]}")
    bad = q("SELECT DISTINCT quoc_gia FROM diem_den WHERE quoc_gia NOT IN (SELECT quoc_gia FROM so_khan_cap)")
    need(not bad, f"Quốc gia chưa có số khẩn cấp: {bad}")
    bad = q("SELECT ten FROM diem_den d WHERE NOT EXISTS (SELECT 1 FROM co_so_ho_tro h WHERE h.diem_den_id = d.diem_den_id AND h.loai = 'benh_vien')")
    need(not bad, f"Điểm đến chưa có bệnh viện: {bad}")
    bad = q("SELECT ten FROM co_so_ho_tro WHERE nguon_url NOT LIKE 'https://%' OR (loai IN ('dai_su_quan','lanh_su_quan','van_phong') AND nuoc_dai_dien IS NULL)"
            " OR (loai IN ('benh_vien','cong_an') AND (vi_do IS NULL OR dien_thoai IS NOT NULL))")
    need(not bad, f"Cơ sở hỗ trợ thiếu nguồn, tọa độ hoặc có điện thoại chưa đối chiếu: {bad[:3]}")
    bad = q("SELECT ten, dia_chi FROM quan_an WHERE vi_do NOT BETWEEN 8 AND 23.5 OR kinh_do NOT BETWEEN 102 AND 117.5 OR tinh NOT IN (SELECT ten FROM tinh_thanh) "
            "OR (co_so_nha = 1 AND (dia_chi IS NULL OR dia_chi LIKE 'gần %')) OR length(ten) < 3")
    need(not bad, f"Quán ăn sai tọa độ, tỉnh hoặc địa chỉ: {bad[:3]}")
    bad = [r[0] for r in q("SELECT ten || ' ' || COALESCE(dia_chi, '') FROM quan_an") if re.search(r"\d{8,}|https?:|www\.|[′″\u00d0]", r[0])]
    need(not bad, f"Quán ăn còn số điện thoại, trang web, tọa độ hoặc chữ Đ gõ sai trong tên, địa chỉ: {bad[:3]}")
    bad = q("SELECT ten FROM khu_vuc WHERE tinh NOT IN (SELECT ten FROM tinh_thanh) OR vi_do NOT BETWEEN 8 AND 23.5 OR kinh_do NOT BETWEEN 102 AND 117.5")
    need(not bad, f"Khu vực sai tỉnh hoặc tọa độ: {bad[:3]}")
    bad = q("SELECT DISTINCT quan_huyen_cu, tinh FROM quan_an a WHERE NOT EXISTS (SELECT 1 FROM khu_vuc k WHERE k.loai = 'quan_huyen_cu' AND k.ten = a.quan_huyen_cu)")
    need(not bad, f"Quận, huyện của quán chưa có trong khu_vuc: {bad[:3]}")
    # Dữ liệu từ nguồn giấy phép mở (CC BY-SA) phải có đường dẫn trang nguồn để ghi công tác giả
    bad = q("SELECT d.ten FROM diem_den d JOIN nguon_du_lieu n ON n.nguon_id = d.nguon_id WHERE n.loai = 'giay_phep_mo' AND (d.nguon_url IS NULL OR d.nguon_url = '')")
    need(not bad, f"Điểm đến từ nguồn giấy phép mở thiếu nguon_url: {bad}")
    bad = q("SELECT t.tieu_de FROM tai_lieu t JOIN nguon_du_lieu n ON n.nguon_id = t.nguon_id WHERE n.loai = 'giay_phep_mo' AND (t.nguon_url IS NULL OR t.nguon_url = '')")
    need(not bad, f"Tài liệu từ nguồn giấy phép mở thiếu nguon_url: {bad[:3]}")
    bad = q("SELECT x.ten FROM dia_diem x JOIN nguon_du_lieu n ON n.nguon_id = x.nguon_id WHERE n.loai = 'giay_phep_mo' AND (x.nguon_url IS NULL OR x.nguon_url = '')")
    need(not bad, f"Địa điểm từ nguồn giấy phép mở thiếu nguon_url: {bad[:3]}")

    # 34 tỉnh, thành phố sau sáp nhập: đủ 34, mọi điểm đến trong nước thuộc đúng một tỉnh
    need(q("SELECT COUNT(*) FROM tinh_thanh")[0][0] == 34, "Bảng tinh_thanh không đủ 34 tỉnh, thành")
    bad = q("SELECT ten FROM diem_den WHERE pham_vi = 'trong_nuoc' AND diem_den_id NOT IN (SELECT diem_den_id FROM tinh_thanh_diem_den)")
    need(not bad, f"Điểm đến trong nước chưa gắn tỉnh mới: {bad}")
    bad = q("SELECT ten FROM diem_den WHERE pham_vi = 'trong_nuoc' AND diem_den_id NOT IN (SELECT diem_den_id FROM toa_do_diem_den)")
    need(not bad, f"Điểm đến trong nước chưa có tọa độ: {bad}")

    print("== Số dòng ==")
    total = 0
    for t in TABLES:
        n = q(f"SELECT COUNT(*) FROM {t}")[0][0]; total += n
        print(f"  {t:20s} {n:5d}")
    print(f"  {'TỔNG':20s} {total:5d}")
    pv = q("SELECT pham_vi, COUNT(*) FROM diem_den GROUP BY pham_vi")
    print("== Điểm đến ==", ", ".join(f"{'trong nước' if p == 'trong_nuoc' else 'nước ngoài'}: {n}" for p, n in pv))
    print("== Theo nguồn ==", ", ".join(f"{t}: {n}" for t, n in q("SELECT n.ten, COUNT(*) FROM diem_den d JOIN nguon_du_lieu n USING (nguon_id) GROUP BY n.nguon_id")))
    print("== Địa điểm theo nguồn ==", ", ".join(f"nguồn {i}: {n}" for i, n in q("SELECT nguon_id, COUNT(*) FROM dia_diem GROUP BY nguon_id")))
    for e in errors: print("  [LỖI]", e)
    for w in [w for w in warns if w]: print("  [WARN]", w)
    print(f"\nĐã tạo: du_lich.db | {len(errors)} lỗi")
    con.close()
    sys.exit(1 if errors else 0)


if __name__ == "__main__":
    main()
