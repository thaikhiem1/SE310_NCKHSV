-- Seed đề tài giảng viên đăng (chỉ dùng cho local/test). Chạy lại nhiều lần không tạo trùng.
-- Yêu cầu: đã chạy seed_nguoidung.sql và có ít nhất một đợt đã kích hoạt (seed_registration_2022_2026.sql).
-- Phủ các trạng thái: duyệt (ChoDuyet/DaDuyet/TuChoi) x có nhóm/chưa có nhóm x đã hủy.
BEGIN;

DO $$
DECLARE
    v_dot int;
    v_gv  int[];
    v_sv  int;
    v_id  int;
    r     record;
BEGIN
    SELECT madot INTO v_dot FROM dotdangky
    WHERE daxoa = false AND trangthai = 'DaKichHoat'
    ORDER BY ngaybatdau DESC LIMIT 1;
    IF v_dot IS NULL THEN
        RAISE EXCEPTION 'Chưa có đợt đăng ký nào đã kích hoạt; hãy chạy seed đợt trước.';
    END IF;

    SELECT array_agg(manguoidung ORDER BY maso) INTO v_gv FROM nguoidung WHERE maso IN ('GV001', 'GV002', 'GV003');
    SELECT manguoidung INTO v_sv FROM nguoidung WHERE maso = 'SV001';
    IF v_gv IS NULL OR array_length(v_gv, 1) < 3 OR v_sv IS NULL THEN
        RAISE EXCEPTION 'Thiếu người dùng GV001-GV003 hoặc SV001; hãy chạy seed_nguoidung.sql trước.';
    END IF;

    FOR r IN
        SELECT * FROM (VALUES
            (1, '[Seed] Hệ thống gợi ý tài liệu nghiên cứu',  'Xây dựng hệ thống gợi ý tài liệu cho sinh viên.',  'Đề xuất tài liệu phù hợp chủ đề.',  'ChoDuyet', false, false),
            (2, '[Seed] Nhận dạng chữ viết tay tiếng Việt',    'Mô hình nhận dạng chữ viết tay.',                  'Đạt độ chính xác trên 90%.',         'DaDuyet',  false, false),
            (3, '[Seed] Ứng dụng quản lý phòng thí nghiệm',    'Quản lý lịch và thiết bị phòng thí nghiệm.',       'Giảm thời gian đặt lịch.',           'DaDuyet',  true,  false),
            (1, '[Seed] Chatbot hỗ trợ tuyển sinh',            'Chatbot trả lời câu hỏi tuyển sinh.',              'Trả lời đúng các câu hỏi thường gặp.', 'TuChoi',  false, false),
            (2, '[Seed] Phân tích cảm xúc đánh giá sản phẩm',  'Phân loại cảm xúc đánh giá tiếng Việt.',           'So sánh ba mô hình phân loại.',      'DaDuyet',  false, true)
        ) AS t(gv_idx, ten, mota, muctieu, duyet, co_nhom, da_huy)
    LOOP
        SELECT madetai INTO v_id FROM detai WHERE tendetai = r.ten AND madot = v_dot;
        IF v_id IS NULL THEN
            INSERT INTO detai (madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                               trangthaiduyet, dahuy, ngayhuy, daluutru, ngaytao, ngaycapnhat)
            VALUES (v_dot, r.ten, r.mota, r.muctieu, 'GV_DeXuat', v_gv[r.gv_idx], 'DaGVHDXacNhan',
                    r.duyet, r.da_huy, CASE WHEN r.da_huy THEN now() END, false, now(), now())
            RETURNING madetai INTO v_id;

            INSERT INTO vaitrogiangvien (madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong)
            VALUES (v_id, v_gv[r.gv_idx], 'GVHD', 'HuongDan', v_gv[r.gv_idx], now());
        END IF;

        IF r.co_nhom AND NOT EXISTS (SELECT 1 FROM nhomsinhvien WHERE madetai = v_id AND daxoa = false) THEN
            INSERT INTO nhomsinhvien (madot, madetai, matruongnhom, daxoa, ngaytao)
            VALUES (v_dot, v_id, v_sv, false, now());
        END IF;
    END LOOP;
END $$;

COMMIT;
