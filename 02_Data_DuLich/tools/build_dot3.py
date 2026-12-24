# -*- coding: utf-8 -*-
"""Sinh dữ liệu đợt 3 (126 điểm đến) -> seed_dot3.json.

Nguồn địa điểm tham quan: listings Wikivoyage tiếng Anh trích từ bản xuất dump ngày 01/12/2026
(dumps.wikimedia.org/enwikivoyage, chuyển sang CSV bằng dump_to_listings_csv.py), giấy phép CC BY-SA 4.0,
tác giả: các cộng tác viên Wikivoyage. (Trước tháng 12/2026 dùng bản xuất năm 2016, CC BY-SA 3.0.)
Script chọn các địa điểm loại see/do có tên khớp danh sách "picks" trong meta_dot3_*.py, làm sạch mô tả
(bỏ câu có giá tiền, giờ mở cửa, số điện thoại, chữ số ngoài năm), tính khu vực theo tọa độ.
Phần tổng quan, khí hậu, tháng nên đi, món ăn, lưu trú do nhóm tự biên soạn (meta_dot3_*.py).

Cách chạy (cần file CSV, không kèm trong đồ án vì nặng khoảng 140 MB):
    python dump_to_listings_csv.py enwikivoyage-latest-pages-articles.xml.bz2 wikivoyage-listings-2026.csv
    python build_dot3.py wikivoyage-listings-2026.csv [wikivoyage-listings-en.csv]
(file thứ hai là bản 2016, tùy chọn: dùng cho điểm đến mà bản 2026 không còn địa điểm tham quan phù hợp)
"""
import csv, html, json, math, re, sys, collections, os

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from meta_dot3_a import META as A
from meta_dot3_b import META as B
from meta_dot3_c import META as C
import dot3_sua_tay as SUA_TAY

# Nội dung chi tiết (tổng quan mở rộng, khí hậu theo mùa, ghi chú tháng, món ăn, lưu trú, kinh nghiệm) do nhóm biên soạn
DETAIL = {}
for _mod in ("detail_dot3_a", "detail_dot3_b", "detail_dot3_c"):
    try:
        DETAIL.update({x["ma"]: x for x in __import__(_mod).DETAIL})
    except ImportError:
        pass

