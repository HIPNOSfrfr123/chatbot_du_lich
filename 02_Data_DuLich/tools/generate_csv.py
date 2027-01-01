# -*- coding: utf-8 -*-
"""Sinh các file CSV trong 02_Data_DuLich/csv từ dữ liệu soạn sẵn (seed_trong_nuoc.py, seed_nuoc_ngoai.py: nhóm tự viết;
seed_wikivoyage.py: phỏng dịch từ Wikivoyage, CC BY-SA 4.0, xem DATA_LICENSE.md).
Chạy: python tools/generate_csv.py   (sau đó: python build_db.py)
Có thể sửa trực tiếp các file CSV; khi đó không chạy lại script này để tránh ghi đè."""
import csv, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from seed_trong_nuoc import DEST as VN
from seed_nuoc_ngoai import DEST as QT
from seed_wikivoyage import VN as WV_VN, QT as WV_QT
from seed_wikivoyage_2 import VN as WV2_VN, QT as WV2_QT
from seed_tu_viet_2 import VN as TV2_VN, QT as TV2_QT
from seed_dot3 import VN as D3_VN, QT as D3_QT
import bo_sung_traveloka
import bo_sung_tinh_thanh
import bo_sung_cam_nang
from loc_dien_thoai import loc as loc_dien_thoai

OUT = os.path.join(HERE, "..", "csv")
os.makedirs(OUT, exist_ok=True)
NGUON_TU_VIET = 1
NGUON_WIKIVOYAGE = 2


def write(name, header, rows):
    with open(os.path.join(OUT, name), "w", newline="", encoding="utf-8-sig") as f:
        w = csv.writer(f); w.writerow(header); w.writerows(rows)
    print(f"  {name:22s} {len(rows):5d} dòng")


def none(v):
    return "" if v is None else v


