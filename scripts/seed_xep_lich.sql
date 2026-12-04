-- Dữ liệu demo cho Hội đồng và xếp lịch bảo vệ (UC-31 đến UC-33). CHỈ CHẠY TRÊN DATABASE LOCAL/TEST.
-- Chạy lại bao nhiêu lần cũng được: mỗi lần dựng lại phòng, khung giờ, lịch rảnh và Hội đồng demo của đợt đang kích hoạt.
--
-- Chuẩn bị: các đề tài cần xếp lịch phải ở trạng thái "Đủ điều kiện bảo vệ" (DuDieuKienBaoVe). Có hai cách:
--   * Đi đúng luồng: chạy scripts/seed_bao_cao_cuoi_ky.sql, rồi nộp, duyệt, chấm điểm và để Khoa duyệt ở K08.
--   * Có sẵn: DEMO-17, DEMO-18, DEMO-19 của seed_2452_demo.sql đã ở trạng thái này.
--
-- Hội đồng demo (không có GVHD của các đề tài demo):
--   Chủ tịch 240000001004, Thư ký 240000001005, Ủy viên 240000001006. Khoa: 240000000101.
-- Mọi khung giờ là ngày mai và ngày kia, 08:00 đến 12:00 và 13:00 đến 17:00 giờ Việt Nam.
--
-- Cách chạy (tại thư mục gốc của repo), giống các script seed khác:
--   docker cp "scripts/seed_xep_lich.sql" nckh-postgres:/tmp/seed_xep_lich.sql
--   $u = (docker exec nckh-postgres printenv POSTGRES_USER).Trim(); $d = (docker exec nckh-postgres printenv POSTGRES_DB).Trim()
--   docker exec nckh-postgres psql -U $u -d $d -v ON_ERROR_STOP=1 -f /tmp/seed_xep_lich.sql

BEGIN;

-- 1. Đợt đang kích hoạt.
CREATE TEMP TABLE demo_round ON COMMIT DROP AS
SELECT madot FROM dotdangky WHERE trangthai = 'DaKichHoat' AND NOT daxoa ORDER BY madot DESC LIMIT 1;

DO $$
BEGIN
    IF (SELECT count(*) FROM demo_round) <> 1 THEN
        RAISE EXCEPTION 'Không có đợt nào đang kích hoạt.';
    END IF;
END $$;

-- 2a. Lịch nháp cũ tạo trước khi có phòng và lịch rảnh (không gắn phòng) sẽ vi phạm ràng buộc mới và chặn duyệt cả đợt: bỏ chúng.
DELETE FROM lichbaove WHERE trangthai = 'DuKien' AND maphong IS NULL
   AND mahoidong IN (SELECT mahoidong FROM hoidong WHERE madot IN (SELECT madot FROM demo_round));

-- 2. Dọn dữ liệu xếp lịch demo cũ (lịch nháp và chính thức của Hội đồng demo, khung giờ, lịch rảnh, phòng demo).
DELETE FROM lichbaove WHERE mahoidong IN (SELECT mahoidong FROM hoidong WHERE tenhoidong LIKE '[DEMO]%')
   AND ngaychotdiem IS NULL;
DELETE FROM thanhvienhoidong WHERE mahoidong IN (SELECT mahoidong FROM hoidong WHERE tenhoidong LIKE '[DEMO]%')
   AND NOT EXISTS (SELECT 1 FROM lichbaove l WHERE l.mahoidong = thanhvienhoidong.mahoidong);
DELETE FROM hoidong WHERE tenhoidong LIKE '[DEMO]%'
   AND NOT EXISTS (SELECT 1 FROM lichbaove l WHERE l.mahoidong = hoidong.mahoidong);
DELETE FROM khungphongbaove WHERE madot IN (SELECT madot FROM demo_round)
   AND maphong IN (SELECT maphong FROM phongbaove WHERE tenphong LIKE '[DEMO]%')
   AND NOT EXISTS (SELECT 1 FROM lichbaove l WHERE l.maphong = khungphongbaove.maphong);
DELETE FROM lichranhgiangvien WHERE madot IN (SELECT madot FROM demo_round) AND ghichu = '[DEMO] seed_xep_lich';

