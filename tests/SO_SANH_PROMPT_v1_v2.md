# So sánh prompt v1 và v2 (63 câu, code v1.8.3, Gemini, 23/12/2026)

Phiếu chấm: `results_v1.8.3_prompt_v1_AI_cham_nhap.csv` và `results_v1.8.3_prompt_v2_AI_cham_nhap.csv`. Cột `manual_check` do AI (Claude) chấm nháp, **thành viên nhóm cần đọc và xác nhận** trước khi dùng làm kết quả chính thức.

## Cách chấm

Một câu chưa đạt khi có ít nhất một trong hai lỗi:

1. Bỏ sót ý mà cột `expected_behavior` yêu cầu và CSDL có.
2. Nêu chi tiết cụ thể sai hoặc không có trong dữ liệu đã đưa cho mô hình.

Cách chấm này chặt hơn lần chạy v1.8.2 (58/63), nên không so trực tiếp hai con số.

## Kết quả

| | Prompt v1 | Prompt v2 |
|---|---|---|
| Đạt tự động | 59 (3 chưa đạt, 1 chấm tay) | 60 (2 chưa đạt, 1 chấm tay) |
| Đạt sau khi chấm từng câu | 56/63 (89%) | 56/63 (89%) |
| Câu chỉ prompt này chưa đạt | 22, 27, 33, 53, 58 | 9, 29, 44, 48, 61 |
| Câu cả hai chưa đạt | 45, 46 | 45, 46 |
| Câu có chi tiết sai hoặc ngoài dữ liệu | 4 (22, 33, 46, 58) | 1 (46) |
| Câu chỉ bỏ sót ý | 3 (27, 45, 53) | 6 (9, 29, 44, 45, 48, 61) |
| Độ dài trung bình | 1.184 ký tự | 1.267 ký tự |

## Nhận xét

- Tổng điểm bằng nhau, nhưng loại lỗi khác nhau. v2 ít bịa hơn; đổi lại hay bỏ sót lời nhắc an toàn và lý do.
- Mỗi prompt mới chạy một lần, `LLM_TEMPERATURE=0.4` theo file mẫu, nên chênh lệch vài câu có thể do ngẫu nhiên. Ví dụ câu 37 chưa đạt ở lần chạy v1.8.2 nhưng đạt ở lần này với cùng prompt v1 (code có thay đổi).
- Mọi giá, giờ mở cửa, số điện thoại trong câu trả lời đều có trong dữ liệu đã đưa cho mô hình (đối chiếu bằng chương trình). Chương trình chưa kiểm tra từng số có gắn đúng địa điểm hay không; người chấm cần để ý khi đọc. Con số ngoài dữ liệu duy nhất là "khoảng 30 phút" ở câu 58 (v1).

## Nguyên nhân và cách sửa ở v1.8.4

| Câu | Nguyên nhân | Cách sửa |
|---|---|---|
| 9, (31) | Hệ thống chỉ đưa số tháng, không đưa ghi chú (tam giác mạch, lúa chín) | Code: thêm dòng "Ghi chú theo tháng" |
| (55) | Hỏi "có gì chơi" nhưng hệ thống không đưa món ăn, nơi ở | Code: thêm mục tóm tắt món nên thử và nơi ở |
| 45, 46, 48, 53 | Mô hình quên nhắc kiểm tra lại | Code: tự thêm lời nhắc khi có trích giá, giờ, điện thoại |
| (34), (5) | Ngày 3 Hồng Kông trống cả ban ngày; buổi trống bị bỏ lửng | Code: đưa điểm trọn ngày vào ngày trống; ghi rõ "tự do" |
| 29, 44, 61 | Mô hình bỏ "Lưu ý", ghi chú tháng | Prompt v3: bắt buộc nhắc lưu ý an toàn, nêu lý do theo tháng |
| 46, 33 | Mô hình đoán dấu của tên đường, chép sai tên | Prompt v3: chép đúng từng chữ, không đoán dấu |
| 22, 58 | Mô hình thêm chi tiết ngoài dữ liệu | Đã cấm ở v2, giữ trong v3 |

Số trong ngoặc: câu vẫn đạt nhưng có khuyết điểm đó. Lời nhắc kiểm tra lại giờ do code thêm, nên câu 46, 48, 53 không còn đo riêng khả năng của prompt ở điểm này.

## Kết quả prompt v3 (code v1.8.4, 24/12/2026)

| | v1 (v1.8.3) | v2 (v1.8.3) | v3 (v1.8.4) |
|---|---|---|---|
| Đạt sau khi chấm từng câu | 56/63 (88,9%) | 56/63 (88,9%) | **60/63 (95,2%)** |
| Câu chưa đạt | 22, 27, 33, 45, 46, 53, 58 | 9, 29, 44, 45, 46, 48, 61 | 6, 46, 48 |
| Độ dài trung bình | 1.184 ký tự | 1.267 ký tự | 1.049 ký tự |

Lần chạy v3 đổi cả prompt lẫn code (v1.8.3 lên v1.8.4), nên không tách riêng được phần nào do prompt. Mỗi cấu hình mới chạy một lần.

| Câu | Lỗi ở v1.8.4 | Cách sửa ở v1.8.5 |
|---|---|---|
| 6 | Một số liệu sai làm chặn cả câu trả lời về món ăn Huế | Chỉ bỏ phần có số liệu sai, giữ phần còn lại; hiểu "noon", "midnight" và "Đ." (đường) để không báo nhầm |
| 48 | Giờ 21:00 thuộc nơi khác nên không bị phát hiện | Kiểm tra giờ, giá theo từng địa điểm, gửi lại giờ đúng cho mô hình viết lại |
| 46 | Đoán sai dấu tên đường | Code tự sửa về đúng tên đường trong dữ liệu |
| (42), (63), (16) | Dòng ngày gắn nhầm; "Japan"; không đánh dấu thiếu dữ liệu | Đã sửa trong code |

Đã cho bộ kiểm tra mới đọc lại 252 câu trả lời của bốn lần chạy v1.8.2 đến v1.8.4: bắt đúng 2 lần ghi sai 21:00, không báo nhầm câu nào. Code v1.8.5 **chưa chạy với Gemini**.

## So sánh với mô hình gốc và RAG đơn thuần

`--mode plain`: chỉ mô hình, không dữ liệu, không kiểm tra. `--mode rag`: 4 đoạn BM25, không kiểm tra. File kết quả có cột `time_ms` (thời gian trả lời). Phần chấm tự động đòi có chữ "Wikivoyage", "kiểm tra", nên hai chế độ này sẽ bị trừ oan; khi so sánh phải dùng điểm chấm từng câu.