def main():
    # Điểm đến tự viết giữ nguyên id 1-30; điểm đến từ Wikivoyage nối tiếp phía sau
    dests = [(d, "trong_nuoc") for d in VN] + [(d, "nuoc_ngoai") for d in QT] \
        + [(d, "trong_nuoc") for d in WV_VN] + [(d, "nuoc_ngoai") for d in WV_QT] \
        + [(d, "trong_nuoc") for d in WV2_VN] + [(d, "nuoc_ngoai") for d in WV2_QT] \
        + [(d, "trong_nuoc") for d in TV2_VN] + [(d, "nuoc_ngoai") for d in TV2_QT] \
        + [(d, "trong_nuoc") for d in D3_VN] + [(d, "nuoc_ngoai") for d in D3_QT]
    # Bổ sung trong nước tháng 12/2026 (bo_sung_traveloka.py): thêm địa điểm vào điểm đến đã có và 6 điểm đến mới (id nối tiếp)
    dests = dests + bo_sung_traveloka.apply(dests)
    # Bổ sung tỉnh thành tháng 12/2026 (bo_sung_tinh_thanh.py): 29 điểm đến cho các tỉnh cũ chưa có dữ liệu (id nối tiếp)
    dests = dests + bo_sung_tinh_thanh.apply(dests)
    nguon = [(1, "Nhóm đồ án tự biên soạn", "tu_viet", "Nhóm giữ bản quyền, dùng cho mục đích học tập",
              "Tổng hợp từ kiến thức phổ thông về địa lý, văn hóa; không chép nguyên văn từ trang web. "
              "Không lưu giá vé, giá phòng, giờ mở cửa cụ thể vì thay đổi nhanh."),
             (2, "Wikivoyage tiếng Anh (en.wikivoyage.org), tác giả: các cộng tác viên Wikivoyage", "giay_phep_mo", "CC BY-SA 4.0",
              "Phỏng dịch có chỉnh sửa; đường dẫn trang nguồn ở cột nguon_url. Phần dữ liệu phái sinh phát hành cùng giấy phép CC BY-SA 4.0. "
              "Mức độ theo tháng (khi bài không nói rõ), thời lượng, buổi, ưu tiên do nhóm tự đánh giá. 29 điểm đến đợt 1, 2 đã lược bỏ giá tiền và giờ mở cửa; "
              "một số địa điểm bổ sung tháng 12/2026 (bản xuất ngày 01/12/2026) giữ giá, giờ kèm ngày trong ngoặc vuông."),
             (3, "Wikivoyage listings tiếng Anh, bản xuất dump ngày 01/12/2026 (dumps.wikimedia.org/enwikivoyage), tác giả: các cộng tác viên Wikivoyage",
              "giay_phep_mo", "CC BY-SA 4.0",
              "Địa điểm tham quan của 121 điểm đến đợt 3 (tên, mô tả, địa chỉ, giờ, giá, điện thoại kèm ngày) và bảng co_so_tham_khao. "
              "Mô tả địa điểm do nhóm phỏng dịch sang tiếng Việt (tools/dich_mo_ta_dot3.json; bản tiếng Anh gốc ở tools/seed_dot3.json); "
              "phần ghi chú '(nhóm bổ sung)' là của nhóm. "
              "Tổng quan, khí hậu, tháng nên đi, món ăn, lưu trú của các điểm đến này do nhóm tự biên soạn. Giá, giờ có thể đã thay đổi. "
              "Phần phái sinh phát hành cùng giấy phép CC BY-SA 4.0."),
             (5, "Wikivoyage listings tiếng Anh, bản xuất năm 2016 (github.com/wikivoyage/wikivoyage.github.io), tác giả: các cộng tác viên Wikivoyage",
              "giay_phep_mo", "CC BY-SA 3.0",
              "Chỉ dùng cho địa điểm tham quan của vài điểm đến đợt 3 mà bản 12/2026 không còn mục tham quan phù hợp (build_dot3.py tự chọn); "
              "mô tả do nhóm phỏng dịch sang tiếng Việt. "
              "Giá, giờ là thông tin năm 2016 hoặc cũ hơn. Phần phái sinh phát hành cùng giấy phép CC BY-SA 3.0."),
             (4, "Wikivoyage tiếng Việt (vi.wikivoyage.org), bản xuất ngày 02/12/2026, tác giả: các cộng tác viên Wikivoyage", "giay_phep_mo",
              "CC BY-SA 4.0",
              "Trích, rút gọn mô tả địa điểm (đường dẫn trang ở cột nguon_url); giữ giờ mở cửa, giá vé kèm ngày sửa đổi của bài; không lấy số điện thoại vì đối chiếu thấy không đáng tin. "
              "Phần phái sinh phát hành cùng giấy phép CC BY-SA 4.0."),
             (6, "Cẩm nang du lịch 34 tỉnh thành Việt Nam (file Word do nhóm cung cấp, 01/2027)", "tu_viet", "Dùng cho mục đích học tập",
              "Tên, mô tả ngắn lấy từ cẩm nang; loại, khu vực, thời lượng, buổi, ưu tiên và mô tả món ăn do nhóm tự đánh giá, tự viết. "
              "Nhóm đồ án xác nhận nội dung ngày 01/01/2027. Danh sách 34 tỉnh, thành theo Nghị quyết 202/2025/QH15.")]
    diem_den, dia_diem, mon_an, luu_tru, thang, alias, tai_lieu = [], [], [], [], [], [], []
    seen_alias = set()
    import json, re, unicodedata
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "ten_goi_co_dau.json"), encoding="utf-8") as fh:
        CO_DAU = json.load(fh)  # tên không dấu -> các cách viết đúng dấu ([] = bỏ tên gọi này vì trùng từ thường)

    def khong_dau(t):
        t = unicodedata.normalize("NFD", t.lower().replace("đ", "d"))
        return " ".join(re.sub(r"[^0-9a-z]+", " ", "".join(c for c in t if unicodedata.category(c) != "Mn")).split())
    mon_moi = {}
    for ma, ten, loai, mota in bo_sung_cam_nang.mon_an():
        mon_moi.setdefault(ma, []).append((ten, loai, mota))
    for i, (d, pv) in enumerate(dests, start=1):
        url = d.get("url")
        NGUON = d.get("nguon") or (NGUON_WIKIVOYAGE if url else NGUON_TU_VIET)
        diem_den.append((i, d["ma"], d["ten"], d["qg"], d["vung"], pv, d["tags"], d["mota"], d["khihau"],
                         d["ngay"][0], d["ngay"][1], d["cp"], d["dichuyen"], none(d.get("luuy")), NGUON, none(url)))
        for row in d["dd"]:
            (ten, loai, khu, mota, gio, buoi, ut, ngoai, luuy) = row[:9]
            src = row[9] if len(row) > 9 else False
            # Nguồn của từng địa điểm: mặc định theo điểm đến; dòng bổ sung có nguồn riêng (None = nhóm tự viết)
            r_nguon, r_url = (NGUON, url) if src is False else ((NGUON_TU_VIET, None) if src is None else (src["nguon"], src["url"]))
            dia_diem.append((len(dia_diem) + 1, i, ten, loai, khu, mota, gio, buoi, ut, ngoai, none(luuy), r_nguon, none(r_url)))
            tai_lieu.append((None, i, "dia_diem", f"{ten} ({d['ten']})",
                             f"{ten} thuộc điểm đến {d['ten']} ({d['qg']}), khu vực {khu}. {mota}" + (f" Lưu ý: {luuy}" if luuy else ""), r_nguon, none(r_url)))
        for (ten, loai, mota, noi) in d["mon"]:
            mon_an.append((len(mon_an) + 1, i, ten, loai, mota, none(noi)))
        for (khu, lh, ph, gia, mota) in d["o"]:
            luu_tru.append((len(luu_tru) + 1, i, khu, lh, ph, gia, mota))
        for m in range(1, 13):
            muc = 3 if m in d["nen"] else 1 if m in d["tranh"] else 2
            notes = [v for k, v in d["ghichu"].items() if m in k]
            thang.append((i, m, muc, "; ".join(notes)))
        for a in [d["ten"].lower()] + d["alias"]:
            a = a.strip().lower()
            # Tên trong nước được ghi đúng dấu, có chữ hoa ("Cửa Việt") để backend so cả dấu, không nhầm với "của Việt Nam"
            for f in CO_DAU.get(khong_dau(a), [a]):
                if f and f not in seen_alias:
                    seen_alias.add(f); alias.append((len(alias) + 1, i, f))
        # Tài liệu RAG
        tai_lieu.append((None, i, "tong_quan", f"Tổng quan {d['ten']}",
                         f"{d['ten']} ({d['qg']}, {d['vung']}): {d['mota']} Khí hậu: {d['khihau']} Di chuyển: {d['dichuyen']}"
                         + (f" Lưu ý: {d['luuy']}" if d.get('luuy') else ""), NGUON, none(url)))
        tai_lieu.append((None, i, "am_thuc", f"Ẩm thực {d['ten']}",
                         f"Món nên thử ở {d['ten']}: " + "; ".join(f"{t}: {mt}" for (t, mt) in [(m[0], m[2]) for m in d["mon"]] + [(m[0], m[2]) for m in mon_moi.get(d["ma"], [])]), NGUON, none(url)))
        tai_lieu.append((None, i, "luu_tru", f"Nơi ở tại {d['ten']}",
                         f"Khu vực lưu trú ở {d['ten']}: " + "; ".join(f"{k} ({lh}, hợp {ph}): {mt}" for (k, lh, ph, _, mt) in d["o"]), NGUON, none(url)))
        for tip in d.get("kn", []):
            tai_lieu.append((None, i, "kinh_nghiem", f"Kinh nghiệm du lịch {d['ten']}", tip, NGUON, none(url)))
    # Bổ sung từ cẩm nang 34 tỉnh thành (bo_sung_cam_nang.py): nối vào cuối các bảng để id cũ không đổi
    ma_id = {r[1]: r[0] for r in diem_den}
    ten_dd = {r[1]: (r[2], r[3]) for r in diem_den}
    for ma, ten, loai, khu, mota, gio, buoi, ut, ngoai, luuy in bo_sung_cam_nang.dia_diem():
        dia_diem.append((len(dia_diem) + 1, ma_id[ma], ten, loai, khu, mota, gio, buoi, ut, ngoai, none(luuy), bo_sung_cam_nang.NGUON, ""))
        tai_lieu.append((None, ma_id[ma], "dia_diem", f"{ten} ({ten_dd[ma][0]})",
                         f"{ten} thuộc điểm đến {ten_dd[ma][0]} ({ten_dd[ma][1]}), khu vực {khu}. {mota}" + (f" Lưu ý: {luuy}" if luuy else ""),
                         bo_sung_cam_nang.NGUON, ""))
    for ma, ds in mon_moi.items():
        for ten, loai, mota in ds:
            mon_an.append((len(mon_an) + 1, ma_id[ma], ten, loai, mota, ""))
    cam_nang = bo_sung_cam_nang.tinh_thanh()
    vung_kh = [(k + 1, v["ten"], v["khi_hau"], v["thoi_diem"]) for k, v in enumerate(cam_nang["vung"])]
    tinh, tinh_dd = [], []
    for t in cam_nang["tinh"]:
        tinh.append((t["id"], t["ten"], t["loai"], ", ".join(t["gom"]), t["vung"], t["dac_diem"], t["khi_hau"], t["diem_noi_bat"], t["mon"],
                     bo_sung_cam_nang.NGUON))
        tinh_dd += [(t["id"], ma_id[m]) for m in t["ma_diem_den"]]
        kieu = "thành phố" if t["loai"] == "thanh_pho" else "tỉnh"
        gom = f"gộp từ {t['ten']} và {', '.join(t['gom'])} cũ (từ 01/07/2025)" if t["gom"] else "không sáp nhập với tỉnh khác"
        tai_lieu.append((None, None, "tinh_thanh", f"{kieu.capitalize()} {t['ten']} sau sáp nhập",
                         f"{t['ten']} ({kieu}, vùng {t['vung']}) {gom}. {t['dac_diem']} Khí hậu, mùa đẹp: {t['khi_hau']} "
                         f"Điểm nổi bật: {t['diem_noi_bat']} Món nên thử: {t['mon']}", bo_sung_cam_nang.NGUON, ""))
    tai_lieu = [(k + 1,) + r[1:] for k, r in enumerate(tai_lieu)]

    print("Ghi CSV vào", os.path.normpath(OUT))
    # Nguồn 7 trở đi thuộc các bảng nhập thẳng vào csv/ (so_khan_cap, co_so_ho_tro, quan_an, khu_vuc): giữ nguyên dòng đang có
    cu = os.path.join(OUT, "nguon_du_lieu.csv")
    if os.path.exists(cu):
        with open(cu, encoding="utf-8-sig", newline="") as fh:
            nguon += [tuple(r.values()) for r in csv.DictReader(fh) if int(r["nguon_id"]) > 6]
    write("nguon_du_lieu.csv", ["nguon_id", "ten", "loai", "giay_phep", "ghi_chu"], nguon)
    write("diem_den.csv", ["diem_den_id", "ma", "ten", "quoc_gia", "vung", "pham_vi", "loai_hinh", "mo_ta_ngan", "khi_hau",
                           "so_ngay_tu", "so_ngay_den", "muc_chi_phi", "di_chuyen", "luu_y", "nguon_id", "nguon_url"], diem_den)
    write("dia_diem.csv", ["dia_diem_id", "diem_den_id", "ten", "loai", "khu_vuc", "mo_ta", "thoi_luong_gio", "buoi", "uu_tien", "ngoai_thanh", "luu_y",
                           "nguon_id", "nguon_url"], dia_diem)
    write("mon_an.csv", ["mon_an_id", "diem_den_id", "ten", "loai", "mo_ta", "goi_y_noi_an"], mon_an)
    write("luu_tru.csv", ["luu_tru_id", "diem_den_id", "khu_vuc", "loai_hinh", "phu_hop", "muc_gia", "mo_ta"], luu_tru)
    write("thang_du_lich.csv", ["diem_den_id", "thang", "muc_do", "ghi_chu"], thang)
    write("ten_goi_khac.csv", ["ten_goi_khac_id", "diem_den_id", "cach_goi"], alias)
    # Cơ sở tham khảo Wikivoyage (build_co_so.py -> co_so_wikivoyage.json, bản xuất 01/12/2026)
    import json as _json
    co_so = []
    trong_nuoc = {r[1] for r in diem_den if r[5] == "trong_nuoc"}
    cs_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "co_so_wikivoyage.json")
    if os.path.exists(cs_path):
        for ma, items in _json.load(open(cs_path, encoding="utf-8")).items():
            if ma not in ma_id:
                continue
            for x in items:
                co_so.append((len(co_so) + 1, ma_id[ma], x["loai"], x["ten"], none(x.get("khu")), none(x.get("dia_chi")), none(x.get("chi_duong")),
                              none(loc_dien_thoai(x.get("dien_thoai"), ma) if ma in trong_nuoc else x.get("dien_thoai")), none(x.get("gio_mo_cua")), none(x.get("gia")), none(x.get("website")),
                              none(x.get("mo_ta")), none(x.get("ngay_cap_nhat")), 3, x["url"]))
    write("co_so_tham_khao.csv", ["co_so_id", "diem_den_id", "loai", "ten", "khu_vuc", "dia_chi", "chi_duong", "dien_thoai", "gio_mo_cua",
                                  "gia", "website", "mo_ta", "ngay_cap_nhat", "nguon_id", "nguon_url"], co_so)
    write("tai_lieu.csv", ["tai_lieu_id", "diem_den_id", "loai", "tieu_de", "noi_dung", "nguon_id", "nguon_url"],
          [[none(v) for v in r] for r in tai_lieu])
    write("tinh_thanh.csv", ["tinh_id", "ten", "loai", "gom_tinh_cu", "vung", "dac_diem", "khi_hau", "diem_noi_bat", "mon_nen_thu", "nguon_id"], tinh)
    write("tinh_thanh_diem_den.csv", ["tinh_id", "diem_den_id"], tinh_dd)
    write("toa_do_diem_den.csv", ["diem_den_id", "vi_do", "kinh_do"], [(ma_id[m], v, k) for m, v, k in bo_sung_cam_nang.toa_do()])
    write("vung_khi_hau.csv", ["vung_id", "ten", "khi_hau", "thoi_diem"], vung_kh)
    for name, hdr in [("chat_sessions.csv", ["session_id", "started_at", "channel"]),
                      ("chat_messages.csv", ["message_id", "session_id", "role", "content", "intent", "is_answered", "created_at"])]:
        write(name, hdr, [])


if __name__ == "__main__":
    main()
