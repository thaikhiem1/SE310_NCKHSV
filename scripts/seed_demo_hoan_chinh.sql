-- SE310_NCKHSV / Lớp bổ sung cho bộ demo hoàn chỉnh: từ đăng ký đến xếp lịch bảo vệ. CHỈ CHẠY TRÊN DATABASE LOCAL/TEST.
--
-- Chạy SAU seed_2452_demo.sql và seed_2452_demo_data.sql (cần tài khoản, đợt thử nghiệm và các đề tài DEMO-nn).
-- Thường không chạy tay: scripts/demo/reset_demo.py chạy toàn bộ theo đúng thứ tự, rồi chạy kịch bản qua API.
-- Chạy lại nhiều lần an toàn.
--
-- Việc làm:
--   1. Mở cửa sổ thời gian của báo cáo giữa kỳ, báo cáo cuối kỳ và chấm điểm (đợt demo đặt các mốc này ở tương lai).
--   2. Thêm 6 sinh viên mới (24520043 đến 24520048) chưa thuộc nhóm nào, để đi đăng ký thật qua API.
--   3. Đưa DEMO-01, 02, 03, 17, 18, 19 về "đang thực hiện" sạch (xóa lịch bảo vệ và dữ liệu báo cáo cuối kỳ cũ); DEMO-17 đến 19
--      được thêm bảng Kanban đã hoàn thành. Kịch bản API sẽ đẩy sáu đề tài này sang các điểm khác nhau của giai đoạn cuối.
--   4. Dựng tài nguyên xếp lịch: ba phòng, khung giờ phòng, lịch rảnh của tám giảng viên, Hội đồng bảo vệ 1
--      (Chủ tịch 240000001004, Thư ký 240000001005, Ủy viên 240000001006). Bỏ Hội đồng và lịch nháp cũ không gắn phòng.
--
-- Phân công của kịch bản (không ai ngồi Hội đồng của đề tài mình hướng dẫn):
--   GVHD 240000001001: DEMO-01, DEMO-02, DEMO-17     GVHD 240000001002: DEMO-03, DEMO-18     GVHD 240000001003: DEMO-19
--   GVHD 240000001007: đề tài đi từ đăng ký (do kịch bản tạo)

CREATE EXTENSION IF NOT EXISTS pgcrypto;

BEGIN;

CREATE TEMP TABLE demo_round ON COMMIT DROP AS
SELECT madot, ngayketthuc FROM dotdangky WHERE trangthai = 'DaKichHoat' AND NOT daxoa ORDER BY madot DESC LIMIT 1;

DO $$
BEGIN
    IF (SELECT count(*) FROM demo_round) <> 1 THEN
        RAISE EXCEPTION 'Không có đợt nào đang kích hoạt. Chạy seed_2452_demo.sql trước.';
    END IF;
END $$;

CREATE TEMP TABLE demo_topics ON COMMIT DROP AS
SELECT madetai, madot FROM detai
 WHERE tendetai LIKE '[DEMO-01]%' OR tendetai LIKE '[DEMO-02]%' OR tendetai LIKE '[DEMO-03]%'
    OR tendetai LIKE '[DEMO-17]%' OR tendetai LIKE '[DEMO-18]%' OR tendetai LIKE '[DEMO-19]%';

DO $$
BEGIN
    IF (SELECT count(*) FROM demo_topics) <> 6 THEN
        RAISE EXCEPTION 'Không tìm thấy đủ 6 đề tài DEMO-01, 02, 03, 17, 18, 19. Chạy seed_2452_demo_data.sql trước.';
    END IF;
END $$;

-- 1. Cửa sổ thời gian đang mở: bắt đầu 30 ngày trước, hạn 25 ngày sau (không vượt ngày kết thúc đợt).
UPDATE mocthoigian m
   SET thoigianbatdau = now() - interval '30 days',
       hanchot = LEAST(now() + interval '25 days', (SELECT ngayketthuc FROM demo_round))
 WHERE m.madot IN (SELECT madot FROM demo_round) AND m.loaimoc IN ('BaoCaoGiuaKy', 'BaoCaoCuoiKy', 'ChamGVHD', 'ChamGVPB');

-- 2. Sinh viên mới, chưa thuộc nhóm nào (mật khẩu chung Pass@123).
INSERT INTO nguoidung (maso, hoten, email, password_hash, vairohethong, khoa, dakhoa, daxoa, ngaytao)
SELECT v.maso, v.hoten, v.maso || '@example.edu.vn', crypt('Pass@123', gen_salt('bf', 10)), 'SinhVien',
       'Khoa Công nghệ phần mềm', FALSE, FALSE, now()
FROM (VALUES
    ('24520043', 'Lương Minh Khôi'), ('24520044', 'Cao Thị Mai Anh'), ('24520045', 'Tạ Quốc Hưng'),
    ('24520046', 'Đoàn Thu Hà'), ('24520047', 'Mai Văn Nam'), ('24520048', 'Lâm Bảo Ngọc')
) AS v(maso, hoten)
WHERE NOT EXISTS (SELECT 1 FROM nguoidung x WHERE x.maso = v.maso);