-- 3. Phòng demo.
INSERT INTO phongbaove (tenphong, succhua, hoatdong, ghichu)
SELECT v.ten, v.suc, TRUE, 'Phòng demo xếp lịch'
FROM (VALUES ('[DEMO] P.A101', 30), ('[DEMO] P.A102', 20)) AS v(ten, suc)
WHERE NOT EXISTS (SELECT 1 FROM phongbaove p WHERE p.tenphong = v.ten);
UPDATE phongbaove SET hoatdong = TRUE WHERE tenphong LIKE '[DEMO]%';

-- 4. Khung giờ phòng sẵn sàng: ngày mai và ngày kia, sáng và chiều (giờ UTC = giờ Việt Nam trừ 7).
CREATE TEMP TABLE demo_windows ON COMMIT DROP AS
SELECT (date_trunc('day', now() AT TIME ZONE 'UTC') + make_interval(days => d) + make_interval(hours => s)) AT TIME ZONE 'UTC' AS batdau,
       (date_trunc('day', now() AT TIME ZONE 'UTC') + make_interval(days => d) + make_interval(hours => e)) AT TIME ZONE 'UTC' AS ketthuc
FROM (VALUES (1, 1, 5), (1, 6, 10), (2, 1, 5), (2, 6, 10)) AS w(d, s, e);

INSERT INTO khungphongbaove (madot, maphong, batdau, ketthuc)
SELECT r.madot, p.maphong, w.batdau, w.ketthuc
FROM demo_round r CROSS JOIN phongbaove p CROSS JOIN demo_windows w
WHERE p.tenphong LIKE '[DEMO]%';

-- 5. Hội đồng demo.
INSERT INTO hoidong (madot, tenhoidong, trangthai, manguoitao, ngaytao)
SELECT r.madot, '[DEMO] Hội đồng 1', 'Nhap', k.manguoidung, now()
FROM demo_round r, (SELECT manguoidung FROM nguoidung WHERE maso = '240000000101' LIMIT 1) k;

INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro)
SELECT h.mahoidong, u.manguoidung, m.vaitro
FROM hoidong h
JOIN (VALUES ('240000001004', 'ChuTich'), ('240000001005', 'ThuKy'), ('240000001006', 'UyVien')) AS m(maso, vaitro) ON TRUE
JOIN nguoidung u ON u.maso = m.maso
WHERE h.tenhoidong = '[DEMO] Hội đồng 1';

-- 6. Lịch rảnh: thành viên Hội đồng demo và GVHD của mọi đề tài sắp xếp lịch (đủ điều kiện hoặc DEMO-01..03).
INSERT INTO lichranhgiangvien (magiangvien, madot, batdau, ketthuc, ghichu)
SELECT l.magiangvien, r.madot, w.batdau, w.ketthuc, '[DEMO] seed_xep_lich'
FROM demo_round r
CROSS JOIN demo_windows w
CROSS JOIN (
    SELECT magiangvien FROM thanhvienhoidong WHERE mahoidong IN (SELECT mahoidong FROM hoidong WHERE tenhoidong = '[DEMO] Hội đồng 1')
    UNION
    SELECT v.magiangvien FROM vaitrogiangvien v JOIN detai d ON d.madetai = v.madetai
     WHERE v.loaivaitro = 'GVHD' AND v.ngayketthuc IS NULL AND d.madot IN (SELECT madot FROM demo_round)
       AND (d.trangthai IN ('DuDieuKienBaoVe', 'DangThucHien') OR d.tendetai LIKE '[DEMO-0%')
) l;

-- Kiểm tra nhanh.
SELECT tenphong, hoatdong FROM phongbaove WHERE tenphong LIKE '[DEMO]%' ORDER BY 1;
SELECT h.tenhoidong, string_agg(m.loaivaitro || ':' || u.maso, ', ' ORDER BY m.loaivaitro) AS thanhvien
  FROM hoidong h JOIN thanhvienhoidong m USING (mahoidong) JOIN nguoidung u ON u.manguoidung = m.magiangvien
 WHERE h.tenhoidong LIKE '[DEMO]%' GROUP BY h.tenhoidong;
SELECT count(*) AS khung_phong FROM khungphongbaove WHERE madot IN (SELECT madot FROM demo_round);
SELECT count(*) AS lich_ranh FROM lichranhgiangvien WHERE ghichu = '[DEMO] seed_xep_lich';
SELECT madetai, left(tendetai, 40) AS tendetai, trangthai FROM detai
 WHERE madot IN (SELECT madot FROM demo_round) AND trangthai IN ('DuDieuKienBaoVe', 'DaXepLichBaoVe') ORDER BY 1;

COMMIT;
