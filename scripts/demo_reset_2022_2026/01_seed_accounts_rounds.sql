\set ON_ERROR_STOP on
\encoding UTF8

-- CHI CHAY SAU 00_clean_all.sql TREN LOCAL/TEST.
-- Tai khoan demo dung chung mat khau Pass@123.
-- Dot "Nghien Cuu Khoa Hoc 2026 - Hoc Ky 2" la dot nhap TRONG HOAN TOAN: khong co cau hinh dot
-- (cauhinhdot), tieu chi rubric, du lieu wizard, moc thoi gian, nhom hay de tai.
-- Nguoi dung tu cau hinh dot nay tren giao dien.

CREATE EXTENSION IF NOT EXISTS pgcrypto;

BEGIN;

DO $seed$
DECLARE
    v_admin integer;
    v_year integer;
    v_term integer;
    v_round_no integer := 0;
    v_round_id integer;
    v_name text;
    v_start timestamptz;
    v_end timestamptz;
    v_status text;
    v_locked boolean;
    v_milestones jsonb;
    v_wizard jsonb;
    v_wizard_nullable boolean;
    v_codes text[] := ARRAY[
        'DangKyDeTai',
        'NopDeCuong',
        'PhanBienDeCuong',
        'XacNhanThucHien',
        'BaoCaoGiuaKy',
        'BaoCaoCuoiKy',
        'ChamGVHD',
        'ChamGVPB',
        'BaoVe',
        'SuaSauBaoVe',
        'PhucKhao',
        'HoSoLuuTru',
        'NghiemThu'
    ];
    v_titles text[] := ARRAY[
        'Đăng ký đề tài',
        'Nộp đề cương',
        'Phản biện đề cương',
        'Xác nhận thực hiện',
        'Báo cáo giữa kỳ',
        'Báo cáo cuối kỳ',
        'Chấm GVHD',
        'Chấm GVPB',
        'Bảo vệ',
        'Sửa sau bảo vệ',
        'Phúc khảo',
        'Hồ sơ lưu trữ',
        'Nghiệm thu'
    ];
    v_offsets integer[] := ARRAY[
        14, 28, 42, 56, 70, 84, 98,
        112, 126, 140, 154, 168, 180
    ];
    v_index integer;
    v_open timestamptz;
    v_close timestamptz;