-- 3. Sáu đề tài về "đang thực hiện" sạch.
DELETE FROM binhluan WHERE matailieu IN (
    SELECT matailieu FROM tailieu WHERE madetai IN (SELECT madetai FROM demo_topics)
       AND loaitailieu IN ('BaoCaoCuoiKy', 'SourceCode', 'TaiLieuDuAn', 'BaoCaoGiuaKy'));
DELETE FROM phanbientailieu WHERE matailieu IN (
    SELECT matailieu FROM tailieu WHERE madetai IN (SELECT madetai FROM demo_topics)
       AND loaitailieu IN ('BaoCaoCuoiKy', 'BaoCaoGiuaKy'));
UPDATE tailieu SET matailieuthaythe = NULL
 WHERE madetai IN (SELECT madetai FROM demo_topics) AND loaitailieu IN ('BaoCaoCuoiKy', 'SourceCode', 'TaiLieuDuAn', 'BaoCaoGiuaKy');
DELETE FROM tailieu WHERE madetai IN (SELECT madetai FROM demo_topics)
   AND loaitailieu IN ('BaoCaoCuoiKy', 'SourceCode', 'TaiLieuDuAn', 'BaoCaoGiuaKy');
DELETE FROM diemdanhgia WHERE madetai IN (SELECT madetai FROM demo_topics);
DELETE FROM yeucau WHERE madetai IN (SELECT madetai FROM demo_topics)
   AND (loaiyeucau IN ('GiaHanBaoCaoCuoiKy', 'GiaHanChamGVHD', 'GiaHanChamGVPB', 'DoiLichBaoVe') OR malichbaove IS NOT NULL);
DELETE FROM lichbaove WHERE madetai IN (SELECT madetai FROM demo_topics);
DELETE FROM thongbao WHERE masukien LIKE 'bccuoiky:%' AND madoituong IN (SELECT madetai FROM demo_topics);
DELETE FROM vaitrogiangvien WHERE madetai IN (SELECT madetai FROM demo_topics)
   AND loaivaitro = 'GVPB' AND giaidoanphancong = 'ChamBaoCao';
UPDATE detai SET trangthai = 'DangThucHien', daluutru = FALSE, ngayluutru = NULL, ngaycapnhat = now()
 WHERE madetai IN (SELECT madetai FROM demo_topics);

-- DEMO-17 đến 19: một sprint đã kết thúc, mọi task hoàn thành (để GVHD thấy tiến độ 100% khi chấm quá trình).
INSERT INTO giaidoan (madetai, tengiaidoan, loaigiaidoan, ngaybatdau, ngayketthuc, manguoitao, ngaytao, trangthai)
SELECT d.madetai, 'Sprint 1: hoàn thiện sản phẩm', 'Sprint', now() - interval '25 days', now() - interval '5 days', g.matruongnhom, now() - interval '25 days', 'DaKetThuc'
  FROM detai d JOIN nhomsinhvien g ON g.madetai = d.madetai AND NOT g.daxoa
 WHERE d.tendetai ~ '^\[DEMO-(17|18|19)\]'
   AND NOT EXISTS (SELECT 1 FROM giaidoan x WHERE x.madetai = d.madetai);

INSERT INTO congviec (magiaidoan, manguoinhan, tieude, mota, trangthai, hanchot, manguoitao, ngaytao, ngaycapnhat)
SELECT s.magiaidoan, g.matruongnhom, t.tieude, t.mota, 'HoanThanh', now() - interval '8 days', g.matruongnhom, now() - interval '24 days', now() - interval '6 days'
  FROM giaidoan s
  JOIN detai d ON d.madetai = s.madetai
  JOIN nhomsinhvien g ON g.madetai = d.madetai AND NOT g.daxoa
  CROSS JOIN (VALUES
      ('Hoàn thiện chức năng chính', 'Cài đặt và kiểm thử các chức năng cốt lõi.'),
      ('Viết tài liệu kỹ thuật', 'Mô tả kiến trúc, cách cài đặt và hướng dẫn sử dụng.'),
      ('Thử nghiệm và đánh giá', 'Chạy thực nghiệm, tổng hợp kết quả.')
  ) AS t(tieude, mota)
 WHERE d.tendetai ~ '^\[DEMO-(17|18|19)\]'
   AND NOT EXISTS (SELECT 1 FROM congviec c WHERE c.magiaidoan = s.magiaidoan);

-- 4. Tài nguyên xếp lịch.
-- 4a. Bỏ lịch nháp cũ không gắn phòng và Hội đồng cũ không còn lịch nào (dữ liệu demo cũ trước khi có phòng).
DELETE FROM lichbaove WHERE trangthai = 'DuKien' AND maphong IS NULL;
DELETE FROM thanhvienhoidong WHERE mahoidong IN (
    SELECT h.mahoidong FROM hoidong h WHERE NOT EXISTS (SELECT 1 FROM lichbaove l WHERE l.mahoidong = h.mahoidong));
DELETE FROM hoidong h WHERE NOT EXISTS (SELECT 1 FROM lichbaove l WHERE l.mahoidong = h.mahoidong);

