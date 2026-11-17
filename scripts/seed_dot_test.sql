-- Chuẩn bị đợt và tài khoản để thử nghiệm đầy đủ giai đoạn đề cương (chỉ dùng cho môi trường phát triển).
-- Thứ tự chạy:  seed_nguoidung.sql -> seed_dot_test.sql -> seed_khoa_duyet_de_tai.sql -> seed_de_cuong_trang_thai.sql
-- Chạy lại nhiều lần an toàn, không sửa dữ liệu đã có:
--  * Nếu đã có đợt ĐANG KÍCH HOẠT: dùng đợt đó, chỉ bổ sung cấu hình và các mốc còn thiếu.
--  * Nếu chưa có: tạo "Dot thu nghiem" đang kích hoạt.
--  * Đủ 13 mốc, đều bắt buộc, hạn tăng dần theo đúng thứ tự và không vượt ngày kết thúc đợt.
--  * Tạo thêm tài khoản demo SV013 đến SV016 (mật khẩu Pass@123) để thử các tình huống của sinh viên:
--      SV013  chưa có nhóm                      -> tab Nộp đề cương báo "chưa có nhóm"
--      SV014  chủ nhiệm, nhóm 2 người, chưa đề tài (thành viên SV015)  -> báo "chưa có đề tài"
--      SV015  thành viên của nhóm SV014         -> thử quyền của thành viên
--      SV016  chủ nhiệm nhóm chỉ 1 người        -> thử chặn khi nhóm thiếu thành viên tối thiểu
DO $$
DECLARE
    v_madot int;
    v_leader int;
    v_member int;
    v_group int;
    v_pair text[];
