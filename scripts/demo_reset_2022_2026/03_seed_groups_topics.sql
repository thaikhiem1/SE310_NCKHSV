\set ON_ERROR_STOP on
\encoding UTF8

-- CHI CHAY SAU KHI da chot cau hinh dot moi nhat tren giao dien.
-- Thu tu: 00_clean_all -> 01_seed_accounts_rounds -> 02_seed_history -> cau hinh dot tren UI -> 03.
--
-- Script tu tim dot hien tai (dot duy nhat chua KetThuc, khong phu thuoc ten dot) va doc cau hinh
-- da luu: so thanh vien nhom toi thieu/toi da, gioi han de tai moi GVHD, moc "Dang ky de tai".
-- Seed 3 nhom + 3 de tai SV o 3 giai doan dang ky, va 15 de tai GV dang:
--   nhom 1: de tai cho GVHD duyet
--   nhom 2: GVHD da duyet, cho Khoa duyet
--   nhom 3: Khoa da duyet, cho nop de cuong (khoa nhom va GVHD; ten chua khoa)
-- Khong tao tai lieu, phan bien, hoi dong, lich bao ve hay diem.
--
-- Ma nghiep vu da doi chieu TopicService.cs va TrangThaiDeTai.cs.
-- GV dang de tai: GV_DeXuat / GVDang. Chua tao dong GVHD, chua giu han muc.
-- Neu da chay seed 03 cu: them -v lecturers_only=1 (chi bo sung GV).
-- SQL demo truc tiep, khong goi API kiem tra trung lap / audit / notification.
\if :{?lecturers_only}
\else
    \set lecturers_only 0
\endif

BEGIN;
-- Chay tren DB local/test, khong chay cung luong ghi cua ung dung.
LOCK TABLE detai, vaitrogiangvien, nhomsinhvien IN SHARE ROW EXCLUSIVE MODE;

\if :lecturers_only
    \echo Skipping original student-group seed.
\else
DO $groups$
DECLARE
    -- ===== THAM SO DEMO =====
    v_group_size_pref constant integer := 5;
    v_topic_status constant text[] := ARRAY['ChoGVHD', 'ChoKhoa', 'ChoNopDeCuong'];
    v_topic_titles constant text[] := ARRAY[
        'Hệ thống chấm điểm tự động bài tập lập trình cho sinh viên',
        'Ứng dụng dự đoán kết quả học tập bằng học máy',
        'Nền tảng đặt lịch và quản lý phòng họp nhóm nghiên cứu'
    ];
    v_topic_descriptions constant text[] := ARRAY[
        'Giảng viên cần phản hồi nhanh và nhất quán cho bài tập lập trình. Đề tài xây dựng quy trình nhận bài và thực thi bộ kiểm thử để hỗ trợ chấm điểm.',
        'Dữ liệu học vụ có thể hỗ trợ nhận diện sinh viên cần được hỗ trợ sớm. Đề tài nghiên cứu mô hình dự đoán kết quả học tập từ dữ liệu đã ẩn danh.',
        'Các nhóm nghiên cứu cần phối hợp thời gian và tài nguyên họp. Đề tài xây dựng quy trình đặt phòng, kiểm tra xung đột và thông báo lịch.'
    ];
    v_topic_goals constant text[] := ARRAY[
        'Xây dựng hệ thống nhận bài, chạy kiểm thử và chấm điểm tự động theo bộ test của giảng viên.',
        'Xây dựng mô hình dự đoán và cảnh báo sớm kết quả học tập dựa trên dữ liệu học vụ ẩn danh.',
        'Xây dựng ứng dụng đặt lịch, kiểm tra xung đột và nhắc lịch họp cho các nhóm nghiên cứu.'
    ];
    -- =========================================
    v_round record;
    v_config record;
    v_reg record;
    v_admin integer;
    v_students integer[];
    v_group_students integer[];
    v_lecturer integer;
    v_group_id integer;
    v_topic_id integer;
    v_group_size integer;
    v_group_count integer;
    v_group_no integer;
    v_year integer;
    v_term text;
    v_code text;
    v_title text;
    v_base timestamptz;
    v_created timestamptz;
    v_updated timestamptz;
    v_gvhd_confirmed boolean;
    v_khoa_approved boolean;
    v_check_def text;
    v_status text;
