-- =====================================================================
-- CSDL chatbot tư vấn du lịch và lịch trình (Đồ án 1: Chatbot AI + CSDL)
-- SQLite. Dữ liệu có cấu trúc (điểm đến, địa điểm, ẩm thực, lưu trú, tháng nên đi)
-- dùng cho truy vấn SQL; mô tả dạng văn bản (bảng tai_lieu) dùng cho RAG.
-- Không lưu giá vé, giá phòng, giờ mở cửa cụ thể vì thay đổi nhanh: chỉ lưu mức chi phí tương đối.
-- =====================================================================
PRAGMA foreign_keys = ON;

DROP VIEW IF EXISTS v_thang_nen_di;
DROP TABLE IF EXISTS llm_usage;
DROP TABLE IF EXISTS tinh_thanh_diem_den;
DROP TABLE IF EXISTS tinh_thanh;
DROP TABLE IF EXISTS vung_khi_hau;
DROP TABLE IF EXISTS toa_do_diem_den;
DROP TABLE IF EXISTS co_so_tham_khao;
DROP TABLE IF EXISTS chat_messages;
DROP TABLE IF EXISTS chat_sessions;
DROP TABLE IF EXISTS tai_lieu;
DROP TABLE IF EXISTS ten_goi_khac;
DROP TABLE IF EXISTS thang_du_lich;
DROP TABLE IF EXISTS luu_tru;
DROP TABLE IF EXISTS mon_an;
DROP TABLE IF EXISTS dia_diem;
DROP TABLE IF EXISTS diem_den;
DROP TABLE IF EXISTS nguon_du_lieu;

-- Nguồn dữ liệu (tự viết, tài liệu giấy phép mở...)
CREATE TABLE nguon_du_lieu (
    nguon_id     INTEGER PRIMARY KEY,
    ten          TEXT NOT NULL,
    loai         TEXT NOT NULL CHECK (loai IN ('tu_viet','giay_phep_mo','chinh_thuc','tham_khao')),
    giay_phep    TEXT,
    ghi_chu      TEXT
);

-- Điểm đến (thành phố, vùng)
CREATE TABLE diem_den (
    diem_den_id      INTEGER PRIMARY KEY,
    ma               TEXT NOT NULL UNIQUE,              -- ví dụ 'da_lat'
    ten              TEXT NOT NULL,
    quoc_gia         TEXT NOT NULL,
    vung             TEXT NOT NULL,                     -- Miền Bắc, Miền Trung, Miền Nam, Đông Nam Á, Đông Á
    pham_vi          TEXT NOT NULL CHECK (pham_vi IN ('trong_nuoc','nuoc_ngoai')),
    loai_hinh        TEXT NOT NULL,                     -- các thẻ: bien, nui, thanh_pho, van_hoa, thien_nhien, mua_sam (cách nhau dấu phẩy)
    mo_ta_ngan       TEXT NOT NULL,
    khi_hau          TEXT NOT NULL,
    so_ngay_tu       INTEGER NOT NULL CHECK (so_ngay_tu >= 1),
    so_ngay_den      INTEGER NOT NULL,
    muc_chi_phi      INTEGER NOT NULL CHECK (muc_chi_phi BETWEEN 1 AND 3),   -- 1 tiết kiệm, 2 trung bình, 3 cao (tương đối)
    di_chuyen        TEXT NOT NULL,                     -- cách đến và đi lại (mô tả chung)
    luu_y            TEXT,
    nguon_id         INTEGER NOT NULL REFERENCES nguon_du_lieu(nguon_id),
    nguon_url        TEXT,                              -- trang nguồn (bắt buộc khi nguồn là giấy phép mở, để ghi công tác giả)
    CHECK (so_ngay_den >= so_ngay_tu)
);

-- Địa điểm tham quan, trải nghiệm
CREATE TABLE dia_diem (
    dia_diem_id      INTEGER PRIMARY KEY,
    diem_den_id      INTEGER NOT NULL REFERENCES diem_den(diem_den_id),
    ten              TEXT NOT NULL,
    loai             TEXT NOT NULL CHECK (loai IN ('lich_su','van_hoa','thien_nhien','bien','giai_tri','mua_sam','tam_linh','am_thuc','check_in')),
    khu_vuc          TEXT NOT NULL,                     -- dùng để gom địa điểm gần nhau vào cùng một ngày
    mo_ta            TEXT NOT NULL,
    thoi_luong_gio   REAL NOT NULL CHECK (thoi_luong_gio > 0),  -- thời gian tham quan gợi ý (giờ)
    buoi             TEXT NOT NULL CHECK (buoi IN ('sang','chieu','toi','ca_ngay','bat_ky')),
    uu_tien          INTEGER NOT NULL CHECK (uu_tien BETWEEN 1 AND 3), -- 1 nên đi nhất
    ngoai_thanh      INTEGER NOT NULL DEFAULT 0 CHECK (ngoai_thanh IN (0,1)), -- 1: cách xa trung tâm, thường đi trong ngày
    luu_y            TEXT,
    nguon_id         INTEGER NOT NULL REFERENCES nguon_du_lieu(nguon_id), -- nguồn của từng địa điểm (có thể khác nguồn của điểm đến)
    nguon_url        TEXT,                              -- trang nguồn, bắt buộc với nguồn giấy phép mở
    UNIQUE (diem_den_id, ten)
);