BEGIN
    SELECT madot INTO v_madot
    FROM dotdangky
    WHERE trangthai = 'DaKichHoat' AND daxoa = false
    ORDER BY thutukichhoat DESC NULLS LAST
    LIMIT 1;

    IF v_madot IS NULL THEN
        INSERT INTO dotdangky (tendot, ngaybatdau, ngayketthuc, trangthai, dakhoacauhinh, manguoitao, ngaytao,
                               ngaykichhoat, thutukichhoat, daxoa)
        VALUES ('Dot thu nghiem', now() - interval '2 days', now() + interval '150 days', 'DaKichHoat', true,
                (SELECT manguoidung FROM nguoidung WHERE maso = 'AD001'), now(), now(),
                (SELECT COALESCE(MAX(thutukichhoat), 0) + 1 FROM dotdangky), false)
        RETURNING madot INTO v_madot;
    END IF;

    -- Cấu hình: hạn mức GVHD 5, nhóm 2-4 thành viên, tín chỉ 30, số vòng sửa đề cương 2 (chỉ thêm nếu đợt chưa có).
    INSERT INTO cauhinhdot (madot, sotvtoithieu, sotvtoida, dieukientinchi, sodetaitoidagvhd, nguongtrunglapcanhbao,
                            nguongtrunglapchan, solannoplaibaocao, sovongsuadecuong, sotvhoidongtoithieu,
                            nguongchenhlechdiem, solanbaovelaitoida, solangiahanhoso, sodotcamdangky, batbaocaogiuaky,
                            chophepboquabuockanban, trongsogvhd, trongsogvpb, trongsohoidong, diemdat, thangxeploai,
                            danhmuchosobatbuoc, ngaytao)
    SELECT v_madot, 2, 4, 30, 5, 50, 80, 1, 2, 3, 2, 1, 1, 1, true, false, 30, 30, 40, 5,
           '[{"ten":"Không đạt","tu":0,"den":5},{"ten":"Đạt","tu":5,"den":7},{"ten":"Khá","tu":7,"den":8.5},{"ten":"Giỏi","tu":8.5,"den":10}]'::jsonb,
           '["DE_CUONG","BAO_CAO_CUOI_KY","SOURCE_CODE"]'::jsonb, now()
    WHERE NOT EXISTS (SELECT 1 FROM cauhinhdot WHERE madot = v_madot);

    -- 13 mốc còn thiếu. Hạn tăng dần, không vượt ngày kết thúc đợt (trừ 1 ngày); ngày mở không trước ngày bắt đầu đợt.
    INSERT INTO mocthoigian (madot, loaimoc, tenmoc, hanchot, batbuoc, thoigianbatdau)
    SELECT d.madot, m.loai, m.ten,
           LEAST(now() + (m.ngay || ' days')::interval, d.ngayketthuc - interval '1 day'),
           true,
           GREATEST(now() - interval '1 day', d.ngaybatdau)
    FROM dotdangky d
    CROSS JOIN (VALUES
        ('DangKyDeTai',     'Dang ky de tai',      10),
        ('NopDeCuong',      'Nop de cuong',        20),
        ('PhanBienDeCuong', 'Phan bien de cuong',  30),
        ('XacNhanThucHien', 'Xac nhan thuc hien',  40),
        ('BaoCaoGiuaKy',    'Bao cao giua ky',     60),
        ('BaoCaoCuoiKy',    'Bao cao cuoi ky',     80),
        ('ChamGVHD',        'Cham GVHD',           85),
        ('ChamGVPB',        'Cham GVPB',           88),
        ('BaoVe',           'Bao ve',              95),
        ('SuaSauBaoVe',     'Sua sau bao ve',     100),
        ('PhucKhao',        'Phuc khao',          105),
        ('HoSoLuuTru',      'Ho so luu tru',      110),
        ('NghiemThu',       'Nghiem thu',         115)
    ) AS m(loai, ten, ngay)
    WHERE d.madot = v_madot
      AND NOT EXISTS (SELECT 1 FROM mocthoigian x WHERE x.madot = d.madot AND x.loaimoc = m.loai);

    -- Tài khoản sinh viên demo (cùng mật khẩu với seed_nguoidung.sql).
    INSERT INTO nguoidung (maso, hoten, email, password_hash, vairohethong, khoa, dakhoa, daxoa, ngaytao)
    SELECT v.maso, v.hoten, v.email, crypt('Pass@123', gen_salt('bf', 10)), 'SinhVien', 'Khoa Công nghệ phần mềm', false, false, now()
    FROM (VALUES
        ('SV013', 'Trương Gia Hân',  'sv013@example.edu.vn'),
        ('SV014', 'Lý Quang Vinh',   'sv014@example.edu.vn'),
        ('SV015', 'Mai Thanh Tâm',   'sv015@example.edu.vn'),
        ('SV016', 'Cao Bảo Ngọc',    'sv016@example.edu.vn')
    ) AS v(maso, hoten, email)
    ON CONFLICT DO NOTHING;

    -- Nhóm demo (không có đề tài). Dòng thành viên của chủ nhiệm được tạo đủ vì hệ thống đếm thuần bảng thanhviennhom.
    FOREACH v_pair SLICE 1 IN ARRAY ARRAY[ARRAY['SV014', 'SV015'], ARRAY['SV016', '']] LOOP
        SELECT manguoidung INTO v_leader FROM nguoidung WHERE maso = v_pair[1];
        SELECT manguoidung INTO v_member FROM nguoidung WHERE maso = NULLIF(v_pair[2], '');
        CONTINUE WHEN v_leader IS NULL;

        SELECT manhom INTO v_group FROM nhomsinhvien
            WHERE madot = v_madot AND matruongnhom = v_leader AND daxoa = false LIMIT 1;
        IF v_group IS NULL THEN
            -- Bỏ qua nếu sinh viên này đã ở nhóm khác trong đợt.
            CONTINUE WHEN EXISTS (SELECT 1 FROM thanhviennhom
                                  WHERE madot = v_madot AND masinhvien = v_leader AND trangthai = 'DaVao');
            INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao)
            VALUES (v_madot, v_leader, false, now() - interval '1 day')
            RETURNING manhom INTO v_group;
        END IF;

        INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
        SELECT v_group, v_madot, v_leader, 'DaVao', now() - interval '1 day', now() - interval '1 day', v_leader
        WHERE NOT EXISTS (SELECT 1 FROM thanhviennhom WHERE manhom = v_group AND masinhvien = v_leader AND trangthai = 'DaVao');

        IF v_member IS NOT NULL THEN
            INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
            SELECT v_group, v_madot, v_member, 'DaVao', now() - interval '1 day', now() - interval '20 hours', v_leader
            WHERE NOT EXISTS (SELECT 1 FROM thanhviennhom
                              WHERE madot = v_madot AND masinhvien = v_member AND trangthai = 'DaVao');
        END IF;
    END LOOP;

    RAISE NOTICE 'Da chuan bi dot #%', v_madot;
END $$;

SELECT d.madot, d.tendot, d.trangthai, d.ngaybatdau::date AS bat_dau, d.ngayketthuc::date AS ket_thuc
FROM dotdangky d WHERE d.trangthai = 'DaKichHoat' AND d.daxoa = false;

SELECT loaimoc, thoigianbatdau::date AS mo, hanchot::date AS han, batbuoc
FROM mocthoigian
WHERE madot = (SELECT madot FROM dotdangky WHERE trangthai = 'DaKichHoat' AND daxoa = false ORDER BY thutukichhoat DESC NULLS LAST LIMIT 1)
ORDER BY hanchot;

SELECT u.maso, u.hoten,
       CASE WHEN g.manhom IS NULL THEN 'chua co nhom' ELSE 'nhom #' || g.manhom END AS nhom,
       (SELECT count(*) FROM thanhviennhom t WHERE t.manhom = g.manhom AND t.trangthai = 'DaVao') AS so_thanh_vien
FROM nguoidung u
LEFT JOIN nhomsinhvien g ON g.matruongnhom = u.manguoidung AND g.daxoa = false
WHERE u.maso IN ('SV013', 'SV014', 'SV015', 'SV016')
ORDER BY u.maso;