BEGIN
    -- 1. Tim dot hien tai
    IF (SELECT COUNT(*) FROM dotdangky WHERE daxoa = false AND trangthai <> 'KetThuc') <> 1 THEN
        RAISE EXCEPTION 'Expected exactly one current (non-ended) round.';
    END IF;

    SELECT madot, tendot, trangthai, dakhoacauhinh, ngaybatdau, ngayketthuc
    INTO v_round
    FROM dotdangky
    WHERE daxoa = false AND trangthai <> 'KetThuc';

    -- 2. Cau hinh dot phai da duoc luu
    SELECT sotvtoithieu, sotvtoida, sodetaitoidagvhd
    INTO v_config
    FROM cauhinhdot
    WHERE madot = v_round.madot;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Round "%" has no saved configuration. Configure and save it on the UI first.', v_round.tendot;
    END IF;

    SELECT thoigianbatdau, hanchot
    INTO v_reg
    FROM mocthoigian
    WHERE madot = v_round.madot AND loaimoc = 'DangKyDeTai';

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Round "%" has no DangKyDeTai milestone. Configure the schedule on the UI first.', v_round.tendot;
    END IF;

    IF v_round.trangthai <> 'DaKichHoat' OR NOT v_round.dakhoacauhinh THEN
        RAISE EXCEPTION 'Activate and lock the current round configuration in the UI first.';
    END IF;
    IF v_reg.thoigianbatdau IS NULL OR v_reg.hanchot IS NULL
       OR now() < v_reg.thoigianbatdau OR now() >= v_reg.hanchot THEN
        RAISE EXCEPTION 'Current time is outside the registration milestone. Check the UI schedule.';
    END IF;

    IF COALESCE(v_config.sodetaitoidagvhd, 0) < 1 THEN
        RAISE EXCEPTION 'Round configuration allows no topic per advisor (sodetaitoidagvhd < 1).';
    END IF;

    -- 3. Dot phai chua co nhom/de tai
    IF EXISTS (SELECT 1 FROM nhomsinhvien WHERE madot = v_round.madot)
       OR EXISTS (SELECT 1 FROM detai WHERE madot = v_round.madot) THEN
        RAISE EXCEPTION 'Round "%" already has groups or topics; this seed only runs on an empty round.', v_round.tendot;
    END IF;

    -- 4. Ma trang thai phai hop le neu detai co CHECK constraint tren trangthai
    SELECT string_agg(pg_get_constraintdef(c.oid), ' ')
    INTO v_check_def
    FROM pg_constraint c
    WHERE c.conrelid = 'public.detai'::regclass
      AND c.contype = 'c'
      AND pg_get_constraintdef(c.oid) ILIKE '%trangthai%';

    IF v_check_def IS NOT NULL THEN
        FOREACH v_status IN ARRAY v_topic_status LOOP
            IF position(quote_literal(v_status) IN v_check_def) = 0 THEN
                RAISE EXCEPTION 'Topic status % is not allowed by the CHECK constraint on detai: %', v_status, v_check_def;
            END IF;
        END LOOP;
    END IF;

    -- 5. Tai khoan demo
    SELECT manguoidung INTO v_admin
    FROM nguoidung
    WHERE maso = 'AD001';

    SELECT ARRAY_AGG(manguoidung ORDER BY maso)
    INTO v_students
    FROM nguoidung
    WHERE vairohethong = 'SinhVien'
      AND daxoa = false
      AND maso ~ '^SV[0-9]{3}$';

    IF v_admin IS NULL OR COALESCE(array_length(v_students, 1), 0) = 0 THEN
        RAISE EXCEPTION 'Missing demo accounts. Run 01_seed_accounts_rounds.sql first.';
    END IF;

    -- 6. Kich thuoc nhom theo cau hinh dot
    v_group_size := LEAST(v_config.sotvtoida, GREATEST(v_config.sotvtoithieu, v_group_size_pref));
    IF v_group_size < 1 THEN
        RAISE EXCEPTION 'Invalid group size % from round configuration.', v_group_size;
    END IF;

    v_group_count := LEAST(array_length(v_topic_titles, 1), array_length(v_students, 1) / v_group_size);
    IF v_group_count <> 3 THEN
        RAISE EXCEPTION 'Not enough students (%) for exactly 3 groups of % members.', array_length(v_students, 1), v_group_size;
    END IF;

    v_year := EXTRACT(YEAR FROM (v_round.ngaybatdau AT TIME ZONE 'Asia/Ho_Chi_Minh'))::integer;
    v_term := CASE
        WHEN EXTRACT(MONTH FROM (v_round.ngaybatdau AT TIME ZONE 'Asia/Ho_Chi_Minh')) < 7 THEN 'H1'
        ELSE 'H2'
    END;

    -- Moc thoi gian seed: sau gio mo dang ky, khong vuot qua hien tai
    v_base := LEAST(
        now(),
        COALESCE(v_reg.thoigianbatdau, v_round.ngaybatdau) + interval '1 hour'
    );

    FOR v_group_no IN 1..v_group_count LOOP
        v_group_students := v_students[((v_group_no - 1) * v_group_size + 1) : (v_group_no * v_group_size)];

        SELECT manguoidung INTO v_lecturer
        FROM nguoidung
        WHERE vairohethong = 'GiangVien'
          AND maso = 'GV' || LPAD(v_group_no::text, 3, '0')
          AND daxoa = false AND dakhoa = false;

        IF v_lecturer IS NULL THEN
            RAISE EXCEPTION 'Missing lecturer GV% for group %.', LPAD(v_group_no::text, 3, '0'), v_group_no;
        END IF;

        v_code := format('DK-%s-%s-%s', v_year, v_term, v_group_no);
        v_title := format('[%s] %s', v_code, v_topic_titles[v_group_no]);
        v_status := v_topic_status[v_group_no];
        v_gvhd_confirmed := v_group_no >= 2;
        v_khoa_approved := v_group_no >= 3;
        v_created := LEAST(now(), v_base + v_group_no * interval '1 hour');
        v_updated := LEAST(now(), v_created + interval '1 day');

        INSERT INTO nhomsinhvien (madot, matruongnhom, daxoa, ngaytao)
        VALUES (v_round.madot, v_group_students[1], false, v_created)
        RETURNING manhom INTO v_group_id;

        INSERT INTO thanhviennhom (
            manhom, madot, masinhvien, trangthai, ngaymoi, ngaythamgia, manguoimoi
        )
        SELECT
            v_group_id,
            v_round.madot,
            student_id,
            'DaVao',
            v_created,
            v_created,
            v_group_students[1]
        FROM UNNEST(v_group_students) AS students(student_id);

        INSERT INTO detai (
            madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
            khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, daluutru, ngaytao, ngaycapnhat
        )
        VALUES (
            v_round.madot,
            v_title,
            v_topic_descriptions[v_group_no],
            v_topic_goals[v_group_no],
            'SV_DeXuat',
            v_group_students[1],
            v_status,
            v_khoa_approved,
            false,
            CASE WHEN v_gvhd_confirmed THEN v_updated END,
            false,
            v_created,
            v_updated
        )
        RETURNING madetai INTO v_topic_id;

        UPDATE nhomsinhvien
        SET madetai = v_topic_id
        WHERE manhom = v_group_id;

        INSERT INTO phienbandetai (
            madetai, sophienban, tendetai, mota, muctieu, manguoisua, lydosua, ngaysua
        )
        VALUES (
            v_topic_id, 1, v_title, v_topic_descriptions[v_group_no],
            v_topic_goals[v_group_no],
            v_group_students[1], 'Tạo dữ liệu demo đợt hiện tại.', v_created
        );

        INSERT INTO vaitrogiangvien (
            madetai, magiangvien, loaivaitro, giaidoanphancong, manguoiphancong, ngayphancong
        )
        VALUES (
            v_topic_id, v_lecturer, 'GVHD', 'HuongDan', v_admin, v_created
        );
    END LOOP;

    RAISE NOTICE 'Seeded % groups of % students and % topics for round "%".',
        v_group_count, v_group_size, v_group_count, v_round.tendot;
