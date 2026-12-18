\set ON_ERROR_STOP on
\encoding UTF8

-- ============================================================================
-- SEED HOÀN CHỈNH TOÀN HỆ THỐNG NCKH (CHỈ CHẠY TRÊN DATABASE LOCAL / TEST)
-- ============================================================================
-- Mục đích:
--   1. Xóa sạch dữ liệu nghiệp vụ cũ (giữ nguyên schema & __EFMigrationsHistory).
--   2. Tạo đầy đủ tài khoản 4 vai trò (Admin, Khoa, Giảng viên, Sinh viên).
--   3. Khởi tạo các mốc thời gian KHÔNG phụ thuộc timeline thực tế:
--      - Mốc Đăng ký đề tài: mở từ quá khứ tới tương lai.
--      - Các mốc còn lại: để thoigianbatdau = NULL (không ràng buộc ngày bắt đầu),
--        chỉ gán hanchot cách thời điểm chạy seed ~300-330 ngày (riêng Đợt lịch sử 1
--        để PhucKhao đã qua hạn nhằm mở sẵn cổng nộp/xác nhận Hồ sơ lưu trữ & Nghiệm thu).
--   4. Phủ đủ dữ liệu mẫu cho TẤT CẢ 10 phân hệ (UC-01 -> UC-56):
--      - Đợt 1 (KetThuc): Kho lưu trữ (DaLuuTru, ChiMucLuuTru, HoSoLuuTru, SanPhamDauRa,
--        NghiemThu, ChungNhan), 1 đề tài KhongDatNghiemThu + CamDangKy (SV015),
--        và Nhóm 7 (SV013, SV014) đang ChoNopHoSoLuuTru (đủ điều kiện test UC-43..47).
--      - Đợt 2 (DaKichHoat - Đợt hiện tại): Cấu hình đầy đủ (bật Báo cáo giữa kỳ, Rubric,
--        Định mức kinh phí), Phòng/Khung giờ/Lịch rảnh GV, Hội đồng, Đề xuất sửa cấu hình,
--        3 đề tài GV đăng, 6 nhóm đại diện đủ mọi trạng thái (ChoGVHD, ChoNopDeCuong + Ngoại lệ,
--        DangThucHien + Kanban + Giữa kỳ + Kinh phí, ChoChamBaoCaoCuoiKy, DaXepLichBaoVe
--        đã đến giờ chấm Hội đồng, DaCongBoKetQua + Phúc khảo ChoXuLy),
--        Mẫu thông báo + Thông báo chưa đọc + Nhật ký hệ thống.
--      - Đợt 3 (Nhap): Đợt nháp trống để Admin test Wizard cấu hình mới.
--
-- Mật khẩu chung toàn bộ tài khoản demo: Pass@123
--   Admin     : AD001
--   Khoa      : KH001
--   Giảng viên: GV001, GV002, GV003, GV004, GV005
--   Sinh viên : SV001..SV018 (SV015 đang bị cấm ĐK để test miễn trừ; SV016..SV018 chưa vào nhóm)
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS pgcrypto;

BEGIN;

-- 1. Làm sạch toàn bộ bảng nghiệp vụ trong public (giữ nguyên __EFMigrationsHistory)
DO $clean$
DECLARE
    v_tables text;
BEGIN
    SELECT string_agg(format('%I.%I', n.nspname, c.relname), ', ' ORDER BY c.relname)
      INTO v_tables
      FROM pg_class c
      JOIN pg_namespace n ON n.oid = c.relnamespace
     WHERE n.nspname = 'public'
       AND c.relkind IN ('r', 'p')
       AND c.relispartition = false
       AND c.relname <> '__EFMigrationsHistory';

    IF v_tables IS NULL THEN
        RAISE EXCEPTION 'Không tìm thấy bảng ứng dụng nào trong schema public. Hãy chạy dotnet ef database update trước.';
    END IF;

    EXECUTE format('TRUNCATE TABLE %s RESTART IDENTITY CASCADE', v_tables);
END $clean$;

-- 2. Nạp dữ liệu hoàn chỉnh
DO $seed$
DECLARE
    v_now timestamptz := now();
    v_hash text := crypt('Pass@123', gen_salt('bf', 10));

    -- User IDs
    v_admin integer;
    v_khoa  integer;
    v_gv1   integer; v_gv2 integer; v_gv3 integer; v_gv4 integer; v_gv5 integer;
    v_sv1   integer; v_sv2 integer; v_sv3 integer; v_sv4 integer; v_sv5 integer;
    v_sv6   integer; v_sv7 integer; v_sv8 integer; v_sv9 integer; v_sv10 integer;
    v_sv11  integer; v_sv12 integer; v_sv13 integer; v_sv14 integer; v_sv15 integer;

    -- Round IDs
    v_r1 integer; -- Đợt 1: Lịch sử + test Lưu trữ / Nghiệm thu / Cấm ĐK
    v_r2 integer; -- Đợt 2: Đợt hiện tại đang kích hoạt (test full luồng)
    v_r3 integer; -- Đợt 3: Đợt nháp trống

    -- Rubric IDs (Đợt 1 & Đợt 2)
    v_r1_rub1 integer; v_r1_rub2 integer; v_r1_rub3 integer;
    v_r2_rub1 integer; v_r2_rub2 integer; v_r2_rub3 integer;

    -- Rooms & Councils
    v_room1 integer; v_room2 integer; v_room3 integer;
    v_hd1 integer; v_hd2 integer;

    -- Reusable variables
    v_gid integer; v_tid integer; v_tid_nhom3 integer; v_doc1 integer; v_doc2 integer;
    v_lich integer; v_diem integer; v_th integer; v_hs integer;
    v_nt integer; v_ms integer; v_sp1 integer; v_tk1 integer;
    v_dt integer; v_hm1 integer; v_hm2 integer; v_hm3 integer;
    v_cfg_json jsonb;
    v_grade_json jsonb := '[{"ten":"Xuất sắc","tu":9.0,"den":10.0},{"ten":"Giỏi","tu":8.0,"den":9.0},{"ten":"Khá","tu":7.0,"den":8.0},{"ten":"Trung bình","tu":5.0,"den":7.0},{"ten":"Không đạt","tu":0.0,"den":5.0}]'::jsonb;
    v_req_docs_json jsonb := '["BaoCaoCuoiKy","SourceCode"]'::jsonb;
