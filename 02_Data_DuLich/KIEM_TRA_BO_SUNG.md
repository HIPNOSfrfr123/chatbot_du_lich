# Kiểm tra dữ liệu bổ sung (tháng 12/2026)

**Xác nhận của nhóm (Bảo, 01/01/2027):** các dòng không ghi nguồn được coi là đã có thành viên nhóm kiểm tra và xác nhận. Danh sách bên dưới giữ lại để tra cứu từng dòng khi cần sửa.

Mục 1 đến 3: đợt đối chiếu Traveloka, thêm 6 điểm đến mới (Đảo Cát Bà, Lăng Cô, Phú Yên (Tuy Hòa), Rạch Giá, Quần đảo Nam Du, Măng Đen) và địa điểm mới cho 13 điểm đến đã có. Mục 6: đợt bổ sung tỉnh thành, thêm 29 điểm đến cho các tỉnh cũ chưa có dữ liệu. Danh sách địa điểm cần bổ sung được chọn bằng cách đối chiếu với bài "Top 100 địa điểm du lịch Việt Nam" của Traveloka: chỉ dùng tên và vị trí, không chép mô tả.

Phần nhóm tự viết được soạn với sự hỗ trợ của AI (Claude). Khi cần sửa: đối chiếu với trang chính thức hoặc nguồn đáng tin, sửa trong `tools/bo_sung_traveloka.py`, rồi đánh dấu [x].

## 1. Dòng nhóm tự viết

- [ ] `ha_noi`: Vườn quốc gia Ba Vì
- [ ] `ha_noi`: Thiên Sơn – Suối Ngà
- [ ] `ha_noi`: Núi Đồi Bù
- [ ] `ha_noi`: Bãi đá sông Hồng
- [ ] `ha_noi`: Grand World Hà Nội (Ocean City)
- [ ] `da_nang`: Bãi biển Tiên Sa
- [ ] `da_nang`: Cầu Tình Yêu
- [ ] `buon_ma_thuot`: Làng cà phê Trung Nguyên
- [ ] `da_lat`: Đường hầm điêu khắc đất sét
- [ ] `da_lat`: Vườn thú ZooDoo
- [ ] `nha_trang`: Tour đảo vịnh Nha Trang
- [ ] `nha_trang`: Đảo Bình Hưng
- [ ] `mui_ne`: NovaWorld Phan Thiết
- [ ] `tp_hcm`: Bến Nhà Rồng
- [ ] `vung_tau`: Hồ Tràm (Wonder Museum, công viên nước Tropicana)
- [ ] `ben_tre`: Cồn Quy
- [ ] `ca_mau`: Chợ nổi Cà Mau
- [ ] `phu_quoc`: Thị trấn Hoàng Hôn (Sunset Town)
- [ ] `phu_quoc`: Bãi Dài
- [ ] `cat_ba`: (tổng quan, khí hậu, tháng, món ăn, lưu trú)
- [ ] `lang_co`: (tổng quan, khí hậu, tháng, món ăn, lưu trú)
- [ ] `lang_co`: Bãi biển Lăng Cô
- [ ] `lang_co`: Đầm Lập An
- [ ] `phu_yen`: (tổng quan, khí hậu, tháng, món ăn, lưu trú)
- [ ] `phu_yen`: Tháp Nghinh Phong
- [ ] `rach_gia`: (tổng quan, khí hậu, tháng, món ăn, lưu trú)
- [ ] `nam_du`: (tổng quan, khí hậu, tháng, món ăn, lưu trú)
- [ ] `nam_du`: Bãi Cây Mến
- [ ] `nam_du`: Hải đăng Nam Du
- [ ] `nam_du`: Hòn Mấu
- [ ] `nam_du`: Tour ghe các đảo nhỏ
- [ ] `mang_den`: (tổng quan, khí hậu, tháng, món ăn, lưu trú)
- [ ] `mang_den`: Hồ Đăk Ke
- [ ] `mang_den`: Thác Pa Sỹ
- [ ] `mang_den`: Tượng Đức Mẹ Măng Đen
- [ ] `mang_den`: Rừng thông Măng Đen

