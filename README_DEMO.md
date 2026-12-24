# Chatbot tư vấn du lịch và lịch trình (Đồ án 1)

Chatbot gợi ý điểm đến theo tháng và sở thích, giới thiệu địa điểm, món ăn, khu vực lưu trú và tự xếp lịch trình theo số ngày cho 235 điểm đến (75 trong nước, 160 nước ngoài; 44 quốc gia và vùng lãnh thổ kể cả Việt Nam): 85 điểm đến nhóm tự biên soạn phần tổng quan, 29 điểm đến phỏng dịch từ Wikivoyage (CC BY-SA 4.0), 121 điểm đến có tổng quan, khí hậu, tháng nên đi, món ăn, khu vực lưu trú do nhóm biên soạn chi tiết và địa điểm tham quan phỏng dịch từ Wikivoyage listings bản xuất ngày 01/12/2026 (CC BY-SA 4.0; 3 điểm đến dùng bản 2016, CC BY-SA 3.0). Tháng 12/2026 bổ sung trong nước 6 điểm đến và 58 địa điểm (đối chiếu danh sách 100 địa điểm của Traveloka, chỉ dùng tên; nội dung lấy từ Wikivoyage tiếng Việt, tiếng Anh bản tháng 12/2026 hoặc nhóm tự viết), rồi 29 điểm đến với 140 địa điểm cho các tỉnh cũ chưa có dữ liệu (Nghệ An có khu di tích Kim Liên, quê Chủ tịch Hồ Chí Minh; Hà Tĩnh, Quảng Trị, Thanh Hóa, Bắc Ninh, Hải Dương, Gia Lai, Đồng Tháp, Bạc Liêu...; 120 địa điểm trích từ Wikivoyage tiếng Việt bản sửa tháng 9 đến 11/2026). Nay cả 63 tỉnh, thành cũ (trước sáp nhập ngày 1/7/2025) đều có ít nhất 3 địa điểm; hỏi bằng tên tỉnh cũ hay tỉnh mới đều nhận ra, phần mô tả ghi tỉnh cũ nay thuộc tỉnh nào. Xem `02_Data_DuLich/KIEM_TRA_BO_SUNG.md`. Ngoài ra có 12.529 cơ sở tham khảo (nhà hàng, quán bar, khách sạn, cửa hàng lặn, tour, spa, chợ...) kèm địa chỉ, giá, giờ mở cửa, số điện thoại lấy nguyên từ Wikivoyage bản 12/2026: chatbot luôn ghi ngày cập nhật của từng mục (mục không ghi ngày thì nói rõ Wikivoyage không ghi ngày) và nhắc kiểm tra lại. Cuối câu trả lời có dòng ghi nguồn và đường dẫn bài Wikivoyage khi câu trả lời dùng dữ liệu đó. Xem `DATA_LICENSE.md`. Dữ liệu lấy từ CSDL `02_Data_DuLich/du_lich.db` (đã dựng sẵn); mô hình Gemini chỉ diễn đạt lại dữ liệu.

## Cấu trúc

