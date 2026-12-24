# -*- coding: utf-8 -*-
"""Tạo phiếu chấm, bảng tổng hợp và biểu đồ từ log.csv của thí nghiệm v0..v6 (30 câu baseline).
Cần: pip install matplotlib
Bước 1: python tong_hop.py               -> tạo phieu_cham.csv (câu trả lời lần 1 của mọi phiên bản)
Bước 2: hai thành viên chấm độc lập các cột diem_1, diem_2, ngu_canh_1, ngu_canh_2 (0, 1, 2), thống nhất ở diem, ngu_canh (chỉ câu 21-30)
Bước 3: python tong_hop.py               -> tạo bang_tong_hop.csv và thư mục bieu_do/
Giá token (USD cho 1 triệu token): python tong_hop.py --gia-vao 0.1 --gia-ra 0.4"""
import argparse, csv, json, os, statistics as st

HERE = os.path.dirname(os.path.abspath(__file__))
P = lambda f: os.path.join(HERE, f)
COT = ["version", "q_id", "muc", "cau_hoi", "kiem_tra", "dap_an_chuan", "ma_nguon", "cau_tra_loi", "token_vao", "token_ra", "t_tong_s",
       "diem_1", "diem_2", "diem", "ngu_canh_1", "ngu_canh_2", "ngu_canh", "nguyen_nhan_neu_sai"]


def doc(f):
    with open(P(f), encoding="utf-8-sig", newline="") as h:
        return list(csv.DictReader(h))


def ghi(f, cot, rows):
    with open(P(f), "w", encoding="utf-8-sig", newline="") as h:
        w = csv.DictWriter(h, cot); w.writeheader(); w.writerows(rows)