ARTICLE = {
 "cat_ba": "Cat Ba", "hua_hin": "Hua Hin", "ko_samui": "Ko Samui", "ko_pha_ngan": "Ko Pha-ngan", "ko_tao": "Ko Tao", "ko_chang": "Ko Chang",
 "pai": "Pai", "khao_lak": "Khao Lak", "hat_yai": "Hat Yai", "ko_lipe": "Ko Lipe", "mae_hong_son": "Mae Hong Son", "nong_khai": "Nong Khai",
 "kampot": "Kampot", "kep": "Kep", "sihanoukville": "Sihanoukville", "kratie": "Kratie", "vientiane": "Vientiane", "pakse": "Pakse",
 "yangon": "Yangon", "bagan": "Bagan", "mandalay": "Mandalay", "inle": "Inle Lake", "ngapali": "Ngapali", "ipoh": "Ipoh",
 "kota_kinabalu": "Kota Kinabalu", "kuching": "Kuching", "taman_negara": "Taman Negara", "tioman": "Tioman", "perhentian": "Perhentian Islands",
 "jakarta": "Jakarta", "bandung": "Bandung", "lombok": "Lombok", "medan": "Medan", "komodo": "Komodo National Park", "malang": "Malang",
 "manila": "Manila", "cebu": "Cebu City", "boracay": "Boracay", "el_nido": "El Nido", "puerto_princesa": "Puerto Princesa",
 "baguio": "Baguio", "vigan": "Vigan", "davao": "Davao", "bandar_seri_begawan": "Bandar Seri Begawan",
 "quang_chau": "Guangzhou", "tham_quyen": "Shenzhen", "que_lam": "Guilin", "duong_soc": "Yangshuo", "con_minh": "Kunming", "le_giang": "Lijiang",
 "dai_ly": "Dali", "thanh_do": "Chengdu", "tay_an": "Xi'an", "hang_chau": "Hangzhou", "to_chau": "Suzhou", "ha_mon": "Xiamen",
 "trung_khanh": "Chongqing", "cap_nhi_tan": "Harbin", "thanh_dao": "Qingdao", "tam_a": "Sanya", "dai_nam_tainan": "Tainan",
 "cao_hung": "Kaohsiung", "hoa_lien": "Hualien", "thai_lo_cac": "Taroko Gorge", "incheon": "Incheon", "jeonju": "Jeonju", "suwon": "Suwon",
 "hiroshima": "Hiroshima", "sapporo": "Sapporo", "fukuoka": "Fukuoka", "nagoya": "Nagoya", "hakone": "Hakone", "nikko": "Nikko",
 "kanazawa": "Kanazawa", "okinawa": "Naha", "yokohama": "Yokohama", "kobe": "Kobe", "takayama": "Takayama", "kamakura": "Kamakura",
 "delhi": "Delhi", "agra": "Agra", "jaipur": "Jaipur", "mumbai": "Mumbai", "goa": "Goa", "varanasi": "Varanasi", "kathmandu": "Kathmandu",
 "pokhara": "Pokhara", "colombo": "Colombo", "kandy": "Kandy", "dubai": "Dubai", "abu_dhabi": "Abu Dhabi", "istanbul": "Istanbul",
 "london": "London", "rome": "Rome", "venice": "Venice", "florence": "Florence", "barcelona": "Barcelona", "madrid": "Madrid",
 "amsterdam": "Amsterdam", "berlin": "Berlin", "prague": "Prague", "vienna": "Vienna", "budapest": "Budapest", "zurich": "Zurich",
 "lucerne": "Lucerne", "munich": "Munich", "athens": "Athens", "lisbon": "Lisbon", "moscow": "Moscow", "st_petersburg": "Saint Petersburg",
 "reykjavik": "Reykjavík", "edinburgh": "Edinburgh", "san_francisco": "San Francisco", "los_angeles": "Los Angeles", "las_vegas": "Las Vegas",
 "washington": "Washington, D.C.", "toronto": "Toronto", "vancouver": "Vancouver", "mexico_city": "Mexico City", "rio": "Rio de Janeiro",
 "melbourne": "Melbourne", "auckland": "Auckland", "queenstown": "Queenstown (New Zealand)", "cairo": "Cairo", "marrakech": "Marrakech",
 "cape_town": "Cape Town",
}
VISA = "Quy định thị thực, nhập cảnh thay đổi theo thời gian; kiểm tra với cơ quan đại diện hoặc trang chính thức của nước đến trước khi đi."

BAD = re.compile(r"(\$|€|£|¥|₫|฿|₹|₱|\b(?:usd|eur|gbp|baht|thb|yen|jpy|won|krw|rmb|yuan|cny|ringgit|rm|rp|rupiah|php|peso|pesos|rupee|rupees|rs|"
                 r"aed|dirham|dirhams|kip|kyat|riel|vnd|dong|ntd|nt|hkd|sgd|mop|euro|euros|pound|pounds|dollar|dollars|lira|tl|czk|huf|chf|sek|dkk|isk|"
                 r"rub|ruble|rubles|roubles|nzd|aud|cad|mxn|brl|zar|egp|mad|ft|kc|kč)\b|\b(?:open|opens|opening|closed|close|closes|admission|entrance fee|"
                 r"entry fee|ticket|tickets|price|prices|cost|costs|free|fee|fees|hours|daily|am|pm|mon|tue|wed|thu|fri|sat|sun|monday|tuesday|wednesday|"
                 r"thursday|friday|saturday|sunday|tel|phone|call|website|www|http|i|we|my|our)\b)", re.I)
