-- SE310_NCKHSV / Bộ seed hoàn chỉnh cho demo E2E trọn vẹn vòng đời đề tài:
--   Tạo nhóm -> Đăng ký/Đề xuất -> Đề cương -> Kanban -> Báo cáo cuối kỳ ->
--   Xếp lịch -> Chấm điểm Hội đồng -> Công bố -> Chỉnh sửa sau BV / Phúc khảo / Bảo vệ lại ->
--   Hồ sơ lưu trữ & Sản phẩm đầu ra -> Nghiệm thu -> Cấp chứng nhận -> Lưu trữ chỉ đọc.
--
-- CHỈ CHẠY TRÊN DATABASE LOCAL/TEST.
-- Chạy SAU seed_2452_demo.sql và seed_2452_demo_data.sql (có thể chạy sau seed_demo_hoan_chinh.sql).
-- Chạy lại nhiều lần an toàn (idempotent: xóa sạch nhóm dữ liệu [E2E-01]..[E2E-06] rồi dựng lại).
-- Mật khẩu mọi tài khoản demo: Pass@123
--
-- Danh sách kịch bản sẵn có sau khi chạy file này:
--   - SV 24520046..48: chưa thuộc nhóm nào -> demo từ bước lập nhóm, mời thành viên, đăng ký đề tài.
--   - [E2E-01] (DaXepLichBaoVe, đã đến giờ bảo vệ): demo GV10 nhập điểm Rubric -> GV11 chốt điểm ->
--       K12 công bố -> SV11 xem điểm & tải PDF -> SV13 phúc khảo -> SV15 nộp hồ sơ & sản phẩm ->
--       GV14 xác nhận -> Khoa nghiệm thu & hoàn tất lưu trữ.
--   - [E2E-02] (DaBaoVe, Kết luận DatCoChinhSua): demo K12 công bố -> SV12 nộp bản chỉnh sửa -> GV12 xác nhận.
--   - [E2E-03] (DaCongBoKetQua, Không đạt 4.20 điểm, còn 1 lượt bảo vệ lại): demo K12 mở bảo vệ lại (UC-39) -> K10 xếp lịch lần 2.
--   - [E2E-04] (ChoNopHoSoLuuTru, đã mở hồ sơ ChoNop): demo SV15 nộp hồ sơ lưu trữ & khai báo sản phẩm đầu ra -> GV14 -> Khoa.
--   - [E2E-05] (ChoNghiemThu, GVHD & Khoa đã kiểm tra hồ sơ): demo Khoa nghiệm thu đạt -> xác nhận hoàn tất -> cấp chứng nhận -> Lưu trữ.
--   - [E2E-06] (LuuTru, DaLuuTru = TRUE): đề tài đã hoàn tất trọn vẹn (có chứng nhận, sản phẩm đầu ra, biên bản) -> demo kho tra cứu & kiểm tra trùng lặp.

CREATE EXTENSION IF NOT EXISTS pgcrypto;

BEGIN;

CREATE TEMP TABLE e2e_round ON COMMIT DROP AS
SELECT madot, ngaybatdau, ngayketthuc
  FROM dotdangky
 WHERE trangthai = 'DaKichHoat' AND NOT daxoa
 ORDER BY madot DESC
 LIMIT 1;

DO $$
BEGIN
    IF (SELECT count(*) FROM e2e_round) <> 1 THEN
        RAISE EXCEPTION 'Không tìm thấy đợt đăng ký đang kích hoạt. Hãy chạy seed_2452_demo.sql trước.';
    END IF;
END $$;

-- 1. Mở đầy đủ các mốc thời gian trong Đợt để test E2E liên tục ở thời điểm hiện tại.
UPDATE mocthoigian m
   SET thoigianbatdau = LEAST(COALESCE(m.thoigianbatdau, now() - interval '30 days'), now() - interval '30 days'),
       hanchot = CASE
           WHEN m.loaimoc IN ('DangKyDeTai', 'NopDeCuong', 'PhanBienDeCuong', 'XacNhanThucHien',
                              'BaoCaoGiuaKy', 'BaoCaoCuoiKy', 'ChamGVHD', 'ChamGVPB', 'BaoVe')
               THEN GREATEST(m.hanchot, now() + interval '20 days')
           WHEN m.loaimoc = 'PhucKhao'
               THEN GREATEST(m.hanchot, now() + interval '10 days')
           WHEN m.loaimoc IN ('HoSoLuuTru', 'NghiemThu')
               THEN GREATEST(m.hanchot, now() + interval '30 days')
           ELSE m.hanchot
       END
 WHERE m.madot IN (SELECT madot FROM e2e_round);

