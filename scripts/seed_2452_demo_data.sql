-- SE310_NCKHSV / Seed dữ liệu demo cho toàn bộ giao diện (nhóm, đề tài, đề cương, Kanban, hội đồng, lịch bảo vệ, hồ sơ).
-- CHỈ CHẠY TRÊN DATABASE LOCAL/TEST.
--
-- Chạy SAU scripts/seed_2452_demo.sql (cần tài khoản 2452..., 24... và "Đợt thử nghiệm NCKH 2026-2027").
-- Chạy lại nhiều lần an toàn: đề tài nhận diện theo tiền tố [DEMO-nn] trong tên, dữ liệu con chỉ thêm khi đề tài mới được tạo.
--
-- Nội dung (mật khẩu mọi tài khoản vẫn là Pass@123):
--  * Thêm 22 sinh viên 24520021..24520042 (đủ lập nhóm cho mọi bước) và 1 sinh viên bị khóa 24520099.
--  * 21 đề tài có nhóm, GVHD (và GVPB nếu có) ở đủ các bước vòng đời, cộng 2 đề tài GV đăng chưa có nhóm:
--      DEMO-01  DangThucHien  Kanban đầy đủ: milestone, 4 sprint (đã kết thúc, đang chạy, chưa bắt đầu, sprint lẻ), task đủ 4 cột, 1 task quá hạn, bình luận (có 1 bị ẩn)
--      DEMO-02  DangThucHien  không có sprint đang chạy, có task quá hạn (cho K07 thấy cảnh báo)
--      DEMO-03  DangThucHien  milestone đã chốt, hầu hết task hoàn thành
--      DEMO-04  ChoXacNhanThucHien  chưa ai xác nhận        DEMO-05  ChoXacNhanThucHien  chủ nhiệm đã xác nhận
--      DEMO-06  ChoKhoaXacNhanDeCuong  GVPB chấm Không đạt (thử "Cho nộp mới một lần")
--      DEMO-07  ChoKhoaXacNhanDeCuong  GVPB Đạt sau 1 lần yêu cầu sửa (2 phiên bản đề cương)
--      DEMO-08  ChoPhanBien   DEMO-09  ChoPhanCongGVPB   DEMO-10  ChoGVHDKiemTra
--      DEMO-11  ChoGVHD   DEMO-12/13  ChoKhoa   DEMO-14  CanSuaDeXuat   DEMO-15  ChoNopDeCuong   DEMO-16  DeCuongCanSua
--      DEMO-17..19  DuDieuKienBaoVe   DEMO-20  HoanTat (đã lưu trữ, nghiệm thu Đạt)   DEMO-21  LuuTru (nghiệm thu Không đạt, thiếu source code)
--      DEMO-22/23  GVDang (giảng viên đăng, chưa có nhóm)   DEMO-24  HoanTat thuộc đợt cũ (thử bộ lọc theo đợt)
--  * Đề cương dùng LIÊN KẾT (không cần file trong MinIO) nên "Mở liên kết" chạy ngay.
--  * 2 hội đồng, 4 lịch bảo vệ (1 dự kiến, 1 chính thức kèm yêu cầu đổi lịch chờ Khoa và 1 yêu cầu đã bị từ chối, 2 lịch đã bảo vệ),
--    DEMO-19 chưa có lịch: xếp vào Hội đồng 1, phòng A101, 08:00 ngày mai để thử cảnh báo trùng phòng/Hội đồng với lịch dự kiến của DEMO-17.
--  * Thông báo chưa đọc và nhật ký hệ thống trong 7 ngày gần đây.
--  * Cập nhật danh mục hồ sơ bắt buộc của đợt thử nghiệm sang DeCuong/BaoCaoCuoiKy/SourceCode (cùng quy ước loại tài liệu mà hệ thống đang dùng).
--
-- Cách chạy (PowerShell, tại thư mục gốc dự án):
--   docker cp "scripts/seed_2452_demo_data.sql" nckh-postgres:/tmp/seed_2452_demo_data.sql
--   docker exec -e PGCLIENTENCODING=UTF8 nckh-postgres psql -U postgres_user -d nckh_management -v ON_ERROR_STOP=1 -f /tmp/seed_2452_demo_data.sql

CREATE EXTENSION IF NOT EXISTS pgcrypto;

BEGIN;

-- ---------------------------------------------------------------------------------------------------------------
-- 0. Hàm hỗ trợ (chỉ tồn tại trong phiên chạy này)
-- ---------------------------------------------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION pg_temp.uid(p_maso text) RETURNS integer LANGUAGE sql STABLE AS
$$ SELECT manguoidung FROM nguoidung WHERE maso = p_maso $$;

CREATE OR REPLACE FUNCTION pg_temp.tid(p_code text) RETURNS integer LANGUAGE sql STABLE AS
$$ SELECT madetai FROM detai WHERE tendetai LIKE '[' || p_code || ']%' ORDER BY madetai LIMIT 1 $$;

CREATE OR REPLACE FUNCTION pg_temp.mk_phase(p_topic int, p_name text, p_type text, p_state text,
    p_start timestamptz, p_end timestamptz, p_parent int, p_user int) RETURNS integer LANGUAGE sql AS
$$ INSERT INTO giaidoan (madetai, tengiaidoan, loaigiaidoan, ngaybatdau, ngayketthuc, manguoitao, ngaytao, magiaidoancha, trangthai)
   VALUES (p_topic, p_name, p_type, p_start, p_end, p_user, p_start, p_parent, p_state) RETURNING magiaidoan $$;

CREATE OR REPLACE FUNCTION pg_temp.mk_task(p_sprint int, p_title text, p_desc text, p_state text,
    p_assignee int, p_due timestamptz, p_creator int) RETURNS integer LANGUAGE sql AS
$$ INSERT INTO congviec (magiaidoan, manguoinhan, tieude, mota, trangthai, hanchot, manguoitao, ngaytao, ngaycapnhat)
   VALUES (p_sprint, p_assignee, p_title, p_desc, p_state, p_due, p_creator, now() - interval '5 days', now() - interval '1 day')
   RETURNING macongviec $$;

CREATE OR REPLACE FUNCTION pg_temp.mk_comment(p_topic int, p_task int, p_user int, p_text text,
    p_hidden_by int, p_reason text) RETURNS integer LANGUAGE sql AS
$$ INSERT INTO binhluan (madetai, manguoiviet, macongviec, noidung, daan, manguoian, lydoan, ngaytao)
   VALUES (p_topic, p_user, p_task, p_text, p_hidden_by IS NOT NULL, p_hidden_by, p_reason, now() - interval '1 day')
   RETURNING mabinhluan $$;

-- ---------------------------------------------------------------------------------------------------------------
-- 1. Tài khoản bổ sung
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO nguoidung (maso, hoten, email, password_hash, vairohethong, khoa, dakhoa, daxoa, ngaytao)
SELECT v.maso, v.hoten, v.maso || '@example.edu.vn', crypt('Pass@123', gen_salt('bf', 10)), 'SinhVien',
       'Khoa Công nghệ phần mềm', v.khoa, false, now()