END $groups$;


\endif

-- Cung transaction voi seed nhom: loi bat ky buoc nao se rollback toan bo.
CREATE TEMP TABLE seed03_gv_topics (
    maso text NOT NULL,
    tendetai text PRIMARY KEY,
    mota text NOT NULL,
    muctieu text NOT NULL
) ON COMMIT DROP;

INSERT INTO seed03_gv_topics (maso, tendetai, mota, muctieu) VALUES
        ('GV001', 'Công cụ sinh test case tự động từ đặc tả yêu cầu bằng mô hình ngôn ngữ lớn', 'Việc chuyển yêu cầu nghiệp vụ thành ca kiểm thử thường tốn thời gian và dễ bỏ sót trường hợp biên. Đề tài khai thác mô hình ngôn ngữ lớn để sinh ca kiểm thử có liên kết với từng yêu cầu đầu vào.', 'Xây dựng nguyên mẫu sinh test case; đo độ phủ yêu cầu, tỷ lệ ca kiểm thử hợp lệ và thời gian so với phương pháp thủ công.'),
        ('GV001', 'Hệ thống phát hiện mùi mã nguồn (code smell) và gợi ý tái cấu trúc cho dự án sinh viên', 'Các dự án sinh viên thường xuất hiện hàm quá dài, phụ thuộc chặt và mã lặp. Đề tài phân tích tĩnh mã nguồn để phát hiện vấn đề về khả năng bảo trì, không thực hiện chấm điểm bài tập.', 'Xây dựng bộ phân tích và xếp hạng code smell; gợi ý refactoring; đánh giá độ chính xác trên các dự án mẫu và khả năng giảm độ phức tạp.'),
        ('GV001', 'Nền tảng kiểm thử hồi quy giao diện web theo kịch bản người dùng', 'Thay đổi giao diện có thể làm hỏng thao tác nghiệp vụ dù API vẫn hoạt động. Đề tài ghi lại luồng tương tác trình duyệt, tái thực thi và phát hiện sai lệch chức năng hoặc hiển thị.', 'Xây dựng công cụ ghi và chạy kịch bản web; báo cáo lỗi hồi quy; đo tỷ lệ phát hiện lỗi và tỷ lệ cảnh báo sai trên các phiên bản giao diện.'),
        ('GV002', 'Hệ thống gợi ý đề tài nghiên cứu theo năng lực và sở thích của sinh viên', 'Sinh viên khó lựa chọn đề tài phù hợp với kỹ năng và thời gian thực hiện. Đề tài kết hợp hồ sơ kỹ năng, lĩnh vực quan tâm và yêu cầu của đề tài để xếp hạng lựa chọn nghiên cứu.', 'Xây dựng mô hình gợi ý đề tài có giải thích; đánh giá Precision@K và mức độ phù hợp qua bộ hồ sơ ẩn danh hoặc dữ liệu mô phỏng.'),
        ('GV002', 'Công cụ phát hiện trùng lặp ngữ nghĩa giữa các đề tài bằng embedding tiếng Việt', 'Hai đề tài có thể diễn đạt khác nhau nhưng cùng câu hỏi nghiên cứu. Đề tài biểu diễn tên, mô tả và mục tiêu bằng embedding để phân biệt trùng ý tưởng với chỉ trùng lĩnh vực.', 'Xây dựng bộ so sánh ngữ nghĩa và tập cặp đề tài gán nhãn; đối chiếu precision, recall và F1 với phương pháp so khớp từ khóa.'),
        ('GV002', 'Phân tích mạng đồng tác giả để gợi ý giảng viên phản biện và hội đồng phù hợp', 'Phân công phản biện cần cân bằng chuyên môn, tải công việc và nguy cơ xung đột lợi ích. Đề tài mô hình hóa quan hệ đồng tác giả và chủ đề nghiên cứu dưới dạng đồ thị.', 'Xây dựng thuật toán xếp hạng ứng viên có ràng buộc xung đột; đo độ phù hợp chuyên môn và mức cân bằng phân công trên dữ liệu công khai hoặc mô phỏng.'),
        ('GV003', 'Kiến trúc multi-tenant cho nền tảng quản lý đề tài dùng chung nhiều khoa', 'Nhiều khoa sử dụng chung nền tảng nhưng cần cách ly dữ liệu và cấu hình. Đề tài nghiên cứu shared schema, separate schema và database per tenant trong một nguyên mẫu quản lý đề tài.', 'Triển khai nguyên mẫu ít nhất một mô hình; so sánh cách ly dữ liệu, độ trễ và chi phí vận hành; kiểm thử truy cập chéo tenant.'),
        ('GV003', 'Giám sát ứng dụng web bằng observability (log, metric, trace)', 'Sự cố ứng dụng phân tán khó truy nguyên khi dữ liệu giám sát rời rạc. Đề tài tích hợp log có cấu trúc, metric và distributed tracing cho một ứng dụng .NET mẫu.', 'Xây dựng dashboard và cảnh báo; mô phỏng lỗi dịch vụ; đo thời gian phát hiện, định vị nguyên nhân và chi phí tài nguyên giám sát.'),
        ('GV003', 'Tự động hóa CI/CD và kiểm thử tải cho ứng dụng .NET trên container', 'Triển khai thủ công dễ tạo sai lệch môi trường và bỏ sót suy giảm hiệu năng. Đề tài xây dựng pipeline container hóa có kiểm thử tải và điều kiện chặn phát hành.', 'Tự động hóa build, test và triển khai; thiết lập ngưỡng latency, throughput, tỷ lệ lỗi; đánh giá thời gian pipeline và khả năng phát hiện hồi quy hiệu năng.'),
        ('GV004', 'Ứng dụng di động nhận thông báo và theo dõi tiến độ đề tài theo thời gian thực', 'Sinh viên có thể bỏ lỡ thông báo khi không mở cổng quản lý. Đề tài tập trung vào đồng bộ sự kiện, push notification, nhắc hạn và xử lý thông báo trùng trên thiết bị di động.', 'Xây dựng ứng dụng nhận sự kiện và hiển thị mốc tiến độ; đo độ trễ thông báo, tỷ lệ nhận thành công và khả năng đồng bộ lại sau mất mạng.'),
        ('GV004', 'Hệ thống điểm danh buổi báo cáo bằng mã QR động và xác thực vị trí', 'Điểm danh bằng QR tĩnh có thể bị chia sẻ lại. Đề tài nghiên cứu mã QR có thời hạn, xác thực phiên và kiểm tra vị trí với sự đồng ý của người dùng.', 'Xây dựng nguyên mẫu điểm danh; kiểm thử mã hết hạn, phát lại và sai vị trí; đánh giá tỷ lệ chấp nhận sai, từ chối sai và thời gian thao tác.'),
        ('GV004', 'Giải pháp IoT giám sát điện năng tiêu thụ phòng học và đề xuất tiết kiệm', 'Điện năng phòng học có thể bị lãng phí ngoài giờ sử dụng. Đề tài thu thập công suất và điện năng theo thời gian, đối chiếu lịch phòng để nhận diện thời điểm tiêu thụ không cần thiết.', 'Xây dựng nguyên mẫu thu thập và trực quan hóa điện năng; đánh giá sai số đo và đề xuất biện pháp tiết kiệm dựa trên dữ liệu thực nghiệm.'),
        ('GV005', 'Hệ thống phát hiện đạo văn mã nguồn cho bài tập và đồ án phần mềm', 'Sao chép mã nguồn có thể được che giấu bằng đổi tên biến hoặc sắp xếp lại câu lệnh. Đề tài so sánh token và cấu trúc cú pháp thay vì chỉ so khớp văn bản.', 'Xây dựng công cụ xếp hạng cặp mã nghi vấn; đánh giá precision, recall trên mẫu biến đổi mã có gán nhãn; hỗ trợ giảng viên xem minh chứng, không tự kết luận vi phạm.'),
        ('GV005', 'Chatbot hỗ trợ giải đáp quy chế và quy trình nghiên cứu khoa học cho sinh viên', 'Quy định nghiên cứu nằm trong nhiều văn bản và có thể thay đổi theo đợt. Đề tài xây dựng chatbot truy xuất tài liệu chính thức, dẫn nguồn và từ chối trả lời khi thiếu căn cứ.', 'Xây dựng nguyên mẫu RAG; đánh giá độ đúng câu trả lời, độ chính xác trích dẫn và khả năng từ chối câu hỏi ngoài phạm vi tài liệu.'),
        ('GV005', 'Đánh giá khả năng sử dụng và khả năng tiếp cận của cổng thông tin sinh viên', 'Các thao tác học vụ có thể gây khó khăn cho người dùng bàn phím, trình đọc màn hình hoặc thiết bị nhỏ. Đề tài kiểm tra giao diện bằng heuristic và tiêu chí WCAG áp dụng được.', 'Thực hiện audit khả năng sử dụng và tiếp cận; đề xuất và triển khai cải tiến mẫu; so sánh tỷ lệ hoàn thành tác vụ, thời gian và lỗi trước sau cải tiến.');

