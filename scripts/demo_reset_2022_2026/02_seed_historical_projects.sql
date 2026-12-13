\set ON_ERROR_STOP on
\encoding UTF8

-- CHI CHAY SAU 01_seed_accounts_rounds.sql TREN LOCAL/TEST.
-- Moi dot da ket thuc co 3 nhom x 5 SV, duoc xao tron doc lap theo tung dot.
-- Dot nhap moi nhat la dot trong hoan toan: khong cau hinh dot, rubric, moc thoi gian,
-- nhom, de tai hay hoi dong.
-- Du lieu gom de cuong/phan bien, bao ve, diem cong bo, tai lieu va nghiem thu mau.

BEGIN;

DO $history$
DECLARE
    r record;
    v_admin integer;
    v_students integer[];
    v_supervisor integer;
    v_reviewer integer;
    v_panel integer[];
    v_group_id integer;
    v_topic_id integer;
    v_outline_id integer;
    v_outline_revision_id integer;
    v_report_id integer;
    v_council_id integer;
    v_schedule_id integer;
    v_score_id integer;
    v_round_index integer := 0;
    v_topic_index integer := 0;
    v_group_no integer;
    v_panel_index integer;
    v_year integer;
    v_term text;
    v_code text;
    v_title text;
    v_status text;
    v_grade text;
    v_base_score numeric(5,2);
    v_advisor_score numeric(5,2);
    v_reviewer_score numeric(5,2);
    v_total_score numeric(5,2);
    v_start timestamptz;
    v_defense_at timestamptz;
    v_criterion record;
    v_topic_titles text[] := ARRAY[
        'Nền tảng quản lý và chia sẻ dữ liệu nghiên cứu khoa học',
        'Ứng dụng phân tích dữ liệu hỗ trợ quyết định trong giáo dục',
        'Hệ thống theo dõi tiến độ học tập cá nhân hóa',
        'Giải pháp nhận diện và phân loại cây trồng bằng thị giác máy tính',
        'Ứng dụng IoT giám sát chất lượng không khí trong khuôn viên',
        'Cổng thông tin tra cứu tài liệu học thuật tiếng Việt',
        'Hệ thống hỗ trợ quản lý lịch và tài nguyên phòng thực hành',
        'Nền tảng phân tích phản hồi người học bằng xử lý ngôn ngữ tự nhiên',
        'Ứng dụng hỗ trợ lập kế hoạch và theo dõi nghiên cứu sinh viên',
        'Giải pháp phát hiện bất thường trong dữ liệu cảm biến',
        'Hệ thống gợi ý học liệu theo mục tiêu và năng lực người học',
        'Công cụ trực quan hóa kết quả nghiên cứu cho nhóm dự án',
        'Ứng dụng nhận dạng biểu mẫu và trích xuất thông tin tiếng Việt',
        'Nền tảng quản lý mượn trả thiết bị phục vụ nghiên cứu',
        'Hệ thống cảnh báo sớm nguy cơ chậm tiến độ đề tài',
        'Giải pháp lưu trữ và tìm kiếm hồ sơ nghiên cứu theo ngữ nghĩa',
        'Ứng dụng phân tích mức độ sử dụng tài nguyên học tập số',
        'Công cụ kiểm thử và đánh giá chất lượng API cho dự án sinh viên',
        'Hệ thống hỗ trợ tổng hợp số liệu khảo sát nghiên cứu',
        'Nền tảng theo dõi và đánh giá hoạt động nhóm nghiên cứu',
        'Ứng dụng phân loại phản hồi dịch vụ bằng học máy',
        'Giải pháp giám sát môi trường phòng thí nghiệm bằng IoT',
        'Cổng quản lý quy trình phê duyệt đề xuất nghiên cứu',
        'Hệ thống hỗ trợ xây dựng kế hoạch thực nghiệm có thể tái lập',
        'Ứng dụng tìm kiếm chuyên gia theo lĩnh vực nghiên cứu',
        'Nền tảng quản lý sản phẩm đầu ra và minh chứng nghiên cứu',
        'Công cụ hỗ trợ lập báo cáo tiến độ đề tài tự động'
    ];
