# -*- coding: utf-8 -*-
"""Bổ sung tỉnh thành trong nước (tháng 12/2026): mỗi tỉnh cũ (63 tỉnh, thành trước 1/7/2025) có ít nhất 2 địa điểm.

Trước đợt này 29 tỉnh cũ chưa có điểm đến nào (ví dụ Nghệ An chưa có khu di tích Kim Liên, quê Chủ tịch Hồ Chí Minh).
Đã đối chiếu bài "Top 100 địa điểm du lịch Việt Nam" của Traveloka: cả 100 mục đều đã có trong dữ liệu và không mục nào
thuộc 29 tỉnh này, nên địa điểm được chọn từ bài tỉnh của Wikivoyage tiếng Việt (viết lại cho 34 tỉnh, thành mới).

Nguồn:
  - Wikivoyage tiếng Việt, bản xuất dump ngày 02/12/2026, CC BY-SA 4.0 -> nguon_id 4 (trích, rút gọn mô tả;
    giờ mở cửa, giá vé giữ nguyên trong ngoặc vuông kèm ngày sửa đổi của bài; không lấy số điện thoại vì không đáng tin)
  - Wikivoyage tiếng Anh, bản xuất dump ngày 01/12/2026, CC BY-SA 4.0 -> nguon_id 2 (một hoạt động dù lượn ở Mù Cang Chải)
  - Nhóm tự viết (nguon_id 1): tổng quan, khí hậu, tháng nên đi, di chuyển, món ăn, lưu trú của từng điểm đến và vài địa điểm
    không có trong Wikivoyage (Bình Dương, Hậu Giang, Bạc Liêu...). Không ghi giá, giờ mở cửa. Danh sách ở KIEM_TRA_BO_SUNG.md.

Sáp nhập tỉnh: theo Nghị quyết 202/2025/QH15, từ 1/7/2025 cả nước còn 34 tỉnh, thành. Mỗi điểm đến ở đây ứng với một tỉnh cũ
(người dùng vẫn hay gọi tên tỉnh cũ); phần mô tả ghi tỉnh mới, tên gọi khác gồm cả tên tỉnh cũ và tên tỉnh mới.
Tên huyện trong cột khu vực là tên cũ (cấp huyện không còn từ 1/7/2025) để dễ hình dung vị trí.

Mỗi địa điểm: (ten, loai, khu_vuc, mo_ta, gio, buoi, uu_tien, ngoai_thanh, luu_y, nguon) như bo_sung_traveloka.py.
"""
from urllib.parse import quote


def _vi(title):
    return dict(nguon=4, url="https://vi.wikivoyage.org/wiki/" + quote(title.replace(" ", "_")))


def _en(title):
    return dict(nguon=2, url="https://en.wikivoyage.org/wiki/" + quote(title.replace(" ", "_")))


NHAN_VI = lambda ngay: f"(Wikivoyage tiếng Việt, bản ngày {ngay}; có thể đã thay đổi)"
NHAN_EN = lambda ngay: f"(Wikivoyage tiếng Anh, {ngay}; có thể đã thay đổi)"


def V(bai, ngay):
    """Địa điểm trích từ bài Wikivoyage tiếng Việt `bai` (ngày sửa đổi của bài trong bản dump 02/12/2026)."""
    src = _vi(bai)

    def row(ten, loai, khu, mota, info, gio, buoi, ut, ngoai, luuy=None):
        return (ten, loai, khu, mota + (f" [{info} {NHAN_VI(ngay)}]" if info else ""), gio, buoi, ut, ngoai, luuy, src)
    return row


def T(ten, loai, khu, mota, gio, buoi, ut, ngoai, luuy=None):
    """Địa điểm nhóm tự viết (không có giá, giờ)."""
    return (ten, loai, khu, mota, gio, buoi, ut, ngoai, luuy, None)


NA, HT, QT, TH = V("Nghệ An", "03/11/2026"), V("Hà Tĩnh", "18/09/2026"), V("Quảng Trị", "26/10/2026"), V("Thanh Hóa", "22/10/2026")
BN, PT, TN, TQ = V("Bắc Ninh", "24/09/2026"), V("Phú Thọ", "31/10/2026"), V("Thái Nguyên", "26/10/2026"), V("Tuyên Quang", "26/10/2026")
LS, LC, HY, HP = V("Lạng Sơn", "06/11/2026"), V("Lai Châu", "06/11/2026"), V("Hưng Yên", "18/09/2026"), V("Hải Phòng", "11/10/2026")
NB, LCA, GL, QN = V("Ninh Bình", "11/10/2026"), V("Lào Cai", "12/10/2026"), V("Gia Lai", "18/09/2026"), V("Quảng Ngãi", "31/10/2026")
LD, DN, TNI, VL = V("Lâm Đồng", "31/10/2026"), V("Đồng Nai", "31/10/2026"), V("Tây Ninh", "26/10/2026"), V("Vĩnh Long", "26/10/2026")
DT = V("Đồng Tháp", "26/10/2026")
MIEN_PHI = "Giá vé: miễn phí"

# ---------- Tên gọi khác cho điểm đến đã có (tỉnh cũ chỉ có một điểm đến) ----------
THEM_TEN_GOI = {
    "tam_dao": ["vinh phuc", "vinh yen", "tay thien"],
    "mai_chau": ["hoa binh"],
    "chau_doc": ["an giang"],
    "vung_tau": ["ba ria"],
}