-- Đảm bảo cấu hình đợt cho phép tối thiểu 1 lần bảo vệ lại và 1 lần gia hạn hồ sơ.
UPDATE cauhinhdot c
   SET solanbaovelaitoida = GREATEST(c.solanbaovelaitoida, 1),
       solangiahanhoso = GREATEST(c.solangiahanhoso, 1),
       sotvhoidongtoithieu = GREATEST(c.sotvhoidongtoithieu, 3)
 WHERE c.madot IN (SELECT madot FROM e2e_round);

-- Đảm bảo Đợt có đủ bộ tiêu chí Rubric (tổng trọng số = 100).
INSERT INTO tieuchirubric (madot, tentieuchi, trongso, nguongdiemliet, thutu)
SELECT r.madot, v.ten, v.trongso, v.liet, v.thutu
  FROM e2e_round r
 CROSS JOIN (VALUES
     ('Nội dung báo cáo & phương pháp nghiên cứu', 40.00, 3.00, 1),
     ('Sản phẩm, mã nguồn & kết quả thực nghiệm', 40.00, 3.00, 2),
     ('Kỹ năng thuyết trình & trả lời phản biện', 20.00, 2.00, 3)
 ) AS v(ten, trongso, liet, thutu)
 WHERE NOT EXISTS (SELECT 1 FROM tieuchirubric t WHERE t.madot = r.madot);

-- 2. Đảm bảo tài khoản SV (24520046..48 tự do + 24520049..66 cho 6 nhóm E2E).
INSERT INTO nguoidung (maso, hoten, email, password_hash, vaitrohethong, khoa, dakhoa, daxoa, ngaytao)
SELECT v.maso, v.hoten, v.maso || '@example.edu.vn', crypt('Pass@123', gen_salt('bf', 10)),
       'SinhVien', 'Khoa Công nghệ phần mềm', FALSE, FALSE, now()
FROM (VALUES
    ('24520046', 'Đoàn Thu Hà'),
    ('24520047', 'Mai Văn Nam'),
    ('24520048', 'Lâm Bảo Ngọc'),
    ('24520049', 'Nguyễn Gia Huy'),     ('24520050', 'Trần Thảo Vy'),      ('24520051', 'Lê Minh Quân'),
    ('24520052', 'Phạm Ngọc Hân'),      ('24520053', 'Hoàng Đức Anh'),    ('24520054', 'Võ Khánh Linh'),
    ('24520055', 'Đặng Quang Khải'),    ('24520056', 'Bùi Phương Nhi'),   ('24520057', 'Đỗ Tuấn Kiệt'),
    ('24520058', 'Ngô Bảo Trâm'),       ('24520059', 'Dương Hải Đăng'),   ('24520060', 'Lý Thanh Trúc'),
    ('24520061', 'Trịnh Công Minh'),    ('24520062', 'Huỳnh Mỹ Duyên'),   ('24520063', 'Phan Anh Tú'),
    ('24520064', 'Vũ Hoàng Yến'),       ('24520065', 'Tô Nhật Hào'),      ('24520066', 'Chu Kiều Oanh')
) AS v(maso, hoten)
WHERE NOT EXISTS (SELECT 1 FROM nguoidung x WHERE x.maso = v.maso);

-- 3. Phòng & Hội đồng E2E (dùng GV 240000001004 Chủ tịch, 1005 Thư ký, 1006 Ủy viên).
INSERT INTO phongbaove (tenphong, succhua, hoatdong, ghichu)
SELECT v.ten, v.suc, TRUE, 'Phòng demo E2E'
FROM (VALUES ('P.A101', 30), ('P.A102', 20), ('P.B202', 40)) AS v(ten, suc)
WHERE NOT EXISTS (SELECT 1 FROM phongbaove p WHERE p.tenphong = v.ten);

