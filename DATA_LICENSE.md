# Nguồn dữ liệu và giấy phép

CSDL `02_Data_DuLich/du_lich.db` có mười nguồn, ghi trong bảng `nguon_du_lieu` và cột `nguon_id` của từng dòng (từ tháng 12/2026 bảng `dia_diem` cũng có `nguon_id`, `nguon_url` riêng cho từng địa điểm).

## 1. Nhóm đồ án tự biên soạn (nguon_id = 1)

50 điểm đến trong `tools/seed_trong_nuoc.py`, `tools/seed_nuoc_ngoai.py` (đợt 1: 30 điểm) và `tools/seed_tu_viet_2.py` (đợt 2: 20 điểm). Nhóm tự viết từ kiến thức phổ thông, không chép nguyên văn từ website. Dùng cho mục đích học tập. Đợt 2 cần thành viên nhóm kiểm tra chéo trước khi dùng chính thức.

Bổ sung tháng 12/2026 (`tools/bo_sung_traveloka.py`): tổng quan, khí hậu, tháng, món ăn, lưu trú của 6 điểm đến mới (Đảo Cát Bà, Lăng Cô, Phú Yên, Rạch Giá, Quần đảo Nam Du, Măng Đen) và một số địa điểm không có trong Wikivoyage. Bổ sung tỉnh thành tháng 12/2026 (`tools/bo_sung_tinh_thanh.py`): tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú của 29 điểm đến cho các tỉnh cũ chưa có dữ liệu (Nghệ An, Hà Tĩnh, Quảng Trị, Thanh Hóa, Bắc Ninh, Bắc Giang...) và 19 địa điểm không có trong Wikivoyage (Bình Dương, Hậu Giang, Bạc Liêu, làng tranh Đông Hồ...). Các phần này soạn với sự hỗ trợ của AI và chưa được thành viên kiểm tra; danh sách ở `02_Data_DuLich/KIEM_TRA_BO_SUNG.md`. Danh sách địa điểm cần bổ sung được chọn bằng cách đối chiếu với bài "Top 100 địa điểm du lịch Việt Nam" của Traveloka; chỉ dùng tên và vị trí địa điểm, không chép nội dung bài viết (bài có bản quyền).

## 2. Wikivoyage, giấy phép CC BY-SA 4.0 (nguon_id = 2)

29 điểm đến trong `tools/seed_wikivoyage.py` (19 điểm) và `tools/seed_wikivoyage_2.py` (10 điểm) được **phỏng dịch có chỉnh sửa** từ Wikivoyage tiếng Anh. Mục nào bài gốc không có mà nhóm bổ sung được ghi "(nhóm bổ sung)" trong mô tả.