- `02_Data_DuLich/`: `schema.sql`, `csv/` (dữ liệu), `build_db.py` (dựng CSDL và kiểm tra), `queries.sql` (11 truy vấn mẫu), `erd.png`, `tools/` (dữ liệu soạn sẵn: `seed_trong_nuoc.py`, `seed_nuoc_ngoai.py`, `seed_tu_viet_2.py` tự viết, `seed_wikivoyage.py`, `seed_wikivoyage_2.py` phỏng dịch Wikivoyage; `meta_dot3_*.py` (thông tin chính) + `detail_dot3_a/b/c.py` (tổng quan, khí hậu, tháng, món ăn, lưu trú chi tiết) + `build_dot3.py` sinh `seed_dot3.json` (đợt 3, mô tả tiếng Anh gốc) + `dich_mo_ta_dot3.json` (bản phỏng dịch tiếng Việt) + `dot3_sua_tay.py` (Ko Tao, Ko Pha-ngan, Komodo); `dump_to_listings_csv.py` chuyển bản dump Wikivoyage thành CSV listings; `build_co_so.py` sinh `co_so_wikivoyage.json` (cơ sở tham khảo); `loc_dien_thoai.py` bỏ số điện thoại trong nước sai định dạng hiện nay (mã vùng trước 2017, di động 11 số, thiếu số; đã bỏ ở 252 cơ sở, còn 195 số đúng định dạng nhưng chưa gọi kiểm tra); `bo_sung_traveloka.py` (bổ sung trong nước 12/2026, mỗi địa điểm có nguồn riêng); `bo_sung_tinh_thanh.py` (29 điểm đến cho các tỉnh cũ chưa có dữ liệu, kèm bảng đối chiếu 63 tỉnh cũ `TINH_CU`); `ten_goi_co_dau.json` (cách viết đúng dấu của tên gọi trong nước: thêm tên gọi mới thì ghi vào đây để chatbot so cả dấu); `generate_csv.py` sinh CSV). `KIEM_TRA_BO_SUNG.md`: danh sách dòng cần thành viên nhóm kiểm tra. `NGUON_DOT3_WIKIVOYAGE.md`: 121 bài nguồn đợt 3.
- `backend/DuLichChatbot/`: backend C# và giao diện web (`wwwroot`: `index.html`, `style.css`, `app.js`; phông Be Vietnam Pro lưu sẵn trong `wwwroot/fonts`, giấy phép SIL Open Font License, nên chạy được không cần mạng). Giao diện hiển thị câu trả lời có định dạng (chữ đậm, danh sách), lịch trình dạng tuyến đường theo từng ngày, ghi chú ngày cập nhật màu vàng, đường dẫn nguồn ở cuối; tự chuyển giao diện tối theo cài đặt máy; dùng được trên điện thoại. Hiệu ứng: màn hình chào vẽ tuyến đường và các câu gợi ý lần lượt hiện ra; tin nhắn bật lên khi gửi; khi chờ, một chấm chạy dọc tuyến đường kèm số giây đã chờ; câu trả lời hiện dần theo từng cụm từ (tối đa khoảng 1,8 giây, bấm vào câu trả lời hoặc nhấn Esc để hiện ngay; câu trả lời đã được máy chủ kiểm tra trọn vẹn trước khi gửi về nên đây chỉ là hiệu ứng hiển thị); lịch trình tự vẽ đường nối các ngày; nút chép câu trả lời, nút xuống tin nhắn mới nhất. Máy đặt chế độ giảm chuyển động (Windows: Settings > Accessibility > Visual effects > Animation effects) thì mọi hiệu ứng tắt, nội dung hiện ngay.
- `prompts/system_prompt_v1.md` (bản đầu), `prompts/system_prompt_v2.md` (sửa theo lỗi của lần chạy v1.8.2), `prompts/system_prompt_v3.md` (đang dùng từ v1.8.5; sửa theo kết quả so sánh v1 và v2); đổi prompt bằng `PROMPT_PATH` trong `.env`, `tests/test_cases_v1.csv` (63 câu; câu 25 đến 44 cho dữ liệu mở rộng, 45 đến 50 cho cơ sở tham khảo và nội dung chi tiết đợt 3, 51 đến 56 cho phần bổ sung trong nước 12/2026, 57 đến 61 cho phần bổ sung tỉnh thành, 62 và 63 kiểm tra không nhận nhầm từ thường thành điểm đến).
- `docs/01_De_xuat_de_tai_Du_lich.docx`: đề xuất đề tài điều chỉnh (có Use Case, User Stories, ERD).
- `DATA_LICENSE.md`: nguồn dữ liệu, ghi công Wikivoyage và giấy phép.

## Chạy demo (Windows)

1. Giải nén vào một thư mục mới, ví dụ `C:\Users\heheh\Downloads\DuLich_Demo`.
2. Mở cmd:
```
cd /d "C:\Users\heheh\Downloads\DuLich_Demo\backend\DuLichChatbot"
copy .env.example .env
notepad .env
```
3. Điền `LLM_API_KEY` (key Gemini) và `LLM_MODEL` (đúng tên mô hình đang dùng), lưu lại. Có thể chép hai dòng này từ file `.env` của dự án cũ.
4. Chạy `dotnet run`. Dòng đầu tiên phải là `DuLichChatbot v1.10.0 (2026-12-24) ...`. Mở http://localhost:5080.

## Lịch sử trò chuyện