-- 4b. Phòng (trùng tên với các lịch đã bảo vệ cũ để gắn lại mã phòng).
INSERT INTO phongbaove (tenphong, succhua, hoatdong, ghichu)
SELECT v.ten, v.suc, TRUE, 'Phòng demo'
FROM (VALUES ('P.A101', 30), ('P.A102', 20), ('P.B202', 40)) AS v(ten, suc)
WHERE NOT EXISTS (SELECT 1 FROM phongbaove p WHERE p.tenphong = v.ten);
UPDATE phongbaove SET hoatdong = TRUE WHERE tenphong IN ('P.A101', 'P.A102', 'P.B202');
UPDATE lichbaove l SET maphong = p.maphong FROM phongbaove p WHERE l.maphong IS NULL AND p.tenphong = l.phongbaove;

-- 4c. Khung giờ phòng và lịch rảnh: ngày mai và ngày kia, sáng và chiều (giờ UTC = giờ Việt Nam trừ 7).
CREATE TEMP TABLE demo_windows ON COMMIT DROP AS
SELECT (date_trunc('day', now() AT TIME ZONE 'UTC') + make_interval(days => d) + make_interval(hours => s)) AT TIME ZONE 'UTC' AS batdau,
       (date_trunc('day', now() AT TIME ZONE 'UTC') + make_interval(days => d) + make_interval(hours => e)) AT TIME ZONE 'UTC' AS ketthuc
FROM (VALUES (1, 1, 5), (1, 6, 10), (2, 1, 5), (2, 6, 10)) AS w(d, s, e);

DELETE FROM khungphongbaove WHERE madot IN (SELECT madot FROM demo_round)
   AND NOT EXISTS (SELECT 1 FROM lichbaove l WHERE l.maphong = khungphongbaove.maphong AND l.trangthai <> 'DaHuy');
INSERT INTO khungphongbaove (madot, maphong, batdau, ketthuc)
SELECT r.madot, p.maphong, w.batdau, w.ketthuc
FROM demo_round r CROSS JOIN phongbaove p CROSS JOIN demo_windows w
WHERE p.tenphong IN ('P.A101', 'P.A102', 'P.B202')
ON CONFLICT DO NOTHING;

DELETE FROM lichranhgiangvien WHERE madot IN (SELECT madot FROM demo_round) AND ghichu = '[DEMO] demo hoàn chỉnh';
INSERT INTO lichranhgiangvien (magiangvien, madot, batdau, ketthuc, ghichu)
SELECT u.manguoidung, r.madot, w.batdau, w.ketthuc, '[DEMO] demo hoàn chỉnh'
FROM demo_round r CROSS JOIN demo_windows w
JOIN nguoidung u ON u.vairohethong = 'GiangVien' AND NOT u.dakhoa AND NOT u.daxoa AND u.maso ~ '^2400000010';

-- 4d. Hội đồng bảo vệ 1.
INSERT INTO hoidong (madot, tenhoidong, trangthai, manguoitao, ngaytao)
SELECT r.madot, 'Hội đồng bảo vệ 1', 'Nhap', k.manguoidung, now()
FROM demo_round r, (SELECT manguoidung FROM nguoidung WHERE maso = '240000000101') k
WHERE NOT EXISTS (SELECT 1 FROM hoidong h WHERE h.tenhoidong = 'Hội đồng bảo vệ 1');

INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro)
SELECT h.mahoidong, u.manguoidung, m.vaitro
FROM hoidong h
JOIN (VALUES ('240000001004', 'ChuTich'), ('240000001005', 'ThuKy'), ('240000001006', 'UyVien')) AS m(maso, vaitro) ON TRUE
JOIN nguoidung u ON u.maso = m.maso
WHERE h.tenhoidong = 'Hội đồng bảo vệ 1'
  AND NOT EXISTS (SELECT 1 FROM thanhvienhoidong x WHERE x.mahoidong = h.mahoidong AND x.magiangvien = u.manguoidung);

-- Kiểm tra nhanh.
SELECT d.madetai, left(d.tendetai, 38) AS tendetai, d.trangthai FROM detai d JOIN demo_topics USING (madetai) ORDER BY 1;
SELECT tenphong FROM phongbaove ORDER BY 1;
SELECT h.tenhoidong, string_agg(m.loaivaitro || ':' || u.maso, ', ' ORDER BY m.loaivaitro) AS thanhvien
  FROM hoidong h JOIN thanhvienhoidong m USING (mahoidong) JOIN nguoidung u ON u.manguoidung = m.magiangvien GROUP BY h.tenhoidong ORDER BY 1;
SELECT (SELECT count(*) FROM khungphongbaove) AS khung_phong, (SELECT count(*) FROM lichranhgiangvien WHERE ghichu = '[DEMO] demo hoàn chỉnh') AS lich_ranh;
SELECT loaimoc, thoigianbatdau::date AS mo, hanchot::date AS han FROM mocthoigian
 WHERE madot IN (SELECT madot FROM demo_round) AND loaimoc IN ('BaoCaoGiuaKy', 'BaoCaoCuoiKy', 'ChamGVHD', 'ChamGVPB') ORDER BY 1;

COMMIT;