def pearson(x, y):
    mx, my = st.mean(x), st.mean(y)
    a = sum((i - mx) * (j - my) for i, j in zip(x, y)); b = (sum((i - mx) ** 2 for i in x) * sum((j - my) ** 2 for j in y)) ** .5
    return a / b if b else 0.0


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--gia-vao", type=float, default=0); ap.add_argument("--gia-ra", type=float, default=0)
    a = ap.parse_args()
    log = doc("log.csv"); cau = {c["id"]: c for c in json.load(open(P("testset_v1.json"), encoding="utf-8"))["cau"]}
    vs = sorted({r["version"] for r in log})
    for v in vs:
        thieu = set(cau) - {int(r["q_id"]) for r in log if r["version"] == v and r["lan"] == "1"}
        if thieu: raise SystemExit(f"{v} chưa đủ 30 câu, thiếu câu {sorted(thieu)}. Chạy tiếp thí nghiệm rồi quay lại.")
    cu = {(r["version"], r["q_id"]): r for r in doc("phieu_cham.csv")} if os.path.exists(P("phieu_cham.csv")) else {}
    phieu = []
    for r in sorted((r for r in log if r["lan"] == "1"), key=lambda r: (r["version"], int(r["q_id"]))):
        c = cau[int(r["q_id"])]; k = cu.get((r["version"], r["q_id"]), {})
        phieu.append({"version": r["version"], "q_id": r["q_id"], "muc": c["muc"], "cau_hoi": c["cau_hoi"], "kiem_tra": c["kiem_tra"], "dap_an_chuan": c["dap_an"],
                      "ma_nguon": ", ".join(c["nguon"]), "cau_tra_loi": r["answer"], "token_vao": r["token_vao"], "token_ra": r["token_ra"], "t_tong_s": r["t_tong_s"],
                      **{x: k.get(x, "") for x in COT[11:]}})
    ghi("phieu_cham.csv", COT, phieu)
    chua = sum(1 for r in phieu if r["diem"] == "" or (int(r["q_id"]) > 20 and r["ngu_canh"] == ""))
    if chua:
        print(f"Đã ghi phieu_cham.csv ({len(phieu)} dòng). Còn {chua} dòng chưa có điểm thống nhất ở cột diem, ngu_canh; chấm xong thì chạy lại."); return

    tong = []
    for v in vs:
        L = [r for r in log if r["version"] == v]; C = [r for r in phieu if r["version"] == v]
        f = lambda k: st.mean(float(r[k]) for r in L)
        diem = lambda m=None: 100 * st.mean(int(r["diem"]) for r in C if m is None or r["muc"] == m) / 2
        tong.append({"phien_ban": v, "token_vao_tb": round(f("token_vao")), "token_ra_tb": round(f("token_ra")), "t_tim_kiem_tb_s": round(f("t_tim_kiem_s"), 3),
                     "t_tong_tb_s": round(f("t_tong_s"), 2), "chi_phi_30_cau_usd": round(30 * (f("token_vao") * a.gia_vao + f("token_ra") * a.gia_ra) / 1e6, 5),
                     "do_chinh_xac": round(diem(), 1), "de": round(diem("Dễ"), 1), "trung_binh": round(diem("Trung bình"), 1), "kho": round(diem("Khó"), 1),
                     "diem_ngu_canh": round(100 * st.mean(int(r["ngu_canh"]) for r in C if int(r["q_id"]) > 20) / 2, 1), "so_voi_v0": ""})
    g = tong[0]; doi = lambda x, k: (x[k] - g[k]) / g[k] * 100 if g[k] else 0
    for x in tong[1:]:
        t = ((x["token_vao_tb"] + x["token_ra_tb"]) / (g["token_vao_tb"] + g["token_ra_tb"]) - 1) * 100
        x["so_voi_v0"] = f"token {t:+.0f}%, thời gian {doi(x, 't_tong_tb_s'):+.0f}%, chính xác {x['do_chinh_xac'] - g['do_chinh_xac']:+.1f} điểm"
    ghi("bang_tong_hop.csv", list(tong[0]), tong)
    tot = max(x["do_chinh_xac"] for x in tong)
    chon = min((x for x in tong if x["do_chinh_xac"] >= tot - 5), key=lambda x: x["token_vao_tb"] + x["token_ra_tb"])["phien_ban"]

    import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
    from matplotlib.colors import ListedColormap
    plt.rcParams.update({"font.size": 11, "axes.spines.top": False, "axes.spines.right": False, "font.family": "DejaVu Sans"})
    os.makedirs(P("bieu_do"), exist_ok=True); XAM, XANH = "#b9bec4", "#1f6fb5"; mau = [XANH if v == chon else XAM for v in vs]
    luu = lambda ten: (plt.tight_layout(), plt.savefig(P(f"bieu_do/{ten}.png"), dpi=200), plt.close())
    x = range(len(vs)); T = [t["token_vao_tb"] + t["token_ra_tb"] for t in tong]; c = next(t for t in tong if t["phien_ban"] == chon)
    plt.figure(figsize=(7.5, 3.8)); plt.bar(x, [t["token_vao_tb"] for t in tong], color=mau, label="token vào"); plt.bar(x, [t["token_ra_tb"] for t in tong], bottom=[t["token_vao_tb"] for t in tong], color="#4a4f55", label="token ra")
    for i, t in enumerate(T): plt.text(i, t, f"{t:,}".replace(",", "."), ha="center", va="bottom")
    plt.xticks(x, vs); plt.ylabel("Token mỗi câu"); plt.legend(frameon=False); s = f"{T[vs.index(chon)]:,}".replace(",", "."); plt.title(f"{chon} dùng {s} token mỗi câu ({(T[vs.index(chon)] / T[0] - 1) * 100:+.0f}% so với v0), 30 câu baseline", loc="left", fontsize=11); luu("1_token")
    plt.figure(figsize=(7.5, 3.4)); plt.bar(x, [t["t_tong_tb_s"] for t in tong], color=mau)
    for i, t in enumerate(tong): plt.text(i, t["t_tong_tb_s"], f"{t['t_tong_tb_s']:.2f} s".replace(".", ","), ha="center", va="bottom")
    plt.xticks(x, vs); plt.ylabel("Giây"); plt.title(f"{chon} trả lời trung bình {c['t_tong_tb_s']:.2f} giây, v0 là {g['t_tong_tb_s']:.2f} giây (30 câu baseline)", loc="left", fontsize=11); luu("2_thoi_gian")
    plt.figure(figsize=(7.5, 3.8)); plt.plot(x, [t["do_chinh_xac"] for t in tong], marker="o", color=XANH, label="Độ chính xác"); plt.plot(x, [t["diem_ngu_canh"] for t in tong], marker="s", color="#7a8087", ls="--", label="Điểm ngữ cảnh")
    plt.axhline(tot - 5, color="#c0392b", lw=1, ls=":"); plt.text(0, tot - 5, " ngưỡng: bản tốt nhất − 5 điểm", va="bottom", color="#c0392b", fontsize=9)
    for i, t in enumerate(tong): plt.text(i, t["do_chinh_xac"] + 2, f"{t['do_chinh_xac']:.0f}%", ha="center")
    plt.xticks(x, vs); plt.ylim(0, 108); plt.ylabel("%"); plt.legend(frameon=False, loc="lower right"); plt.title(f"{chon} đạt {c['do_chinh_xac']:.1f}% độ chính xác trên 30 câu baseline", loc="left", fontsize=11); luu("3_do_chinh_xac")
    H = [[int(next(r["diem"] for r in phieu if r["version"] == v and int(r["q_id"]) == q)) for q in range(1, 31)] for v in vs]
    plt.figure(figsize=(9, 3)); plt.imshow(H, cmap=ListedColormap(["#e08e8e", "#f6d37a", "#7cc47c"]), vmin=0, vmax=2, aspect="auto"); plt.xticks(range(30), range(1, 31), fontsize=8); plt.yticks(x, vs)
    for i, h in enumerate(H):
        for j, d in enumerate(h): plt.text(j, i, d, ha="center", va="center", fontsize=8)
    for k in (9.5, 19.5): plt.axvline(k, color="white", lw=3)
    plt.title("Điểm từng câu theo phiên bản: 1–10 dễ, 11–20 trung bình, 21–30 khó", loc="left", fontsize=11); luu("4_ban_do_nhiet")
    A = [t["do_chinh_xac"] for t in tong]; r1 = pearson(T, A)
    plt.figure(figsize=(6.5, 4)); plt.scatter(T, A, color=mau, s=60)
    for i, v in enumerate(vs): plt.annotate(v, (T[i], A[i]), xytext=(6, 5), textcoords="offset points")
    plt.xlabel("Token trung bình mỗi câu"); plt.ylabel("Độ chính xác (%)"); plt.title(f"Token và độ chính xác theo phiên bản (r = {r1:.2f})", loc="left", fontsize=11); luu("5_tuong_quan_token_do_chinh_xac")
    X = [int(r["token_vao"]) for r in log]; Y = [float(r["t_tong_s"]) for r in log]; r2 = pearson(X, Y); mx, my = st.mean(X), st.mean(Y); m = sum((i - mx) * (j - my) for i, j in zip(X, Y)) / sum((i - mx) ** 2 for i in X)
    plt.figure(figsize=(6.5, 4)); plt.scatter(X, Y, s=10, alpha=.45, color=XANH); plt.plot([min(X), max(X)], [my + m * (min(X) - mx), my + m * (max(X) - mx)], color="#c0392b")
    plt.xlabel("Token đầu vào"); plt.ylabel("Thời gian phản hồi (giây)"); plt.title(f"Mỗi 1.000 token vào: {m * 1000:+.2f} giây (r = {r2:.2f}, {len(X)} lượt hỏi)", loc="left", fontsize=11); luu("6_tuong_quan_token_thoi_gian")
    print("Phiên bản nên chọn:", chon); [print(t["phien_ban"], t) for t in tong]


if __name__ == "__main__":
    main()
