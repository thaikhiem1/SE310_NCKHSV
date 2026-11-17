-- Dữ liệu thử nghiệm giai đoạn Đề cương và Phản biện đề cương.
-- Chạy SAU seed_khoa_duyet_de_tai.sql: dùng 6 đề tài [ISS27-01..06] của script đó và đặt mỗi đề tài ở một bước khác nhau,
-- kèm dữ liệu liên quan (phiên bản đề cương, nhận xét GVHD, phân công GVPB) để thử thao tác từng vai trò.
-- Chạy lại nhiều lần an toàn (cập nhật lại trạng thái, không tạo trùng).
--
--   ISS27-01  ChoNopDeCuong          chưa nộp đề cương                     -> thử nộp đề cương (SV chủ nhiệm)
--   ISS27-02  ChoGVHDKiemTra         đã nộp, chờ GVHD kiểm tra             -> thử GVHD chuyển phản biện hoặc yêu cầu sửa
--   ISS27-03  ChoPhanCongGVPB        GVHD đã xác nhận, chờ Khoa phân công  -> thử Khoa phân công GVPB
--   ISS27-04  ChoPhanBien            đã có GVPB                            -> thử GVPB phản biện
--   ISS27-05  ChoKhoaXacNhanDeCuong  GVPB đã chấm Đạt                      -> thử Khoa xác nhận Đạt hoặc Không đạt
--   ISS27-06  DeCuongCanSua          GVHD trả về, nhóm cần sửa và nộp lại  -> thử nộp lại
-- Muốn đổi trạng thái khác cho một đề tài: UPDATE detai SET trangthai = '...' WHERE madetai = N;
--
-- Thứ tự chạy trọn bộ:  seed_nguoidung -> seed_dot_test -> seed_khoa_duyet_de_tai -> seed_de_cuong_trang_thai
-- Tài khoản demo (mật khẩu Pass@123). Nhóm ISSn gồm chủ nhiệm SV(2n-1) và thành viên SV(2n):
--   ISS27-01: SV001 chủ nhiệm, SV002 thành viên, GVHD GV001   (chờ nộp đề cương, thử nộp lần đầu)
--   ISS27-06: SV011 chủ nhiệm, SV012 thành viên, GVHD GV004    (cần sửa, thử nộp lại; GVHD đã nhận xét yêu cầu sửa)
--   ISS27-02..05: xem bảng kết quả cuối script để biết nhóm và GVHD
--   SV013 chưa nhóm, SV014/SV015 nhóm chưa đề tài, SV016 nhóm 1 người (tạo bởi seed_dot_test.sql)
--   KH001 Khoa, AD001 Quản trị, GV001..GV006 giảng viên
-- Lưu ý: các tab GVHD, GVPB và Khoa của giai đoạn đề cương chưa có chức năng; hiện chỉ thử được phía sinh viên.
BEGIN;

DO $seed_outline$
DECLARE
    v_round integer;
    v_khoa integer;
    v_codes text[] := ARRAY['01', '02', '03', '04', '05', '06'];
    v_status text[] := ARRAY['ChoNopDeCuong', 'ChoGVHDKiemTra', 'ChoPhanCongGVPB', 'ChoPhanBien',
                             'ChoKhoaXacNhanDeCuong', 'DeCuongCanSua'];
    i integer;
    v_topic integer;
    v_leader integer;
    v_gvhd integer;
    v_gvpb integer;
    v_doc integer;