-- Món ăn, đặc sản
CREATE TABLE mon_an (
    mon_an_id        INTEGER PRIMARY KEY,
    diem_den_id      INTEGER NOT NULL REFERENCES diem_den(diem_den_id),
    ten              TEXT NOT NULL,
    loai             TEXT NOT NULL CHECK (loai IN ('mon_chinh','an_vat','do_uong','dac_san_mang_ve')),
    mo_ta            TEXT NOT NULL,
    goi_y_noi_an     TEXT,                              -- khu vực, loại hình quán (không ghi tên quán cụ thể)
    UNIQUE (diem_den_id, ten)
);

-- Khu vực lưu trú gợi ý (không ghi tên khách sạn và giá phòng cụ thể)
CREATE TABLE luu_tru (
    luu_tru_id       INTEGER PRIMARY KEY,
    diem_den_id      INTEGER NOT NULL REFERENCES diem_den(diem_den_id),
    khu_vuc          TEXT NOT NULL,
    loai_hinh        TEXT NOT NULL,                     -- khách sạn, homestay, resort, hostel...
    phu_hop          TEXT NOT NULL,                     -- gia đình, cặp đôi, nhóm bạn, đi một mình
    muc_gia          INTEGER NOT NULL CHECK (muc_gia BETWEEN 1 AND 3),
    mo_ta            TEXT NOT NULL
);

-- Mức độ phù hợp theo tháng (12 dòng cho mỗi điểm đến)
CREATE TABLE thang_du_lich (
    diem_den_id      INTEGER NOT NULL REFERENCES diem_den(diem_den_id),
    thang            INTEGER NOT NULL CHECK (thang BETWEEN 1 AND 12),
    muc_do           INTEGER NOT NULL CHECK (muc_do BETWEEN 1 AND 3), -- 3 rất nên đi, 2 đi được, 1 không khuyến khích
    ghi_chu          TEXT,
    PRIMARY KEY (diem_den_id, thang)
);

-- Tên gọi khác để nhận diện điểm đến trong câu hỏi (Sài Gòn, Tokyo...)
CREATE TABLE ten_goi_khac (
    ten_goi_khac_id  INTEGER PRIMARY KEY,
    diem_den_id      INTEGER NOT NULL REFERENCES diem_den(diem_den_id),
    cach_goi         TEXT NOT NULL,
    UNIQUE (cach_goi)
);

-- Tài liệu văn bản cho RAG (mô tả điểm đến, địa điểm, kinh nghiệm)
CREATE TABLE tai_lieu (
    tai_lieu_id      INTEGER PRIMARY KEY,
    diem_den_id      INTEGER REFERENCES diem_den(diem_den_id),
    loai             TEXT NOT NULL CHECK (loai IN ('tong_quan','dia_diem','kinh_nghiem','am_thuc','luu_tru','tinh_thanh')),
    tieu_de          TEXT NOT NULL,
    noi_dung         TEXT NOT NULL,
    nguon_id         INTEGER NOT NULL REFERENCES nguon_du_lieu(nguon_id),
    nguon_url        TEXT
);