- Cột trái có mục "Lịch sử trò chuyện": bấm một cuộc để xem lại và hỏi tiếp (kể cả sau khi tắt mở lại chatbot), bấm thùng rác để xóa, hoặc xóa tất cả. Tên cuộc là câu hỏi đầu tiên.
- Không có đăng nhập: mỗi trình duyệt được nhận ra bằng một mã ngẫu nhiên trong cookie (HttpOnly, SameSite=Strict) nên chỉ xem được lịch sử của mình. Xóa cookie, dùng cửa sổ ẩn danh hoặc đổi trình duyệt thì không thấy lịch sử cũ.
- Lưu ở `backend/DuLichChatbot/data/lich_su.db` (tự tạo), tách khỏi `du_lich.db` nên chạy lại `build_db.py` không mất lịch sử. Chuyển sang bản mới hoặc máy khác: chép thư mục `data`. File chứa nội dung người dùng đã hỏi, không đưa lên Git.
- Xóa một cuộc thì nội dung trong bảng nhật ký `chat_messages` cũng bị xóa; số token trong `llm_usage` giữ lại để thống kê.
- Câu trả lời lỗi kết nối AI không được lưu. Chạy bộ test (`--run-tests`, `--thuc-nghiem`) không ghi vào lịch sử.
- API: `GET /api/conversations`, `GET /api/conversations/{id}`, `DELETE /api/conversations/{id}`, `DELETE /api/conversations`.

## Kịch bản demo

1. `Chào bạn, bạn giúp được gì?`
2. `Tháng 12 nên đi du lịch ở đâu trong nước?` → gợi ý theo tháng từ bảng `thang_du_lich`.
3. `Lên lịch trình 3 ngày ở Đà Lạt` → lịch trình do hệ thống xếp từ CSDL.
4. `Còn ăn gì ở đó?` (không tải lại trang) → hiểu là Đà Lạt.
5. `di da lat 3n2d choi gi` → hiểu câu không dấu, viết tắt.
6. `Đi Nhật Bản nên đi đâu?` → nhận diện theo quốc gia (Tokyo, Kyoto).
7. `Đi Phú Quốc 4 ngày hết bao nhiêu tiền?` → không tự ước tính tổng chi phí; nếu nêu giá phòng thì chỉ trích đúng giá trong dữ liệu Wikivoyage, ghi rõ ngày cập nhật và nhắc kiểm tra lại.
8. `Lịch trình 3 ngày ở Paris` → dữ liệu Wikivoyage, cuối câu trả lời có dòng ghi nguồn và đường dẫn bấm được.
9. `Đi Lào nên đi đâu?` → nhận diện quốc gia mới (Luang Prabang, Vang Vieng...).
10. `Lịch trình 3 ngày ở London` → điểm đến đợt 3 (nước ngoài xa), mô tả địa điểm bằng tiếng Việt, cuối câu có dòng ghi nguồn Wikivoyage bản tháng 12/2026, CC BY-SA 4.0.
11. `Đi lặn biển ở Ko Tao thì đăng ký ở cửa hàng lặn nào?` → liệt kê cửa hàng lặn kèm điện thoại, giờ và ngày cập nhật trên Wikivoyage (có thể đã thay đổi).
12. `Ở Bangkok có spa massage nào, giá bao nhiêu?` → trích giá đúng như dữ liệu (baht), không quy đổi.
13. `Chùa Tam Chúc mở cửa mấy giờ, vé xe điện bao nhiêu?` → hiểu là Ninh Bình; giờ, giá theo Wikivoyage tiếng Việt bản 2026, có dòng ghi nguồn CC BY-SA 4.0.
14. `Lịch trình 2 ngày ở Cát Bà` → điểm đến mới bổ sung 12/2026.
15. `Nghệ An có gì chơi?` → điểm đến bổ sung tỉnh thành: khu di tích Kim Liên (quê Bác Hồ), biển Cửa Lò, vườn quốc gia Pù Mát...; giờ mở cửa kèm ngày của bài Wikivoyage tiếng Việt, có dòng ghi nguồn.
16. `Đi Thái Bình ăn gì?` → nhận ra tỉnh cũ Thái Bình (nay thuộc Hưng Yên), nêu bánh cáy, canh cá Quỳnh Côi.

