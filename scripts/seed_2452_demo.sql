-- SE310_NCKHSV / Seed demo: tài khoản mới (mã số theo khóa 2452) và 1 đợt thử nghiệm hoàn chỉnh.
-- CHỈ CHẠY TRÊN DATABASE LOCAL/TEST.
--
-- Nội dung:
--  1. Tài khoản (mật khẩu chung của mọi tài khoản: Pass@123, băm BCrypt bằng pgcrypto, tương thích BCrypt.Net):
--       Sinh viên   : 8 số, bắt đầu bằng 2452      24520001 ... 24520020   (20 tài khoản)
--       Giảng viên  : 12 số, bắt đầu bằng 24       240000001001 ... 240000001008 (8 tài khoản)
--       Khoa        : 12 số, bắt đầu bằng 24       240000000101, 240000000102
--       Admin       : 12 số, bắt đầu bằng 24       240000000001
--  2. 1 đợt "Đợt thử nghiệm NCKH 2026-2027" đang kích hoạt, 01/11/2026 đến 30/04/2027 (giờ Việt Nam).
--  3. 1 cấu hình đợt (đã khóa) thuộc đợt đó: nhóm 2-4 thành viên, tối đa 5 đề tài mỗi GVHD, nộp lại báo cáo 2 lần,
--     sửa đề cương 2 vòng, bật báo cáo giữa kỳ, trọng số 30/30/40, điểm đạt 5, rubric 3 tiêu chí.
--  4. 13 mốc thời gian đều bắt buộc, có giờ mở và hạn chót rõ ràng, hạn tăng dần, nằm trong đợt.
--     Các bước từ đăng ký đề tài đến báo cáo giữa kỳ mở ngay từ đầu đợt để thử trọn luồng nghiệp vụ trong ngày báo cáo.
--
-- Chạy lại nhiều lần an toàn: tài khoản theo mã số, đợt theo tên đợt, mốc theo (đợt, loại mốc) đã có thì giữ nguyên.
-- LƯU Ý: DB chỉ cho phép MỘT đợt đang kích hoạt (chỉ mục ux_dotdangky_one_active). Nếu đang có đợt khác kích hoạt,
-- script sẽ chuyển các đợt đó sang trạng thái "Kết thúc" (không xóa dữ liệu) trước khi kích hoạt đợt thử nghiệm.
--
-- Cách chạy (PowerShell, tại thư mục gốc dự án):
--   docker cp "scripts/seed_2452_demo.sql" nckh-postgres:/tmp/seed_2452_demo.sql
--   $dbUser = (docker exec nckh-postgres printenv POSTGRES_USER).Trim()
--   $dbName = (docker exec nckh-postgres printenv POSTGRES_DB).Trim()
--   docker exec nckh-postgres psql -U $dbUser -d $dbName -v ON_ERROR_STOP=1 -c "SET client_encoding TO 'UTF8';" -f /tmp/seed_2452_demo.sql

CREATE EXTENSION IF NOT EXISTS pgcrypto;

BEGIN;

-- ---------------------------------------------------------------------------------------------------------------
-- 1. Tài khoản
-- ---------------------------------------------------------------------------------------------------------------
INSERT INTO nguoidung (maso, hoten, email, password_hash, vairohethong, khoa, dakhoa, daxoa, ngaytao)
SELECT v.maso, v.hoten, v.maso || '@example.edu.vn', crypt('Pass@123', gen_salt('bf', 10)), v.vaitro,
       CASE WHEN v.vaitro = 'Admin' THEN NULL ELSE 'Khoa Công nghệ phần mềm' END, false, false, now()
FROM (VALUES
    -- Admin
    ('240000000001', 'Quản trị hệ thống',     'Admin'),
    -- Khoa
    ('240000000101', 'Trần Thị Bình',         'Khoa'),
    ('240000000102', 'Lương Quốc Cường',      'Khoa'),
    -- Giảng viên (đủ để làm GVHD, GVPB và hội đồng)
    ('240000001001', 'Nguyễn Văn An',         'GiangVien'),
    ('240000001002', 'Lê Thị Cẩm',            'GiangVien'),
    ('240000001003', 'Phạm Quốc Dũng',        'GiangVien'),
    ('240000001004', 'Hoàng Minh Em',         'GiangVien'),
    ('240000001005', 'Vũ Thanh Giang',        'GiangVien'),
    ('240000001006', 'Đặng Hữu Hải',          'GiangVien'),
    ('240000001007', 'Bùi Thị Hương',         'GiangVien'),
    ('240000001008', 'Trịnh Văn Khải',        'GiangVien'),
    -- Sinh viên khóa 2452 (đủ để lập nhiều nhóm 2-4 người)
    ('24520001', 'Lê Thịnh',                  'SinhVien'),
    ('24520002', 'Nguyễn Minh Anh',           'SinhVien'),
    ('24520003', 'Trần Quốc Huy',             'SinhVien'),
    ('24520004', 'Lê Thu Hà',                 'SinhVien'),
    ('24520005', 'Phạm Gia Bảo',              'SinhVien'),
    ('24520006', 'Võ Ngọc Châu',              'SinhVien'),
    ('24520007', 'Đỗ Hoàng Duy',              'SinhVien'),
    ('24520008', 'Bùi Khánh Linh',            'SinhVien'),
    ('24520009', 'Ngô Anh Khoa',              'SinhVien'),
    ('24520010', 'Đinh Thảo My',              'SinhVien'),
    ('24520011', 'Phan Tuấn Kiệt',            'SinhVien'),
    ('24520012', 'Hồ Mai Phương',             'SinhVien'),
    ('24520013', 'Dương Quang Vinh',          'SinhVien'),
    ('24520014', 'Lý Bảo Ngọc',               'SinhVien'),
    ('24520015', 'Mai Đức Thắng',             'SinhVien'),
    ('24520016', 'Tạ Phương Thảo',            'SinhVien'),
    ('24520017', 'Châu Minh Nhật',            'SinhVien'),
    ('24520018', 'Kiều Thanh Trúc',           'SinhVien'),
    ('24520019', 'Huỳnh Gia Hân',             'SinhVien'),
    ('24520020', 'Cao Văn Lộc',               'SinhVien')
) AS v(maso, hoten, vaitro)
ON CONFLICT DO NOTHING;