-- 34 tỉnh, thành phố sau sáp nhập 01/07/2025 (Nghị quyết 202/2025/QH15); điểm đến vẫn tổ chức theo tên quen thuộc
CREATE TABLE tinh_thanh (
    tinh_id          INTEGER PRIMARY KEY,
    ten              TEXT NOT NULL UNIQUE,
    loai             TEXT NOT NULL CHECK (loai IN ('tinh','thanh_pho')),
    gom_tinh_cu      TEXT,                              -- các tỉnh cũ gộp thêm, cách nhau dấu phẩy; trống nếu không sáp nhập
    vung             TEXT NOT NULL,
    dac_diem         TEXT NOT NULL,
    khi_hau          TEXT NOT NULL,
    diem_noi_bat     TEXT NOT NULL,
    mon_nen_thu      TEXT NOT NULL,
    nguon_id         INTEGER NOT NULL REFERENCES nguon_du_lieu(nguon_id)
);
-- Điểm đến nào thuộc tỉnh mới nào
CREATE TABLE tinh_thanh_diem_den (
    tinh_id          INTEGER NOT NULL REFERENCES tinh_thanh(tinh_id),
    diem_den_id      INTEGER NOT NULL REFERENCES diem_den(diem_den_id),
    PRIMARY KEY (tinh_id, diem_den_id),
    UNIQUE (diem_den_id)
);
-- Tọa độ gần đúng của điểm đến trong nước: tìm điểm đến lân cận (khoảng cách đường chim bay)
CREATE TABLE toa_do_diem_den (
    diem_den_id      INTEGER PRIMARY KEY REFERENCES diem_den(diem_den_id),
    vi_do            REAL NOT NULL CHECK (vi_do BETWEEN 8 AND 24),
    kinh_do          REAL NOT NULL CHECK (kinh_do BETWEEN 102 AND 110)
);
-- Khí hậu chung và thời điểm nên đi của 7 vùng
CREATE TABLE vung_khi_hau (
    vung_id          INTEGER PRIMARY KEY,
    ten              TEXT NOT NULL UNIQUE,
    khi_hau          TEXT NOT NULL,
    thoi_diem        TEXT NOT NULL
);

-- Nhật ký hội thoại (dùng lại từ tuần 3)
-- Cơ sở tham khảo từ Wikivoyage listings (bản xuất 2016, CC BY-SA 3.0): nhà hàng, quán bar, khách sạn, cửa hàng,
-- tour, lặn biển, spa, điểm tham quan khác. Giữ nguyên địa chỉ, điện thoại, giờ mở cửa, giá như trên Wikivoyage;
-- ngay_cap_nhat là ngày sửa cuối của mục đó trên Wikivoyage, thông tin có thể đã thay đổi.
CREATE TABLE co_so_tham_khao (
    co_so_id         INTEGER PRIMARY KEY,
    diem_den_id      INTEGER NOT NULL REFERENCES diem_den(diem_den_id),
    loai             TEXT NOT NULL CHECK (loai IN ('an_uong','do_uong','luu_tru','mua_sam','hoat_dong','tham_quan','khac')),
    ten              TEXT NOT NULL,
    khu_vuc          TEXT,
    dia_chi          TEXT,
    chi_duong        TEXT,
    dien_thoai       TEXT,
    gio_mo_cua       TEXT,
    gia              TEXT,
    website          TEXT,
    mo_ta            TEXT,
    ngay_cap_nhat    TEXT,
    nguon_id         INTEGER NOT NULL REFERENCES nguon_du_lieu(nguon_id),
    nguon_url        TEXT NOT NULL
);
CREATE INDEX ix_co_so_diem_den ON co_so_tham_khao(diem_den_id, loai);

-- Số gọi khẩn cấp theo quốc gia. Nguồn ở cột nguon_url, đối chiếu ngày ngay_kiem_tra.
CREATE TABLE so_khan_cap (
    quoc_gia          TEXT PRIMARY KEY,
    canh_sat          TEXT NOT NULL,
    cap_cuu           TEXT NOT NULL,
    cuu_hoa           TEXT NOT NULL,
    canh_sat_du_lich  TEXT,
    ghi_chu           TEXT,
    ngay_kiem_tra     TEXT NOT NULL,
    nguon_url         TEXT NOT NULL
);

-- Nơi khách tìm đến khi gặp sự cố: bệnh viện, công an, cơ quan đại diện ngoại giao.
-- Chủ yếu lấy từ OpenStreetMap nên cả bảng phát hành theo giấy phép ODbL 1.0 (xem DATA_LICENSE.md).
-- Chỉ ghi điện thoại khi hai nguồn khớp nhau; cột trống nghĩa là chưa đối chiếu được, không được đoán.
CREATE TABLE co_so_ho_tro (
    ho_tro_id       INTEGER PRIMARY KEY,
    loai            TEXT NOT NULL CHECK (loai IN ('benh_vien','cong_an','dai_su_quan','lanh_su_quan','van_phong')),
    diem_den_id     INTEGER REFERENCES diem_den(diem_den_id),
    quoc_gia        TEXT NOT NULL,      -- nước nơi cơ sở đặt trụ sở
    nuoc_dai_dien   TEXT,               -- chỉ dùng cho cơ quan đại diện: nước mà cơ quan đó đại diện
    ten             TEXT NOT NULL,
    ten_ban_dia     TEXT,               -- tên bằng chữ địa phương, để đưa cho lái xe
    dia_chi         TEXT,
    dien_thoai      TEXT,
    website         TEXT,
    vi_do           REAL,
    kinh_do         REAL,
    khoang_cach_km  REAL,               -- đường chim bay tới tọa độ của điểm đến
    ghi_chu         TEXT,
    ngay_kiem_tra   TEXT NOT NULL,
    nguon_id        INTEGER NOT NULL REFERENCES nguon_du_lieu(nguon_id),
    nguon_url       TEXT NOT NULL
);
CREATE INDEX idx_co_so_ho_tro ON co_so_ho_tro(diem_den_id, loai);