BEGIN
    -- =========================================================================
    -- A. TÀI KHOẢN NGƯỜI DÙNG (Pass@123)
    -- =========================================================================
    INSERT INTO nguoidung (maso, hoten, email, password_hash, vaitrohethong, khoa, dakhoa, daxoa, phaidoimatkhau, ngaytao)
    SELECT v.maso, v.hoten, lower(v.maso) || '@nckh.edu.vn', v_hash, v.role, v.khoa, false, false, false, v_now
    FROM (VALUES
        ('AD001', 'Quản trị hệ thống', 'Admin',     NULL::text),
        ('KH001', 'Trưởng Khoa CNPM',  'Khoa',      'Khoa Công nghệ phần mềm'),
        ('GV001', 'Nguyễn Văn An',     'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV002', 'Lê Thị Cẩm',        'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV003', 'Phạm Quốc Dũng',    'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV004', 'Hoàng Minh Em',     'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV005', 'Vũ Thanh Giang',    'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('SV001', 'Trần Thái Khiêm',   'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV002', 'Lê Nguyên Khang',   'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV003', 'Lê Khắc Thịnh',     'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV004', 'Nguyễn Thanh Sương','SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV005', 'Phạm Gia Bảo',      'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV006', 'Võ Ngọc Châu',      'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV007', 'Đỗ Hoàng Duy',      'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV008', 'Bùi Khánh Linh',    'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV009', 'Ngô Anh Khoa',      'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV010', 'Đinh Thảo My',      'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV011', 'Phan Tuấn Kiệt',    'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV012', 'Hồ Mai Phương',     'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV013', 'Dương Quang Vinh',  'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV014', 'Lý Bảo Ngọc',       'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV015', 'Mai Đức Thắng',     'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV016', 'Nguyễn Minh Anh',   'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV017', 'Trần Quốc Huy',     'SinhVien',  'Khoa Công nghệ phần mềm'),
        ('SV018', 'Lê Thu Hà',         'SinhVien',  'Khoa Công nghệ phần mềm')
    ) AS v(maso, hoten, role, khoa);

    SELECT manguoidung INTO v_admin FROM nguoidung WHERE maso = 'AD001';
    SELECT manguoidung INTO v_khoa  FROM nguoidung WHERE maso = 'KH001';
    SELECT manguoidung INTO v_gv1   FROM nguoidung WHERE maso = 'GV001';
    SELECT manguoidung INTO v_gv2   FROM nguoidung WHERE maso = 'GV002';
    SELECT manguoidung INTO v_gv3   FROM nguoidung WHERE maso = 'GV003';
    SELECT manguoidung INTO v_gv4   FROM nguoidung WHERE maso = 'GV004';
    SELECT manguoidung INTO v_gv5   FROM nguoidung WHERE maso = 'GV005';
    SELECT manguoidung INTO v_sv1   FROM nguoidung WHERE maso = 'SV001';
    SELECT manguoidung INTO v_sv2   FROM nguoidung WHERE maso = 'SV002';
    SELECT manguoidung INTO v_sv3   FROM nguoidung WHERE maso = 'SV003';
    SELECT manguoidung INTO v_sv4   FROM nguoidung WHERE maso = 'SV004';
    SELECT manguoidung INTO v_sv5   FROM nguoidung WHERE maso = 'SV005';
    SELECT manguoidung INTO v_sv6   FROM nguoidung WHERE maso = 'SV006';
    SELECT manguoidung INTO v_sv7   FROM nguoidung WHERE maso = 'SV007';
    SELECT manguoidung INTO v_sv8   FROM nguoidung WHERE maso = 'SV008';
    SELECT manguoidung INTO v_sv9   FROM nguoidung WHERE maso = 'SV009';
    SELECT manguoidung INTO v_sv10  FROM nguoidung WHERE maso = 'SV010';
    SELECT manguoidung INTO v_sv11  FROM nguoidung WHERE maso = 'SV011';
    SELECT manguoidung INTO v_sv12  FROM nguoidung WHERE maso = 'SV012';
    SELECT manguoidung INTO v_sv13  FROM nguoidung WHERE maso = 'SV013';
    SELECT manguoidung INTO v_sv14  FROM nguoidung WHERE maso = 'SV014';
    SELECT manguoidung INTO v_sv15  FROM nguoidung WHERE maso = 'SV015';

    -- =========================================================================
    -- B. 3 ĐỢT NGHIÊN CỨU (Lịch sử + Đợt hiện tại luôn mở + Đợt nháp)
    -- =========================================================================

    -- --- ĐỢT 1: Lịch sử (KetThuc) ---
    INSERT INTO dotdangky (tendot, ngaybatdau, ngayketthuc, trangthai, dakhoacauhinh, manguoitao, ngaytao, ngaykichhoat, thutukichhoat, daxoa)
    VALUES ('Nghiên Cứu Khoa Học 2025 - Học Kỳ 2', v_now - interval '240 days', v_now + interval '220 days',
            'KetThuc', true, v_admin, v_now - interval '245 days', v_now - interval '240 days', 1, false)
    RETURNING madot INTO v_r1;

    INSERT INTO cauhinhdot (
        madot, sotvtoithieu, sotvtoida, dieukientinchi, sodetaitoidagvhd,
        nguongtrunglapcanhbao, nguongtrunglapchan, solannoplaibaocao, sovongsuadecuong,
        sotvhoidongtoithieu, nguongchenhlechdiem, solanbaovelaitoida, solangiahanhoso,
        sodotcamdangky, batbaocaogiuaky, chophepboquabuockanban,
        trongsogvhd, trongsogvpb, trongsohoidong, diemdat, thangxeploai, danhmuchosobatbuoc, ngaytao
    ) VALUES (
        v_r1, 1, 5, 0, 5, 25.00, 60.00, 2, 2, 3, 2.00, 1, 2, 1, true, false,
        25.00, 25.00, 50.00, 5.00, v_grade_json, v_req_docs_json, v_now - interval '240 days'
    );

    INSERT INTO cauhinhkinhphidot (madot, hanmuctoidamoidetai, tyletamungtoida, batbuocquyettoantruocnghiemthu, chophepbo_sungdutoan, ghichu, manguoicapnhat, ngaycapnhat)
    VALUES (v_r1, 15000000, 50.00, true, true, 'Định mức kinh phí đợt lịch sử', v_admin, v_now - interval '240 days');

    INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet) VALUES
        (v_r1, 1, 'Nội dung báo cáo & phương pháp nghiên cứu', 40.00, 3.00) RETURNING matieuchi INTO v_r1_rub1;
    INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet) VALUES
        (v_r1, 2, 'Sản phẩm, mã nguồn & kết quả thực nghiệm', 40.00, 3.00) RETURNING matieuchi INTO v_r1_rub2;
    INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet) VALUES
        (v_r1, 3, 'Kỹ năng thuyết trình & trả lời phản biện', 20.00, 2.00) RETURNING matieuchi INTO v_r1_rub3;

    -- Mốc thời gian Đợt 1: PhucKhao đã qua hạn (-5 days) để cổng Hồ sơ lưu trữ & Nghiệm thu MỞ SẴN cho Nhóm 7
    INSERT INTO mocthoigian (madot, loaimoc, tenmoc, thoigianbatdau, hanchot, batbuoc) VALUES
        (v_r1, 'DangKyDeTai',     'Đăng ký đề tài',      v_now - interval '240 days', v_now - interval '200 days', true),
        (v_r1, 'NopDeCuong',      'Nộp đề cương',         NULL, v_now - interval '170 days', true),
        (v_r1, 'PhanBienDeCuong', 'Phản biện đề cương',   NULL, v_now - interval '150 days', true),
        (v_r1, 'XacNhanThucHien', 'Xác nhận thực hiện',   NULL, v_now - interval '135 days', true),
        (v_r1, 'BaoCaoGiuaKy',    'Báo cáo giữa kỳ',      NULL, v_now - interval '90 days',  true),
        (v_r1, 'BaoCaoCuoiKy',    'Báo cáo cuối kỳ',      NULL, v_now - interval '45 days',  true),
        (v_r1, 'ChamGVHD',        'Chấm GVHD',            NULL, v_now - interval '35 days',  true),
        (v_r1, 'ChamGVPB',        'Chấm GVPB',            NULL, v_now - interval '30 days',  true),
        (v_r1, 'BaoVe',           'Bảo vệ',               NULL, v_now - interval '15 days',  true),
        (v_r1, 'SuaSauBaoVe',     'Sửa sau bảo vệ',       NULL, v_now - interval '10 days',  true),
        (v_r1, 'PhucKhao',        'Phúc khảo',            NULL, v_now - interval '5 days',   true),
        (v_r1, 'HoSoLuuTru',      'Hồ sơ lưu trữ',        NULL, v_now + interval '150 days', true),
        (v_r1, 'NghiemThu',       'Nghiệm thu',           NULL, v_now + interval '200 days', true);

    -- --- ĐỢT 2: Đợt hiện tại (DaKichHoat) - Các mốc không cần ngày bắt đầu -> thoigianbatdau = NULL ---
    INSERT INTO dotdangky (tendot, ngaybatdau, ngayketthuc, trangthai, dakhoacauhinh, manguoitao, ngaytao, ngaykichhoat, thutukichhoat, daxoa)
    VALUES ('Nghiên Cứu Khoa Học 2026 - Đợt Demo Đầy Đủ', v_now - interval '60 days', v_now + interval '365 days',
            'DaKichHoat', true, v_admin, v_now - interval '61 days', v_now - interval '60 days', 2, false)
    RETURNING madot INTO v_r2;

    INSERT INTO cauhinhdot (
        madot, sotvtoithieu, sotvtoida, dieukientinchi, sodetaitoidagvhd,
        nguongtrunglapcanhbao, nguongtrunglapchan, solannoplaibaocao, sovongsuadecuong,
        sotvhoidongtoithieu, nguongchenhlechdiem, solanbaovelaitoida, solangiahanhoso,
        sodotcamdangky, batbaocaogiuaky, chophepboquabuockanban,
        trongsogvhd, trongsogvpb, trongsohoidong, diemdat, thangxeploai, danhmuchosobatbuoc, ngaytao
    ) VALUES (
        v_r2, 1, 5, 0, 5, 25.00, 60.00, 2, 2, 3, 2.00, 1, 2, 1, true, false,
        25.00, 25.00, 50.00, 5.00, v_grade_json, v_req_docs_json, v_now - interval '60 days'
    );

    INSERT INTO cauhinhkinhphidot (madot, hanmuctoidamoidetai, tyletamungtoida, batbuocquyettoantruocnghiemthu, chophepbo_sungdutoan, ghichu, manguoicapnhat, ngaycapnhat)
    VALUES (v_r2, 15000000, 50.00, true, true, 'Trần 15 triệu/đề tài, tạm ứng tối đa 50%', v_admin, v_now - interval '60 days');

    INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet) VALUES
        (v_r2, 1, 'Nội dung báo cáo & phương pháp nghiên cứu', 40.00, 3.00) RETURNING matieuchi INTO v_r2_rub1;
    INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet) VALUES
        (v_r2, 2, 'Sản phẩm, mã nguồn & kết quả thực nghiệm', 40.00, 3.00) RETURNING matieuchi INTO v_r2_rub2;
    INSERT INTO tieuchirubric (madot, thutu, tentieuchi, trongso, nguongdiemliet) VALUES
        (v_r2, 3, 'Kỹ năng thuyết trình & trả lời phản biện', 20.00, 2.00) RETURNING matieuchi INTO v_r2_rub3;

    -- Mốc thời gian Đợt 2:
    --   - DangKyDeTai: bắt buộc có thoigianbatdau (từ -60 ngày) -> hanchot +300 ngày
    --   - 12 mốc còn lại: thoigianbatdau = NULL, chỉ có hanchot trong tương lai xa (+300..+330 ngày)
    INSERT INTO mocthoigian (madot, loaimoc, tenmoc, thoigianbatdau, hanchot, batbuoc) VALUES
        (v_r2, 'DangKyDeTai',     'Đăng ký đề tài',      v_now - interval '60 days', v_now + interval '300 days', true),
        (v_r2, 'NopDeCuong',      'Nộp đề cương',         NULL, v_now + interval '300 days', true),
        (v_r2, 'PhanBienDeCuong', 'Phản biện đề cương',   NULL, v_now + interval '300 days', true),
        (v_r2, 'XacNhanThucHien', 'Xác nhận thực hiện',   NULL, v_now + interval '300 days', true),
        (v_r2, 'BaoCaoGiuaKy',    'Báo cáo giữa kỳ',      NULL, v_now + interval '300 days', true),
        (v_r2, 'BaoCaoCuoiKy',    'Báo cáo cuối kỳ',      NULL, v_now + interval '300 days', true),
        (v_r2, 'ChamGVHD',        'Chấm GVHD',            NULL, v_now + interval '300 days', true),
        (v_r2, 'ChamGVPB',        'Chấm GVPB',            NULL, v_now + interval '300 days', true),
        (v_r2, 'BaoVe',           'Bảo vệ',               NULL, v_now + interval '300 days', true),
        (v_r2, 'SuaSauBaoVe',     'Sửa sau bảo vệ',       NULL, v_now + interval '300 days', true),
        (v_r2, 'PhucKhao',        'Phúc khảo',            NULL, v_now + interval '310 days', true),
        (v_r2, 'HoSoLuuTru',      'Hồ sơ lưu trữ',        NULL, v_now + interval '320 days', true),
        (v_r2, 'NghiemThu',       'Nghiệm thu',           NULL, v_now + interval '330 days', true);

    -- --- ĐỢT 3: Đợt nháp (Nhap) ---
    INSERT INTO dotdangky (tendot, ngaybatdau, ngayketthuc, trangthai, dakhoacauhinh, manguoitao, ngaytao, daxoa)
    VALUES ('Nghiên Cứu Khoa Học 2027 - Học Kỳ 1 (Nháp)', v_now + interval '370 days', v_now + interval '550 days',
            'Nhap', false, v_admin, v_now, false)
    RETURNING madot INTO v_r3;

    -- =========================================================================
    -- C. PHÒNG BẢO VỆ, KHUNG GIỜ, LỊCH RẢNH & HỘI ĐỒNG
    -- =========================================================================
    INSERT INTO phongbaove (tenphong, succhua, hoatdong, ghichu) VALUES ('P.A101', 40, true, 'Phòng bảo vệ tầng 1') RETURNING maphong INTO v_room1;
    INSERT INTO phongbaove (tenphong, succhua, hoatdong, ghichu) VALUES ('P.A102', 40, true, 'Phòng bảo vệ tầng 1') RETURNING maphong INTO v_room2;
    INSERT INTO phongbaove (tenphong, succhua, hoatdong, ghichu) VALUES ('P.B202', 30, true, 'Phòng seminar tầng 2') RETURNING maphong INTO v_room3;

    -- Khung giờ bảo vệ cho Đợt 2 (cả tương lai gần để xếp lịch mới)
    INSERT INTO khungphongbaove (madot, maphong, batdau, ketthuc) VALUES
        (v_r2, v_room1, v_now + interval '2 days',               v_now + interval '2 days 4 hours'),
        (v_r2, v_room1, v_now + interval '3 days',               v_now + interval '3 days 4 hours'),
        (v_r2, v_room2, v_now + interval '2 days',               v_now + interval '2 days 4 hours'),
        (v_r2, v_room3, v_now + interval '4 days',               v_now + interval '4 days 4 hours');

    -- Lịch rảnh của GV001..GV005 khớp khung phòng
    INSERT INTO lichranhgiangvien (magiangvien, madot, batdau, ketthuc, ghichu)
    SELECT gv.id, v_r2, v_now + interval '2 days', v_now + interval '5 days', 'Rảnh buổi sáng/chiều cho hội đồng'
    FROM (VALUES (v_gv1),(v_gv2),(v_gv3),(v_gv4),(v_gv5)) AS gv(id);

    -- Hội đồng Đợt 1 (lịch sử) & Đợt 2 (GV003 Chủ tịch, GV004 Thư ký, GV005 Ủy viên)
    INSERT INTO hoidong (madot, tenhoidong, mota, trangthai, manguoitao, ngaytao)
    VALUES (v_r1, 'Hội đồng CNPM Lịch sử', 'Hội đồng nghiệm thu khóa 2025', 'DaXepLich', v_khoa, v_now - interval '30 days')
    RETURNING mahoidong INTO v_hd1;
    INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro) VALUES
        (v_hd1, v_gv3, 'ChuTich'), (v_hd1, v_gv4, 'ThuKy'), (v_hd1, v_gv5, 'UyVien');

    INSERT INTO hoidong (madot, tenhoidong, mota, trangthai, manguoitao, ngaytao)
    VALUES (v_r2, 'Hội đồng CNPM 01', 'Hội đồng chấm bảo vệ đợt hiện tại', 'DaXepLich', v_khoa, v_now - interval '10 days')
    RETURNING mahoidong INTO v_hd2;
    INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro) VALUES
        (v_hd2, v_gv3, 'ChuTich'), (v_hd2, v_gv4, 'ThuKy'), (v_hd2, v_gv5, 'UyVien');

    -- =========================================================================
    -- D. DỮ LIỆU ĐỢT 1 (LỊCH SỬ ARCHIVE + CẤM ĐĂNG KÝ + HỒ SƠ LƯU TRỮ)
    -- =========================================================================

    -- D1. Đề tài đã Lưu trữ hoàn chỉnh (LuuTru + ChiMucLuuTru + HoSoLuuTru + SanPhamDauRa + NghiemThu Dat + ChungNhan)
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r1, v_sv1, false, v_now - interval '230 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r1, v_sv1, 'DaVao', v_now - interval '230 days', v_now - interval '230 days', v_sv1),
        (v_gid, v_r1, v_sv2, 'DaVao', v_now - interval '230 days', v_now - interval '229 days', v_sv1);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                       khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien,
                       diemtong, xeploai, ngaycongbo, daluutru, ngayluutru, ngaytao, ngaycapnhat)
    VALUES (v_r1, 'Hệ thống chấm điểm tự động bài tập lập trình cho sinh viên',
            'Xây dựng trình chấm bài tự động hỗ trợ nhiều ngôn ngữ lập trình và phát hiện đạo văn mã nguồn.',
            'Tự động hóa chấm bài thực hành cho giảng viên bộ môn.', 'SV_DeXuat', v_sv1, 'LuuTru',
            true, true, v_now - interval '210 days', v_now - interval '160 days', v_now - interval '158 days',
            8.75, 'Giỏi', v_now - interval '20 days', true, v_now - interval '2 days', v_now - interval '230 days', v_now - interval '2 days')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO phienbandetai (madetai, sophienban, tendetai, mota, muctieu, manguoisua, ngaysua)
    VALUES (v_tid, 1, 'Hệ thống chấm điểm tự động bài tập lập trình cho sinh viên', 'Mô tả phiên bản chốt', 'Mục tiêu chốt', v_sv1, v_now - interval '230 days');
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong) VALUES
        (v_tid, v_gv1, 'GVHD', 'HuongDan', v_khoa, v_now - interval '220 days'),
        (v_tid, v_gv2, 'GVPB', 'ChamBaoCao', v_khoa, v_now - interval '60 days');
    INSERT INTO lichbaove (mahoidong, madetai, maphong, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai, ketluan, manguoichotdiem, ngaychotdiem)
    VALUES (v_hd1, v_tid, v_room1, 1, 'P.A101', v_now - interval '25 days', v_now - interval '25 days' + interval '1 hour', 'DaBaoVe', 'Dat', v_gv3, v_now - interval '25 days')
    RETURNING malich INTO v_lich;
    INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, nhanxet, thoigiannhap, thoigianchot) VALUES
        (v_tid, v_gv1, NULL, 'DiemGVHD', 9.00, 'Quá trình làm việc nghiêm túc.', v_now - interval '35 days', v_now - interval '35 days'),
        (v_tid, v_gv2, NULL, 'DiemGVPB', 8.50, 'Báo cáo trình bày rõ ràng.', v_now - interval '30 days', v_now - interval '30 days'),
        (v_tid, v_gv3, v_lich, 'DiemHoiDong', 8.75, 'Đạt yêu cầu bảo vệ.', v_now - interval '25 days', v_now - interval '25 days');
    INSERT INTO tonghopdiem (madetai, lanbaove, diemgvhd, diemgvpb, diemhoidong, diemtong, xeploai, ketluanhd, ketquacuoi, trangthai, manguoicongbo, ngaytinh, ngaycongbo)
    VALUES (v_tid, 1, 9.00, 8.50, 8.75, 8.75, 'Giỏi', 'Dat', 'Dat', 'DaCongBo', v_khoa, v_now - interval '22 days', v_now - interval '20 days');
    INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, snapshot, ngaynop)
    VALUES (v_tid, v_sv1, 'BaoCaoCuoiKy', 'LienKet', 'https://drive.google.com/file/d/archive-bc-01/view', 1, 'DaDuyet',
            '{"url":"https://drive.google.com/file/d/archive-bc-01/view","reference":"v1.0-archive"}'::jsonb, v_now - interval '45 days')
    RETURNING matailieu INTO v_doc1;
    INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, snapshot, ngaynop)
    VALUES (v_tid, v_sv1, 'SourceCode', 'LienKet', 'https://github.com/nckh-demo/auto-grader', 1, 'DaDuyet',
            '{"url":"https://github.com/nckh-demo/auto-grader","reference":"main"}'::jsonb, v_now - interval '45 days')
    RETURNING matailieu INTO v_doc2;
    INSERT INTO hosoluutru (madetai, lannop, trangthai, hannop, manguoixacnhangvhd, ngayxacnhangvhd, manguoikiemtrakhoa, ngaykiemtrakhoa, tomtatketqua, ngaytao)
    VALUES (v_tid, 1, 'HoanTat', v_now - interval '3 days', v_gv1, v_now - interval '4 days', v_khoa, v_now - interval '3 days', 'Hoàn thành bộ chấm bài tự động tích hợp Docker sandbox.', v_now - interval '5 days')
    RETURNING mahoso INTO v_hs;
    INSERT INTO chitiethosoluutru (mahoso, matailieu, loaihoso, batbuoc, trangthaikiemtra) VALUES
        (v_hs, v_doc1, 'BaoCaoCuoiKy', true, 'Dat'),
        (v_hs, v_doc2, 'SourceCode', true, 'Dat');
    INSERT INTO sanphamdaura (madetai, tensanpham, loaisanpham, mota, matailieu, ngaykhaibao)
    VALUES (v_tid, 'Mã nguồn hệ thống chấm bài Docker Judge', 'SourceCode', 'Repository hoàn chỉnh kèm CI test', v_doc2, v_now - interval '5 days');
    INSERT INTO nghiemthu (madetai, lannghiemthu, ketqua, manguoidanhgia, nhanxet, ngaydanhgia, ngaychot)
    VALUES (v_tid, 1, 'Dat', v_khoa, 'Nghiệm thu đạt xuất sắc.', v_now - interval '2 days', v_now - interval '2 days')
    RETURNING manghiemthu INTO v_nt;
    INSERT INTO chungnhan (madetai, sohieu, manghiemthu, ngaycap, manguoicap, trangthai)
    VALUES (v_tid, 'CN-2025-001', v_nt, v_now - interval '2 days', v_khoa, 'DaCap');
    INSERT INTO chimucluutru (madetai, linhvuc, tukhoa, ngaycapnhat)
    VALUES (v_tid, 'Công nghệ phần mềm', 'auto grader, docker sandbox, kiểm thử tự động', v_now - interval '2 days');

    -- D2. Đề tài Không đạt nghiệm thu (SV015) + Lệnh cấm đăng ký DangHieuLuc cho Đợt 2 (UC-49)
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r1, v_sv15, false, v_now - interval '220 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
    VALUES (v_gid, v_r1, v_sv15, 'DaVao', v_now - interval '220 days', v_now - interval '220 days', v_sv15);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai, khoanhomvagvhd, khoatendetai, ngaytao, ngaycapnhat)
    VALUES (v_r1, 'Ứng dụng nhận diện biển số xe thời gian thực', 'Đề tài quá hạn nộp hồ sơ lưu trữ.', 'Xây dựng API nhận diện.',
            'SV_DeXuat', v_sv15, 'KhongDatNghiemThu', true, true, v_now - interval '220 days', v_now - interval '10 days')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
    VALUES (v_tid, v_gv2, 'GVHD', 'HuongDan', v_khoa, v_now - interval '210 days');
    INSERT INTO nghiemthu (madetai, lannghiemthu, ketqua, manguoidanhgia, lydokhongdat, nguyennhankhongdat, nhanxet, ngaydanhgia, ngaychot)
    VALUES (v_tid, 1, 'KhongDat', v_khoa, 'Quá hạn nộp hồ sơ lưu trữ sau gia hạn.', 'QuaHanNopHoSo', 'Không đạt do không hoàn thành hồ sơ đúng hạn.', v_now - interval '10 days', v_now - interval '10 days')
    RETURNING manghiemthu INTO v_nt;
    INSERT INTO camdangky (masinhvien, madetai, madotphatsinh, madotbatdau, sodotbicam, trangthai, ngaytao, manghiemthu)
    VALUES (v_sv15, v_tid, v_r1, v_r2, 1, 'DangHieuLuc', v_now - interval '10 days', v_nt);

    -- D3. Nhóm 7 (SV013, SV014) ở Đợt 1 — ChoNopHoSoLuuTru (vì PhucKhao Đợt 1 đã qua hạn -> test UC-43..47 mượt!)
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r1, v_sv13, false, v_now - interval '210 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r1, v_sv13, 'DaVao', v_now - interval '210 days', v_now - interval '210 days', v_sv13),
        (v_gid, v_r1, v_sv14, 'DaVao', v_now - interval '210 days', v_now - interval '209 days', v_sv13);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                       khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien,
                       diemtong, xeploai, ngaycongbo, daluutru, ngaytao, ngaycapnhat)
    VALUES (v_r1, 'Nền tảng theo dõi chất lượng không khí IoT', 'Đã công bố điểm bảo vệ Đạt, đang mở hồ sơ lưu trữ.',
            'Thu thập và trực quan hóa dữ liệu cảm biến ESP32.', 'SV_DeXuat', v_sv13, 'ChoNopHoSoLuuTru',
            true, true, v_now - interval '200 days', v_now - interval '150 days', v_now - interval '149 days',
            8.40, 'Giỏi', v_now - interval '6 days', false, v_now - interval '210 days', v_now - interval '4 days')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong) VALUES
        (v_tid, v_gv1, 'GVHD', 'HuongDan', v_khoa, v_now - interval '200 days'),
        (v_tid, v_gv2, 'GVPB', 'ChamBaoCao', v_khoa, v_now - interval '50 days');
    INSERT INTO lichbaove (mahoidong, madetai, maphong, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai, ketluan, manguoichotdiem, ngaychotdiem)
    VALUES (v_hd1, v_tid, v_room2, 1, 'P.A102', v_now - interval '14 days', v_now - interval '14 days' + interval '1 hour', 'DaBaoVe', 'Dat', v_gv3, v_now - interval '14 days')
    RETURNING malich INTO v_lich;
    INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, nhanxet, thoigiannhap, thoigianchot) VALUES
        (v_tid, v_gv1, NULL, 'DiemGVHD', 8.50, 'Tốt.', v_now - interval '25 days', v_now - interval '25 days'),
        (v_tid, v_gv2, NULL, 'DiemGVPB', 8.30, 'Đạt.', v_now - interval '20 days', v_now - interval '20 days'),
        (v_tid, v_gv3, v_lich, 'DiemHoiDong', 8.40, 'Hội đồng thống nhất Đạt.', v_now - interval '14 days', v_now - interval '14 days');
    INSERT INTO tonghopdiem (madetai, lanbaove, diemgvhd, diemgvpb, diemhoidong, diemtong, xeploai, ketluanhd, ketquacuoi, trangthai, manguoicongbo, ngaytinh, ngaycongbo)
    VALUES (v_tid, 1, 8.50, 8.30, 8.40, 8.40, 'Giỏi', 'Dat', 'Dat', 'DaCongBo', v_khoa, v_now - interval '7 days', v_now - interval '6 days');
    INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, snapshot, ngaynop)
    VALUES (v_tid, v_sv13, 'BaoCaoCuoiKy', 'LienKet', 'https://drive.google.com/file/d/iot-final-report/view', 1, 'DaDuyet',
            '{"url":"https://drive.google.com/file/d/iot-final-report/view","reference":"v1.0-final"}'::jsonb, v_now - interval '35 days');
    INSERT INTO hosoluutru (madetai, lannop, trangthai, hannop, ngaytao)
    VALUES (v_tid, 1, 'ChoNop', v_now + interval '150 days', v_now - interval '4 days');

    -- =========================================================================
    -- E. DỮ LIỆU ĐỢT 2 (ĐỢT HIỆN TẠI ĐANG KÍCH HOẠT — TEST ĐẦY ĐỦ MỌI TÍNH NĂNG)
    -- =========================================================================

    -- E0. 3 đề tài GV đăng sẵn (GVDang) cho SV tự do (SV016..SV018) đăng ký
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai, ngaytao, ngaycapnhat) VALUES
        (v_r2, 'Chatbot hỗ trợ tra cứu quy chế học vụ bằng RAG', 'Ứng dụng mô hình ngôn ngữ lớn và tìm kiếm ngữ nghĩa.', 'Hỗ trợ sinh viên hỏi đáp quy chế nhanh chóng.', 'GV_DeXuat', v_gv1, 'GVDang', v_now - interval '15 days', v_now - interval '15 days'),
        (v_r2, 'Hệ thống giám sát lỗi bảo mật API theo OWASP', 'Tự động quét cấu hình và kiểm thử API REST.', 'Phát hiện sớm lỗi phân quyền và injection.', 'GV_DeXuat', v_gv2, 'GVDang', v_now - interval '14 days', v_now - interval '14 days'),
        (v_r2, 'Ứng dụng di động quản lý lịch học và nhắc việc thông minh', 'Phát triển trên Flutter kết nối lịch cá nhân.', 'Tối ưu thời gian tự học cho sinh viên.', 'GV_DeXuat', v_gv3, 'GVDang', v_now - interval '13 days', v_now - interval '13 days');

    -- E1. Nhóm 1 (SV001, SV002) — ChoGVHD (GV001 duyệt đề xuất -> Khoa duyệt)
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r2, v_sv1, false, v_now - interval '5 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r2, v_sv1, 'DaVao', v_now - interval '5 days', v_now - interval '5 days', v_sv1),
        (v_gid, v_r2, v_sv2, 'DaVao', v_now - interval '5 days', v_now - interval '4 days', v_sv1);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai, ngaytao, ngaycapnhat)
    VALUES (v_r2, 'Hệ thống gợi ý đề tài nghiên cứu dựa trên sở thích sinh viên',
            'Phân tích hồ sơ môn học để gợi ý hướng nghiên cứu phù hợp.', 'Giảm thời gian tìm đề tài cho nhóm mới.',
            'SV_DeXuat', v_sv1, 'ChoGVHD', v_now - interval '3 days', v_now - interval '3 days')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO phienbandetai (madetai, sophienban, tendetai, mota, muctieu, manguoisua, ngaysua)
    VALUES (v_tid, 1, 'Hệ thống gợi ý đề tài nghiên cứu dựa trên sở thích sinh viên', 'Phân tích hồ sơ môn học.', 'Gợi ý hướng nghiên cứu.', v_sv1, v_now - interval '3 days');
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
    VALUES (v_tid, v_gv1, 'GVHD', 'HuongDan', v_sv1, v_now - interval '3 days');

    -- E2. Nhóm 2 (SV003, SV004) — ChoNopDeCuong + 1 Yêu cầu Ngoại lệ DoiTenDeTai (ChoDuyet)
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r2, v_sv3, false, v_now - interval '20 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r2, v_sv3, 'DaVao', v_now - interval '20 days', v_now - interval '20 days', v_sv3),
        (v_gid, v_r2, v_sv4, 'DaVao', v_now - interval '20 days', v_now - interval '19 days', v_sv3);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai, khoanhomvagvhd, ngaygvhdxacnhan, ngaytao, ngaycapnhat)
    VALUES (v_r2, 'Nền tảng đặt lịch và quản lý phòng họp nhóm nghiên cứu',
            'Quản lý đặt phòng họp, kiểm tra xung đột lịch và nhắc lịch.', 'Hỗ trợ điều phối không gian làm việc nhóm.',
            'SV_DeXuat', v_sv3, 'ChoNopDeCuong', true, v_now - interval '15 days', v_now - interval '20 days', v_now - interval '12 days')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO phienbandetai (madetai, sophienban, tendetai, mota, muctieu, manguoisua, ngaysua)
    VALUES (v_tid, 1, 'Nền tảng đặt lịch và quản lý phòng họp nhóm nghiên cứu', 'Quản lý đặt phòng.', 'Kiểm tra xung đột lịch.', v_sv3, v_now - interval '20 days');
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
    VALUES (v_tid, v_gv1, 'GVHD', 'HuongDan', v_khoa, v_now - interval '12 days');
    INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, ngaynop)
    VALUES (v_tid, v_khoa, 'KhongGianTaiLieu', 'LienKet', 'internal://workspace/' || v_tid, 1, 'HoatDong', v_now - interval '12 days');
    INSERT INTO yeucau (loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat, trangthai, ngaygui)
    VALUES ('DoiTenDeTai', v_r2, v_tid, v_sv3, 'Mở rộng phạm vi sang tích hợp lịch Google Calendar.',
            '{"tenDeTaiMoi":"Nền tảng đặt lịch phòng họp nhóm tích hợp Google Calendar","moTaMoi":"Bổ sung đồng bộ hai chiều với Google Calendar.","mucTieuMoi":"Giảm trùng lịch họp nhóm nghiên cứu."}'::jsonb,
            'ChoDuyet', v_now - interval '1 day');

    -- E3. Nhóm 3 (SV005, SV006) — DangThucHien: Kanban + Bình luận + Báo cáo giữa kỳ (ChoDuyet) + Kinh phí đầy đủ!
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r2, v_sv5, false, v_now - interval '40 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r2, v_sv5, 'DaVao', v_now - interval '40 days', v_now - interval '40 days', v_sv5),
        (v_gid, v_r2, v_sv6, 'DaVao', v_now - interval '40 days', v_now - interval '39 days', v_sv5);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                       khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien, ngaytao, ngaycapnhat)
    VALUES (v_r2, 'Hệ thống theo dõi tiến độ Kanban và phân tích rủi ro trễ hạn',
            'Áp dụng biểu đồ tiến độ, cảnh báo sớm và quản lý chi phí nghiên cứu minh bạch.',
            'Hoàn thành sản phẩm web và bộ test tự động.', 'SV_DeXuat', v_sv5, 'DangThucHien',
            true, true, v_now - interval '35 days', v_now - interval '25 days', v_now - interval '24 days', v_now - interval '40 days', v_now - interval '1 day')
    RETURNING madetai INTO v_tid;
    v_tid_nhom3 := v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO phienbandetai (madetai, sophienban, tendetai, mota, muctieu, manguoisua, ngaysua)
    VALUES (v_tid, 1, 'Hệ thống theo dõi tiến độ Kanban và phân tích rủi ro trễ hạn', 'Mô tả.', 'Mục tiêu.', v_sv5, v_now - interval '40 days');
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
    VALUES (v_tid, v_gv1, 'GVHD', 'HuongDan', v_khoa, v_now - interval '34 days');

    -- Đề cương đã đạt
    INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, snapshot, ngaynop)
    VALUES (v_tid, v_sv5, 'DeCuong', 'LienKet', 'https://drive.google.com/file/d/demo-decuong-nhom3/view', 1, 'DaDuyet',
            '{"url":"https://drive.google.com/file/d/demo-decuong-nhom3/view","reference":"outline-v1"}'::jsonb, v_now - interval '30 days')
    RETURNING matailieu INTO v_doc1;
    INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian) VALUES
        (v_doc1, v_gv1, 'GVHDKiemTra', 1, 'Dat', 'Đề cương rõ ràng, đồng ý chuyển phản biện.', v_now - interval '28 days'),
        (v_doc1, v_khoa, 'KhoaXacNhan', 1, 'Dat', 'Đề cương đạt yêu cầu triển khai.', v_now - interval '26 days');

    -- Kanban: 1 Milestone (Mo), 1 Sprint (DangChay), 4 Task + Bình luận
    INSERT INTO giaidoan (madetai, tengiaidoan, loaigiaidoan, ngaybatdau, ngayketthuc, manguoitao, trangthai, ngaytao)
    VALUES (v_tid, 'Milestone 1: Phân tích & Thiết kế hệ thống', 'Milestone', v_now - interval '20 days', v_now + interval '40 days', v_gv1, 'Mo', v_now - interval '20 days')
    RETURNING magiaidoan INTO v_ms;
    INSERT INTO giaidoan (madetai, tengiaidoan, loaigiaidoan, ngaybatdau, ngayketthuc, manguoitao, magiaidoancha, trangthai, ngaytao)
    VALUES (v_tid, 'Sprint 1: Khởi tạo API & Cơ sở dữ liệu', 'Sprint', v_now - interval '15 days', v_now + interval '15 days', v_sv5, v_ms, 'DangChay', v_now - interval '15 days')
    RETURNING magiaidoan INTO v_sp1;
    INSERT INTO congviec (magiaidoan, manguoinhan, tieude, mota, trangthai, hanchot, manguoitao, ngaytao, ngaycapnhat)
    VALUES (v_sp1, v_sv5, 'Thiết kế ERD và migration PostgreSQL', 'Hoàn thiện 42 bảng dữ liệu.', 'HoanThanh', v_now - interval '5 days', v_sv5, v_now - interval '14 days', v_now - interval '6 days')
    RETURNING macongviec INTO v_tk1;
    INSERT INTO congviec (magiaidoan, manguoinhan, tieude, mota, trangthai, hanchot, manguoitao, ngaytao, ngaycapnhat) VALUES
        (v_sp1, v_sv6, 'Xây dựng giao diện bảng Kanban kéo thả', 'Hỗ trợ lọc theo Sprint và thành viên.', 'ChoDuyet', v_now + interval '5 days', v_sv5, v_now - interval '12 days', v_now - interval '1 day'),
        (v_sp1, v_sv5, 'Viết unit test cho KanbanPolicy', 'Kiểm tra quyền chuyển cột trạng thái.', 'DangLam', v_now + interval '10 days', v_sv5, v_now - interval '10 days', v_now - interval '1 day'),
        (v_sp1, v_sv6, 'Tài liệu hướng dẫn triển khai Docker', 'Đóng gói PostgreSQL, MinIO, Gotenberg.', 'CanLam', v_now + interval '14 days', v_sv5, v_now - interval '8 days', v_now - interval '8 days');
    INSERT INTO binhluan (madetai, manguoiviet, macongviec, noidung, daan, ngaytao) VALUES
        (v_tid, v_gv1, v_tk1, 'Thiết kế chỉ mục khóa ngoại tốt, chú ý thêm CHECK constraint cho trạng thái.', false, v_now - interval '7 days'),
        (v_tid, v_sv5, v_tk1, 'Dạ em đã bổ sung đầy đủ trong migration và pass toàn bộ test ạ.', false, v_now - interval '6 days');

    -- Báo cáo giữa kỳ đang ChoDuyet để GV001 test duyệt tại /giangvien/supervisor/midterm-approval
    INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, snapshot, ngaynop)
    VALUES (v_tid, v_sv5, 'BaoCaoGiuaKy', 'LienKet', 'https://drive.google.com/file/d/demo-giuaky-nhom3/view', 1, 'DaNop',
            '{"TenFile":"BaoCaoGiuaKy_Nhom3.pdf","KichThuoc":1048576,"LoaiGoc":"pdf","KhoaGoc":null,"KhoaPdf":"https://drive.google.com/file/d/demo-giuaky-nhom3/view","Zip":null,"Links":[{"Url":"https://github.com/nckh-demo/kanban-risk","Nhan":"GitHub Repo"}]}'::jsonb,
            v_now - interval '1 day');

    -- Kinh phí Nhóm 3: Dự toán đã duyệt (10 triệu) + 1 Tạm ứng DaGiaiNgan (3 triệu) + 1 Thanh toán ChoGVHD (1.5 triệu)
    INSERT INTO dutoankinhphi (madetai, phienban, tongdutoan, hanmucduoccap, trangthai, lydo, manguoitao, manguoixacnhangvhd, ngayxacnhangvhd, manguoiduyetkhoa, ngayduyetkhoa, ngaytao, ngaycapnhat)
    VALUES (v_tid, 1, 10000000, 10000000, 'DaDuyet', 'Dự toán chi phí triển khai và thử nghiệm hệ thống', v_sv5, v_gv1, v_now - interval '14 days', v_khoa, v_now - interval '12 days', v_now - interval '15 days', v_now - interval '12 days')
    RETURNING madutoan INTO v_dt;
    INSERT INTO hangmucdutoan (madutoan, loaichiphi, tenkhoanmuc, sotiendukien, ghichu)
    VALUES (v_dt, 'DuLieuCloud', 'Thuê máy chủ cloud & lưu trữ thử nghiệm', 4000000, '6 tháng vận hành') RETURNING mahangmuc INTO v_hm1;
    INSERT INTO hangmucdutoan (madutoan, loaichiphi, tenkhoanmuc, sotiendukien, ghichu)
    VALUES (v_dt, 'VatTuThietBi', 'Thiết bị IoT / cảm biến đo thử nghiệm', 4000000, 'Bộ kit cảm biến') RETURNING mahangmuc INTO v_hm2;
    INSERT INTO hangmucdutoan (madutoan, loaichiphi, tenkhoanmuc, sotiendukien, ghichu)
    VALUES (v_dt, 'InAnKhaoSat', 'In ấn tài liệu và khảo sát người dùng', 2000000, 'In báo cáo & phiếu khảo sát') RETURNING mahangmuc INTO v_hm3;

    INSERT INTO khoanchikinhphi (madetai, madutoan, mahangmuc, loaigiaodich, sotiendenghi, sotienduyet, noidung, trangthai, mathamchieugiaingan, manguoidenghi, manguoixacnhangvhd, ngayxacnhangvhd, manguoiduyetkhoa, ngayduyetkhoa, manguoigiaingan, ngaygiaingan, ngaytao, ngaycapnhat)
    VALUES (v_tid, v_dt, v_hm1, 'TamUng', 3000000, 3000000, 'Tạm ứng đợt 1 thuê hạ tầng cloud thử nghiệm', 'DaGiaiNgan', 'UNC-2026-0001', v_sv5, v_gv1, v_now - interval '10 days', v_khoa, v_now - interval '9 days', v_khoa, v_now - interval '8 days', v_now - interval '11 days', v_now - interval '8 days');
    INSERT INTO khoanchikinhphi (madetai, madutoan, mahangmuc, loaigiaodich, sotiendenghi, noidung, trangthai, manguoidenghi, ngaytao, ngaycapnhat)
    VALUES (v_tid, v_dt, v_hm2, 'ThanhToan', 1500000, 'Đề nghị thanh toán mua linh kiện thử nghiệm (chờ GVHD xác nhận)', 'ChoGVHD', v_sv5, v_now - interval '1 day', v_now - interval '1 day');

    -- E4. Nhóm 4 (SV007, SV008) — ChoChamBaoCaoCuoiKy (GVHD đã duyệt & chấm 8.5, chờ GV002 chấm GVPB -> Khoa duyệt ĐĐK bảo vệ)
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r2, v_sv7, false, v_now - interval '50 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r2, v_sv7, 'DaVao', v_now - interval '50 days', v_now - interval '50 days', v_sv7),
        (v_gid, v_r2, v_sv8, 'DaVao', v_now - interval '50 days', v_now - interval '49 days', v_sv7);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                       khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien, ngaytao, ngaycapnhat)
    VALUES (v_r2, 'Ứng dụng nhận diện văn bản tiếng Việt từ hóa đơn',
            'Áp dụng OCR kết hợp hậu xử lý trích xuất thông tin hóa đơn bán lẻ.',
            'Đạt độ chính xác trích xuất trường dữ liệu trên 90%.', 'SV_DeXuat', v_sv7, 'ChoChamBaoCaoCuoiKy',
            true, true, v_now - interval '45 days', v_now - interval '35 days', v_now - interval '34 days', v_now - interval '50 days', v_now - interval '2 days')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong) VALUES
        (v_tid, v_gv1, 'GVHD', 'HuongDan', v_khoa, v_now - interval '44 days'),
        (v_tid, v_gv2, 'GVPB', 'ChamBaoCao', v_khoa, v_now - interval '3 days');
    INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, snapshot, ngaynop)
    VALUES (v_tid, v_sv7, 'BaoCaoCuoiKy', 'LienKet', 'https://drive.google.com/file/d/ocr-final-report/view', 1, 'DaDuyet',
            '{"TenFile":"BaoCaoCuoiKy_OCR.pdf","KichThuoc":2097152,"LoaiGoc":"pdf","SourceLinks":[{"Url":"https://github.com/nckh-demo/viet-ocr","Nhan":"GitHub"}],"SourceNote":"v1.0-final"}'::jsonb,
            v_now - interval '3 days')
    RETURNING matailieu INTO v_doc1;
    INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
    VALUES (v_doc1, v_gv1, 'GVHDDuyetCuoiKy', 1, 'Duyet', 'Báo cáo đầy đủ, đồng ý cho chấm phản biện.', v_now - interval '2 days');
    INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, nhanxet, thoigiannhap, thoigianchot)
    VALUES (v_tid, v_gv1, NULL, 'DiemGVHD', 8.50, 'Nhóm hoàn thành tốt các mục tiêu đề ra.', v_now - interval '2 days', v_now - interval '2 days');

    -- E5. Nhóm 5 (SV009, SV010) — DaXepLichBaoVe (thoigianbatdau = now() - 1 hour -> Hội đồng GV003..005 chấm điểm NGAY!)
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r2, v_sv9, false, v_now - interval '55 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r2, v_sv9,  'DaVao', v_now - interval '55 days', v_now - interval '55 days', v_sv9),
        (v_gid, v_r2, v_sv10, 'DaVao', v_now - interval '55 days', v_now - interval '54 days', v_sv9);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                       khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien, ngaytao, ngaycapnhat)
    VALUES (v_r2, 'Hệ thống phát hiện bất thường giao dịch tài chính thời gian thực',
            'Sử dụng mô hình học máy phát hiện gian lận trên luồng giao dịch.',
            'Giảm tỷ lệ cảnh báo giả dưới 5%.', 'SV_DeXuat', v_sv9, 'DaXepLichBaoVe',
            true, true, v_now - interval '50 days', v_now - interval '40 days', v_now - interval '39 days', v_now - interval '55 days', v_now - interval '1 day')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong) VALUES
        (v_tid, v_gv1, 'GVHD', 'HuongDan', v_khoa, v_now - interval '49 days'),
        (v_tid, v_gv2, 'GVPB', 'ChamBaoCao', v_khoa, v_now - interval '10 days');
    INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, nhanxet, thoigiannhap, thoigianchot) VALUES
        (v_tid, v_gv1, NULL, 'DiemGVHD', 8.50, 'Rất chủ động trong quá trình nghiên cứu.', v_now - interval '6 days', v_now - interval '6 days'),
        (v_tid, v_gv2, NULL, 'DiemGVPB', 8.00, 'Thực nghiệm thuyết phục.', v_now - interval '5 days', v_now - interval '5 days');
    INSERT INTO lichbaove (mahoidong, madetai, maphong, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai)
    VALUES (v_hd2, v_tid, v_room1, 1, 'P.A101', v_now - interval '1 hour', v_now + interval '2 hours', 'ChinhThuc')
    RETURNING malich INTO v_lich;
    -- 1 yêu cầu đổi lịch mẫu (ChoDuyet) từ Thư ký GV004 cho Khoa xử lý ở K11
    INSERT INTO yeucau (loaiyeucau, madot, madetai, malichbaove, manguoigui, lydo, noidungdexuat, trangthai, ngaygui)
    VALUES ('DoiLichBaoVe', v_r2, v_tid, v_lich, v_gv4, 'Đề nghị chuyển sang phòng P.B202 có máy chiếu độ phân giải cao.',
            jsonb_build_object('maPhong', v_room3, 'phongBaoVe', 'P.B202', 'thoiGianBatDau', v_now + interval '4 days', 'thoiGianKetThuc', v_now + interval '4 days 2 hours'),
            'ChoDuyet', v_now - interval '30 minutes');

    -- E6. Nhóm 6 (SV011, SV012) — DaCongBoKetQua + 1 Đơn Phúc khảo (ChoXuLy) để test UC-42
    INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao) VALUES (v_r2, v_sv11, false, v_now - interval '58 days') RETURNING manhom INTO v_gid;
    INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi) VALUES
        (v_gid, v_r2, v_sv11, 'DaVao', v_now - interval '58 days', v_now - interval '58 days', v_sv11),
        (v_gid, v_r2, v_sv12, 'DaVao', v_now - interval '58 days', v_now - interval '57 days', v_sv11);
    INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                       khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, ngaycndtxacnhan, ngaygvhdxacnhanthuchien,
                       diemtong, xeploai, ngaycongbo, ngaytao, ngaycapnhat)
    VALUES (v_r2, 'Xây dựng công cụ phân tích log hệ thống phân tán',
            'Tổng hợp và cảnh báo sự cố microservice theo thời gian thực.',
            'Hỗ trợ truy vết lỗi nhanh trên môi trường phân tán.', 'SV_DeXuat', v_sv11, 'DaCongBoKetQua',
            true, true, v_now - interval '55 days', v_now - interval '45 days', v_now - interval '44 days',
            7.85, 'Khá', v_now - interval '1 day', v_now - interval '58 days', v_now - interval '1 day')
    RETURNING madetai INTO v_tid;
    UPDATE nhomsinhvien SET madetai = v_tid WHERE manhom = v_gid;
    INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong) VALUES
        (v_tid, v_gv1, 'GVHD', 'HuongDan', v_khoa, v_now - interval '54 days'),
        (v_tid, v_gv2, 'GVPB', 'ChamBaoCao', v_khoa, v_now - interval '15 days');
    INSERT INTO lichbaove (mahoidong, madetai, maphong, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc, trangthai, ketluan, manguoichotdiem, ngaychotdiem)
    VALUES (v_hd2, v_tid, v_room2, 1, 'P.A102', v_now - interval '4 days', v_now - interval '4 days' + interval '1 hour', 'DaBaoVe', 'Dat', v_gv3, v_now - interval '4 days')
    RETURNING malich INTO v_lich;
    INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, nhanxet, thoigiannhap, thoigianchot)
    VALUES (v_tid, v_gv1, NULL, 'DiemGVHD', 8.20, 'Tốt.', v_now - interval '8 days', v_now - interval '8 days');
    INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, nhanxet, thoigiannhap, thoigianchot)
    VALUES (v_tid, v_gv2, NULL, 'DiemGVPB', 7.50, 'Cần bổ sung phần đánh giá hiệu năng.', v_now - interval '7 days', v_now - interval '7 days')
    RETURNING madiem INTO v_diem;
    INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, nhanxet, thoigiannhap, thoigianchot) VALUES
        (v_tid, v_gv3, v_lich, 'DiemHoiDong', 7.85, 'Đạt.', v_now - interval '4 days', v_now - interval '4 days'),
        (v_tid, v_gv4, v_lich, 'DiemHoiDong', 7.85, 'Đạt.', v_now - interval '4 days', v_now - interval '4 days'),
        (v_tid, v_gv5, v_lich, 'DiemHoiDong', 7.85, 'Đạt.', v_now - interval '4 days', v_now - interval '4 days');
    INSERT INTO tonghopdiem (madetai, lanbaove, diemgvhd, diemgvpb, diemhoidong, diemtong, xeploai, ketluanhd, ketquacuoi, trangthai, manguoicongbo, ngaytinh, ngaycongbo)
    VALUES (v_tid, 1, 8.20, 7.50, 7.85, 7.85, 'Khá', 'Dat', 'Dat', 'DaCongBo', v_khoa, v_now - interval '2 days', v_now - interval '1 day')
    RETURNING matonghop INTO v_th;
    INSERT INTO phuckhao (madetai, madiem, matonghop, manguoigui, lydo, trangthai, ngaygui, diemcu)
    VALUES (v_tid, v_diem, v_th, v_sv11, 'Nhóm đã bổ sung phụ lục benchmark hiệu năng trong bản báo cáo cuối, kính đề nghị Khoa xem xét lại điểm phản biện.',
            'ChoXuLy', v_now - interval '2 hours', 7.50);

    -- =========================================================================
    -- F. ĐỀ XUẤT SỬA CẤU HÌNH GIỮA ĐỢT + MẪU THÔNG BÁO + THÔNG BÁO + NHẬT KÝ
    -- =========================================================================
    v_cfg_json := jsonb_build_object(
        'mocThoiGian', (SELECT jsonb_agg(jsonb_build_object('loaiMoc', loaimoc, 'thoiGianBatDau', thoigianbatdau, 'hanChot', hanchot, 'batBuoc', batbuoc) ORDER BY mamoc) FROM mocthoigian WHERE madot = v_r2),
        'quyTac', jsonb_build_object(
            'soTVToiThieu', 1, 'soTVToiDa', 5, 'dieuKienTinChi', 0, 'soDeTaiToiDaGVHD', 5,
            'nguongTrungLapCanhBao', 25, 'nguongTrungLapChan', 60, 'soLanNopLaiBaoCao', 2, 'soVongSuaDeCuong', 2,
            'soTVHoiDongToiThieu', 3, 'nguongChenhLechDiem', 2, 'soLanBaoVeLaiToiDa', 1, 'soLanGiaHanHoSo', 2, 'soDotCamDangKy', 1
        ),
        'chamDiem', jsonb_build_object(
            'trongSoGVHD', 25, 'trongSoGVPB', 25, 'trongSoHoiDong', 50, 'diemDat', 5,
            'rubric', jsonb_build_array(
                jsonb_build_object('thuTu', 1, 'trongSo', 40, 'nguongDiemLiet', 3),
                jsonb_build_object('thuTu', 2, 'trongSo', 40, 'nguongDiemLiet', 3),
                jsonb_build_object('thuTu', 3, 'trongSo', 20, 'nguongDiemLiet', 2)
            ),
            'thangXepLoai', v_grade_json
        ),
        'module', jsonb_build_object('batBaoCaoGiuaKy', true, 'danhMucHoSoBatBuoc', v_req_docs_json)
    );
    INSERT INTO lichsucauhinhdot (madot, manguoithaydoi, phienban, giatricu, giatrimoi, lydo, ngaythaydoi)
    VALUES (v_r2, v_admin, 1, NULL, v_cfg_json, 'Kích hoạt cấu hình khởi tạo Đợt Demo', v_now - interval '60 days');

    INSERT INTO mauthongbao (loaithongbao, kenhgui, tieudemau, noidungmau, bat, manguoicapnhat, ngaycapnhat) VALUES
        ('NghiepVuNghienCuu', 'TrongHeThong', 'Thông báo nghiệp vụ: {{tenDeTai}}', 'Hệ thống ghi nhận cập nhật mới cho đề tài {{tenDeTai}}.', true, v_admin, v_now),
        ('NhacHan', 'TrongHeThong', 'Nhắc hạn {{tenMoc}}', 'Đề tài {{tenDeTai}} sắp đến hạn {{tenMoc}} vào {{hanChot}}.', true, v_admin, v_now),
        ('BaoVe', 'Email', 'Lịch bảo vệ chính thức {{tenDeTai}}', 'Đề tài {{tenDeTai}} bảo vệ tại phòng {{phongBaoVe}} lúc {{thoiGianBatDau}}.', true, v_admin, v_now);

    INSERT INTO thongbao (manguoidung, loaithongbao, kenhgui, tieude, noidung, loaidoituong, madoituong, trangthaigui, dadoc, ngaygui, ngaytao) VALUES
        (v_gv1,  'NghiepVuNghienCuu', 'TrongHeThong', 'Báo cáo giữa kỳ mới được nộp', 'Nhóm 3 đã nộp báo cáo giữa kỳ. Vào mục Hướng dẫn (GVHD) -> Duyệt giữa kỳ để xem.', 'DeTai', v_tid_nhom3, 'DaGui', false, v_now - interval '1 day', v_now - interval '1 day'),
        (v_khoa, 'NghiepVuNghienCuu', 'TrongHeThong', 'Có yêu cầu ngoại lệ và phúc khảo chờ duyệt', 'Khoa có yêu cầu đổi tên đề tài, đổi lịch bảo vệ và đơn phúc khảo đang chờ xử lý.', NULL, NULL, 'DaGui', false, v_now - interval '1 hour', v_now - interval '1 hour'),
        (v_sv1,  'NghiepVuNghienCuu', 'TrongHeThong', 'Đề xuất đang chờ GVHD xác nhận', 'Đề tài của nhóm đã gửi tới giảng viên Nguyễn Văn An.', NULL, NULL, 'DaGui', false, v_now - interval '3 days', v_now - interval '3 days');

    INSERT INTO nhatkyhethong (manguoidung, hanhdong, loaithucthe, mathucthe, giatrimoi, lydo, thoigian)
    VALUES (v_admin, 'ADD', 'DotDangKy', v_r2, jsonb_build_object('tenDot', 'Nghiên Cứu Khoa Học 2026 - Đợt Demo Đầy Đủ'), 'Khởi tạo dữ liệu demo hoàn chỉnh', v_now);
END $seed$;

COMMIT;

-- Kiểm tra nhanh kết quả nạp
SELECT 'nguoidung' AS bang, count(*) AS so_dong FROM nguoidung
UNION ALL SELECT 'dotdangky', count(*) FROM dotdangky
UNION ALL SELECT 'mocthoigian', count(*) FROM mocthoigian
UNION ALL SELECT 'detai', count(*) FROM detai
UNION ALL SELECT 'giaidoan', count(*) FROM giaidoan
UNION ALL SELECT 'congviec', count(*) FROM congviec
UNION ALL SELECT 'dutoankinhphi', count(*) FROM dutoankinhphi
UNION ALL SELECT 'khoanchikinhphi', count(*) FROM khoanchikinhphi
UNION ALL SELECT 'lichbaove', count(*) FROM lichbaove
UNION ALL SELECT 'phuckhao', count(*) FROM phuckhao
UNION ALL SELECT 'hosoluutru', count(*) FROM hosoluutru
UNION ALL SELECT 'camdangky', count(*) FROM camdangky
ORDER BY bang;
