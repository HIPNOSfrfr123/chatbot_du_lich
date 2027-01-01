"""Đóng gói chatbot để gửi người khác chạy trên Windows, không cần cài .NET.

    python dong_goi.py                      -> dist/Travelowkey-win-x64.zip
    python dong_goi.py --rid linux-x64      -> bản Linux, dùng để chạy thử trên máy không có Windows

Gói không chứa API key và không chứa nhật ký trò chuyện. Thư mục ra phải chưa tồn tại (không tự xóa gì).
"""
import argparse, hashlib, json, re, shutil, sqlite3, subprocess, sys, tempfile, zipfile
from pathlib import Path

GOC = Path(__file__).resolve().parent
TEN = "Travelowkey"
HUONG_DAN = """TRAVELOWKEY: gợi ý điểm đến, món ăn, nơi ở và lịch trình du lịch

CÁCH CHẠY (Windows 10 hoặc 11, 64-bit, cần có mạng)
1. Bấm chuột phải vào file nén, chọn Extract All (Giải nén tất cả). Đừng chạy ngay trong cửa sổ file nén.
2. Mở thư mục vừa giải nén, bấm đúp Travelowkey.exe.
3. Nếu Windows hiện "Windows protected your PC": bấm More info, rồi Run anyway.
   Cảnh báo này hiện ra vì chương trình là đồ án, chưa mua chữ ký số.
4. Lần đầu, chương trình hỏi API key Gemini. Tạo key miễn phí tại https://aistudio.google.com/apikey,
   chép key, bấm chuột phải vào cửa sổ đen để dán, nhấn Enter.
5. Trình duyệt tự mở trang chatbot. Giữ cửa sổ đen mở trong lúc dùng, đóng cửa sổ đó để tắt.

LƯU Ý
- Key và lịch sử trò chuyện lưu riêng trên máy bạn, trong %LOCALAPPDATA%\\ChatbotDuLich (dán dòng này vào thanh địa chỉ
  của File Explorer để mở). Đừng gửi thư mục đó cho người khác. Muốn đổi key thì xóa file cau-hinh.txt trong đó rồi chạy lại.
- Khi có bản mới, trang chatbot hiện dòng gợi ý kèm nút tải. Giải nén bản mới rồi chạy, không phải dán lại key.
  Bản mới nhất luôn có tại https://tro-ly-du-lich.onrender.com/tai-ve
- Câu hỏi được gửi tới Google Gemini, và Google có thể dùng nội dung đó để cải thiện sản phẩm. Đừng nhập thông tin cá nhân.
- Giá và giờ mở cửa có thể đã thay đổi, hãy kiểm tra lại trước khi đi.

© 2026–2027 HIPNOSfrfr123 và nhóm phát triển Travelowkey. Vui lòng không sao chép hay phát hành lại khi chưa được đồng ý.
Bản quyền: xem LICENSE.md. Nguồn và giấy phép dữ liệu: xem DATA_LICENSE.md.
"""


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--rid", default="win-x64")
    ap.add_argument("--ra", type=Path, default=GOC / "dist")
    a = ap.parse_args()
    lich_su = json.loads((GOC / "cap_nhat.json").read_text("utf-8"))
    ban = re.search(r'Version = "v([\d.]+)', (GOC / "backend/DuLichChatbot/Program.cs").read_text("utf-8")).group(1)
    if lich_su[0]["phienBan"] != ban:
        sys.exit(f"Program.cs là bản {ban} nhưng cap_nhat.json mới tới bản {lich_su[0]['phienBan']}. Hãy thêm mục cho bản {ban}.")
    dich = a.ra / f"{TEN}-{a.rid}" / TEN
    tep_nen = a.ra / f"{TEN}-{a.rid}.zip"
    if dich.parent.exists() or tep_nen.exists():
        sys.exit(f"Đã có {dich.parent} hoặc {tep_nen}. Hãy đổi --ra hoặc tự dọn bản cũ.")

    with tempfile.TemporaryDirectory() as tam:
        subprocess.run(["dotnet", "publish", str(GOC / "backend/DuLichChatbot"), "-c", "Release", "-r", a.rid,
                        "-p:GoiChiaSe=true", "-o", tam, "-nologo", "-v", "q"], check=True)
        duoi = ".exe" if a.rid.startswith("win") else ""
        dich.mkdir(parents=True)
        shutil.copy2(Path(tam) / f"DuLichChatbot{duoi}", dich / f"{TEN}{duoi}")
        for p in Path(tam).glob("*e_sqlite3.*"):
            shutil.copy2(p, dich)
        shutil.copytree(Path(tam) / "wwwroot", dich / "wwwroot")
    (dich / "prompts").mkdir()
    shutil.copy2(GOC / "prompts/system_prompt_v4.md", dich / "prompts")
    shutil.copy2(GOC / "LICENSE.md", dich)
    shutil.copy2(GOC / "DATA_LICENSE.md", dich)
    (dich / "HUONG-DAN.txt").write_bytes(b"\xef\xbb\xbf" + HUONG_DAN.replace("\n", "\r\n").encode())

    # Chép CSDL rồi xóa nhật ký trò chuyện lúc chạy thử; VACUUM để nội dung cũ không còn sót trong file
    db = dich / "du_lich.db"
    shutil.copy2(GOC / "02_Data_DuLich/du_lich.db", db)
    c = sqlite3.connect(db)
    for bang in ("llm_usage", "chat_messages", "chat_sessions"):
        c.execute(f"DELETE FROM {bang}")
    c.commit()
    c.execute("VACUUM")
    c.execute("PRAGMA journal_mode=DELETE")
    c.close()

    with zipfile.ZipFile(tep_nen, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for p in sorted(dich.rglob("*")):
            if p.is_file():
                z.write(p, p.relative_to(dich.parent))
    # Đính kèm file này cùng file nén khi phát hành trên GitHub: trang tải và bản Windows cũ đọc nó để biết bản mới nhất
    (a.ra / "phien-ban.json").write_text(json.dumps({
        "dungLuongMB": round(tep_nen.stat().st_size / 1e6, 1),
        "sha256": hashlib.sha256(tep_nen.read_bytes()).hexdigest(),
        "trangTai": "https://tro-ly-du-lich.onrender.com/tai-ve",
        "lichSu": lich_su}, ensure_ascii=False, indent=2), "utf-8")
    print(tep_nen, f"{tep_nen.stat().st_size / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