-- ---------------------------------------------------------------------------------------------------------------
-- 2 + 3 + 4. Đợt thử nghiệm, cấu hình đợt và 13 mốc thời gian
-- ---------------------------------------------------------------------------------------------------------------
DO $$
DECLARE
    v_name   constant text := 'Đợt thử nghiệm NCKH 2026-2027';
    v_tz     constant text := 'Asia/Ho_Chi_Minh';
    v_start  timestamptz := make_timestamptz(2026, 11, 1, 0, 0, 0, v_tz);
    v_end    timestamptz := make_timestamptz(2027, 4, 30, 23, 59, 0, v_tz);
    v_admin  int;
    v_madot  int;
    v_ended  int;
BEGIN
    SELECT manguoidung INTO v_admin FROM nguoidung WHERE maso = '240000000001';
    IF v_admin IS NULL THEN
        RAISE EXCEPTION 'Không tìm thấy tài khoản admin 240000000001.';
    END IF;

    SELECT madot INTO v_madot FROM dotdangky WHERE tendot = v_name AND daxoa = false ORDER BY madot LIMIT 1;

    IF v_madot IS NULL THEN
        -- Chỉ một đợt được kích hoạt tại một thời điểm: kết thúc các đợt đang kích hoạt khác (giữ nguyên dữ liệu).
        UPDATE dotdangky SET trangthai = 'KetThuc' WHERE trangthai = 'DaKichHoat' AND daxoa = false;
        GET DIAGNOSTICS v_ended = ROW_COUNT;
        IF v_ended > 0 THEN
            RAISE NOTICE 'Đã chuyển % đợt đang kích hoạt khác sang Kết thúc.', v_ended;
        END IF;

        INSERT INTO dotdangky (tendot, ngaybatdau, ngayketthuc, trangthai, dakhoacauhinh, manguoitao, ngaytao,
                               ngaykichhoat, thutukichhoat, daxoa)
        VALUES (v_name, v_start, v_end, 'DaKichHoat', true, v_admin, now(), now(),
                (SELECT COALESCE(MAX(thutukichhoat), 0) + 1 FROM dotdangky), false)
        RETURNING madot INTO v_madot;
        RAISE NOTICE 'Đã tạo "%" (madot = %).', v_name, v_madot;
    ELSE
        RAISE NOTICE '"%" đã có (madot = %), giữ nguyên đợt và chỉ bổ sung phần còn thiếu.', v_name, v_madot;
        SELECT ngaybatdau, ngayketthuc INTO v_start, v_end FROM dotdangky WHERE madot = v_madot;
    END IF;

    -- Cấu hình đợt (thêm nếu đợt chưa có).
    INSERT INTO cauhinhdot (madot, sotvtoithieu, sotvtoida, dieukientinchi, sodetaitoidagvhd, nguongtrunglapcanhbao,
                            nguongtrunglapchan, solannoplaibaocao, sovongsuadecuong, sotvhoidongtoithieu,
                            nguongchenhlechdiem, solanbaovelaitoida, solangiahanhoso, sodotcamdangky, batbaocaogiuaky,
                            chophepboquabuockanban, trongsogvhd, trongsogvpb, trongsohoidong, diemdat, thangxeploai,
                            danhmuchosobatbuoc, ngaytao)
    SELECT v_madot, 2, 4, 30, 5, 50, 80, 2, 2, 3, 2, 1, 1, 1, true, false, 30, 30, 40, 5,
           '[{"ten":"Không đạt","tu":0,"den":5},{"ten":"Đạt","tu":5,"den":7},{"ten":"Khá","tu":7,"den":8.5},{"ten":"Giỏi","tu":8.5,"den":10}]'::jsonb,
           '["DE_CUONG","BAO_CAO_CUOI_KY","SOURCE_CODE"]'::jsonb, now()
    WHERE NOT EXISTS (SELECT 1 FROM cauhinhdot WHERE madot = v_madot);

    -- Rubric chấm điểm: 3 tiêu chí cố định, tổng trọng số 100.
    INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet)
    SELECT v_madot, r.thutu, r.ten, r.trongso, r.liet
    FROM (VALUES (1, 'Báo cáo', 40, 3), (2, 'Source code', 30, 3), (3, 'Thuyết trình', 30, 3)) AS r(thutu, ten, trongso, liet)
    WHERE NOT EXISTS (SELECT 1 FROM tieuchirubric x WHERE x.madot = v_madot AND x.thutu = r.thutu);

    -- 13 mốc thời gian: giờ mở và hạn chót theo giờ Việt Nam, đều bắt buộc, hạn tăng dần, nằm trong đợt.
    INSERT INTO mocthoigian (madot, loaimoc, tenmoc, thoigianbatdau, hanchot, batbuoc)
    SELECT v_madot, m.loai, m.ten,
           make_timestamptz(m.mo_nam, m.mo_thang, m.mo_ngay, 0, 0, 0, v_tz),
           make_timestamptz(m.han_nam, m.han_thang, m.han_ngay, 23, 59, 0, v_tz),
           true
    FROM (VALUES
        --  loại mốc             tên mốc               mở: năm, tháng, ngày   hạn: năm, tháng, ngày
        ('DangKyDeTai',     'Đăng ký đề tài',      2026, 11,  1,          2026, 12, 15),
        ('NopDeCuong',      'Nộp đề cương',        2026, 11,  1,          2026, 12, 31),
        ('PhanBienDeCuong', 'Phản biện đề cương',  2026, 11,  1,          2027,  1, 15),
        ('XacNhanThucHien', 'Xác nhận thực hiện',  2026, 11,  1,          2027,  1, 25),
        ('BaoCaoGiuaKy',    'Báo cáo giữa kỳ',     2026, 11,  1,          2027,  2, 28),
        ('BaoCaoCuoiKy',    'Báo cáo cuối kỳ',     2027,  2,  1,          2027,  4,  5),
        ('ChamGVHD',        'Chấm GVHD',           2027,  3, 15,          2027,  4, 10),
        ('ChamGVPB',        'Chấm GVPB',           2027,  3, 15,          2027,  4, 12),
        ('BaoVe',           'Bảo vệ',              2027,  4,  1,          2027,  4, 16),
        ('SuaSauBaoVe',     'Sửa sau bảo vệ',      2027,  4, 10,          2027,  4, 20),
        ('PhucKhao',        'Phúc khảo',           2027,  4, 15,          2027,  4, 24),
        ('HoSoLuuTru',      'Hồ sơ lưu trữ',       2027,  4, 18,          2027,  4, 27),
        ('NghiemThu',       'Nghiệm thu',          2027,  4, 20,          2027,  4, 29)
    ) AS m(loai, ten, mo_nam, mo_thang, mo_ngay, han_nam, han_thang, han_ngay)
    ON CONFLICT (madot, loaimoc) DO NOTHING;