-- Quán ăn, quán cà phê, quán bar, tiệm bánh trong nước, lấy từ OpenStreetMap (bản xuất của HOT ngày 01/12/2026) nên phát hành theo ODbL 1.0.
-- Chỉ có tên, địa chỉ, tọa độ: không có giá, giờ mở cửa, đánh giá. Địa chỉ bắt đầu bằng "gần" là suy từ con đường gần nhất (trong 60 m).
CREATE TABLE quan_an (
    quan_an_id     INTEGER PRIMARY KEY,
    ten            TEXT NOT NULL,
    loai           TEXT NOT NULL CHECK (loai IN ('quan_an','ca_phe','do_an_nhanh','banh','bar')),
    mon            TEXT,               -- loại món ghi trên OpenStreetMap, ví dụ: lẩu, nướng, chay
    dia_chi        TEXT,
    co_so_nha      INTEGER NOT NULL CHECK (co_so_nha IN (0, 1)),
    duong          TEXT,
    phuong_xa      TEXT NOT NULL,      -- đơn vị hiện nay (sau 01/07/2025)
    tinh           TEXT NOT NULL,
    phuong_xa_cu   TEXT,               -- đơn vị trước 01/07/2025: nhiều người vẫn gọi theo tên cũ
    quan_huyen_cu  TEXT NOT NULL,
    vi_do          REAL NOT NULL,
    kinh_do        REAL NOT NULL
);

-- Tên khu vực khách có thể hỏi: quận, huyện, phường, xã cũ và mới, khu đô thị, chợ, hồ, bến xe, trường học. Tọa độ là điểm giữa khu vực.
CREATE TABLE khu_vuc (
    khu_vuc_id  INTEGER PRIMARY KEY,
    ten         TEXT NOT NULL,
    loai        TEXT NOT NULL CHECK (loai IN ('quan_huyen_cu','phuong_xa','phuong_xa_cu','khu','dia_danh')),
    cap         TEXT,                  -- quận, huyện, thị xã, thành phố, phường, xã, thị trấn, đặc khu
    thuoc       TEXT,                  -- quận, huyện cũ chứa phường, xã cũ, khu, địa danh
    tinh        TEXT NOT NULL,
    vi_do       REAL NOT NULL,
    kinh_do     REAL NOT NULL,
    so_quan     INTEGER NOT NULL       -- số quán trong khu vực (khu, địa danh: trong 1,5 km)
);

CREATE TABLE chat_sessions (
    session_id   INTEGER PRIMARY KEY,
    started_at   TEXT NOT NULL,
    channel      TEXT NOT NULL DEFAULT 'web'
);
CREATE TABLE chat_messages (
    message_id   INTEGER PRIMARY KEY,
    session_id   INTEGER NOT NULL REFERENCES chat_sessions(session_id),
    role         TEXT NOT NULL CHECK (role IN ('user','assistant')),
    content      TEXT NOT NULL,
    intent       TEXT,
    is_answered  INTEGER NOT NULL DEFAULT 1 CHECK (is_answered IN (0,1)),
    created_at   TEXT NOT NULL
);
-- Thống kê token và chi phí ước tính của từng lượt gọi LLM
CREATE TABLE llm_usage (
    usage_id           INTEGER PRIMARY KEY,
    session_id         INTEGER,
    created_at         TEXT NOT NULL,
    model              TEXT NOT NULL,
    prompt_tokens      INTEGER NOT NULL CHECK (prompt_tokens >= 0),
    completion_tokens  INTEGER NOT NULL CHECK (completion_tokens >= 0),
    cost_usd           REAL NOT NULL CHECK (cost_usd >= 0),
    guard_retry        INTEGER NOT NULL DEFAULT 0 CHECK (guard_retry IN (0,1))
);

CREATE INDEX ix_dia_diem_dd ON dia_diem(diem_den_id, uu_tien);
CREATE INDEX ix_mon_an_dd ON mon_an(diem_den_id);
CREATE INDEX ix_luu_tru_dd ON luu_tru(diem_den_id);
CREATE INDEX ix_thang ON thang_du_lich(thang, muc_do);
CREATE INDEX ix_msg_session ON chat_messages(session_id);

-- Điểm đến rất nên đi theo từng tháng
CREATE VIEW v_thang_nen_di AS
SELECT t.thang, d.ten, d.quoc_gia, d.pham_vi, d.loai_hinh, t.ghi_chu
FROM thang_du_lich t JOIN diem_den d ON d.diem_den_id = t.diem_den_id
WHERE t.muc_do = 3;