DO $lecturer_topics$
DECLARE
    v_round record;
    v_config record;
    v_reg record;
    v_row record;
    v_gv integer;
    v_topic integer;
    v_source constant text := 'GV_DeXuat';
    v_status constant text := 'GVDang';
    v_created timestamptz;
BEGIN
    SELECT madot, tendot, ngaybatdau, trangthai, dakhoacauhinh
    INTO STRICT v_round FROM dotdangky
    WHERE daxoa = false AND trangthai <> 'KetThuc';

    SELECT sodetaitoidagvhd INTO STRICT v_config
    FROM cauhinhdot WHERE madot = v_round.madot;
    SELECT thoigianbatdau, hanchot INTO STRICT v_reg
    FROM mocthoigian WHERE madot = v_round.madot AND loaimoc = 'DangKyDeTai';

    IF v_round.trangthai <> 'DaKichHoat' OR NOT v_round.dakhoacauhinh THEN
        RAISE EXCEPTION 'Activate the configured round in the UI before seeding lecturer topics.';
    END IF;
    IF v_reg.thoigianbatdau IS NULL OR v_reg.hanchot IS NULL
       OR now() < v_reg.thoigianbatdau OR now() >= v_reg.hanchot THEN
        RAISE EXCEPTION 'Current time is outside the registration milestone. Check the UI schedule.';
    END IF;
    v_created := now();

    IF (SELECT count(*) FROM seed03_gv_topics) <> 15 OR EXISTS (
        SELECT maso FROM seed03_gv_topics GROUP BY maso HAVING count(*) <> 3
    ) THEN
        RAISE EXCEPTION 'Expected exactly 15 lecturer topics, 3 per lecturer.';
    END IF;

    -- So sanh ten bo prefix [HIS-...] / [DK-...] va chuan hoa khoang trang, hoa thuong.
    -- Khong thay the thuat toan kiem tra trung lap ngu nghia cua backend.
    IF EXISTS (
        SELECT 1 FROM seed03_gv_topics s JOIN detai t ON
        lower(btrim(regexp_replace(regexp_replace(t.tendetai, '^\[[^]]+\][[:space:]]*', ''), '[[:space:]]+', ' ', 'g')))
        = lower(btrim(regexp_replace(s.tendetai, '[[:space:]]+', ' ', 'g')))
    ) THEN
        RAISE EXCEPTION 'At least one new lecturer topic already exists. No changes committed.';
    END IF;

    -- Kiem tra tai khoan nguoi dang. GV dang chua giu cho GVHD, khong tinh han muc.
    FOR v_row IN SELECT DISTINCT maso FROM seed03_gv_topics LOOP
        SELECT manguoidung INTO STRICT v_gv FROM nguoidung
        WHERE maso = v_row.maso AND vairohethong = 'GiangVien'
          AND daxoa = false AND dakhoa = false;
    END LOOP;

    FOR v_row IN SELECT * FROM seed03_gv_topics ORDER BY maso, tendetai LOOP
        SELECT manguoidung INTO STRICT v_gv FROM nguoidung WHERE maso = v_row.maso;
        INSERT INTO detai (
            madot, tendetai, mota, muctieu, nguondexuat, manguoitao, trangthai,
            khoanhomvagvhd, khoatendetai, ngaygvhdxacnhan, daluutru, ngaytao, ngaycapnhat
        ) VALUES (
            v_round.madot, v_row.tendetai, v_row.mota, v_row.muctieu,
            v_source, v_gv, v_status, false, false, NULL, false, v_created, v_created
        ) RETURNING madetai INTO v_topic;

        INSERT INTO phienbandetai (
            madetai, sophienban, tendetai, mota, muctieu, manguoisua, lydosua, ngaysua
        ) VALUES (
            v_topic, 1, v_row.tendetai, v_row.mota, v_row.muctieu,
            v_gv, 'Giảng viên đăng đề tài mẫu.', v_created
        );

        -- TopicService: chi tao dong GVHD khi nhom dang ky, khong tao tai day.
    END LOOP;

    -- Khong gan madetai vao nhomsinhvien, khong tao ho so/diem cho 15 de tai moi.
    IF (SELECT count(*) FROM detai t JOIN seed03_gv_topics s ON s.tendetai = t.tendetai
        JOIN nguoidung u ON u.manguoidung = t.manguoitao AND u.maso = s.maso
        WHERE t.madot = v_round.madot AND t.nguondexuat = v_source AND t.trangthai = v_status
        AND NOT EXISTS (SELECT 1 FROM nhomsinhvien g WHERE g.madetai = t.madetai)
        AND NOT EXISTS (SELECT 1 FROM vaitrogiangvien vg WHERE vg.madetai = t.madetai AND vg.loaivaitro = 'GVHD')
        AND EXISTS (SELECT 1 FROM phienbandetai p WHERE p.madetai = t.madetai AND p.sophienban = 1)) <> 15 THEN
        RAISE EXCEPTION 'Post-insert verification failed for lecturer topics.';
    END IF;
    RAISE NOTICE 'Seeded 15 unassigned lecturer topics in round "%".', v_round.tendot;
