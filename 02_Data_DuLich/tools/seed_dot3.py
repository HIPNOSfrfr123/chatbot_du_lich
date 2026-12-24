# -*- coding: utf-8 -*-
"""Đợt 3: 121 điểm đến, đọc từ seed_dot3.json (do build_dot3.py sinh ra).

Tổng quan, khí hậu, tháng nên đi, món ăn, lưu trú: nhóm tự biên soạn (meta_dot3_*.py).
Địa điểm tham quan (tên, mô tả, giờ, giá kèm ngày): Wikivoyage listings bản xuất 01/12/2026 (CC BY-SA 4.0, nguon 3);
mô tả được nhóm phỏng dịch sang tiếng Việt trong dich_mo_ta_dot3.json (bản tiếng Anh gốc giữ nguyên trong seed_dot3.json);
một số điểm đến mà bản 2026 không còn địa điểm phù hợp dùng bản xuất năm 2016 (CC BY-SA 3.0, nguon 5).
Tác giả: các cộng tác viên Wikivoyage. Mỗi điểm đến có "url" là bài Wikivoyage tương ứng.
"""
import json, os, re

NGUON_WV_LISTINGS = 3
_HERE = os.path.dirname(os.path.abspath(__file__))
# Phần thông tin thực dụng do build_dot3.full() nối vào cuối mô tả: giữ nguyên (đã kèm ngày cập nhật)
_INFO = re.compile(r"\[(Địa chỉ|Chỉ đường|Giờ mở cửa|Giá vé|Điện thoại|Website): .*\]$")


def _vi(ma, row, dich):
    """Thay phần văn xuôi tiếng Anh bằng bản phỏng dịch tiếng Việt (khóa "ma|tên"), giữ phần [ ... ] kèm ngày."""
    if len(row) > 9 and isinstance(row[9], dict) and row[9].get("nguon") == 2:
        return row   # địa điểm nhóm phỏng dịch tay (dot3_sua_tay.py) đã là tiếng Việt
    vi = dich.get(f"{ma}|{row[0]}")
    if not vi:
        return row
    m = _INFO.search(row[3])
    info = row[3][m.start():] if m else ""
    row = list(row)
    row[3] = (vi + " " + info).strip()
    return row


def _load():
    raw = json.load(open(os.path.join(_HERE, "seed_dot3.json"), encoding="utf-8"))
    dich = json.load(open(os.path.join(_HERE, "dich_mo_ta_dot3.json"), encoding="utf-8"))
    out = []
    for d in raw:
        d = dict(d)
        d["ngay"] = tuple(d["ngay"])
        d["ghichu"] = {tuple(k): v for k, v in d["ghichu"]}
        d["dd"] = [tuple(_vi(d["ma"], x, dich)) for x in d["dd"]]
        d["mon"] = [tuple(x) for x in d["mon"]]
        d["o"] = [tuple(x) for x in d["o"]]
        d["nguon"] = d.get("nguon") or NGUON_WV_LISTINGS   # 3: bản 12/2026 (CC BY-SA 4.0); 5: bản 2016 (CC BY-SA 3.0)
        out.append(d)
    return out


DEST = _load()
VN = [d for d in DEST if d["qg"] == "Việt Nam"]
QT = [d for d in DEST if d["qg"] != "Việt Nam"]