FROM (VALUES
    ('24520021', 'Nguyễn Hoài Thương', false), ('24520022', 'Lê Quốc Bảo', false),
    ('24520023', 'Trần Diệu Linh', false),     ('24520024', 'Phạm Minh Tuấn', false),
    ('24520025', 'Võ Thanh Hằng', false),      ('24520026', 'Đặng Gia Huy', false),
    ('24520027', 'Bùi Ngọc Ánh', false),       ('24520028', 'Hoàng Đức Anh', false),
    ('24520029', 'Ngô Thu Trang', false),      ('24520030', 'Đỗ Văn Thịnh', false),
    ('24520031', 'Phan Khánh Vy', false),      ('24520032', 'Trương Quốc Việt', false),
    ('24520033', 'Lâm Thảo Nguyên', false),    ('24520034', 'Huỳnh Minh Khôi', false),
    ('24520035', 'Vương Bảo Châu', false),     ('24520036', 'Tô Anh Dũng', false),
    ('24520037', 'Đoàn Mai Anh', false),       ('24520038', 'Lương Hữu Phước', false),
    ('24520039', 'Quách Ngọc Mai', false),     ('24520040', 'Từ Gia Bảo', false),
    ('24520041', 'Châu Thùy Dương', false),    ('24520042', 'Nghiêm Xuân Bách', false),
    ('24520099', 'Sinh viên bị khóa (demo)', true)
) AS v(maso, hoten, khoa)
ON CONFLICT DO NOTHING;

-- ---------------------------------------------------------------------------------------------------------------
-- 2. Đợt cũ đã kết thúc (để thử bộ lọc theo đợt) + cập nhật danh mục hồ sơ bắt buộc của đợt thử nghiệm
-- ---------------------------------------------------------------------------------------------------------------
DO $round$
DECLARE
    v_round int;
    v_old   int;
    v_admin int := pg_temp.uid('240000000001');
BEGIN
    SELECT madot INTO v_round FROM dotdangky WHERE tendot = 'Đợt thử nghiệm NCKH 2026-2027' AND daxoa = false ORDER BY madot LIMIT 1;
    IF v_round IS NULL OR v_admin IS NULL THEN
        RAISE EXCEPTION 'Thiếu "Đợt thử nghiệm NCKH 2026-2027" hoặc tài khoản admin. Hãy chạy scripts/seed_2452_demo.sql trước.';
    END IF;

    -- Hệ thống đang dùng loại tài liệu DeCuong / BaoCaoCuoiKy; đổi danh mục cũ DE_CUONG... nếu còn là giá trị mặc định.
    UPDATE cauhinhdot SET danhmuchosobatbuoc = '["DeCuong","BaoCaoCuoiKy","SourceCode"]'::jsonb
    WHERE madot = v_round AND danhmuchosobatbuoc = '["DE_CUONG","BAO_CAO_CUOI_KY","SOURCE_CODE"]'::jsonb;

    SELECT madot INTO v_old FROM dotdangky WHERE tendot = 'Đợt thử nghiệm NCKH 2025-2026' AND daxoa = false ORDER BY madot LIMIT 1;
    IF v_old IS NULL THEN
        INSERT INTO dotdangky (tendot, ngaybatdau, ngayketthuc, trangthai, dakhoacauhinh, manguoitao, ngaytao, ngaykichhoat, thutukichhoat, daxoa)
        VALUES ('Đợt thử nghiệm NCKH 2025-2026',
                make_timestamptz(2025, 11, 1, 0, 0, 0, 'Asia/Ho_Chi_Minh'), make_timestamptz(2026, 4, 30, 23, 59, 0, 'Asia/Ho_Chi_Minh'),
                'KetThuc', true, v_admin, make_timestamptz(2025, 10, 20, 8, 0, 0, 'Asia/Ho_Chi_Minh'),
                make_timestamptz(2025, 10, 25, 8, 0, 0, 'Asia/Ho_Chi_Minh'),
                (SELECT COALESCE(MAX(thutukichhoat), 0) + 1 FROM dotdangky), false)
        RETURNING madot INTO v_old;

        INSERT INTO cauhinhdot (madot, sotvtoithieu, sotvtoida, dieukientinchi, sodetaitoidagvhd, nguongtrunglapcanhbao,
                                nguongtrunglapchan, solannoplaibaocao, sovongsuadecuong, sotvhoidongtoithieu,
                                nguongchenhlechdiem, solanbaovelaitoida, solangiahanhoso, sodotcamdangky, batbaocaogiuaky,
                                chophepboquabuockanban, trongsogvhd, trongsogvpb, trongsohoidong, diemdat, thangxeploai,
                                danhmuchosobatbuoc, ngaytao)
        VALUES (v_old, 2, 4, 30, 5, 50, 80, 2, 2, 3, 2, 1, 1, 1, true, false, 30, 30, 40, 5,
                '[{"ten":"Không đạt","tu":0,"den":5},{"ten":"Đạt","tu":5,"den":7},{"ten":"Khá","tu":7,"den":8.5},{"ten":"Giỏi","tu":8.5,"den":10}]'::jsonb,
                '["DeCuong","BaoCaoCuoiKy","SourceCode"]'::jsonb, now());

        INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet)
        SELECT v_old, thutu, tentieuchi, trongso, nguongdiemliet FROM tieuchirubric WHERE madot = v_round;

        -- Mốc của đợt cũ: lùi đúng một năm so với đợt thử nghiệm.
        INSERT INTO mocthoigian (madot, loaimoc, tenmoc, thoigianbatdau, hanchot, batbuoc)
        SELECT v_old, loaimoc, tenmoc, thoigianbatdau - interval '1 year', hanchot - interval '1 year', batbuoc
        FROM mocthoigian WHERE madot = v_round
        ON CONFLICT (madot, loaimoc) DO NOTHING;
    END IF;
END $round$;

-- ---------------------------------------------------------------------------------------------------------------
-- 3. Nhóm, đề tài, GVHD/GVPB, đề cương (liên kết) và kết quả duyệt theo từng bước vòng đời
-- ---------------------------------------------------------------------------------------------------------------
DO $topics$
DECLARE
    v_round  int;
    v_old    int;
    v_khoa   int := pg_temp.uid('240000000101');
    v_now    timestamptz := now();
    s        record;
    v_title  text;
    v_topic  int;
    v_group  int;
    v_leader int;
    v_member int;
    v_gvhd   int;
    v_gvpb   int;
    v_round_of int;
    v_doc1   int;
    v_doc2   int;
    v_doc    int;
    v_has_outline boolean;
    v_started boolean;
    v_locked boolean;
