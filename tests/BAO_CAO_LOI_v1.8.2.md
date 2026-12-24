# Báo cáo lỗi, lần chạy v1.8.2 (63 câu, Gemini, prompt v1, 23/12/2026)

Phiếu chấm: `results_v1.8.2_AI_cham_nhap.csv`. Cột `manual_check` do AI (Claude) chấm nháp, **thành viên nhóm cần đọc và xác nhận** trước khi dùng làm kết quả chính thức.

## Kết quả

| Cách chấm | Đạt | Chưa đạt | Ghi chú |
|---|---|---|---|
| Tự động | 59 | 1 | 3 câu cần chấm tay |
| Chấm nháp từng câu | 58 (92%) | 5 | câu 22, 37, 46, 62, 63 |

Chấm tự động chỉ tìm từ khóa nên bỏ lọt câu 46 và 63.

## Phân loại lỗi

| Loại lỗi | Câu | Biểu hiện | Nguyên nhân | Cách xử lý |
|---|---|---|---|---|
| Mô hình thêm thông tin ngoài dữ liệu | 22, (58) | "hộ chiếu còn hạn ít nhất 6 tháng"; "quốc lộ 46" | Prompt chưa cấm đủ rõ | Prompt v2, quy tắc 1 và 5 |
| Mô hình bỏ sót dữ liệu có sẵn | 37, 46, (27) | Không nêu tháng đẹp của Cô Tô; hỏi giá rẻ mà không nêu giá | Prompt chưa bắt buộc | Prompt v2, quy tắc 2b và mục 3 |
| Truy xuất đưa thiếu dữ liệu | 62, 63 | Tự kể món ăn, sai tên "bánh bạch hoa"; gợi ý ngắm lá vàng ở nơi không có ghi chú lá vàng | Ngữ cảnh không có món ăn; chỉ lọc theo tháng | Code v1.8.3: kèm món của từng nơi; tìm ghi chú theo mùa |
| Xếp lịch chưa hợp lý | 59, (3, 13, 32, 38) | Quảng Trị 2 ngày chỉ có 2 điểm; buổi sáng dồn 5,5 giờ, buổi chiều trống | Không ghép các điểm xa khác khu vực; không giới hạn buổi sáng | Code v1.8.3: ghép điểm cùng vùng, chuyển bớt sang chiều |
| Dòng ngày cập nhật thừa | (33, 36, 59) | Ghi ngày cập nhật giá dù câu trả lời không nêu giá | Nhầm "tháng 10", "1.5 giờ" thành giá, giờ | Code v1.8.3: chỉ xét dòng có nêu giá, giờ mở cửa, điện thoại |
| Trình bày | (4, 51, 57) | Tiêu đề ###, chép nguyên ngoặc vuông | Prompt chưa nói rõ | Prompt v2 |

Số trong ngoặc: câu vẫn đạt nhưng có khuyết điểm đó.

## Dữ liệu cần xử lý

Trong 439 cơ sở trong nước có số điện thoại, khoảng 250 số ghi theo mã vùng cũ (đổi năm 2017), di động 11 số cũ hoặc sai độ dài, ví dụ Bến Tre +84 75, Huế +84 54. Chưa sửa.

**Đính chính 24/12/2026:** câu 48 cũng chưa đạt (ghi Great Court mở đến 21:00, dữ liệu ghi 23:00), nên kết quả chấm nháp của lần này là 57/63, không phải 58/63.

## So sánh prompt v1 và v2

Đã chạy ngày 23/12/2026 trên code v1.8.3, xem `SO_SANH_PROMPT_v1_v2.md`.