END $$;

COMMIT;

-- ---------------------------------------------------------------------------------------------------------------
-- Kiểm tra
-- ---------------------------------------------------------------------------------------------------------------
-- Tài khoản: đủ số lượng, đúng định dạng mã số, mật khẩu Pass@123 khớp hash.
SELECT vairohethong,
       count(*) AS so_tai_khoan,
       min(maso) AS tu_ma,
       max(maso) AS den_ma,
       bool_and(password_hash = crypt('Pass@123', password_hash)) AS mat_khau_pass123_hop_le,
       bool_and(CASE WHEN vairohethong = 'SinhVien' THEN maso ~ '^2452[0-9]{4}$' ELSE maso ~ '^24[0-9]{10}$' END) AS dung_dinh_dang
FROM nguoidung
WHERE maso ~ '^(2452[0-9]{4}|24[0-9]{10})$'
GROUP BY vairohethong
ORDER BY vairohethong;

-- Đợt thử nghiệm và cấu hình.
SELECT d.madot, d.tendot, d.trangthai, d.ngaybatdau AT TIME ZONE 'Asia/Ho_Chi_Minh' AS bat_dau,
       d.ngayketthuc AT TIME ZONE 'Asia/Ho_Chi_Minh' AS ket_thuc,
       c.sotvtoithieu, c.sotvtoida, c.sodetaitoidagvhd, c.solannoplaibaocao, c.sovongsuadecuong, c.batbaocaogiuaky
FROM dotdangky d LEFT JOIN cauhinhdot c USING (madot)
WHERE d.tendot = 'Đợt thử nghiệm NCKH 2026-2027';

-- 13 mốc thời gian (giờ Việt Nam).
SELECT m.loaimoc, m.tenmoc, m.batbuoc,
       m.thoigianbatdau AT TIME ZONE 'Asia/Ho_Chi_Minh' AS mo,
       m.hanchot AT TIME ZONE 'Asia/Ho_Chi_Minh' AS han
FROM mocthoigian m JOIN dotdangky d USING (madot)
WHERE d.tendot = 'Đợt thử nghiệm NCKH 2026-2027'
ORDER BY m.hanchot;