Bổ sung tháng 12/2026: một số địa điểm (Chùa Hương, Làng gốm Bát Tràng, Thành Cổ Loa, Đèo Hải Vân, Hang Sơn Đoòng, Hang Én, Hòn Tằm, Nhà hát Thành phố, các địa điểm của Lăng Cô, bay dù lượn đèo Khau Phạ ở Mù Cang Chải) phỏng dịch từ bản xuất dump enwikivoyage ngày 01/12/2026 (https://dumps.wikimedia.org/enwikivoyage/); đường dẫn bài ở cột `dia_diem.nguon_url`. Các dòng này giữ giá, giờ trong ngoặc vuông kèm ngày ("Wikivoyage tiếng Anh, cập nhật …").

- Tác giả: các cộng tác viên Wikivoyage (Wikivoyage contributors). Lịch sử sửa đổi và danh sách tác giả có ở tab "View history" của từng trang.
- Giấy phép gốc: Creative Commons Attribution-ShareAlike 4.0, https://creativecommons.org/licenses/by-sa/4.0/
- Thay đổi so với bản gốc: dịch sang tiếng Việt, rút gọn, sắp xếp lại thành bảng; bỏ toàn bộ giá tiền, giờ mở cửa, tên cơ sở kinh doanh và điều kiện thị thực cụ thể. Các trường sau do nhóm tự đánh giá, không có trong bài gốc: mức độ nên đi theo tháng (khi bài không nói rõ), thời lượng tham quan, buổi, mức ưu tiên, mức chi phí tương đối, số ngày gợi ý.
- Chia sẻ tương tự: phần dữ liệu phái sinh từ Wikivoyage (các dòng có `nguon_id = 2` trong `csv/` và `du_lich.db`, cùng hai file `tools/seed_wikivoyage.py`, `tools/seed_wikivoyage_2.py`) được phát hành theo **CC BY-SA 4.0**. Người dùng lại phải ghi công Wikivoyage và nhóm, và giữ cùng giấy phép.
- Ghi công trong sản phẩm: cột `nguon_url` lưu trang nguồn của từng điểm đến; code backend (`SourceAttribution.cs`) tự thêm dòng ghi nguồn liệt kê đúng các điểm đến Wikivoyage được nhắc trong câu trả lời, và xóa dòng ghi nguồn do mô hình tự viết để tránh ghi nhầm nguồn cho dữ liệu nhóm tự biên soạn; giao diện web có dòng ghi công ở chân trang.
- Bài gốc có thể đã cũ. Ví dụ trang Paris còn ghi Nhà thờ Đức Bà đóng cửa sau vụ cháy năm 2019; nhóm đã bỏ câu này và chỉ nhắc khách kiểm tra trước khi đi.

| Điểm đến | Trang nguồn (truy cập 21/12/2026) |
|---|---|
| Lý Sơn | https://en.wikivoyage.org/wiki/L%C3%BD_S%C6%A1n |
| Hải Phòng | https://en.wikivoyage.org/wiki/Haiphong |
| Bến Tre | https://en.wikivoyage.org/wiki/Ben_Tre |
| Mỹ Tho | https://en.wikivoyage.org/wiki/My_Tho |
| Vĩnh Long | https://en.wikivoyage.org/wiki/Vinh_Long |
| Hà Tiên | https://en.wikivoyage.org/wiki/Ha_Tien |
| Kon Tum | https://en.wikivoyage.org/wiki/Kontum |
| Vườn quốc gia Cát Tiên | https://en.wikivoyage.org/wiki/Cat_Tien_National_Park |
| Luang Prabang | https://en.wikivoyage.org/wiki/Luang_Prabang |
| Phnom Penh | https://en.wikivoyage.org/wiki/Phnom_Penh |
| Busan | https://en.wikivoyage.org/wiki/Busan |
| Paris | https://en.wikivoyage.org/wiki/Paris |
| Krabi | https://en.wikivoyage.org/wiki/Krabi_Province |
| Ko Lanta | https://en.wikivoyage.org/wiki/Ko_Lanta |
| Ma Cao | https://en.wikivoyage.org/wiki/Macau |
| Vang Vieng | https://en.wikivoyage.org/wiki/Vang_Vieng |
| Penang | https://en.wikivoyage.org/wiki/Penang |
| Cánh đồng Chum (Phonsavan) | https://en.wikivoyage.org/wiki/Plain_of_Jars |
| Nong Khiaw | https://en.wikivoyage.org/wiki/Nong_Khiaw |
| Tây Ninh | https://en.wikivoyage.org/wiki/T%C3%A2y_Ninh |
| Cà Mau | https://en.wikivoyage.org/wiki/Ca_Mau |
| Sóc Trăng | https://en.wikivoyage.org/wiki/Soc_Trang |
| Pattaya | https://en.wikivoyage.org/wiki/Pattaya |
| Kanchanaburi | https://en.wikivoyage.org/wiki/Kanchanaburi |
| Battambang | https://en.wikivoyage.org/wiki/Battambang |
| Langkawi | https://en.wikivoyage.org/wiki/Langkawi |
| Cao nguyên Cameron | https://en.wikivoyage.org/wiki/Cameron_Highlands |
| Yogyakarta | https://en.wikivoyage.org/wiki/Yogyakarta |
| Gyeongju | https://en.wikivoyage.org/wiki/Gyeongju |

## 3. Wikivoyage listings, bản xuất ngày 01/12/2026, giấy phép CC BY-SA 4.0 (nguon_id = 3)

118 trong 121 điểm đến đợt 3 (`tools/seed_dot3.json`, sinh bằng `tools/build_dot3.py` từ `tools/meta_dot3_*.py`) và toàn bộ bảng `co_so_tham_khao`.

- Nguồn: bản xuất dump enwikivoyage ngày 01/12/2026 (https://dumps.wikimedia.org/enwikivoyage/), chuyển các mẫu listing (see, do, eat, drink, sleep, buy...) sang bảng CSV cùng cột với bản 2016 bằng `tools/dump_to_listings_csv.py`. Tác giả: các cộng tác viên Wikivoyage. Giấy phép: **CC BY-SA 4.0** (https://creativecommons.org/licenses/by-sa/4.0/).
  - **Địa điểm tham quan** (bảng `dia_diem` của các điểm đến này, 563 dòng): tên giữ nguyên; mô tả do nhóm **phỏng dịch sang tiếng Việt** (`tools/dich_mo_ta_dot3.json`, bản tiếng Anh gốc giữ trong `tools/seed_dot3.json`); địa chỉ, chỉ đường, giờ mở cửa, giá vé, điện thoại, website giữ như bản gốc trong ngoặc vuông, kèm "Wikivoyage, cập nhật …; có thể đã thay đổi" (dòng không ghi ngày được ghi "bản xuất ngày 01/12/2026"). Vài câu bài gốc không có do nhóm thêm được ghi "(nhóm bổ sung)".
  - Ko Tao, Ko Pha-ngan, Komodo: mục tham quan của bản 2026 chỉ còn cơ sở kinh doanh, nên 15 địa điểm được nhóm phỏng dịch tay từ phần văn xuôi của bài (`tools/dot3_sua_tay.py`, ghi `nguon_id = 2` theo từng dòng). Lombok: bài vùng không còn listing, địa điểm lấy từ các bài con (Senggigi, Kuta (Lombok), Mount Rinjani...), đường dẫn bài con ở cột `dia_diem.nguon_url`.
  - **Cơ sở tham khảo** (bảng `co_so_tham_khao`, 12.529 dòng cho 191 điểm đến, gồm cả điểm đến đợt 1, 2 và bổ sung trong nước): nhà hàng, quán đồ uống, khách sạn, cửa hàng, hoạt động (tour, lặn biển, spa...), tham quan; giữ nguyên tên, địa chỉ, chỉ đường, điện thoại, giờ mở cửa (giờ nhận, trả phòng với khách sạn), giá, website, mô tả tiếng Anh (tối đa khoảng 900 ký tự) và ngày sửa trên Wikivoyage. Khoảng 6.460 dòng có ngày sửa (khoảng 4.350 dòng từ năm 2022 trở lại đây). Mỗi dòng có `nguon_url` là bài Wikivoyage gốc. Sinh bằng `tools/build_co_so.py` (`tools/co_so_wikivoyage.json`); khi chọn, mục có ngày sửa gần đây được ưu tiên.
- Thay đổi: chọn bài và địa điểm theo danh sách của nhóm, giới hạn số dòng mỗi loại, giải mã ký tự HTML, bỏ mã wiki, cắt bớt mô tả dài, phỏng dịch mô tả địa điểm tham quan; phân loại tiếng Việt, khu vực, thời lượng, buổi, ưu tiên do script tính theo tọa độ và quy tắc của nhóm. Không sửa con số giá, giờ, điện thoại. Tháng 12/2026: bỏ số điện thoại trong nước sai định dạng hiện nay ở 252 cơ sở (mã vùng trước 2017, di động 11 số, thiếu chữ số).
- Phần do nhóm tự biên soạn: tổng quan, khí hậu, ghi chú từng tháng, mức độ nên đi theo tháng, di chuyển, lưu ý, món ăn, khu vực lưu trú, kinh nghiệm (`tools/meta_dot3_*.py`, `tools/detail_dot3_*.py`). Phần này không có giá tiền, giờ mở cửa cụ thể.
- **Rủi ro dữ liệu cũ**: giá, giờ mở cửa, số điện thoại và cả việc cơ sở còn hoạt động hay không có thể đã thay đổi (nhiều mục không ghi ngày sửa hoặc sửa từ nhiều năm trước). Biện pháp: (1) mỗi dòng ghi ngày sửa trên Wikivoyage nếu có, không có thì ghi bản xuất tháng 12/2026; (2) lời nhắc hệ thống bắt mô hình nói "theo Wikivoyage, cập nhật …" và khuyên kiểm tra lại, không quy đổi tiền, không cộng tổng; (3) `AnswerGuard.cs` chặn số tiền, số điện thoại và giờ mở cửa trong câu trả lời không có trong dữ liệu; (4) `SourceAttribution.cs` tự thêm dòng ghi nguồn và đường dẫn khi câu trả lời nhắc tên địa điểm, cơ sở; (5) khi câu trả lời trích giá, giờ, điện thoại mà ghi thiếu hoặc sai ngày cập nhật (lần chạy Gemini v1.7: mô hình gộp mọi mục thành "bản tháng 12/2026" dù dữ liệu ghi 2017, 2018), code tự thêm dòng nêu đúng ngày cập nhật của từng mục, hoặc ghi rõ mục không có ngày.
- Chia sẻ tương tự: phần phái sinh (các dòng `nguon_id = 3`, file `seed_dot3.json`, `dich_mo_ta_dot3.json`, `co_so_wikivoyage.json`) phát hành theo CC BY-SA 4.0.
- Danh sách 121 bài nguồn: `02_Data_DuLich/NGUON_DOT3_WIKIVOYAGE.md`.

## 4. Wikivoyage tiếng Việt, giấy phép CC BY-SA 4.0 (nguon_id = 4)

137 địa điểm bổ sung tháng 12/2026 **trích, rút gọn** từ Wikivoyage tiếng Việt: 17 địa điểm đợt đối chiếu Traveloka (Chùa Một Cột, khu tâm linh Tam Chúc, Vườn quốc gia Yok Đôn, Cồn Phụng, các địa điểm của Đảo Cát Bà, Phú Yên, Rạch Giá) và 120 địa điểm đợt bổ sung tỉnh thành, lấy từ các bài tỉnh viết lại cho 34 tỉnh, thành mới (Nghệ An, Hà Tĩnh, Quảng Trị, Thanh Hóa, Bắc Ninh, Phú Thọ, Thái Nguyên, Tuyên Quang, Lạng Sơn, Lai Châu, Hưng Yên, Hải Phòng, Ninh Bình, Lào Cai, Gia Lai, Quảng Ngãi, Lâm Đồng, Đồng Nai, Tây Ninh, Vĩnh Long, Đồng Tháp; mỗi dòng ghi ngày sửa của bài, từ 18/09 đến 06/11/2026) (https://vi.wikivoyage.org), bản xuất dump ngày 02/12/2026 (https://dumps.wikimedia.org/viwikivoyage/).

- Tác giả: các cộng tác viên Wikivoyage. Giấy phép: CC BY-SA 4.0, https://creativecommons.org/licenses/by-sa/4.0/
- Thay đổi: rút gọn, sắp xếp lại câu; khu vực, thời lượng, buổi, ưu tiên do nhóm đánh giá. Giờ mở cửa, giá vé giữ nguyên trong ngoặc vuông kèm ngày của bản bài ("Wikivoyage tiếng Việt, bản ngày …; có thể đã thay đổi"). Ngày 23/12/2026 bỏ toàn bộ 44 số điện thoại lấy từ nguồn này: nhiều số có dạng tuần tự hoặc lặp, hai số đối chiếu thử đều khác số công bố ở nơi khác.
- Đường dẫn bài ở cột `dia_diem.nguon_url` và `tai_lieu.nguon_url`; danh sách đầy đủ ở `02_Data_DuLich/KIEM_TRA_BO_SUNG.md`.
- Ghi công trong sản phẩm: khi câu trả lời nhắc tên địa điểm có nguồn riêng, hoặc trích giá, giờ, điện thoại của địa điểm đó dù gọi bằng tên khác, `SourceAttribution.cs` thêm dòng "Thông tin về … trích từ Wikivoyage tiếng Việt (…), giấy phép CC BY-SA 4.0".
- Chia sẻ tương tự: các dòng `nguon_id = 4` phát hành theo CC BY-SA 4.0.
- Lưu ý: chất lượng bài Wikivoyage tiếng Việt không đều (có bài chép từ trang thương mại); nhóm chỉ dùng các mục có cấu trúc (listing) mới cập nhật năm 2026 và vẫn cần kiểm tra lại.

## 5. Wikivoyage listings, bản xuất năm 2016, giấy phép CC BY-SA 3.0 (nguon_id = 5)

Ba điểm đến đợt 3 (Hua Hin, Ko Lipe, Ngapali, 12 địa điểm tham quan) mà bản 12/2026 gần như không còn mục tham quan: `build_dot3.py` tự dùng bản xuất năm 2016 (file `wikivoyage-listings-en.csv`, kho https://github.com/wikivoyage/wikivoyage.github.io). Nội dung Wikivoyage thời điểm đó dùng giấy phép **CC BY-SA 3.0** (https://creativecommons.org/licenses/by-sa/3.0/). Mô tả cũng được nhóm phỏng dịch; giá, giờ trong ngoặc vuông là thông tin năm 2016 hoặc cũ hơn. Phần phái sinh của ba điểm đến này phát hành theo CC BY-SA 3.0.

## 6. Cẩm nang du lịch 34 tỉnh thành Việt Nam (nguon_id = 6)

242 địa điểm, 61 món ăn, đặc điểm của 34 tỉnh, thành sau sáp nhập ngày 01/07/2025 và khí hậu 7 vùng được tổng hợp, viết lại từ file Word "Cẩm nang du lịch 34 tỉnh thành Việt Nam" do nhóm cung cấp. File không ghi nguồn cho từng mục; nhóm đồ án xác nhận nội dung ngày 01/01/2027. Nhóm không chép giá vé, giờ mở cửa. Trước khi công bố rộng hơn phạm vi đồ án, cần xác định tác giả và quyền sử dụng của file này.

Tọa độ trong bảng `toa_do_diem_den` là số gần đúng do nhóm điền, chỉ dùng để tìm nơi lân cận (khoảng cách đường chim bay).

## 7, 8, 9. Nơi trợ giúp khẩn cấp (bảng `so_khan_cap`, `co_so_ho_tro`), lấy ngày 02/01/2027

- **Số khẩn cấp 44 quốc gia, vùng lãnh thổ** (`so_khan_cap`): GOV.UK foreign travel advice, mục "Getting help" của từng nước, giấy phép Open Government Licence v3.0 (https://www.nationalarchives.gov.uk/doc/open-government-licence/version/3/). Contains public sector information licensed under the Open Government Licence v3.0. Việt Nam: từ 01/11/2026 cấp cứu y tế cũng tiếp nhận qua 113, 115 vẫn hoạt động (Thông tư 42/2026/TT-BYT, theo báo chí trong nước).
- **Wikidata, CC0 1.0** (`nguon_id = 7`): một phần bệnh viện và cơ quan đại diện (tên, tọa độ).
- **OpenStreetMap, ODbL 1.0** (`nguon_id = 8`): bệnh viện, công an, cơ quan đại diện nước ngoài, địa chỉ. © các cộng tác viên OpenStreetMap, https://www.openstreetmap.org/copyright. Bảng `co_so_ho_tro` là cơ sở dữ liệu phái sinh, **cả bảng phát hành theo ODbL 1.0** (https://opendatacommons.org/licenses/odbl/1-0/).
- **Danh bạ cơ quan đại diện** (`nguon_id = 9`, loại `tham_khao`): chỉ dùng địa chỉ, trang web (dữ kiện), không chép nội dung; đường dẫn ở cột `nguon_url`.
- Số bảo hộ công dân +84 981 84 84 84, +84 965 41 11 18: của Cục Lãnh sự, Bộ Ngoại giao, theo thông tin báo chí dẫn lại.
- Chọn dữ liệu: mỗi điểm đến lấy các bệnh viện, trung tâm y tế gần nhất theo tọa độ (`khoang_cach_km`), ưu tiên bệnh viện đa khoa. Số điện thoại chưa đối chiếu được thì **để trống**. Địa chỉ ghi "gần đường ..." là tên đường tra ngược từ tọa độ bằng Nominatim (OpenStreetMap), chỉ để định vị. Trụ sở công an trong nước chỉ có ở một số điểm đến vì nhiều nơi đổi sau sáp nhập 2025; nơi chưa có thì chatbot hướng dẫn gọi 113.
- Ghi công trong sản phẩm: `KhanCap.cs` thêm dòng "© các cộng tác viên OpenStreetMap (ODbL)" và đường dẫn bản đồ khi câu trả lời nhắc tên nơi trợ giúp.

## 8, 10. Quán ăn và tên khu vực trong nước (bảng `quan_an`, `khu_vuc`), bản xuất ngày 01/12/2026

- **OpenStreetMap, ODbL 1.0** (`nguon_id = 8`): tên, loại, địa chỉ, tọa độ của 19.537 quán ở Việt Nam (9.000 quán ăn, 7.500 quán cà phê, còn lại là đồ ăn nhanh, quán bar, tiệm bánh, số làm tròn) và 13.686 tên khu vực. Nguồn: bản xuất "Points of Interest", "Roads", "Populated Places" của Việt Nam do HOT (Humanitarian OpenStreetMap Team) đăng trên Humanitarian Data Exchange (https://data.humdata.org), dữ liệu ngày 01/12/2026; loại món, chợ, hồ, ga, sân bay, công viên lấy thêm qua Overpass API ngày 02/01/2027; vị trí của 414 điểm tham quan (600 cách gọi) tra trên bản đồ và Nominatim ngày 02/01/2027, soát tay từng điểm. © các cộng tác viên OpenStreetMap, https://www.openstreetmap.org/copyright.
- Hai bảng là cơ sở dữ liệu phái sinh, **cả hai phát hành theo ODbL 1.0** (https://opendatacommons.org/licenses/odbl/1-0/); bản đầy đủ là `02_Data_DuLich/csv/quan_an.csv`, `02_Data_DuLich/csv/khu_vuc.csv`.
- **vietnamadminunits, MIT** (`nguon_id = 10`), https://github.com/tranngocminhhieu/vietnamadminunits: tên và ranh giới đơn vị hành chính trước và sau 01/07/2025 (tác giả gói ghi ranh giới gốc từ gis.vn), dùng để biết mỗi quán thuộc phường, quận nào. Thông báo giấy phép ở cuối mục này.
- Thay đổi so với bản gốc: bỏ tên chung chung ("Phở", "Cafe"), tên có số điện thoại, quán ghi đã đóng cửa, quán ghi trùng; sửa dấu của tên đường theo bản đồ; xếp lại loại theo tên quán; ghép phường, tỉnh hiện nay vào địa chỉ. Tọa độ một số địa danh quen thuộc và điểm tham quan (Mỹ Đình, Landmark 81, Phố đi bộ Nguyễn Huệ...) điền tay, gần đúng, chỉ dùng để tìm quán quanh đó.
- Địa chỉ: 6.326 quán có số nhà trên OpenStreetMap. 10.190 quán ghi "gần đường ..." là con đường gần nhất trong 60 m tính theo tọa độ, không phải địa chỉ của quán. 1.505 quán chỉ biết phường, xã; còn lại chỉ có tên đường.
- Không có giá, giờ mở cửa, đánh giá, số điện thoại. Quán có thể đã đóng cửa hoặc chuyển chỗ, nhiều quán nhỏ chưa có trên OpenStreetMap; câu trả lời luôn nhắc xem lại trên bản đồ trước khi đi.
- Ghi công trong sản phẩm: `TimQuan.cs` thêm dòng "© các cộng tác viên OpenStreetMap (ODbL)" và đường dẫn bản quyền vào câu trả lời có liệt kê quán.

Thông báo giấy phép của vietnamadminunits:

> MIT License
>
> Copyright (c) 2025 Tran Ngoc Minh Hieu
>
> Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

## Google Maps

Link Google Maps trong câu trả lời chỉ là đường dẫn công khai (Maps URLs, https://developers.google.com/maps/documentation/urls/get-started) chứa tên, địa chỉ hoặc tọa độ của nơi cần tìm. Chatbot không gọi API, không lấy và không lưu dữ liệu của Google (giờ mở cửa, đánh giá, ảnh). Google Maps Platform (Places API...) không được dùng vì điều khoản cấm phân phối ứng dụng tại Việt Nam (https://cloud.google.com/maps-platform/terms/maps-prohibited-territories, xem ngày 02/01/2027).

## Phần mã nguồn

Giấy phép CC BY-SA ở trên chỉ áp dụng cho phần dữ liệu phái sinh từ Wikivoyage. Mã nguồn (backend, script) là bài làm của nhóm. Phông chữ Be Vietnam Pro trong `backend/DuLichChatbot/wwwroot/fonts` của The Be Vietnam Pro Project Authors, giấy phép SIL Open Font License 1.1 (kèm file `OFL.txt`).
