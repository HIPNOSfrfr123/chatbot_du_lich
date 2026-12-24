# -*- coding: utf-8 -*-
"""Sinh co_so_wikivoyage.json: cơ sở tham khảo (nhà hàng, quán bar, khách sạn, cửa hàng, tour, lặn biển, spa, điểm tham quan khác)
cho các điểm đến có bài trên Wikivoyage. Giữ nguyên mô tả, địa chỉ, chỉ đường, điện thoại, giờ mở cửa, giá, website.

Nguồn: listings Wikivoyage tiếng Anh trích từ bản xuất dump ngày 01/12/2026 (dumps.wikimedia.org/enwikivoyage,
chuyển sang CSV bằng dump_to_listings_csv.py), CC BY-SA 4.0, tác giả: các cộng tác viên Wikivoyage. Cột ngay_cap_nhat là ngày sửa cuối
của từng mục trên Wikivoyage (nếu có); giá, giờ mở cửa, điện thoại có thể đã thay đổi.

Cách chạy: python build_co_so.py duong_dan/wikivoyage-listings-2026.csv
"""
import csv, html, json, os, re, sys, collections

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_dot3 import ARTICLE as DOT3

# Điểm đến đợt 1, 2 -> bài Wikivoyage (kèm bài con dạng "Tên/Quận")
OLD = {
    "ha_noi": ["Hanoi"], "ha_long": ["Halong"], "ninh_binh": ["Ninh Binh"], "sa_pa": ["Sa Pa"], "ha_giang": ["Ha Giang"],
    "hue": ["Hue"], "da_nang": ["Da Nang"], "hoi_an": ["Hoi An"], "quy_nhon": ["Quy Nhon"], "nha_trang": ["Nha Trang"],
    "da_lat": ["Da Lat"], "mui_ne": ["Mui Ne"], "vung_tau": ["Vung Tau"], "tp_hcm": ["Ho Chi Minh City"], "can_tho": ["Can Tho"],
    "phu_quoc": ["Phu Quoc"], "con_dao": ["Con Dao"], "buon_ma_thuot": ["Buon Ma Thuot"], "hai_phong": ["Haiphong"],
    "ben_tre": ["Ben Tre"], "vinh_long": ["Vinh Long"], "ha_tien": ["Ha Tien"], "kon_tum": ["Kon Tum"], "tay_ninh": ["Tây Ninh"],
    "ca_mau": ["Ca Mau"], "soc_trang": ["Soc Trang"], "cao_bang": ["Cao Bang"], "chau_doc": ["Chau Doc"],
    "bangkok": ["Bangkok"], "chiang_mai": ["Chiang Mai"], "siem_reap": ["Siem Reap"], "singapore": ["Singapore"],
    "kuala_lumpur": ["Kuala Lumpur"], "bali": ["Ubud", "Seminyak"], "seoul": ["Seoul"], "tokyo": ["Tokyo"], "kyoto": ["Kyoto"],
    "dai_bac": ["Taipei"], "luang_prabang": ["Luang Prabang"], "phnom_penh": ["Phnom Penh"], "busan": ["Busan"], "paris": ["Paris"],
    "krabi": ["Krabi Province", "Ao Nang"], "ko_lanta": ["Ko Lanta"], "ma_cao": ["Macau"], "vang_vieng": ["Vang Vieng"],
    "penang": ["Penang", "George Town (Malaysia)"], "canh_dong_chum": ["Phonsavan"], "nong_khiaw": ["Nong Khiaw"],
    "pattaya": ["Pattaya"], "kanchanaburi": ["Kanchanaburi"], "battambang": ["Battambang"], "langkawi": ["Langkawi"],
    "cameron_highlands": ["Cameron Highlands"], "yogyakarta": ["Yogyakarta"], "gyeongju": ["Gyeongju"], "hong_kong": ["Hong Kong"],
    "phuket": ["Phuket", "Patong", "Phuket Town"], "osaka": ["Osaka"], "jeju": ["Jeju", "Jeju City"], "bac_kinh": ["Beijing"],
    "thuong_hai": ["Shanghai"], "sydney": ["Sydney"], "ayutthaya": ["Ayutthaya"], "chiang_rai": ["Chiang Rai"],
    "malacca": ["Malacca"], "nara": ["Nara"],
    # Điểm đến bổ sung 12/2026 có bài Wikivoyage tiếng Anh
    "lang_co": ["Lăng Cô"], "rach_gia": ["Rach Gia"],
    "lombok": ["Lombok", "Senggigi", "Kuta (Lombok)", "Gili Trawangan", "Mataram"],
}
MAP = dict(OLD)
for ma, art in DOT3.items():
    MAP.setdefault(ma, [art])