INSERT INTO hoidong (madot, tenhoidong, mota, trangthai, manguoitao, ngaytao)
SELECT r.madot, 'Hội đồng E2E Toàn trình', 'Hội đồng phục vụ kịch bản demo từ bảo vệ đến lưu trữ', 'DaXepLich',
       (SELECT manguoidung FROM nguoidung WHERE maso = '240000000101'), now()
  FROM e2e_round r
 WHERE NOT EXISTS (SELECT 1 FROM hoidong h WHERE h.madot = r.madot AND h.tenhoidong = 'Hội đồng E2E Toàn trình');

INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro)
SELECT h.mahoidong, u.manguoidung, v.role
  FROM hoidong h
  JOIN e2e_round r ON r.madot = h.madot
  CROSS JOIN (VALUES
      ('240000001004', 'ChuTich'),
      ('240000001005', 'ThuKy'),
      ('240000001006', 'UyVien')
  ) AS v(maso, role)
  JOIN nguoidung u ON u.maso = v.maso
 WHERE h.tenhoidong = 'Hội đồng E2E Toàn trình'
   AND NOT EXISTS (
       SELECT 1 FROM thanhvienhoidong m
        WHERE m.mahoidong = h.mahoidong AND m.magiangvien = u.manguoidung
   );

-- 4. Dọn sạch dữ liệu [E2E-01]..[E2E-06] cũ nếu script được chạy lại.
CREATE TEMP TABLE old_e2e_topics ON COMMIT DROP AS
SELECT madetai FROM detai WHERE tendetai ~ '^\[E2E-0[1-6]\]';

DELETE FROM camdangky WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM chungnhan WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM nghiemthu WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM sanphamdaura WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM chitiethosoluutru WHERE mahoso IN (SELECT mahoso FROM hosoluutru WHERE madetai IN (SELECT madetai FROM old_e2e_topics));
DELETE FROM hosoluutru WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM phuckhao WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM tonghopdiem WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM chitietdiem WHERE madiem IN (SELECT madiem FROM diemdanhgia WHERE madetai IN (SELECT madetai FROM old_e2e_topics));
DELETE FROM diemdanhgia WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM lichbaove WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM yeucau WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM congviec WHERE magiaidoan IN (SELECT magiaidoan FROM giaidoan WHERE madetai IN (SELECT madetai FROM old_e2e_topics));
DELETE FROM giaidoan WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM binhluan WHERE matailieu IN (SELECT matailieu FROM tailieu WHERE madetai IN (SELECT madetai FROM old_e2e_topics));
DELETE FROM phanbientailieu WHERE matailieu IN (SELECT matailieu FROM tailieu WHERE madetai IN (SELECT madetai FROM old_e2e_topics));
UPDATE tailieu SET matailieuthaythe = NULL WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM tailieu WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM vaitrogiangvien WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM phienbandetai WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM nhatkyhethong WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM thongbao WHERE madoituong IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM thanhviennhom WHERE manhom IN (SELECT manhom FROM nhomsinhvien WHERE madetai IN (SELECT madetai FROM old_e2e_topics));
DELETE FROM nhomsinhvien WHERE madetai IN (SELECT madetai FROM old_e2e_topics);
DELETE FROM detai WHERE madetai IN (SELECT madetai FROM old_e2e_topics);

