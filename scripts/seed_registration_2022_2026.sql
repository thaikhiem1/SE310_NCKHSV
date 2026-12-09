
-- SE310_NCKHSV / UC04
-- 10 research registration rounds, 5 academic years: 2022-2027.
--
-- Hoc ky 1: 01/06 - 31/12 (nam hien tai).
-- Hoc ky 2: 01/01 - 30/06 (nam ke tiep).
--
-- Chi chay tren database local/test.
--
-- Neu dot chua ton tai: INSERT day du Wizard.
-- Neu dot da ton tai, trang thai Nhap va chua khoa:
--   UPDATE thoi gian dot va 13 moc thoi gian.
--   Giu nguyen quy tac, rubric, trong so, module.
-- Neu dot da kich hoat/ket thuc/khoa: BO QUA.
--
-- Khong xoa du lieu, khong kich hoat dot.
-- Ten dot duoc giu nguyen de khop voi seed cu.

BEGIN;

DO $seed$
DECLARE
    v_admin integer;
    v_year integer;
    v_term integer;

    v_name text;
    v_start timestamptz;
    v_end timestamptz;

    v_id integer;
    v_matches integer;

    v_wizard jsonb;
    v_milestones jsonb;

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

    v_offsets integer[] := ARRAY[
        12, 25, 36, 45, 65, 90, 103,
        109, 117, 127, 136, 143, 148
    ];

    v_index integer;
    v_open timestamptz;
    v_close timestamptz;

    v_inserted integer := 0;
    v_updated integer := 0;
    v_skipped integer := 0;

