# -*- coding: utf-8 -*-
"""Bổ sung điểm đến và địa điểm trong nước (tháng 12/2026).

Danh sách cần bổ sung được chọn bằng cách đối chiếu với bài "Top 100 địa điểm du lịch Việt Nam" của Traveloka:
CHỈ dùng tên và vị trí địa điểm (dữ kiện), KHÔNG chép mô tả của Traveloka (bài có bản quyền; đề tài yêu cầu nguồn có giấy phép mở hoặc tự viết).

Nội dung lấy từ:
  - Wikivoyage tiếng Việt (vi.wikivoyage.org), bản xuất dump ngày 02/12/2026, CC BY-SA 4.0  -> nguon_id 4 (trích, rút gọn)
  - Wikivoyage tiếng Anh (en.wikivoyage.org), bản xuất dump ngày 01/12/2026, CC BY-SA 4.0   -> nguon_id 2 (phỏng dịch)
  - Nhóm tự viết (nguon_id 1) cho địa điểm không có trong hai nguồn trên. Các dòng này có trong
    KIEM_TRA_BO_SUNG.md để thành viên nhóm kiểm tra lại.
Giá vé, giờ mở cửa chỉ có ở các dòng lấy từ Wikivoyage, luôn kèm ngày của bản Wikivoyage.

Mỗi địa điểm: (ten, loai, khu_vuc, mo_ta, gio, buoi, uu_tien, ngoai_thanh, luu_y, nguon)
  nguon = None (tự viết) hoặc dict(nguon=2|4, url=...)
"""
from urllib.parse import quote


def _vi(title):
    return dict(nguon=4, url="https://vi.wikivoyage.org/wiki/" + quote(title.replace(" ", "_")))


def _en(title):
    return dict(nguon=2, url="https://en.wikivoyage.org/wiki/" + quote(title.replace(" ", "_")))


VI_HN, VI_NB, VI_DL, VI_VL, VI_HP, VI_RG = _vi("Hà Nội"), _vi("Ninh Bình"), _vi("Đắk Lắk"), _vi("Vĩnh Long"), _vi("Hải Phòng"), _vi("Rạch Giá")
EN_HN, EN_DN, EN_PN, EN_NT, EN_HCM, EN_LC, EN_CL = (_en("Hanoi"), _en("Da Nang"), _en("Phong Nha-Ke Bang"), _en("Nha Trang"),
                                                    _en("Ho Chi Minh City"), _en("Lăng Cô"), _en("Co Loa"))
NHAN_VI = lambda ngay: f"(Wikivoyage tiếng Việt, bản ngày {ngay}; có thể đã thay đổi)"
NHAN_EN = lambda ngay: f"(Wikivoyage tiếng Anh, {ngay}; có thể đã thay đổi)"