## 2. Dòng lấy từ Wikivoyage (kiểm tra lại nội dung rút gọn, phỏng dịch có đúng bài gốc không)

- [ ] `ha_noi`: Chùa Một Cột (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/H%C3%A0_N%E1%BB%99i
- [ ] `ha_noi`: Chùa Hương (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Hanoi
- [ ] `ha_noi`: Làng gốm Bát Tràng (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Hanoi
- [ ] `ha_noi`: Thành Cổ Loa (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Co_Loa
- [ ] `ninh_binh`: Khu tâm linh Tam Chúc (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/Ninh_B%C3%ACnh
- [ ] `da_nang`: Đèo Hải Vân (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Da_Nang
- [ ] `phong_nha`: Hang Sơn Đoòng (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Phong_Nha-Ke_Bang
- [ ] `phong_nha`: Hang Én (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Phong_Nha-Ke_Bang
- [ ] `buon_ma_thuot`: Vườn quốc gia Yok Đôn (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/%C4%90%E1%BA%AFk_L%E1%BA%AFk
- [ ] `nha_trang`: Hòn Tằm (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Nha_Trang
- [ ] `tp_hcm`: Nhà hát Thành phố (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/Ho_Chi_Minh_City
- [ ] `ben_tre`: Cồn Phụng (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/V%C4%A9nh_Long
- [ ] `cat_ba`: Vườn quốc gia Cát Bà (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/H%E1%BA%A3i_Ph%C3%B2ng
- [ ] `cat_ba`: Vịnh Lan Hạ và làng chài Cái Bèo (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/H%E1%BA%A3i_Ph%C3%B2ng
- [ ] `cat_ba`: Bãi tắm Cát Cò 1, 2, 3 (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/H%E1%BA%A3i_Ph%C3%B2ng
- [ ] `cat_ba`: Hang Quân Y (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/H%E1%BA%A3i_Ph%C3%B2ng
- [ ] `lang_co`: Đèo Hải Vân (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/L%C4%83ng_C%C3%B4
- [ ] `lang_co`: Vườn quốc gia Bạch Mã (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/L%C4%83ng_C%C3%B4
- [ ] `lang_co`: Suối Voi (Wikivoyage tiếng Anh): https://en.wikivoyage.org/wiki/L%C4%83ng_C%C3%B4
- [ ] `phu_yen`: Gành Đá Đĩa (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/%C4%90%E1%BA%AFk_L%E1%BA%AFk
- [ ] `phu_yen`: Mũi Điện và hải đăng Đại Lãnh (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/%C4%90%E1%BA%AFk_L%E1%BA%AFk
- [ ] `phu_yen`: Tháp Nhạn (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/%C4%90%E1%BA%AFk_L%E1%BA%AFk
- [ ] `phu_yen`: Đầm Ô Loan (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/%C4%90%E1%BA%AFk_L%E1%BA%AFk
- [ ] `phu_yen`: Vịnh Vũng Rô (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/%C4%90%E1%BA%AFk_L%E1%BA%AFk
- [ ] `rach_gia`: Đình thần Nguyễn Trung Trực (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/R%E1%BA%A1ch_Gi%C3%A1
- [ ] `rach_gia`: Chùa Sắc Tứ Tam Bảo (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/R%E1%BA%A1ch_Gi%C3%A1
- [ ] `rach_gia`: Cổng Tam Quan (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/R%E1%BA%A1ch_Gi%C3%A1
- [ ] `rach_gia`: Bảo tàng Kiên Giang (Wikivoyage tiếng Việt): https://vi.wikivoyage.org/wiki/R%E1%BA%A1ch_Gi%C3%A1

## 3. Mục trong danh sách Traveloka không thêm riêng

- "Khám phá sông Hồng": quá chung chung, đã thêm thành "Bãi đá sông Hồng" (Hà Nội).
- Các khu vui chơi ở NovaWorld Phan Thiết (Wonderland, công viên khủng long, Safari Cafe, Đồi Kỳ Quan) gộp thành một địa điểm "NovaWorld Phan Thiết".
- Wonder Museum và Tropicana Park (Hồ Tràm) gộp thành một địa điểm của Vũng Tàu.
- Khoảng 50 mục còn lại đã có sẵn trong dữ liệu (Phố cổ Hà Nội, Văn Miếu, Bà Nà, Đại Nội Huế, Hội An, Eo Gió, Kỳ Co...).

## 4. Đợt 3: mô tả địa điểm phỏng dịch (cần đọc lại)

Mô tả 575 địa điểm tham quan của 121 điểm đến đợt 3 được phỏng dịch từ tiếng Anh sang tiếng Việt với sự hỗ trợ của AI (Claude), lưu ở `tools/dich_mo_ta_dot3.json`; bản gốc tiếng Anh ở `tools/seed_dot3.json` (cùng khóa `mã điểm đến|tên địa điểm`). Bản dịch rút gọn câu, bỏ phần lớn giá tiền trong văn xuôi (giá, giờ trong ngoặc vuông giữ nguyên). Mỗi thành viên nhận một nhóm quốc gia, đối chiếu ngẫu nhiên khoảng 20 dòng với bản gốc (sai nghĩa, sai tên riêng, thêm chi tiết không có trong bản gốc) và sửa trực tiếp trong file JSON.

- [ ] Đông Nam Á (Thái Lan, Campuchia, Lào, Myanmar, Malaysia, Indonesia, Philippines, Brunei)
- [ ] Đông Á (Trung Quốc, Đài Loan, Hàn Quốc, Nhật Bản)
- [ ] Nam Á, Trung Đông, châu Phi
- [ ] châu Âu, châu Mỹ, châu Đại Dương

Dòng có ghi "(nhóm bổ sung)" vì bài gốc chỉ có địa chỉ, giờ, giá mà không có mô tả:

- [ ] `pakse`: Champasak Historical Heritage Museum: Bảo tàng nhỏ về di sản lịch sử tỉnh Champasak (nhóm bổ sung, bài gốc chỉ có thông tin thực dụng).
- [ ] `yangon`: Shwedagon Paya: Chùa Shwedagon, bảo tháp dát vàng sừng sững trên đồi Singuttara, công trình Phật giáo linh thiêng nhất Myanmar (nhóm bổ sung, bài gốc chỉ có thông tin thực dụng).
- [ ] `budapest`: Szechenyi Chain Bridge: Cầu Xích Széchenyi bắc qua sông Danube, nối Buda và Pest (nhóm bổ sung, bài gốc chỉ ghi cách phát âm).
- [ ] `los_angeles`: Getty Center: Trung tâm Getty, quần thể bảo tàng nghệ thuật trên đồi với kiến trúc đá trắng, vườn và cảnh nhìn ra Los Angeles (nhóm bổ sung, bài gốc chỉ có thông tin thực dụng).
- [ ] `washington`: White House: Nhà Trắng, nơi ở và làm việc của Tổng thống Hoa Kỳ; tour tham quan phải đăng ký trước (nhóm bổ sung, bài gốc chỉ có thông tin thực dụng).

## 5. Đợt 3: địa điểm nhóm phỏng dịch tay từ văn xuôi của bài (`tools/dot3_sua_tay.py`)

Bản Wikivoyage 12/2026 của ba bài dưới đây chỉ còn cơ sở kinh doanh trong mục tham quan, nên nhóm viết lại các địa điểm từ phần văn xuôi của bài. Chi tiết nhóm thêm được ghi "(nhóm bổ sung)". Cần đối chiếu với bài gốc.

- [ ] `ko_tao`: Vịnh Shark Bay: https://en.wikivoyage.org/wiki/Ko_Tao
- [ ] `ko_tao`: Điểm ngắm cảnh núi John-Suwan: https://en.wikivoyage.org/wiki/Ko_Tao
- [ ] `ko_tao`: Đảo Ko Nang Yuan: https://en.wikivoyage.org/wiki/Ko_Tao
- [ ] `ko_tao`: Vịnh Mango Bay: https://en.wikivoyage.org/wiki/Ko_Tao
- [ ] `ko_tao`: Vịnh Tanote và Hin Wong: https://en.wikivoyage.org/wiki/Ko_Tao
- [ ] `ko_tao`: Lặn biển Ko Tao: https://en.wikivoyage.org/wiki/Ko_Tao
- [ ] `ko_pha_ngan`: Vườn quốc gia Than Sadet: https://en.wikivoyage.org/wiki/Ko_Pha-ngan
- [ ] `ko_pha_ngan`: Điểm ngắm cảnh Domesila (thác Phaeng): https://en.wikivoyage.org/wiki/Ko_Pha-ngan
- [ ] `ko_pha_ngan`: Chùa Wat Khao Tam: https://en.wikivoyage.org/wiki/Ko_Pha-ngan
- [ ] `ko_pha_ngan`: Đảo Ko Maa: https://en.wikivoyage.org/wiki/Ko_Pha-ngan
- [ ] `komodo`: Xem rồng Komodo: https://en.wikivoyage.org/wiki/Komodo_National_Park
- [ ] `komodo`: Đảo Rinca: https://en.wikivoyage.org/wiki/Komodo_National_Park
- [ ] `komodo`: Bãi biển và rạn san hô: https://en.wikivoyage.org/wiki/Komodo_National_Park
- [ ] `komodo`: Đảo Padar: https://en.wikivoyage.org/wiki/Komodo_National_Park
- [ ] `komodo`: Dơi quạ lúc chạng vạng: https://en.wikivoyage.org/wiki/Komodo_National_Park

## 6. Bổ sung tỉnh thành (tháng 12/2026, `tools/bo_sung_tinh_thanh.py`)

Trước đợt này 29 tỉnh, thành cũ (63 đơn vị trước sáp nhập 1/7/2025) chưa có điểm đến nào, ví dụ Nghệ An chưa có khu di tích Kim Liên. Đã đối chiếu lại bài "Top 100 địa điểm du lịch Việt Nam" của Traveloka: cả 100 mục đều đã có trong dữ liệu và không mục nào thuộc 29 tỉnh này, nên địa điểm được chọn từ bài tỉnh của Wikivoyage tiếng Việt (viết lại cho 34 tỉnh, thành mới, bản sửa tháng 9 đến 11/2026). Sau đợt này cả 63 tỉnh, thành cũ đều có ít nhất 3 địa điểm (bảng đối chiếu `TINH_CU` trong file).

Phần nhóm tự viết (tổng quan, khí hậu, tháng nên đi, di chuyển, món ăn, lưu trú và vài địa điểm) được soạn với sự hỗ trợ của AI (Claude); không có giá, giờ mở cửa. Ghi chú sáp nhập tỉnh trong phần mô tả cũng cần đối chiếu với văn bản chính thức.

### 6.1. Điểm đến mới (29)

- [ ] `phu_tho` Phú Thọ: 3 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `thai_nguyen` Thái Nguyên: 4 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `bac_kan` Bắc Kạn (hồ Ba Bể): 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `tuyen_quang` Tuyên Quang: 4 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `lang_son` Lạng Sơn: 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `bac_giang` Bắc Giang: 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `bac_ninh` Bắc Ninh: 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `hai_duong` Hải Dương: 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `hung_yen` Hưng Yên: 3 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `thai_binh` Thái Bình: 3 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `nam_dinh` Nam Định: 6 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `ha_nam` Hà Nam: 4 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `yen_bai` Yên Bái (Mù Cang Chải): 7 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `lai_chau` Lai Châu: 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `thanh_hoa` Thanh Hóa: 7 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `nghe_an` Nghệ An: 6 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `ha_tinh` Hà Tĩnh: 7 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `quang_tri` Quảng Trị: 7 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `quang_ngai` Quảng Ngãi: 4 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `gia_lai` Gia Lai (Pleiku): 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `dak_nong` Đắk Nông (Gia Nghĩa): 3 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `binh_phuoc` Bình Phước: 3 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `dong_nai` Đồng Nai (Biên Hòa): 7 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `binh_duong` Bình Dương (Thủ Dầu Một): 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `long_an` Long An: 4 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `dong_thap` Đồng Tháp: 6 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `tra_vinh` Trà Vinh: 4 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `hau_giang` Hậu Giang: 3 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết
- [ ] `bac_lieu` Bạc Liêu: 5 địa điểm; tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú do nhóm tự viết

### 6.2. Địa điểm nhóm tự viết (cần kiểm tra)

- [ ] `bac_kan`: Bản Pác Ngòi
- [ ] `bac_ninh`: Làng tranh Đông Hồ
- [ ] `ha_nam`: Làng Vũ Đại (làng Đại Hoàng)
- [ ] `binh_phuoc`: Sóc Bom Bo
- [ ] `binh_duong`: Khu du lịch Đại Nam
- [ ] `binh_duong`: Chùa Hội Khánh
- [ ] `binh_duong`: Vườn trái cây Lái Thiêu
- [ ] `binh_duong`: Làng sơn mài Tương Bình Hiệp
- [ ] `binh_duong`: Địa đạo Tam Giác Sắt
- [ ] `tra_vinh`: Biển Ba Động
- [ ] `tra_vinh`: Đền thờ Bác Hồ Long Đức
- [ ] `hau_giang`: Chợ nổi Ngã Bảy (Phụng Hiệp)
- [ ] `hau_giang`: Khu bảo tồn thiên nhiên Lung Ngọc Hoàng
- [ ] `hau_giang`: Đền thờ Bác Hồ Lương Tâm
- [ ] `bac_lieu`: Nhà Công tử Bạc Liêu
- [ ] `bac_lieu`: Cánh đồng điện gió Bạc Liêu
- [ ] `bac_lieu`: Khu lưu niệm Cao Văn Lầu
- [ ] `bac_lieu`: Vườn chim Bạc Liêu
- [ ] `bac_lieu`: Nhà thờ Tắc Sậy

### 6.3. Địa điểm trích, phỏng dịch từ Wikivoyage (kiểm tra phần rút gọn có đúng bài gốc không)

- [ ] `phu_tho` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Ph%C3%BA_Th%E1%BB%8D): Khu di tích Đền Hùng; Đồi chè Long Cốc; Vườn quốc gia Xuân Sơn
- [ ] `thai_nguyen` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Th%C3%A1i_Nguy%C3%AAn): Hồ Núi Cốc; Đồi chè Tân Cương; Khu di tích ATK Định Hóa; Bảo tàng Văn hóa các dân tộc Việt Nam
- [ ] `bac_kan` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Th%C3%A1i_Nguy%C3%AAn): Hồ Ba Bể; Động Puông; Động Nàng Tiên; Khu di tích ATK Chợ Đồn
- [ ] `tuyen_quang` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Tuy%C3%AAn_Quang): Khu di tích Tân Trào; Hồ Na Hang (Na Hang – Lâm Bình); Suối khoáng Mỹ Lâm; Thành cổ nhà Mạc Tuyên Quang
- [ ] `lang_son` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/L%E1%BA%A1ng_S%C6%A1n): Động Tam Thanh; Núi Mẫu Sơn; Thung lũng Bắc Sơn; Ải Chi Lăng; Cửa khẩu Hữu Nghị
- [ ] `bac_giang` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/B%E1%BA%AFc_Ninh): Khu du lịch Tây Yên Tử; Chùa Vĩnh Nghiêm (chùa Đức La); Vải thiều Lục Ngạn (vùng đồi vải); Chùa Bổ Đà; Khu di tích Khởi nghĩa Yên Thế
- [ ] `bac_ninh` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/B%E1%BA%AFc_Ninh): Đền Đô (Lý Bát Đế); Chùa Dâu (Luy Lâu); Chùa Phật Tích; Làng gốm Phù Lãng
- [ ] `hai_duong` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/H%E1%BA%A3i_Ph%C3%B2ng): Khu di tích Côn Sơn; Đền Kiếp Bạc; Văn miếu Mao Điền; Đền thờ Chu Văn An; Đền Cao An Phụ (động Kính Chủ)
- [ ] `hung_yen` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/H%C6%B0ng_Y%C3%AAn): Khu di tích Phố Hiến; Đền Đa Hòa (đền Dạ Trạch); Làng hoa Xuân Quan (Phụng Công)
- [ ] `thai_binh` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/H%C6%B0ng_Y%C3%AAn): Chùa Keo (Thần Quang tự); Đền Trần Thái Bình (lăng mộ các vua Trần); Khu du lịch Cồn Đen
- [ ] `nam_dinh` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Ninh_B%C3%ACnh): Đền Trần (chùa Phổ Minh, tháp Phổ Minh); Phủ Dầy (phủ Tiên Hương, phủ Vân Cát); Nhà thờ Phú Nhai; Vườn quốc gia Xuân Thủy; Chùa Keo Hành Thiện; Cột cờ Nam Định
- [ ] `ha_nam` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Ninh_B%C3%ACnh): Chùa Long Đọi Sơn (chùa Đọi); Đền Trần Thương; Nhà thờ Sở Kiện (Kẻ Sở)
- [ ] `yen_bai` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/L%C3%A0o_Cai): Ruộng bậc thang Mù Cang Chải (đồi Mâm Xôi); Đèo Khau Phạ (thung lũng Tú Lệ); Hồ Thác Bà; Đỉnh Tà Chì Nhù; Chợ đá quý Lục Yên; Đền Đông Cuông
- [ ] `yen_bai` (Wikivoyage tiếng Anh, https://en.wikivoyage.org/wiki/Mu_Cang_Chai): Bay dù lượn đôi đèo Khau Phạ
- [ ] `lai_chau` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Lai_Ch%C3%A2u): Động Pu Sam Cáp; Bản Sin Suối Hồ; Cầu kính Rồng Mây; Cao nguyên Dào San; Bản Sì Thâu Chải
- [ ] `thanh_hoa` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Thanh_H%C3%B3a): Thành nhà Hồ; Khu di tích Lam Kinh; Đền Bà Triệu; Cầu Hàm Rồng; Bãi biển Hải Tiến; Suối cá thần Cẩm Lương; Vườn quốc gia Bến En
- [ ] `nghe_an` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Ngh%E1%BB%87_An): Khu di tích Kim Liên (Làng Sen, quê Bác Hồ); Quảng trường Hồ Chí Minh; Bãi biển Cửa Lò; Vườn quốc gia Pù Mát; Đồi chè Thanh Chương; Đền Cuông
- [ ] `ha_tinh` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/H%C3%A0_T%C4%A9nh): Khu di tích Ngã ba Đồng Lộc; Khu lưu niệm Nguyễn Du (Tiên Điền); Chùa Hương Tích; Bãi biển Thiên Cầm; Bãi biển Xuân Thành; Hồ Kẻ Gỗ; Đèo Ngang
- [ ] `quang_tri` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Qu%E1%BA%A3ng_Tr%E1%BB%8B): Di tích Hiền Lương – Bến Hải (cầu Hiền Lương, vĩ tuyến 17); Địa đạo Vịnh Mốc; Thành cổ Quảng Trị; Nghĩa trang Trường Sơn; Bãi biển Cửa Tùng; Sân bay Tà Cơn (Khe Sanh); Thánh địa La Vang
- [ ] `quang_ngai` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Qu%E1%BA%A3ng_Ng%C3%A3i): Khu chứng tích Sơn Mỹ (Mỹ Lai); Bãi biển Mỹ Khê Quảng Ngãi; Sa Huỳnh (di tích văn hóa Sa Huỳnh, biển Sa Huỳnh); Núi Thiên Ấn
- [ ] `gia_lai` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/Gia_Lai): Biển Hồ (hồ T'Nưng); Núi lửa Chư Đăng Ya; Đồi chè Bàu Cạn; Quảng trường Đại Đoàn Kết; Thủy điện Ialy
- [ ] `dak_nong` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/L%C3%A2m_%C4%90%E1%BB%93ng): Thác Đray Sáp (thác Gia Long); Hồ Tà Đùng; Hang động núi lửa Chư Blúk
- [ ] `binh_phuoc` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/%C4%90%E1%BB%93ng_Nai): Núi Bà Rá (hồ Thác Mơ); Vườn quốc gia Bù Gia Mập
- [ ] `dong_nai` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/%C4%90%E1%BB%93ng_Nai): Văn miếu Trấn Biên; Khu du lịch Bửu Long; Hồ Trị An; Khu du lịch Thác Giang Điền; Núi Chứa Chan (chùa Gia Lào); Đá Ba Chồng Định Quán; Khu di tích Chiến khu Đ
- [ ] `long_an` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/T%C3%A2y_Ninh): Làng nổi Tân Lập; Khu di tích Vàm Nhựt Tảo; Khu du lịch Đồng Sen Ngát Hương; Khu di tích Ngã tư Đức Hòa
- [ ] `dong_thap` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/%C4%90%E1%BB%93ng_Th%C3%A1p): Vườn quốc gia Tràm Chim; Làng hoa Sa Đéc; Nhà cổ Huỳnh Thủy Lê; Khu di tích Nguyễn Sinh Sắc; Khu du lịch Gáo Giồng; Khu di tích Gò Tháp
- [ ] `tra_vinh` (Wikivoyage tiếng Việt, https://vi.wikivoyage.org/wiki/V%C4%A9nh_Long): Ao Bà Om (chùa Âng); Chùa Hang (Kompong Chrây)

### 6.4. Tên gọi thêm cho điểm đến đã có

- `tam_dao` (Tam Đảo): vinh phuc, vinh yen, tay thien
- `mai_chau` (Mai Châu): hoa binh
- `chau_doc` (Châu Đốc): an giang
- `vung_tau` (Vũng Tàu): ba ria

## 7. Cẩm nang 34 tỉnh thành (tháng 1/2027, `tools/bo_sung_cam_nang.py`)

Nguồn: file Word "Cẩm nang du lịch 34 tỉnh thành Việt Nam". AI (Claude) tách, gộp trùng và viết gọn. Khi cần sửa: đối chiếu với trang chính thức, sửa ngay trong file `tools/cam_nang_*.txt`, `.json` rồi dựng lại CSDL.

- [ ] `tools/cam_nang_dia_diem.txt`: 242 địa điểm (tên, khu vực, số km tới trung tâm, loại hình, thời lượng, lưu ý an toàn)
- [ ] `tools/cam_nang_mon_an.txt`: 61 món ăn
- [ ] `tools/cam_nang_tinh_thanh.json`: 34 tỉnh, thành (tỉnh cũ gộp vào, đặc điểm, khí hậu, món nên thử) và khí hậu 7 vùng. Đồng Nai là thành phố trực thuộc trung ương từ 30/04/2026, Quảng Ninh từ 01/09/2026, Bắc Ninh từ 20/09/2026.
- [ ] `tools/toa_do_diem_den.txt`: tọa độ gần đúng của 75 điểm đến, sai số vài km, chỉ dùng tìm nơi lân cận