BEGIN
    SELECT madot INTO v_round FROM dotdangky WHERE tendot = 'Đợt thử nghiệm NCKH 2026-2027' AND daxoa = false ORDER BY madot LIMIT 1;
    SELECT madot INTO v_old   FROM dotdangky WHERE tendot = 'Đợt thử nghiệm NCKH 2025-2026' AND daxoa = false ORDER BY madot LIMIT 1;
    IF v_khoa IS NULL THEN RAISE EXCEPTION 'Thiếu tài khoản Khoa 240000000101.'; END IF;

    FOR s IN SELECT * FROM (VALUES
        ('DEMO-01', 'Hệ thống gợi ý lộ trình học tập cá nhân hóa bằng mô hình ngôn ngữ lớn',   'DangThucHien',          '24520001', '24520002', '240000001001', '240000001002', 'SV_DeXuat'),
        ('DEMO-02', 'Nền tảng phát hiện bất thường giao dịch tài chính thời gian thực',         'DangThucHien',          '24520003', '24520004', '240000001001', '240000001003', 'SV_DeXuat'),
        ('DEMO-03', 'Ứng dụng thị giác máy tính kiểm định chất lượng linh kiện bán dẫn',        'DangThucHien',          '24520005', '24520006', '240000001002', '240000001004', 'SV_DeXuat'),
        ('DEMO-04', 'Khung phân tích bảo mật tự động cho hợp đồng thông minh Ethereum',         'ChoXacNhanThucHien',    '24520007', '24520008', '240000001003', '240000001005', 'SV_DeXuat'),
        ('DEMO-05', 'Hệ thống hỗ trợ chẩn đoán sớm bệnh lý võng mạc bằng học sâu',              'ChoXacNhanThucHien',    '24520009', '24520010', '240000001004', '240000001006', 'SV_DeXuat'),
        ('DEMO-06', 'Tối ưu hóa điều phối tài nguyên đám mây lai bằng học tăng cường',          'ChoKhoaXacNhanDeCuong', '24520011', '24520012', '240000001005', '240000001007', 'SV_DeXuat'),
        ('DEMO-07', 'Chatbot hỗ trợ tư vấn tuyển sinh dựa trên truy xuất tăng cường',           'ChoKhoaXacNhanDeCuong', '24520013', '24520014', '240000001006', '240000001008', 'SV_DeXuat'),
        ('DEMO-08', 'Hệ thống điểm danh bằng nhận diện khuôn mặt cho lớp học',                  'ChoPhanBien',           '24520015', '24520016', '240000001007', '240000001001', 'SV_DeXuat'),
        ('DEMO-09', 'Ứng dụng di động theo dõi chi tiêu cá nhân tích hợp trợ lý AI',            'ChoPhanCongGVPB',       '24520017', '24520018', '240000001008', NULL,           'SV_DeXuat'),
        ('DEMO-10', 'Nền tảng quản lý phòng thí nghiệm và thiết bị dùng chung',                 'ChoGVHDKiemTra',        '24520019', '24520020', '240000001001', NULL,           'SV_DeXuat'),
        ('DEMO-11', 'Công cụ tự động sinh kiểm thử từ đặc tả yêu cầu',                          'ChoGVHD',               '24520021', '24520022', '240000001001', NULL,           'SV_DeXuat'),
        ('DEMO-12', 'Hệ thống giám sát chất lượng không khí bằng cảm biến IoT',                 'ChoKhoa',               '24520023', '24520024', '240000001002', NULL,           'GV_DeXuat'),
        ('DEMO-13', 'Phân tích cảm xúc bình luận tiếng Việt trên mạng xã hội',                  'ChoKhoa',               '24520025', '24520026', '240000001003', NULL,           'SV_DeXuat'),
        ('DEMO-14', 'Hệ thống đề xuất sách cho thư viện số của trường',                         'CanSuaDeXuat',          '24520027', '24520028', '240000001004', NULL,           'SV_DeXuat'),
        ('DEMO-15', 'Nền tảng thi trực tuyến chống gian lận bằng giám sát hành vi',             'ChoNopDeCuong',         '24520029', '24520030', '240000001005', NULL,           'SV_DeXuat'),
        ('DEMO-16', 'Hệ thống dự báo nhu cầu năng lượng cho tòa nhà thông minh',                'DeCuongCanSua',         '24520031', '24520032', '240000001006', '240000001007', 'SV_DeXuat'),
        ('DEMO-17', 'Giải pháp tối ưu hóa chuỗi cung ứng lạnh bằng thuật toán di truyền',       'DuDieuKienBaoVe',       '24520033', '24520034', '240000001001', '240000001003', 'SV_DeXuat'),
        ('DEMO-18', 'Hệ thống nhận dạng ký hiệu tay hỗ trợ người khiếm thính',                  'DuDieuKienBaoVe',       '24520035', '24520036', '240000001002', '240000001004', 'SV_DeXuat'),
        ('DEMO-19', 'Nền tảng học liên kết bảo vệ quyền riêng tư dữ liệu y tế',                 'DuDieuKienBaoVe',       '24520037', '24520038', '240000001003', '240000001005', 'SV_DeXuat'),
        ('DEMO-20', 'Ứng dụng blockchain xác thực văn bằng chứng chỉ',                          'HoanTat',               '24520039', '24520040', '240000001004', '240000001006', 'SV_DeXuat'),
        ('DEMO-21', 'Hệ thống gợi ý việc làm theo năng lực dựa trên đồ thị tri thức',           'LuuTru',                '24520041', '24520042', '240000001005', '240000001007', 'SV_DeXuat')
    ) AS t(code, title, status, leader, member, gvhd, gvpb, src)
    LOOP
        v_title  := '[' || s.code || '] ' || s.title;
        SELECT madetai INTO v_topic FROM detai WHERE madot = v_round AND tendetai = v_title;
        CONTINUE WHEN v_topic IS NOT NULL;

        v_leader := pg_temp.uid(s.leader);
        v_member := pg_temp.uid(s.member);
        v_gvhd   := pg_temp.uid(s.gvhd);
        v_gvpb   := pg_temp.uid(s.gvpb);
        IF v_leader IS NULL OR v_member IS NULL OR v_gvhd IS NULL THEN
            RAISE EXCEPTION 'Thiếu tài khoản cho %: % / % / %', s.code, s.leader, s.member, s.gvhd;
        END IF;

        v_locked  := s.status IN ('ChoNopDeCuong', 'ChoGVHDKiemTra', 'DeCuongCanSua', 'ChoPhanCongGVPB', 'ChoPhanBien',
                                  'ChoKhoaXacNhanDeCuong', 'ChoXacNhanThucHien', 'DangThucHien', 'DuDieuKienBaoVe', 'HoanTat', 'LuuTru');
        v_started := s.status IN ('DangThucHien', 'DuDieuKienBaoVe', 'HoanTat', 'LuuTru');

        -- Nhóm 2 người: chủ nhiệm và thành viên đã vào nhóm.
        INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_round, v_leader, false, v_now - interval '25 days')
        RETURNING manhom INTO v_group;
        INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
        VALUES (v_group, v_round, v_leader, 'DaVao', v_now - interval '25 days', v_now - interval '25 days', v_leader),
               (v_group, v_round, v_member, 'DaVao', v_now - interval '25 days', v_now - interval '24 days', v_leader);

        INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai, khoanhomvagvhd, khoatendetai,
                           ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien, daluutru, ngayluutru,
                           diemtong, xeploai, ngaycongbo, ngaytao, ngaycapnhat)
        VALUES (v_round, v_title,
                'Đề tài demo ' || s.code || ': ' || s.title || '. Dữ liệu mẫu phục vụ báo cáo hệ thống.',
                'Xây dựng và đánh giá hệ thống đạt các chỉ số mục tiêu của đề tài trong thời gian thực hiện của đợt.',
                s.src, CASE WHEN s.src = 'GV_DeXuat' THEN v_gvhd ELSE v_leader END, s.status, v_locked, v_started,
                CASE WHEN s.status IN ('GVDang', 'NhapDeXuat', 'ChoGVHD') THEN NULL ELSE v_now - interval '20 days' END,
                CASE WHEN v_started THEN v_now - interval '10 days'
                     WHEN s.code = 'DEMO-05' THEN v_now - interval '1 day' END,
                CASE WHEN v_started THEN v_now - interval '10 days' END,
                s.status IN ('HoanTat', 'LuuTru'),
                CASE WHEN s.status IN ('HoanTat', 'LuuTru') THEN v_now - interval '5 days' END,
                CASE WHEN s.status = 'HoanTat' THEN 8.50 END,
                CASE WHEN s.status = 'HoanTat' THEN 'Giỏi' END,
                CASE WHEN s.status = 'HoanTat' THEN v_now - interval '4 days' END,
                v_now - interval '25 days', v_now - interval '1 day')
        RETURNING madetai INTO v_topic;
        UPDATE nhomsinhvien SET madetai = v_topic WHERE manhom = v_group;

        INSERT INTO phienbandetai (madetai, sophienban, tendetai, mota, muctieu, manguoisua, ngaysua, tyletrunglapcaonhat)
        VALUES (v_topic, 1, v_title, 'Bản đề xuất ban đầu.', 'Mục tiêu theo đề xuất.', v_leader, v_now - interval '25 days',
                (ARRAY[8.5, 12.0, 18.5, 22.0, 9.0])[1 + (v_topic % 5)]);

        IF s.status <> 'GVDang' THEN
            INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
            VALUES (v_topic, v_gvhd, 'GVHD', 'HuongDan', v_khoa, v_now - interval '22 days');
        END IF;
        IF v_gvpb IS NOT NULL THEN
            INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
            VALUES (v_topic, v_gvpb, 'GVPB', 'PhanBienDeCuong', v_khoa, v_now - interval '12 days');
        END IF;

        -- Đề cương dạng liên kết (không cần file trong MinIO) từ bước chờ GVHD kiểm tra trở đi.
        v_has_outline := s.status IN ('ChoGVHDKiemTra', 'DeCuongCanSua', 'ChoPhanCongGVPB', 'ChoPhanBien', 'ChoKhoaXacNhanDeCuong',
                                      'ChoXacNhanThucHien', 'DangThucHien', 'DuDieuKienBaoVe', 'HoanTat', 'LuuTru');
        IF v_has_outline THEN
            INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
            VALUES (v_topic, v_leader, 'DeCuong', 'LienKet', 'https://github.com/demo-nhom/' || lower(s.code) || '-de-cuong', 1, 'DaNop', false,
                    jsonb_build_object('url', 'https://github.com/demo-nhom/' || lower(s.code) || '-de-cuong', 'loai', 'DriveGit', 'nguoiNop', v_leader),
                    'Đề cương mẫu (liên kết).', v_now - interval '18 days')
            RETURNING matailieu INTO v_doc1;
            v_doc := v_doc1;

            -- GVHD kiểm tra: Đạt (đã chuyển phản biện) trừ các đề tài đang chờ GVHD.
            IF s.status <> 'ChoGVHDKiemTra' THEN
                INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
                VALUES (v_doc1, v_gvhd, 'GVHDKiemTra', 1, 'Dat', 'Đề cương đúng hướng, chuyển phản biện.', v_now - interval '16 days');
            END IF;

            IF s.code = 'DEMO-07' THEN
                -- GVPB yêu cầu sửa ở vòng 1, nhóm nộp bản 2 và GVPB chấm Đạt ở vòng 2.
                INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
                VALUES (v_doc1, v_gvpb, 'GVPBPhanBien', 1, 'YeuCauSua', 'Cần bổ sung phương pháp đánh giá và kế hoạch thực nghiệm.', v_now - interval '13 days');
                INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop, matailieuthaythe)
                VALUES (v_topic, v_leader, 'DeCuong', 'LienKet', 'https://drive.google.com/drive/folders/demo-07-v2', 2, 'DaNop', false,
                        jsonb_build_object('url', 'https://drive.google.com/drive/folders/demo-07-v2', 'loai', 'DriveGit', 'nguoiNop', v_leader),
                        'Bản sửa sau phản biện.', v_now - interval '9 days', v_doc1)
                RETURNING matailieu INTO v_doc2;
                v_doc := v_doc2;
                INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
                VALUES (v_doc2, v_gvpb, 'GVPBPhanBien', 2, 'Dat', 'Đã bổ sung đầy đủ, đề cương đạt yêu cầu.', v_now - interval '6 days');
            ELSIF s.code = 'DEMO-06' THEN
                INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
                VALUES (v_doc1, v_gvpb, 'GVPBPhanBien', 1, 'KhongDat', 'Phạm vi quá rộng, chưa có tiêu chí đo lường khả thi trong thời gian của đợt.', v_now - interval '7 days');
            ELSIF s.code = 'DEMO-16' THEN
                INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
                VALUES (v_doc1, v_gvpb, 'GVPBPhanBien', 1, 'YeuCauSua', 'Chưa nêu rõ dữ liệu thử nghiệm và cách so sánh với phương pháp hiện có.', v_now - interval '4 days');
            ELSIF s.status IN ('ChoXacNhanThucHien', 'DangThucHien', 'DuDieuKienBaoVe', 'HoanTat', 'LuuTru') THEN
                INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
                VALUES (v_doc1, v_gvpb, 'GVPBPhanBien', 1, 'Dat', 'Nội dung phù hợp, đề cương đạt.', v_now - interval '14 days'),
                       (v_doc1, v_khoa, 'KhoaXacNhan', 1, 'Dat', 'Khoa xác nhận đề cương đạt.', v_now - interval '12 days');
            END IF;
            IF s.code = 'DEMO-07' THEN
                NULL; -- Khoa chưa xác nhận: đề tài đang chờ ở K05.
            END IF;
        END IF;

        -- Tài liệu hồ sơ cuối kỳ (liên kết) để màn hình điều kiện bảo vệ và hồ sơ lưu trữ có dữ liệu.
        IF s.code IN ('DEMO-17', 'DEMO-18', 'DEMO-20', 'DEMO-21') THEN
            INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
            VALUES (v_topic, v_leader, 'BaoCaoCuoiKy', 'LienKet', 'https://drive.google.com/file/d/demo-' || lower(s.code) || '-baocao', 1, 'DaNop', false,
                    jsonb_build_object('url', 'https://drive.google.com/file/d/demo-' || lower(s.code) || '-baocao'), 'Báo cáo cuối kỳ (liên kết).', v_now - interval '8 days');
        END IF;
        IF s.code IN ('DEMO-20') THEN
            INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
            VALUES (v_topic, v_leader, 'SourceCode', 'LienKet', 'https://github.com/demo-nhom/demo-20-source', 1, 'DaNop', false,
                    jsonb_build_object('url', 'https://github.com/demo-nhom/demo-20-source'), 'Mã nguồn (liên kết).', v_now - interval '8 days');
        END IF;

        -- Nghiệm thu và lưu trữ.
        IF s.code = 'DEMO-20' THEN
            INSERT INTO nghiemthu (madetai, lannghiemthu, ketqua, manguoidanhgia, nhanxet, ngaydanhgia, ngaychot)
            VALUES (v_topic, 1, 'Dat', v_khoa, 'Hồ sơ đầy đủ, đề tài đạt yêu cầu nghiệm thu.', v_now - interval '6 days', v_now - interval '5 days');
        ELSIF s.code = 'DEMO-21' THEN
            INSERT INTO nghiemthu (madetai, lannghiemthu, ketqua, manguoidanhgia, lydokhongdat, nguyennhankhongdat, nhanxet, ngaydanhgia, ngaychot)
            VALUES (v_topic, 1, 'KhongDat', v_khoa, 'Hồ sơ lưu trữ thiếu mã nguồn.', 'KhoaNghiemThuKhongDat', 'Cần bổ sung source code.', v_now - interval '6 days', v_now - interval '5 days');
        END IF;
    END LOOP;

    -- Đề tài hoàn tất của đợt cũ (thử bộ lọc theo đợt trong kho lưu trữ).
    IF v_old IS NOT NULL AND NOT EXISTS (SELECT 1 FROM detai WHERE madot = v_old AND tendetai LIKE '[DEMO-24]%') THEN
        v_leader := pg_temp.uid('24520001'); v_member := pg_temp.uid('24520002'); v_gvhd := pg_temp.uid('240000001001');
        INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_old, v_leader, false, v_now - interval '300 days')
        RETURNING manhom INTO v_group;
        INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
        VALUES (v_group, v_old, v_leader, 'DaVao', v_now - interval '300 days', v_now - interval '300 days', v_leader),
               (v_group, v_old, v_member, 'DaVao', v_now - interval '300 days', v_now - interval '299 days', v_leader);
        INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai, khoanhomvagvhd, khoatendetai,
                           ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien, daluutru, ngayluutru, diemtong, xeploai, ngaycongbo, ngaytao, ngaycapnhat)
        VALUES (v_old, '[DEMO-24] Hệ thống tra cứu văn bản quy phạm pháp luật bằng ngữ nghĩa', 'Đề tài đợt trước đã hoàn tất.',
                'Đạt độ chính xác truy xuất trên 85%.', 'SV_DeXuat', v_leader, 'HoanTat', true, true,
                v_now - interval '290 days', v_now - interval '280 days', v_now - interval '280 days', true, v_now - interval '200 days',
                7.80, 'Khá', v_now - interval '201 days', v_now - interval '300 days', v_now - interval '200 days')
        RETURNING madetai INTO v_topic;
        UPDATE nhomsinhvien SET madetai = v_topic WHERE manhom = v_group;
        INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
        VALUES (v_topic, v_gvhd, 'GVHD', 'HuongDan', v_khoa, v_now - interval '295 days');
        INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
        VALUES (v_topic, v_leader, 'DeCuong', 'LienKet', 'https://github.com/demo-nhom/demo-24-de-cuong', 1, 'DaNop', false,
                jsonb_build_object('url', 'https://github.com/demo-nhom/demo-24-de-cuong'), 'Đề cương đợt cũ.', v_now - interval '290 days'),
               (v_topic, v_leader, 'BaoCaoCuoiKy', 'LienKet', 'https://drive.google.com/file/d/demo-24-baocao', 1, 'DaNop', false,
                jsonb_build_object('url', 'https://drive.google.com/file/d/demo-24-baocao'), 'Báo cáo cuối kỳ đợt cũ.', v_now - interval '210 days'),
               (v_topic, v_leader, 'SourceCode', 'LienKet', 'https://github.com/demo-nhom/demo-24-source', 1, 'DaNop', false,
                jsonb_build_object('url', 'https://github.com/demo-nhom/demo-24-source'), 'Mã nguồn đợt cũ.', v_now - interval '210 days');
        INSERT INTO nghiemthu (madetai, lannghiemthu, ketqua, manguoidanhgia, nhanxet, ngaydanhgia, ngaychot)
        VALUES (v_topic, 1, 'Dat', v_khoa, 'Đạt.', v_now - interval '202 days', v_now - interval '201 days');
    END IF;

    -- Hai đề tài giảng viên đăng, chưa có nhóm (để sinh viên thử đăng ký).
    FOR s IN SELECT * FROM (VALUES
        ('DEMO-22', 'Hệ thống chấm bài lập trình tự động có phản hồi gợi ý sửa lỗi',   '240000001002'),
        ('DEMO-23', 'Nền tảng trực quan hóa dữ liệu học tập cho giảng viên',             '240000001003')
    ) AS t(code, title, gv)
    LOOP
        v_title := '[' || s.code || '] ' || s.title;
        CONTINUE WHEN EXISTS (SELECT 1 FROM detai WHERE madot = v_round AND tendetai = v_title);
        v_gvhd := pg_temp.uid(s.gv);
        INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai, ngaytao, ngaycapnhat)
        VALUES (v_round, v_title, 'Đề tài do giảng viên đăng, đang mở cho nhóm sinh viên đăng ký.',
                'Hoàn thiện sản phẩm thử nghiệm và báo cáo đánh giá.', 'GV_DeXuat', v_gvhd, 'GVDang', v_now - interval '15 days', v_now - interval '15 days')
        RETURNING madetai INTO v_topic;
        INSERT INTO phienbandetai (madetai, sophienban, tendetai, mota, muctieu, manguoisua, ngaysua)
        VALUES (v_topic, 1, v_title, 'Bản đăng ban đầu.', 'Mục tiêu theo đề xuất.', v_gvhd, v_now - interval '15 days');
    END LOOP;