YEAR = re.compile(r"(?:\b(?:in|since|from|until|to|by|of|around|circa|c\.|built|completed|founded|between|and|the)\s+|[(\-–]\s*)(1[0-9]{3}|20[0-2][0-9])s?\b", re.I)
# Tên nghe như cơ sở kinh doanh (cửa hàng lặn, tour, spa...) không phải điểm tham quan
COMMERCIAL = re.compile(r"\b(?:divers?|diving|dive|scuba|adventures?|tours?|travel|massage|spa|volunteer\w*|cafe|café|bar|hotel|hostel|"
                        r"rental|rentals|school|club|company|co\.|ltd|agency|academy|lessons?|shop)\b", re.I)


def clean(t):
    t = re.sub(r"\[\[([^|\]]*\|)?([^\]]*)\]\]", r"\2", t)
    t = re.sub(r"\[https?://\S+ ([^\]]*)\]", r"\1", t)
    t = re.sub(r"'''?|<[^>]+>|\{\{[^}]*\}\}", "", t)
    t = re.sub(r"\([^)]*[\u3040-\u9fff\uac00-\ud7af][^)]*\)", "", t)
    t = re.sub(r"\s+", " ", t).strip()
    t = re.sub(r"^[\s\-–—:,]+", "", t)
    out = []
    for s in re.split(r"(?<=[.!?])\s+", t):
        if BAD.search(s) or re.search(r"\d", YEAR.sub(" ", s)) or len(s) < 20:
            continue
        out.append(s)
    r = " ".join(out)
    r = re.sub(r"^[\s*'\"(\-–]+", "", r)
    if r:
        r = r[0].upper() + r[1:]
    if len(r) > 280:
        r = r[:280]
        r = r[:r.rfind(" ")] + "..."
    return r


BAN = "bản xuất ngày 01/12/2026"   # bản Wikivoyage đang dùng (ghi vào nhãn khi mục không có ngày cập nhật)
BAN_OLD = "bản xuất năm 2016"
NGUON_2026, NGUON_2016 = 3, 5
OLD_NAME = {"Da Lat": "Dalat", "Kon Tum": "Kontum", "Ko Pha-ngan": "Ko Pha Ngan", "Cebu City": "Cebu (city)"}   # tên bài năm 2016
EXTRA_ARTICLES = {"lombok": ["Senggigi", "Kuta (Lombok)", "Mount Rinjani", "Gili Trawangan", "Mataram"]}   # bài vùng không còn listing: lấy từ bài con


def full(r, ban=None):
    """Mô tả đầy đủ (không lược câu) kèm địa chỉ, giờ mở cửa, giá, điện thoại, website như trên Wikivoyage."""
    d = html.unescape(r["description"] or "")
    d = re.sub(r"\[\[([^|\]]*\|)?([^\]]*)\]\]", r"\2", d)
    d = re.sub(r"\[https?://\S+ ([^\]]*)\]", r"\1", d)
    d = re.sub(r"''''?|<[^>]+>|\{\{[^}]*\}\}", "", d)
    d = re.sub(r"\s+", " ", d).strip()
    d = re.sub(r"^[\s*'\"(\-–—:,]+", "", d)
    if d:
        d = d[0].upper() + d[1:]
    if len(d) > 700:
        d = d[:700]; d = d[:d.rfind(" ")] + "..."
    info = []
    for key, label in (("address", "Địa chỉ"), ("directions", "Chỉ đường"), ("hours", "Giờ mở cửa"), ("price", "Giá vé"),
                       ("phone", "Điện thoại"), ("url", "Website")):
        v = re.sub(r"\s+", " ", re.sub(r"\[\[([^|\]]*\|)?([^\]]*)\]\]", r"\2", html.unescape(r.get(key) or ""))).strip()
        if v:
            info.append(f"{label}: {v}")
    if info:
        d = (d + " " if d else "") + "[" + "; ".join(info) + (f" (Wikivoyage, cập nhật {r['lastEdit']}; có thể đã thay đổi)]" if r.get('lastEdit') else f" (Wikivoyage, {ban or BAN}, mục không ghi ngày cập nhật; có thể đã thay đổi)]")
    return d


