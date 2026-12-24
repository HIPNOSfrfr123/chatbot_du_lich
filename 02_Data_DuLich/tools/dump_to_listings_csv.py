# -*- coding: utf-8 -*-
"""Chuyển bản xuất (dump) Wikivoyage tiếng Anh sang file CSV listings cùng định dạng với bản 2016
(github.com/wikivoyage/wikivoyage.github.io, wikivoyage-listings-en.csv), để build_dot3.py và build_co_so.py dùng lại.

Nguồn: https://dumps.wikimedia.org/enwikivoyage/latest/enwikivoyage-latest-pages-articles.xml.bz2
Giấy phép nội dung: CC BY-SA 4.0, tác giả: các cộng tác viên Wikivoyage.

Cách chạy: python dump_to_listings_csv.py enwikivoyage-latest-pages-articles.xml.bz2 wikivoyage-listings-2026.csv
Mỗi dòng: một mục {{see}}, {{do}}, {{eat}}, {{drink}}, {{sleep}}, {{buy}}, {{go}} hoặc {{listing}} (loại suy từ tiêu đề mục See/Do/Eat...).
Chỉ đọc dữ liệu, không chạy mã nào trong file tải về.
"""
import bz2, csv, re, sys
import xml.etree.ElementTree as ET

HEADER = ["article", "type", "title", "alt", "wikidata", "wikipedia", "address", "directions", "phone", "tollFree", "email", "fax",
          "url", "hours", "checkIn", "checkOut", "image", "price", "latitude", "longitude", "wifi", "accessibility", "lastEdit", "description"]
FIELD = {"name": "title", "alt": "alt", "wikidata": "wikidata", "wikipedia": "wikipedia", "address": "address", "directions": "directions",
         "phone": "phone", "tollfree": "tollFree", "email": "email", "fax": "fax", "url": "url", "hours": "hours", "checkin": "checkIn",
         "checkout": "checkOut", "image": "image", "price": "price", "lat": "latitude", "long": "longitude", "wifi": "wifi",
         "accessibility": "accessibility", "lastedit": "lastEdit", "content": "description"}
TYPES = {"see", "do", "eat", "drink", "sleep", "buy", "go", "listing"}
SECTION = {"see": "see", "do": "do", "eat": "eat", "drink": "drink", "sleep": "sleep", "buy": "buy"}


def templates(txt):
    """(vị trí, nội dung) của các template cấp ngoài cùng."""
    i, n = 0, len(txt)
    while True:
        s = txt.find("{{", i)
        if s < 0:
            return
        depth, j = 0, s
        while j < n - 1:
            if txt.startswith("{{", j):
                depth += 1; j += 2; continue
            if txt.startswith("}}", j):
                depth -= 1; j += 2
                if depth == 0:
                    break
                continue
            j += 1
        yield s, txt[s + 2:j - 2]
        i = j


def split_params(body):
    parts, depth, cur, k = [], 0, [], 0
    while k < len(body):
        two = body[k:k + 2]
        if two in ("{{", "[["):
            depth += 1; cur.append(two); k += 2; continue
        if two in ("}}", "]]"):
            depth -= 1; cur.append(two); k += 2; continue
        if body[k] == "|" and depth == 0:
            parts.append("".join(cur)); cur = []; k += 1; continue
        cur.append(body[k]); k += 1
    parts.append("".join(cur))
    return parts


def main(src, out):
    heading = re.compile(r"^==\s*([^=].*?)\s*==\s*$", re.M)   # chỉ mục cấp 2 (== See ==)
    w = csv.writer(open(out, "w", encoding="utf-8", newline=""))
    w.writerow(HEADER)
    pages = rows = 0
    for _, el in ET.iterparse(bz2.open(src), events=("end",)):
        if not el.tag.endswith("}page"):
            continue
        if el.find("{*}ns").text != "0" or el.find("{*}redirect") is not None:
            el.clear(); continue
        title = el.find("{*}title").text
        txt = el.find("{*}revision").find("{*}text").text or ""
        el.clear()
        if "{{" not in txt:
            continue
        pages += 1
        heads = [(m.start(), m.group(1).strip().lower()) for m in heading.finditer(txt)]
        for pos, body in templates(txt):
            ps = split_params(body)
            typ = ps[0].strip().lower()
            if typ not in TYPES:
                continue
            if typ == "listing":
                sec = [h for p, h in heads if p < pos]
                typ = SECTION.get(sec[-1], "other") if sec else "other"
            rec = dict.fromkeys(HEADER, "")
            rec["article"], rec["type"] = title, typ
            for p in ps[1:]:
                if "=" in p:
                    k, v = p.split("=", 1)
                    k = k.strip().lower()
                    if k in FIELD:
                        rec[FIELD[k]] = " ".join(v.split())
            if not rec["title"]:
                continue
            w.writerow([rec[h] for h in HEADER])
            rows += 1
    print(f"Đã ghi {out}: {rows} mục từ {pages} bài")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
