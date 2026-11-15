-- SE310_NCKHSV / ISS-27 (UC-13: Khoa duyệt đề tài chính thức, khóa GVHD và nhóm)
-- Seed dữ liệu cho các bảng: detai, nhomsinhvien, vaitrogiangvien, thanhviennhom, phienbandetai, yeucau.
-- Tạo nhiều đề tài ở trạng thái 'ChoKhoaDuyet' (kèm mẫu 'KhoaYeuCauSua' và 'DaDuyet') trong đợt đang kích hoạt.
-- Chạy lại nhiều lần an toàn (idempotent).
--
-- Cách chạy (PowerShell, tại thư mục gốc dự án):
--   docker cp "scripts/seed_khoa_duyet_de_tai.sql" nckh-postgres:/tmp/seed_khoa_duyet_de_tai.sql
--   $dbUser = (docker exec nckh-postgres printenv POSTGRES_USER).Trim()
--   $dbName = (docker exec nckh-postgres printenv POSTGRES_DB).Trim()
--   docker exec nckh-postgres psql -U $dbUser -d $dbName -v ON_ERROR_STOP=1 -c "SET client_encoding TO 'UTF8';" -f /tmp/seed_khoa_duyet_de_tai.sql

BEGIN;

DO $seed_uc13$
DECLARE
    v_admin integer;
    v_khoa integer;
    v_round_id integer;
    v_next_seq integer;

    v_gv1 integer;
    v_gv2 integer;
    v_gv3 integer;
    v_gv4 integer;

    v_sv integer[];

    v_titles text[] := ARRAY[
        '[ISS27-01] Hệ thống gợi ý lộ trình học tập cá nhân hóa bằng mô hình ngôn ngữ lớn',
        '[ISS27-02] Nền tảng phát hiện bất thường giao dịch tài chính thời gian thực trên kiến trúc Microservices',
        '[ISS27-03] Ứng dụng thị giác máy tính hỗ trợ kiểm định chất lượng linh kiện bán dẫn',
        '[ISS27-04] Khung phân tích bảo mật tự động cho hợp đồng thông minh trên mạng Ethereum',
        '[ISS27-05] Hệ thống hỗ trợ chẩn đoán sớm bệnh lý võng mạc từ ảnh đáy mắt bằng học sâu',
        '[ISS27-06] Tối ưu hóa điều phối tài nguyên đám mây lai bằng học tăng cường đa tác tử'
    ];

    v_descriptions text[] := ARRAY[
        'Nghiên cứu và xây dựng trợ lý học vụ thông minh dựa trên RAG và LLM cho sinh viên CNTT.',
        'Xây dựng pipeline xử lý luồng sự kiện tốc độ cao với Kafka và mô hình phát hiện gian lận.',
        'Thiết kế mô hình nhận diện khuyết tật bề mặt bo mạch với độ trễ thấp trên thiết bị biên.',
        'Kết hợp phân tích tĩnh và kiểm thử tượng trưng để phát hiện lỗ hổng bảo mật Smart Contract.',
        'Huấn luyện và đánh giá mạng nơ-ron tích chập kết hợp cơ chế chú ý trên tập ảnh nhãn khoa.',
        'Đề xuất thuật toán lập lịch container tiết kiệm năng lượng và đảm bảo SLA trên hạ tầng Kubernetes.'
    ];

    v_objectives text[] := ARRAY[
        'Đạt độ chính xác truy xuất ngữ cảnh trên 88% và giao diện web thử nghiệm cho 200 sinh viên.',
        'Xử lý tối thiểu 5.000 sự kiện/giây với độ trễ trung bình dưới 120ms.',
        'Đạt mAP@0.5 từ 92% trở lên và đóng gói thành dịch vụ suy luận thời gian thực.',
        'Phát hiện chính xác 8 nhóm lỗ hổng phổ biến theo chuẩn SWC Registry.',
        'Hoàn thiện mô hình phân loại 5 mức độ bệnh lý kèm giải thích vùng tổn thương Grad-CAM.',
        'Giảm 18% chi phí tài nguyên so với bộ lập lịch mặc định trong kịch bản tải biến thiên.'
    ];

    v_statuses text[] := ARRAY[
        'ChoKhoaDuyet',
        'ChoKhoaDuyet',
        'ChoKhoaDuyet',
        'ChoKhoaDuyet',
        'KhoaYeuCauSua',
        'DaDuyet'
    ];

    v_similarities numeric(5,2)[] := ARRAY[
        12.50,
        18.00,
        28.50,
        10.00,
        22.00,
        8.50
    ];

    v_idx integer;
    v_leader integer;
    v_member integer;
    v_supervisor integer;
    v_group_id integer;
    v_topic_id integer;
    v_locked boolean;