def classify(title, desc):
    tl = title.lower(); x = tl + " " + desc.lower()
    rules = [
        (("temple", "pagoda", "wat ", "shrine", "mosque", "masjid", "church", "cathedral", "basilica", "abbey", "monastery", "stupa", "chapel",
          "synagogue", "buddha", "jinja", "-ji", "gurdwara", "minster", "kirche", "kirkja", "-dera", "taisha"), "tam_linh"),
        (("museum", "gallery", "musée", "museo", "kunst"), "van_hoa"),
        (("palace", "fort", "castle", "ruins", "memorial", "tomb", "mausoleum", "citadel", "monument", "old town", "kremlin", "colosseum",
          "forum", "acropolis", "parthenon", "pyramid", "sphinx", "wall", "gate", "jinya", "historic", "tower of london", "fortress"), "lich_su"),
        (("beach", "island", "bay", "lagoon", "snorkel", "diving", "coast", "pantai"), "bien"),
        (("park", "garden", "mountain", "mount ", "waterfall", "falls", "lake", "cave", "national", "forest", "river", "gorge", "volcano",
          "hill", "valley", "hot spring", "onsen", "zoo", "canyon", "peak"), "thien_nhien"),
        (("market", "mall", "souk", "bazaar", "street", "road", "walking"), "mua_sam"),
        (("tower", "view", "bridge", "square", "lookout", "observation", "skyline", "eye", "fountain", "burj", "statue"), "check_in"),
    ]
    for keys, v in rules:
        if any(k in tl for k in keys):
            return v
    for keys, v in rules:
        if v in ("mua_sam", "check_in"):
            continue
        if any(k in x for k in keys):
            return v
    return "giai_tri"


HOURS = {"van_hoa": 2.0, "lich_su": 1.5, "tam_linh": 1.0, "bien": 3.0, "thien_nhien": 2.5, "mua_sam": 1.5, "check_in": 1.0, "giai_tri": 2.0}


def hav(a, b, c, d):
    p1, p2 = math.radians(a), math.radians(c)
    h = math.sin((p2 - p1) / 2) ** 2 + math.cos(p1) * math.cos(p2) * math.sin(math.radians(d - b) / 2) ** 2
    return 2 * 6371 * math.asin(math.sqrt(h))


def load_rows(src, want, extra):
    rows = collections.defaultdict(list)
    for r in csv.DictReader(open(src, encoding="utf-8", newline="")):
        base = r["article"].split("/")[0]
        if r["type"] not in ("see", "do"):
            continue
        if base in want:
            rows[base].append(r)
        elif base in extra:
            r = dict(r); r["_src"] = r["article"]; r["article"] = extra[base] + "/" + r["article"]
            rows[extra[base]].append(r)
    return rows


