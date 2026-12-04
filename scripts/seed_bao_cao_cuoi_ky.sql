-- Dữ liệu demo cho giai đoạn báo cáo cuối kỳ (UC-25 đến UC-30). CHỈ CHẠY TRÊN DATABASE LOCAL/TEST.
-- Chạy lại bao nhiêu lần cũng được: mỗi lần đưa 3 đề tài [DEMO-01], [DEMO-02], [DEMO-03] về trạng thái "đang thực hiện, chưa nộp
-- báo cáo cuối kỳ" và mở cửa sổ thời gian của đợt chứa chúng để nộp và chấm được ngay.
--
-- Tài khoản (mật khẩu chung xem scripts/seed_nguoidung.sql):
--   CNĐT DEMO-01: 24520001 (thành viên 24520002)   GVHD: 240000001001
--   CNĐT DEMO-02: 24520003 (thành viên 24520004)   GVHD: 240000001001
--   CNĐT DEMO-03: 24520005 (thành viên 24520006)   GVHD: 240000001002
--   GVPB gợi ý: 240000001003 (không trùng GVHD của đề tài nào ở trên)   Khoa: 240000000101
--
-- Cách chạy (tại thư mục gốc của repo), giống các script seed khác:
--   docker cp "scripts/seed_bao_cao_cuoi_ky.sql" nckh-postgres:/tmp/seed_bao_cao_cuoi_ky.sql
--   $u = (docker exec nckh-postgres printenv POSTGRES_USER).Trim(); $d = (docker exec nckh-postgres printenv POSTGRES_DB).Trim()
--   docker exec nckh-postgres psql -U $u -d $d -v ON_ERROR_STOP=1 -f /tmp/seed_bao_cao_cuoi_ky.sql

BEGIN;

-- 1. Các đề tài demo và đợt chứa chúng.
CREATE TEMP TABLE demo_topics ON COMMIT DROP AS
SELECT madetai, madot FROM detai WHERE tendetai LIKE '[DEMO-01]%' OR tendetai LIKE '[DEMO-02]%' OR tendetai LIKE '[DEMO-03]%';

DO $$
BEGIN
    IF (SELECT count(*) FROM demo_topics) <> 3 THEN
        RAISE EXCEPTION 'Không tìm thấy đủ 3 đề tài [DEMO-01..03]. Hãy chạy seed_2452_demo.sql trước.';
    END IF;
END $$;

-- 2. Xóa dữ liệu báo cáo cuối kỳ cũ của các đề tài này (nếu có).
DELETE FROM binhluan WHERE matailieu IN (
    SELECT matailieu FROM tailieu WHERE madetai IN (SELECT madetai FROM demo_topics)
        AND loaitailieu IN ('BaoCaoCuoiKy', 'SourceCode', 'TaiLieuDuAn'));
DELETE FROM phanbientailieu WHERE matailieu IN (
    SELECT matailieu FROM tailieu WHERE madetai IN (SELECT madetai FROM demo_topics) AND loaitailieu = 'BaoCaoCuoiKy');
-- Tài liệu thay thế trỏ vòng về nhau: gỡ liên kết trước khi xóa.
UPDATE tailieu SET matailieuthaythe = NULL
 WHERE madetai IN (SELECT madetai FROM demo_topics) AND loaitailieu IN ('BaoCaoCuoiKy', 'SourceCode', 'TaiLieuDuAn');
DELETE FROM tailieu WHERE madetai IN (SELECT madetai FROM demo_topics) AND loaitailieu IN ('BaoCaoCuoiKy', 'SourceCode', 'TaiLieuDuAn');
DELETE FROM diemdanhgia WHERE madetai IN (SELECT madetai FROM demo_topics) AND loaidiem IN ('DiemGVHD', 'DiemGVPB');
DELETE FROM yeucau WHERE madetai IN (SELECT madetai FROM demo_topics)
   AND loaiyeucau IN ('GiaHanBaoCaoCuoiKy', 'GiaHanChamGVHD', 'GiaHanChamGVPB');
DELETE FROM thongbao WHERE masukien LIKE 'bccuoiky:%'
   AND madoituong IN (SELECT madetai FROM demo_topics);

-- 3. Bỏ các phân công GVPB chấm báo cáo đã tạo khi thử (giữ nguyên GVPB đề cương nếu có).
DELETE FROM vaitrogiangvien WHERE madetai IN (SELECT madetai FROM demo_topics)
   AND loaivaitro = 'GVPB' AND giaidoanphancong = 'ChamBaoCao';

-- 4. Đưa đề tài về đang thực hiện.
UPDATE detai SET trangthai = 'DangThucHien', daluutru = FALSE, ngayluutru = NULL, ngaycapnhat = now()
 WHERE madetai IN (SELECT madetai FROM demo_topics);

-- 5. Mở cửa sổ nộp và chấm của đợt: bắt đầu 30 ngày trước, hạn 20 ngày sau.
UPDATE mocthoigian SET thoigianbatdau = now() - interval '30 days', hanchot = now() + interval '20 days'
 WHERE madot IN (SELECT DISTINCT madot FROM demo_topics) AND loaimoc IN ('BaoCaoCuoiKy', 'ChamGVHD', 'ChamGVPB');

-- Kiểm tra nhanh.
SELECT d.madetai, left(d.tendetai, 40) AS tendetai, d.trangthai FROM detai d WHERE d.madetai IN (SELECT madetai FROM demo_topics) ORDER BY 1;
SELECT loaimoc, thoigianbatdau::date AS mo, hanchot::date AS han FROM mocthoigian
 WHERE madot IN (SELECT DISTINCT madot FROM demo_topics) AND loaimoc IN ('BaoCaoCuoiKy', 'ChamGVHD', 'ChamGVPB') ORDER BY 1;

COMMIT;
