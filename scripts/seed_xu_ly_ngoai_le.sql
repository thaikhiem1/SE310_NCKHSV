-- SE310_NCKHSV / ISS-28 (UC-14: Xử lý ngoại lệ sau khóa — SV15, K03, S04)
-- Bảng liên quan: yeucau, detai, thanhviennhom, vaitrogiangvien, nhomsinhvien, nhatkyhethong.
-- Seed dữ liệu đề tài đã khóa (DaDuyet, khoanhomvagvhd = true) kèm các yêu cầu ngoại lệ ở đầy đủ 6 loại:
--   1. RutNhom (Rút nhóm / Rời nhóm)
--   2. RutDeTai (Rút đề tài)
--   3. DoiGVHD (Đổi giảng viên hướng dẫn)
--   4. DoiThanhVien (Đổi thành viên nhóm)
--   5. DoiChuNhiem (Đổi Chủ nhiệm đề tài)
--   6. DoiTenDeTai (Đổi tên đề tài)
-- Chạy lại nhiều lần an toàn (idempotent).
--
-- Cách chạy (PowerShell, tại thư mục gốc dự án):
--   docker cp "scripts/seed_xu_ly_ngoai_le.sql" nckh-postgres:/tmp/seed_xu_ly_ngoai_le.sql
--   $dbUser = (docker exec nckh-postgres printenv POSTGRES_USER).Trim()
--   $dbName = (docker exec nckh-postgres printenv POSTGRES_DB).Trim()
--   docker exec nckh-postgres psql -U $dbUser -d $dbName -v ON_ERROR_STOP=1 -c "SET client_encoding TO 'UTF8';" -f /tmp/seed_xu_ly_ngoai_le.sql

BEGIN;

DO $seed_uc14$
DECLARE
    v_admin integer;
    v_khoa integer;
    v_round_id integer;
    v_gv1 integer;
    v_gv2 integer;
    v_gv3 integer;
    v_gv1_name text;
    v_gv2_name text;
    v_gv3_name text;
    v_sv integer[];
    v_leader integer;
    v_member integer;
    v_leader_name text;
    v_leader_code text;
    v_member_name text;
    v_member_code text;
    v_group_id integer;
    v_topic_id integer;
    v_req_id integer;