-- 5. Dựng 6 đề tài [E2E-01]..[E2E-06] cùng nhóm SV, GVHD (1001), GVPB (1002), Kanban, Báo cáo cuối kỳ.
DO $$
DECLARE
    v_round_id       int;
    v_faculty_id     int;
    v_gvhd_id        int;
    v_gvpb_id        int;
    v_chair_id       int;
    v_sec_id         int;
    v_member_id      int;
    v_council_id     int;
    v_room_id        int;
    v_room_name      text;

    v_specs jsonb := '[
      {"code":"[E2E-01]","title":"[E2E-01] Hệ thống phát hiện gian lận thi cử trực tuyến","status":"DaXepLichBaoVe","s1":"24520049","s2":"24520050","s3":"24520051","gvhd":8.5,"gvpb":8.0},
      {"code":"[E2E-02]","title":"[E2E-02] Trợ lý học tập cá nhân hóa dùng RAG","status":"DaBaoVe","s1":"24520052","s2":"24520053","s3":"24520054","gvhd":8.0,"gvpb":7.5},
      {"code":"[E2E-03]","title":"[E2E-03] Phân tích cảm xúc phản hồi sinh viên đa kênh","status":"DaCongBoKetQua","s1":"24520055","s2":"24520056","s3":"24520057","gvhd":4.5,"gvpb":4.0},
      {"code":"[E2E-04]","title":"[E2E-04] Nền tảng giám sát chất lượng không khí IoT","status":"ChoNopHoSoLuuTru","s1":"24520058","s2":"24520059","s3":"24520060","gvhd":8.5,"gvpb":8.5},
      {"code":"[E2E-05]","title":"[E2E-05] Ứng dụng blockchain xác thực văn bằng số","status":"ChoNghiemThu","s1":"24520061","s2":"24520062","s3":"24520063","gvhd":9.0,"gvpb":8.5},
      {"code":"[E2E-06]","title":"[E2E-06] Tối ưu hóa lịch trình giao hàng chặng cuối","status":"LuuTru","s1":"24520064","s2":"24520065","s3":"24520066","gvhd":9.2,"gvpb":9.0}
    ]';
    v_item           jsonb;
    v_s1             int;
    v_s2             int;
    v_s3             int;
    v_topic_id       int;
    v_group_id       int;
    v_sprint_id      int;
    v_sched_id       int;
    v_doc_report_id  int;
    v_doc_code_id    int;
    v_doc_minutes_id int;
    v_doc_acc_id     int;
    v_doc_cert_id    int;
    v_dossier_id     int;
    v_acc_id         int;
    v_score_id       int;
    v_rubric         record;
    v_is_archived    boolean;
    v_pub_score      numeric(4,2);
    v_pub_grade      text;