# ---------- Điểm đến mới: mỗi tỉnh cũ chưa có dữ liệu một điểm đến ----------
DIEM_DEN_MOI = [
    # ===== Bắc Bộ =====
    dict(ma="phu_tho", ten="Phú Thọ", qg="Việt Nam", vung="Miền Bắc", tags="van_hoa,lich_su,thien_nhien",
         mota="Vùng đất Tổ với khu di tích Đền Hùng trên núi Nghĩa Lĩnh; trung du có đồi chè Long Cốc và vườn quốc gia Xuân Sơn. "
              "Từ 1/7/2025 tỉnh Vĩnh Phúc và tỉnh Hòa Bình sáp nhập vào tỉnh Phú Thọ (Tam Đảo, Mai Châu có điểm đến riêng).",
         khihau="Mùa hè nóng ẩm, mưa nhiều; mùa đông lạnh, khô; mùa xuân và mùa thu dễ chịu.",
         ngay=(1, 2), cp=1,
         dichuyen="TP Việt Trì cách Hà Nội khoảng 80 km theo cao tốc Nội Bài – Lào Cai; Đền Hùng cách Việt Trì khoảng 10 km. "
                  "Đồi chè Long Cốc và vườn quốc gia Xuân Sơn ở phía tây (Tân Sơn), cách Việt Trì khoảng 70 đến 90 km.",
         luuy="Dịp Giỗ Tổ Hùng Vương (mùng 10 tháng 3 âm lịch) rất đông, nên đi sớm hoặc tránh ngày chính lễ. Lên đền Thượng phải leo nhiều bậc đá.",
         nen=[3, 4, 9, 10, 11], tranh=[],
         ghichu={(3, 4): "Mùa lễ hội Đền Hùng (Giỗ Tổ mùng 10 tháng 3 âm lịch)", (9, 10, 11): "Thu mát, sương sớm trên đồi chè Long Cốc",
                 (6, 7, 8): "Nóng, mưa rào", (12, 1): "Lạnh"},
         alias=["phu tho", "viet tri", "den hung", "khu di tich den hung", "gio to", "gio to hung vuong", "dat to", "long coc",
                "doi che long coc", "vuon quoc gia xuan son"],
         dd=[PT("Khu di tích Đền Hùng", "lich_su", "Núi Nghĩa Lĩnh (cách Việt Trì khoảng 10 km)",
                "Khu di tích quốc gia đặc biệt thờ các vua Hùng trên núi Nghĩa Lĩnh, gồm đền Hạ, đền Trung, đền Thượng, lăng vua Hùng, "
                "đền Giếng và đền thờ Quốc tổ Lạc Long Quân giữa rừng cây cổ thụ. Tín ngưỡng thờ cúng Hùng Vương là di sản văn hóa phi vật thể "
                "đại diện của nhân loại.",
                "Giờ mở cửa: 07:00 - 18:00 hằng ngày; Giá vé: miễn phí, xe điện và bảo tàng tính riêng", 3, "sang", 1, 1),
             PT("Đồi chè Long Cốc", "thien_nhien", "Tân Sơn (cách Việt Trì khoảng 70 km)",
                "Hàng trăm quả đồi chè tròn như bát úp, được ví như 'vịnh Hạ Long trên cạn' của vùng trung du; sáng sớm mùa thu sương mù "
                "phủ quanh thung lũng chè.", MIEN_PHI, 3, "sang", 2, 1, "Muốn ngắm sương nên ngủ lại gần đồi chè và dậy sớm."),
             PT("Vườn quốc gia Xuân Sơn", "thien_nhien", "Tân Sơn (cực tây tỉnh)",
                "Rừng nhiệt đới trên núi đá vôi với nhiều hang động, cùng bản làng người Dao, người Mường giữ nhiều phong tục cổ truyền.", None, 6, "ca_ngay", 3, 1, "Vào rừng, hang nên đi cùng người dẫn đường địa phương.")],
         mon=[("Thịt chua Thanh Sơn", "dac_san_mang_ve", "Thịt lợn ủ chua với thính gạo trong ống nứa, món của người Mường, ăn kèm lá sung, lá đinh lăng.",
               "Cửa hàng đặc sản"),
              ("Bưởi Đoan Hùng", "dac_san_mang_ve", "Bưởi nổi tiếng của Phú Thọ, mùa khoảng tháng 9 đến cuối năm.", "Chợ, vườn bưởi Đoan Hùng"),
              ("Cá thính Lâm Thao", "dac_san_mang_ve", "Cá ủ thính gạo rang, món truyền thống thường làm dịp Tết.", "Cửa hàng đặc sản")],
         o=[("TP Việt Trì", "Khách sạn", "Mọi đối tượng", 1, "Gần Đền Hùng, tiện về Hà Nội."),
            ("Tân Sơn (Long Cốc, Xuân Sơn)", "Homestay", "Nhóm bạn", 1, "Gần đồi chè, rừng; dịch vụ còn đơn giản.")],
         kn=["Đi trong ngày từ Hà Nội: sáng lên Đền Hùng (đền Hạ, đền Trung, đền Thượng), chiều về Việt Trì. Muốn săn sương đồi chè Long Cốc "
             "thì ngủ lại một đêm ở Tân Sơn, dậy sớm."]),

    dict(ma="thai_nguyen", ten="Thái Nguyên", qg="Việt Nam", vung="Miền Bắc", tags="van_hoa,lich_su,thien_nhien",
         mota="Thủ phủ chè Tân Cương, có hồ Núi Cốc, khu di tích ATK Định Hóa (căn cứ đầu não kháng chiến chống Pháp) và Bảo tàng Văn hóa "
              "các dân tộc Việt Nam. Từ 1/7/2025 tỉnh Bắc Kạn sáp nhập vào tỉnh Thái Nguyên (hồ Ba Bể có điểm đến riêng).",
         khihau="Mùa hè nóng, mưa nhiều; mùa đông lạnh; mùa xuân và mùa thu dễ chịu.",
         ngay=(1, 2), cp=1,
         dichuyen="Cách Hà Nội khoảng 80 km theo cao tốc Hà Nội – Thái Nguyên (khoảng 1,5 giờ); hồ Núi Cốc cách trung tâm khoảng 16 km, "
                  "ATK Định Hóa khoảng 50 km.",
         luuy="Cuối tuần mùa hè hồ Núi Cốc đông khách.",
         nen=[3, 4, 9, 10, 11], tranh=[],
         ghichu={(3, 4): "Mùa chè xuân", (9, 10, 11): "Thu mát, hợp đi hồ Núi Cốc, ATK", (6, 7, 8): "Nóng, mưa rào", (12, 1): "Lạnh"},
         alias=["thai nguyen", "ho nui coc", "nui coc", "che tan cuong", "doi che tan cuong", "atk dinh hoa", "dinh hoa",
                "bao tang van hoa cac dan toc viet nam"],
         dd=[TN("Hồ Núi Cốc", "thien_nhien", "Đại Từ (cách TP Thái Nguyên khoảng 16 km)",
                "Hồ nhân tạo trên sông Công, gắn với truyền thuyết chàng Cốc – nàng Công; có 89 đảo lớn nhỏ, công viên nước, "
                "đền thờ, chùa Thác Vàng và dịch vụ đi thuyền trên hồ.",
                "Giờ mở cửa: 07:00 - 18:00; Giá vé: vé vào cổng trọn gói 130.000 VNĐ/người lớn",
                4, "bat_ky", 1, 1),
             TN("Đồi chè Tân Cương", "van_hoa", "Tân Cương (cách TP Thái Nguyên khoảng 10 km)",
                "Vùng chè nổi tiếng cả nước, được bảo hộ chỉ dẫn địa lý: đồi chè xanh bên sông Công và Không gian văn hóa trà Tân Cương trưng bày "
                "nông cụ sao chè bằng chảo gang, trình diễn pha trà, thưởng thức trà móc câu, trà nõn tôm.",
                "Giờ mở cửa: 07:30 - 17:30; Giá vé: miễn phí tham quan nhà vườn", 2, "sang", 1, 0),
             TN("Khu di tích ATK Định Hóa", "lich_su", "Định Hóa (cách TP Thái Nguyên khoảng 50 km)",
                "Căn cứ đầu não của Trung ương Đảng, Chính phủ và Bộ Tổng tư lệnh thời kháng chiến chống Pháp (1946 - 1954): đồi Tỉn Keo nơi "
                "Bộ Chính trị họp ngày 6/12/1953 quyết định mở chiến dịch Điện Biên Phủ, đồi Khau Tý nơi Bác Hồ ở và làm việc từ năm 1947, "
                "nhà tưởng niệm Chủ tịch Hồ Chí Minh trên đèo De, cụm di tích Khuôn Tát.",
                "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí", 4, "ca_ngay", 2, 1),
             TN("Bảo tàng Văn hóa các dân tộc Việt Nam", "van_hoa", "Trung tâm TP Thái Nguyên",
                "Một trong những bảo tàng lớn ở miền Bắc về văn hóa 54 dân tộc Việt Nam, có phòng trưng bày trong nhà và khu trưng bày ngoài trời "
                "với nhà sàn, nhà rông, nhà trình tường.",
                "Giờ mở cửa: 07:30 - 11:30, 13:30 - 17:00, đóng cửa thứ Hai; Giá vé: 30.000 VNĐ/người lớn, học sinh, sinh viên 10.000 - 15.000 VNĐ", 1.5, "sang", 2, 0)],
         mon=[("Chè Tân Cương", "do_uong", "Trà búp nhỏ, nước xanh, vị chát dịu, hậu ngọt; có thể mua làm quà.",
               "Không gian văn hóa trà Tân Cương, cửa hàng chè"),
              ("Bánh chưng Bờ Đậu", "dac_san_mang_ve", "Bánh chưng nhỏ gói lá dong, nếp dẻo, bán dọc quốc lộ 3 đoạn Bờ Đậu.", "Dọc quốc lộ 3 (Phú Lương)")],
         o=[("TP Thái Nguyên", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, gần bảo tàng."),
            ("Hồ Núi Cốc", "Khu nghỉ, nhà nghỉ ven hồ", "Gia đình", 2, "Yên tĩnh, cảnh hồ.")],
         kn=["Đi 1 ngày từ Hà Nội: sáng Bảo tàng Văn hóa các dân tộc Việt Nam, trưa ăn ở TP Thái Nguyên, chiều đồi chè Tân Cương rồi hồ Núi Cốc; "
             "thêm nửa ngày nếu đi ATK Định Hóa."]),

    dict(ma="bac_kan", ten="Bắc Kạn (hồ Ba Bể)", qg="Việt Nam", vung="Miền Bắc", tags="thien_nhien,nui,van_hoa",
         mota="Vùng núi Việt Bắc với hồ Ba Bể, hồ nước ngọt tự nhiên trên núi đá vôi lớn nhất Việt Nam trong vườn quốc gia Ba Bể, cùng động Puông, "
              "động Nàng Tiên và bản làng người Tày. Từ 1/7/2025 tỉnh Bắc Kạn sáp nhập vào tỉnh Thái Nguyên.",
         khihau="Mùa hè mát hơn đồng bằng nhưng mưa nhiều; mùa đông lạnh, có sương mù; mùa thu (khoảng tháng 9 đến 11) trời trong, đẹp nhất.",
         ngay=(2, 2), cp=1,
         dichuyen="Hồ Ba Bể cách Hà Nội khoảng 230 km (5 đến 6 giờ xe), cách TP Bắc Kạn khoảng 70 km; có xe khách từ Hà Nội đến Chợ Rã rồi đi "
                  "xe máy, taxi vào hồ. Trên hồ đi thuyền của người dân hoặc ban quản lý.",
         luuy="Mặc áo phao khi đi thuyền, chèo kayak; mùa mưa lớn (khoảng tháng 7, 8) nước hồ đục, đường có thể sạt lở.",
         nen=[4, 5, 9, 10, 11], tranh=[],
         ghichu={(9, 10, 11): "Thu, trời trong, đẹp nhất", (4, 5): "Cây cối xanh, chưa mưa nhiều", (7, 8): "Mưa nhiều", (12, 1, 2): "Lạnh, sương mù"},
         alias=["bac kan", "bac can", "ho ba be", "ba be", "vuon quoc gia ba be", "dong puong", "dong nang tien", "pac ngoi", "atk cho don", "cho ra"],
         dd=[TN("Hồ Ba Bể", "thien_nhien", "Ba Bể (cách TP Bắc Kạn khoảng 70 km)",
                "Hồ nước ngọt tự nhiên trên núi đá vôi lớn nhất Việt Nam, ở độ cao khoảng 145 m, gồm ba nhánh Pé Lầm, Pé Lù, Pé Lèng nối nhau; "
                "đi thuyền ghé đảo Bà Góa, đền An Mạ, ao Tiên và thác Đầu Đẳng trên sông Năng.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: vé thắng cảnh 45.000 VNĐ/người, chưa gồm thuyền",
                6, "ca_ngay", 1, 1),
             TN("Động Puông", "thien_nhien", "Hồ Ba Bể (trên sông Năng)",
                "Hang đá vôi lớn dài khoảng 300 m, cao hơn 30 m, sông Năng chảy xuyên qua lòng núi; thuyền đi qua động, trong hang có rất nhiều dơi.",
                None, 1, "bat_ky", 2, 1),
             TN("Động Nàng Tiên", "thien_nhien", "Na Rì (cách TP Bắc Kạn khoảng 65 km)",
                "Hang đá vôi trong núi Phja Trạng với nhiều nhánh phụ, thạch nhũ hình rèm đá và các 'ruộng bậc thang' đá vôi đọng nước trong.",
                "Giờ mở cửa: 07:30 - 17:00; Giá vé: 20.000 VNĐ/người", 1.5, "bat_ky", 3, 1),
             TN("Khu di tích ATK Chợ Đồn", "lich_su", "Chợ Đồn (giáp ATK Định Hóa)",
                "Căn cứ kháng chiến chống Pháp giáp ATK Định Hóa, gắn với Tổng Bí thư Trường Chinh và nhiều cơ quan Trung ương; có các di tích "
                "lán làm việc, nhà trưng bày.", MIEN_PHI, 3, "bat_ky", 3, 1),
             T("Bản Pác Ngòi", "van_hoa", "Ven hồ Ba Bể",
               "Bản người Tày ven hồ với nhiều nhà sàn làm homestay, nơi nghỉ đêm phổ biến khi thăm hồ; có thể đi bộ quanh bản, ăn cơm cùng chủ nhà.",
               2, "chieu", 2, 1)],
         mon=[("Cá nướng hồ Ba Bể", "mon_chinh", "Cá hồ, cá suối nướng than ăn với cơm lam, rau rừng.", "Quán, homestay quanh hồ"),
              ("Miến dong Na Rì", "dac_san_mang_ve", "Miến làm từ củ dong riềng, sợi dai.", "Chợ, cửa hàng đặc sản"),
              ("Bánh coóc mò", "an_vat", "Bánh nếp gói lá dong hình sừng bò của người Tày.", "Chợ phiên, homestay")],
         o=[("Bản Pác Ngòi (ven hồ Ba Bể)", "Homestay nhà sàn", "Gia đình, nhóm bạn", 1, "Ngủ nhà sàn người Tày, sát hồ."),
            ("Chợ Rã", "Nhà nghỉ", "Tiết kiệm", 1, "Thị trấn gần hồ, có chợ.")],
         kn=["Đi 2 ngày 1 đêm từ Hà Nội: ngày 1 đến hồ Ba Bể, chiều chèo kayak, tối ngủ homestay Pác Ngòi; ngày 2 đi thuyền quanh hồ: ao Tiên, "
             "đảo Bà Góa, động Puông, thác Đầu Đẳng."]),

    dict(ma="tuyen_quang", ten="Tuyên Quang", qg="Việt Nam", vung="Miền Bắc", tags="lich_su,thien_nhien,van_hoa",
         mota="Thủ đô kháng chiến với khu di tích Tân Trào (lán Nà Nưa, đình Tân Trào, cây đa Tân Trào), lòng hồ Na Hang – Lâm Bình giữa núi đá vôi "
              "và suối khoáng Mỹ Lâm. Từ 1/7/2025 tỉnh Hà Giang sáp nhập vào tỉnh Tuyên Quang (cao nguyên đá Đồng Văn có điểm đến Hà Giang).",
         khihau="Mùa hè nóng ẩm, mưa nhiều; mùa đông lạnh; mùa thu dễ chịu.",
         ngay=(2, 2), cp=1,
         dichuyen="TP Tuyên Quang cách Hà Nội khoảng 130 km; Tân Trào cách trung tâm khoảng 40 km, Na Hang khoảng 110 km về phía bắc; "
                  "nên đi ô tô hoặc xe máy.",
         luuy="Thuyền tham quan lòng hồ Na Hang thường thuê theo chuyến, đi theo nhóm sẽ tiết kiệm hơn; mặc áo phao.",
         nen=[3, 4, 9, 10, 11], tranh=[],
         ghichu={(9, 10): "Lễ hội Thành Tuyên dịp Trung thu (rằm tháng 8 âm lịch) với nhiều mô hình đèn lồng lớn",
                 (3, 4): "Xuân, hợp đi Na Hang", (6, 7, 8): "Nóng, mưa nhiều", (12, 1): "Lạnh"},
         alias=["tuyen quang", "tan trao", "cay da tan trao", "dinh tan trao", "lan na nua", "na hang", "ho na hang", "lam binh",
                "suoi khoang my lam", "le hoi thanh tuyen"],
         dd=[TQ("Khu di tích Tân Trào", "lich_su", "Sơn Dương (cách TP Tuyên Quang khoảng 40 km)",
                "'Thủ đô Khu giải phóng': lán Nà Nưa nơi Bác Hồ ở và làm việc năm 1945; đình Tân Trào nơi họp Quốc dân Đại hội ngày 16 - 17/8/1945, "
                "bầu Ủy ban Dân tộc giải phóng Việt Nam; cây đa Tân Trào nơi Giải phóng quân làm lễ xuất quân chiều 16/8/1945.",
                "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí, xe điện tham quan tính riêng", 3, "sang", 1, 1),
             TQ("Hồ Na Hang (Na Hang – Lâm Bình)", "thien_nhien", "Na Hang (cách TP Tuyên Quang khoảng 110 km)",
                "Lòng hồ thủy điện giữa núi đá vôi nơi sông Gâm và sông Năng gặp nhau; đi thuyền ngắm cọc Vài Phạ, núi Pác Tạ, thác Khuổi Nhi; "
                "rừng quanh hồ là nơi sống của voọc mũi hếch quý hiếm.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: thuê thuyền tham quan lòng hồ 800.000 - 1.500.000 VNĐ/chuyến",
                6, "ca_ngay", 1, 1),
             TQ("Suối khoáng Mỹ Lâm", "giai_tri", "Mỹ Lâm (cách TP Tuyên Quang khoảng 13 km)",
                "Nguồn khoáng nóng tự nhiên, có dịch vụ tắm khoáng bồn, tắm bùn khoáng.",
                "Giờ mở cửa: 07:00 - 20:00; Giá vé: tắm khoáng bồn, khoáng bùn 80.000 - 250.000 VNĐ/lượt",
                2, "chieu", 2, 1),
             TQ("Thành cổ nhà Mạc Tuyên Quang", "lich_su", "Trung tâm TP Tuyên Quang",
                "Dấu tích thành lũy thời Mạc ven sông Lô, còn cổng thành phía tây và các đoạn chân tường thành.", MIEN_PHI, 0.5, "bat_ky", 3, 0)],
         mon=[("Cam sành Hàm Yên", "dac_san_mang_ve", "Cam sành vỏ dày, nhiều nước, mùa khoảng cuối năm.", "Chợ, vườn cam Hàm Yên"),
              ("Bánh gai Chiêm Hóa", "dac_san_mang_ve", "Bánh gai nhân đậu xanh, dừa, gói lá chuối khô.", "Chợ, cửa hàng đặc sản"),
              ("Cá sông Lô, cá lòng hồ Na Hang", "mon_chinh", "Cá sông, cá hồ nướng hoặc hấp, ăn với rau rừng.", "Quán ở TP Tuyên Quang, Na Hang")],
         o=[("TP Tuyên Quang", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, gần sông Lô."),
            ("Mỹ Lâm", "Khách sạn, khu nghỉ khoáng nóng", "Gia đình", 2, "Tắm khoáng tại chỗ."),
            ("Na Hang – Lâm Bình", "Homestay", "Nhóm bạn", 1, "Gần lòng hồ, bản người Tày.")],
         kn=["Ngày 1: khu di tích Tân Trào (lán Nà Nưa, đình Tân Trào, cây đa), tối tắm khoáng Mỹ Lâm; ngày 2: lên Na Hang đi thuyền lòng hồ."]),

    dict(ma="lang_son", ten="Lạng Sơn", qg="Việt Nam", vung="Miền Bắc", tags="nui,van_hoa,lich_su,am_thuc",
         mota="Xứ Lạng biên giới phía đông bắc với động Tam Thanh, núi Mẫu Sơn, thung lũng Bắc Sơn, ải Chi Lăng và cửa khẩu Hữu Nghị; "
              "nổi tiếng vịt quay, phở chua. Tỉnh giữ nguyên trong đợt sắp xếp tỉnh năm 2025.",
         khihau="Mùa đông rất lạnh, có năm Mẫu Sơn có băng giá; mùa hè mát hơn đồng bằng, mưa nhiều; mùa thu khô, đẹp.",
         ngay=(2, 2), cp=1,
         dichuyen="Cách Hà Nội khoảng 150 km theo cao tốc qua Bắc Giang (khoảng 2,5 đến 3 giờ); có xe khách và tàu hỏa đến ga Lạng Sơn, Đồng Đăng. "
                  "Mẫu Sơn cách TP Lạng Sơn khoảng 30 km, Bắc Sơn khoảng 80 km.",
         luuy="Đường lên Mẫu Sơn dốc, nhiều khúc cua; mùa đông có thể đóng băng trơn trượt, cần xe và người lái quen đường.",
         nen=[2, 3, 9, 10, 11], tranh=[],
         ghichu={(12, 1): "Rất lạnh, có năm Mẫu Sơn có băng giá", (2, 3): "Mùa lễ hội đầu xuân (đền Kỳ Cùng, đền Tả Phủ)",
                 (9, 10): "Lúa chín ở thung lũng Bắc Sơn", (6, 7, 8): "Mưa nhiều"},
         alias=["lang son", "xu lang", "dong tam thanh", "nang to thi", "nui mau son", "mau son", "bac son", "thung lung bac son",
                "ai chi lang", "chi lang", "cua khau huu nghi", "dong dang", "cho ky lua", "ky lua"],
         dd=[LS("Động Tam Thanh", "thien_nhien", "TP Lạng Sơn (cách trung tâm khoảng 2 km)",
                "Hang động thạch nhũ nổi tiếng nhất xứ Lạng, có chùa Tam Thanh trong động, hồ nước trong hang và tượng Phật A Di Đà tạc vào vách đá "
                "từ thời Lê; gần cửa động có đường lên tượng đá nàng Tô Thị và thành nhà Mạc.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: 20.000 VNĐ/người", 1.5, "bat_ky", 1, 0),
             LS("Núi Mẫu Sơn", "thien_nhien", "Lộc Bình (cách TP Lạng Sơn khoảng 30 km)",
                "Vùng núi cao trên 1.500 m, quanh năm mây mù, mát; còn phế tích biệt thự thời Pháp; mùa đông có năm xuất hiện băng giá.",
                MIEN_PHI, 5, "ca_ngay", 1, 1, "Mùa đông mang đủ áo ấm; đường lên núi có thể trơn."),
             LS("Thung lũng Bắc Sơn", "thien_nhien", "Bắc Sơn (cách TP Lạng Sơn khoảng 80 km)",
                "Thung lũng lúa giữa núi đá vôi; lên đỉnh Nà Lay ngắm toàn cảnh những ô ruộng xanh, vàng đan xen.", MIEN_PHI, 4, "sang", 2, 1),
             LS("Ải Chi Lăng", "lich_su", "Chi Lăng (phía nam tỉnh)",
                "Thung lũng hẹp giữa núi đá vôi hiểm trở trên đường cái quan cũ, gắn với các chiến thắng chống quân phương Bắc, tiêu biểu là trận "
                "chém tướng Liễu Thăng năm 1427.", MIEN_PHI, 1, "bat_ky", 3, 1),
             LS("Cửa khẩu Hữu Nghị", "check_in", "Đồng Đăng",
                "Cửa khẩu quốc tế đường bộ Việt Nam – Trung Quốc, có cột mốc km 0 của quốc lộ 1.",
                "Giờ mở cửa: 07:00 - 19:00; Giá vé: miễn phí tham quan khu vực bên ngoài", 1, "sang", 3, 1)],
         mon=[("Vịt quay, lợn quay mắc mật", "mon_chinh", "Vịt, lợn tẩm lá mắc mật rồi quay, da giòn, thơm.", "Nhà hàng TP Lạng Sơn"),
              ("Phở chua", "mon_chinh", "Phở trộn nước sốt chua ngọt với thịt quay, gan, lạc rang, khoai môn chiên.", "Quán ở TP Lạng Sơn"),
              ("Khâu nhục", "mon_chinh", "Thịt ba chỉ hấp cách thủy với khoai môn, mềm béo, món của người Tày, Nùng.", "Nhà hàng địa phương"),
              ("Na Chi Lăng", "dac_san_mang_ve", "Na trồng trên núi đá vôi, mùa khoảng tháng 7 đến 9.", "Chợ, dọc quốc lộ 1 qua Chi Lăng")],
         o=[("TP Lạng Sơn", "Khách sạn", "Mọi đối tượng", 1, "Gần chợ Kỳ Lừa, động Tam Thanh."),
            ("Mẫu Sơn", "Nhà nghỉ, khu nghỉ trên núi", "Nhóm bạn", 2, "Ngủ lại ngắm mây; mùa đông rất lạnh."),
            ("Bắc Sơn", "Homestay nhà sàn", "Nhóm bạn", 1, "Bản người Tày dưới chân núi Nà Lay.")],
         kn=["Ngày 1: động Tam Thanh, chợ Kỳ Lừa, tối ăn vịt quay; ngày 2: lên Mẫu Sơn ngắm mây hoặc đi thung lũng Bắc Sơn (leo đỉnh Nà Lay)."]),

    dict(ma="bac_giang", ten="Bắc Giang", qg="Việt Nam", vung="Miền Bắc", tags="thien_nhien,van_hoa,lich_su",
         mota="Tỉnh trung du phía đông bắc Hà Nội nổi tiếng vải thiều Lục Ngạn, có chùa Vĩnh Nghiêm (mộc bản kinh Phật được UNESCO ghi danh), "
              "khu tâm linh – sinh thái Tây Yên Tử và di tích khởi nghĩa Yên Thế. Từ 1/7/2025 tỉnh Bắc Giang sáp nhập vào tỉnh Bắc Ninh.",
         khihau="Mùa hè nóng, mưa nhiều (mùa vải khoảng tháng 6, 7); mùa xuân, mùa thu dễ chịu; mùa đông lạnh, khô.",
         ngay=(1, 2), cp=1,
         dichuyen="TP Bắc Giang cách Hà Nội khoảng 50 km theo cao tốc Hà Nội – Bắc Giang; Lục Ngạn cách TP Bắc Giang khoảng 40 km; "
                  "Tây Yên Tử ở phía đông (Sơn Động), nên đi ô tô.",
         luuy="Mùa vải đường lên Lục Ngạn đông xe thu mua; nên đi sớm.",
         nen=[3, 4, 6, 7, 10, 11], tranh=[],
         ghichu={(6, 7): "Mùa vải thiều chín, thăm vườn Lục Ngạn", (1, 2, 3): "Mùa lễ hội đầu xuân (Tây Yên Tử, chùa Vĩnh Nghiêm)",
                 (10, 11): "Thời tiết dễ chịu", (12, 1): "Lạnh"},
         alias=["bac giang", "tay yen tu", "luc ngan", "vai thieu luc ngan", "chua bo da", "yen the", "khoi nghia yen the", "khe ro"],
         dd=[BN("Khu du lịch Tây Yên Tử", "tam_linh", "Sơn Động (phía đông tỉnh)",
                "Quần thể chùa và cảnh quan sườn tây dãy Yên Tử, tái hiện con đường hoằng pháp của Phật hoàng Trần Nhân Tông; tuyến cáp treo dài "
                "hơn 2 km qua rừng lên chùa Đồng trên đỉnh.",
                "Giờ mở cửa: 06:30 - 18:00; Giá vé: vào cổng 40.000 VNĐ, cáp treo khứ hồi 260.000 VNĐ/người",
                5, "ca_ngay", 1, 1),
             BN("Chùa Vĩnh Nghiêm (chùa Đức La)", "tam_linh", "Yên Dũng (nơi sông Lục Nam gặp sông Thương)",
                "Chốn tổ của Thiền phái Trúc Lâm, lưu giữ hơn 3.000 bản mộc bản kinh Phật chữ Hán – Nôm được UNESCO ghi danh là Di sản tư liệu "
                "thuộc Chương trình Ký ức Thế giới khu vực châu Á – Thái Bình Dương.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1.5, "sang", 1, 1),
             BN("Vải thiều Lục Ngạn (vùng đồi vải)", "thien_nhien", "Lục Ngạn (cách TP Bắc Giang khoảng 40 km)",
                "Vùng trồng vải thiều lớn nhất Việt Nam, đồi vải bạt ngàn quanh hồ và sông; mùa thu hoạch rộ khoảng tháng 6, 7 có thể thăm vườn.",
                "Giá vé: miễn phí tham quan nhà vườn", 3, "sang", 2, 1, "Ngoài mùa vải cảnh vườn kém hấp dẫn hơn."),
             BN("Chùa Bổ Đà", "tam_linh", "Việt Yên (sườn núi Phượng Hoàng)",
                "Chùa cổ mang kiến trúc vùng Kinh Bắc, có kho mộc bản kinh Phật và vườn tháp mộ lớn với hơn 100 ngôi tháp của các vị sư.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1.5, "bat_ky", 2, 1),
             BN("Khu di tích Khởi nghĩa Yên Thế", "lich_su", "Yên Thế (cách TP Bắc Giang khoảng 30 km)",
                "Di tích quốc gia đặc biệt về cuộc khởi nghĩa nông dân chống Pháp (1884 - 1913) do Đề Nắm, Đề Thám lãnh đạo: đồn Phồn Xương, "
                "đền Thề, chùa Lèo và nhà trưng bày.", "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí", 2, "bat_ky", 3, 1)],
         mon=[("Vải thiều Lục Ngạn", "dac_san_mang_ve", "Vải thiều quả nhỏ, cùi dày, ngọt; chín khoảng tháng 6, 7.", "Vườn, chợ Lục Ngạn"),
              ("Gà đồi Yên Thế", "mon_chinh", "Gà thả đồi thịt chắc, luộc lá chanh hoặc nướng.", "Quán ăn TP Bắc Giang, Yên Thế"),
              ("Mỳ Chũ", "dac_san_mang_ve", "Mỳ gạo làm thủ công ở Chũ (Lục Ngạn), sợi dai, dùng xào hoặc nấu.", "Chợ Chũ, cửa hàng đặc sản"),
              ("Bánh đa Kế", "an_vat", "Bánh đa nướng giòn có vừng của làng Kế gần TP Bắc Giang.", "Cửa hàng đặc sản")],
         o=[("TP Bắc Giang", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, tiện đi các hướng."),
            ("Tây Yên Tử (Sơn Động)", "Khách sạn, homestay", "Khách hành hương", 2, "Gần ga cáp treo, khí hậu mát.")],
         kn=["Mùa vải (khoảng tháng 6, 7) có thể đi trong ngày từ Hà Nội: sáng thăm vườn vải Lục Ngạn, hái và mua vải tại vườn; chiều ghé chùa "
             "Vĩnh Nghiêm. Mùa xuân nên dành 1 ngày cho Tây Yên Tử (đi cáp treo)."]),

    dict(ma="bac_ninh", ten="Bắc Ninh", qg="Việt Nam", vung="Miền Bắc", tags="van_hoa,lich_su",
         mota="Vùng Kinh Bắc, quê hương dân ca quan họ (di sản văn hóa phi vật thể đại diện của nhân loại), có đền Đô thờ các vua Lý, chùa Dâu, "
              "chùa Phật Tích và làng tranh Đông Hồ; cách Hà Nội khoảng 30 km. Từ 1/7/2025 tỉnh Bắc Giang sáp nhập vào tỉnh Bắc Ninh "
              "(Bắc Giang có điểm đến riêng).",
         khihau="Khí hậu đồng bằng Bắc Bộ: mùa xuân mưa phùn, mùa hè nóng ẩm, mùa thu dễ chịu, mùa đông lạnh.",
         ngay=(1, 1), cp=1,
         dichuyen="Cách Hà Nội khoảng 30 km theo quốc lộ 1 hoặc cao tốc; đi trong ngày bằng ô tô, xe máy hoặc xe buýt từ Hà Nội.",
         luuy="Hội Lim (khoảng 13 tháng Giêng âm lịch) rất đông; nên đi sớm.",
         nen=[2, 3, 9, 10, 11], tranh=[],
         ghichu={(2, 3): "Mùa lễ hội đầu xuân (hội Lim)", (6, 7, 8): "Nóng, mưa rào", (9, 10, 11): "Thời tiết dễ chịu", (12, 1): "Lạnh"},
         alias=["bac ninh", "kinh bac", "den do tu son", "ly bat de", "chua phat tich", "phat tich", "chua dau thuan thanh", "luy lau",
                "tranh dong ho", "lang tranh dong ho", "quan ho", "hoi lim", "gom phu lang", "phu lang"],
         dd=[BN("Đền Đô (Lý Bát Đế)", "lich_su", "Từ Sơn (cách Hà Nội khoảng 20 km)",
                "Khu di tích quốc gia đặc biệt thờ tám vị vua nhà Lý trên đất Cổ Pháp, quê hương Lý Công Uẩn; gồm Ngũ Long Môn, hồ Bán Nguyệt, "
                "nhà Tiền tế, Cổ Pháp điện và thủy đình bên hồ.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: 30.000 VNĐ/người", 1.5, "sang", 1, 0),
             BN("Chùa Dâu (Luy Lâu)", "tam_linh", "Thuận Thành (cách TP Bắc Ninh khoảng 20 km)",
                "Được xem là ngôi chùa cổ nhất Việt Nam, ở vùng Luy Lâu xưa, trung tâm thờ Tứ Pháp (Pháp Vân, Pháp Vũ, Pháp Lôi, Pháp Điện); "
                "giữa sân có tháp Hòa Phong bằng gạch.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1, "sang", 1, 1),
             BN("Chùa Phật Tích", "tam_linh", "Tiên Du (cách TP Bắc Ninh khoảng 10 km)",
                "Chùa dựng thời Lý trên núi Lạn Kha, giữ bảo vật quốc gia tượng Phật A Di Đà bằng đá thời Lý và hàng tượng thú đá trước sân; "
                "trên núi có tượng Phật Thích Ca bằng đá lớn nhìn ra sông Đuống.", "Giờ mở cửa: 06:00 - 18:00; Giá vé: miễn phí",
                1.5, "bat_ky", 2, 1),
             T("Làng tranh Đông Hồ", "van_hoa", "Thuận Thành (bên sông Đuống)",
               "Làng nghề tranh dân gian khắc gỗ, in trên giấy dó quét điệp với màu lấy từ cây cỏ, khoáng chất tự nhiên; có thể xem nghệ nhân in "
               "tranh và mua tranh, nhiều nhất dịp trước Tết.", 1.5, "bat_ky", 2, 1),
             BN("Làng gốm Phù Lãng", "van_hoa", "Quế Võ (bên sông Cầu)",
                "Làng gốm thủ công có từ thời Trần, nổi tiếng men da lươn màu nâu vàng từ tro trấu và đất phù sa; làm chum vại, phù điêu, chậu cảnh.",
                MIEN_PHI, 1.5, "bat_ky", 3, 1)],
         mon=[("Bánh phu thê Đình Bảng", "dac_san_mang_ve", "Bánh vỏ bột nếp dẻo trong, nhân đậu xanh, dừa, gói lá chuối hình vuông.",
               "Làng Đình Bảng (Từ Sơn)"),
              ("Nem Bùi", "an_vat", "Nem làm từ thịt lợn, bì và thính gạo, gói lá chuối, ăn với lá sung, lá đinh lăng.", "Quán ở Tiên Du, TP Bắc Ninh")],
         o=[("TP Bắc Ninh", "Khách sạn", "Mọi đối tượng", 1, "Phần lớn khách đi trong ngày từ Hà Nội; nếu ở lại thì chọn trung tâm."),
            ("Từ Sơn", "Khách sạn", "Khách đi lễ hội", 1, "Gần đền Đô, làng Đình Bảng.")],
         kn=["Đi trong ngày từ Hà Nội: sáng đền Đô, làng Đình Bảng (ăn bánh phu thê), trưa ăn ở TP Bắc Ninh, chiều chùa Dâu, làng tranh Đông Hồ. "
             "Muốn nghe quan họ có thể hỏi các câu lạc bộ, nhà văn hóa ở địa phương trước khi đi."]),

    dict(ma="hai_duong", ten="Hải Dương", qg="Việt Nam", vung="Miền Bắc", tags="lich_su,van_hoa",
         mota="Xứ Đông với khu di tích Côn Sơn – Kiếp Bạc gắn với Nguyễn Trãi và Hưng Đạo Đại Vương Trần Quốc Tuấn, Văn miếu Mao Điền, đền thờ "
              "Chu Văn An; nổi tiếng bánh đậu xanh, vải thiều Thanh Hà. Từ 1/7/2025 tỉnh Hải Dương sáp nhập vào thành phố Hải Phòng.",
         khihau="Khí hậu đồng bằng Bắc Bộ: mùa hè nóng ẩm, mùa đông lạnh, mùa xuân mưa phùn.",
         ngay=(1, 2), cp=1,
         dichuyen="TP Hải Dương cách Hà Nội khoảng 60 km theo quốc lộ 5 hoặc cao tốc Hà Nội – Hải Phòng, có tàu hỏa tuyến Hà Nội – Hải Phòng "
                  "dừng ga Hải Dương; khu Côn Sơn – Kiếp Bạc (Chí Linh) cách Hà Nội khoảng 80 km.",
         luuy="Lễ hội mùa xuân Côn Sơn (tháng Giêng âm lịch) và lễ hội mùa thu Kiếp Bạc (tháng 8 âm lịch) rất đông.",
         nen=[2, 3, 6, 9, 10], tranh=[],
         ghichu={(2, 3): "Lễ hội mùa xuân Côn Sơn", (6,): "Mùa vải thiều Thanh Hà", (9, 10): "Lễ hội mùa thu Kiếp Bạc (tháng 8 âm lịch)",
                 (12, 1): "Lạnh"},
         alias=["hai duong", "xu dong", "con son kiep bac", "chua con son", "kiep bac", "den kiep bac", "chi linh", "van mieu mao dien",
                "mao dien", "den tho chu van an", "den cao an phu", "dong kinh chu", "gom chu dau", "vai thieu thanh ha"],
         dd=[HP("Khu di tích Côn Sơn", "tam_linh", "Chí Linh (cách TP Hải Dương khoảng 30 km)",
                "Khu di tích quốc gia đặc biệt gắn với Đệ tam tổ Trúc Lâm Huyền Quang và Nguyễn Trãi: chùa Côn Sơn (Thiên Tư Phúc tự) thời Trần, "
                "suối Côn Sơn, Thạch Bàn, đền thờ Nguyễn Trãi dưới rừng thông và đường lên Bàn Cờ Tiên trên đỉnh núi.",
                "Giờ mở cửa: 07:00 - 18:00; Giá vé: 30.000 VNĐ/người", 3, "sang", 1, 1),
             HP("Đền Kiếp Bạc", "lich_su", "Chí Linh (cách Côn Sơn khoảng 5 km)",
                "Đền thờ Hưng Đạo Đại Vương Trần Quốc Tuấn trên đất Vạn Kiếp, nơi ông đặt đại bản doanh trong kháng chiến chống quân Nguyên "
                "năm 1285 và 1288; đền nhìn ra sông Lục Đầu, có giếng Mắt Rồng.",
                "Giờ mở cửa: 07:00 - 18:00; Giá vé: 30.000 VNĐ/người", 1.5, "chieu", 1, 1),
             HP("Văn miếu Mao Điền", "lich_su", "Cẩm Giàng (cách TP Hải Dương khoảng 15 km)",
                "Văn miếu lớn ở miền Bắc, từng là trường thi Hương của trấn Hải Dương; thờ Khổng Tử và các danh nho như Chu Văn An, Nguyễn Trãi, "
                "Nguyễn Bỉnh Khiêm, Mạc Đĩnh Chi.", "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí", 1, "bat_ky", 2, 1),
             HP("Đền thờ Chu Văn An", "lich_su", "Chí Linh (núi Phượng Hoàng)",
                "Nơi thầy giáo Chu Văn An (1292 - 1370) về ở ẩn dạy học sau khi dâng 'Thất trảm sớ'; lên đền qua nhiều bậc đá giữa rừng thông, "
                "trên núi có mộ thầy.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1.5, "bat_ky", 3, 1),
             HP("Đền Cao An Phụ (động Kính Chủ)", "lich_su", "Kinh Môn (cách TP Hải Dương khoảng 30 km)",
                "Đền Cao trên đỉnh núi An Phụ thờ An Sinh Vương Trần Liễu, thân phụ Trần Hưng Đạo; động Kính Chủ gần đó còn hàng chục văn bia "
                "khắc vào vách đá qua nhiều triều đại.", "Giờ mở cửa: 07:00 - 18:00; Giá vé: miễn phí", 2, "bat_ky", 3, 1)],
         mon=[("Bánh đậu xanh Hải Dương", "dac_san_mang_ve", "Bánh làm từ đậu xanh, đường, mỡ, mịn, tan trong miệng.", "Cửa hàng đặc sản TP Hải Dương"),
              ("Bánh gai Ninh Giang", "dac_san_mang_ve", "Bánh gai nhân đậu xanh, dừa, mỡ, gói lá chuối khô.", "Cửa hàng đặc sản"),
              ("Vải thiều Thanh Hà", "dac_san_mang_ve", "Vải thiều ngọt, mùa khoảng tháng 6.", "Vườn, chợ Thanh Hà"),
              ("Chả rươi Tứ Kỳ", "mon_chinh", "Chả làm từ rươi, trứng, thịt; rươi có theo mùa khoảng tháng 9, 10 âm lịch.", "Quán ở TP Hải Dương, Tứ Kỳ")],
         o=[("TP Hải Dương", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, gần ga tàu."),
            ("Chí Linh", "Khách sạn, khu nghỉ", "Khách hành hương", 1, "Gần Côn Sơn – Kiếp Bạc.")],
         kn=["Đi trong ngày từ Hà Nội: sáng Côn Sơn (leo lên Bàn Cờ Tiên), trưa ăn ở Chí Linh, chiều đền Kiếp Bạc; trên đường về ghé Văn miếu "
             "Mao Điền, mua bánh đậu xanh."]),

    dict(ma="hung_yen", ten="Hưng Yên", qg="Việt Nam", vung="Miền Bắc", tags="van_hoa,lich_su",
         mota="Tỉnh đồng bằng ven sông Hồng với khu di tích Phố Hiến, thương cảng sầm uất thế kỷ 16, 17 ('Thứ nhất Kinh Kỳ, thứ nhì Phố Hiến'), "
              "cụm đền thờ Chử Đồng Tử và làng hoa Xuân Quan; nổi tiếng nhãn lồng. Từ 1/7/2025 tỉnh Thái Bình sáp nhập vào tỉnh Hưng Yên "
              "(Thái Bình có điểm đến riêng).",
         khihau="Khí hậu đồng bằng Bắc Bộ: mùa hè nóng ẩm, mùa đông lạnh, mùa xuân có mưa phùn.",
         ngay=(1, 1), cp=1,
         dichuyen="TP Hưng Yên (Phố Hiến) cách Hà Nội khoảng 60 km; đền Đa Hòa, Dạ Trạch ở Khoái Châu và làng hoa Xuân Quan ở Văn Giang gần Hà Nội "
                  "hơn; đi trong ngày bằng ô tô, xe máy.",
         luuy=None,
         nen=[2, 3, 7, 8, 10, 11], tranh=[],
         ghichu={(7, 8): "Mùa nhãn lồng", (2, 3): "Mùa lễ hội đầu xuân (đền Đa Hòa, Dạ Trạch)", (12, 1): "Làng hoa Xuân Quan nhộn nhịp trước Tết"},
         alias=["hung yen", "pho hien", "khu di tich pho hien", "chua chuong", "den mau hung yen", "den da hoa", "den da trach", "chu dong tu",
                "lang hoa xuan quan", "xuan quan", "nhan long", "ecopark"],
         dd=[HY("Khu di tích Phố Hiến", "lich_su", "TP Hưng Yên",
                "Dấu tích thương cảng quốc tế thế kỷ 16, 17 với nhiều di tích: chùa Chuông có hàng tượng La Hán, đền Mẫu bên hồ Bán Nguyệt, "
                "Văn Miếu Xích Đằng và hội quán của thương nhân người Hoa.", "Giờ mở cửa: 07:00 - 18:00; Giá vé: miễn phí", 3, "sang", 1, 0),
             HY("Đền Đa Hòa (đền Dạ Trạch)", "tam_linh", "Khoái Châu (ven đê sông Hồng)",
                "Cụm đền thờ Chử Đồng Tử, một trong Tứ bất tử của tín ngưỡng dân gian, cùng công chúa Tiên Dung; đền Đa Hòa có nhiều chạm khắc "
                "gỗ tinh xảo.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 2, "bat_ky", 1, 1),
             HY("Làng hoa Xuân Quan (Phụng Công)", "check_in", "Văn Giang (giáp Hà Nội, gần Ecopark)",
                "Vùng trồng hoa chậu, cây cảnh, bonsai lớn ở phía Bắc, cung cấp hoa, cây cảnh cho Hà Nội.", MIEN_PHI, 1.5, "bat_ky", 2, 1,
                "Dịp trước Tết Nguyên đán nhiều hoa nhất.")],
         mon=[("Nhãn lồng Hưng Yên", "dac_san_mang_ve", "Nhãn cùi dày, ngọt, mùa khoảng tháng 7, 8.", "Vườn, chợ TP Hưng Yên"),
              ("Chè sen long nhãn", "an_vat", "Chè nấu từ hạt sen và long nhãn.", "Quán chè TP Hưng Yên"),
              ("Tương Bần", "dac_san_mang_ve", "Tương nếp lên men của làng Bần (Mỹ Hào), chấm rau, thịt.", "Cửa hàng đặc sản"),
              ("Gà Đông Tảo", "mon_chinh", "Giống gà chân to đặc sản của Khoái Châu.", "Nhà hàng địa phương")],
         o=[("TP Hưng Yên", "Khách sạn", "Mọi đối tượng", 1, "Gần Phố Hiến."),
            ("Văn Giang (Ecopark)", "Khách sạn, căn hộ", "Gia đình", 2, "Gần Hà Nội, khu đô thị sinh thái.")],
         kn=["Đi trong ngày từ Hà Nội: sáng làng hoa Xuân Quan, đền Đa Hòa – Dạ Trạch (Khoái Châu), chiều về Phố Hiến thăm chùa Chuông, đền Mẫu, "
             "ăn chè sen long nhãn."]),

    dict(ma="thai_binh", ten="Thái Bình", qg="Việt Nam", vung="Miền Bắc", tags="van_hoa,lich_su,bien",
         mota="Quê lúa đồng bằng sông Hồng với chùa Keo, kiệt tác kiến trúc gỗ thế kỷ 17, khu đền Trần và lăng mộ các vua Trần, biển Cồn Đen "
              "trong khu dự trữ sinh quyển châu thổ sông Hồng. Từ 1/7/2025 tỉnh Thái Bình sáp nhập vào tỉnh Hưng Yên.",
         khihau="Khí hậu đồng bằng ven biển Bắc Bộ: mùa hè nóng, có bão khoảng tháng 7 đến 9; mùa đông lạnh.",
         ngay=(1, 2), cp=1,
         dichuyen="Cách Hà Nội khoảng 110 km; chùa Keo cách TP Thái Bình khoảng 15 km, đền Trần (Hưng Hà) khoảng 30 km, biển Cồn Đen khoảng 38 km.",
         luuy="Biển ở đây là biển phù sa, nước không trong như biển miền Trung; hợp đi sinh thái rừng ngập mặn hơn tắm biển.",
         nen=[2, 3, 10, 11], tranh=[8],
         ghichu={(1, 2): "Lễ hội chùa Keo mùa xuân (mùng 4 tháng Giêng âm lịch)", (10, 11): "Lễ hội chùa Keo mùa thu (khoảng 13 đến 15 tháng 9 âm lịch)",
                 (5, 6, 7): "Mùa biển Cồn Đen", (8, 9): "Có thể có bão"},
         alias=["thai binh", "chua keo", "chua keo thai binh", "den tran thai binh", "lang mo vua tran", "con den", "bien con den"],
         dd=[HY("Chùa Keo (Thần Quang tự)", "tam_linh", "Vũ Thư (cách TP Thái Bình khoảng 15 km)",
                "Kiệt tác kiến trúc gỗ lim hoàn thành năm 1632, thờ Thiền sư Không Lộ; nổi bật gác chuông ba tầng mái cao khoảng 11 m dựng bằng "
                "hệ thống mộng gỗ.", "Giờ mở cửa: 07:00 - 18:00; Giá vé: miễn phí", 2, "sang", 1, 1),
             HY("Đền Trần Thái Bình (lăng mộ các vua Trần)", "lich_su", "Hưng Hà (ven sông Luộc)",
                "Nơi phát tích của nhà Trần, có đền thờ (đền Vua, đền Thánh), khu lăng mộ một số vị vua đầu triều Trần và nhà trưng bày khảo cổ.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 2, "bat_ky", 1, 1),
             HY("Khu du lịch Cồn Đen", "thien_nhien", "Thái Thụy (cách TP Thái Bình khoảng 38 km)",
                "Cồn cát ven biển trong khu dự trữ sinh quyển châu thổ sông Hồng, có rừng ngập mặn với cầu tre đi bộ xuyên rừng gần 1 km "
                "và bãi biển cát nâu.", "Giá vé: vé vào cổng 60.000 VNĐ/người", 4, "bat_ky", 2, 1)],
         mon=[("Bánh cáy làng Nguyễn", "dac_san_mang_ve", "Bánh làm từ gạo nếp, mạch nha, gấc, vừng, ngọt, giòn.", "Cửa hàng đặc sản"),
              ("Canh cá Quỳnh Côi", "mon_chinh", "Bánh đa nấu với cá rô đồng, nước dùng đậm.", "Quán ở Quỳnh Phụ, TP Thái Bình")],
         o=[("TP Thái Bình", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, tiện đi chùa Keo, đền Trần."),
            ("Thái Thụy (gần Cồn Đen)", "Nhà nghỉ, homestay", "Nhóm bạn", 1, "Gần biển, rừng ngập mặn.")],
         kn=["Đi 1 ngày: sáng chùa Keo, trưa ăn ở TP Thái Bình (canh cá, bánh cáy), chiều đền Trần và lăng mộ các vua Trần ở Hưng Hà."]),

    dict(ma="nam_dinh", ten="Nam Định", qg="Việt Nam", vung="Miền Bắc", tags="van_hoa,lich_su,thien_nhien",
         mota="Thành Nam, quê hương nhà Trần, với khu di tích đền Trần – chùa Phổ Minh, trung tâm thờ Mẫu Phủ Dầy, nhà thờ Phú Nhai kiến trúc Gothic "
              "và vườn quốc gia Xuân Thủy ở cửa sông Hồng. Từ 1/7/2025 tỉnh Nam Định sáp nhập vào tỉnh Ninh Bình (Tràng An, Tam Cốc có điểm đến "
              "Ninh Bình).",
         khihau="Khí hậu đồng bằng ven biển: mùa hè nóng, có bão khoảng tháng 7 đến 9; mùa đông lạnh.",
         ngay=(1, 2), cp=1,
         dichuyen="Cách Hà Nội khoảng 90 km; ga Nam Định trên tuyến đường sắt Bắc – Nam. Phủ Dầy cách trung tâm khoảng 15 km, nhà thờ Phú Nhai "
                  "khoảng 25 km, vườn quốc gia Xuân Thủy khoảng 50 km.",
         luuy="Lễ khai ấn đền Trần (đêm 14 tháng Giêng âm lịch) rất đông, cần giữ an toàn, tư trang.",
         nen=[2, 3, 4, 10, 11, 12], tranh=[],
         ghichu={(2,): "Lễ khai ấn đền Trần đầu xuân", (4,): "Lễ hội Phủ Dầy (tháng 3 âm lịch)",
                 (11, 12, 1, 2, 3): "Chim di cư trú đông ở vườn quốc gia Xuân Thủy", (8, 9): "Có thể có bão"},
         alias=["nam dinh", "thanh nam", "den tran", "den tran nam dinh", "chua pho minh", "thap pho minh", "khai an den tran", "phu day",
                "phu tien huong", "nha tho phu nhai", "phu nhai", "vuon quoc gia xuan thuy", "cot co nam dinh", "chua keo hanh thien",
                "keo hanh thien"],
         dd=[NB("Đền Trần (chùa Phổ Minh, tháp Phổ Minh)", "lich_su", "Phía bắc TP Nam Định (khoảng 3 km)",
                "Quần thể di tích quê hương nhà Trần trên đất Thiên Trường xưa: đền Thiên Trường thờ 14 vị vua Trần, đền Cố Trạch thờ Hưng Đạo "
                "Đại Vương, đền Trùng Hoa; chùa Phổ Minh có tháp Phổ Minh 14 tầng dựng năm 1305.",
                "Giờ mở cửa: 06:30 - 18:00; Giá vé: miễn phí", 2, "sang", 1, 0,
                "Lễ khai ấn đầu xuân (đêm 14 tháng Giêng âm lịch) rất đông."),
             NB("Phủ Dầy (phủ Tiên Hương, phủ Vân Cát)", "tam_linh", "Vụ Bản (cách TP Nam Định khoảng 15 km)",
                "Trung tâm thờ Mẫu Tam phủ lớn của cả nước, gắn với Thánh Mẫu Liễu Hạnh; gồm phủ Tiên Hương, phủ Vân Cát, lăng Mẫu và nhiều đền "
                "phủ quanh núi Tiên Hương; lễ hội Phủ Dầy tháng 3 âm lịch có hầu đồng, rước.",
                "Giờ mở cửa: 07:00 - 18:30; Giá vé: miễn phí", 2, "bat_ky", 1, 1),
             NB("Nhà thờ Phú Nhai", "van_hoa", "Xuân Trường (cách TP Nam Định khoảng 25 km)",
                "Một trong bốn tiểu vương cung thánh đường ở Việt Nam, kiến trúc Gothic, dài khoảng 80 m với hai tháp chuông cao.",
                "Giờ mở cửa: 06:00 - 18:30; Giá vé: miễn phí", 1, "bat_ky", 2, 1),
             NB("Vườn quốc gia Xuân Thủy", "thien_nhien", "Giao Thủy (cửa Ba Lạt, cách TP Nam Định khoảng 50 km)",
                "Khu Ramsar đầu tiên của Việt Nam (1989), bãi bồi cửa sông Hồng với rừng ngập mặn; nơi trú đông của nhiều loài chim di cư "
                "(khoảng tháng 10 đến tháng 4), có loài quý hiếm như cò thìa mặt đen.",
                "Giá vé: vé tham quan 50.000 VNĐ/người, chưa gồm thuê tàu", 5, "sang", 2, 1),
             NB("Chùa Keo Hành Thiện", "tam_linh", "Xuân Trường (bên sông Ninh Cơ)",
                "Chùa cổ do Thiền sư Không Lộ dựng từ thời Lý, kiến trúc gỗ lim nhiều tòa, có gác chuông gỗ ba tầng mái.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1, "bat_ky", 3, 1),
             NB("Cột cờ Nam Định", "lich_su", "Trung tâm TP Nam Định",
                "Cột cờ cổ thời Nguyễn bằng gạch; gần đó là các phố cổ Thành Nam như Hàng Tiện, Hàng Đồng, Bến Ngự quanh hồ Vị Xuyên.",
                "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí", 1, "chieu", 3, 0)],
         mon=[("Phở bò Nam Định", "mon_chinh", "Phở bò nước dùng đậm; Nam Định (làng Vân Cù, Giao Cù) được xem là một cái nôi của phở.",
               "Quán phở TP Nam Định"),
              ("Nem nắm Giao Thủy", "an_vat", "Nem thịt lợn trộn thính, gói lá chuối, ăn với lá sung.", "Cửa hàng đặc sản"),
              ("Bánh nhãn Hải Hậu", "dac_san_mang_ve", "Bánh nhỏ tròn như quả nhãn, giòn, ngọt nhẹ.", "Cửa hàng đặc sản"),
              ("Kẹo Sìu Châu", "dac_san_mang_ve", "Kẹo lạc, vừng truyền thống của TP Nam Định.", "Cửa hàng đặc sản")],
         o=[("TP Nam Định", "Khách sạn", "Mọi đối tượng", 1, "Gần đền Trần, phố cổ, ga tàu."),
            ("Giao Thủy (gần vườn quốc gia Xuân Thủy)", "Nhà nghỉ, homestay", "Nhóm bạn", 1, "Tiện xem chim sáng sớm.")],
         kn=["Đi 1 ngày: sáng đền Trần – chùa Phổ Minh, trưa ăn phở Nam Định, chiều Phủ Dầy; ngày 2 (nếu có): nhà thờ Phú Nhai rồi vườn quốc gia "
             "Xuân Thủy ngắm chim mùa đông."]),

    dict(ma="ha_nam", ten="Hà Nam", qg="Việt Nam", vung="Miền Bắc", tags="van_hoa,lich_su",
         mota="Tỉnh nhỏ cửa ngõ phía nam Hà Nội với chùa Long Đọi Sơn thời Lý, đền Trần Thương, nhà thờ Sở Kiện (Kẻ Sở) và làng Vũ Đại, quê nhà văn "
              "Nam Cao. Khu du lịch tâm linh Tam Chúc (Kim Bảng) thuộc Hà Nam cũ có trong dữ liệu ở điểm đến Ninh Bình. Từ 1/7/2025 tỉnh Hà Nam "
              "sáp nhập vào tỉnh Ninh Bình.",
         khihau="Khí hậu đồng bằng Bắc Bộ: mùa hè nóng ẩm, mùa đông lạnh.",
         ngay=(1, 1), cp=1,
         dichuyen="Phủ Lý cách Hà Nội khoảng 60 km theo cao tốc Pháp Vân – Cầu Giẽ – Ninh Bình; chùa Tam Chúc cách Phủ Lý khoảng 12 km; "
                  "có thể ghép với chuyến đi Ninh Bình.",
         luuy="Lễ phát lương đền Trần Thương (đêm 14 tháng Giêng âm lịch) rất đông.",
         nen=[2, 3, 10, 11], tranh=[],
         ghichu={(2, 3): "Mùa lễ hội đầu xuân (chùa Tam Chúc, đền Trần Thương, hội chùa Đọi)", (6, 7, 8): "Nóng, mưa rào", (12, 1): "Lạnh"},
         alias=["ha nam", "phu ly", "chua long doi son", "long doi son", "doi son", "den tran thuong", "tran thuong", "nha tho so kien",
                "so kien", "nha tho ke so", "lang vu dai", "vu dai", "lang dai hoang"],
         dd=[NB("Chùa Long Đọi Sơn (chùa Đọi)", "tam_linh", "Duy Tiên (trên núi Đọi)",
                "Chùa cổ thời Lý trên núi Đọi; còn bia Sùng Thiện Diên Linh (bảo vật quốc gia, dựng năm 1121), tượng Kim Cương bằng đá và các bệ đá "
                "chạm rồng thời Lý.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1.5, "sang", 1, 0),
             NB("Đền Trần Thương", "lich_su", "Lý Nhân (ven đê sông Hồng)",
                "Đền thờ Hưng Đạo Đại Vương Trần Quốc Tuấn trên nơi từng là kho lương thời kháng chiến chống quân Nguyên; lễ phát lương đêm 14 tháng "
                "Giêng âm lịch.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1, "bat_ky", 1, 0),
             NB("Nhà thờ Sở Kiện (Kẻ Sở)", "van_hoa", "Thanh Liêm (cách Phủ Lý khoảng 6 km)",
                "Vương cung thánh đường kiến trúc Gothic xây cuối thế kỷ 19, từng là trung tâm của địa phận Tây Đàng Ngoài.",
                "Giờ mở cửa: 06:00 - 18:30; Giá vé: miễn phí", 1, "bat_ky", 2, 0),
             T("Làng Vũ Đại (làng Đại Hoàng)", "van_hoa", "Lý Nhân",
               "Làng Đại Hoàng, nguyên mẫu làng Vũ Đại trong truyện 'Chí Phèo' của nhà văn Nam Cao (quê ở đây); nổi tiếng cá kho niêu đất.",
               1.5, "bat_ky", 3, 1)],
         mon=[("Cá kho làng Vũ Đại", "dac_san_mang_ve", "Cá trắm kho nhiều giờ trong niêu đất với gừng, riềng, ăn được cả xương.",
               "Làng Đại Hoàng, cửa hàng đặc sản"),
              ("Bánh cuốn chả Phủ Lý", "mon_chinh", "Bánh cuốn mỏng ăn với chả, nước chấm.", "Quán sáng Phủ Lý"),
              ("Chuối ngự Đại Hoàng", "dac_san_mang_ve", "Chuối quả nhỏ, thơm, xưa dùng để tiến vua.", "Chợ Lý Nhân")],
         o=[("TP Phủ Lý", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, tiện đi Tam Chúc, Đọi Sơn."),
            ("Khu Tam Chúc", "Khách sạn, khu nghỉ", "Khách hành hương", 2, "Gần quần thể chùa Tam Chúc.")],
         kn=["Đi trong ngày từ Hà Nội: sáng chùa Tam Chúc, trưa ăn ở Phủ Lý, chiều chùa Long Đọi Sơn hoặc nhà thờ Sở Kiện; mua cá kho làng Vũ Đại "
             "làm quà."]),

    dict(ma="yen_bai", ten="Yên Bái (Mù Cang Chải)", qg="Việt Nam", vung="Miền Bắc", tags="nui,thien_nhien,van_hoa",
         mota="Vùng núi Tây Bắc nổi tiếng ruộng bậc thang Mù Cang Chải, đèo Khau Phạ, thung lũng Tú Lệ, hồ Thác Bà và đỉnh Tà Chì Nhù. "
              "Từ 1/7/2025 tỉnh Yên Bái sáp nhập vào tỉnh Lào Cai (Sa Pa có điểm đến riêng).",
         khihau="Vùng cao mát; mùa nước đổ khoảng tháng 5, 6, lúa chín khoảng giữa tháng 9 đến đầu tháng 10; mùa đông lạnh, sương mù.",
         ngay=(2, 3), cp=1,
         dichuyen="Mù Cang Chải cách Hà Nội khoảng 280 km (6 đến 8 giờ xe) theo cao tốc Nội Bài – Lào Cai rồi quốc lộ 32 qua Nghĩa Lộ, Tú Lệ; "
                  "có xe khách giường nằm. Hồ Thác Bà cách TP Yên Bái khoảng 35 km.",
         luuy="Đèo Khau Phạ dốc, có sương mù, mùa mưa dễ sạt lở; không đi xe máy khi mưa to. Mùa lúa chín cuối tuần rất đông, nên đặt phòng trước.",
         nen=[5, 6, 9, 10], tranh=[],
         ghichu={(5, 6): "Mùa nước đổ, ruộng bậc thang như gương", (9, 10): "Lúa chín vàng; hoa chi pâu nở trên Tà Chì Nhù",
                 (7, 8): "Ruộng xanh, mưa nhiều", (12, 1, 2): "Lạnh, sương mù"},
         alias=["yen bai", "mu cang chai", "ruong bac thang mu cang chai", "doi mam xoi", "la pan tan", "khau pha", "deo khau pha", "tu le",
                "thung lung tu le", "lim mong", "ho thac ba", "thac ba", "luc yen", "cho da quy luc yen", "ta chi nhu", "tram tau", "nghia lo",
                "muong lo", "den dong cuong"],
         dd=[LCA("Ruộng bậc thang Mù Cang Chải (đồi Mâm Xôi)", "thien_nhien", "Mù Cang Chải",
                 "Hàng nghìn ha ruộng bậc thang do người Mông khai khẩn trên sườn núi dốc, khu La Pán Tẩn, Chế Cu Nha, Dế Xu Phình là danh thắng "
                 "quốc gia đặc biệt; điểm ngắm nổi tiếng: đồi Mâm Xôi, đồi Móng Ngựa. Mùa nước đổ khoảng tháng 5, 6, lúa chín khoảng tháng 9, 10.",
                 "Giá vé: miễn phí, xe ôm lên các đồi tính riêng", 6, "ca_ngay", 1, 1),
             LCA("Đèo Khau Phạ (thung lũng Tú Lệ)", "check_in", "Quốc lộ 32, giữa Tú Lệ và Mù Cang Chải",
                 "Một trong 'tứ đại đỉnh đèo' miền Bắc, dài hơn 30 km, thường có mây mù; đỉnh đèo là điểm bay dù lượn nhìn xuống thung lũng "
                 "Lìm Mông và cánh đồng lúa nếp Tú Lệ.", "Giá vé: miễn phí, bay dù lượn đôi tính riêng", 3, "bat_ky", 1, 1),
             ("Bay dù lượn đôi đèo Khau Phạ", "giai_tri", "Đèo Khau Phạ – bản Lìm Mông",
              "Bay dù lượn đôi cùng phi công có kinh nghiệm từ đèo Khau Phạ xuống ruộng bậc thang thung lũng Lìm Mông; không cần kinh nghiệm, "
              "trẻ từ 3 tuổi có thể bay; mỗi chuyến khoảng 10 đến 25 phút tùy gió. Đẹp nhất mùa lúa: tháng 7, 8 ruộng xanh, giữa tháng 9 đến đầu "
              "tháng 10 lúa chín; ngoài mùa lúa buổi sáng có thể có biển mây. Chuyến bay tùy thời tiết, có thể dời giờ hoặc ngày. "
              "[Địa chỉ: Lìm Mông village, Khau Phạ; Giờ mở cửa: 07:00–18:00; Giá vé: From 2,190,000 dong; Điện thoại: +84 964 073 555; "
              f"Website: https://www.mebayluon.com {NHAN_EN('cập nhật 10/11/2026')}]",
              2, "sang", 2, 1, "Chỉ bay với đơn vị có phi công được huấn luyện và nghe theo hướng dẫn an toàn.", _en("Mu Cang Chai")),
             LCA("Hồ Thác Bà", "thien_nhien", "Yên Bình (cách TP Yên Bái khoảng 35 km)",
                 "Hồ nhân tạo hình thành năm 1971 khi xây thủy điện Thác Bà trên sông Chảy, hơn 1.300 đảo lớn nhỏ; đi thuyền thăm động Thủy Tiên, "
                 "đền Thác Bà và bản người Tày.",
                 "Giá vé: thuê thuyền tham quan lòng hồ 500.000 - 1.200.000 VNĐ/chuyến", 5, "ca_ngay", 2, 1),
             LCA("Đỉnh Tà Chì Nhù", "thien_nhien", "Trạm Tấu (cách Nghĩa Lộ khoảng 30 km)",
                 "Đỉnh núi cao 2.979 m, nổi tiếng biển mây và sườn núi phủ hoa chi pâu tím khoảng tháng 9, 10; dưới chân núi có suối khoáng nóng "
                 "Trạm Tấu.", "Giá vé: tắm khoáng nóng 50.000 - 120.000 VNĐ/người", 30, "ca_ngay", 3, 1,
                 "Leo núi thường 2 ngày 1 đêm, cần thuê người dẫn đường, porter địa phương và có sức khỏe tốt."),
             LCA("Chợ đá quý Lục Yên", "mua_sam", "Lục Yên",
                 "Phiên chợ đá quý ngoài trời họp buổi sáng, bày bán đá quý, đá bán quý thô và đã chế tác; gần đó có xưởng làm tranh đá quý.",
                 "Giờ mở cửa: 06:30 - 10:00 sáng hằng ngày; Giá vé: miễn phí", 2, "sang", 3, 1, "Nên đi cùng người am hiểu, cẩn thận hàng giả."),
             LCA("Đền Đông Cuông", "tam_linh", "Văn Yên (cách TP Yên Bái khoảng 50 km)",
                 "Đền cổ trong hệ thống thờ Mẫu Tam phủ, thờ Mẫu Thượng Ngàn; lễ hội đầu năm vào ngày Mão đầu tiên của tháng Giêng âm lịch.",
                 "Giờ mở cửa: 06:30 - 18:30; Giá vé: miễn phí", 1, "bat_ky", 3, 1)],
         mon=[("Xôi nếp Tú Lệ", "mon_chinh", "Xôi từ gạo nếp Tú Lệ dẻo, thơm, ăn với muối vừng hoặc thịt.", "Quán ở Tú Lệ"),
              ("Cốm Tú Lệ", "dac_san_mang_ve", "Cốm nếp non làm vào mùa lúa (khoảng tháng 9, 10).", "Quán, chợ Tú Lệ"),
              ("Thịt trâu gác bếp", "dac_san_mang_ve", "Thịt trâu tẩm gia vị, hun khói trên gác bếp.", "Cửa hàng đặc sản"),
              ("Táo mèo (sơn tra)", "dac_san_mang_ve", "Quả rừng dùng ngâm rượu, làm mứt, mùa khoảng tháng 8 đến 10.", "Chợ Mù Cang Chải")],
         o=[("Thị trấn Mù Cang Chải", "Nhà nghỉ, homestay", "Mọi đối tượng", 1, "Gần các điểm ngắm ruộng; mùa lúa chín nên đặt trước."),
            ("Tú Lệ", "Homestay, khu nghỉ có tắm khoáng", "Nhóm bạn", 1, "Thung lũng lúa nếp, có suối khoáng nóng."),
            ("TP Yên Bái", "Khách sạn", "Gia đình", 1, "Tiện đi hồ Thác Bà, đền Đông Cuông.")],
         kn=["Đi 3 ngày 2 đêm từ Hà Nội mùa lúa chín: ngày 1 đến Tú Lệ, tắm khoáng; ngày 2 qua đèo Khau Phạ (có thể bay dù lượn) đến Mù Cang Chải, "
             "ngắm đồi Mâm Xôi; ngày 3 ngắm bình minh trên ruộng rồi về."]),

    dict(ma="lai_chau", ten="Lai Châu", qg="Việt Nam", vung="Miền Bắc", tags="nui,thien_nhien,van_hoa",
         mota="Tỉnh vùng cao Tây Bắc giáp Trung Quốc, có động Pu Sam Cáp, bản du lịch cộng đồng Sin Suối Hồ, cao nguyên Dào San và phía Lai Châu "
              "của đèo Ô Quy Hồ với cầu kính Rồng Mây. Tỉnh giữ nguyên trong đợt sắp xếp tỉnh năm 2025.",
         khihau="Vùng cao mát quanh năm; mùa mưa khoảng tháng 5 đến 9, có thể sạt lở đường; mùa đông lạnh; mùa xuân (khoảng tháng 2 đến 4) "
                "hoa đào, hoa mận nở.",
         ngay=(2, 3), cp=1,
         dichuyen="TP Lai Châu cách Sa Pa khoảng 70 km qua đèo Ô Quy Hồ, cách Hà Nội khoảng 400 km; thường đi kết hợp với Sa Pa. Đi ô tô hoặc "
                  "xe máy thuê; đường núi quanh co.",
         luuy="Mùa mưa (khoảng tháng 6 đến 8) theo dõi thời tiết, tránh đi đường đèo khi mưa lớn. Leo núi Pu Ta Leng phải đi cùng người dẫn đường "
              "địa phương.",
         nen=[3, 4, 9, 10, 11], tranh=[7, 8],
         ghichu={(2, 3): "Hoa đào, hoa mận nở", (9, 10): "Lúa chín, trời trong", (7, 8): "Mưa lớn, dễ sạt lở",
                 (12, 1): "Lạnh, có thể có băng giá trên đèo"},
         alias=["lai chau", "pu sam cap", "dong pu sam cap", "sin suoi ho", "ban sin suoi ho", "dao san", "cao nguyen dao san", "si thau chai",
                "cau kinh rong may", "rong may", "pu ta leng", "putaleng"],
         dd=[LC("Động Pu Sam Cáp", "thien_nhien", "Gần TP Lai Châu (khoảng 6 km)",
                "Quần thể hang động đá vôi gồm ba động chính Thiên Môn, Thiên Đường, Thủy Tinh với nhiều nhũ đá, măng đá.",
                "Giờ mở cửa: 07:30 - 17:00; Giá vé: 60.000 VNĐ/người", 2, "bat_ky", 1, 1),
             LC("Bản Sin Suối Hồ", "van_hoa", "Phong Thổ (cách TP Lai Châu khoảng 30 km)",
                "Bản du lịch cộng đồng của người Mông ở độ cao khoảng 1.400 m dưới chân núi Pu Ta Leng: nhà gỗ truyền thống, vườn lan, thác Trái Tim "
                "và homestay.", "Giá vé: 20.000 VNĐ/người, phí vệ sinh bản", 4, "bat_ky", 1, 1),
             LC("Cầu kính Rồng Mây", "giai_tri", "Đèo Ô Quy Hồ, phía Lai Châu",
                "Thang máy lồng kính gắn vào vách núi đưa khách lên sàn cầu kính nhô ra khỏi vách đá ở độ cao hơn 2.000 m trên dãy Hoàng Liên Sơn, "
                "nhìn xuống vực sâu và đèo Ô Quy Hồ.",
                "Giờ mở cửa: 07:00 - 18:00; Giá vé: 400.000 VNĐ/người lớn, gồm thang máy lồng kính",
                2, "bat_ky", 2, 1),
             LC("Cao nguyên Dào San", "thien_nhien", "Phong Thổ (cách TP Lai Châu khoảng 60 km)",
                "Cao nguyên trên 1.500 m, mát lạnh quanh năm, có rừng thông tự nhiên; nơi sinh sống của người Mông, Dao đỏ, Hà Nhì.",
                MIEN_PHI, 4, "ca_ngay", 3, 1),
             LC("Bản Sì Thâu Chải", "van_hoa", "Tam Đường (nhìn xuống thung lũng Tam Đường)",
                "Bản người Dao đỏ trên sườn núi, lối đi lát đá, hoa đào, hoa mận; điểm cất cánh quen thuộc của các giải dù lượn.",
                "Giá vé: 20.000 VNĐ/người", 2, "bat_ky", 3, 1)],
         mon=[("Pa pỉnh tộp", "mon_chinh", "Cá suối gập đôi kẹp gia vị (mắc khén, sả, ớt) rồi nướng, món của người Thái.", "Quán ở TP Lai Châu"),
              ("Lợn cắp nách", "mon_chinh", "Lợn nhỏ thả rông của đồng bào vùng cao, nướng hoặc hấp.", "Quán ở TP Lai Châu"),
              ("Chè Tam Đường", "do_uong", "Chè trồng trên vùng đồi Tam Đường, có thể mua làm quà.", "Cửa hàng chè TP Lai Châu")],
         o=[("TP Lai Châu", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, gần động Pu Sam Cáp."),
            ("Sin Suối Hồ", "Homestay nhà gỗ", "Nhóm bạn", 1, "Bản người Mông, có người dẫn đường địa phương.")],
         kn=["Kết hợp từ Sa Pa: ngày 1 qua đèo Ô Quy Hồ, lên cầu kính Rồng Mây, chiều đến TP Lai Châu thăm động Pu Sam Cáp; ngày 2 lên bản "
             "Sin Suối Hồ, ngủ homestay; ngày 3 về Sa Pa."]),

    # ===== Bắc Trung Bộ =====
    dict(ma="thanh_hoa", ten="Thanh Hóa", qg="Việt Nam", vung="Miền Trung", tags="lich_su,bien,van_hoa,thien_nhien",
         mota="Tỉnh cửa ngõ Bắc Trung Bộ có Di sản văn hóa thế giới Thành nhà Hồ, khu di tích Lam Kinh của nhà Hậu Lê, đền Bà Triệu và nhiều bãi "
              "biển. Biển Sầm Sơn và khu bảo tồn Pù Luông có điểm đến riêng. Tỉnh giữ nguyên trong đợt sắp xếp tỉnh năm 2025.",
         khihau="Mùa hè nóng, có đợt gió Lào, có thể có bão khoảng tháng 8 đến 10; mùa đông lạnh, mưa phùn.",
         ngay=(2, 3), cp=1,
         dichuyen="Cách Hà Nội khoảng 150 km theo cao tốc; ga Thanh Hóa trên tuyến đường sắt Bắc – Nam; sân bay Thọ Xuân cách trung tâm khoảng 45 km. "
                  "Thành nhà Hồ, Lam Kinh cách trung tâm 45 đến 50 km nên thuê xe đi trong ngày.",
         luuy="Các di tích cách xa nhau; nên đi Thành nhà Hồ và Lam Kinh chung một ngày theo hướng tây.",
         nen=[4, 5, 6, 7, 8], tranh=[10],
         ghichu={(5, 6, 7, 8): "Mùa biển (Hải Tiến, Sầm Sơn)", (9, 10): "Có thể có bão", (12, 1, 2): "Lạnh, mưa phùn", (2, 3): "Mùa lễ hội đầu xuân"},
         alias=["thanh hoa", "xu thanh", "thanh nha ho", "thanh tay do", "lam kinh", "khu di tich lam kinh", "den ba trieu", "cau ham rong",
                "hai tien", "bien hai tien", "ben en", "vuon quoc gia ben en", "suoi ca than", "cam luong"],
         dd=[TH("Thành nhà Hồ", "lich_su", "Vĩnh Lộc (cách TP Thanh Hóa khoảng 45 km)",
                "Di sản văn hóa thế giới (UNESCO, 2011): kinh thành bằng đá do Hồ Quý Ly cho xây năm 1397, tường ghép bằng những khối đá lớn "
                "không dùng vữa, mỗi cạnh dài hơn 870 m, còn bốn cổng thành vòm đá; gần đó có đàn tế Nam Giao.",
                "Giờ mở cửa: 07:30 - 17:00; Giá vé: 40.000 VNĐ/người lớn", 2, "sang", 1, 1),
             TH("Khu di tích Lam Kinh", "lich_su", "Thọ Xuân (cách TP Thanh Hóa khoảng 50 km)",
                "Kinh đô thờ tự và khu lăng mộ các vua, hoàng hậu nhà Hậu Lê, dựng từ năm 1433 sau khi Lê Lợi mất; có chính điện phục dựng, bia "
                "Vĩnh Lăng (bảo vật quốc gia, văn bia do Nguyễn Trãi soạn) và các lăng vua.",
                "Giờ mở cửa: 07:30 - 17:30; Giá vé: 30.000 VNĐ/người", 2, "chieu", 1, 1),
             TH("Đền Bà Triệu", "lich_su", "Hậu Lộc (sát quốc lộ 1)",
                "Khu di tích quốc gia đặc biệt thờ nữ anh hùng Triệu Thị Trinh, người khởi nghĩa chống quân Đông Ngô năm 248; đền tựa vào núi Gai, "
                "lăng Bà Triệu trên núi Tùng gần đó.", "Giờ mở cửa: 07:00 - 18:00; Giá vé: miễn phí", 1, "bat_ky", 2, 1),
             TH("Cầu Hàm Rồng", "lich_su", "Phía bắc TP Thanh Hóa",
                "Cây cầu bắc qua sông Mã giữa núi Rồng và núi Ngọc, nơi quân dân Thanh Hóa chiến đấu chống máy bay Mỹ (1965 - 1972); cạnh đó có "
                "đồi C4 trận địa pháo và làng cổ Đông Sơn.", MIEN_PHI, 1, "chieu", 2, 0),
             TH("Bãi biển Hải Tiến", "bien", "Hoằng Hóa (cách TP Thanh Hóa khoảng 20 km)",
                "Bãi biển dài hơn 12 km còn khá hoang sơ, cát mịn, rặng phi lao, sóng êm; gần làng cá Lạch Trường.", MIEN_PHI, 3, "chieu", 2, 1),
             TH("Suối cá thần Cẩm Lương", "thien_nhien", "Cẩm Thủy (cách TP Thanh Hóa khoảng 80 km)",
                "Dòng suối ngắn chảy từ hang đá ra sông Mã, có hàng nghìn con cá dốc bơi dày đặc; người Mường gọi là 'cá thần' và không đánh bắt.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: 20.000 VNĐ/người lớn", 1.5, "bat_ky", 3, 1),
             TH("Vườn quốc gia Bến En", "thien_nhien", "Như Thanh (cách TP Thanh Hóa khoảng 36 km)",
                "Rừng nhiệt đới quanh hồ sông Mực với nhiều đảo nhỏ, có cây lim xanh cổ thụ; đi thuyền quanh các đảo, câu cá, cắm trại.",
                "Giờ mở cửa: 07:30 - 17:30; Giá vé: vào cổng 30.000 VNĐ, thuyền lòng hồ tính riêng",
                5, "ca_ngay", 3, 1)],
         mon=[("Nem chua Thanh Hóa", "dac_san_mang_ve", "Nem chua gói lá chuối, vị chua, cay nhẹ, món quà nổi tiếng nhất xứ Thanh.",
               "Cửa hàng đặc sản, gần ga Thanh Hóa"),
              ("Chả tôm", "an_vat", "Chả tôm cuốn bánh đa, nướng than hoa, ăn với dưa góp.", "Quán ở TP Thanh Hóa"),
              ("Bánh gai Tứ Trụ", "dac_san_mang_ve", "Bánh gói lá chuối khô, vỏ làm từ lá gai, nhân đậu xanh, dừa.", "Cửa hàng đặc sản"),
              ("Gỏi cá nhệch", "mon_chinh", "Gỏi cá nhệch ăn với nhiều loại lá, đặc sản vùng biển.", "Nhà hàng ở Sầm Sơn, Hải Tiến")],
         o=[("TP Thanh Hóa", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, tiện đi các di tích phía tây và ra ga."),
            ("Biển Hải Tiến", "Khu nghỉ, khách sạn ven biển", "Gia đình", 2, "Yên tĩnh hơn Sầm Sơn.")],
         kn=["Ngày 1: Thành nhà Hồ, Lam Kinh (đi xe theo hướng tây); ngày 2: đền Bà Triệu, cầu Hàm Rồng, chiều tắm biển Hải Tiến hoặc Sầm Sơn. "
             "Muốn đi bản làng, rừng thì thêm 1 đến 2 ngày ở Pù Luông."]),

    dict(ma="nghe_an", ten="Nghệ An", qg="Việt Nam", vung="Miền Trung", tags="lich_su,bien,thien_nhien",
         mota="Tỉnh lớn ở Bắc Trung Bộ, quê hương Chủ tịch Hồ Chí Minh với khu di tích Kim Liên (Làng Sen, Hoàng Trù) ở Nam Đàn; có biển Cửa Lò, "
              "vườn quốc gia Pù Mát ở miền Tây và thành phố Vinh. Tỉnh giữ nguyên trong đợt sắp xếp tỉnh năm 2025.",
         khihau="Nắng nóng khoảng tháng 5 đến 8, có những đợt gió Lào khô nóng; mưa bão khoảng tháng 9 đến 11; mùa đông lạnh, mưa phùn.",
         ngay=(2, 3), cp=1,
         dichuyen="Bay đến sân bay Vinh hoặc đi tàu hỏa, xe khách tuyến Bắc – Nam (ga Vinh). Kim Liên cách TP Vinh khoảng 15 km, Cửa Lò khoảng "
                  "16 km; vườn quốc gia Pù Mát ở Con Cuông, cách Vinh khoảng 120 km.",
         luuy="Dịp 19/5 (ngày sinh Chủ tịch Hồ Chí Minh) khu di tích Kim Liên rất đông. Mùa mưa bão (khoảng tháng 9 đến 11) hạn chế tắm biển, đi rừng.",
         nen=[4, 5, 6, 7, 8], tranh=[10, 11],
         ghichu={(5, 6, 7, 8): "Mùa tắm biển Cửa Lò, nắng nóng, có đợt gió Lào", (5,): "Lễ hội Làng Sen dịp 19/5 ở Kim Liên",
                 (9, 10, 11): "Mưa bão, có thể có lũ", (12, 1, 2): "Lạnh, mưa phùn"},
         alias=["nghe an", "xu nghe", "kim lien", "khu di tich kim lien", "que bac", "que bac ho", "lang sen nam dan", "hoang tru", "nam dan",
                "cua lo", "bien cua lo", "pu mat", "vuon quoc gia pu mat", "thanh chuong", "doi che thanh chuong", "den cuong", "truong bon",
                "tp vinh", "thanh pho vinh", "con cuong"],
         dd=[NA("Khu di tích Kim Liên (Làng Sen, quê Bác Hồ)", "lich_su", "Nam Đàn (cách TP Vinh khoảng 15 km)",
                "Khu di tích quốc gia đặc biệt gắn với thời niên thiếu của Chủ tịch Hồ Chí Minh: cụm Hoàng Trù (quê ngoại, nơi Bác sinh ra), "
                "cụm Làng Sen (quê nội), mộ bà Hoàng Thị Loan trên núi Động Tranh và nhà trưng bày hiện vật, tư liệu gốc.",
                "Giờ mở cửa: 07:00 - 17:00; Giá vé: miễn phí", 2.5, "sang", 1, 1,
                "Ăn mặc lịch sự; dịp 19/5 rất đông."),
             NA("Quảng trường Hồ Chí Minh", "lich_su", "Trung tâm TP Vinh",
                "Không gian công cộng rộng khoảng 11 ha ở trung tâm Vinh, giữa là tượng đài Chủ tịch Hồ Chí Minh, phía sau là núi Chung mô phỏng "
                "cảnh quê Làng Sen.", MIEN_PHI, 1, "chieu", 2, 0),
             NA("Bãi biển Cửa Lò", "bien", "Cửa Lò (cách TP Vinh khoảng 16 km)",
                "Bãi tắm dài hơn 10 km, cát mịn, thoải, nước không quá mặn; ngoài khơi có đảo Lan Châu và đảo Song Ngư chắn gió.", MIEN_PHI,
                3, "chieu", 1, 1, "Cuối tuần, dịp lễ mùa hè rất đông; nên đặt phòng trước."),
             NA("Vườn quốc gia Pù Mát", "thien_nhien", "Con Cuông (cách TP Vinh khoảng 120 km)",
                "Rừng đặc dụng hơn 94.000 ha, vùng lõi Khu dự trữ sinh quyển miền Tây Nghệ An, đa dạng sinh học cao của dãy Trường Sơn Bắc, nơi "
                "từng ghi nhận sao la; nổi bật có thác Kèm và tuyến đi thuyền trên sông Giăng qua bản người Đan Lai.",
                "Giờ mở cửa: 07:00 - 17:00", 7, "ca_ngay", 2, 1,
                "Đi rừng, suối nên đi cùng hướng dẫn viên của vườn; mùa mưa lũ không nên vào sâu."),
             NA("Đồi chè Thanh Chương", "thien_nhien", "Thanh Chương (cách TP Vinh khoảng 50 km)",
                "Những đồi chè thoai thoải nổi giữa lòng hồ như các ốc đảo; đi thuyền máy quanh đồi chè, chụp ảnh.",
                "Giá vé: miễn phí, thuyền máy quanh đồi 30.000 - 50.000 VNĐ", 3, "sang", 2, 1),
             NA("Đền Cuông", "lich_su", "Diễn Châu (sát quốc lộ 1)",
                "Đền cổ trên sườn núi Mộ Dạ thờ An Dương Vương, gắn với truyền thuyết nỏ thần và Mỵ Châu – Trọng Thủy.",
                "Giờ mở cửa: 07:00 - 18:00; Giá vé: miễn phí", 1, "bat_ky", 3, 1)],
         mon=[("Cháo lươn Vinh", "mon_chinh", "Cháo nấu với lươn đồng xào nghệ, ớt, rau thơm, ăn kèm bánh mì hoặc bánh đa; súp lươn cũng phổ biến.",
               "Quán ở TP Vinh"),
              ("Bánh mướt", "mon_chinh", "Bánh tráng hấp mỏng, mềm, ăn sáng với thịt, chả và nước mắm.", "Quán sáng ở Vinh, Nam Đàn"),
              ("Nhút Thanh Chương", "dac_san_mang_ve", "Món muối chua từ xơ mít, ăn kèm cơm hoặc xào, nấu canh.", "Chợ, cửa hàng đặc sản"),
              ("Cam Vinh", "dac_san_mang_ve", "Cam vỏ mỏng, mọng nước, mùa thu hoạch khoảng cuối năm.", "Chợ Vinh, vườn cam")],
         o=[("Trung tâm TP Vinh", "Khách sạn", "Mọi đối tượng", 2, "Tiện đi Kim Liên, Cửa Lò và ra ga, sân bay."),
            ("Cửa Lò", "Khách sạn, nhà nghỉ ven biển", "Gia đình", 2, "Sát biển; mùa hè nên đặt trước."),
            ("Con Cuông (gần Pù Mát)", "Homestay, nhà sàn", "Nhóm bạn", 1, "Gần vườn quốc gia, trải nghiệm bản làng.")],
         kn=["Đi 2 ngày: ngày 1 sáng thăm khu di tích Kim Liên (Làng Sen, Hoàng Trù), chiều tối dạo quảng trường Hồ Chí Minh ở Vinh; ngày 2 tắm biển "
             "Cửa Lò hoặc đi đồi chè Thanh Chương. Thêm 1 ngày nếu vào vườn quốc gia Pù Mát."]),

    dict(ma="ha_tinh", ten="Hà Tĩnh", qg="Việt Nam", vung="Miền Trung", tags="lich_su,bien,van_hoa",
         mota="Tỉnh ven biển Bắc Trung Bộ, quê hương Đại thi hào Nguyễn Du (Tiên Điền), có Ngã ba Đồng Lộc, chùa Hương Tích trên núi Hồng Lĩnh "
              "và các bãi biển Thiên Cầm, Xuân Thành. Tỉnh giữ nguyên trong đợt sắp xếp tỉnh năm 2025.",
         khihau="Nắng nóng khoảng tháng 5 đến 8, có gió Lào; mưa bão khoảng tháng 9 đến 11; mùa đông lạnh, mưa phùn.",
         ngay=(1, 2), cp=1,
         dichuyen="Chưa có sân bay; thường bay đến Vinh (cách TP Hà Tĩnh khoảng 50 km) rồi đi đường bộ, hoặc đi xe khách, tàu hỏa tuyến Bắc – Nam. "
                  "Khu lưu niệm Nguyễn Du ở Nghi Xuân, ngay bên kia sông Lam nhìn sang Vinh.",
         luuy="Ngã ba Đồng Lộc là khu tưởng niệm, nên ăn mặc lịch sự. Lên chùa Hương Tích phải leo dốc nếu không đi cáp treo.",
         nen=[4, 5, 6, 7, 8], tranh=[10, 11],
         ghichu={(5, 6, 7, 8): "Mùa tắm biển Thiên Cầm, Xuân Thành; nắng nóng", (2, 3): "Đầu năm âm lịch nhiều người hành hương chùa Hương Tích",
                 (9, 10, 11): "Mưa bão, lũ", (12, 1, 2): "Lạnh, mưa phùn"},
         alias=["ha tinh", "tien dien", "khu luu niem nguyen du", "nga ba dong loc", "dong loc", "chua huong tich", "huong tich", "thien cam",
                "bien thien cam", "ho ke go", "deo ngang", "bien xuan thanh"],
         dd=[HT("Khu di tích Ngã ba Đồng Lộc", "lich_su", "Can Lộc",
                "Di tích quốc gia đặc biệt, trọng điểm giao thông trên tuyến chi viện miền Nam thời chống Mỹ: đài tưởng niệm, tháp chuông, nhà "
                "trưng bày, hố bom và khu mộ 10 nữ thanh niên xung phong Tiểu đội 4 hy sinh ngày 24/7/1968.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: 10.000 VNĐ/người", 1.5, "sang", 1, 1),
             HT("Khu lưu niệm Nguyễn Du (Tiên Điền)", "van_hoa", "Nghi Xuân (cách TP Hà Tĩnh khoảng 45 km)",
                "Di tích quốc gia đặc biệt tưởng niệm Đại thi hào Nguyễn Du (1765 - 1820) ở quê Tiên Điền: nhà thờ, nhà trưng bày hiện vật với "
                "nhiều bản 'Truyện Kiều' bằng chữ Hán, chữ Nôm, chữ quốc ngữ qua các thời kỳ, khu mộ dòng họ Nguyễn Tiên Điền.",
                "Giờ mở cửa: 07:30 - 17:00; Giá vé: 20.000 VNĐ/người", 1.5, "sang", 1, 1),
             HT("Chùa Hương Tích", "tam_linh", "Núi Hồng Lĩnh (Can Lộc)",
                "Danh thắng chùa cổ từ thời Trần trên dãy Hồng Lĩnh, được gọi là 'Hoan Châu đệ nhất danh lam'; lên chùa bằng thuyền qua hồ, "
                "cáp treo hoặc leo bậc đá.",
                "Giờ mở cửa: 06:30 - 18:00; Giá vé: vào cổng 20.000 VNĐ, cáp treo 160.000 VNĐ/khứ hồi", 4, "sang", 2, 1),
             HT("Bãi biển Thiên Cầm", "bien", "Cẩm Xuyên (cách TP Hà Tĩnh khoảng 25 km)",
                "Bãi tắm hình cánh cung dài hơn 3 km dưới chân núi Thiên Cầm, nước trong, sóng êm; ngoài khơi có đảo Bộc, đảo Én.", MIEN_PHI,
                3, "chieu", 2, 1),
             HT("Bãi biển Xuân Thành", "bien", "Nghi Xuân",
                "Bãi biển thoải dài hơn 5 km với rặng phi lao; sông Mỹ Dương chảy song song bờ biển, ngăn cách bởi dải cồn cát trắng.", MIEN_PHI,
                3, "chieu", 3, 1),
             HT("Hồ Kẻ Gỗ", "thien_nhien", "Cẩm Xuyên (cách TP Hà Tĩnh khoảng 20 km)",
                "Hồ chứa nước lớn nhất tỉnh, bao quanh là rừng của Khu bảo tồn thiên nhiên Kẻ Gỗ; thuê thuyền dạo hồ.",
                "Giờ mở cửa: 07:00 - 18:00; Giá vé: miễn phí, thuê thuyền máy dạo hồ tính riêng", 2.5, "bat_ky", 3, 1),
             HT("Đèo Ngang", "check_in", "Kỳ Anh (giáp Quảng Bình)",
                "Đèo vượt dãy Hoành Sơn ra sát biển, gắn với bài thơ 'Qua Đèo Ngang' của Bà Huyện Thanh Quan; trên đỉnh còn cổng Hoành Sơn Quan "
                "xây năm 1833 thời Minh Mạng.", MIEN_PHI, 1, "bat_ky", 3, 1)],
         mon=[("Kẹo cu đơ", "dac_san_mang_ve", "Kẹo mạch nha, lạc, gừng kẹp giữa hai lớp bánh đa, đặc sản nổi tiếng của Hà Tĩnh.",
               "Cửa hàng đặc sản TP Hà Tĩnh"),
              ("Ram bánh mướt", "mon_chinh", "Ram (chả giò) nhỏ chiên giòn cuốn trong bánh mướt mềm, chấm nước mắm tỏi ớt.", "Quán ăn TP Hà Tĩnh"),
              ("Bưởi Phúc Trạch", "dac_san_mang_ve", "Bưởi ngọt, mọng, vào mùa khoảng tháng 8 đến 10.", "Chợ, cửa hàng đặc sản")],
         o=[("TP Hà Tĩnh", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, tiện đi các điểm trong tỉnh."),
            ("Biển Thiên Cầm, Xuân Thành", "Khách sạn, khu nghỉ ven biển", "Gia đình", 2, "Sát biển, yên tĩnh.")],
         kn=["Từ Vinh có thể đi trong ngày: sáng khu lưu niệm Nguyễn Du (Tiên Điền), trưa Ngã ba Đồng Lộc, chiều lên chùa Hương Tích; mùa hè thêm "
             "một ngày tắm biển Thiên Cầm."]),

    dict(ma="quang_tri", ten="Quảng Trị", qg="Việt Nam", vung="Miền Trung", tags="lich_su,bien",
         mota="Vùng đất gắn với lịch sử chiến tranh: giới tuyến vĩ tuyến 17 (cầu Hiền Lương – sông Bến Hải), địa đạo Vịnh Mốc, Thành cổ Quảng Trị, "
              "Khe Sanh và đường 9; có biển Cửa Tùng, Cửa Việt và thánh địa La Vang. Từ 1/7/2025 tỉnh Quảng Bình sáp nhập vào tỉnh Quảng Trị "
              "(Phong Nha - Kẻ Bàng, Đồng Hới có điểm đến riêng).",
         khihau="Khắc nghiệt: nắng nóng, gió Lào khoảng tháng 5 đến 8; mùa mưa lũ khoảng tháng 9 đến 12, mưa nhiều nhất tháng 10, 11; mùa đông lạnh, ẩm.",
         ngay=(2, 3), cp=1,
         dichuyen="Ga Đông Hà trên tuyến đường sắt Bắc – Nam; bay đến Đồng Hới hoặc Huế (Phú Bài) rồi đi đường bộ khoảng 1,5 đến 2 giờ. Nhiều nơi bán "
                  "tour di tích trong ngày từ Huế, Đông Hà. Khe Sanh cách Đông Hà khoảng 65 km theo quốc lộ 9.",
         luuy="Vẫn còn bom mìn sót lại ở vùng nông thôn, đồi núi: chỉ đi trên đường, lối mòn đã có người đi, không nhặt vật lạ. Các di tích là nơi "
              "tưởng niệm, nên ăn mặc, cư xử trang nghiêm.",
         nen=[3, 4, 5, 6, 7, 8], tranh=[10, 11],
         ghichu={(3, 4): "Dễ chịu, hợp đi các di tích", (5, 6, 7, 8): "Nắng nóng, gió Lào; hợp tắm biển Cửa Tùng, Cửa Việt",
                 (7,): "Dịp 27/7 nhiều đoàn về viếng nghĩa trang, Thành cổ", (9, 10, 11, 12): "Mùa mưa lũ, bão"},
         alias=["quang tri", "dong ha", "thanh co quang tri", "hien luong", "cau hien luong", "ben hai", "song ben hai", "vi tuyen 17", "vinh moc",
                "dia dao vinh moc", "khe sanh", "san bay ta con", "lao bao", "la vang", "thanh dia la vang", "cua tung", "bien cua tung", "cua viet", "bien cua viet",
                "nghia trang truong son", "thach han", "song thach han"],
         dd=[QT("Di tích Hiền Lương – Bến Hải (cầu Hiền Lương, vĩ tuyến 17)", "lich_su", "Vĩnh Linh – Gio Linh (cách Đông Hà khoảng 20 km)",
                "Di tích quốc gia đặc biệt ghi dấu hơn 20 năm đất nước chia cắt (1954 - 1975): cầu Hiền Lương sơn hai màu bắc qua sông Bến Hải, "
                "cột cờ Hiền Lương, cụm tượng đài 'Khát vọng thống nhất' và nhà trưng bày.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: 50.000 VNĐ/người", 1.5, "sang", 1, 1),
             QT("Địa đạo Vịnh Mốc", "lich_su", "Vĩnh Linh (ven biển, phía bắc cầu Hiền Lương)",
                "Làng hầm dưới lòng đất dài gần 2 km, 3 tầng sâu từ 12 đến 23 m, nhiều cửa thông ra rừng và biển; bên trong có giếng nước, phòng "
                "ở từng gia đình, nhà hộ sinh nơi 17 em bé chào đời.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: 50.000 VNĐ/người", 2, "sang", 1, 1,
                "Lối đi hẹp, thấp; người sợ không gian kín nên cân nhắc."),
             QT("Thành cổ Quảng Trị", "lich_su", "Thị xã Quảng Trị cũ (cách Đông Hà khoảng 12 km)",
                "Thành cổ thời Nguyễn bên sông Thạch Hãn, nơi diễn ra cuộc chiến đấu 81 ngày đêm năm 1972; nay là công viên tưởng niệm với đài "
                "tưởng niệm trung tâm, bảo tàng; buổi tối có thả hoa đăng trên sông Thạch Hãn.", MIEN_PHI, 1.5, "chieu", 1, 1),
             QT("Nghĩa trang Trường Sơn", "lich_su", "Gio Linh (tây bắc Đông Hà)",
                "Nghĩa trang liệt sĩ quốc gia Trường Sơn trên đồi Bến Tắt, nơi yên nghỉ của hơn 10.000 liệt sĩ hy sinh trên tuyến đường Trường Sơn; "
                "gần Đông Hà còn có nghĩa trang liệt sĩ quốc gia Đường 9.", "Giờ mở cửa: 06:30 - 18:30; Giá vé: miễn phí", 1.5, "sang", 2, 1),
             QT("Bãi biển Cửa Tùng", "bien", "Vĩnh Linh (gần cầu Hiền Lương)",
                "Bãi cát hình trăng khuyết giữa hai mũi đá bazan, thời Pháp được gọi là 'nữ hoàng của các bãi tắm'; gần địa đạo Vịnh Mốc. "
                "Phía nam có bãi biển Cửa Việt cát dài.", MIEN_PHI, 3, "chieu", 2, 1),
             QT("Sân bay Tà Cơn (Khe Sanh)", "lich_su", "Hướng Hóa (cách Đông Hà khoảng 65 km)",
                "Di tích căn cứ quân sự Mỹ trong trận Khe Sanh năm 1968, trưng bày máy bay, xe tăng; cùng tuyến quốc lộ 9 có nhà đày Lao Bảo "
                "(xây năm 1908) gần cửa khẩu Lao Bảo.", "Giờ mở cửa: 07:30 - 17:00; Giá vé: 40.000 VNĐ/người", 3, "bat_ky", 3, 1),
             QT("Thánh địa La Vang", "tam_linh", "Hải Lăng (cách thị xã Quảng Trị cũ khoảng 6 km)",
                "Trung tâm hành hương Công giáo lớn ở Việt Nam, gắn với sự kiện Đức Mẹ hiện ra năm 1798; còn tháp chuông nhà thờ cũ đổ nát sau "
                "chiến tranh năm 1972, quảng trường và vương cung thánh đường mới.", MIEN_PHI, 1, "bat_ky", 3, 1)],
         mon=[("Cháo bột cá lóc", "mon_chinh", "Bánh canh bột gạo nấu với cá lóc, nước dùng đậm, món ăn sáng phổ biến ở Quảng Trị.", "Quán sáng Đông Hà"),
              ("Bánh ướt cuốn thịt heo", "mon_chinh", "Bánh ướt mỏng cuốn thịt heo luộc, rau sống, chấm nước mắm.", "Quán ăn Đông Hà"),
              ("Hồ tiêu, cà phê Khe Sanh", "dac_san_mang_ve", "Hồ tiêu vùng đất đỏ bazan Gio Linh, Vĩnh Linh và cà phê trồng ở Khe Sanh.",
               "Chợ Đông Hà, cửa hàng đặc sản")],
         o=[("TP Đông Hà", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, tiện đi các di tích và ga tàu."),
            ("Biển Cửa Tùng, Cửa Việt", "Nhà nghỉ, khu nghỉ nhỏ", "Gia đình", 1, "Gần Hiền Lương, Vịnh Mốc; mùa hè đông khách.")],
         kn=["Ngày 1 đi phía bắc: cầu Hiền Lương – sông Bến Hải, địa đạo Vịnh Mốc, tắm biển Cửa Tùng; ngày 2: Thành cổ Quảng Trị, tối thả hoa đăng "
             "sông Thạch Hãn, ghé La Vang; thêm ngày 3 đi Khe Sanh, Lao Bảo theo quốc lộ 9."]),

    # ===== Nam Trung Bộ, Tây Nguyên =====
    dict(ma="quang_ngai", ten="Quảng Ngãi", qg="Việt Nam", vung="Miền Trung", tags="lich_su,bien,van_hoa",
         mota="Tỉnh duyên hải Nam Trung Bộ với khu chứng tích Sơn Mỹ, biển Mỹ Khê, di tích văn hóa Sa Huỳnh và núi Thiên Ấn bên sông Trà Khúc; "
              "cửa ngõ ra đảo Lý Sơn. Từ 1/7/2025 tỉnh Kon Tum sáp nhập vào tỉnh Quảng Ngãi (Lý Sơn, Kon Tum, Măng Đen có điểm đến riêng).",
         khihau="Mùa khô khoảng tháng 2 đến 8, nắng, biển đẹp; mùa mưa bão khoảng tháng 9 đến 12.",
         ngay=(1, 2), cp=1,
         dichuyen="Bay đến sân bay Chu Lai (cách TP Quảng Ngãi khoảng 35 km) hoặc đi tàu hỏa, xe khách tuyến Bắc – Nam; khu chứng tích Sơn Mỹ "
                  "cách trung tâm khoảng 13 km; tàu đi Lý Sơn xuất phát từ cảng Sa Kỳ.",
         luuy="Mùa mưa bão (khoảng tháng 9 đến 12) biển động, tàu ra Lý Sơn có thể tạm dừng.",
         nen=[3, 4, 5, 6, 7, 8], tranh=[10, 11],
         ghichu={(3, 4, 5, 6, 7, 8): "Nắng, biển êm", (9, 10, 11, 12): "Mưa bão", (3,): "Ngày tưởng niệm vụ thảm sát Sơn Mỹ (16/3)"},
         alias=["quang ngai", "son my", "my lai", "chung tich son my", "my khe quang ngai", "bien my khe quang ngai", "sa huynh", "bien sa huynh",
                "nui thien an", "song tra khuc", "tra khuc", "dung quat", "cang sa ky"],
         dd=[QN("Khu chứng tích Sơn Mỹ (Mỹ Lai)", "lich_su", "Tịnh Khê (cách TP Quảng Ngãi khoảng 13 km)",
                "Khu tưởng niệm vụ thảm sát Sơn Mỹ ngày 16/3/1968, 504 thường dân, phần lớn là phụ nữ, người già, trẻ em, bị sát hại; có tượng đài, "
                "nhà chứng tích trưng bày ảnh tư liệu và dấu tích nền nhà, hầm trú ẩn.",
                "Giờ mở cửa: 07:00 - 17:00; Giá vé: 20.000 VNĐ/người", 1.5, "sang", 1, 1),
             QN("Bãi biển Mỹ Khê Quảng Ngãi", "bien", "Tịnh Khê (gần khu chứng tích Sơn Mỹ)",
                "Bãi cát trắng dài hơn 7 km, thoải, phía sau là rừng dương, nước trong, ít sóng dữ.", MIEN_PHI, 3, "chieu", 2, 1,
                "Trùng tên với bãi biển Mỹ Khê ở Đà Nẵng."),
             QN("Sa Huỳnh (di tích văn hóa Sa Huỳnh, biển Sa Huỳnh)", "lich_su", "Đức Phổ (phía nam tỉnh, cách TP Quảng Ngãi khoảng 60 km)",
                "Nơi phát hiện văn hóa tiền sử Sa Huỳnh hơn 3.000 năm: nhà trưng bày mộ chum, khuyên tai hai đầu thú, vũ khí đồng; bãi biển cát "
                "vàng và đồng muối Sa Huỳnh.", "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí", 3, "bat_ky", 2, 1),
             QN("Núi Thiên Ấn", "thien_nhien", "Bờ bắc sông Trà Khúc (gần TP Quảng Ngãi)",
                "Ngọn núi đỉnh bằng như chiếc ấn bên sông Trà Khúc ('Thiên Ấn niêm hà'); trên đỉnh có chùa Thiên Ấn từ thế kỷ 17 và mộ cụ "
                "Huỳnh Thúc Kháng.", "Giờ mở cửa: 06:30 - 18:00; Giá vé: miễn phí", 1.5, "chieu", 2, 1)],
         mon=[("Cá bống sông Trà", "mon_chinh", "Cá bống nhỏ kho tiêu, đặc sản nổi tiếng của Quảng Ngãi.", "Quán cơm TP Quảng Ngãi"),
              ("Don", "mon_chinh", "Canh don (loài nhuyễn thể nhỏ như hến ở hạ lưu sông Trà), ăn với bánh tráng.", "Quán sáng ven sông Trà"),
              ("Mạch nha, kẹo gương", "dac_san_mang_ve", "Mạch nha Thi Phổ và kẹo gương làm từ mạch nha, đậu phộng.", "Cửa hàng đặc sản")],
         o=[("TP Quảng Ngãi", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, tiện đi Sơn Mỹ, Mỹ Khê."),
            ("Biển Mỹ Khê", "Khách sạn, nhà nghỉ ven biển", "Gia đình", 1, "Gần khu chứng tích Sơn Mỹ.")],
         kn=["Trên đường ra Lý Sơn có thể dành nửa ngày: sáng khu chứng tích Sơn Mỹ, chiều tắm biển Mỹ Khê, tối dạo bờ sông Trà; hôm sau đi tàu từ "
             "cảng Sa Kỳ ra đảo."]),

    dict(ma="gia_lai", ten="Gia Lai (Pleiku)", qg="Việt Nam", vung="Tây Nguyên", tags="thien_nhien,van_hoa,nui",
         mota="Cao nguyên đất đỏ bazan với thành phố Pleiku, Biển Hồ (hồ T'Nưng) trên miệng núi lửa cổ, núi lửa Chư Đăng Ya mùa hoa dã quỳ, đồi "
              "chè, rừng thông; văn hóa cồng chiêng của người Jrai, Bahnar. Từ 1/7/2025 tỉnh Bình Định sáp nhập vào tỉnh Gia Lai (Quy Nhơn có "
              "điểm đến riêng).",
         khihau="Mùa khô khoảng tháng 11 đến 4, trời nắng, đêm mát; mùa mưa khoảng tháng 5 đến 10. Hoa dã quỳ nở khoảng tháng 11.",
         ngay=(2, 2), cp=1,
         dichuyen="Bay đến sân bay Pleiku; từ Quy Nhơn khoảng 170 km theo quốc lộ 19, từ Buôn Ma Thuột khoảng 190 km theo quốc lộ 14. Biển Hồ cách "
                  "trung tâm Pleiku khoảng 7 km, Chư Đăng Ya khoảng 25 km.",
         luuy="Mùa khô buổi trưa nắng, sáng tối se lạnh; mang áo khoác. Đường lên núi lửa Chư Đăng Ya là đường đất, trơn khi mưa.",
         nen=[11, 12, 1, 2, 3], tranh=[8, 9],
         ghichu={(11,): "Hoa dã quỳ nở vàng, lễ hội hoa dã quỳ ở núi lửa Chư Đăng Ya", (12, 1, 2, 3): "Mùa khô, trời đẹp",
                 (6, 7, 8, 9, 10): "Mùa mưa"},
         alias=["gia lai", "pleiku", "plei ku", "bien ho pleiku", "bien ho gia lai", "ho t nung", "nui lua chu dang ya", "chu dang ya",
                "thuy dien ialy", "ialy", "doi che bau can", "bau can", "quang truong dai doan ket"],
         dd=[GL("Biển Hồ (hồ T'Nưng)", "thien_nhien", "Phía bắc Pleiku (khoảng 7 km)",
                "Hồ nước ngọt tự nhiên trên miệng núi lửa cổ, mặt nước gần 300 ha; lối vào đi qua rừng thông, bờ hồ có chỗ ngắm cảnh.",
                "Giờ mở cửa: 07:00 - 18:00; Giá vé: 10.000 VNĐ/người", 1.5, "sang", 1, 0),
             GL("Núi lửa Chư Đăng Ya", "thien_nhien", "Chư Păh (cách Pleiku khoảng 25 km)",
                "Núi lửa đã tắt hình lòng chảo, đất đỏ bazan; khoảng tháng 11 hoa dã quỳ nở vàng sườn núi, có lễ hội hoa dã quỳ.", MIEN_PHI,
                3, "sang", 1, 1),
             GL("Đồi chè Bàu Cạn", "thien_nhien", "Chư Prông (dọc quốc lộ 19)",
                "Vùng đồn điền chè lâu năm từ thời Pháp, lối vào có hàng thông kim cổ thụ, đồi chè xanh trải rộng.", MIEN_PHI, 1.5, "chieu", 2, 1),
             GL("Quảng trường Đại Đoàn Kết", "check_in", "Trung tâm Pleiku",
                "Quảng trường trung tâm Pleiku với tượng đài Bác Hồ với các dân tộc Tây Nguyên, phù điêu đá về phong tục cồng chiêng.", MIEN_PHI,
                0.5, "toi", 3, 0),
             GL("Thủy điện Ialy", "check_in", "Ia Ly (giáp Kon Tum)",
                "Nhà máy thủy điện ngầm công suất 720 MW trên sông Sê San; tham quan hầm ngầm, đập và lòng hồ.",
                "Giờ mở cửa: 07:30 - 16:30; Giá vé: 50.000 VNĐ/người", 2, "bat_ky", 3, 1)],
         mon=[("Phở khô Gia Lai (phở hai tô)", "mon_chinh", "Bánh phở sợi nhỏ trộn tỏi phi, nước tương, ăn kèm một bát nước dùng riêng.", "Quán phở ở Pleiku"),
              ("Bò một nắng", "dac_san_mang_ve", "Thịt bò tẩm ướp phơi một nắng, nướng chấm muối kiến vàng.", "Cửa hàng đặc sản Pleiku"),
              ("Cà phê Pleiku", "do_uong", "Cà phê trồng trên đất bazan; quán cà phê đông vui buổi sáng.", "Quán cà phê trung tâm Pleiku")],
         o=[("Trung tâm Pleiku", "Khách sạn", "Mọi đối tượng", 1, "Gần quảng trường, quán ăn."),
            ("Ven Biển Hồ, đồi chè", "Homestay", "Cặp đôi, nhóm bạn", 1, "Yên tĩnh, gần thiên nhiên.")],
         kn=["Đi 2 ngày: ngày 1 Biển Hồ, đồi chè, chiều quảng trường Đại Đoàn Kết, tối ăn phở khô; ngày 2 lên núi lửa Chư Đăng Ya (đẹp nhất mùa dã "
             "quỳ khoảng tháng 11)."]),

    dict(ma="dak_nong", ten="Đắk Nông (Gia Nghĩa)", qg="Việt Nam", vung="Tây Nguyên", tags="thien_nhien,nui",
         mota="Vùng cao nguyên nam Tây Nguyên thuộc Công viên địa chất toàn cầu UNESCO Đắk Nông, có cụm thác Đray Sáp – Gia Long trên sông Sêrêpôk, "
              "hồ Tà Đùng nhiều đảo và hệ thống hang động núi lửa Chư Blúk. Từ 1/7/2025 tỉnh Đắk Nông sáp nhập vào tỉnh Lâm Đồng.",
         khihau="Mùa khô khoảng tháng 11 đến 4; mùa mưa khoảng tháng 5 đến 10. Thác nhiều nước nhất cuối mùa mưa nhưng đường đi trơn.",
         ngay=(2, 2), cp=1,
         dichuyen="Gia Nghĩa cách TP Hồ Chí Minh khoảng 230 km theo quốc lộ 14; thác Đray Sáp gần Buôn Ma Thuột hơn (khoảng 25 km), có thể đi trong "
                  "ngày từ Buôn Ma Thuột; hồ Tà Đùng cách Gia Nghĩa khoảng 45 km.",
         luuy="Không tắm ở chân thác khi nước lớn; hang động núi lửa chỉ vào theo tour có hướng dẫn.",
         nen=[11, 12, 1, 2, 3], tranh=[8, 9],
         ghichu={(11, 12, 1, 2, 3): "Mùa khô, đường dễ đi", (10, 11): "Thác nhiều nước", (6, 7, 8, 9): "Mùa mưa, đường trơn"},
         alias=["dak nong", "dac nong", "gia nghia", "thac dray sap", "dray sap", "thac gia long", "ho ta dung", "ta dung", "chu bluk",
                "hang dong nui lua chu bluk", "cong vien dia chat dak nong", "krong no"],
         dd=[LD("Thác Đray Sáp (thác Gia Long)", "thien_nhien", "Krông Nô (giáp Đắk Lắk, cách Buôn Ma Thuột khoảng 25 km)",
                "Cụm thác trên sông Sêrêpôk thuộc Công viên địa chất toàn cầu UNESCO Đắk Nông; Đray Sáp nghĩa là 'thác khói' vì bụi nước bốc lên "
                "như khói; cách khoảng 7 km là thác Gia Long hoang sơ.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: 40.000 VNĐ/người lớn", 3, "sang", 1, 1),
             LD("Hồ Tà Đùng", "thien_nhien", "Đắk Glong (cách Gia Nghĩa khoảng 45 km)",
                "Lòng hồ thủy điện Đồng Nai 3 với hơn 40 đảo lớn nhỏ giữa núi rừng, được ví là 'vịnh Hạ Long của Tây Nguyên'; đi thuyền quanh đảo, "
                "cắm trại ngắm bình minh, mây.", "Giá vé: thuê thuyền tham quan lòng hồ 100.000 - 150.000 VNĐ/người", 5, "bat_ky", 1, 1),
             LD("Hang động núi lửa Chư Blúk", "thien_nhien", "Krông Nô",
                "Hệ thống hang động dung nham núi lửa được giới thiệu là dài nhất Đông Nam Á, gồm nhiều hang nối nhau, giữ cấu trúc dung nham và "
                "dấu tích người tiền sử; chỉ tham quan theo tour chuyên biệt.", None, 4, "ca_ngay", 2, 1,
                "Chỉ đi theo tour có hướng dẫn của đơn vị được phép.")],
         mon=[("Gà nướng, cơm lam", "mon_chinh", "Gà thả vườn nướng than ăn với cơm lam nấu trong ống tre.", "Quán ở Gia Nghĩa, Tà Đùng"),
              ("Cà phê, bơ, sầu riêng", "dac_san_mang_ve", "Nông sản vùng đất bazan; bơ, sầu riêng chín vào khoảng giữa năm.", "Chợ Gia Nghĩa")],
         o=[("TP Gia Nghĩa", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm tỉnh cũ, tiện đi Tà Đùng."),
            ("Hồ Tà Đùng", "Homestay, khu cắm trại", "Nhóm bạn", 1, "Ngủ lại ngắm bình minh trên hồ.")],
         kn=["Từ Buôn Ma Thuột đi trong ngày thác Đray Sáp – Gia Long; nếu ở lại Đắk Nông thì dành 1 ngày cho hồ Tà Đùng (đi thuyền, cắm trại, ngắm "
             "bình minh)."]),

    # ===== Nam Bộ =====
    dict(ma="binh_phuoc", ten="Bình Phước", qg="Việt Nam", vung="Miền Nam", tags="thien_nhien,nui,lich_su",
         mota="Tỉnh Đông Nam Bộ giáp Campuchia, thủ phủ hạt điều, có núi Bà Rá bên hồ Thác Mơ, vườn quốc gia Bù Gia Mập và di tích sóc Bom Bo của "
              "đồng bào S'tiêng. Từ 1/7/2025 tỉnh Bình Phước sáp nhập vào tỉnh Đồng Nai.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11, thường mưa rào buổi chiều.",
         ngay=(1, 2), cp=1,
         dichuyen="Đồng Xoài cách TP Hồ Chí Minh khoảng 110 km theo quốc lộ 13 hoặc 14; núi Bà Rá (Phước Long) cách Đồng Xoài khoảng 50 km; vườn "
                  "quốc gia Bù Gia Mập ở sát biên giới, nên thuê xe.",
         luuy="Vào rừng ở Bù Gia Mập đi cùng kiểm lâm, hướng dẫn viên; khu vực sát biên giới cần mang giấy tờ tùy thân.",
         nen=[12, 1, 2, 3, 4], tranh=[],
         ghichu={(12, 1, 2, 3, 4): "Mùa khô", (3, 4): "Mùa thu hoạch điều", (6, 7, 8, 9, 10): "Mùa mưa, đường rừng lầy"},
         alias=["binh phuoc", "dong xoai", "nui ba ra", "ho thac mo", "thac mo", "bu gia map", "vuon quoc gia bu gia map", "soc bom bo", "bom bo",
                "phuoc long", "hat dieu binh phuoc"],
         dd=[DN("Núi Bà Rá (hồ Thác Mơ)", "thien_nhien", "Phước Long (cách Đồng Xoài khoảng 50 km)",
                "Ngọn núi cao hơn 700 m bên hồ thủy điện Thác Mơ; cáp treo dài hơn 2 km lên đỉnh, nơi có đền thờ và bia tưởng niệm; dưới chân núi "
                "đi thuyền trên hồ.", "Giá vé: cáp treo khứ hồi 150.000 VNĐ/người", 4, "bat_ky", 1, 1),
             DN("Vườn quốc gia Bù Gia Mập", "thien_nhien", "Bù Gia Mập (giáp Campuchia)",
                "Rừng chuyển tiếp giữa Tây Nguyên và Đông Nam Bộ, hơn 25.000 ha, nhiều cây gỗ quý và loài linh trưởng nguy cấp như vượn đen má "
                "vàng, chà vá chân đen; có suối, thác Đắk Mai.",
                "Giờ mở cửa: 07:00 - 17:00; Giá vé: vé vào cổng 70.000 VNĐ/người lớn", 6, "ca_ngay", 2, 1),
             T("Sóc Bom Bo", "lich_su", "Bù Đăng",
               "Khu di tích căn cứ kháng chiến của đồng bào S'tiêng, gắn với bài hát 'Tiếng chày trên sóc Bom Bo'; có nhà dài, khu tái hiện cảnh "
               "giã gạo nuôi quân và sinh hoạt văn hóa S'tiêng.", 2, "bat_ky", 2, 1)],
         mon=[("Hạt điều rang muối", "dac_san_mang_ve", "Điều Bình Phước nổi tiếng cả nước, nhiều cơ sở rang, đóng gói.", "Cửa hàng đặc sản Đồng Xoài"),
              ("Ve sầu rang", "an_vat", "Món dân dã theo mùa (khoảng tháng 3, 4) ở vùng điều, cao su.", "Chợ, quán địa phương")],
         o=[("TP Đồng Xoài", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm tỉnh cũ."),
            ("Phước Long (gần núi Bà Rá)", "Khách sạn, nhà nghỉ", "Nhóm bạn", 1, "Gần cáp treo núi Bà Rá, hồ Thác Mơ.")],
         kn=["Đi 2 ngày từ TP Hồ Chí Minh: ngày 1 lên Phước Long, đi cáp treo núi Bà Rá, chiều đi thuyền hồ Thác Mơ; ngày 2 thăm sóc Bom Bo hoặc vườn "
             "quốc gia Bù Gia Mập rồi về."]),

    dict(ma="dong_nai", ten="Đồng Nai (Biên Hòa)", qg="Việt Nam", vung="Miền Nam", tags="lich_su,thien_nhien,van_hoa",
         mota="Tỉnh Đông Nam Bộ sát TP Hồ Chí Minh, có Văn miếu Trấn Biên (văn miếu đầu tiên ở xứ Đàng Trong), khu du lịch Bửu Long, hồ Trị An, thác "
              "Giang Điền, núi Chứa Chan và căn cứ Chiến khu Đ. Vườn quốc gia Cát Tiên có điểm đến riêng. Từ 1/7/2025 tỉnh Bình Phước sáp nhập vào "
              "tỉnh Đồng Nai.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11, mưa rào ngắn buổi chiều.",
         ngay=(1, 2), cp=2,
         dichuyen="Biên Hòa cách trung tâm TP Hồ Chí Minh khoảng 30 km (xe buýt, ô tô); hồ Trị An cách Biên Hòa khoảng 35 km, thác Giang Điền khoảng "
                  "25 km, núi Chứa Chan khoảng 80 km.",
         luuy="Cuối tuần các khu du lịch Bửu Long, Giang Điền đông khách từ TP Hồ Chí Minh.",
         nen=[12, 1, 2, 3, 4], tranh=[],
         ghichu={(12, 1, 2, 3, 4): "Mùa khô, hợp đi dã ngoại", (6, 7, 8, 9, 10): "Mùa mưa, mưa rào buổi chiều; thác nhiều nước"},
         alias=["dong nai", "bien hoa", "van mieu tran bien", "tran bien", "buu long", "khu du lich buu long", "ho tri an", "thac giang dien",
                "giang dien", "nui chua chan", "chua gia lao", "da ba chong", "chien khu d", "cu lao pho", "hang gon"],
         dd=[DN("Văn miếu Trấn Biên", "lich_su", "Biên Hòa (cách trung tâm khoảng 3 km)",
                "Văn miếu đầu tiên ở xứ Đàng Trong, chúa Nguyễn Phúc Chu cho xây năm 1715; bị phá năm 1861, phục dựng từ năm 1998; thờ Khổng Tử "
                "và các danh nhân văn hóa, lịch sử.", "Giờ mở cửa: 07:00 - 17:00; Giá vé: miễn phí",
                1.5, "sang", 1, 0),
             DN("Khu du lịch Bửu Long", "thien_nhien", "Biên Hòa (cách trung tâm khoảng 4 km)",
                "Khu danh thắng quanh hồ Long Ẩn và hồ Long Vân hình thành từ vết khai thác đá xưa, có chùa Bửu Phong trên núi Bình Điện, đi thuyền "
                "dạo hồ.", "Giờ mở cửa: 07:00 - 17:00; Giá vé: 100.000 - 150.000 VNĐ/người lớn", 3, "bat_ky", 1, 0),
             DN("Hồ Trị An", "thien_nhien", "Vĩnh Cửu (cách Biên Hòa khoảng 35 km)",
                "Hồ chứa của thủy điện Trị An trên sông Đồng Nai, mặt nước rộng hơn 300 km² với nhiều đảo; đi thuyền ra đảo, câu cá, cắm trại.",
                "Giá vé: miễn phí tham quan lòng hồ, thuê thuyền tính riêng", 4, "bat_ky", 2, 1),
             DN("Khu du lịch Thác Giang Điền", "giai_tri", "Trảng Bom (cách Biên Hòa khoảng 25 km)",
                "Khu sinh thái bên suối Buông với các dòng thác nhỏ trên bãi đá, bãi cỏ, hồ bơi, cắm trại.",
                "Giờ mở cửa: 07:30 - 17:30; Giá vé: 80.000 - 120.000 VNĐ/người lớn", 4, "bat_ky", 2, 1),
             DN("Núi Chứa Chan (chùa Gia Lào)", "tam_linh", "Xuân Lộc (cách Biên Hòa khoảng 80 km)",
                "Núi cao 837 m, cao thứ hai Nam Bộ; chùa Bửu Quang (chùa Gia Lào) dưới hang đá lưng chừng núi; lên bằng cáp treo hoặc leo bộ.",
                "Giá vé: cáp treo khứ hồi 200.000 VNĐ/người lớn, leo bộ miễn phí", 4, "sang", 3, 1),
             DN("Đá Ba Chồng Định Quán", "thien_nhien", "Định Quán (dọc quốc lộ 20)",
                "Ba khối đá granite lớn xếp chồng lên nhau cao hơn 30 m bên quốc lộ 20, gần núi Đá Voi.", MIEN_PHI, 0.5, "bat_ky", 3, 1),
             DN("Khu di tích Chiến khu Đ", "lich_su", "Vĩnh Cửu (trong khu bảo tồn thiên nhiên – văn hóa Đồng Nai)",
                "Di tích căn cứ Trung ương Cục miền Nam thời kỳ 1961 - 1962: nhà làm việc, hầm, giao thông hào phục dựng và nhà trưng bày.",
                "Giờ mở cửa: 07:30 - 16:30; Giá vé: 20.000 VNĐ/người", 2, "bat_ky", 3, 1)],
         mon=[("Bưởi Tân Triều", "dac_san_mang_ve", "Bưởi đường lá cam, bưởi Thanh Trà trồng ven sông Đồng Nai.", "Vườn bưởi Tân Triều, chợ Biên Hòa"),
              ("Cá sông Đồng Nai", "mon_chinh", "Lẩu cá, cá nướng ở các nhà hàng ven sông, ven hồ.", "Nhà hàng ven sông Đồng Nai, hồ Trị An")],
         o=[("TP Biên Hòa", "Khách sạn", "Mọi đối tượng", 2, "Trung tâm, gần Văn miếu Trấn Biên, Bửu Long."),
            ("Hồ Trị An, Giang Điền", "Khu nghỉ, khu cắm trại", "Gia đình, nhóm bạn", 2, "Nghỉ cuối tuần gần TP Hồ Chí Minh.")],
         kn=["Đi trong ngày từ TP Hồ Chí Minh: sáng Văn miếu Trấn Biên, Bửu Long; chiều thác Giang Điền hoặc hồ Trị An."]),

    dict(ma="binh_duong", ten="Bình Dương (Thủ Dầu Một)", qg="Việt Nam", vung="Miền Nam", tags="giai_tri,van_hoa,thanh_pho",
         mota="Vùng đô thị, công nghiệp sát TP Hồ Chí Minh, có khu du lịch Đại Nam, chùa Hội Khánh, làng sơn mài Tương Bình Hiệp, vườn trái cây "
              "Lái Thiêu và địa đạo Tam Giác Sắt. Từ 1/7/2025 tỉnh Bình Dương sáp nhập vào TP Hồ Chí Minh.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11, mưa rào buổi chiều; mùa trái cây Lái Thiêu khoảng tháng 5 đến 8.",
         ngay=(1, 1), cp=2,
         dichuyen="Thủ Dầu Một cách trung tâm TP Hồ Chí Minh khoảng 30 km theo quốc lộ 13 hoặc đại lộ Bình Dương; có xe buýt; khu du lịch Đại Nam "
                  "nằm cạnh quốc lộ 13.",
         luuy="Khu du lịch Đại Nam rất đông dịp lễ, Tết; nên đi sớm.",
         nen=[12, 1, 2, 3, 5, 6, 7], tranh=[],
         ghichu={(12, 1, 2, 3, 4): "Mùa khô", (5, 6, 7, 8): "Mùa trái cây Lái Thiêu (măng cụt, sầu riêng)"},
         alias=["binh duong", "thu dau mot", "khu du lich dai nam", "dai nam van hien", "lac canh dai nam", "chua hoi khanh", "hoi khanh",
                "son mai tuong binh hiep", "tuong binh hiep", "lai thieu", "vuon trai cay lai thieu", "dia dao tam giac sat", "tam giac sat", "ben cat"],
         dd=[T("Khu du lịch Đại Nam", "giai_tri", "Thủ Dầu Một (cạnh quốc lộ 13)",
               "Khu du lịch lớn gồm đền Đại Nam, núi Kim Sơn nhân tạo, khu vui chơi, vườn thú và biển nhân tạo; hợp gia đình đi trong ngày.",
               5, "bat_ky", 1, 0, "Cuối tuần, dịp lễ rất đông."),
             T("Chùa Hội Khánh", "tam_linh", "Trung tâm Thủ Dầu Một",
               "Ngôi chùa cổ hơn 200 năm ở trung tâm Thủ Dầu Một, nổi bật tượng Phật nằm lớn ngoài trời trong khuôn viên.", 1, "bat_ky", 2, 0),
             T("Vườn trái cây Lái Thiêu", "check_in", "Thuận An (ven sông Sài Gòn)",
               "Vùng vườn trái cây nổi tiếng măng cụt, sầu riêng, dâu; vào mùa trái chín (khoảng tháng 5 đến 8) nhiều vườn đón khách.",
               3, "bat_ky", 2, 1),
             T("Làng sơn mài Tương Bình Hiệp", "van_hoa", "Thủ Dầu Một",
               "Làng nghề sơn mài truyền thống lâu đời, có thể xem các công đoạn làm tranh, đồ sơn mài và mua sản phẩm.", 1.5, "bat_ky", 3, 1),
             T("Địa đạo Tam Giác Sắt", "lich_su", "Bến Cát (bên sông Sài Gòn, đối diện Củ Chi)",
               "Khu di tích căn cứ kháng chiến vùng 'Tam giác sắt' với hệ thống địa đạo, hầm hào phục dựng.", 2, "bat_ky", 3, 1)],
         mon=[("Gỏi gà măng cụt", "mon_chinh", "Gỏi gà trộn múi măng cụt non, món mùa trái cây Lái Thiêu.", "Nhà vườn Lái Thiêu"),
              ("Măng cụt, sầu riêng Lái Thiêu", "dac_san_mang_ve", "Trái cây vườn Lái Thiêu theo mùa (khoảng tháng 5 đến 8).", "Vườn, chợ Lái Thiêu")],
         o=[("TP Thủ Dầu Một", "Khách sạn", "Mọi đối tượng", 2, "Trung tâm, gần chùa Hội Khánh."),
            ("Thuận An, Dĩ An", "Khách sạn", "Khách công tác, gia đình", 2, "Gần TP Hồ Chí Minh cũ, nhiều lựa chọn.")],
         kn=["Đi trong ngày từ TP Hồ Chí Minh: sáng khu du lịch Đại Nam (đền, núi Kim Sơn, vườn thú), chiều chùa Hội Khánh, làng sơn mài; mùa trái cây "
             "ghé vườn Lái Thiêu."]),

    dict(ma="long_an", ten="Long An", qg="Việt Nam", vung="Miền Nam", tags="thien_nhien,lich_su",
         mota="Cửa ngõ miền Tây giáp TP Hồ Chí Minh, có vùng Đồng Tháp Mười với làng nổi Tân Lập giữa rừng tràm, khu di tích Vàm Nhựt Tảo và Ngã tư "
              "Đức Hòa. Từ 1/7/2025 tỉnh Long An sáp nhập vào tỉnh Tây Ninh.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11; mùa nước nổi khoảng tháng 9 đến 11 ở vùng Đồng Tháp Mười.",
         ngay=(1, 1), cp=1,
         dichuyen="Tân An cách TP Hồ Chí Minh khoảng 50 km theo cao tốc TP Hồ Chí Minh – Trung Lương; làng nổi Tân Lập ở vùng Đồng Tháp Mười, đi theo "
                  "quốc lộ 62 từ Tân An.",
         luuy="Mùa khô nắng gắt; mang mũ, nước uống khi đi bộ trong rừng tràm.",
         nen=[9, 10, 11, 12, 1], tranh=[],
         ghichu={(9, 10, 11): "Mùa nước nổi, rừng tràm ngập nước", (12, 1, 2, 3, 4): "Mùa khô", (5, 6, 7, 8): "Mùa mưa"},
         alias=["long an", "tan an", "lang noi tan lap", "rung tram tan lap", "vam nhut tao", "nhut tao", "dong sen ngat huong", "nga tu duc hoa"],
         dd=[TNI("Làng nổi Tân Lập", "thien_nhien", "Vùng Đồng Tháp Mười (dọc quốc lộ 62)",
                 "Khu sinh thái rừng tràm ngập nước rộng hơn 135 ha: con đường bê tông đi bộ xuyên rừng tràm khoảng 5 km, tháp quan sát, chèo xuồng "
                 "trên đầm sen, súng.",
                 "Giờ mở cửa: 07:30 - 17:30; Giá vé: vé vào cổng 70.000 VNĐ, xuồng cáp kéo 50.000 VNĐ/người",
                 3.5, "sang", 1, 1),
             TNI("Khu di tích Vàm Nhựt Tảo", "lich_su", "Tân Trụ (ven sông Vàm Cỏ Đông)",
                 "Nơi Nguyễn Trung Trực chỉ huy đốt tàu chiến Pháp L'Espérance ngày 10/12/1861; có đền thờ, nhà trưng bày và bia chiến thắng.",
                 "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí", 1, "bat_ky", 2, 1),
             TNI("Khu du lịch Đồng Sen Ngát Hương", "thien_nhien", "Tân Hưng (vùng Đồng Tháp Mười)",
                 "Cánh đồng sen tự nhiên rộng; chèo thuyền hái sen, chụp ảnh, ăn món đồng quê.",
                 "Giờ mở cửa: 07:00 - 18:00; Giá vé: 30.000 VNĐ/người", 2, "sang", 3, 1),
             TNI("Khu di tích Ngã tư Đức Hòa", "lich_su", "Đức Hòa",
                 "Nơi thành lập chi bộ Đảng Cộng sản đầu tiên của tỉnh Chợ Lớn đầu năm 1930 và cuộc biểu tình của nông dân Đức Hòa ngày 4/6/1930.",
                 "Giờ mở cửa: 07:30 - 17:00; Giá vé: miễn phí", 1, "bat_ky", 3, 1)],
         mon=[("Lạp xưởng Cần Đước", "dac_san_mang_ve", "Lạp xưởng truyền thống của Cần Đước.", "Cửa hàng đặc sản"),
              ("Rượu đế Gò Đen", "dac_san_mang_ve", "Rượu nếp nấu thủ công nổi tiếng của Gò Đen (Bến Lức).", "Cửa hàng đặc sản"),
              ("Lẩu mắm, cá đồng mùa nước nổi", "mon_chinh", "Món đồng quê với cá đồng, bông điên điển, bông súng.", "Quán ở Tân Lập, Mộc Hóa")],
         o=[("TP Tân An", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm tỉnh cũ, gần cao tốc."),
            ("Làng nổi Tân Lập", "Nhà nghỉ trong khu du lịch, homestay", "Nhóm bạn", 1, "Ngủ lại ngắm rừng tràm sáng sớm.")],
         kn=["Đi 1 ngày từ TP Hồ Chí Minh: theo cao tốc đến Tân An rồi quốc lộ 62 lên làng nổi Tân Lập (đi bộ rừng tràm, lên tháp quan sát, đi xuồng); "
             "mùa nước nổi cảnh đẹp nhất."]),

    dict(ma="dong_thap", ten="Đồng Tháp", qg="Việt Nam", vung="Miền Nam", tags="thien_nhien,van_hoa,lich_su",
         mota="Đất sen hồng ở Đồng Tháp Mười với vườn quốc gia Tràm Chim, làng hoa Sa Đéc, nhà cổ Huỳnh Thủy Lê, khu di tích cụ Phó bảng Nguyễn Sinh "
              "Sắc ở Cao Lãnh và di tích Gò Tháp. Từ 1/7/2025 tỉnh Tiền Giang sáp nhập vào tỉnh Đồng Tháp (Mỹ Tho có điểm đến riêng).",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11; mùa nước nổi khoảng tháng 9 đến 11; sen nở nhiều khoảng tháng 5 đến 8.",
         ngay=(2, 2), cp=1,
         dichuyen="Cao Lãnh cách TP Hồ Chí Minh khoảng 160 km, có xe khách; Sa Đéc cách Cao Lãnh khoảng 30 km; vườn quốc gia Tràm Chim ở Tam Nông, "
                  "cách Cao Lãnh khoảng 45 km.",
         luuy="Đi Tràm Chim, Gáo Giồng nên đi sáng sớm để ngắm chim; mang mũ, kem chống nắng.",
         nen=[1, 2, 9, 10, 11], tranh=[],
         ghichu={(1, 2): "Làng hoa Sa Đéc rực rỡ trước Tết", (5, 6, 7, 8): "Mùa sen nở", (9, 10, 11): "Mùa nước nổi (cá linh, bông điên điển)",
                 (12, 1, 2, 3, 4): "Mùa khô"},
         alias=["dong thap", "cao lanh", "sa dec", "lang hoa sa dec", "nha co huynh thuy le", "huynh thuy le", "tram chim", "vuon quoc gia tram chim",
                "gao giong", "go thap", "nguyen sinh sac", "mo cu pho bang", "dong thap muoi", "dat sen hong"],
         dd=[DT("Vườn quốc gia Tràm Chim", "thien_nhien", "Tam Nông (cách Cao Lãnh khoảng 45 km)",
                "Khu Ramsar thứ 2.000 của thế giới, vùng đất ngập nước Đồng Tháp Mười hơn 7.300 ha với rừng tràm, sen, súng, cỏ năng; nơi cư trú "
                "của nhiều loài chim, nổi tiếng với sếu đầu đỏ.",
                "Giờ mở cửa: 06:00 - 17:30; Giá vé: vé vào cổng 20.000 VNĐ, tàu tham quan tính theo tuyến",
                5, "sang", 1, 1, "Sếu đầu đỏ những năm gần đây rất hiếm gặp; nên đi sáng sớm để ngắm chim."),
             DT("Làng hoa Sa Đéc", "check_in", "Sa Đéc (dọc sông Tiền)",
                "Làng hoa kiểng hơn 100 năm, hoa trồng trên giàn cao trên mặt nước, người làm vườn chèo xuồng giữa các luống để chăm hoa.",
                "Giá vé: miễn phí, các điểm chụp ảnh dịch vụ tính riêng", 2, "sang", 1, 0, "Đẹp nhất những tuần trước Tết Nguyên đán."),
             DT("Nhà cổ Huỳnh Thủy Lê", "lich_su", "Sa Đéc (bờ sông Sa Đéc)",
                "Nhà cổ xây năm 1895 kết hợp kiến trúc Pháp bên ngoài và chạm khắc gỗ kiểu Hoa bên trong; gắn với chuyện tình của ông Huỳnh Thủy Lê "
                "và nhà văn Pháp Marguerite Duras, nguyên mẫu tiểu thuyết 'Người tình'.",
                "Giờ mở cửa: 07:30 - 17:30; Giá vé: 30.000 VNĐ/người", 1, "bat_ky", 1, 0),
             DT("Khu di tích Nguyễn Sinh Sắc", "lich_su", "TP Cao Lãnh",
                "Khu di tích mộ cụ Phó bảng Nguyễn Sinh Sắc (thân sinh Chủ tịch Hồ Chí Minh), nhà sàn Bác Hồ phục dựng, nhà trưng bày và làng Hòa "
                "An tái hiện.", "Giờ mở cửa: 07:00 - 17:00; Giá vé: miễn phí", 1.5, "bat_ky", 2, 0),
             DT("Khu du lịch Gáo Giồng", "thien_nhien", "Cao Lãnh (cách TP Cao Lãnh khoảng 17 km)",
                "Rừng tràm ngập nước, đài quan sát; đi xuồng len qua rừng vào sân chim có nhiều cò, cồng cộc.",
                "Giờ mở cửa: 07:00 - 17:00; Giá vé: 50.000 VNĐ/người", 3, "sang", 2, 1),
             DT("Khu di tích Gò Tháp", "lich_su", "Tháp Mười (cách Cao Lãnh khoảng 40 km)",
                "Di tích quốc gia đặc biệt với dấu tích văn hóa cổ thời Phù Nam (thế kỷ 2 đến 7) và đền thờ hai anh hùng chống Pháp Đốc Binh Kiều, "
                "Thiên Hộ Dương.", "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 2, "bat_ky", 3, 1)],
         mon=[("Hủ tiếu Sa Đéc", "mon_chinh", "Hủ tiếu sợi dai, nước dùng ngọt thanh.", "Quán ở Sa Đéc"),
              ("Nem Lai Vung", "dac_san_mang_ve", "Nem chua nhỏ gói lá chuối của Lai Vung.", "Cửa hàng đặc sản"),
              ("Các món sen", "mon_chinh", "Cơm sen, gỏi ngó sen, chè hạt sen.", "Nhà hàng ở Cao Lãnh, Tháp Mười")],
         o=[("TP Cao Lãnh", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, gần khu di tích Nguyễn Sinh Sắc."),
            ("Sa Đéc", "Khách sạn, homestay", "Gia đình", 1, "Gần làng hoa, nhà cổ.")],
         kn=["Đi 2 ngày: ngày 1 Sa Đéc (làng hoa, nhà cổ Huỳnh Thủy Lê, ăn hủ tiếu) rồi về Cao Lãnh thăm khu di tích cụ Phó bảng Nguyễn Sinh Sắc; "
             "ngày 2 dậy sớm đi vườn quốc gia Tràm Chim hoặc Gáo Giồng."]),

    dict(ma="tra_vinh", ten="Trà Vinh", qg="Việt Nam", vung="Miền Nam", tags="van_hoa,bien",
         mota="Vùng đất có đông đồng bào Khmer với hàng trăm ngôi chùa Khmer, nổi bật danh thắng ao Bà Om – chùa Âng và chùa Hang; có biển Ba Động. "
              "Từ 1/7/2025 tỉnh Trà Vinh sáp nhập vào tỉnh Vĩnh Long.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11.",
         ngay=(1, 2), cp=1,
         dichuyen="Cách TP Hồ Chí Minh khoảng 130 km (qua Bến Tre, cầu Cổ Chiên); ao Bà Om cách trung tâm TP Trà Vinh khoảng 5 km; biển Ba Động ở "
                  "Duyên Hải, cách trung tâm khoảng 50 km.",
         luuy="Vào chùa Khmer ăn mặc kín đáo, không chạm vào tượng, vật thờ.",
         nen=[11, 12, 1, 2, 3, 4], tranh=[],
         ghichu={(11,): "Lễ hội Ok Om Bok, đua ghe ngo (rằm tháng 10 âm lịch)", (4,): "Tết Chôl Chnăm Thmây của người Khmer (giữa tháng 4)",
                 (12, 1, 2, 3): "Mùa khô"},
         alias=["tra vinh", "ao ba om", "chua ang", "chua hang tra vinh", "kompong chray", "bien ba dong", "den tho bac ho long duc"],
         dd=[VL("Ao Bà Om (chùa Âng)", "van_hoa", "Cách trung tâm TP Trà Vinh khoảng 5 km",
                "Cụm danh thắng tiêu biểu của người Khmer: ao Bà Om hình vuông, bao quanh là hàng cây sao, dầu cổ thụ rễ trồi lên mặt đất; liền kề "
                "là chùa Âng cổ kính với mái nhiều tầng, tượng chằn.", "Giờ mở cửa: 07:00 - 18:00; Giá vé: miễn phí", 2, "bat_ky", 1, 0),
             VL("Chùa Hang (Kompong Chrây)", "tam_linh", "Châu Thành (quốc lộ 54)",
                "Chùa Khmer cổ có cổng như một hang đá giữa vòm cây; trong khuôn viên có xưởng điêu khắc gỗ từ gốc cây sao và nhiều chim trú ngụ.",
                "Giờ mở cửa: 07:00 - 17:30; Giá vé: miễn phí", 1, "chieu", 2, 1),
             T("Biển Ba Động", "bien", "Duyên Hải (cách TP Trà Vinh khoảng 50 km)",
               "Bãi biển cát mịn, rặng phi lao; nước biển phù sa không trong như biển miền Trung.", 3, "chieu", 3, 1),
             T("Đền thờ Bác Hồ Long Đức", "lich_su", "Long Đức (cách trung tâm TP Trà Vinh khoảng 5 km về phía bắc)",
               "Đền thờ Chủ tịch Hồ Chí Minh do quân dân Trà Vinh dựng trong kháng chiến (khánh thành đêm giao thừa Tết Tân Hợi 1971), nhiều lần bị "
               "máy bay đối phương phá hủy rồi được dựng lại; di tích lịch sử – văn hóa quốc gia từ năm 1989.", 1, "bat_ky", 3, 1)],
         mon=[("Bún nước lèo", "mon_chinh", "Bún với nước dùng nấu từ mắm bò hóc, cá lóc, ăn kèm rau, giá; món của người Khmer.", "Quán ở TP Trà Vinh"),
              ("Bánh tét Trà Cuôn", "dac_san_mang_ve", "Bánh tét nhân đậu, thịt, trứng muối của làng Trà Cuôn.", "Cửa hàng đặc sản"),
              ("Dừa sáp Cầu Kè", "dac_san_mang_ve", "Dừa cơm đặc dẻo như sáp, ăn với đá, đường.", "Quán, vườn ở Cầu Kè, TP Trà Vinh")],
         o=[("TP Trà Vinh", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm nhiều cây cổ thụ, gần ao Bà Om."),
            ("Biển Ba Động", "Nhà nghỉ, khu nghỉ nhỏ", "Gia đình", 1, "Gần biển, yên tĩnh.")],
         kn=["Có thể ghép với Bến Tre, Vĩnh Long: dành 1 ngày ở Trà Vinh, sáng ao Bà Om – chùa Âng, ăn bún nước lèo, chiều chùa Hang, uống dừa sáp."]),

    dict(ma="hau_giang", ten="Hậu Giang", qg="Việt Nam", vung="Miền Nam", tags="van_hoa,thien_nhien",
         mota="Tỉnh nhỏ miền Tây nhiều kênh rạch, có chợ nổi Ngã Bảy (Phụng Hiệp) nơi bảy dòng kênh gặp nhau, khu bảo tồn thiên nhiên Lung Ngọc "
              "Hoàng và đền thờ Bác Hồ ở Lương Tâm; nổi tiếng khóm Cầu Đúc. Từ 1/7/2025 tỉnh Hậu Giang sáp nhập vào TP Cần Thơ.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11.",
         ngay=(1, 1), cp=1,
         dichuyen="Ngã Bảy cách trung tâm Cần Thơ khoảng 30 km, Vị Thanh khoảng 60 km; thường đi trong ngày từ Cần Thơ.",
         luuy="Chợ nổi họp sáng sớm; đến muộn sẽ còn ít ghe.",
         nen=[12, 1, 2, 3, 4], tranh=[],
         ghichu={(12, 1, 2, 3, 4): "Mùa khô", (9, 10, 11): "Mùa nước nổi"},
         alias=["hau giang", "vi thanh", "nga bay", "phung hiep", "cho noi nga bay", "cho noi phung hiep", "lung ngoc hoang", "khom cau duc",
                "den tho bac ho luong tam"],
         dd=[T("Chợ nổi Ngã Bảy (Phụng Hiệp)", "van_hoa", "Ngã Bảy (cách Cần Thơ khoảng 30 km)",
               "Chợ nổi nơi bảy dòng kênh gặp nhau, ghe xuồng buôn bán trái cây, nông sản buổi sáng; gần đó có cầu và chợ trên bờ.",
               2, "sang", 1, 1, "Nên đến khoảng 5 đến 7 giờ sáng."),
             T("Khu bảo tồn thiên nhiên Lung Ngọc Hoàng", "thien_nhien", "Phụng Hiệp",
               "Vùng đất ngập nước rộng với rừng tràm, nhiều loài chim, cá; đi xuồng tham quan, nên liên hệ ban quản lý trước.",
               4, "sang", 2, 1),
             T("Đền thờ Bác Hồ Lương Tâm", "lich_su", "Long Mỹ",
               "Đền thờ Chủ tịch Hồ Chí Minh ở xã Lương Tâm, được quân dân địa phương dựng sau khi Bác mất (năm 1969) giữa vùng chiến tranh ác liệt, "
               "nhiều lần phải di dời; di tích lịch sử – văn hóa quốc gia, đã được trùng tu, mở rộng.", 1, "bat_ky", 2, 1)],
         mon=[("Khóm Cầu Đúc", "dac_san_mang_ve", "Dứa (khóm) ngọt, thơm của vùng Cầu Đúc gần Vị Thanh.", "Chợ, sạp ven đường Vị Thanh"),
              ("Cá thát lát", "mon_chinh", "Cá thát lát làm chả, gỏi, lẩu.", "Quán ở Vị Thanh, Ngã Bảy")],
         o=[("TP Vị Thanh", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm tỉnh cũ, ven sông Xà No."),
            ("TP Cần Thơ", "Khách sạn", "Khách đi trong ngày", 2, "Nhiều lựa chọn; đi Ngã Bảy khoảng 45 phút.")],
         kn=["Từ Cần Thơ đi sớm xuống chợ nổi Ngã Bảy, ghé Lung Ngọc Hoàng nếu muốn đi rừng tràm, chiều về Vị Thanh mua khóm Cầu Đúc."]),

    dict(ma="bac_lieu", ten="Bạc Liêu", qg="Việt Nam", vung="Miền Nam", tags="van_hoa,bien",
         mota="Xứ sở của 'Công tử Bạc Liêu' và nghệ thuật đờn ca tài tử (bài 'Dạ cổ hoài lang' của Cao Văn Lầu), có nhà Công tử Bạc Liêu, cánh đồng "
              "điện gió ven biển, vườn chim Bạc Liêu và nhà thờ Tắc Sậy. Từ 1/7/2025 tỉnh Bạc Liêu sáp nhập vào tỉnh Cà Mau.",
         khihau="Mùa khô khoảng tháng 12 đến 4; mùa mưa khoảng tháng 5 đến 11.",
         ngay=(1, 2), cp=1,
         dichuyen="Cách Cần Thơ khoảng 110 km, cách TP Cà Mau khoảng 60 km theo quốc lộ 1; cánh đồng điện gió cách trung tâm Bạc Liêu khoảng 10 km.",
         luuy="Ngày giỗ cha Trương Bửu Diệp (12/3 dương lịch) nhà thờ Tắc Sậy rất đông người hành hương.",
         nen=[12, 1, 2, 3, 4], tranh=[],
         ghichu={(12, 1, 2, 3, 4): "Mùa khô", (3,): "Giỗ cha Trương Bửu Diệp (12/3) ở Tắc Sậy rất đông"},
         alias=["bac lieu", "cong tu bac lieu", "nha cong tu bac lieu", "dien gio bac lieu", "canh dong dien gio", "cao van lau", "da co hoai lang",
                "vuon chim bac lieu", "nha tho tac say", "tac say", "cha diep"],
         dd=[T("Nhà Công tử Bạc Liêu", "lich_su", "Trung tâm TP Bạc Liêu (bờ sông Bạc Liêu)",
               "Dinh thự kiến trúc Pháp của gia đình 'Công tử Bạc Liêu' Trần Trinh Huy, nhân vật nổi tiếng đầu thế kỷ 20; nay là điểm tham quan.",
               1, "sang", 1, 0),
             T("Cánh đồng điện gió Bạc Liêu", "check_in", "Ven biển Nhà Mát (cách trung tâm khoảng 10 km)",
               "Hàng chục trụ tua bin gió đứng dọc bờ biển bãi bồi; ngắm hoàng hôn, chụp ảnh.", 1.5, "chieu", 1, 1),
             T("Khu lưu niệm Cao Văn Lầu", "van_hoa", "TP Bạc Liêu",
               "Khu tưởng niệm tác giả bài 'Dạ cổ hoài lang' và nghệ thuật đờn ca tài tử Nam Bộ (di sản văn hóa phi vật thể đại diện của nhân loại); "
               "có không gian trình diễn đờn ca tài tử.", 1, "bat_ky", 2, 0),
             T("Vườn chim Bạc Liêu", "thien_nhien", "Ven TP Bạc Liêu",
               "Khu rừng ven biển có nhiều loài chim, cò; đi bộ theo lối mòn, lên tháp quan sát.", 2, "chieu", 2, 1,
               "Nên đi sáng sớm hoặc chiều muộn khi chim về tổ."),
             T("Nhà thờ Tắc Sậy", "tam_linh", "Giá Rai",
               "Trung tâm hành hương có mộ cha Phanxicô Trương Bửu Diệp, đông người đến viếng quanh năm.", 1, "bat_ky", 3, 1)],
         mon=[("Bún bò cay Bạc Liêu", "mon_chinh", "Bún nước dùng cay, nấu với thịt bò.", "Quán ở TP Bạc Liêu"),
              ("Bánh tằm bì", "mon_chinh", "Sợi bánh tằm ăn với bì heo, nước cốt dừa, nước mắm.", "Quán ở TP Bạc Liêu"),
              ("Ba khía muối", "dac_san_mang_ve", "Ba khía (loài cua nhỏ vùng ngập mặn) muối, trộn chua ngọt.", "Chợ Bạc Liêu")],
         o=[("TP Bạc Liêu", "Khách sạn", "Mọi đối tượng", 1, "Trung tâm, gần nhà Công tử Bạc Liêu."),
            ("Ven biển Nhà Mát", "Nhà nghỉ, khu nghỉ nhỏ", "Gia đình", 1, "Gần cánh đồng điện gió.")],
         kn=["Đi 1 ngày: sáng nhà Công tử Bạc Liêu, khu lưu niệm Cao Văn Lầu (nghe đờn ca tài tử), chiều vườn chim Bạc Liêu, hoàng hôn ở cánh đồng "
             "điện gió."]),
]


def apply(dests):
    """dests: danh sách (dict điểm đến, phạm vi). Thêm tên gọi vào điểm đến đã có; trả về danh sách điểm đến mới."""
    by_ma = {d["ma"]: d for d, _ in dests}
    for ma, al in THEM_TEN_GOI.items():
        d = by_ma[ma]
        d["alias"] = list(d["alias"]) + [a for a in al if a not in d["alias"]]
    return [(d, "trong_nuoc") for d in DIEM_DEN_MOI]


def tu_viet():
    """Các dòng nhóm tự viết trong đợt bổ sung (để thành viên kiểm tra)."""
    out = []
    for d in DIEM_DEN_MOI:
        out.append((d["ma"], "(tổng quan, khí hậu, tháng, di chuyển, món ăn, lưu trú)"))
        out += [(d["ma"], r[0]) for r in d["dd"] if r[-1] is None]
    return out


def tu_wikivoyage():
    """Các dòng trích, phỏng dịch từ Wikivoyage (để kiểm tra phần rút gọn)."""
    return [(d["ma"], r[0], r[-1]["nguon"], r[-1]["url"]) for d in DIEM_DEN_MOI for r in d["dd"] if r[-1] is not None]


# Tỉnh cũ (trước 1/7/2025) -> mã điểm đến có địa điểm của tỉnh đó (để kiểm tra độ phủ)
TINH_CU = {
    "Hà Nội": ["ha_noi"], "Hải Phòng": ["hai_phong", "cat_ba"], "Quảng Ninh": ["ha_long", "co_to"], "Ninh Bình": ["ninh_binh"],
    "Hà Giang": ["ha_giang"], "Cao Bằng": ["cao_bang"], "Lào Cai": ["sa_pa"], "Điện Biên": ["dien_bien_phu"], "Sơn La": ["moc_chau"],
    "Hòa Bình": ["mai_chau"], "Vĩnh Phúc": ["tam_dao"], "Phú Thọ": ["phu_tho"], "Thái Nguyên": ["thai_nguyen"], "Bắc Kạn": ["bac_kan"],
    "Tuyên Quang": ["tuyen_quang"], "Lạng Sơn": ["lang_son"], "Bắc Giang": ["bac_giang"], "Bắc Ninh": ["bac_ninh"], "Hải Dương": ["hai_duong"],
    "Hưng Yên": ["hung_yen"], "Thái Bình": ["thai_binh"], "Nam Định": ["nam_dinh"], "Hà Nam": ["ha_nam"], "Yên Bái": ["yen_bai"],
    "Lai Châu": ["lai_chau"], "Thanh Hóa": ["thanh_hoa", "sam_son", "pu_luong"], "Nghệ An": ["nghe_an"], "Hà Tĩnh": ["ha_tinh"],
    "Quảng Bình": ["phong_nha"], "Quảng Trị": ["quang_tri"], "Thừa Thiên Huế": ["hue", "lang_co"], "Đà Nẵng": ["da_nang"],
    "Quảng Nam": ["hoi_an"], "Quảng Ngãi": ["quang_ngai", "ly_son"], "Bình Định": ["quy_nhon"], "Phú Yên": ["phu_yen"],
    "Khánh Hòa": ["nha_trang"], "Ninh Thuận": ["phan_rang"], "Bình Thuận": ["mui_ne"], "Kon Tum": ["kon_tum", "mang_den"],
    "Gia Lai": ["gia_lai"], "Đắk Lắk": ["buon_ma_thuot"], "Đắk Nông": ["dak_nong"], "Lâm Đồng": ["da_lat"], "TP Hồ Chí Minh": ["tp_hcm"],
    "Bình Dương": ["binh_duong"], "Bình Phước": ["binh_phuoc"], "Đồng Nai": ["dong_nai", "cat_tien"], "Bà Rịa – Vũng Tàu": ["vung_tau", "con_dao"],
    "Tây Ninh": ["tay_ninh"], "Long An": ["long_an"], "Tiền Giang": ["my_tho"], "Bến Tre": ["ben_tre"], "Trà Vinh": ["tra_vinh"],
    "Vĩnh Long": ["vinh_long"], "Đồng Tháp": ["dong_thap"], "An Giang": ["chau_doc"], "Kiên Giang": ["phu_quoc", "ha_tien", "rach_gia", "nam_du"],
    "Cần Thơ": ["can_tho"], "Hậu Giang": ["hau_giang"], "Sóc Trăng": ["soc_trang"], "Bạc Liêu": ["bac_lieu"], "Cà Mau": ["ca_mau"],
}