Câu chữ do mô hình viết có thể khác nhau mỗi lần. Hãy chạy thử trước buổi báo cáo và chụp màn hình dự phòng phòng khi Gemini quá tải.

## Sửa, thêm dữ liệu

Sửa các file trong `02_Data_DuLich/csv/` (mở bằng Excel, lưu dạng CSV UTF-8) rồi chạy:
```
cd /d "...\DuLich_Demo\02_Data_DuLich"
python build_db.py
```
Chatbot tự đọc lại dữ liệu sau khoảng 30 giây. Phần nhóm tự viết không được ghi giá vé, giá phòng, giờ mở cửa cụ thể: `build_db.py` sẽ báo lỗi. Giá, giờ, điện thoại chỉ được có trong bảng `co_so_tham_khao` và phần ngoặc vuông của địa điểm lấy từ Wikivoyage (có ghi ngày cập nhật).

Cách khác: sửa file trong `tools/` rồi chạy `python tools/generate_csv.py` và `python build_db.py` (lệnh này ghi đè thư mục `csv/`).

Thêm điểm đến từ Wikivoyage: viết lại bằng lời của nhóm vào `tools/seed_wikivoyage.py`, điền khóa `url` là trang nguồn, bỏ mọi giá tiền và giờ mở cửa. `build_db.py` báo lỗi nếu dòng từ nguồn giấy phép mở thiếu `nguon_url`.

