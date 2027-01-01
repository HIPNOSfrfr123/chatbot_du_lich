# -*- coding: utf-8 -*-
"""Bổ sung tháng 01/2027 từ file "Cẩm nang du lịch 34 tỉnh thành Việt Nam" (nguon_id = 6).
Dữ liệu nằm trong 3 file cùng thư mục, sửa trực tiếp rồi chạy lại generate_csv.py và build_db.py:
  cam_nang_dia_diem.txt   địa điểm mới (không lặp lại địa điểm đã có)
  cam_nang_mon_an.txt     món ăn mới
  cam_nang_tinh_thanh.json 34 tỉnh, thành phố sau sáp nhập 01/07/2025 và khí hậu 7 vùng
Các dòng mới nối vào CUỐI bảng để id cũ không đổi (testset_v1.json và log thực nghiệm tham chiếu id cũ)."""
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
NGUON = 6
LOAI = {"ls": "lich_su", "vh": "van_hoa", "tn": "thien_nhien", "bi": "bien", "gt": "giai_tri", "ms": "mua_sam",
        "tl": "tam_linh", "am": "am_thuc", "ck": "check_in"}
BUOI = {"s": "sang", "c": "chieu", "t": "toi", "n": "ca_ngay", "b": "bat_ky"}
MON = {"c": "mon_chinh", "v": "an_vat", "u": "do_uong", "d": "dac_san_mang_ve"}


def _doc(ten_file, so_cot):
    with open(os.path.join(HERE, ten_file), encoding="utf-8") as f:
        for so, dong in enumerate(f, start=1):
            dong = dong.strip()
            if not dong or dong.startswith("#"):
                continue
            cot = [c.strip() for c in dong.split("|")]
            if len(cot) != so_cot:
                raise SystemExit(f"{ten_file} dòng {so}: cần {so_cot} cột, có {len(cot)}: {dong}")
            yield cot


def dia_diem():
    """(mã điểm đến, tên, loại, khu vực, mô tả, giờ, buổi, ưu tiên, ngoại thành, lưu ý)"""
    for ma, ten, loai, khu, gio, buoi, ut, ngoai, mota, luuy in _doc("cam_nang_dia_diem.txt", 10):
        gio = float(gio)
        yield ma, ten, LOAI[loai], khu, mota, int(gio) if gio == int(gio) else gio, BUOI[buoi], int(ut), int(ngoai), luuy or None


def mon_an():
    """(mã điểm đến, tên, loại, mô tả)"""
    for ma, ten, loai, mota in _doc("cam_nang_mon_an.txt", 4):
        yield ma, ten, MON[loai], mota


def tinh_thanh():
    with open(os.path.join(HERE, "cam_nang_tinh_thanh.json"), encoding="utf-8") as f:
        return json.load(f)


def toa_do():
    """(mã điểm đến, vĩ độ, kinh độ) gần đúng của điểm đến trong nước"""
    return [(ma, float(v), float(k)) for ma, v, k in _doc("toa_do_diem_den.txt", 3)]