BEGIN
    SELECT manguoidung INTO v_admin
    FROM nguoidung
    WHERE vairohethong = 'Admin' AND dakhoa = false AND daxoa = false
    ORDER BY manguoidung LIMIT 1;

    SELECT manguoidung INTO v_khoa
    FROM nguoidung
    WHERE vairohethong = 'Khoa' AND dakhoa = false AND daxoa = false
    ORDER BY manguoidung LIMIT 1;

    SELECT manguoidung, hoten INTO v_gv1, v_gv1_name FROM nguoidung WHERE maso = 'GV001' LIMIT 1;
    SELECT manguoidung, hoten INTO v_gv2, v_gv2_name FROM nguoidung WHERE maso = 'GV002' LIMIT 1;
    SELECT manguoidung, hoten INTO v_gv3, v_gv3_name FROM nguoidung WHERE maso = 'GV003' LIMIT 1;

    SELECT array_agg(manguoidung ORDER BY maso) INTO v_sv
    FROM nguoidung
    WHERE vairohethong = 'SinhVien' AND dakhoa = false AND daxoa = false;

    IF v_admin IS NULL OR v_khoa IS NULL OR v_gv1 IS NULL OR array_length(v_sv, 1) < 10 THEN
        RAISE EXCEPTION 'Thiếu dữ liệu tài khoản chuẩn. Hãy chạy scripts/seed_nguoidung.sql trước.';
    END IF;

    SELECT madot INTO v_round_id
    FROM dotdangky
    WHERE trangthai = 'DaKichHoat' AND daxoa = false
    ORDER BY madot DESC LIMIT 1;

    IF v_round_id IS NULL THEN
        RAISE EXCEPTION 'Chưa có đợt nghiên cứu đang kích hoạt. Hãy chạy scripts/seed_khoa_duyet_de_tai.sql trước.';
    END IF;

    -- Lấy cặp sinh viên cho đề tài đã khóa mẫu ISS-28
    v_leader := v_sv[11];
    v_member := v_sv[12];

    SELECT hoten, maso INTO v_leader_name, v_leader_code FROM nguoidung WHERE manguoidung = v_leader;
    SELECT hoten, maso INTO v_member_name, v_member_code FROM nguoidung WHERE manguoidung = v_member;

    -- Tìm đề tài đã khóa [ISS27-06] hoặc tạo mới đề tài đã khóa [ISS28-01]
    SELECT madetai INTO v_topic_id
    FROM detai
    WHERE madot = v_round_id AND (tendetai LIKE '[ISS28-01]%' OR tendetai LIKE '[ISS27-06]%')
    ORDER BY madetai DESC LIMIT 1;

    IF v_topic_id IS NULL THEN
        INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao)
        VALUES (v_round_id, v_leader, false, now() - interval '7 days')
        RETURNING manhom INTO v_group_id;

        IF NOT EXISTS (
            SELECT 1 FROM thanhviennhom
            WHERE madot = v_round_id AND masinhvien = v_leader AND trangthai = 'DaVao'
        ) THEN
            INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
            VALUES (v_group_id, v_round_id, v_leader, 'DaVao', now() - interval '7 days', now() - interval '7 days', v_leader);
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM thanhviennhom
            WHERE madot = v_round_id AND masinhvien = v_member AND trangthai = 'DaVao'
        ) THEN
            INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
            VALUES (v_group_id, v_round_id, v_member, 'DaVao', now() - interval '7 days', now() - interval '6 days', v_leader);
        END IF;

        INSERT INTO detai (
            madot, tendetai, mota, muctieu, nguondexuat, manguoitao,
            trangthai, khoatendetai, khoanhomvagvhd, daluutru, ngaytao, ngaycapnhat
        )
        VALUES (
            v_round_id,
            '[ISS28-01] Tối ưu hóa điều phối tài nguyên đám mây lai bằng học tăng cường đa tác tử',
            'Đề xuất thuật toán lập lịch container tiết kiệm năng lượng và đảm bảo SLA trên hạ tầng Kubernetes.',
            'Giảm 18% chi phí tài nguyên so với bộ lập lịch mặc định trong kịch bản tải biến thiên.',
            'SV_DeXuat',
            v_leader,
            'ChoNopDeCuong',
            false,
            true,
            false,
            now() - interval '6 days',
            now() - interval '1 day'
        )
        RETURNING madetai INTO v_topic_id;

        UPDATE nhomsinhvien SET madetai = v_topic_id WHERE manhom = v_group_id;

        INSERT INTO vaitrogiangvien (
            madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong
        )
        VALUES (
            v_topic_id, v_gv1, 'GVHD', 'HuongDan', v_khoa, now() - interval '5 days'
        );
    ELSE
        UPDATE detai
        SET trangthai = 'ChoNopDeCuong',
            khoanhomvagvhd = true,
            daluutru = false
        WHERE madetai = v_topic_id;

        SELECT manhom, matruongnhom INTO v_group_id, v_leader
        FROM nhomsinhvien
        WHERE madetai = v_topic_id AND daxoa = false
        LIMIT 1;

        SELECT masinhvien INTO v_member
        FROM thanhviennhom
        WHERE manhom = v_group_id AND trangthai = 'DaVao' AND masinhvien <> v_leader
        LIMIT 1;

        SELECT hoten, maso INTO v_leader_name, v_leader_code FROM nguoidung WHERE manguoidung = v_leader;
        SELECT hoten, maso INTO v_member_name, v_member_code FROM nguoidung WHERE manguoidung = COALESCE(v_member, v_leader);
    END IF;

    -- 1. Seed yêu cầu ngoại lệ DoiGVHD (Chờ Khoa duyệt)
    IF NOT EXISTS (
        SELECT 1 FROM yeucau WHERE madetai = v_topic_id AND loaiyeucau = 'DoiGVHD'
    ) THEN
        INSERT INTO yeucau (
            loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat, trangthai, ngaygui
        )
        VALUES (
            'DoiGVHD',
            v_round_id,
            v_topic_id,
            v_leader,
            'GVHD hiện tại có lịch công tác nước ngoài dài hạn nên đề nghị chuyển sang GVHD cùng bộ môn.',
            jsonb_build_object(
                'loaiNgoaiLe', 'DoiGVHD',
                'maNhom', v_group_id,
                'maDeTai', v_topic_id,
                'maGVHDCu', v_gv1,
                'tenGVHDCu', v_gv1_name,
                'maGVHDMoi', COALESCE(v_gv2, v_gv1),
                'tenGVHDMoi', COALESCE(v_gv2_name, v_gv1_name),
                'tomTatTruoc', 'GVHD hiện tại: ' || COALESCE(v_gv1_name, 'GV001'),
                'tomTatSau', 'GVHD mới: ' || COALESCE(v_gv2_name, 'GV002')
            ),
            'ChoDuyet',
            now() - interval '4 hours'
        )
        RETURNING mayeucau INTO v_req_id;

        INSERT INTO nhatkyhethong (
            manguoidung, madetai, hanhdong, loaithucthe, mathucthe, giatricu, giatrimoi, lydo, thoigian
        )
        VALUES (
            v_leader,
            v_topic_id,
            'ADD',
            'DeTai',
            v_topic_id,
            jsonb_build_object('maGVHD', v_gv1, 'tenGVHD', v_gv1_name)::text,
            jsonb_build_object('eventCode', 'GuiYeuCauNgoaiLe_DoiGVHD', 'maYeuCau', v_req_id, 'maGVHDMoi', COALESCE(v_gv2, v_gv1))::text,
            'Gửi yêu cầu ngoại lệ Đổi GVHD',
            now() - interval '4 hours'
        );
    END IF;

    -- 2. Seed yêu cầu ngoại lệ DoiTenDeTai (Chờ Khoa duyệt — do GVHD gửi từ trang S04)
    IF NOT EXISTS (
        SELECT 1 FROM yeucau WHERE madetai = v_topic_id AND loaiyeucau = 'DoiTenDeTai'
    ) THEN
        INSERT INTO yeucau (
            loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat, trangthai, ngaygui
        )
        VALUES (
            'DoiTenDeTai',
            v_round_id,
            v_topic_id,
            v_gv1,
            'Cập nhật tên đề tài sát với phạm vi thực nghiệm Kubernetes Multi-Cluster theo góp ý chuyên môn.',
            jsonb_build_object(
                'loaiNgoaiLe', 'DoiTenDeTai',
                'maNhom', v_group_id,
                'maDeTai', v_topic_id,
                'tenDeTaiCu', '[ISS28-01] Tối ưu hóa điều phối tài nguyên đám mây lai bằng học tăng cường đa tác tử',
                'tenDeTaiMoi', '[ISS28-01] Điều phối thông minh tài nguyên Kubernetes đa cụm bằng học tăng cường sâu',
                'tyLeTrungLap', 14.20,
                'tomTatTruoc', 'Tên cũ: [ISS28-01] Tối ưu hóa điều phối tài nguyên đám mây lai bằng học tăng cường đa tác tử',
                'tomTatSau', 'Tên mới: [ISS28-01] Điều phối thông minh tài nguyên Kubernetes đa cụm bằng học tăng cường sâu (Trùng lặp: 14.20%)'
            ),
            'ChoDuyet',
            now() - interval '3 hours'
        );
    END IF;

    -- 3. Seed yêu cầu ngoại lệ DoiChuNhiem (Chờ Khoa duyệt)
    IF v_member IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM yeucau WHERE madetai = v_topic_id AND loaiyeucau = 'DoiChuNhiem'
    ) THEN
        INSERT INTO yeucau (
            loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat, trangthai, ngaygui
        )
        VALUES (
            'DoiChuNhiem',
            v_round_id,
            v_topic_id,
            v_leader,
            'Chuyển giao vai trò Chủ nhiệm đề tài cho thành viên phụ trách chính phần triển khai thực nghiệm.',
            jsonb_build_object(
                'loaiNgoaiLe', 'DoiChuNhiem',
                'maNhom', v_group_id,
                'maDeTai', v_topic_id,
                'maChuNhiemCu', v_leader,
                'tenChuNhiemCu', v_leader_name || ' (' || v_leader_code || ')',
                'maChuNhiemMoi', v_member,
                'tenChuNhiemMoi', v_member_name || ' (' || v_member_code || ')',
                'tomTatTruoc', 'Chủ nhiệm hiện tại: ' || v_leader_name,
                'tomTatSau', 'Chủ nhiệm mới: ' || v_member_name
            ),
            'ChoDuyet',
            now() - interval '2 hours'
        );
    END IF;

    -- 4. Seed yêu cầu ngoại lệ DoiThanhVien (Đã duyệt mẫu kèm log UNLOCK -> APPROVE -> LOCK)
    IF NOT EXISTS (
        SELECT 1 FROM yeucau WHERE madetai = v_topic_id AND loaiyeucau = 'DoiThanhVien'
    ) THEN
        INSERT INTO yeucau (
            loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat,
            trangthai, manguoiduyet, ngaygui, ngayduyet, ghichuduyet
        )
        VALUES (
            'DoiThanhVien',
            v_round_id,
            v_topic_id,
            v_leader,
            'Bổ sung thành viên phụ trách kiểm thử hiệu năng hệ thống phân tán.',
            jsonb_build_object(
                'loaiNgoaiLe', 'DoiThanhVien',
                'loaiThayDoiThanhVien', 'ThemThanhVien',
                'maNhom', v_group_id,
                'maDeTai', v_topic_id,
                'daMoKhoaTamThoi', true,
                'daKhoaLaiSauDuyet', true,
                'tomTatTruoc', 'Nhóm có 2 thành viên trước khi bổ sung',
                'tomTatSau', 'Đã kiểm tra tín chỉ, bổ sung thành viên hợp lệ và khóa lại nhóm'
            ),
            'DaDuyet',
            v_khoa,
            now() - interval '1 day',
            now() - interval '20 hours',
            'Khoa đã kiểm tra điều kiện tín chỉ, mở khóa tạm thời, áp dụng thay đổi và khóa lại nhóm.'
        )
        RETURNING mayeucau INTO v_req_id;

        INSERT INTO nhatkyhethong (
            manguoidung, madetai, hanhdong, loaithucthe, mathucthe, giatricu, giatrimoi, lydo, thoigian
        )
        VALUES
        (
            v_khoa,
            v_topic_id,
            'UNLOCK',
            'DeTai',
            v_topic_id,
            jsonb_build_object('khoaNhomVaGVHD', true)::text,
            jsonb_build_object('eventCode', 'MoKhoaTamThoiNgoaiLe', 'maYeuCau', v_req_id, 'khoaNhomVaGVHD', false)::text,
            'Mở khóa tạm thời có phạm vi để áp dụng yêu cầu ngoại lệ',
            now() - interval '20 hours'
        ),
        (
            v_khoa,
            v_topic_id,
            'APPROVE',
            'DeTai',
            v_topic_id,
            jsonb_build_object('soThanhVien', 2)::text,
            jsonb_build_object('eventCode', 'KhoaDuyetNgoaiLe_DoiThanhVien', 'maYeuCau', v_req_id, 'daKhoaLai', true)::text,
            'Khoa duyệt yêu cầu ngoại lệ Đổi thành viên nhóm',
            now() - interval '20 hours'
        ),
        (
            v_khoa,
            v_topic_id,
            'LOCK',
            'DeTai',
            v_topic_id,
            jsonb_build_object('khoaNhomVaGVHD', false)::text,
            jsonb_build_object('eventCode', 'KhoaLaiSauNgoaiLe', 'maYeuCau', v_req_id, 'khoaNhomVaGVHD', true)::text,
            'Khóa lại đề tài sau khi áp dụng ngoại lệ',
            now() - interval '20 hours'
        );
    END IF;

    -- 5. Seed yêu cầu ngoại lệ RutNhom (Đã từ chối mẫu vì vi phạm số thành viên tối thiểu)
    IF NOT EXISTS (
        SELECT 1 FROM yeucau WHERE madetai = v_topic_id AND loaiyeucau = 'RutNhom'
    ) THEN
        INSERT INTO yeucau (
            loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat,
            trangthai, manguoiduyet, ngaygui, ngayduyet, ghichuduyet
        )
        VALUES (
            'RutNhom',
            v_round_id,
            v_topic_id,
            COALESCE(v_member, v_leader),
            'Xin rút khỏi nhóm vì lý do lịch học cá nhân.',
            jsonb_build_object(
                'loaiNgoaiLe', 'RutNhom',
                'maNhom', v_group_id,
                'maDeTai', v_topic_id,
                'maSinhVienCu', COALESCE(v_member, v_leader),
                'tenSinhVienCu', v_member_name,
                'tomTatTruoc', 'Nhóm hiện có 2 thành viên',
                'tomTatSau', 'Rút 1 thành viên (còn 1 thành viên)'
            ),
            'TuChoi',
            v_khoa,
            now() - interval '18 hours',
            now() - interval '16 hours',
            'Từ chối do nhóm cần duy trì tối thiểu 2 thành viên hoặc phải bổ sung thành viên thay thế.'
        );
    END IF;

    -- 6. Seed yêu cầu ngoại lệ RutDeTai (Chờ Khoa duyệt)
    IF NOT EXISTS (
        SELECT 1 FROM yeucau WHERE madetai = v_topic_id AND loaiyeucau = 'RutDeTai'
    ) THEN
        INSERT INTO yeucau (
            loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat, trangthai, ngaygui
        )
        VALUES (
            'RutDeTai',
            v_round_id,
            v_topic_id,
            v_leader,
            'Nhóm xin rút đề tài có phê duyệt của Khoa để chuyển hướng nghiên cứu vào học kỳ sau.',
            jsonb_build_object(
                'loaiNgoaiLe', 'RutDeTai',
                'maNhom', v_group_id,
                'maDeTai', v_topic_id,
                'khongPhatSinhLenhCam', true,
                'tomTatTruoc', 'Trạng thái đề tài: DaDuyet (Đang khóa Nhóm & GVHD)',
                'tomTatSau', 'Chuyển trạng thái sang Rut, lưu trữ kèm nhãn, KHÔNG phát sinh lệnh cấm đăng ký'
            ),
            'ChoDuyet',
            now() - interval '1 hour'
        );
    END IF;

    RAISE NOTICE 'Đã seed dữ liệu ISS-28 (Xử lý ngoại lệ sau khóa) cho đề tài #% trong đợt #%.', v_topic_id, v_round_id;
END $seed_uc14$;

COMMIT;

-- Kiểm tra danh sách yêu cầu ngoại lệ vừa seed:
SELECT y.mayeucau, y.loaiyeucau, y.trangthai, y.madetai, y.lydo, y.ngaygui
FROM yeucau y
WHERE y.loaiyeucau IN ('RutNhom', 'RutDeTai', 'DoiGVHD', 'DoiThanhVien', 'DoiChuNhiem', 'DoiTenDeTai')
ORDER BY y.mayeucau DESC;