END $lecturer_topics$;

COMMIT;

SELECT
    d.tendot,
    g.manhom,
    lead_user.maso AS truong_nhom,
    (SELECT COUNT(*) FROM thanhviennhom tv WHERE tv.manhom = g.manhom) AS so_thanh_vien,
    t.tendetai,
    t.trangthai,
    t.khoanhomvagvhd,
    advisor.maso AS gvhd
FROM nhomsinhvien g
JOIN dotdangky d ON d.madot = g.madot
JOIN nguoidung lead_user ON lead_user.manguoidung = g.matruongnhom
LEFT JOIN detai t ON t.madetai = g.madetai
LEFT JOIN vaitrogiangvien v ON v.madetai = t.madetai AND v.loaivaitro = 'GVHD'
LEFT JOIN nguoidung advisor ON advisor.manguoidung = v.magiangvien
WHERE d.daxoa = false AND d.trangthai <> 'KetThuc'
ORDER BY g.manhom;

-- Kiem tra tat ca de tai dot hien tai, ke ca de tai chua co nhom.
SELECT creator.maso AS nguoi_dang, advisor.maso AS gvhd_da_phan_cong,
       t.madetai, t.tendetai, t.nguondexuat, t.trangthai,
       (SELECT count(*) FROM nhomsinhvien g WHERE g.madetai = t.madetai AND g.daxoa = false) AS so_nhom,
       length(t.mota) AS do_dai_mo_ta, length(t.muctieu) AS do_dai_muc_tieu