TYPE = {"eat": "an_uong", "drink": "do_uong", "sleep": "luu_tru", "buy": "mua_sam", "do": "hoat_dong", "see": "tham_quan", "other": "khac"}
CAP = {"an_uong": 20, "do_uong": 10, "luu_tru": 20, "mua_sam": 10, "hoat_dong": 15, "tham_quan": 15, "khac": 5}


def wiki(t):
    t = html.unescape(t or "")
    t = re.sub(r"\[\[([^|\]]*\|)?([^\]]*)\]\]", r"\2", t or "")
    t = re.sub(r"\[https?://\S+ ([^\]]*)\]", r"\1", t)
    t = re.sub(r"'''?|<[^>]+>|\{\{[^}]*\}\}", "", t)
    t = re.sub(r"\s+", " ", t).strip()
    return t[:900]


def main(src):
    csv.field_size_limit(10 ** 9)
    want = collections.defaultdict(list)
    for ma, arts in MAP.items():
        for a in arts:
            want[a].append(ma)
    rows = collections.defaultdict(list)
    for r in csv.DictReader(open(src, encoding="utf-8", newline="")):
        base = r["article"].split("/")[0]
        if base not in want or r["type"] not in TYPE:
            continue
        for ma in want[base]:
            rows[ma].append(r)
    out = {}
    for ma, rs in rows.items():
        by = collections.defaultdict(list); seen = set()
        for r in rs:
            ten = wiki(r["title"])
            if not ten or ten.lower() in seen:
                continue
            seen.add(ten.lower())
            item = dict(loai=TYPE[r["type"]], ten=ten[:150], dia_chi=wiki(r["address"]) or None, chi_duong=wiki(r["directions"]) or None,
                        dien_thoai=wiki(r["phone"]) or None, gio_mo_cua=wiki(r["hours"]) or None, gia=wiki(r["price"]) or None,
                        website=(r["url"] or "").strip() or None, mo_ta=wiki(r["description"]) or None,
                        khu=r["article"].split("/", 1)[1] if "/" in r["article"] else None,
                        ngay_cap_nhat=(r["lastEdit"] or "").strip() or None,
                        url="https://en.wikivoyage.org/wiki/" + r["article"].replace(" ", "_"))
            if item["loai"] == "luu_tru":
                ci, co = wiki(r["checkIn"]), wiki(r["checkOut"])
                if ci or co:
                    item["gio_mo_cua"] = f"Nhận phòng {ci or '?'}, trả phòng {co or '?'}"
            # Ưu tiên mục có mô tả, giá, giờ, địa chỉ và mới cập nhật (từ 2022)
            item["_score"] = (len(item["mo_ta"] or "") > 40) * 3 + bool(item["gia"]) + bool(item["gio_mo_cua"]) + bool(item["dia_chi"]) \
                + min(len(item["mo_ta"] or ""), 400) / 400 + 1.5 * ((item["ngay_cap_nhat"] or "") >= "2022")
            by[item["loai"]].append(item)
        lst = []
        for loai, items in by.items():
            items.sort(key=lambda x: -x["_score"])
            for x in items[:CAP[loai]]:
                x.pop("_score"); lst.append(x)
        out[ma] = lst
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "co_so_wikivoyage.json")
    json.dump(out, open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    total = sum(len(v) for v in out.values())
    print(f"Điểm đến có cơ sở tham khảo: {len(out)} | tổng cơ sở: {total}")
    print("Theo loại:", collections.Counter(x["loai"] for v in out.values() for x in v).most_common())


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "wikivoyage-listings-2026.csv")