END $topics$;

-- ---------------------------------------------------------------------------------------------------------------
-- 4. Kanban: milestone, sprint, task và bình luận cho DEMO-01, DEMO-02, DEMO-03
-- ---------------------------------------------------------------------------------------------------------------
DO $kanban$
DECLARE
    v_now timestamptz := now();
    t int; gv int; a int; b int;
    m1 int; m2 int; s1 int; s2 int; s3 int; s4 int; k int;
BEGIN
    -- DEMO-01: bảng đầy đủ, sprint 2 đang chạy.
    t := pg_temp.tid('DEMO-01');
    IF t IS NOT NULL AND NOT EXISTS (SELECT 1 FROM giaidoan WHERE madetai = t) THEN
        gv := pg_temp.uid('240000001001'); a := pg_temp.uid('24520001'); b := pg_temp.uid('24520002');
        m1 := pg_temp.mk_phase(t, 'Báo cáo giữa kỳ', 'Milestone', 'Mo', v_now - interval '10 days', v_now + interval '25 days', NULL, gv);
        m2 := pg_temp.mk_phase(t, 'Báo cáo cuối kỳ', 'Milestone', 'Mo', v_now + interval '26 days', v_now + interval '70 days', NULL, gv);
        s1 := pg_temp.mk_phase(t, 'Sprint 1: Khảo sát và thiết kế', 'Sprint', 'DaKetThuc', v_now - interval '9 days', v_now - interval '3 days', m1, a);
        s2 := pg_temp.mk_phase(t, 'Sprint 2: Cài đặt lõi hệ thống', 'Sprint', 'DangChay', v_now - interval '2 days', v_now + interval '12 days', m1, a);
        s3 := pg_temp.mk_phase(t, 'Sprint 3: Kiểm thử và hoàn thiện', 'Sprint', 'ChuaBatDau', v_now + interval '13 days', v_now + interval '24 days', m1, a);
        s4 := pg_temp.mk_phase(t, 'Nghiên cứu công nghệ nền', 'Sprint', 'ChuaBatDau', v_now, v_now + interval '20 days', NULL, a);
        PERFORM pg_temp.mk_task(s1, 'Khảo sát các hệ thống gợi ý tương tự', 'Tổng hợp 10 bài báo, lập bảng so sánh.', 'HoanThanh', a, v_now - interval '6 days', a);
        PERFORM pg_temp.mk_task(s1, 'Thiết kế kiến trúc hệ thống', NULL, 'HoanThanh', b, v_now - interval '5 days', a);
        PERFORM pg_temp.mk_task(s1, 'Thiết kế cơ sở dữ liệu', 'ERD, chuẩn hóa 3NF, script tạo bảng.', 'HoanThanh', b, v_now - interval '4 days', a);
        PERFORM pg_temp.mk_task(s1, 'Viết đặc tả yêu cầu', 'Use case và yêu cầu phi chức năng.', 'HoanThanh', a, v_now - interval '4 days', a);
        PERFORM pg_temp.mk_task(s2, 'Cài đặt module đăng nhập', NULL, 'HoanThanh', a, v_now - interval '1 day', a);
        k := pg_temp.mk_task(s2, 'Viết API gợi ý lộ trình học', 'Endpoint trả danh sách lộ trình theo hồ sơ sinh viên.', 'DangLam', a, v_now - interval '1 day', a);
        PERFORM pg_temp.mk_comment(t, k, b, 'Em cần mẫu dữ liệu hồ sơ để thử API, anh gửi giúp.', NULL, NULL);
        PERFORM pg_temp.mk_comment(t, k, gv, 'Nhớ bổ sung kiểm thử cho trường hợp sinh viên chưa có điểm.', NULL, NULL);
        PERFORM pg_temp.mk_comment(t, k, b, 'Bình luận này là ví dụ nội dung bị GVHD ẩn.', gv, 'Nội dung không liên quan đến công việc.');
        PERFORM pg_temp.mk_task(s2, 'Thiết kế mô hình truy xuất ngữ cảnh', 'Chọn embedding và chiến lược chunk.', 'DangLam', b, v_now + interval '3 days', a);
        k := pg_temp.mk_task(s2, 'Báo cáo chương 1 và 2', 'Cơ sở lý thuyết và khảo sát hiện trạng.', 'ChoDuyet', b, v_now + interval '2 days', a);
        PERFORM pg_temp.mk_comment(t, k, b, 'Em đã hoàn thành bản nháp, nhờ thầy xem giúp.', NULL, NULL);
        PERFORM pg_temp.mk_task(s2, 'Dựng giao diện web cho sinh viên', NULL, 'CanLam', NULL, v_now + interval '8 days', a);
        PERFORM pg_temp.mk_task(s2, 'Đánh giá độ chính xác truy xuất', 'Tập kiểm thử 200 câu hỏi.', 'CanLam', a, v_now + interval '10 days', a);
        PERFORM pg_temp.mk_task(s3, 'Viết kịch bản kiểm thử hệ thống', NULL, 'CanLam', a, v_now + interval '16 days', a);
        PERFORM pg_temp.mk_task(s4, 'Tìm hiểu framework điều phối LLM', NULL, 'CanLam', b, v_now + interval '15 days', a);
    END IF;

    -- DEMO-02: không có sprint đang chạy, có task quá hạn.
    t := pg_temp.tid('DEMO-02');
    IF t IS NOT NULL AND NOT EXISTS (SELECT 1 FROM giaidoan WHERE madetai = t) THEN
        gv := pg_temp.uid('240000001001'); a := pg_temp.uid('24520003'); b := pg_temp.uid('24520004');
        m1 := pg_temp.mk_phase(t, 'Báo cáo giữa kỳ', 'Milestone', 'Mo', v_now - interval '14 days', v_now + interval '20 days', NULL, gv);
        s1 := pg_temp.mk_phase(t, 'Sprint 1: Xây dựng pipeline dữ liệu', 'Sprint', 'DaKetThuc', v_now - interval '13 days', v_now - interval '5 days', m1, a);
        s2 := pg_temp.mk_phase(t, 'Sprint 2: Mô hình phát hiện bất thường', 'Sprint', 'ChuaBatDau', v_now + interval '1 day', v_now + interval '14 days', m1, a);
        PERFORM pg_temp.mk_task(s1, 'Dựng Kafka và luồng sự kiện', NULL, 'HoanThanh', a, v_now - interval '8 days', a);
        PERFORM pg_temp.mk_task(s1, 'Hoàn thiện báo cáo kiến trúc', 'Chưa xong khi sprint kết thúc.', 'DangLam', b, v_now - interval '4 days', a);
        PERFORM pg_temp.mk_task(s1, 'Chuẩn bị tập dữ liệu giao dịch', NULL, 'ChoDuyet', b, v_now - interval '6 days', a);
        PERFORM pg_temp.mk_task(s2, 'Huấn luyện mô hình Isolation Forest', NULL, 'CanLam', a, v_now + interval '9 days', a);
    END IF;

    -- DEMO-03: milestone đã chốt, hầu hết task hoàn thành.
    t := pg_temp.tid('DEMO-03');
    IF t IS NOT NULL AND NOT EXISTS (SELECT 1 FROM giaidoan WHERE madetai = t) THEN
        gv := pg_temp.uid('240000001002'); a := pg_temp.uid('24520005'); b := pg_temp.uid('24520006');
        m1 := pg_temp.mk_phase(t, 'Báo cáo giữa kỳ', 'Milestone', 'DaChot', v_now - interval '30 days', v_now - interval '5 days', NULL, gv);
        s1 := pg_temp.mk_phase(t, 'Sprint 1: Thu thập và gán nhãn ảnh', 'Sprint', 'DaKetThuc', v_now - interval '29 days', v_now - interval '6 days', m1, a);
        s2 := pg_temp.mk_phase(t, 'Sprint 2: Huấn luyện mô hình nhận diện', 'Sprint', 'DangChay', v_now - interval '3 days', v_now + interval '14 days', NULL, a);
        PERFORM pg_temp.mk_task(s1, 'Thu thập 2000 ảnh linh kiện', NULL, 'HoanThanh', a, v_now - interval '20 days', a);
        PERFORM pg_temp.mk_task(s1, 'Gán nhãn khuyết tật bề mặt', NULL, 'HoanThanh', b, v_now - interval '12 days', a);
        PERFORM pg_temp.mk_task(s1, 'Viết báo cáo giữa kỳ', NULL, 'HoanThanh', a, v_now - interval '7 days', a);
        PERFORM pg_temp.mk_task(s2, 'Huấn luyện YOLO phiên bản đầu', NULL, 'HoanThanh', a, v_now - interval '1 day', a);
        PERFORM pg_temp.mk_task(s2, 'Tối ưu độ trễ suy luận trên thiết bị biên', NULL, 'DangLam', b, v_now + interval '6 days', a);
        PERFORM pg_temp.mk_task(s2, 'Đóng gói dịch vụ suy luận', NULL, 'CanLam', a, v_now + interval '11 days', a);
    END IF;