BEGIN
    SELECT madot INTO v_round FROM dotdangky WHERE trangthai = 'DaKichHoat' AND daxoa = false
        ORDER BY thutukichhoat DESC NULLS LAST LIMIT 1;
    IF v_round IS NULL THEN
        RAISE EXCEPTION 'Chua co dot dang kich hoat. Chay seed_dot_test.sql truoc.';
    END IF;
    SELECT manguoidung INTO v_khoa FROM nguoidung WHERE maso = 'KH001';
    IF v_khoa IS NULL THEN
        RAISE EXCEPTION 'Chua co tai khoan KH001. Chay seed_nguoidung.sql truoc.';
    END IF;

    FOR i IN 1 .. array_length(v_codes, 1) LOOP
        SELECT madetai INTO v_topic FROM detai
            WHERE madot = v_round AND tendetai LIKE '[ISS27-' || v_codes[i] || ']%' LIMIT 1;
        IF v_topic IS NULL THEN
            RAISE NOTICE 'Bo qua [ISS27-%]: chua co de tai (chay seed_khoa_duyet_de_tai.sql truoc).', v_codes[i];
            CONTINUE;
        END IF;

        UPDATE detai SET trangthai = v_status[i], khoanhomvagvhd = true, daluutru = false, ngaycapnhat = now()
            WHERE madetai = v_topic;

        SELECT matruongnhom INTO v_leader FROM nhomsinhvien WHERE madetai = v_topic AND daxoa = false LIMIT 1;
        SELECT magiangvien INTO v_gvhd FROM vaitrogiangvien
            WHERE madetai = v_topic AND loaivaitro = 'GVHD' AND ngayketthuc IS NULL LIMIT 1;
        IF v_leader IS NULL OR v_gvhd IS NULL THEN
            RAISE NOTICE 'De tai % thieu nhom hoac GVHD dang hieu luc, bo qua du lieu di kem.', v_topic;
            CONTINUE;
        END IF;

        -- Phiên bản đề cương số 1 (file PDF) cho mọi đề tài đã nộp. Đây chỉ là dòng dữ liệu: file thật chưa có trong
        -- kho lưu (khoaPdf để trống), nên nút "Xem PDF" của bản mẫu sẽ báo không có file. Muốn có file xem được thì
        -- nộp một đề cương thật qua giao diện (đề tài ISS27-01 hoặc ISS27-06).
        IF v_status[i] <> 'ChoNopDeCuong' THEN
            INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan,
                                 snapshot, ghichu, ngaynop)
            SELECT v_topic, v_leader, 'DeCuong', 'Tep', 'decuong/' || v_topic || '/v1/seed.pdf',
                   1, 'DaNop', false,
                   jsonb_build_object('tenFile', 'decuong-mau-' || v_codes[i] || '.pdf', 'kichThuoc', 204800,
                                      'loaiGoc', 'pdf', 'khoaGoc', NULL, 'khoaPdf', NULL),
                   'De cuong mau de thu nghiem', now() - interval '3 days'
            WHERE NOT EXISTS (SELECT 1 FROM tailieu WHERE madetai = v_topic AND loaitailieu = 'DeCuong' AND phienban = 1);
            SELECT matailieu INTO v_doc FROM tailieu WHERE madetai = v_topic AND loaitailieu = 'DeCuong' AND phienban = 1;
        END IF;

        -- Nhận xét của GVHD: đạt (đã chuyển phản biện) hoặc yêu cầu sửa (bị trả về).
        IF v_status[i] IN ('ChoPhanCongGVPB', 'ChoPhanBien', 'ChoKhoaXacNhanDeCuong', 'DeCuongCanSua') THEN
            INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
            SELECT v_doc, v_gvhd, 'GVHDKiemTra', 1,
                   CASE WHEN v_status[i] = 'DeCuongCanSua' THEN 'YeuCauSua' ELSE 'Dat' END,
                   CASE WHEN v_status[i] = 'DeCuongCanSua' THEN 'Can bo sung phuong phap va ke hoach thuc hien.'
                        ELSE 'De cuong dat yeu cau, chuyen phan bien.' END,
                   now() - interval '2 days'
            WHERE NOT EXISTS (SELECT 1 FROM phanbientailieu WHERE matailieu = v_doc AND buocduyet = 'GVHDKiemTra');
        END IF;

        -- Phân công GVPB (khác GVHD) khi đã vào phản biện.
        IF v_status[i] IN ('ChoPhanBien', 'ChoKhoaXacNhanDeCuong') THEN
            SELECT manguoidung INTO v_gvpb FROM nguoidung
                WHERE vairohethong = 'GiangVien' AND manguoidung <> v_gvhd AND dakhoa = false AND daxoa = false
                ORDER BY maso LIMIT 1;
            IF v_gvpb IS NOT NULL THEN
                INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
                SELECT v_topic, v_gvpb, 'GVPB', 'PhanBienDeCuong', v_khoa, now() - interval '2 days'
                WHERE NOT EXISTS (SELECT 1 FROM vaitrogiangvien WHERE madetai = v_topic AND loaivaitro = 'GVPB' AND ngayketthuc IS NULL);
            END IF;
        END IF;

        -- GVPB đã phản biện Đạt (đề tài chờ Khoa xác nhận).
        IF v_status[i] = 'ChoKhoaXacNhanDeCuong' AND v_gvpb IS NOT NULL THEN
            INSERT INTO phanbientailieu (matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian)
            SELECT v_doc, v_gvpb, 'GVPBPhanBien', 1, 'Dat', 'Noi dung phu hop, de cuong dat.', now() - interval '1 day'
            WHERE NOT EXISTS (SELECT 1 FROM phanbientailieu WHERE matailieu = v_doc AND buocduyet = 'GVPBPhanBien');
        END IF;
    END LOOP;
END $seed_outline$;

SELECT d.madetai, substring(d.tendetai, 1, 10) AS ma, d.trangthai, d.khoanhomvagvhd AS khoa,
       (SELECT u.maso FROM nhomsinhvien n JOIN nguoidung u ON u.manguoidung = n.matruongnhom
          WHERE n.madetai = d.madetai AND n.daxoa = false LIMIT 1) AS chu_nhiem,
       (SELECT string_agg(u.maso, ', ') FROM nhomsinhvien n
          JOIN thanhviennhom t ON t.manhom = n.manhom AND t.trangthai = 'DaVao'
          JOIN nguoidung u ON u.manguoidung = t.masinhvien
          WHERE n.madetai = d.madetai AND n.daxoa = false AND t.masinhvien <> n.matruongnhom) AS thanh_vien,
       (SELECT string_agg(u.maso || '/' || v.loaivaitro, ', ') FROM vaitrogiangvien v
          JOIN nguoidung u ON u.manguoidung = v.magiangvien WHERE v.madetai = d.madetai AND v.ngayketthuc IS NULL) AS gv,
       (SELECT count(*) FROM tailieu t WHERE t.madetai = d.madetai AND t.loaitailieu = 'DeCuong') AS phien_ban_de_cuong
FROM detai d WHERE d.tendetai LIKE '[ISS27-%' ORDER BY d.tendetai;

COMMIT;
