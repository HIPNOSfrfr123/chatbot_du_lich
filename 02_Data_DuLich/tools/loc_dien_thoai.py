# -*- coding: utf-8 -*-
"""Bỏ số điện thoại trong nước không còn đúng định dạng: mã vùng cũ (trước 2017), di động 11 số cũ (trước 2018), thiếu hoặc thừa chữ số.
Chỉ đối chiếu ĐỊNH DẠNG, không gọi thử, nên số được giữ lại vẫn có thể đã đổi chủ.
generate_csv.py và build_db.py cùng dùng hàm loc()."""
import re

# Mã vùng cố định sau 2017 (2 hoặc 3 chữ số, không kể số 0 đầu)
CO_DINH = set("203 204 205 206 207 208 209 210 211 212 213 214 215 216 218 219 220 221 222 225 226 227 228 229 232 233 234 235 236 237 238 "
              "239 251 252 254 255 256 257 258 259 260 261 262 263 269 270 271 272 273 274 275 276 277 290 291 292 293 294 296 297 299".split())
DI_DONG = set("32 33 34 35 36 37 38 39 52 55 56 58 59 70 76 77 78 79 81 82 83 84 85 86 87 88 89 90 91 92 93 94 96 97 98 99".split())
# Mã vùng cũ trùng với đầu số di động hiện nay: phải xét theo điểm đến để không nhầm số bàn cũ thành số di động
CU_TRUNG = {"chau_doc": "76", "phu_quoc": "77", "ha_tien": "77", "rach_gia": "77", "quy_nhon": "56", "nha_trang": "58",
            "vinh_long": "70", "soc_trang": "79", "ha_long": "33"}


def dung_dinh_dang(so, ma):
    """so: một số điện thoại; ma: mã điểm đến."""
    goc = re.sub(r"\(.*?\)|ext\.?.*$", "", so, flags=re.I)
    d = re.sub(r"\D", "", goc)
    if not d.startswith("84"):
        return False
    n = d[2:]
    if len(n) == 10:                                   # cố định: 24, 28 + 8 số hoặc mã 3 số + 7 số
        return n[:2] in ("24", "28") or n[:3] in CO_DINH
    if len(n) != 9 or n[:2] not in DI_DONG:
        return False
    if re.match(r"\s*\+\s*84[\s-]+8[\s-]", goc):        # +84 8 xxxx xxxx: mã TP.HCM cũ
        return False
    cu = CU_TRUNG.get(ma)
    return not (cu and n.startswith(cu) and n[2] in "2368")


def loc(chuoi, ma):
    """Trả về chuỗi chỉ còn các số đúng định dạng; None nếu không còn số nào."""
    if not chuoi:
        return None
    phan = [p.strip() for p in re.split(r",\s*(?=\+)|\s+or\s+|\s+-\s+", chuoi) if p.strip()]
    giu = [p for p in phan if dung_dinh_dang(p, ma)]
    return ", ".join(giu) or None