# ---------- Địa điểm thêm vào điểm đến đã có ----------
THEM_DIA_DIEM = {
    "ha_noi": [
        ("Chùa Một Cột", "tam_linh", "Ba Đình",
         "Ngôi chùa nổi tiếng có từ thời Lý, kiến trúc độc đáo, nằm giữa lăng Chủ tịch Hồ Chí Minh và Bảo tàng Hồ Chí Minh. "
         f"[Giá vé: miễn phí {NHAN_VI('11/10/2026')}]", 0.5, "sang", 2, 0, None, VI_HN),
        ("Chùa Hương", "tam_linh", "Mỹ Đức (cách khoảng 60 km)",
         "Quần thể chùa hành hương Phật giáo cổ cách Hà Nội khoảng 60 km về phía tây nam. Đi trọn ngày: đi đò vào khu chính rồi leo bộ "
         "khoảng 30 đến 45 phút hoặc đi cáp treo lên núi; gần đỉnh là động đá vôi lớn có điện thờ, tượng Phật; dọc đường còn nhiều đền, hang khác. "
         "Có xe buýt, nhưng phần lớn khách đi theo tour từ Hà Nội.", 7, "ca_ngay", 3, 1,
         "Mùa lễ hội đầu năm (khoảng tháng Giêng đến tháng Ba âm lịch) rất đông.", EN_HN),
        ("Làng gốm Bát Tràng", "van_hoa", "Gia Lâm (cách khoảng 10 km)",
         "Làng gốm nổi tiếng cách trung tâm khoảng 9 km về phía đông nam, có chợ gốm và nhiều xưởng sản xuất; có thể xem thợ làm gốm và tự nặn gốm. "
         "Đi xe buýt số 47 từ Long Biên đến bến cuối, đối diện chợ gốm.", 3, "bat_ky", 3, 1, None, EN_HN),
        ("Thành Cổ Loa", "lich_su", "Đông Anh (cách khoảng 20 km)",
         "Kinh đô cổ nhất vùng đồng bằng sông Hồng (thành của nước Âu Lạc thời An Dương Vương), nay là thị trấn nhỏ phía đông bắc Hà Nội "
         "còn dấu tích thành lũy và nhiều đền thờ; ít khách nước ngoài, hợp người thích lịch sử. Có xe buýt từ bến xe Mỹ Đình; "
         "các đền cách bến xe dưới 20 phút đi bộ.", 2, "sang", 3, 1, None, EN_CL),
        ("Vườn quốc gia Ba Vì", "thien_nhien", "Ba Vì (cách khoảng 50 km)",
         "Vườn quốc gia trên dãy núi Ba Vì phía tây Hà Nội, khí hậu mát, rừng thông, đền Thượng trên đỉnh Vua, phế tích nhà thờ cổ thời Pháp; "
         "mùa hoa dã quỳ khoảng tháng 11.", 6, "ca_ngay", 3, 1, None, None),
        ("Thiên Sơn – Suối Ngà", "thien_nhien", "Ba Vì (cách khoảng 60 km)",
         "Khu du lịch sinh thái dưới chân núi Ba Vì với suối, thác và hồ, hợp đi tránh nóng mùa hè.", 5, "ca_ngay", 3, 1, None, None),
        ("Núi Đồi Bù", "thien_nhien", "Chương Mỹ (cách khoảng 35 km)",
         "Đồi núi có thảm cỏ lau rộng gần Hà Nội, điểm leo núi, cắm trại và bay dù lượn.", 4, "bat_ky", 3, 1,
         "Dù lượn chỉ đi với câu lạc bộ, đơn vị có huấn luyện viên.", None),
        ("Bãi đá sông Hồng", "check_in", "Tây Hồ",
         "Bãi bồi ven sông Hồng phía Tây Hồ, có vườn hoa theo mùa, bãi cỏ dã ngoại, ngắm hoàng hôn.", 1.5, "chieu", 3, 0, None, None),
        ("Grand World Hà Nội (Ocean City)", "giai_tri", "Văn Giang, Hưng Yên (cách khoảng 20 km)",
         "Khu vui chơi, mua sắm và biểu diễn trong khu đô thị Ocean City giáp Hà Nội, có kênh đi thuyền và các chương trình biểu diễn buổi tối.",
         3, "toi", 3, 1, None, None),
    ],
    "ninh_binh": [
        ("Khu tâm linh Tam Chúc", "tam_linh", "Tam Chúc (Hà Nam cũ)",
         "Quần thể chùa trên hồ Tam Chúc rộng khoảng 600 ha giữa dãy núi đá vôi Thất Tinh, nơi tổ chức Đại lễ Phật đản Liên Hợp Quốc Vesak 2019. "
         "Nổi bật có điện Tam Thế, điện Giáo Chủ, điện Quan Âm với hàng nghìn bức tranh đá, vườn cột kinh bằng đá nguyên khối và chùa Ngọc "
         "bằng đá hoa cương trên đỉnh núi. [Giờ mở cửa: 06:30 - 18:30; Giá vé: xe điện khứ hồi 90.000 VNĐ; du thuyền lòng hồ "
         f"200.000 - 250.000 VNĐ/người; Website: https://tamchuc.com.vn {NHAN_VI('11/10/2026')}]",
         4, "bat_ky", 2, 1, None, VI_NB),
    ],
    "da_nang": [
        ("Đèo Hải Vân", "check_in", "Phía bắc (giáp Huế)",
         "Cung đường đèo ven biển nối Đà Nẵng với Lăng Cô, từng được chương trình Top Gear (BBC) gọi là một trong những con đường ven biển đẹp nhất "
         "thế giới. Từ khi có hầm Hải Vân, xe tải nặng đi hầm nên đường đèo vắng và an toàn hơn; hợp đi trong ngày bằng xe máy, có thể đi tiếp "
         "xuống Lăng Cô ngắm đầm.", 4, "bat_ky", 2, 1, "Đổ đầy xăng trước khi lên đèo; trên đèo không có cây xăng.", EN_DN),
        ("Bãi biển Tiên Sa", "bien", "Sơn Trà",
         "Bãi biển nhỏ, yên tĩnh dưới chân bán đảo Sơn Trà, gần cảng Tiên Sa.", 2, "chieu", 3, 0, None, None),
        ("Cầu Tình Yêu", "check_in", "Trung tâm",
         "Cầu đi bộ bên bờ đông sông Hàn gần cầu Rồng, treo nhiều ổ khóa tình yêu và đèn hình trái tim, đẹp nhất buổi tối.",
         0.5, "toi", 3, 0, None, None),
    ],
    "phong_nha": [
        ("Hang Sơn Đoòng", "thien_nhien", "Phong Nha",
         "Được Hiệp hội Hang động Anh (British Caving Association) xem là hang động lớn nhất thế giới. Chỉ tham quan theo tour thám hiểm có hướng dẫn, "
         "số người giới hạn, kéo dài 5 ngày 4 đêm; đoàn khách đầu tiên đi năm 2013. "
         f"[Giá vé: USD3,000 per person; Website: http://www.oxalis.com.vn/ {NHAN_EN('bản ngày 02/11/2026, mục không ghi ngày cập nhật')}]",
         96, "ca_ngay", 3, 1, "Tour 5 ngày 4 đêm, phải đặt trước rất lâu và cần sức khỏe tốt; không phải điểm tham quan trong ngày.", EN_PN),
        ("Hang Én", "thien_nhien", "Phong Nha",
         "Hang lớn trong vườn quốc gia, tham quan theo tour qua đêm (1 đến 4 ngày) của đơn vị được cấp phép, có hướng dẫn viên nói tiếng Anh. "
         f"[Giá vé: từ khoảng 5.5M dong; Website: http://oxalis.com.vn/ {NHAN_EN('cập nhật 15/10/2015')}]", 24, "ca_ngay", 3, 1,
         "Hạn chế hoặc không có tour mùa mưa (khoảng tháng 9 đến 12); hang dễ bị lũ quét khi có bão.", EN_PN),
    ],
    "buon_ma_thuot": [
        ("Vườn quốc gia Yok Đôn", "thien_nhien", "Bản Đôn",
         "Vườn quốc gia lớn thứ hai Việt Nam, hơn 115.000 ha dọc biên giới Campuchia, bảo tồn rừng khộp (rừng rụng lá mùa khô) đặc trưng; "
         "có tour ngắm voi trong rừng theo mô hình thân thiện với voi, không cưỡi voi. [Giờ mở cửa: 07:00 - 17:00; Giá vé: 60.000 VNĐ/người; "
         f"Website: http://yokdonnationalpark.vn {NHAN_VI('26/10/2026')}]", 5, "ca_ngay", 2, 1, None, VI_DL),
        ("Làng cà phê Trung Nguyên", "van_hoa", "Trung tâm",
         "Quần thể văn hóa cà phê rộng khoảng 2 ha ở Buôn Ma Thuột, có bảo tàng, không gian thưởng thức cà phê và mua sắm.",
         1.5, "chieu", 2, 0, None, None),
    ],
    "da_lat": [
        ("Đường hầm điêu khắc đất sét", "giai_tri", "Tuyền Lâm",
         "Công trình điêu khắc bằng đất đỏ tái hiện lịch sử và kiến trúc Đà Lạt, gần hồ Tuyền Lâm.", 1.5, "bat_ky", 3, 0, None, None),
        ("Vườn thú ZooDoo", "giai_tri", "Lạc Dương",
         "Vườn thú cho khách cho ăn, chạm vào các loài vật như kangaroo, lạc đà alpaca, xem vẹt biểu diễn; hợp gia đình có trẻ nhỏ.",
         2, "sang", 3, 1, None, None),
    ],
    "nha_trang": [
        ("Hòn Tằm", "giai_tri", "Vịnh Nha Trang",
         "Đảo có dịch vụ tắm bùn khoáng ngay trên đảo, đi ca nô từ cảng Tằm khoảng 6 phút. [Địa chỉ: Hon Tam island - Vinh Nguyen ward; "
         "Giờ mở cửa: 08:00 - 16:20; Giá vé: trọn gói từ 350,000 vnd; Điện thoại: +84 2586280222; Website: https://hontam.com.vn "
         f"{NHAN_EN('cập nhật 26/05/2022')}]", 4, "bat_ky", 3, 1, None, EN_NT),
        ("Tour đảo vịnh Nha Trang", "bien", "Vịnh Nha Trang",
         "Vịnh có khoảng 19 hòn đảo; tour thuyền trong ngày ghé các đảo để tắm biển, lặn ngắm san hô, chơi thể thao nước.", 6, "ca_ngay", 3, 1,
         "Chọn tàu có áo phao, đơn vị có giấy phép.", None),
        ("Đảo Bình Hưng", "bien", "Cam Ranh (cách khoảng 60 km)",
         "Đảo nhỏ ở vùng biển Cam Ranh, nước trong, làng chài, ăn hải sản; đi ca nô từ bờ một quãng ngắn.", 6, "ca_ngay", 3, 1, None, None),
    ],
    "mui_ne": [
        ("NovaWorld Phan Thiết", "giai_tri", "Tiến Thành (Phan Thiết)",
         "Quần thể vui chơi ven biển phía nam Phan Thiết gồm công viên nước Wonderland, công viên khủng long, quán cà phê thú Safari Cafe "
         "và công viên Đồi Kỳ Quan; hợp gia đình có trẻ nhỏ.", 5, "ca_ngay", 3, 1, None, None),
    ],
    "tp_hcm": [
        ("Nhà hát Thành phố", "van_hoa", "Quận 1",
         "Nhà hát do người Pháp xây thời thuộc địa (khoảng năm 1898 đến 1900), một trong những nhà hát đẹp nhất Đông Nam Á; nay thường diễn "
         "chương trình xiếc tre À Ố Show kết hợp truyền thống Việt với xiếc hiện đại, thỉnh thoảng có hòa nhạc cổ điển. "
         f"[Địa chỉ: 7 Lam Son Square, District 1; Website: http://www.luneproduction.com/saigon-opera-house {NHAN_EN('bản ngày 16/11/2026')}]",
         1, "toi", 2, 0, None, EN_HCM),
        ("Bến Nhà Rồng", "lich_su", "Quận 4",
         "Bến cảng bên sông Sài Gòn, nơi Nguyễn Tất Thành ra đi tìm đường cứu nước năm 1911; nay là Bảo tàng Hồ Chí Minh, chi nhánh TP. Hồ Chí Minh.",
         1, "sang", 3, 0, None, None),
    ],
    "vung_tau": [
        ("Hồ Tràm (Wonder Museum, công viên nước Tropicana)", "giai_tri", "Hồ Tràm (cách khoảng 50 km)",
         "Vùng biển Hồ Tràm phía đông bắc Vũng Tàu có các khu vui chơi như bảo tàng mô hình kỳ quan thế giới Wonder Museum và công viên nước Tropicana Park.",
         5, "ca_ngay", 3, 1, None, None),
    ],
    "ben_tre": [
        ("Cồn Phụng", "van_hoa", "Sông Tiền",
         "Cù lao giữa sông Tiền, đi thuyền tới; còn dấu tích kiến trúc của Đạo Dừa do ông Nguyễn Thành Nam lập giữa thế kỷ 20, cùng xưởng kẹo dừa "
         "và đồ thủ công từ dừa. [Giờ mở cửa: 07:30 - 17:30; Giá vé: 50.000 VNĐ/người; "
         f"Website: http://conphungtourist.com {NHAN_VI('26/10/2026')}]", 2.5, "bat_ky", 2, 1, None, VI_VL),
        ("Cồn Quy", "thien_nhien", "Sông Tiền",
         "Cù lao trên sông Tiền gần Mỹ Tho: đi thuyền qua rạch dừa nước, nghe đờn ca tài tử, ăn trái cây.", 3, "bat_ky", 3, 1, None, None),
    ],
    "ca_mau": [
        ("Chợ nổi Cà Mau", "van_hoa", "Trung tâm",
         "Chợ nổi buổi sáng sớm trên sông Gành Hào ở thành phố Cà Mau, mua bán trái cây, nông sản, ăn sáng trên ghe.", 1.5, "sang", 2, 0,
         "Nên đến khoảng 5 đến 7 giờ sáng.", None),
    ],
    "phu_quoc": [
        ("Thị trấn Hoàng Hôn (Sunset Town)", "giai_tri", "Nam đảo",
         "Khu phố kiến trúc kiểu Địa Trung Hải ở mũi nam đảo, có cầu Hôn ngắm hoàng hôn và chương trình biểu diễn buổi tối; gần ga cáp treo Hòn Thơm.",
         3, "toi", 2, 0, None, None),
        ("Bãi Dài", "bien", "Bắc đảo",
         "Bãi biển dài, cát trắng ở phía tây bắc đảo, ngắm hoàng hôn; gần các khu vui chơi bắc đảo.", 2.5, "chieu", 2, 0, None, None),
    ],
}