BEGIN
    SELECT manguoidung INTO v_admin
    FROM nguoidung
    WHERE vairohethong = 'Admin' AND dakhoa = false AND daxoa = false
    ORDER BY manguoidung LIMIT 1;

    SELECT manguoidung INTO v_khoa
    FROM nguoidung
    WHERE vairohethong = 'Khoa' AND dakhoa = false AND daxoa = false
    ORDER BY manguoidung LIMIT 1;

    SELECT manguoidung INTO v_gv1 FROM nguoidung WHERE maso = 'GV001' LIMIT 1;
    SELECT manguoidung INTO v_gv2 FROM nguoidung WHERE maso = 'GV002' LIMIT 1;
    SELECT manguoidung INTO v_gv3 FROM nguoidung WHERE maso = 'GV003' LIMIT 1;
    SELECT manguoidung INTO v_gv4 FROM nguoidung WHERE maso = 'GV004' LIMIT 1;

    SELECT array_agg(manguoidung ORDER BY maso) INTO v_sv
    FROM nguoidung
    WHERE vairohethong = 'SinhVien' AND dakhoa = false AND daxoa = false;

    IF v_admin IS NULL OR v_khoa IS NULL OR v_gv1 IS NULL OR array_length(v_sv, 1) < 12 THEN
        RAISE EXCEPTION 'Thiếu dữ liệu tài khoản chuẩn. Hãy chạy scripts/seed_nguoidung.sql trước.';
    END IF;

    -- 1. Tìm hoặc kích hoạt một đợt nghiên cứu để gắn đề tài chờ Khoa duyệt.
    SELECT madot INTO v_round_id
    FROM dotdangky
    WHERE trangthai = 'DaKichHoat' AND daxoa = false
    ORDER BY madot DESC LIMIT 1;

    IF v_round_id IS NULL THEN
        SELECT madot INTO v_round_id
        FROM dotdangky
        WHERE daxoa = false
        ORDER BY ngaybatdau DESC, madot DESC LIMIT 1;

        IF v_round_id IS NULL THEN
            INSERT INTO dotdangky (
                tendot, ngaybatdau, ngayketthuc, trangthai,
                dakhoacauhinh, manguoitao, ngaytao, daxoa
            )
            VALUES (
                'Nghiên Cứu Khoa Học 2026 - Học Kỳ 1',
                now() - interval '10 days',
                now() + interval '150 days',
                'Nhap',
                false,
                v_admin,
                now(),
                false
            )
            RETURNING madot INTO v_round_id;
        END IF;

        SELECT COALESCE(MAX(thutukichhoat), 0) + 1 INTO v_next_seq FROM dotdangky;

        UPDATE dotdangky
        SET trangthai = 'DaKichHoat',
            dakhoacauhinh = true,
            ngaykichhoat = now(),
            thutukichhoat = COALESCE(thutukichhoat, v_next_seq),
            ngaybatdau = LEAST(ngaybatdau, now() - interval '5 days'),
            ngayketthuc = GREATEST(ngayketthuc, now() + interval '120 days')
        WHERE madot = v_round_id;
    END IF;

    -- 2. Đảm bảo đợt có cấu hình chính thức trong bảng cauhinhdot.
    IF NOT EXISTS (SELECT 1 FROM cauhinhdot WHERE madot = v_round_id) THEN
        INSERT INTO cauhinhdot (
            madot, sotvtoithieu, sotvtoida, dieukientinchi, sodetaitoidagvhd,
            nguongtrunglapcanhbao, nguongtrunglapchan, solannoplaibaocao,
            sovongsuadecuong, sotvhoidongtoithieu, nguongchenhlechdiem,
            solanbaovelaitoida, solangiahanhoso, sodotcamdangky,
            batbaocaogiuaky, chophepboquabuockanban,
            trongsogvhd, trongsogvpb, trongsohoidong, diemdat,
            thangxeploai, danhmuchosobatbuoc, ngaytao
        )
        VALUES (
            v_round_id, 2, 5, 30, 5,
            25.00, 40.00, 2,
            2, 3, 2.00,
            1, 1, 1,
            true, false,
            30.00, 30.00, 40.00, 5.00,
            '[{"ten":"Không đạt","tu":0,"den":5},{"ten":"Đạt","tu":5,"den":7},{"ten":"Khá","tu":7,"den":8.5},{"ten":"Giỏi","tu":8.5,"den":10}]'::jsonb,
            '["DE_CUONG","BAO_CAO_CUOI_KY","SOURCE_CODE"]'::jsonb,
            now()
        );
    END IF;

    -- 3. Đảm bảo mốc DangKyDeTai đang mở cho đợt này.
    IF NOT EXISTS (SELECT 1 FROM mocthoigian WHERE madot = v_round_id AND loaimoc = 'DangKyDeTai') THEN
        INSERT INTO mocthoigian (madot, loaimoc, thoigianbatdau, hanchot, batbuoc)
        VALUES (v_round_id, 'DangKyDeTai', now() - interval '5 days', now() + interval '30 days', true);
    ELSE
        UPDATE mocthoigian
        SET thoigianbatdau = LEAST(COALESCE(thoigianbatdau, now() - interval '5 days'), now() - interval '2 days'),
            hanchot = GREATEST(hanchot, now() + interval '20 days')
        WHERE madot = v_round_id AND loaimoc = 'DangKyDeTai';
    END IF;

    -- 4. Seed 6 nhóm sinh viên và 6 đề tài (4 ChoKhoaDuyet, 1 KhoaYeuCauSua, 1 DaDuyet).
    FOR v_idx IN 1..6 LOOP
        v_leader := v_sv[(v_idx - 1) * 2 + 1];
        v_member := v_sv[(v_idx - 1) * 2 + 2];
        v_supervisor := CASE
            WHEN v_idx IN (1, 2) THEN v_gv1
            WHEN v_idx IN (3, 4) THEN COALESCE(v_gv2, v_gv1)
            WHEN v_idx = 5 THEN COALESCE(v_gv3, v_gv1)
            ELSE COALESCE(v_gv4, v_gv1)
        END;
        v_locked := (v_statuses[v_idx] = 'DaDuyet');

        SELECT madetai INTO v_topic_id
        FROM detai
        WHERE madot = v_round_id AND tendetai = v_titles[v_idx]
        LIMIT 1;

        IF v_topic_id IS NULL THEN
            -- Kiểm tra xem sinh viên leader đã có nhóm trong đợt chưa
            SELECT manhom INTO v_group_id
            FROM nhomsinhvien
            WHERE madot = v_round_id AND matruongnhom = v_leader AND daxoa = false
            LIMIT 1;

            IF v_group_id IS NULL THEN
                INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao)
                VALUES (v_round_id, v_leader, false, now() - (v_idx || ' days')::interval)
                RETURNING manhom INTO v_group_id;
            END IF;

            -- Thêm trưởng nhóm và thành viên vào thanhviennhom nếu chưa có trong đợt
            IF NOT EXISTS (
                SELECT 1 FROM thanhviennhom
                WHERE madot = v_round_id AND masinhvien = v_leader AND trangthai = 'DaVao'
            ) THEN
                INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
                VALUES (v_group_id, v_round_id, v_leader, 'DaVao', now() - interval '3 days', now() - interval '3 days', v_leader);
            END IF;

            IF NOT EXISTS (
                SELECT 1 FROM thanhviennhom
                WHERE madot = v_round_id AND masinhvien = v_member AND trangthai = 'DaVao'
            ) THEN
                INSERT INTO thanhviennhom (manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi)
                VALUES (v_group_id, v_round_id, v_member, 'DaVao', now() - interval '3 days', now() - interval '2 days', v_leader);
            END IF;

            -- Tạo đề tài
            INSERT INTO detai (
                madot, tendetai, mota, muctieu, nguondexuat, manguoitao,
                trangthai, khoatendetai, khoanhomvagvhd, daluutru, ngaytao, ngaycapnhat
            )
            VALUES (
                v_round_id,
                v_titles[v_idx],
                v_descriptions[v_idx],
                v_objectives[v_idx],
                CASE WHEN v_idx = 3 THEN 'GV_DeXuat' ELSE 'SV_DeXuat' END,
                CASE WHEN v_idx = 3 THEN v_supervisor ELSE v_leader END,
                v_statuses[v_idx],
                false,
                v_locked,
                false,
                now() - (v_idx || ' days')::interval,
                now() - interval '1 hour'
            )
            RETURNING madetai INTO v_topic_id;

            -- Gắn đề tài vào nhóm nếu nhóm chưa có đề tài
            UPDATE nhomsinhvien
            SET madetai = v_topic_id
            WHERE manhom = v_group_id AND madetai IS NULL;

            -- Tạo phiên bản đề tài
            INSERT INTO phienbandetai (
                madetai, sophienban, tendetai, mota, muctieu, lydosua,
                tyletrunglapcaonhat, chitiettrunglap, giaitrinhtrunglap,
                lydogvchapnhan, manguoisua, ngaysua
            )
            VALUES (
                v_topic_id,
                1,
                v_titles[v_idx],
                v_descriptions[v_idx],
                v_objectives[v_idx],
                'Phiên bản khởi tạo đề xuất',
                v_similarities[v_idx],
                jsonb_build_object('matchedTitle', 'Đề tài lưu trữ khóa trước', 'method', 'name-token-overlap-mock'),
                CASE WHEN v_similarities[v_idx] >= 25.00 THEN 'Nhóm sử dụng tập dữ liệu mới và kiến trúc suy luận biên khác biệt.' ELSE NULL END,
                CASE WHEN v_similarities[v_idx] >= 25.00 THEN 'Đồng ý hướng dẫn vì hướng tiếp cận thực nghiệm hoàn toàn mới.' ELSE NULL END,
                v_leader,
                now() - interval '2 days'
            );

            -- Phân công GVHD đang hoạt động (đã chấp thuận hướng dẫn)
            INSERT INTO vaitrogiangvien (
                madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong
            )
            VALUES (
                v_topic_id, v_supervisor, 'GVHD', 'HuongDan', v_supervisor, now() - interval '1 day'
            );

            -- Lưu bản ghi yêu cầu GVHD đã duyệt
            INSERT INTO yeucau (
                loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat,
                trangthai, manguoiduyet, ngaygui, ngayduyet, ghichuduyet
            )
            VALUES (
                'GVHDXacNhan',
                v_round_id,
                v_topic_id,
                v_leader,
                'Đề nghị giảng viên hướng dẫn đề tài',
                jsonb_build_object('maGVHD', v_supervisor),
                'DaDuyet',
                v_supervisor,
                now() - interval '2 days',
                now() - interval '1 day',
                'GVHD đồng ý nhận hướng dẫn và chuyển hồ sơ lên Khoa xét duyệt.'
            );

            -- Nếu là đề tài Khoa yêu cầu chỉnh sửa hoặc Đã duyệt thì ghi nhận thêm lịch sử Khoa
            IF v_statuses[v_idx] = 'KhoaYeuCauSua' THEN
                INSERT INTO yeucau (
                    loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat,
                    trangthai, manguoiduyet, ngaygui, ngayduyet, ghichuduyet
                )
                VALUES (
                    'KhoaDuyetDeTai',
                    v_round_id,
                    v_topic_id,
                    v_leader,
                    'Cần bổ sung rõ phạm vi dữ liệu ảnh đáy mắt và chỉ số đánh giá lâm sàng.',
                    jsonb_build_object('ketQua', 'YeuCauSua', 'khoaNhomVaGVHD', false),
                    'TuChoi',
                    v_khoa,
                    now() - interval '12 hours',
                    now() - interval '12 hours',
                    'Cần bổ sung rõ phạm vi dữ liệu ảnh đáy mắt và chỉ số đánh giá lâm sàng.'
                );
            ELSIF v_statuses[v_idx] = 'DaDuyet' THEN
                INSERT INTO yeucau (
                    loaiyeucau, madot, madetai, manguoigui, lydo, noidungdexuat,
                    trangthai, manguoiduyet, ngaygui, ngayduyet, ghichuduyet
                )
                VALUES (
                    'KhoaDuyetDeTai',
                    v_round_id,
                    v_topic_id,
                    v_leader,
                    'Khoa phê duyệt đề tài chính thức',
                    jsonb_build_object('ketQua', 'Duyet', 'khoaNhomVaGVHD', true, 'khoaTenDeTai', false),
                    'DaDuyet',
                    v_khoa,
                    now() - interval '6 hours',
                    now() - interval '6 hours',
                    'Hồ sơ đầy đủ, phê duyệt chính thức và khóa Nhóm & GVHD.'
                );

                INSERT INTO tailieu (
                    madetai, manguoinop, loaitailieu, kieunguon, duongdan,
                    phienban, trangthai, quahan, snapshot, ghichu, ngaynop
                )
                VALUES (
                    v_topic_id,
                    v_khoa,
                    'KhongGianTaiLieu',
                    'LienKet',
                    '/topics/' || v_topic_id || '/documents',
                    1,
                    'DaKhoiTao',
                    false,
                    jsonb_build_object('workspaceInitialized', true, 'initializedBy', v_khoa),
                    'Khởi tạo không gian tài liệu khi Khoa phê duyệt đề tài chính thức.',
                    now() - interval '6 hours'
                );

                INSERT INTO binhluan (madetai, manguoiviet, noidung, daan, ngaytao)
                VALUES (
                    v_topic_id,
                    v_khoa,
                    'Hệ thống đã khởi tạo không gian tài liệu và thảo luận cho đề tài sau khi Khoa phê duyệt chính thức.',
                    false,
                    now() - interval '6 hours'
                );
            END IF;
        END IF;
    END LOOP;

    RAISE NOTICE 'Đã seed dữ liệu ISS-27 (Khoa duyệt đề tài) cho đợt #%.', v_round_id;
END $seed_uc13$;

COMMIT;

-- Kiểm tra danh sách đề tài vừa seed:
SELECT d.madetai, d.tendetai, d.trangthai, d.khoanhomvagvhd, d.khoatendetai, n.manhom
FROM detai d
JOIN nhomsinhvien n ON n.madetai = d.madetai
WHERE d.tendetai LIKE '[ISS27-%'
ORDER BY d.madetai;