END $kanban$;

-- ---------------------------------------------------------------------------------------------------------------
-- 5. Hội đồng, lịch bảo vệ và yêu cầu đổi lịch
-- ---------------------------------------------------------------------------------------------------------------
DO $defense$
DECLARE
    v_round int;
    v_khoa  int := pg_temp.uid('240000000101');
    v_day0  timestamptz := (date_trunc('day', now() AT TIME ZONE 'Asia/Ho_Chi_Minh')) AT TIME ZONE 'Asia/Ho_Chi_Minh';
    h1 int; h2 int; l2 int;
BEGIN
    SELECT madot INTO v_round FROM dotdangky WHERE tendot = 'Đợt thử nghiệm NCKH 2026-2027' AND daxoa = false ORDER BY madot LIMIT 1;

    SELECT mahoidong INTO h1 FROM hoidong WHERE madot = v_round AND tenhoidong = 'Hội đồng 1 - Công nghệ phần mềm';
    IF h1 IS NULL THEN
        INSERT INTO hoidong (madot, tenhoidong, trangthai, manguoitao, ngaytao)
        VALUES (v_round, 'Hội đồng 1 - Công nghệ phần mềm', 'Nhap', v_khoa, now() - interval '6 days') RETURNING mahoidong INTO h1;
        INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro) VALUES
            (h1, pg_temp.uid('240000001005'), 'ChuTich'), (h1, pg_temp.uid('240000001006'), 'ThuKy'),
            (h1, pg_temp.uid('240000001007'), 'UyVien'),  (h1, pg_temp.uid('240000001008'), 'UyVien');
    END IF;
    SELECT mahoidong INTO h2 FROM hoidong WHERE madot = v_round AND tenhoidong = 'Hội đồng 2 - Hệ thống thông tin';
    IF h2 IS NULL THEN
        INSERT INTO hoidong (madot, tenhoidong, trangthai, manguoitao, ngaytao)
        VALUES (v_round, 'Hội đồng 2 - Hệ thống thông tin', 'Nhap', v_khoa, now() - interval '6 days') RETURNING mahoidong INTO h2;
        INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro) VALUES
            (h2, pg_temp.uid('240000001002'), 'ChuTich'), (h2, pg_temp.uid('240000001001'), 'ThuKy'),
            (h2, pg_temp.uid('240000001003'), 'UyVien');
    END IF;

    -- DEMO-17: lịch dự kiến (Hội đồng 1, phòng A101, 08:00-09:00 ngày mai). Xếp DEMO-19 vào Hội đồng 1, phòng A101 cùng khung giờ để thử cảnh báo trùng.
    IF pg_temp.tid('DEMO-17') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM lichbaove WHERE madetai = pg_temp.tid('DEMO-17')) THEN
        INSERT INTO lichbaove (mahoidong, madetai, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai)
        VALUES (h1, pg_temp.tid('DEMO-17'), 1, 'P.A101', v_day0 + interval '1 day 8 hours', v_day0 + interval '1 day 9 hours', 'DuKien');
    END IF;

    -- DEMO-18: lịch chính thức (Hội đồng 1; GVHD của đề tài không nằm trong hội đồng) kèm yêu cầu đổi lịch đang chờ Khoa và một yêu cầu cũ đã bị từ chối.
    IF pg_temp.tid('DEMO-18') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM lichbaove WHERE madetai = pg_temp.tid('DEMO-18')) THEN
        INSERT INTO lichbaove (mahoidong, madetai, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai)
        VALUES (h1, pg_temp.tid('DEMO-18'), 1, 'P.B202', v_day0 + interval '2 days 9 hours', v_day0 + interval '2 days 10 hours', 'ChinhThuc')
        RETURNING malich INTO l2;
        INSERT INTO yeucau (loaiyeucau, madot, madetai, malichbaove, manguoigui, lydo, noidungdexuat, trangthai, ngaygui, manguoiduyet, ngayduyet, ghichuduyet)
        VALUES ('DoiLichBaoVe', v_round, pg_temp.tid('DEMO-18'), l2, pg_temp.uid('240000001002'),
                'Trùng lịch giảng dạy buổi sáng, xin chuyển sang buổi chiều cùng ngày.',
                jsonb_build_object('phongBaoVe', 'P.B203',
                                   'thoiGianBatDau', (v_day0 + interval '2 days 7 hours' + interval '0 minutes'),
                                   'thoiGianKetThuc', (v_day0 + interval '2 days 8 hours')),
                'TuChoi', now() - interval '3 days', v_khoa, now() - interval '2 days',
                'Phòng B203 đã có lịch của Hội đồng khác vào khung giờ này.');
        INSERT INTO yeucau (loaiyeucau, madot, madetai, malichbaove, manguoigui, lydo, noidungdexuat, trangthai, ngaygui)
        VALUES ('DoiLichBaoVe', v_round, pg_temp.tid('DEMO-18'), l2, pg_temp.uid('240000001002'),
                'Thành viên Hội đồng bận họp đột xuất, đề nghị dời lịch sang chiều.',
                jsonb_build_object('phongBaoVe', 'P.B202',
                                   'thoiGianBatDau', (v_day0 + interval '2 days 13 hours' + interval '30 minutes'),
                                   'thoiGianKetThuc', (v_day0 + interval '2 days 14 hours' + interval '30 minutes')),
                'ChoDuyet', now() - interval '1 day');
    END IF;

    -- DEMO-20 và DEMO-21: đã bảo vệ trước đây (Hội đồng 2), có kết luận.
    IF pg_temp.tid('DEMO-20') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM lichbaove WHERE madetai = pg_temp.tid('DEMO-20')) THEN
        INSERT INTO lichbaove (mahoidong, madetai, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai, ketluan, manguoichotdiem, ngaychotdiem)
        VALUES (h2, pg_temp.tid('DEMO-20'), 1, 'P.B202', v_day0 - interval '12 days' + interval '8 hours', v_day0 - interval '12 days' + interval '9 hours',
                'DaBaoVe', 'Dat', v_khoa, now() - interval '11 days');
    END IF;
    IF pg_temp.tid('DEMO-21') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM lichbaove WHERE madetai = pg_temp.tid('DEMO-21')) THEN
        INSERT INTO lichbaove (mahoidong, madetai, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai, ketluan, manguoichotdiem, ngaychotdiem)
        VALUES (h2, pg_temp.tid('DEMO-21'), 1, 'P.B202', v_day0 - interval '12 days' + interval '9 hours 30 minutes', v_day0 - interval '12 days' + interval '10 hours 30 minutes',
                'DaBaoVe', 'DatCoChinhSua', v_khoa, now() - interval '11 days');
    END IF;