# Tên gọi để nhận diện câu hỏi nhắc địa điểm mới (ví dụ "Chùa Hương đi thế nào?")
THEM_TEN_GOI = {
    "ha_noi": ["chua huong", "chua mot cot", "bat trang", "co loa", "ba vi", "suoi nga", "doi bu"],
    "ninh_binh": ["tam chuc", "chua tam chuc"],
    "da_nang": ["deo hai van", "tien sa", "cau tinh yeu"],
    "phong_nha": ["hang en", "hang son doong"],
    "buon_ma_thuot": ["yok don", "lang ca phe trung nguyen"],
    "da_lat": ["zoodoo", "duong ham dat set"],
    "nha_trang": ["hon tam", "binh hung", "dao binh hung"],
    "mui_ne": ["novaworld phan thiet"],
    "tp_hcm": ["ben nha rong", "nha hat thanh pho"],
    "vung_tau": ["ho tram"],
    "ben_tre": ["con phung", "con quy"],
    "phu_quoc": ["sunset town", "thi tran hoang hon", "hon thom"],
}

# ---------- Điểm đến mới (tổng quan, khí hậu, tháng, món ăn, lưu trú: nhóm tự biên soạn) ----------
DIEM_DEN_MOI = [
    dict(ma="cat_ba", ten="Đảo Cát Bà", qg="Việt Nam", vung="Miền Bắc", tags="bien,thien_nhien",
         mota="Đảo lớn nhất quần đảo Cát Bà (Hải Phòng), cửa ngõ vịnh Lan Hạ, có vườn quốc gia với rừng trên núi đá vôi; cùng vịnh Hạ Long "
              "là di sản thiên nhiên thế giới.",
         khihau="Mùa hè (khoảng tháng 5 đến 8) nóng, biển đẹp nhưng đông và có thể có bão; mùa xuân, thu dễ chịu; mùa đông lạnh, biển động, ít khách.",
         ngay=(2, 3), cp=2,
         dichuyen="Từ Hải Phòng đi tàu cao tốc, hoặc đi đường bộ ra đảo Cát Hải rồi qua phà sang Cát Bà; từ Hạ Long đi phà từ Tuần Châu. "
                  "Trên đảo thuê xe máy hoặc xe điện.",
         luuy="Cuối tuần mùa hè và dịp lễ rất đông; tàu, phà có thể ngừng khi có bão. Chọn tàu vịnh có đăng ký, mặc áo phao khi chèo kayak.",
         nen=[4, 5, 6, 9, 10], tranh=[1, 2],
         ghichu={(5, 6, 7, 8): "Mùa biển đẹp, rất đông, có thể có bão", (4, 9, 10): "Dễ chịu, bớt đông", (12, 1, 2): "Lạnh, biển động"},
         alias=["cat ba", "dao cat ba", "lan ha", "vinh lan ha", "cai beo"],
         dd=[("Vườn quốc gia Cát Bà", "thien_nhien", "Trung tâm đảo",
              "Hơn 17.300 ha rừng trên núi đá vôi và vùng biển, nơi sống duy nhất trên thế giới của voọc đầu trắng Cát Bà; có đường leo lên đỉnh "
              "Ngự Lâm ngắm thung lũng, động Trung Trang và làng cổ Việt Hải nằm giữa rừng. [Giờ mở cửa: 07:30 - 17:00; Giá vé: vé vào cổng "
              f"80.000 VNĐ/người; Website: http://catbanp.com.vn {NHAN_VI('11/10/2026')}]",
              3, "sang", 1, 0, "Đường leo đỉnh trơn sau mưa.", VI_HP),
             ("Vịnh Lan Hạ và làng chài Cái Bèo", "bien", "Vịnh Lan Hạ",
              "Vịnh hình vòng cung tiếp giáp phía nam vịnh Hạ Long với hơn 400 đảo đá vôi và nhiều bãi cát nhỏ; làng chài nổi Cái Bèo vừa là di chỉ "
              "khảo cổ hơn 7.000 năm vừa là làng nuôi cá lồng bè lâu đời. Tour thường ghé đảo Ba Trái Đào, đảo Khỉ, chèo kayak Hang Sáng - Hang Tối. "
              f"[Giá vé: vé tham quan vịnh 80.000 VNĐ/người {NHAN_VI('11/10/2026')}]", 5, "bat_ky", 1, 1, None, VI_HP),
             ("Bãi tắm Cát Cò 1, 2, 3", "bien", "Thị trấn Cát Bà",
              "Ba bãi tắm giữa các vách đá vôi hướng ra vịnh Lan Hạ, cách trung tâm khoảng 1 km, nối với nhau bằng đường đi bộ men vách đá. "
              f"[Giá vé: miễn phí {NHAN_VI('11/10/2026')}]", 2, "chieu", 1, 0, None, VI_HP),
             ("Hang Quân Y", "lich_su", "Trung tâm đảo",
              "Bệnh viện dã chiến trong lòng hang đá vôi, hoàn thành năm 1965, gồm 3 tầng với 17 phòng chức năng.", 1, "bat_ky", 2, 0, None, VI_HP)],
         mon=[("Cua đá", "mon_chinh", "Cua sống trong hốc đá ven đảo, thường hấp hoặc rang me.", "Nhà hàng hải sản thị trấn"),
              ("Tu hài", "mon_chinh", "Nhuyễn thể nướng mỡ hành hoặc hấp sả.", "Nhà hàng hải sản"),
              ("Hải sản nhà bè", "mon_chinh", "Chọn hải sản tươi tại nhà bè trên vịnh Lan Hạ.", "Nhà bè vịnh Lan Hạ")],
         o=[("Thị trấn Cát Bà", "Khách sạn, nhà nghỉ", "Mọi đối tượng", 1, "Gần bãi Cát Cò, nhiều quán ăn, bến tàu đi vịnh."),
            ("Vịnh Lan Hạ", "Du thuyền ngủ đêm, resort trên đảo nhỏ", "Cặp đôi, gia đình", 3, "Ngủ trên vịnh, yên tĩnh.")],
         kn=["Ngày 1: vườn quốc gia và Hang Quân Y, chiều tắm biển Cát Cò; ngày 2: tour vịnh Lan Hạ, chèo kayak, ghé làng chài Cái Bèo."]),

    dict(ma="lang_co", ten="Lăng Cô", qg="Việt Nam", vung="Miền Trung", tags="bien",
         mota="Thị trấn biển nằm giữa Huế và Đà Nẵng, dưới chân đèo Hải Vân, có bãi cát dài và đầm Lập An.",
         khihau="Mùa khô khoảng tháng 3 đến 8, biển đẹp nhất khoảng tháng 4 đến 7; mùa mưa bão khoảng tháng 9 đến 12, biển động.",
         ngay=(1, 2), cp=2,
         dichuyen="Cách Đà Nẵng khoảng 30 km (qua hầm hoặc đèo Hải Vân), cách Huế khoảng 65 km; có ga tàu Lăng Cô trên tuyến Bắc – Nam.",
         luuy="Mùa mưa bão (khoảng tháng 9 đến 12) biển động, không nên tắm biển.",
         nen=[4, 5, 6, 7], tranh=[10, 11],
         ghichu={(4, 5, 6, 7): "Biển êm, nắng", (9, 10, 11, 12): "Mưa bão, biển động"},
         alias=["lang co", "vinh lang co", "dam lap an", "lap an"],
         dd=[("Bãi biển Lăng Cô", "bien", "Thị trấn",
              "Bãi cát trắng dài, nước trong, hàng dừa ven biển; nhiều resort dọc bờ.", 2.5, "chieu", 1, 0, None, None),
             ("Đầm Lập An", "check_in", "Đầm Lập An",
              "Đầm nước lợ phía sau thị trấn, núi bao quanh, ngắm hoàng hôn và ăn hàu.", 1, "chieu", 1, 0, None, None),
             ("Đèo Hải Vân", "check_in", "Phía nam (giáp Đà Nẵng)",
              "Đường quốc lộ cũ vượt núi giữa Đà Nẵng và Lăng Cô trước khi có hầm dài 6,2 km; trên đỉnh có cảnh rất đẹp và di tích công sự cũ.",
              2, "sang", 1, 1, None, EN_LC),
             ("Vườn quốc gia Bạch Mã", "thien_nhien", "Cách khoảng 30 km",
              "Núi cao khoảng 1.450 m, đỉnh mát hơn nhiều so với vùng thấp; đường lên từ quốc lộ 1, có trung tâm du khách ở cổng vườn.",
              5, "ca_ngay", 2, 1, None, EN_LC),
             ("Suối Voi", "thien_nhien", "Phía bắc (khoảng 15 km)",
              "Suối nước mát giữa rừng, có chòi tre ven suối, ăn uống dã ngoại, nhìn lên núi rất đẹp; rẽ trái từ quốc lộ 1 khoảng 15 km phía bắc Lăng Cô.",
              3, "bat_ky", 2, 1, None, EN_LC)],
         mon=[("Hàu đầm Lập An", "mon_chinh", "Hàu nuôi trong đầm, nướng mỡ hành hoặc ăn sống.", "Quán ven đầm"),
              ("Hải sản Lăng Cô", "mon_chinh", "Ghẹ, mực, cá tươi từ biển.", "Nhà hàng ven biển")],
         o=[("Ven bãi biển Lăng Cô", "Resort, khách sạn", "Gia đình, cặp đôi", 3, "Resort sát biển, yên tĩnh."),
            ("Thị trấn Lăng Cô", "Nhà nghỉ", "Tiết kiệm", 1, "Gần đầm Lập An và quán hải sản.")],
         kn=["Có thể ghé Lăng Cô trên đường Huế – Đà Nẵng: đi đèo Hải Vân ngắm cảnh, ăn hàu đầm Lập An, tắm biển."]),

    dict(ma="phu_yen", ten="Phú Yên (Tuy Hòa)", qg="Việt Nam", vung="Miền Trung", tags="bien,thien_nhien",
         mota="Vùng biển Nam Trung Bộ với Gành Đá Đĩa, Mũi Điện, đầm Ô Loan và tháp Nhạn; tỉnh Phú Yên cũ nay thuộc tỉnh Đắk Lắk, trung tâm là Tuy Hòa.",
         khihau="Mùa khô khoảng tháng 2 đến 8, nắng đẹp; mưa bão khoảng tháng 9 đến 12.",
         ngay=(2, 3), cp=1,
         dichuyen="Bay đến sân bay Tuy Hòa hoặc đi tàu hỏa, xe khách tuyến Bắc – Nam; các điểm cách xa nhau nên thuê xe máy hoặc ô tô.",
         luuy="Gành Đá Đĩa và Mũi Điện cách Tuy Hòa 30 đến 40 km theo hai hướng ngược nhau, nên chia hai ngày.",
         nen=[3, 4, 5, 6, 7], tranh=[10, 11],
         ghichu={(3, 4, 5, 6, 7): "Nắng, biển êm", (10, 11): "Mưa lũ, bão", (1,): "Đón bình minh đầu năm ở Mũi Điện"},
         alias=["phu yen", "tuy hoa", "ganh da dia", "ghenh da dia", "mui dien", "dam o loan"],
         dd=[("Gành Đá Đĩa", "thien_nhien", "Phía bắc (Tuy An)",
              "Di tích quốc gia đặc biệt: dung nham bazan gặp nước biển nguội đi, nứt thành hàng vạn cột đá hình lục giác, ngũ giác xếp sát nhau "
              "nhô ra biển; cách trung tâm Tuy Hòa khoảng 35 km về phía bắc. "
              f"[Giờ mở cửa: 07:00 - 17:30; Giá vé: 40.000 VNĐ/người {NHAN_VI('26/10/2026')}]", 2, "sang", 1, 1, None, VI_DL),
             ("Mũi Điện và hải đăng Đại Lãnh", "check_in", "Phía nam (đèo Cả)",
              "Một trong những nơi đón bình minh sớm nhất trên đất liền Việt Nam; hải đăng do người Pháp xây năm 1890, cao 26 m trên mũi đá, "
              f"nhìn xuống bãi Môn cát trắng. [Giờ mở cửa: 07:00 - 17:00; Giá vé: 20.000 VNĐ/người {NHAN_VI('26/10/2026')}]",
              2.5, "sang", 1, 1, "Muốn đón bình minh phải xuất phát rất sớm; kiểm tra giờ mở cổng.", VI_DL),
             ("Tháp Nhạn", "lich_su", "Trung tâm Tuy Hòa",
              "Tháp Chăm Pa thế kỷ 11 trên núi Nhạn bên sông Đà Rằng, cao 23,5 m bằng gạch nung, di tích quốc gia đặc biệt. "
              f"[Giờ mở cửa: 06:30 - 21:00; Giá vé: 15.000 VNĐ/người {NHAN_VI('26/10/2026')}]", 1, "chieu", 1, 0, None, VI_DL),
             ("Đầm Ô Loan", "thien_nhien", "Phía bắc (Tuy An)",
              "Đầm nước lợ hơn 1.200 ha thông ra biển giữa các dãy đồi, nổi tiếng sò huyết, hàu, cua huỳnh đế. "
              f"[Giá vé: miễn phí {NHAN_VI('26/10/2026')}]", 1.5, "chieu", 2, 1, None, VI_DL),
             ("Vịnh Vũng Rô", "bien", "Phía nam (đèo Cả)",
              "Vịnh nước sâu kín gió dưới chân đèo Cả, từng là bến nhận vũ khí của những chuyến tàu không số trong kháng chiến. "
              f"[Giá vé: miễn phí {NHAN_VI('26/10/2026')}]", 1.5, "bat_ky", 2, 1, None, VI_DL),
             ("Tháp Nghinh Phong", "check_in", "Trung tâm Tuy Hòa",
              "Công trình hiện đại ở quảng trường Nghinh Phong ven biển Tuy Hòa, thiết kế gợi hình các cột đá của Gành Đá Đĩa; buổi tối lên đèn.",
              0.5, "toi", 2, 0, None, None)],
         mon=[("Mắt cá ngừ đại dương", "mon_chinh", "Món hầm thuốc bắc hoặc nướng, đặc sản Phú Yên.", "Quán hải sản Tuy Hòa"),
              ("Sò huyết đầm Ô Loan", "mon_chinh", "Sò huyết nướng hoặc rang me.", "Quán ven đầm Ô Loan"),
              ("Bánh hỏi lòng heo", "mon_chinh", "Bánh hỏi ăn kèm lòng heo, món sáng phổ biến.", "Quán sáng Tuy Hòa")],
         o=[("Trung tâm Tuy Hòa (ven biển)", "Khách sạn", "Mọi đối tượng", 2, "Gần quảng trường Nghinh Phong và tháp Nhạn."),
            ("Gần Gành Đá Đĩa (Tuy An)", "Homestay", "Nhóm bạn", 1, "Tiện ngắm bình minh ở gành.")],
         kn=["Ngày 1 đi phía bắc: Gành Đá Đĩa, đầm Ô Loan; ngày 2 dậy sớm đón bình minh ở Mũi Điện, ghé vịnh Vũng Rô, tối dạo tháp Nghinh Phong."]),

    dict(ma="rach_gia", ten="Rạch Giá", qg="Việt Nam", vung="Miền Nam", tags="van_hoa,bien",
         mota="Thành phố ven vịnh Thái Lan, cửa ngõ đi tàu ra Phú Quốc và quần đảo Nam Du; tỉnh Kiên Giang cũ nay thuộc tỉnh An Giang.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11.",
         ngay=(1, 2), cp=1,
         dichuyen="Xe khách từ TP. Hồ Chí Minh khoảng 5 đến 6 giờ, hoặc bay đến sân bay Rạch Giá; từ bến tàu Rạch Giá có tàu cao tốc đi Phú Quốc, Nam Du.",
         luuy="Tàu ra đảo có thể hủy khi biển động mùa mưa.",
         nen=[12, 1, 2, 3], tranh=[],
         ghichu={(12, 1, 2, 3, 4): "Mùa khô", (8, 9, 10): "Mưa nhiều, biển có thể động"},
         alias=["rach gia"],
         dd=[("Đình thần Nguyễn Trung Trực", "lich_su", "Trung tâm",
              f"Đền thờ Nguyễn Trung Trực, thủ lĩnh phong trào chống Pháp thế kỷ 19. [Địa chỉ: 7 Nguyễn Công Trứ {NHAN_VI('mục sửa 08/07/2017')}]",
              1, "sang", 1, 0, None, VI_RG),
             ("Chùa Sắc Tứ Tam Bảo", "tam_linh", "Trung tâm",
              "Ngôi chùa cổ nổi tiếng của Rạch Giá, từng là cơ sở cách mạng những năm 1943 đến 1945. "
              f"[Địa chỉ: 3 Sư Thiện Ân {NHAN_VI('mục sửa 08/07/2017')}]", 0.5, "sang", 2, 0, None, VI_RG),
             ("Cổng Tam Quan", "check_in", "Trung tâm",
              "Công trình kiến trúc kiểu truyền thống có ba cửa vòm, gần ngã tư Nguyễn Trung Trực – Lạc Hồng.", 0.5, "bat_ky", 3, 0, None, VI_RG),
             ("Bảo tàng Kiên Giang", "van_hoa", "Trung tâm",
              f"Bảo tàng tỉnh Kiên Giang cũ. [Địa chỉ: 27 Nguyễn Văn Trỗi {NHAN_VI('mục sửa 08/07/2017')}]", 1, "chieu", 2, 0, None, VI_RG)],
         mon=[("Bún cá Kiên Giang", "mon_chinh", "Bún nước dùng nghệ với cá lóc.", "Quán sáng"),
              ("Hải sản", "mon_chinh", "Ghẹ, mực, cá từ vùng biển Kiên Giang.", "Nhà hàng ven biển")],
         o=[("Trung tâm (gần bến tàu)", "Khách sạn", "Khách đi tiếp ra đảo", 1, "Tiện bắt tàu sớm đi Phú Quốc, Nam Du."),
            ("Khu lấn biển", "Khách sạn", "Gia đình", 2, "Khu mới, gần công viên ven biển.")],
         kn=["Rạch Giá thường là điểm dừng một đêm trước khi đi tàu ra Nam Du hoặc Phú Quốc."]),

    dict(ma="nam_du", ten="Quần đảo Nam Du", qg="Việt Nam", vung="Miền Nam", tags="bien,thien_nhien",
         mota="Quần đảo hơn 20 hòn đảo thuộc Kiên Hải (tỉnh Kiên Giang cũ, nay thuộc An Giang), còn hoang sơ với bãi cát, nước trong và làng chài.",
         khihau="Đẹp nhất mùa khô khoảng tháng 12 đến 4, biển lặng; khoảng tháng 6 đến 10 có gió mùa tây nam, sóng lớn, tàu dễ hủy.",
         ngay=(2, 3), cp=1,
         dichuyen="Tàu cao tốc từ Rạch Giá khoảng 2 đến 3 giờ đến đảo lớn (Củ Tron); giữa các đảo đi ghe, trên đảo đi xe máy.",
         luuy="Dịch vụ còn ít; điện, nước, sóng điện thoại hạn chế ở đảo nhỏ. Đặt phòng và vé tàu trước, theo dõi thời tiết.",
         nen=[1, 2, 3, 4], tranh=[7, 8, 9],
         ghichu={(12, 1, 2, 3, 4): "Mùa khô, biển lặng", (7, 8, 9): "Gió mùa tây nam, sóng lớn"},
         alias=["nam du", "dao nam du", "quan dao nam du", "cu tron"],
         dd=[("Bãi Cây Mến", "bien", "Đảo lớn (Củ Tron)",
              "Bãi tắm đẹp nhất đảo lớn, cát trắng, nước trong.", 2.5, "chieu", 1, 0, None, None),
             ("Hải đăng Nam Du", "check_in", "Đảo lớn (Củ Tron)",
              "Hải đăng trên đỉnh núi của đảo lớn, leo bộ lên ngắm toàn cảnh quần đảo.", 1.5, "sang", 1, 0, "Đường dốc, đi sáng sớm cho mát.", None),
             ("Hòn Mấu", "bien", "Đảo nhỏ",
              "Đảo nhỏ có bãi cát và rạn đá, đi ghe từ đảo lớn, thường kết hợp lặn ngắm san hô.", 4, "bat_ky", 1, 1, None, None),
             ("Tour ghe các đảo nhỏ", "giai_tri", "Quanh quần đảo",
              "Đi ghe ghé Hòn Dầu, Hòn Hai Bờ Đập và các đảo nhỏ khác, câu cá, lặn ngắm san hô.", 5, "ca_ngay", 2, 1, "Mặc áo phao khi đi ghe.", None)],
         mon=[("Hải sản tươi", "mon_chinh", "Nhum (cầu gai), ghẹ, mực, cá nướng từ ghe đánh bắt.", "Quán trên đảo, nhà bè"),
              ("Gỏi cá trích", "mon_chinh", "Gỏi cá trích cuốn bánh tráng, món quen của vùng biển Kiên Giang.", "Quán trên đảo")],
         o=[("Đảo Củ Tron (đảo lớn)", "Nhà nghỉ, homestay", "Nhóm bạn", 1, "Nhiều chỗ ở nhất, gần bến tàu."),
            ("Đảo nhỏ", "Homestay, cắm trại", "Nhóm bạn trẻ", 1, "Hoang sơ, dịch vụ hạn chế.")],
         kn=["Đi 2 ngày 1 đêm: ngày 1 đến đảo lớn, chiều tắm bãi Cây Mến; ngày 2 leo hải đăng sáng sớm rồi đi ghe ra các đảo nhỏ."]),

    dict(ma="mang_den", ten="Măng Đen", qg="Việt Nam", vung="Tây Nguyên", tags="nui,thien_nhien",
         mota="Cao nguyên mát mẻ ở độ cao khoảng 1.000 đến 1.200 m (Kon Tum cũ, nay thuộc tỉnh Quảng Ngãi), có rừng thông, hồ, thác, thường được "
              "ví là 'Đà Lạt thứ hai'.",
         khihau="Mát quanh năm; mùa khô khoảng tháng 11 đến 4 trời đẹp, khoảng tháng 1, 2 có thể có mai anh đào nở; mùa mưa khoảng tháng 5 đến 10.",
         ngay=(1, 2), cp=1,
         dichuyen="Cách thành phố Kon Tum khoảng 50 đến 60 km theo quốc lộ 24; tại chỗ đi xe máy hoặc ô tô.",
         luuy="Đường đèo có sương mù, mùa mưa dễ trơn; buổi tối lạnh nên mang áo ấm.",
         nen=[12, 1, 2, 3], tranh=[8, 9],
         ghichu={(1, 2): "Có thể có mai anh đào (tùy năm)", (12, 3, 4): "Mùa khô, trời trong", (6, 7, 8, 9, 10): "Mưa nhiều"},
         alias=["mang den", "kon plong"],
         dd=[("Hồ Đăk Ke", "thien_nhien", "Trung tâm",
              "Hồ nước giữa rừng thông ngay thị trấn, đi dạo, chụp ảnh.", 1, "sang", 1, 0, None, None),
             ("Thác Pa Sỹ", "thien_nhien", "Ngoại ô",
              "Thác nước giữa rừng gần thị trấn, có lối đi bộ xuống chân thác.", 1.5, "bat_ky", 1, 0, "Đường xuống thác trơn khi mưa.", None),
             ("Tượng Đức Mẹ Măng Đen", "tam_linh", "Trung tâm",
              "Khu hành hương Công giáo với tượng Đức Mẹ giữa rừng thông.", 1, "bat_ky", 2, 0, None, None),
             ("Rừng thông Măng Đen", "thien_nhien", "Quanh thị trấn",
              "Rừng thông bao quanh thị trấn, đi dạo, cắm trại.", 2, "chieu", 2, 0, None, None)],
         mon=[("Gà nướng, cơm lam", "mon_chinh", "Gà thả nướng than ăn với cơm lam.", "Quán ăn thị trấn"),
              ("Gỏi lá", "mon_chinh", "Món cuốn nhiều loại lá rừng, đặc sản vùng Kon Tum.", "Quán ăn")],
         o=[("Thị trấn Măng Đen", "Homestay, nhà gỗ, khách sạn nhỏ", "Gia đình, nhóm bạn", 1, "Giữa rừng thông, gần hồ Đăk Ke."),
            ("Ven đồi thông", "Homestay, glamping", "Cặp đôi", 2, "Yên tĩnh, view rừng.")],
         kn=["Kết hợp Kon Tum và Măng Đen 2 đến 3 ngày: ngày 1 nhà thờ Gỗ ở Kon Tum, ngày 2 lên Măng Đen dạo hồ Đăk Ke, thác Pa Sỹ."]),
]


def apply(dests):
    """dests: danh sách (dict điểm đến, phạm vi). Thêm địa điểm, tên gọi vào điểm đến đã có; trả về danh sách điểm đến mới."""
    by_ma = {d["ma"]: d for d, _ in dests}
    for ma, rows in THEM_DIA_DIEM.items():
        d = by_ma[ma]
        names = {r[0] for r in d["dd"]}
        d["dd"] = list(d["dd"]) + [r for r in rows if r[0] not in names]
    for ma, al in THEM_TEN_GOI.items():
        d = by_ma[ma]
        d["alias"] = list(d["alias"]) + [a for a in al if a not in d["alias"]]
    return [(d, "trong_nuoc") for d in DIEM_DEN_MOI]


def tu_viet():
    """Các dòng nhóm tự viết trong đợt bổ sung (để thành viên kiểm tra)."""
    out = [(ma, r[0]) for ma, rows in THEM_DIA_DIEM.items() for r in rows if r[-1] is None]
    for d in DIEM_DEN_MOI:
        out.append((d["ma"], "(tổng quan, khí hậu, tháng, món ăn, lưu trú)"))
        out += [(d["ma"], r[0]) for r in d["dd"] if r[-1] is None]
    return out