BEGIN
    IF EXISTS (SELECT 1 FROM nguoidung) OR EXISTS (SELECT 1 FROM dotdangky) THEN
        RAISE EXCEPTION 'Database is not clean. Run 00_clean_all.sql first.';
    END IF;

    INSERT INTO nguoidung (maso, hoten, email, password_hash, vairohethong, khoa, dakhoa, daxoa, ngaytao)
    SELECT v.maso, v.hoten, v.maso || '@example.edu.vn',
           crypt('Pass@123', gen_salt('bf', 10)),
           v.vaitro, v.khoa, false, false, now()
    FROM (VALUES
        ('AD001', 'Quản trị hệ thống', 'Admin', NULL::text),
        ('KH001', 'Khoa', 'Khoa', 'Khoa Công nghệ phần mềm'),
        ('GV001', 'Nguyễn Văn An', 'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV002', 'Lê Thị Cẩm', 'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV003', 'Phạm Quốc Dũng', 'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV004', 'Hoàng Minh Em', 'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('GV005', 'Vũ Thanh Giang', 'GiangVien', 'Khoa Công nghệ phần mềm'),
        ('SV001', 'Lê Thịnh', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV002', 'Nguyễn Minh Anh', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV003', 'Trần Quốc Huy', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV004', 'Lê Thu Hà', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV005', 'Phạm Gia Bảo', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV006', 'Võ Ngọc Châu', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV007', 'Đỗ Hoàng Duy', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV008', 'Bùi Khánh Linh', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV009', 'Ngô Anh Khoa', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV010', 'Đinh Thảo My', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV011', 'Phan Tuấn Kiệt', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV012', 'Hồ Mai Phương', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV013', 'Dương Quang Vinh', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV014', 'Lý Bảo Ngọc', 'SinhVien', 'Khoa Công nghệ phần mềm'),
        ('SV015', 'Mai Đức Thắng', 'SinhVien', 'Khoa Công nghệ phần mềm')
    ) AS v(maso, hoten, vaitro, khoa);

    SELECT manguoidung
    INTO v_admin
    FROM nguoidung
    WHERE maso = 'AD001';

    -- Cot dulieuwizardnhap cua dot nhap de NULL neu cot cho phep NULL; neu cot NOT NULL thi dung '{}'.
    SELECT (is_nullable = 'YES')
    INTO v_wizard_nullable
    FROM information_schema.columns
    WHERE table_schema = 'public'
      AND table_name = 'dotdangky'
      AND column_name = 'dulieuwizardnhap';
    v_wizard_nullable := COALESCE(v_wizard_nullable, true);

    FOR v_year IN 2022..2026 LOOP
        FOR v_term IN 1..2 LOOP
            v_round_no := v_round_no + 1;
            v_name := format(
                'Nghiên Cứu Khoa Học %s - Học Kỳ %s',
                v_year,
                v_term
            );

            IF v_term = 1 THEN
                v_start := make_timestamptz(v_year, 1, 1, 0, 0, 0, 'Asia/Ho_Chi_Minh');
                v_end := make_timestamptz(v_year, 6, 30, 23, 59, 0, 'Asia/Ho_Chi_Minh');
            ELSE
                v_start := make_timestamptz(v_year, 7, 1, 0, 0, 0, 'Asia/Ho_Chi_Minh');
                v_end := make_timestamptz(v_year, 12, 31, 23, 59, 0, 'Asia/Ho_Chi_Minh');
            END IF;

            v_status := CASE
                WHEN v_year = 2026 AND v_term = 2 THEN 'Nhap'
                ELSE 'KetThuc'
            END;
            v_locked := v_status = 'KetThuc';
            v_milestones := '[]'::jsonb;

            IF v_locked THEN
                FOR v_index IN 1..array_length(v_codes, 1)
                LOOP
                    v_open := v_start + (v_offsets[v_index] - 7) * interval '1 day';
                    v_close := v_start + v_offsets[v_index] * interval '1 day';
                    v_milestones := v_milestones || jsonb_build_array(
                        jsonb_build_object(
                            'loaiMoc', v_codes[v_index],
                            'thoiGianBatDau', v_open,
                            'hanChot', v_close,
                            'batBuoc', true
                        )
                    );
                END LOOP;
            END IF;

            v_wizard := jsonb_build_object(
                'mocThoiGian', v_milestones,
                'quyTac', jsonb_build_object(
                    'soTVToiThieu', 2,
                    'soTVToiDa', 5,
                    'dieuKienTinChi', 30,
                    'soDeTaiToiDaGVHD', 5,
                    'nguongTrungLapCanhBao', 25,
                    'nguongTrungLapChan', 40,
                    'soLanNopLaiBaoCao', 2,
                    'soVongSuaDeCuong', 2,
                    'soTVHoiDongToiThieu', 3,
                    'nguongChenhLechDiem', 2,
                    'soLanBaoVeLaiToiDa', 1,
                    'soLanGiaHanHoSo', 1,
                    'soDotCamDangKy', 2
                ),
                'chamDiem', jsonb_build_object(
                    'trongSoGVHD', 30,
                    'trongSoGVPB', 30,
                    'trongSoHoiDong', 40,
                    'diemDat', 5,
                    'rubric', jsonb_build_array(
                        jsonb_build_object('thuTu', 1, 'trongSo', 40, 'nguongDiemLiet', 3),
                        jsonb_build_object('thuTu', 2, 'trongSo', 40, 'nguongDiemLiet', 3),
                        jsonb_build_object('thuTu', 3, 'trongSo', 20, 'nguongDiemLiet', 2)
                    ),
                    'thangXepLoai', jsonb_build_array(
                        jsonb_build_object('ten', 'Không đạt', 'tu', 0, 'den', 5),
                        jsonb_build_object('ten', 'Đạt', 'tu', 5, 'den', 7),
                        jsonb_build_object('ten', 'Khá', 'tu', 7, 'den', 8.5),
                        jsonb_build_object('ten', 'Giỏi', 'tu', 8.5, 'den', 10)
                    )
                ),
                'module', jsonb_build_object(
                    'batBaoCaoGiuaKy', true,
                    'danhMucHoSoBatBuoc',
                    jsonb_build_array('DeCuong', 'BaoCaoCuoiKy', 'SourceCode')
                )
            );

            INSERT INTO dotdangky (
                tendot,
                ngaybatdau,
                ngayketthuc,
                trangthai,
                dakhoacauhinh,
                manguoitao,
                ngaytao,
                ngaykichhoat,
                thutukichhoat,
                daxoa,
                dulieuwizardnhap
            )
            VALUES (
                v_name,
                v_start,
                v_end,
                v_status,
                v_locked,
                v_admin,
                CASE WHEN v_locked THEN v_start - interval '30 days' ELSE now() END,
                CASE WHEN v_locked THEN v_start - interval '20 days' END,
                CASE WHEN v_locked THEN v_round_no END,
                false,
                CASE
                    WHEN v_locked THEN v_wizard
                    WHEN v_wizard_nullable THEN NULL::jsonb
                    ELSE '{}'::jsonb
                END
            )
            RETURNING madot INTO v_round_id;

            -- Chi dot da ket thuc moi duoc seed cau hinh dot, rubric va moc thoi gian.
            -- Dot nhap (2026 - Hoc Ky 2) giu trong hoan toan de nguoi dung tu cau hinh.
            IF v_locked THEN
                INSERT INTO cauhinhdot (
                    madot, sotvtoithieu, sotvtoida, dieukientinchi, sodetaitoidagvhd,
                    nguongtrunglapcanhbao, nguongtrunglapchan, solannoplaibaocao,
                    sovongsuadecuong, sotvhoidongtoithieu, nguongchenhlechdiem,
                    solanbaovelaitoida, solangiahanhoso, sodotcamdangky, batbaocaogiuaky,
                    chophepboquabuockanban, trongsogvhd, trongsogvpb, trongsohoidong,
                    diemdat, thangxeploai, danhmuchosobatbuoc, ngaytao
                )
                VALUES (
                    v_round_id, 2, 5, 30, 5, 25, 40, 2, 2, 3, 2, 1, 1, 2, true,
                    false, 30, 30, 40, 5,
                    '[{"ten":"Không đạt","tu":0,"den":5},{"ten":"Đạt","tu":5,"den":7},{"ten":"Khá","tu":7,"den":8.5},{"ten":"Giỏi","tu":8.5,"den":10}]'::jsonb,
                    '["DeCuong","BaoCaoCuoiKy","SourceCode"]'::jsonb,
                    v_start - interval '30 days'
                );

                INSERT INTO tieuchirubric (madot, tentieuchi, trongso, nguongdiemliet, thutu)
                VALUES
                    (v_round_id, 'Nội dung báo cáo và phương pháp nghiên cứu', 40, 3, 1),
                    (v_round_id, 'Sản phẩm, mã nguồn và kết quả thực nghiệm', 40, 3, 2),
                    (v_round_id, 'Thuyết trình và trả lời phản biện', 20, 2, 3);

                FOR v_index IN 1..array_length(v_codes, 1)
                LOOP
                    v_open := v_start + (v_offsets[v_index] - 7) * interval '1 day';
                    v_close := v_start + v_offsets[v_index] * interval '1 day';

                    INSERT INTO mocthoigian (
                        madot, loaimoc, tenmoc, thoigianbatdau, hanchot, batbuoc
                    )
                    VALUES (
                        v_round_id,
                        v_codes[v_index],
                        v_titles[v_index],
                        v_open,
                        v_close,
                        true
                    );
                END LOOP;
            END IF;
        END LOOP;
    END LOOP;
END $seed$;

COMMIT;

SELECT vairohethong, COUNT(*) AS so_tai_khoan
FROM nguoidung
WHERE maso IN ('AD001', 'GV001', 'GV002', 'GV003', 'GV004', 'GV005',
               'SV001', 'SV002', 'SV003', 'SV004', 'SV005', 'SV006', 'SV007',
               'SV008', 'SV009', 'SV010', 'SV011', 'SV012', 'SV013', 'SV014', 'SV015')
GROUP BY vairohethong
ORDER BY vairohethong;

SELECT
    tendot,
    trangthai,
    dakhoacauhinh,
    ngaybatdau AT TIME ZONE 'Asia/Ho_Chi_Minh' AS bat_dau_gio_viet_nam,
    ngayketthuc AT TIME ZONE 'Asia/Ho_Chi_Minh' AS ket_thuc_gio_viet_nam,
    (SELECT COUNT(*) FROM mocthoigian m WHERE m.madot = d.madot) AS so_moc,
    EXISTS (SELECT 1 FROM cauhinhdot c WHERE c.madot = d.madot) AS co_cau_hinh,
    (SELECT COUNT(*) FROM tieuchirubric r WHERE r.madot = d.madot) AS so_rubric
FROM dotdangky d
ORDER BY ngaybatdau;