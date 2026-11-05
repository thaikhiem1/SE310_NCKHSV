-- SE310_NCKHSV / UC04 - 10 historical semester rounds (2022-2026).
-- RUN ON AN ISOLATED LOCAL/TEST DATABASE ONLY. Does not modify existing rounds.
-- Each seeded round is an editable 'Nhap' with a COMPLETE, validator-compatible Wizard draft.
-- No activation: UC04 enforces at most one simultaneously active round.
-- Re-running this seed skips matching non-deleted names (idempotent by seeded name).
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
    v_wizard jsonb;
    v_milestones jsonb;
    v_codes text[] := ARRAY[
        'DangKyDeTai', 'NopDeCuong', 'PhanBienDeCuong', 'XacNhanThucHien',
        'BaoCaoGiuaKy', 'BaoCaoCuoiKy', 'ChamGVHD', 'ChamGVPB',
        'BaoVe', 'SuaSauBaoVe', 'PhucKhao', 'HoSoLuuTru', 'NghiemThu'
    ];
    v_offsets integer[] := ARRAY[12,25,36,45,65,90,103,109,117,127,136,143,148];
    v_index integer;
    v_open timestamptz;
    v_close timestamptz;
    v_inserted integer := 0;
BEGIN
    SELECT manguoidung INTO v_admin
    FROM nguoidung
    WHERE vairohethong = 'Admin' AND dakhoa = false AND daxoa = false
    ORDER BY manguoidung LIMIT 1;

    IF v_admin IS NULL THEN
        RAISE EXCEPTION 'No active Admin in nguoidung. Run local Admin bootstrap first; seed aborted.';
    END IF;

    FOR v_year IN 2022..2026 LOOP
        FOR v_term IN 1..2 LOOP
            v_name := format('Nghien Cuu Khoa Hoc %s - Hoc Ky %s', v_year, v_term);
            IF EXISTS (SELECT 1 FROM dotdangky WHERE tendot = v_name AND daxoa = false) THEN
                RAISE NOTICE 'Skip existing: %', v_name;
                CONTINUE;
            END IF;

            -- Semester windows are historical and fall wholly inside each named calendar year.
            -- Semester 1: Jan 1-May 31; semester 2: Jun 1-Oct 31 (all past by Nov 5, 2026).
            IF v_term = 1 THEN
                v_start := make_timestamptz(v_year, 1, 1, 0, 0, 0, 'Asia/Ho_Chi_Minh');
                v_end   := make_timestamptz(v_year, 5, 31, 23, 59, 0, 'Asia/Ho_Chi_Minh');
            ELSE
                v_start := make_timestamptz(v_year, 6, 1, 0, 0, 0, 'Asia/Ho_Chi_Minh');
                v_end   := make_timestamptz(v_year, 10, 31, 23, 59, 0, 'Asia/Ho_Chi_Minh');
            END IF;

            v_milestones := '[]'::jsonb;
            FOR v_index IN 1..array_length(v_codes, 1) LOOP
                v_open := CASE WHEN v_index = 1 THEN v_start + interval '1 day' ELSE NULL END;
                v_close := v_start + (v_offsets[v_index] || ' days')::interval;
                v_milestones := v_milestones || jsonb_build_array(jsonb_build_object(
                    'loaiMoc', v_codes[v_index],
                    'thoiGianBatDau', v_open,
                    'hanChot', v_close,
                    'batBuoc', true
                ));
            END LOOP;

            v_wizard := jsonb_build_object(
                'mocThoiGian', v_milestones,
                'quyTac', jsonb_build_object(
                    'soTVToiThieu', 2, 'soTVToiDa', 5,
                    'dieuKienTinChi', 30, 'soDeTaiToiDaGVHD', 5,
                    'nguongTrungLapCanhBao', 25, 'nguongTrungLapChan', 40,
                    'soLanNopLaiBaoCao', 2, 'soVongSuaDeCuong', 2,
                    'soTVHoiDongToiThieu', 3, 'nguongChenhLechDiem', 2,
                    'soLanBaoVeLaiToiDa', 1, 'soLanGiaHanHoSo', 1,
                    'soDotCamDangKy', 2
                ),
                'chamDiem', jsonb_build_object(
                    'trongSoGVHD', 30, 'trongSoGVPB', 30, 'trongSoHoiDong', 40,
                    'diemDat', 5,
                    'rubric', jsonb_build_array(
                        jsonb_build_object('thuTu', 1, 'trongSo', 40, 'nguongDiemLiet', 3),
                        jsonb_build_object('thuTu', 2, 'trongSo', 35, 'nguongDiemLiet', 3),
                        jsonb_build_object('thuTu', 3, 'trongSo', 25, 'nguongDiemLiet', 3)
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
                    'danhMucHoSoBatBuoc', jsonb_build_array('DE_CUONG', 'BAO_CAO_CUOI_KY', 'SOURCE_CODE')
                )
            );

            INSERT INTO dotdangky
                (tendot, ngaybatdau, ngayketthuc, trangthai, dakhoacauhinh,
                 manguoitao, ngaytao, daxoa, dulieuwizardnhap)
            VALUES
                (v_name, v_start, v_end, 'Nhap', false,
                 v_admin, now(), false, v_wizard)
            RETURNING madot INTO v_id;

            v_inserted := v_inserted + 1;
            RAISE NOTICE 'Created #%: %', v_id, v_name;
        END LOOP;
    END LOOP;
    RAISE NOTICE 'Inserted % rounds; previously existing matching rounds were skipped.', v_inserted;
END $seed$;
COMMIT;

-- Inspect seeded rounds:
SELECT madot, tendot, ngaybatdau AT TIME ZONE 'Asia/Ho_Chi_Minh' AS bat_dau_gmt7,
       ngayketthuc AT TIME ZONE 'Asia/Ho_Chi_Minh' AS ket_thuc_gmt7,
       trangthai, jsonb_array_length(dulieuwizardnhap->'mocThoiGian') AS so_moc
FROM dotdangky
WHERE tendot LIKE 'Nghien Cuu Khoa Hoc 202% - Hoc Ky %' AND daxoa = false
ORDER BY ngaybatdau;