END $defense$;

-- ---------------------------------------------------------------------------------------------------------------
-- 6. Thông báo chưa đọc và nhật ký hệ thống gần đây
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO thongbao (manguoidung, loaithongbao, kenhgui, tieude, noidung, loaidoituong, madoituong, trangthaigui, dadoc, ngaygui, ngaytao)
SELECT n.uid, 'NghiepVuNghienCuu', 'TrongHeThong', n.tieude, n.noidung, 'DeTai', pg_temp.tid(n.code), 'DaGui', false,
       now() - n.ago, now() - n.ago
FROM (VALUES
    (pg_temp.uid('240000000101'), 'DEMO-06', 'Đề cương chờ Khoa xác nhận',        'GVPB đã đánh giá đề cương đề tài DEMO-06: Không đạt. Cần Khoa xác nhận kết quả.', interval '7 days'),
    (pg_temp.uid('240000000101'), 'DEMO-07', 'Đề cương chờ Khoa xác nhận',        'GVPB đã đánh giá đề cương đề tài DEMO-07: Đạt. Cần Khoa xác nhận kết quả.',       interval '6 days'),
    (pg_temp.uid('240000001001'), 'DEMO-10', 'Đề cương mới được nộp',             'Nhóm đã nộp đề cương cho đề tài DEMO-10. Vui lòng kiểm tra.',                      interval '2 days'),
    (pg_temp.uid('240000001001'), 'DEMO-01', 'Có task chờ duyệt',                 'Task "Báo cáo chương 1 và 2" của đề tài DEMO-01 đang chờ bạn duyệt.',              interval '1 day'),
    (pg_temp.uid('24520002'),     'DEMO-01', 'Bạn được giao một task',            'Task "Thiết kế mô hình truy xuất ngữ cảnh" được giao cho bạn.',                     interval '3 days'),
    (pg_temp.uid('24520009'),     'DEMO-05', 'Đề cương đã được Khoa xác nhận đạt','Chủ nhiệm và GVHD vui lòng xác nhận thực hiện đề tài DEMO-05.',                     interval '2 days'),
    (pg_temp.uid('240000001004'), 'DEMO-05', 'Đề cương đã được Khoa xác nhận đạt','Chủ nhiệm và GVHD vui lòng xác nhận thực hiện đề tài DEMO-05.',                     interval '2 days'),
    (pg_temp.uid('24520007'),     'DEMO-04', 'Đề cương đã được Khoa xác nhận đạt','Chủ nhiệm và GVHD vui lòng xác nhận thực hiện đề tài DEMO-04.',                     interval '2 days'),
    (pg_temp.uid('24520031'),     'DEMO-16', 'GVPB yêu cầu sửa đề cương',         'Giảng viên phản biện yêu cầu sửa đề cương của đề tài DEMO-16. Vui lòng nộp lại.',  interval '4 days'),
    (pg_temp.uid('240000001007'), 'DEMO-08', 'Bạn được phân công phản biện đề cương', 'Bạn được phân công phản biện đề cương của đề tài DEMO-08.',                     interval '5 days'),
    (pg_temp.uid('240000001002'), 'DEMO-18', 'Yêu cầu đổi lịch đã được xử lý',    'Yêu cầu đổi lịch bảo vệ của đề tài DEMO-18 bị từ chối.',                           interval '2 days')
) AS n(uid, code, tieude, noidung, ago)
WHERE n.uid IS NOT NULL AND pg_temp.tid(n.code) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM thongbao x WHERE x.manguoidung = n.uid AND x.tieude = n.tieude AND x.madoituong = pg_temp.tid(n.code));