BEGIN

    -- 1. Tim tai khoan Admin hop le.

    SELECT manguoidung
    INTO v_admin
    FROM nguoidung
    WHERE vairohethong = 'Admin'
      AND dakhoa = false
      AND daxoa = false
    ORDER BY manguoidung
    LIMIT 1;

    IF v_admin IS NULL THEN
        RAISE EXCEPTION
            'No active Admin found in nguoidung.';
    END IF;


    -- 2. Tao 10 dot cua 5 nam hoc.

    FOR v_year IN 2022..2026 LOOP

        FOR v_term IN 1..2 LOOP

            v_name := format(
                'Nghiên Cứu Khoa Học %s - Học Kỳ %s',
                v_year,
                v_term
            );


            -- 3. Tinh thoi gian hoc ky.

            IF v_term = 1 THEN

                -- HK1: 01/06 - 31/12
                -- Trong nam bat dau nam hoc.

                v_start := make_timestamptz(
                    v_year, 6, 1,
                    0, 0, 0,
                    'Asia/Ho_Chi_Minh'
                );

                v_end := make_timestamptz(
                    v_year, 12, 31,
                    23, 59, 0,
                    'Asia/Ho_Chi_Minh'
                );

            ELSE

                -- HK2: 01/01 - 30/06
                -- Cua nam ke tiep.

                v_start := make_timestamptz(
                    v_year + 1, 1, 1,
                    0, 0, 0,
                    'Asia/Ho_Chi_Minh'
                );

                v_end := make_timestamptz(
                    v_year + 1, 6, 30,
                    23, 59, 0,
                    'Asia/Ho_Chi_Minh'
                );

            END IF;


            -- 4. Tao 13 moc thoi gian.
            -- Cac offset tinh tu ngay bat dau HK.
            -- Tat ca deu nam trong thoi gian dot.

            v_milestones := '[]'::jsonb;

            FOR v_index IN 1..array_length(v_codes, 1)
            LOOP

                v_open := CASE
                    WHEN v_index = 1
                    THEN v_start + interval '1 day'
                    ELSE NULL
                END;

                v_close :=
                    v_start
                    + (v_offsets[v_index] || ' days')::interval;

                v_milestones :=
                    v_milestones ||
                    jsonb_build_array(
                        jsonb_build_object(
                            'loaiMoc',
                            v_codes[v_index],

                            'thoiGianBatDau',
                            v_open,

                            'hanChot',
                            v_close,

                            'batBuoc',
                            true
                        )
                    );

            END LOOP;


            -- 5. Tao Wizard mac dinh.
            -- Dung cho cac dot moi.

            v_wizard := jsonb_build_object(

                'mocThoiGian',
                v_milestones,

                'quyTac',
                jsonb_build_object(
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

                'chamDiem',
                jsonb_build_object(
                    'trongSoGVHD', 30,
                    'trongSoGVPB', 30,
                    'trongSoHoiDong', 40,

                    'diemDat', 5,

                    'rubric',
                    jsonb_build_array(
                        jsonb_build_object(
                            'thuTu', 1,
                            'trongSo', 40,
                            'nguongDiemLiet', 3
                        ),

                        jsonb_build_object(
                            'thuTu', 2,
                            'trongSo', 35,
                            'nguongDiemLiet', 3
                        ),

                        jsonb_build_object(
                            'thuTu', 3,
                            'trongSo', 25,
                            'nguongDiemLiet', 3
                        )
                    ),

                    'thangXepLoai',
                    jsonb_build_array(
                        jsonb_build_object(
                            'ten', 'Không đạt',
                            'tu', 0,
                            'den', 5
                        ),

                        jsonb_build_object(
                            'ten', 'Đạt',
                            'tu', 5,
                            'den', 7
                        ),

                        jsonb_build_object(
                            'ten', 'Khá',
                            'tu', 7,
                            'den', 8.5
                        ),

                        jsonb_build_object(
                            'ten', 'Giỏi',
                            'tu', 8.5,
                            'den', 10
                        )
                    )
                ),

                'module',
                jsonb_build_object(
                    'batBaoCaoGiuaKy', true,

                    'danhMucHoSoBatBuoc',
                    jsonb_build_array(
                        'DE_CUONG',
                        'BAO_CAO_CUOI_KY',
                        'SOURCE_CODE'
                    )
                )
            );


            -- 6. Kiem tra dot da ton tai.

            SELECT COUNT(*), MIN(madot)
            INTO v_matches, v_id
            FROM dotdangky
            WHERE tendot = v_name
              AND daxoa = false;

            IF v_matches > 1 THEN
                RAISE EXCEPTION
                    'Duplicate round names found: %',
                    v_name;
            END IF;


            -- 7. Neu da ton tai thi cap nhat.
            -- Chi cap nhat dot Nhap, chua khoa.
            -- Giu nguyen quy tac va rubric cu.

            IF v_matches = 1 THEN

                UPDATE dotdangky
                SET
                    ngaybatdau = v_start,
                    ngayketthuc = v_end,

                    dulieuwizardnhap = CASE
                        WHEN dulieuwizardnhap IS NULL
                        THEN v_wizard
                        ELSE jsonb_set(
                            dulieuwizardnhap,
                            '{mocThoiGian}',
                            v_milestones,
                            true
                        )
                    END

                WHERE madot = v_id
                  AND trangthai = 'Nhap'
                  AND dakhoacauhinh = false
                  AND daxoa = false;

                IF FOUND THEN

                    v_updated := v_updated + 1;

                    RAISE NOTICE
                        'Updated #%: %',
                        v_id,
                        v_name;

                ELSE

                    v_skipped := v_skipped + 1;

                    RAISE NOTICE
                        'Skipped locked/non-draft #%: %',
                        v_id,
                        v_name;

                END IF;


            -- 8. Neu chua ton tai thi tao moi.

            ELSE

                INSERT INTO dotdangky (
                    tendot,
                    ngaybatdau,
                    ngayketthuc,
                    trangthai,
                    dakhoacauhinh,
                    manguoitao,
                    ngaytao,
                    daxoa,
                    dulieuwizardnhap
                )

                VALUES (
                    v_name,
                    v_start,
                    v_end,
                    'Nhap',
                    false,
                    v_admin,
                    now(),
                    false,
                    v_wizard
                )

                RETURNING madot INTO v_id;

                v_inserted := v_inserted + 1;

                RAISE NOTICE
                    'Created #%: %',
                    v_id,
                    v_name;

            END IF;

        END LOOP;

    END LOOP;


    -- 9. Tong ket.

    RAISE NOTICE
        'Finished: inserted %, updated %, skipped %.',
        v_inserted,
        v_updated,
        v_skipped;

END $seed$;

COMMIT;


-- 10. Kiem tra du lieu sau khi chay.

SELECT
    madot,
    tendot,

    ngaybatdau AT TIME ZONE
        'Asia/Ho_Chi_Minh' AS bat_dau_gmt7,

    ngayketthuc AT TIME ZONE
        'Asia/Ho_Chi_Minh' AS ket_thuc_gmt7,

    trangthai,

    jsonb_array_length(
        dulieuwizardnhap->'mocThoiGian'
    ) AS so_moc

FROM dotdangky

WHERE tendot LIKE
    'Nghiên Cứu Khoa Học 202% - Học Kỳ %'
    AND daxoa = false

ORDER BY ngaybatdau, madot;