FROM detai t
JOIN dotdangky d ON d.madot = t.madot
JOIN nguoidung creator ON creator.manguoidung = t.manguoitao
LEFT JOIN vaitrogiangvien vg ON vg.madetai = t.madetai AND vg.loaivaitro = 'GVHD' AND vg.ngayketthuc IS NULL
LEFT JOIN nguoidung advisor ON advisor.manguoidung = vg.magiangvien
WHERE d.daxoa = false AND d.trangthai <> 'KetThuc'
ORDER BY creator.maso, t.madetai;

-- Tong hop danh muc va cho GVHD da giu (3 GV dau co 1 cho, 2 GV sau co 0 cho).
SELECT u.maso, u.hoten,
       (SELECT count(*) FROM detai t WHERE t.madot = d.madot
         AND t.manguoitao = u.manguoidung AND t.nguondexuat = 'GV_DeXuat'
         AND t.trangthai = 'GVDang' AND NOT t.dahuy) AS so_de_tai_gv_dang,
       (SELECT count(DISTINCT t.madetai) FROM detai t
         JOIN vaitrogiangvien v ON v.madetai = t.madetai
         WHERE t.madot = d.madot AND NOT t.dahuy AND v.magiangvien = u.manguoidung
           AND v.loaivaitro = 'GVHD' AND v.ngayketthuc IS NULL) AS so_cho_gvhd_da_giu
FROM nguoidung u CROSS JOIN dotdangky d
WHERE u.vairohethong = 'GiangVien' AND u.maso IN ('GV001','GV002','GV003','GV004','GV005')
  AND NOT d.daxoa AND d.trangthai <> 'KetThuc'
ORDER BY u.maso;