INSERT INTO nhatkyhethong (manguoidung, madetai, hanhdong, loaithucthe, mathucthe, giatrimoi, lydo, thoigian)
SELECT l.uid, pg_temp.tid(l.code), l.action, 'DeTai', pg_temp.tid(l.code),
       jsonb_build_object('eventCode', l.event, 'demo', true), 'DemoSeed: ' || l.event, now() - l.ago
FROM (VALUES
    (pg_temp.uid('24520001'),     'DEMO-01', 'ADD',     'NopDeCuong',          interval '18 days'),
    (pg_temp.uid('240000001001'), 'DEMO-01', 'APPROVE', 'GVHDDuyetDeCuong',    interval '16 days'),
    (pg_temp.uid('240000000101'), 'DEMO-01', 'APPROVE', 'KhoaXacNhanDeCuong',  interval '12 days'),
    (pg_temp.uid('24520001'),     'DEMO-01', 'UPDATE',  'KanbanChuyenCot',     interval '1 day'),
    (pg_temp.uid('24520002'),     'DEMO-01', 'UPDATE',  'KanbanChuyenCot',     interval '2 days'),
    (pg_temp.uid('240000001001'), 'DEMO-01', 'APPROVE', 'KanbanChuyenCot',     interval '3 days'),
    (pg_temp.uid('24520013'),     'DEMO-07', 'ADD',     'NopLienKetDeCuong',   interval '9 days'),
    (pg_temp.uid('240000001008'), 'DEMO-07', 'APPROVE', 'GVPBPhanBienDeCuong', interval '6 days'),
    (pg_temp.uid('240000001005'), 'DEMO-06', 'REJECT',  'GVPBPhanBienDeCuong', interval '7 days'),
    (pg_temp.uid('240000000101'), 'DEMO-17', 'ADD',     'LichBaoVeDuKien',     interval '1 day'),
    (pg_temp.uid('240000000101'), 'DEMO-18', 'REJECT',  'TuChoiDoiLich',       interval '2 days'),
    (pg_temp.uid('240000000101'), 'DEMO-20', 'APPROVE', 'NghiemThuDat',        interval '6 days')
) AS l(uid, code, action, event, ago)
WHERE l.uid IS NOT NULL AND pg_temp.tid(l.code) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM nhatkyhethong x WHERE x.lydo = 'DemoSeed: ' || l.event AND x.madetai = pg_temp.tid(l.code) AND x.manguoidung = l.uid);

