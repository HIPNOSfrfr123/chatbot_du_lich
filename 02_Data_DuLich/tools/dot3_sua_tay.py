# -*- coding: utf-8 -*-
"""Địa điểm tham quan sửa tay cho vài điểm đến đợt 3 mà danh sách listing trên Wikivoyage (cả bản 2026 và 2016)
chỉ có cơ sở kinh doanh (cửa hàng lặn, bowling...), không có mục tham quan.

Nội dung phỏng dịch từ phần văn xuôi (mục "See") của bài Wikivoyage tiếng Anh, bản xuất ngày 01/12/2026, CC BY-SA 4.0,
tác giả: các cộng tác viên Wikivoyage. Chi tiết nhóm thêm vào được ghi "(nhóm bổ sung)".
build_dot3.py dùng DD thay cho địa điểm tự chọn; KEEP là tên địa điểm tự chọn vẫn giữ lại.
Mỗi dòng: (ten, loai, khu_vuc, mo_ta, gio, buoi, uu_tien, ngoai_thanh, luu_y)
"""

URL = {
    "ko_tao": "https://en.wikivoyage.org/wiki/Ko_Tao",
    "ko_pha_ngan": "https://en.wikivoyage.org/wiki/Ko_Pha-ngan",
    "komodo": "https://en.wikivoyage.org/wiki/Komodo_National_Park",
}
NHAN = "(Wikivoyage tiếng Anh, bản ngày {}, mục không ghi ngày cập nhật; có thể đã thay đổi)"

DD = {
    "ko_tao": [
        ("Vịnh Shark Bay", "bien", "Phía nam đảo",
         "Vịnh ở phía nam đảo, nơi lặn ống thở trong ngày; có cá mập rạn san hô vây đen loại nhỏ, vô hại với người.", 3, "bat_ky", 1, 0, None),
        ("Điểm ngắm cảnh núi John-Suwan", "check_in", "Phía nam đảo",
         "Điểm ngắm cảnh trên núi ở phía nam đảo; ngoài ra có điểm Two View ở giữa đảo và Fraggle Rock ở phía bắc. "
         "Nhiều chỗ đẹp nhất chỉ đến được bằng đi bộ hoặc thuyền đuôi dài.", 1.5, "sang", 1, 0, None),
        ("Đảo Ko Nang Yuan", "bien", "Ngoài khơi tây bắc",
         "Điểm đi trong ngày bằng thuyền hoặc đường bộ cùng các bãi Freedom Beach, Laem Thian; cụm đảo nhỏ nối với nhau bằng doi cát (nhóm bổ sung).",
         4, "bat_ky", 1, 1, "Một số bãi chỉ đến được bằng thuyền đuôi dài hoặc đường riêng có thu phí vào."),
        ("Vịnh Mango Bay", "bien", "Phía bắc đảo",
         "Vịnh đẹp phía bắc đảo, đi trong ngày; đường vào xấu, xe tay ga có thể phải quay lại hoặc đi bộ tiếp.", 3, "bat_ky", 2, 0, None),
        ("Vịnh Tanote và Hin Wong", "bien", "Phía đông đảo",
         "Hai vịnh phía đông đảo, đi trong ngày bằng đường bộ hoặc thuyền; nên đi bộ hoặc thuê thuyền vì vài đoạn xe máy khó đi.",
         3, "bat_ky", 2, 0, None),
        ("Lặn biển Ko Tao", "bien", "Quanh đảo",
         "Ko Tao là nơi học lặn bình khí nổi tiếng (nhóm bổ sung); danh sách cửa hàng lặn ở mục cơ sở tham khảo.", 4, "bat_ky", 1, 0,
         "Chọn cửa hàng lặn có chứng nhận, kiểm tra thiết bị trước khi lặn."),
    ],
    "ko_pha_ngan": [
        ("Vườn quốc gia Than Sadet", "thien_nhien", "Bờ đông",
         "Đặt theo tên sông Than Sadet (\"dòng sông hoàng gia\"), có thác lớn nhất đảo, từng được nhiều vua Thái ghé thăm; mùa khô ít nước. "
         "Đi xe máy khá dễ; dưới biển là bãi Than Sadet. [Giá vé: 100Baht, 20 Baht for Thai " + NHAN.format("11/11/2026") + "]",
         3, "bat_ky", 1, 1, None),
        ("Điểm ngắm cảnh Domesila (thác Phaeng)", "thien_nhien", "Giữa đảo",
         "Điểm ngắm cảnh đẹp nhất đảo, đi bộ khoảng 15 phút từ thác Phaeng trong vườn quốc gia Phaeng; một điểm ngắm thác khác cách khoảng 20 phút đi bộ. "
         "[Giá vé: 100 THB " + NHAN.format("11/11/2026") + "]", 2, "sang", 1, 0, None),
        ("Chùa Wat Khao Tam", "tam_linh", "Giữa Thong Sala và Haad Rin",
         "Chùa trên đồi có điểm ngắm cảnh nhìn sang Ko Samui và bờ nam Ko Pha-ngan; đi xe máy rồi đi bộ vài phút.", 1, "chieu", 2, 0, None),
        ("Đảo Ko Maa", "bien", "Tây bắc đảo",
         "Đảo nhỏ ngoài khơi tây bắc, một trong những chỗ lặn ống thở tốt nhất; có thể lặn thêm ở bãi Haad Khom (rất nông khi triều xuống) và Haad Yao.",
         3, "bat_ky", 2, 0, None),
    ],
    "komodo": [
        ("Xem rồng Komodo", "thien_nhien", "Đảo Komodo, Rinca",
         "Lý do chính để đến vườn quốc gia: xem rồng Komodo trong môi trường tự nhiên.", 3, "sang", 1, 1,
         "Luôn đi cùng kiểm lâm và giữ khoảng cách với rồng Komodo (nhóm bổ sung)."),
        ("Đảo Rinca", "thien_nhien", "Đảo Rinca",
         "Một trong hai đảo lớn nhất vườn quốc gia; ngoài rồng Komodo còn có lợn rừng, khỉ và ngựa hoang.", 3, "bat_ky", 1, 1, None),
        ("Bãi biển và rạn san hô", "bien", "Quanh vườn quốc gia",
         "Bãi biển rất đẹp và rạn san hô còn nguyên vẹn, hợp lặn ống thở, lặn bình khí.", 4, "bat_ky", 1, 1, None),
        ("Đảo Padar", "check_in", "Đảo Padar",
         "Đảo có đường leo lên đỉnh ngắm các vịnh cát nhiều màu, thường đi lúc bình minh (nhóm bổ sung).", 2, "sang", 2, 1, None),
        ("Dơi quạ lúc chạng vạng", "thien_nhien", "Trên biển",
         "Về bằng thuyền lúc chạng vạng có thể thấy hàng đàn dơi quạ (sải cánh có thể hơn 1,2 m) bay trên trời; ban đêm trên biển Flores ngắm sao rất đẹp.",
         1, "toi", 2, 1, None),
    ],
}

KEEP = {"ko_pha_ngan": ["Full Moon Party"]}