def select(rs, m, ban):
    """Chọn địa điểm theo danh sách picks của nhóm; thiếu thì bổ sung địa điểm nổi bật.
    Trả về (chosen, pts, la, lo, số picks khớp, số cơ sở kinh doanh)."""
    cand = []
    for r in rs:
        title = re.sub(r"'''?|\[\[|\]\]", "", r["title"]).strip()
        d = full(r, ban)
        if d[:3].lower() in ("is ", "was") or d[:4].lower() in ("are ", "has "):
            d = title + " " + d
        try:
            lat, lon = float(r["latitude"]), float(r["longitude"])
        except ValueError:
            lat = lon = None
        cand.append(dict(title=title, desc=d, lat=lat, lon=lon, see=r["type"] == "see", src=r.get("_src"),
                         sub=r["article"].split("/", 1)[1] if "/" in r["article"] else "",
                         notable=bool(r["wikipedia"] or r["wikidata"]), biz=bool(COMMERCIAL.search(title))))
    pts = [(c["lat"], c["lon"]) for c in cand if c["lat"] is not None]
    la = lo = None
    if pts:
        la = sorted(p[0] for p in pts)[len(pts) // 2]; lo = sorted(p[1] for p in pts)[len(pts) // 2]
    chosen, used = [], set()
    for pick in m["picks"]:
        pk = pick.lower()
        ms = [c for c in cand if pk in c["title"].lower() and len(c["desc"]) >= 40 and c["title"].lower() not in used]
        if not ms:
            continue
        ms.sort(key=lambda c: (not c["title"].lower().startswith(pk), not c["see"], -len(c["desc"])))
        chosen.append(ms[0]); used.add(ms[0]["title"].lower())
    matched = len(chosen)
    # Bổ sung nếu chưa đủ 4 địa điểm: lấy địa điểm nổi bật (có liên kết Wikipedia) có mô tả dài nhất
    if len(chosen) < 4:
        rest = [c for c in cand if c["title"].lower() not in used and len(c["desc"]) >= 60 and len(c["title"]) > 5]
        rest.sort(key=lambda c: (c["biz"], not c["notable"], not c["see"], -len(c["desc"])))
        for c in rest[: 4 - len(chosen)]:
            chosen.append(c); used.add(c["title"].lower())
    chosen = chosen[:7]
    return chosen, pts, la, lo, matched, sum(c["biz"] for c in chosen)


def main(src, src_old=None):
    """src: CSV listings bản 2026. src_old (tùy chọn): CSV bản 2016, chỉ dùng cho điểm đến mà bản 2026 không còn
    địa điểm tham quan phù hợp (ít picks khớp hơn hoặc toàn cơ sở kinh doanh)."""
    csv.field_size_limit(10 ** 9)
    metas = A + B + C
    want = {ARTICLE[m["ma"]]: m for m in metas}
    # Bài con được gộp vào điểm đến (bài vùng không còn listing riêng), ví dụ Lombok -> Senggigi, Kuta (Lombok)...
    extra = {a: ARTICLE[ma] for ma, arts in EXTRA_ARTICLES.items() for a in arts}
    rows = load_rows(src, want, extra)
    old_rows = load_rows(src_old, {OLD_NAME.get(a, a): m for a, m in want.items()}, {}) if src_old else {}
    out, report, used_old = [], [], []
    for art, m in want.items():
        chosen, pts, la, lo, matched, biz = select(rows.get(art, []), m, BAN)
        nguon = NGUON_2026
        if old_rows and matched - biz < 3:   # chỉ khi bản 2026 yếu (ít hơn 3 địa điểm khớp danh sách của nhóm)
            c2, p2, la2, lo2, m2, b2 = select(old_rows.get(OLD_NAME.get(art, art), []), m, BAN_OLD)
            if m2 - b2 > matched - biz and len(c2) >= 3:
                chosen, pts, la, lo, matched, biz, nguon = c2, p2, la2, lo2, m2, b2, NGUON_2016
                used_old.append(m["ma"])
        dd = []
        for i, c in enumerate(chosen[:7]):
            loai = classify(c["title"], c["desc"])
            dist = hav(la, lo, c["lat"], c["lon"]) if pts and c["lat"] is not None else None
            far = 1 if dist is not None and dist > 15 else 0
            if c["sub"]:
                khu = c["sub"]
            elif dist is None:
                khu = "Trong vùng"
            elif dist <= 3:
                khu = "Trung tâm"
            elif dist <= 15:
                khu = f"Cách trung tâm khoảng {round(dist)} km"
            else:
                khu = f"Ngoại ô, cách khoảng {round(dist)} km"
            h = HOURS[loai]
            if far and dist > 40:
                h = max(h, 5.0)
            low = c["desc"].lower()
            buoi = "toi" if any(w in low for w in ("night market", "at night", "nightlife", "sunset")) else "bat_ky"
            ut = 1 if i < 2 else (2 if i < 4 else 3)
            row = [c["title"], loai, khu, c["desc"], h, buoi, ut, far, None]
            if c["src"]:   # địa điểm lấy từ bài con: ghi đường dẫn bài con
                row.append(dict(nguon=3, url="https://en.wikivoyage.org/wiki/" + c["src"].replace(" ", "_")))
            dd.append(row)
        if m["ma"] in SUA_TAY.DD:   # listing chỉ có cơ sở kinh doanh: dùng địa điểm phỏng dịch từ phần văn xuôi của bài
            keep = [r for r in dd if r[0] in SUA_TAY.KEEP.get(m["ma"], [])]
            dd = [list(r) + [dict(nguon=2, url=SUA_TAY.URL[m["ma"]])] for r in SUA_TAY.DD[m["ma"]]] + keep
        report.append((m["ma"], art, len(dd), sum(1 for p in m["picks"] if any(p.lower() in c[0].lower() for c in dd))))
        ghichu = {}
        if m["nen"]:
            ghichu[tuple(m["nen"])] = "Thời điểm đẹp (nhóm tự đánh giá)"
        if m["tranh"]:
            ghichu[tuple(m["tranh"])] = "Không khuyến khích (nhóm tự đánh giá)"
        det = DETAIL.get(m["ma"])
        mota, khihau, kn = m["mota"], m["khihau"], []
        mon = [[t, l, mt, "Nhà hàng, quán ăn địa phương"] for (t, l, mt) in m["mon"]]
        o = [list(x) for x in m["o"]]
        if det:
            mota = mota + " " + det["tq"]
            khihau = det["kh"]
            ghichu = {tuple(k): v for k, v in det["gc"].items()} or ghichu
            have = {x[0].lower() for x in mon}
            mon += [[t, l, mt, "Nhà hàng, quán ăn địa phương"] for (t, l, mt) in det["mon"] if t.lower() not in have]
            o += [list(x) for x in det["o"]]
            kn = det["kn"]
        luuy = m.get("luuy", "")
        if m["qg"] != "Việt Nam":
            luuy = (luuy + " " + VISA).strip()
        out.append(dict(
            ma=m["ma"], ten=m["ten"], qg=m["qg"], vung=m["vung"], tags=m["tags"], mota=mota, khihau=khihau,
            ngay=list(m["ngay"]), cp=m["cp"], dichuyen=m["dichuyen"], luuy=luuy or None, nen=m["nen"], tranh=m["tranh"],
            ghichu=[[list(k), v] for k, v in ghichu.items()], alias=m["alias"], dd=dd,
            mon=mon, o=o, kn=kn,
            url="https://en.wikivoyage.org/wiki/" + (OLD_NAME.get(art, art) if nguon == NGUON_2016 else art).replace(" ", "_"),
            wv_article=art, nguon=nguon))
    json.dump(out, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "seed_dot3.json"), "w", encoding="utf-8"),
              ensure_ascii=False, indent=1)
    for r in report:
        if r[2] < 4:
            print("ÍT ĐỊA ĐIỂM:", r)
    if used_old:
        print("Dùng bản 2016 (bản 2026 không còn địa điểm tham quan phù hợp):", ", ".join(used_old))
    print("Có nội dung chi tiết:", sum(1 for m in metas if m["ma"] in DETAIL), "/", len(metas))
    print("Số điểm đến:", len(out), "| tổng địa điểm:", sum(len(x["dd"]) for x in out),
          "| khớp picks trung bình:", round(sum(r[3] for r in report) / len(report), 1))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "wikivoyage-listings-2026.csv", sys.argv[2] if len(sys.argv) > 2 else None)