COMMIT;

-- ---------------------------------------------------------------------------------------------------------------
-- Kiểm tra
-- ---------------------------------------------------------------------------------------------------------------
SELECT d.trangthai, count(*) AS so_de_tai, string_agg(substring(d.tendetai from '\[(DEMO-[0-9]+)\]'), ', ' ORDER BY d.tendetai) AS ma
FROM detai d WHERE d.tendetai LIKE '[DEMO-%' GROUP BY d.trangthai ORDER BY min(d.tendetai);

SELECT 'giaidoan' AS bang, count(*) AS so_dong FROM giaidoan g JOIN detai d USING (madetai) WHERE d.tendetai LIKE '[DEMO-%'
UNION ALL SELECT 'congviec', count(*) FROM congviec c JOIN giaidoan g USING (magiaidoan) JOIN detai d USING (madetai) WHERE d.tendetai LIKE '[DEMO-%'
UNION ALL SELECT 'binhluan', count(*) FROM binhluan b JOIN detai d USING (madetai) WHERE d.tendetai LIKE '[DEMO-%'
UNION ALL SELECT 'hoidong', count(*) FROM hoidong WHERE tenhoidong LIKE 'Hội đồng _ -%'
UNION ALL SELECT 'lichbaove', count(*) FROM lichbaove l JOIN detai d USING (madetai) WHERE d.tendetai LIKE '[DEMO-%'
UNION ALL SELECT 'yeucau doi lich', count(*) FROM yeucau y JOIN detai d USING (madetai) WHERE d.tendetai LIKE '[DEMO-%' AND y.loaiyeucau = 'DoiLichBaoVe'
UNION ALL SELECT 'nghiemthu', count(*) FROM nghiemthu n JOIN detai d USING (madetai) WHERE d.tendetai LIKE '[DEMO-%'
UNION ALL SELECT 'tailieu', count(*) FROM tailieu t JOIN detai d USING (madetai) WHERE d.tendetai LIKE '[DEMO-%';