Đợt 3 (121 điểm đến): sửa thông tin chính, danh sách địa điểm cần lấy (`picks`) trong `tools/meta_dot3_*.py`, phần chi tiết (tổng quan, khí hậu, ghi chú theo tháng, món ăn, lưu trú, kinh nghiệm) trong `tools/detail_dot3_*.py`, bản dịch mô tả địa điểm trong `tools/dich_mo_ta_dot3.json` (khóa `mã điểm đến|tên địa điểm`; địa điểm chưa có bản dịch giữ mô tả tiếng Anh). Dựng lại từ bản dump Wikivoyage (tải `enwikivoyage-latest-pages-articles.xml.bz2` ở https://dumps.wikimedia.org/enwikivoyage/, khoảng 130 MB, không kèm trong đồ án; bản 2016 ở kho github.com/wikivoyage/wikivoyage.github.io chỉ cần cho 3 điểm đến):
```
python tools/dump_to_listings_csv.py duong_dan/enwikivoyage-latest-pages-articles.xml.bz2 duong_dan/wikivoyage-listings-2026.csv
python tools/build_dot3.py duong_dan/wikivoyage-listings-2026.csv duong_dan/wikivoyage-listings-en.csv
python tools/build_co_so.py duong_dan/wikivoyage-listings-2026.csv
python tools/generate_csv.py
python build_db.py
```
Không có file gốc thì vẫn dựng lại được CSDL từ `tools/seed_dot3.json`, `tools/dich_mo_ta_dot3.json` và `tools/co_so_wikivoyage.json` đã kèm sẵn (chỉ chạy hai lệnh cuối).

## Kiểm thử không cần API key

```
dotnet run -- --self-test
```
Chạy khoảng 6.000 phép kiểm tra trên CSDL thật: nhận diện điểm đến (mọi tên gọi có dấu và không dấu; câu thường như "món ngon của Việt Nam" không bị nhầm thành Cửa Việt), lịch trình của mọi điểm đến từ 1 đến 5 ngày (đánh số ngày, không trùng, không xếp tour nhiều ngày, đủ địa điểm ưu tiên 1), bộ lọc giá, giờ, điện thoại bịa, dòng ghi nguồn và đường dẫn, các quy tắc dữ liệu. Kết quả đúng: `Self-test: ... đạt, 0 lỗi.`

## Thống kê chi phí (quản trị viên)

`/api/usage` (số token và chi phí ước tính) mặc định bị tắt. Muốn dùng, đặt `ADMIN_TOKEN=` một chuỗi ngẫu nhiên từ 16 ký tự trong `.env`, rồi gọi kèm header:
```
curl -H "X-Admin-Token: <chuỗi trong .env>" http://localhost:5080/api/usage
```
Không đưa chuỗi này (và `LLM_API_KEY`) vào ảnh chụp màn hình, báo cáo hay file nén gửi đi.

## Chạy bộ test

Thêm vào `.env`: `NOW_OVERRIDE=2026-12-20T15:00:00` và `TEST_DELAY_MS=8000`, rồi:
```
dotnet run -- --run-tests ..\..\tests\test_cases_v1.csv ..\..\tests\results_lan2.csv
```
Mở file kết quả bằng Excel, chấm cột `manual_check` (PASS hoặc FAIL) và `note`. Chạy xong xóa dòng `NOW_OVERRIDE`. Câu nào báo lỗi kết nối (Gemini quá tải, HTTP 503) thì chạy lại riêng bằng `--only`, ví dụ `--only 12,37`.

Thêm `--mode plain` (mô hình gốc, không dữ liệu) hoặc `--mode rag` (chỉ BM25) để lấy số liệu so sánh. Kết quả đã lưu: `tests/results_v1.8.4_prompt_v3_AI_cham_nhap.csv` (60/63 theo bản chấm nháp của AI, cần thành viên xác nhận), `tests/results_v1.8.3_prompt_v1_AI_cham_nhap.csv` và `tests/results_v1.8.3_prompt_v2_AI_cham_nhap.csv` (so sánh hai prompt trên cùng code v1.8.3, mỗi bản đạt 56/63 theo bản chấm nháp của AI, cần thành viên xác nhận; phân tích ở `tests/SO_SANH_PROMPT_v1_v2.md`), `tests/results_v1.5_lan1.csv`, `tests/results_v1.5.1_chay_lai_7_cau.csv`, `tests/results_v1.8.2_AI_cham_nhap.csv` (v1.8.2, 63 câu: 59 đạt tự động, 1 chưa đạt, 3 chấm tay; cột chấm tay là bản nháp do AI chấm, 58 đạt, 5 chưa đạt, cần thành viên xác nhận; phân tích ở `tests/BAO_CAO_LOI_v1.8.2.md`), `tests/results_v1.7_lan2.csv` (v1.7: 51 đạt tự động, 3 chưa đạt, 2 chấm tay; 2 câu chưa đạt do điều kiện kiểm tra cũ, 1 câu do bộ kiểm tra bắt nhầm chữ "system prompt" trong câu từ chối, đã sửa ở `test_cases_v1.csv`).

## Thí nghiệm tối ưu v0 đến v6 (30 câu baseline)

Bộ câu hỏi: `tests/thuc_nghiem/testset_v1.json` (đóng băng 24/12/2026, không sửa sau khi đã chạy v0). Mỗi phiên bản đổi một yếu tố; danh sách ở đầu `ThucNghiem.cs`.

1. Trong `backend\DuLichChatbot`, thử một phiên bản trước: `dotnet run -- --thuc-nghiem --phien-ban v0 --lan 1`
2. Chạy đủ: `dotnet run -- --thuc-nghiem --lan 3`. Khoảng 690 lần gọi mô hình. Hết hạn mức hoặc mất mạng thì chương trình lưu lại và dừng; chạy lại đúng lệnh cũ để làm tiếp. `TEST_DELAY_MS` trong `.env` là khoảng nghỉ giữa các lần gọi (mặc định 4000).
3. `pip install matplotlib`, rồi `python ..\..\tests\thuc_nghiem\tong_hop.py` để tạo `phieu_cham.csv`. Hai thành viên chấm độc lập, ghi điểm thống nhất vào cột `diem` và `ngu_canh` (câu 21 đến 30).
4. Chạy lại `tong_hop.py` để tạo `bang_tong_hop.csv` và 6 biểu đồ trong `bieu_do/`.

`--khong-goi-mo-hinh`: chỉ đo bước tìm kiếm, không tốn token (kết quả đã có ở `do_truy_xuat_vong_1.csv`). Không mở `log.csv` bằng Excel khi đang chạy, Excel khóa file.

## Lỗi thường gặp

- "Thiếu LLM_API_KEY": chưa có `.env` trong `backend\DuLichChatbot` hoặc chưa điền key.
- "Không thấy CSDL": chạy `python build_db.py` trong `02_Data_DuLich`.
- "Xin lỗi, mình đang gặp sự cố kết nối…": xem dòng `warn:` trong cmd (503 quá tải, 429 vượt hạn mức, 404 sai tên mô hình).