BEGIN
    IF (SELECT COUNT(*) FROM nguoidung WHERE vairohethong = 'Admin' AND maso = 'AD001') <> 1
       OR (SELECT COUNT(*) FROM nguoidung WHERE vairohethong = 'GiangVien' AND maso LIKE 'GV___') <> 5
       OR (SELECT COUNT(*) FROM nguoidung WHERE vairohethong = 'SinhVien' AND maso LIKE 'SV___') <> 15 THEN
        RAISE EXCEPTION 'Missing demo accounts. Run 01_seed_accounts_rounds.sql first.';
    END IF;

    IF (SELECT COUNT(*) FROM dotdangky) <> 10
       OR (SELECT COUNT(*) FROM dotdangky WHERE trangthai = 'KetThuc') <> 9
       OR (SELECT COUNT(*) FROM dotdangky WHERE trangthai = 'Nhap' AND dakhoacauhinh = false) <> 1 THEN
        RAISE EXCEPTION 'Expected 9 ended rounds and 1 unlocked draft round.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM dotdangky d
        WHERE d.trangthai = 'Nhap'
          AND (
              EXISTS (SELECT 1 FROM cauhinhdot c WHERE c.madot = d.madot)
              OR EXISTS (SELECT 1 FROM tieuchirubric tc WHERE tc.madot = d.madot)
              OR EXISTS (SELECT 1 FROM mocthoigian m WHERE m.madot = d.madot)
              OR EXISTS (SELECT 1 FROM nhomsinhvien g WHERE g.madot = d.madot)
              OR EXISTS (SELECT 1 FROM detai t WHERE t.madot = d.madot)
              OR EXISTS (SELECT 1 FROM hoidong h WHERE h.madot = d.madot)
          )
    ) THEN
        RAISE EXCEPTION 'The draft round must have no configuration, rubric, milestones, groups, topics, or councils.';
    END IF;

    SELECT manguoidung INTO v_admin
    FROM nguoidung
    WHERE maso = 'AD001';

    CREATE TEMP TABLE demo_roster ON COMMIT DROP AS
    SELECT
        d.madot,
        u.manguoidung,
        ROW_NUMBER() OVER (PARTITION BY d.madot ORDER BY random())::integer AS student_no
    FROM dotdangky d
    CROSS JOIN nguoidung u
    WHERE d.trangthai = 'KetThuc'
      AND u.vairohethong = 'SinhVien'
      AND u.maso ~ '^SV[0-9]{3}$';

    IF (SELECT COUNT(*) FROM demo_roster) <> 135 THEN
        RAISE EXCEPTION 'Expected 15 randomly assigned students in each of 9 ended rounds.';
    END IF;

    FOR r IN
        SELECT madot, ngaybatdau, ngayketthuc
        FROM dotdangky
        WHERE trangthai = 'KetThuc'
        ORDER BY ngaybatdau, madot
    LOOP
        v_round_index := v_round_index + 1;
        v_start := r.ngaybatdau;
        v_year := EXTRACT(YEAR FROM (r.ngaybatdau AT TIME ZONE 'Asia/Ho_Chi_Minh'))::integer;
        v_term := CASE
            WHEN EXTRACT(MONTH FROM (r.ngaybatdau AT TIME ZONE 'Asia/Ho_Chi_Minh')) < 7 THEN 'H1'
            ELSE 'H2'
        END;

        FOR v_group_no IN 1..3 LOOP
            v_topic_index := v_topic_index + 1;
            v_code := format('HIS-%s-%s-%s', v_year, v_term, v_group_no);
            v_title := format('[%s] %s', v_code, v_topic_titles[v_topic_index]);
            v_status := CASE WHEN v_group_no = 3 THEN 'LuuTru' ELSE 'HoanTat' END;
            v_base_score := CASE v_group_no
                WHEN 1 THEN 7.80
                WHEN 2 THEN 8.60
                ELSE 9.00
            END;
            v_grade := CASE v_group_no
                WHEN 1 THEN 'Khá'
                ELSE 'Giỏi'
            END;
            v_advisor_score := v_base_score - 0.20;
            v_reviewer_score := v_base_score + 0.20;
            v_total_score := ROUND(
                v_advisor_score * 0.30
                + v_reviewer_score * 0.30
                + v_base_score * 0.40,
                2
            );

            SELECT ARRAY_AGG(manguoidung ORDER BY student_no)
            INTO v_students
            FROM demo_roster
            WHERE madot = r.madot
              AND student_no BETWEEN ((v_group_no - 1) * 5 + 1) AND (v_group_no * 5);

            IF COALESCE(array_length(v_students, 1), 0) <> 5 THEN
                RAISE EXCEPTION 'Could not build a 5-student group for %.', v_code;
            END IF;

            SELECT manguoidung INTO v_supervisor
            FROM nguoidung
            WHERE maso = 'GV' || LPAD((((v_round_index + v_group_no - 2) % 5) + 1)::text, 3, '0');

            SELECT manguoidung INTO v_reviewer
            FROM nguoidung
            WHERE maso = 'GV' || LPAD((((v_round_index + v_group_no - 1) % 5) + 1)::text, 3, '0');

            SELECT ARRAY_AGG(manguoidung ORDER BY maso)
            INTO v_panel
            FROM nguoidung
            WHERE vairohethong = 'GiangVien'
              AND manguoidung NOT IN (v_supervisor, v_reviewer);

            IF COALESCE(array_length(v_panel, 1), 0) <> 3 THEN
                RAISE EXCEPTION 'Could not build a 3-person defense committee for %.', v_code;
            END IF;

            INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao)
            VALUES (r.madot, v_students[1], false, v_start + interval '5 days')
            RETURNING manhom INTO v_group_id;

            INSERT INTO thanhviennhom (
                manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi
            )
            SELECT
                v_group_id,
                r.madot,
                student_id,
                'DaVao',
                v_start + interval '5 days',
                v_start + interval '5 days',
                v_students[1]
            FROM UNNEST(v_students) AS students(student_id);

            INSERT INTO detai (
                madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
                khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, ngaycndtxacnhan,
                ngaygvhdxacnhanthuchien, diemtong, xeploai, ngaycongbo,
                daluutru, ngayluutru, ngaytao, ngaycapnhat
            )
            VALUES (
                r.madot,
                v_title,
                'Đề tài demo lịch sử cho ' || v_code || ', dữ liệu sinh tự động phục vụ kiểm thử giao diện và quy trình.',
                'Hoàn thành sản phẩm mẫu, đánh giá kết quả và lưu lại minh chứng nghiên cứu.',
                'SV_DeXuat',
                v_students[1],
                v_status,
                true,
                true,
                v_start + interval '20 days',
                v_start + interval '75 days',
                v_start + interval '80 days',
                v_total_score,
                v_grade,
                v_start + interval '158 days',
                v_status = 'LuuTru',
                CASE WHEN v_status = 'LuuTru' THEN v_start + interval '175 days' END,
                v_start + interval '5 days',
                v_start + interval '175 days'
            )
            RETURNING madetai INTO v_topic_id;

            UPDATE nhomsinhvien
            SET madetai = v_topic_id
            WHERE manhom = v_group_id;

            INSERT INTO phienbandetai (
                madetai, sophienban, tendetai, mota, muctieu, manguoisua, lydosua, ngaysua
            )
            VALUES (
                v_topic_id, 1, v_title, 'Phiên bản đề xuất ban đầu.',
                'Hoàn thiện đề tài theo đề cương được duyệt.',
                v_students[1], 'Tạo dữ liệu demo lịch sử.', v_start + interval '10 days'
            );

            INSERT INTO vaitrogiangvien (
                madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong
            )
            VALUES
                (v_topic_id, v_supervisor, 'GVHD', 'HuongDan', v_admin, v_start + interval '15 days'),
                (v_topic_id, v_reviewer, 'GVPB', 'PhanBienDeCuong', v_admin, v_start + interval '55 days');

            INSERT INTO tailieu (
                madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban,
                trangthai, quahan, snapshot, ghichu, ngaynop
            )
            VALUES (
                v_topic_id,
                v_students[1],
                'DeCuong',
                'LienKet',
                'https://example.edu.vn/demo/' || LOWER(v_code) || '/de-cuong-v1',
                1,
                CASE WHEN v_group_no = 2 THEN 'DaNop' ELSE 'DaDuyet' END,
                false,
                jsonb_build_object(
                    'url', 'https://example.edu.vn/demo/' || LOWER(v_code) || '/de-cuong-v1',
                    'loai', 'DriveGit',
                    'nguoiNop', v_students[1]
                ),
                'Đề cương mẫu bản 1.',
                v_start + interval '50 days'
            )
            RETURNING matailieu INTO v_outline_id;

            INSERT INTO phanbientailieu (
                matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian
            )
            VALUES
                (v_outline_id, v_supervisor, 'GVHDKiemTra', 1, 'Dat',
                 'Mục tiêu và phạm vi phù hợp với kế hoạch nghiên cứu.', v_start + interval '55 days'),
                (v_outline_id, v_reviewer, 'GVPBPhanBien', 1,
                 CASE WHEN v_group_no = 2 THEN 'YeuCauSua' ELSE 'Dat' END,
                 CASE WHEN v_group_no = 2
                      THEN 'Bổ sung tiêu chí đánh giá và mô tả dữ liệu thực nghiệm.'
                      ELSE 'Phương pháp và kế hoạch thực nghiệm đạt yêu cầu.'
                 END,
                 v_start + interval '60 days');

            IF v_group_no = 2 THEN
                INSERT INTO tailieu (
                    madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban,
                    trangthai, quahan, snapshot, ghichu, ngaynop, matailieuthaythe
                )
                VALUES (
                    v_topic_id,
                    v_students[1],
                    'DeCuong',
                    'LienKet',
                    'https://example.edu.vn/demo/' || LOWER(v_code) || '/de-cuong-v2',
                    2,
                    'DaDuyet',
                    false,
                    jsonb_build_object(
                        'url', 'https://example.edu.vn/demo/' || LOWER(v_code) || '/de-cuong-v2',
                        'loai', 'DriveGit',
                        'nguoiNop', v_students[1]
                    ),
                    'Đề cương đã chỉnh sửa sau phản biện.',
                    v_start + interval '70 days',
                    v_outline_id
                )
                RETURNING matailieu INTO v_outline_revision_id;

                INSERT INTO phanbientailieu (
                    matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian
                )
                VALUES
                    (v_outline_revision_id, v_supervisor, 'GVHDKiemTra', 2, 'Dat',
                     'Đã cập nhật kế hoạch và tiêu chí đo lường.', v_start + interval '73 days'),
                    (v_outline_revision_id, v_reviewer, 'GVPBPhanBien', 2, 'Dat',
                     'Đề cương sau chỉnh sửa đạt yêu cầu.', v_start + interval '76 days'),
                    (v_outline_revision_id, v_admin, 'KhoaXacNhan', 2, 'Dat',
                     'Khoa xác nhận đề cương đã hoàn chỉnh.', v_start + interval '79 days');

                v_outline_id := v_outline_revision_id;
            ELSE
                INSERT INTO phanbientailieu (
                    matailieu, manguoiphanbien, buocduyet, sovong, ketqua, nhanxet, thoigian
                )
                VALUES (
                    v_outline_id, v_admin, 'KhoaXacNhan', 1, 'Dat',
                    'Khoa xác nhận đề cương đạt yêu cầu.', v_start + interval '68 days'
                );
            END IF;

            INSERT INTO tailieu (
                madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban,
                trangthai, quahan, snapshot, ghichu, ngaynop
            )
            VALUES (
                v_topic_id, v_students[1], 'BaoCaoCuoiKy', 'LienKet',
                'https://example.edu.vn/demo/' || LOWER(v_code) || '/bao-cao-cuoi-ky',
                1, 'DaDuyet', false,
                jsonb_build_object('url', 'https://example.edu.vn/demo/' || LOWER(v_code) || '/bao-cao-cuoi-ky'),
                'Báo cáo cuối kỳ mẫu đã được duyệt.', v_start + interval '135 days'
            )
            RETURNING matailieu INTO v_report_id;

            INSERT INTO tailieu (
                madetai, manguoinop, loaitailieu, kieunguon, duongdan, phienban,
                trangthai, quahan, snapshot, ghichu, ngaynop
            )
            VALUES
                (
                    v_topic_id, v_students[1], 'SourceCode', 'LienKet',
                    'https://example.edu.vn/demo/' || LOWER(v_code) || '/source-code',
                    1, 'DaDuyet', false,
                    jsonb_build_object('url', 'https://example.edu.vn/demo/' || LOWER(v_code) || '/source-code'),
                    'Mã nguồn mẫu.', v_start + interval '140 days'
                ),
                (
                    v_topic_id, v_students[1], 'BienBanBaoVe', 'LienKet',
                    'https://example.edu.vn/demo/' || LOWER(v_code) || '/bien-ban',
                    1, 'DaNop', false,
                    jsonb_build_object('url', 'https://example.edu.vn/demo/' || LOWER(v_code) || '/bien-ban'),
                    'Biên bản bảo vệ mẫu.', v_start + interval '153 days'
                );

            INSERT INTO hoidong (madot, tenhoidong, trangthai, manguoitao, ngaytao)
            VALUES (
                r.madot,
                'Hội đồng ' || v_code,
                'DaXepLich',
                v_admin,
                v_start + interval '145 days'
            )
            RETURNING mahoidong INTO v_council_id;

            FOR v_panel_index IN 1..3
            LOOP
                INSERT INTO thanhvienhoidong (mahoidong, magiangvien, loaivaitro)
                VALUES (
                    v_council_id,
                    v_panel[v_panel_index],
                    CASE v_panel_index
                        WHEN 1 THEN 'ChuTich'
                        WHEN 2 THEN 'ThuKy'
                        ELSE 'UyVien'
                    END
                );
            END LOOP;

            v_defense_at := v_start + (149 + v_group_no) * interval '1 day';

            INSERT INTO lichbaove (
                mahoidong, madetai, maphong, lanbaove, phongbaove,
                thoigianbatdau, thoigianketthuc, trangthai, phienban,
                ketluan, manguoichotdiem, ngaychotdiem
            )
            VALUES (
                v_council_id,
                v_topic_id,
                NULL,
                1,
                'Phòng demo ' || v_group_no,
                v_defense_at,
                v_defense_at + interval '1 hour',
                'DaBaoVe',
                1,
                'Dat',
                v_panel[1],
                v_defense_at + interval '1 hour'
            )
            RETURNING malich INTO v_schedule_id;

            INSERT INTO diemdanhgia (
                madetai, manguoicham, malich, loaidiem, diemso, diemliet,
                nhanxet, thoigiannhap, thoigianchot
            )
            VALUES
                (
                    v_topic_id, v_supervisor, NULL, 'DiemGVHD', v_advisor_score, false,
                    'Nhóm hoàn thành kế hoạch và phối hợp tốt.', v_defense_at, v_defense_at
                ),
                (
                    v_topic_id, v_reviewer, NULL, 'DiemGVPB', v_reviewer_score, false,
                    'Báo cáo có phương pháp và kết quả rõ ràng.', v_defense_at, v_defense_at
                );

            FOR v_panel_index IN 1..3
            LOOP
                INSERT INTO diemdanhgia (
                    madetai, manguoicham, malich, loaidiem, diemso, diemliet,
                    nhanxet, thoigiannhap, thoigianchot
                )
                VALUES (
                    v_topic_id,
                    v_panel[v_panel_index],
                    v_schedule_id,
                    'DiemHoiDong',
                    v_base_score,
                    false,
                    'Đánh giá theo rubric và kết quả bảo vệ.',
                    v_defense_at,
                    v_defense_at
                )
                RETURNING madiem INTO v_score_id;

                FOR v_criterion IN
                    SELECT matieuchi
                    FROM tieuchirubric
                    WHERE madot = r.madot
                    ORDER BY thutu
                LOOP
                    INSERT INTO chitietdiem (madiem, matieuchi, diem, nhanxet)
                    VALUES (
                        v_score_id,
                        v_criterion.matieuchi,
                        v_base_score,
                        'Điểm tiêu chí demo.'
                    );
                END LOOP;
            END LOOP;

            INSERT INTO tonghopdiem (
                madetai, lanbaove, diemgvhd, diemgvpb, diemhoidong, diemtong,
                xeploai, ketluanhd, ketquacuoi, trangthai, manguoicongbo,
                ngaytinh, ngaycongbo
            )
            VALUES (
                v_topic_id, 1, v_advisor_score, v_reviewer_score, v_base_score,
                v_total_score, v_grade, 'Dat', 'Dat', 'DaCongBo', v_admin,
                v_defense_at + interval '1 day', v_start + interval '158 days'
            );

            IF v_status = 'LuuTru' THEN
                INSERT INTO nghiemthu (
                    madetai, lannghiemthu, ketqua, manguoidanhgia, nhanxet, ngaydanhgia, ngaychot
                )
                VALUES (
                    v_topic_id, 1, 'Dat', v_admin,
                    'Hồ sơ demo đầy đủ, kết quả nghiên cứu được nghiệm thu.',
                    v_start + interval '170 days',
                    v_start + interval '171 days'
                );
            END IF;
        END LOOP;
    END LOOP;

    IF v_round_index <> 9 OR v_topic_index <> 27 THEN
        RAISE EXCEPTION 'Seed produced unexpected counts: rounds %, topics %.', v_round_index, v_topic_index;
    END IF;
END $history$;

COMMIT;

SELECT
    d.tendot,
    d.trangthai,
    (SELECT COUNT(*) FROM mocthoigian m WHERE m.madot = d.madot) AS so_moc,
    EXISTS (SELECT 1 FROM cauhinhdot c WHERE c.madot = d.madot) AS co_cau_hinh,
    COUNT(DISTINCT g.manhom) AS so_nhom,
    COUNT(DISTINCT t.madetai) AS so_de_tai,
    COUNT(DISTINCT tl.matailieu) FILTER (WHERE tl.loaitailieu = 'DeCuong') AS so_de_cuong,
    COUNT(DISTINCT th.matonghop) AS so_ket_qua_cong_bo
FROM dotdangky d
LEFT JOIN nhomsinhvien g ON g.madot = d.madot
LEFT JOIN detai t ON t.madot = d.madot
LEFT JOIN tailieu tl ON tl.madetai = t.madetai
LEFT JOIN tonghopdiem th ON th.madetai = t.madetai
GROUP BY d.madot, d.tendot, d.trangthai, d.ngaybatdau
ORDER BY d.ngaybatdau;