BEGIN
    SELECT madot INTO v_round_id FROM e2e_round;
    SELECT manguoidung INTO v_faculty_id FROM nguoidung WHERE maso = '240000000101';
    SELECT manguoidung INTO v_gvhd_id    FROM nguoidung WHERE maso = '240000001001';
    SELECT manguoidung INTO v_gvpb_id    FROM nguoidung WHERE maso = '240000001002';
    SELECT manguoidung INTO v_chair_id   FROM nguoidung WHERE maso = '240000001004';
    SELECT manguoidung INTO v_sec_id     FROM nguoidung WHERE maso = '240000001005';
    SELECT manguoidung INTO v_member_id  FROM nguoidung WHERE maso = '240000001006';
    SELECT mahoidong   INTO v_council_id FROM hoidong WHERE madot = v_round_id AND tenhoidong = 'Hội đồng E2E Toàn trình';
    SELECT maphong, tenphong INTO v_room_id, v_room_name FROM phongbaove WHERE tenphong = 'P.A101' LIMIT 1;

    FOR v_item IN SELECT * FROM jsonb_array_elements(v_specs)
    LOOP
        SELECT manguoidung INTO v_s1 FROM nguoidung WHERE maso = v_item->>'s1';
        SELECT manguoidung INTO v_s2 FROM nguoidung WHERE maso = v_item->>'s2';
        SELECT manguoidung INTO v_s3 FROM nguoidung WHERE maso = v_item->>'s3';

        v_is_archived := (v_item->>'status') = 'LuuTru';
        v_pub_score := CASE v_item->>'code'
            WHEN '[E2E-03]' THEN 4.20
            WHEN '[E2E-04]' THEN 8.50
            WHEN '[E2E-05]' THEN 8.75
            WHEN '[E2E-06]' THEN 9.10
            ELSE NULL
        END;
        v_pub_grade := CASE v_item->>'code'
            WHEN '[E2E-03]' THEN 'Không đạt'
            WHEN '[E2E-04]' THEN 'Giỏi'
            WHEN '[E2E-05]' THEN 'Giỏi'
            WHEN '[E2E-06]' THEN 'Xuất sắc'
            ELSE NULL
        END;

        INSERT INTO detai (
            madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
            khoanhomvagvhd, khoatendetai, ngaycndtxacnhan, ngaygvhdxacnhan, ngaygvhdxacnhanthuchien,
            diemtong, xeploai, ngaycongbo, daluutru, ngayluutru, ngaytao, ngaycapnhat
        )
        VALUES (
            v_round_id,
            v_item->>'title',
            'Đề tài mẫu cho kịch bản kiểm thử toàn trình E2E (' || (v_item->>'code') || ').',
            'Hoàn thiện sản phẩm và kiểm chứng đầy đủ quy trình nghiệp vụ NCKH.',
            'SV_DeXuat',
            v_s1,
            v_item->>'status',
            TRUE,
            TRUE,
            now() - interval '45 days',
            now() - interval '44 days',
            now() - interval '43 days',
            v_pub_score,
            v_pub_grade,
            CASE WHEN v_pub_score IS NOT NULL THEN now() - interval '12 days' ELSE NULL END,
            v_is_archived,
            CASE WHEN v_is_archived THEN now() - interval '1 day' ELSE NULL END,
            now() - interval '60 days',
            now()
        )
        RETURNING madetai INTO v_topic_id;

        INSERT INTO phienbandetai (madetai, sophienban, tendetai, mota, muctieu, manguoisua, lydosua, ngaysua)
        VALUES (
            v_topic_id, 1, v_item->>'title',
            'Phiên bản gốc đã được Khoa phê duyệt.',
            'Hoàn thiện nghiên cứu theo đề cương đã duyệt.',
            v_s1, 'Khởi tạo đề tài E2E', now() - interval '60 days'
        );

        -- Nhóm 3 sinh viên
        INSERT INTO nhomsinhvien (madot, madetai, matruongnhom, daxoa, ngaytao)
        VALUES (v_round_id, v_topic_id, v_s1, FALSE, now() - interval '60 days')
        RETURNING manhom INTO v_group_id;

        INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
        VALUES
            (v_group_id, v_round_id, v_s1, 'DaVao', now() - interval '60 days', now() - interval '60 days', v_s1),
            (v_group_id, v_round_id, v_s2, 'DaVao', now() - interval '60 days', now() - interval '59 days', v_s1),
            (v_group_id, v_round_id, v_s3, 'DaVao', now() - interval '60 days', now() - interval '59 days', v_s1);

        -- Phân công GVHD & GVPB
        INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
        VALUES
            (v_topic_id, v_gvhd_id, 'GVHD', 'DangKy', v_faculty_id, now() - interval '58 days'),
            (v_topic_id, v_gvpb_id, 'GVPB', 'ChamBaoCao', v_faculty_id, now() - interval '25 days');

        -- Kanban hoàn thành 100%
        INSERT INTO giaidoan (madetai, tengiaidoan, loaigiaidoan, ngaybatdau, ngayketthuc, manguoitao, ngaytao, trangthai)
        VALUES (v_topic_id, 'Sprint 1: Thực hiện & hoàn thiện', 'Sprint', now() - interval '40 days', now() - interval '20 days', v_s1, now() - interval '40 days', 'DaKetThuc')
        RETURNING magiaidoan INTO v_sprint_id;

        INSERT INTO congviec (magiaidoan, manguoinhan, tieude, mota, trangthai, hanchot, manguoitao, ngaytao, ngaycapnhat)
        VALUES
            (v_sprint_id, v_s1, 'Khảo sát & thiết kế kiến trúc', 'Hoàn thành thiết kế tổng thể.', 'HoanThanh', now() - interval '30 days', v_s1, now() - interval '39 days', now() - interval '31 days'),
            (v_sprint_id, v_s2, 'Cài đặt mô-đun cốt lõi', 'Xây dựng và kiểm thử đơn vị.', 'HoanThanh', now() - interval '24 days', v_s1, now() - interval '38 days', now() - interval '25 days'),
            (v_sprint_id, v_s3, 'Thử nghiệm & viết báo cáo', 'Tổng hợp số liệu thực nghiệm.', 'HoanThanh', now() - interval '21 days', v_s1, now() - interval '35 days', now() - interval '21 days');

        -- Tài liệu đề cương, báo cáo cuối kỳ, source code
        INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
        VALUES (v_topic_id, v_s1, 'DeCuong', 'LienKet', 'https://drive.google.com/file/d/e2e-outline-' || v_topic_id, 1, 'DaDuyet', FALSE,
                '{"url":"https://drive.google.com/file/d/e2e-outline","reference":"v1.0"}', 'Đề cương đã duyệt', now() - interval '48 days');

        INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
        VALUES (v_topic_id, v_s1, 'BaoCaoCuoiKy', 'LienKet', 'https://drive.google.com/file/d/e2e-final-report-' || v_topic_id, 1, 'DaDuyet', FALSE,
                '{"url":"https://drive.google.com/file/d/e2e-final-report","reference":"final-v1"}', 'Báo cáo cuối kỳ bản chốt', now() - interval '22 days')
        RETURNING matailieu INTO v_doc_report_id;

        INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
        VALUES (v_topic_id, v_s1, 'SourceCode', 'LienKet', 'https://github.com/example/nckh-e2e-' || v_topic_id, 1, 'DaNop', FALSE,
                '{"url":"https://github.com/example/nckh-e2e","reference":"commit-abc1234"}', 'Mã nguồn phiên bản bảo vệ', now() - interval '22 days')
        RETURNING matailieu INTO v_doc_code_id;

        -- Điểm GVHD & GVPB đã chốt
        INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, diemliet, nhanxet, thoigiannhap, thoigianchot)
        VALUES
            (v_topic_id, v_gvhd_id, NULL, 'DiemGVHD', (v_item->>'gvhd')::numeric(4,2), FALSE, 'Nhóm làm việc nghiêm túc, đúng tiến độ Kanban.', now() - interval '20 days', now() - interval '19 days'),
            (v_topic_id, v_gvpb_id, NULL, 'DiemGVPB', (v_item->>'gvpb')::numeric(4,2), FALSE, 'Báo cáo trình bày rõ ràng, phương pháp phù hợp.', now() - interval '19 days', now() - interval '18 days');

        -- Lịch bảo vệ
        INSERT INTO lichbaove (
            mahoidong, madetai, maphong, lanbaove, phongbaove, thoigianbatdau, thoigianketthuc,
            trangthai, phienban, ketluan, noidungcanchinhsua, hanchinhsua,
            manguoichotdiem, ngaychotdiem, manguoixacnhanchinhsua, ngayxacnhanchinhsua
        )
        VALUES (
            v_council_id, v_topic_id, v_room_id, 1, v_room_name,
            CASE WHEN (v_item->>'status') = 'DaXepLichBaoVe' THEN now() - interval '10 minutes' ELSE now() - interval '15 days' END,
            CASE WHEN (v_item->>'status') = 'DaXepLichBaoVe' THEN now() + interval '50 minutes' ELSE now() - interval '14 days 23 hours' END,
            CASE WHEN (v_item->>'status') = 'DaXepLichBaoVe' THEN 'ChinhThuc' ELSE 'DaBaoVe' END,
            1,
            CASE
                WHEN (v_item->>'status') = 'DaXepLichBaoVe' THEN NULL
                WHEN (v_item->>'code') = '[E2E-02]' THEN 'DatCoChinhSua'
                WHEN (v_item->>'code') = '[E2E-03]' THEN 'KhongDat'
                ELSE 'Dat'
            END,
            CASE WHEN (v_item->>'code') = '[E2E-02]' THEN 'Bổ sung bảng so sánh kết quả thực nghiệm và làm rõ phần đánh giá hiệu năng ở Chương 4.' ELSE NULL END,
            CASE WHEN (v_item->>'code') = '[E2E-02]' THEN now() + interval '7 days' ELSE NULL END,
            CASE WHEN (v_item->>'status') <> 'DaXepLichBaoVe' THEN v_chair_id ELSE NULL END,
            CASE WHEN (v_item->>'status') <> 'DaXepLichBaoVe' THEN now() - interval '14 days' ELSE NULL END,
            CASE WHEN (v_item->>'code') IN ('[E2E-04]', '[E2E-05]', '[E2E-06]') THEN v_chair_id ELSE NULL END,
            CASE WHEN (v_item->>'code') IN ('[E2E-04]', '[E2E-05]', '[E2E-06]') THEN now() - interval '13 days' ELSE NULL END
        )
        RETURNING malich INTO v_sched_id;

        -- Nếu đã bảo vệ ([E2E-02]..[E2E-06]): tạo điểm 3 thành viên HĐ + chi tiết Rubric + Biên bản + Tổng hợp điểm
        IF (v_item->>'status') <> 'DaXepLichBaoVe' THEN
            FOR v_member_id IN SELECT unnest(ARRAY[v_chair_id, v_sec_id, v_member_id])
            LOOP
                INSERT INTO diemdanhgia (madetai, manguoicham, malich, loaidiem, diemso, diemliet, nhanxet, thoigiannhap, thoigianchot)
                VALUES (
                    v_topic_id, v_member_id, v_sched_id, 'DiemHoiDong',
                    CASE WHEN (v_item->>'code') = '[E2E-03]' THEN 4.20 ELSE 8.50 END,
                    FALSE,
                    CASE WHEN (v_item->>'code') = '[E2E-03]' THEN 'Kết quả thực nghiệm chưa đạt yêu cầu, cần hoàn thiện thêm để bảo vệ lại.' ELSE 'Bảo vệ tốt, trả lời phản biện thuyết phục.' END,
                    now() - interval '14 days', now() - interval '14 days'
                )
                RETURNING madiem INTO v_score_id;

                FOR v_rubric IN SELECT matieuchi FROM tieuchirubric WHERE madot = v_round_id ORDER BY thutu
                LOOP
                    INSERT INTO chitietdiem (madiem, matieuchi, diem, nhanxet)
                    VALUES (v_score_id, v_rubric.matieuchi, CASE WHEN (v_item->>'code') = '[E2E-03]' THEN 4.20 ELSE 8.50 END, 'Đánh giá theo Rubric');
                END LOOP;
            END LOOP;

            INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, snapshot, ghichu, ngaynop)
            VALUES (v_topic_id, v_sec_id, 'BienBanBaoVe', 'LienKet', 'https://drive.google.com/file/d/e2e-minutes-' || v_topic_id, 1, 'DaNop', FALSE,
                    '{"url":"https://drive.google.com/file/d/e2e-minutes","reference":"minutes-v1"}', 'Biên bản bảo vệ lần 1', now() - interval '14 days')
            RETURNING matailieu INTO v_doc_minutes_id;

            INSERT INTO tonghopdiem (
                madetai, lanbaove, diemgvhd, diemgvpb, diemhoidong, diemtong,
                xeploai, ketluanhd, ketquacuoi, trangthai, manguoicongbo, ngaytinh, ngaycongbo
            )
            VALUES (
                v_topic_id, 1,
                (v_item->>'gvhd')::numeric(4,2),
                (v_item->>'gvpb')::numeric(4,2),
                CASE WHEN (v_item->>'code') = '[E2E-03]' THEN 4.20 ELSE 8.50 END,
                CASE (v_item->>'code')
                    WHEN '[E2E-02]' THEN 8.15
                    WHEN '[E2E-03]' THEN 4.20
                    WHEN '[E2E-04]' THEN 8.50
                    WHEN '[E2E-05]' THEN 8.75
                    ELSE 9.10
                END,
                CASE (v_item->>'code')
                    WHEN '[E2E-02]' THEN 'Giỏi'
                    WHEN '[E2E-03]' THEN 'Không đạt'
                    WHEN '[E2E-04]' THEN 'Giỏi'
                    WHEN '[E2E-05]' THEN 'Giỏi'
                    ELSE 'Xuất sắc'
                END,
                CASE (v_item->>'code')
                    WHEN '[E2E-02]' THEN 'DatCoChinhSua'
                    WHEN '[E2E-03]' THEN 'KhongDat'
                    ELSE 'Dat'
                END,
                CASE WHEN (v_item->>'code') = '[E2E-03]' THEN 'KhongDat' ELSE 'Dat' END,
                CASE WHEN (v_item->>'code') = '[E2E-02]' THEN 'DaTinh' ELSE 'DaCongBo' END,
                CASE WHEN (v_item->>'code') = '[E2E-02]' THEN NULL ELSE v_faculty_id END,
                now() - interval '14 days',
                CASE WHEN (v_item->>'code') = '[E2E-02]' THEN NULL ELSE now() - interval '12 days' END
            );
        END IF;

        -- Giai đoạn Hồ sơ lưu trữ & Sản phẩm đầu ra ([E2E-04]..[E2E-06])
        IF (v_item->>'code') IN ('[E2E-04]', '[E2E-05]', '[E2E-06]') THEN
            INSERT INTO hosoluutru (
                madetai, lannop, trangthai, hannop, solangiahan,
                manguoixacnhangvhd, ngayxacnhangvhd, manguoikiemtrakhoa, ngaykiemtrakhoa,
                tomtatketqua, ghichu, ngaytao
            )
            VALUES (
                v_topic_id, 1,
                CASE (v_item->>'code')
                    WHEN '[E2E-04]' THEN 'ChoNop'
                    WHEN '[E2E-05]' THEN 'DaKiemTra'
                    ELSE 'HoanTat'
                END,
                now() + interval '25 days', 0,
                CASE WHEN (v_item->>'code') IN ('[E2E-05]', '[E2E-06]') THEN v_gvhd_id ELSE NULL END,
                CASE WHEN (v_item->>'code') IN ('[E2E-05]', '[E2E-06]') THEN now() - interval '5 days' ELSE NULL END,
                CASE WHEN (v_item->>'code') IN ('[E2E-05]', '[E2E-06]') THEN v_faculty_id ELSE NULL END,
                CASE WHEN (v_item->>'code') IN ('[E2E-05]', '[E2E-06]') THEN now() - interval '4 days' ELSE NULL END,
                CASE WHEN (v_item->>'code') IN ('[E2E-05]', '[E2E-06]') THEN 'Đề tài đã hoàn thành toàn bộ mục tiêu đề ra, mã nguồn và tài liệu đầy đủ.' ELSE NULL END,
                CASE WHEN (v_item->>'code') IN ('[E2E-05]', '[E2E-06]') THEN 'Hồ sơ hợp lệ' ELSE NULL END,
                now() - interval '6 days'
            )
            RETURNING mahoso INTO v_dossier_id;

            IF (v_item->>'code') IN ('[E2E-05]', '[E2E-06]') THEN
                INSERT INTO chitiethosoluutru (mahoso, matailieu, loaihoso, batbuoc, trangthaikiemtra, ghichu)
                VALUES
                    (v_dossier_id, v_doc_report_id, 'BaoCaoCuoiKy', TRUE, 'Dat', 'Bản báo cáo hoàn chỉnh'),
                    (v_dossier_id, v_doc_code_id, 'SourceCode', TRUE, 'Dat', 'Repository mã nguồn hoàn chỉnh');

                INSERT INTO sanphamdaura (madetai, tensanpham, loaisanpham, mota, matailieu, ngaykhaibao)
                VALUES (
                    v_topic_id,
                    'Hệ thống phần mềm & mã nguồn ' || (v_item->>'code'),
                    'SourceCode',
                    'Sản phẩm phần mềm hoàn chỉnh kèm tài liệu hướng dẫn triển khai.',
                    v_doc_code_id,
                    now() - interval '6 days'
                );
            END IF;
        END IF;

        -- Nghiệm thu & Chứng nhận ([E2E-06])
        IF (v_item->>'code') = '[E2E-06]' THEN
            INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, ngaynop)
            VALUES (v_topic_id, v_faculty_id, 'BienBanNghiemThu', 'LienKet', 'https://drive.google.com/file/d/e2e-acceptance-' || v_topic_id, 1, 'DaNop', FALSE, now() - interval '2 days')
            RETURNING matailieu INTO v_doc_acc_id;

            INSERT INTO nghiemthu (madetai, lannghiemthu, ketqua, manguoidanhgia, nhanxet, mabienban, ngaydanhgia, ngaychot)
            VALUES (v_topic_id, 1, 'Dat', v_faculty_id, 'Đề tài đạt yêu cầu nghiệm thu và đủ điều kiện lưu trữ.', v_doc_acc_id, now() - interval '2 days', now() - interval '2 days')
            RETURNING manghiemthu INTO v_acc_id;

            INSERT INTO tailieu (madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban, trangthai, quahan, ngaynop)
            VALUES (v_topic_id, v_faculty_id, 'ChungNhan', 'LienKet', 'https://drive.google.com/file/d/e2e-cert-' || v_topic_id, 1, 'DaNop', FALSE, now() - interval '1 day')
            RETURNING matailieu INTO v_doc_cert_id;

            INSERT INTO chungnhan (madetai, sohieu, manghiemthu, matailieu, ngaycap, manguoicap, trangthai)
            VALUES (v_topic_id, 'CN-E2E-' || v_topic_id || '-2026', v_acc_id, v_doc_cert_id, now() - interval '1 day', v_faculty_id, 'DaCap');
        END IF;
    END LOOP;
END $$;

COMMIT;
