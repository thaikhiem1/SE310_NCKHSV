-- SE310_NCKHSV / Tài khoản thử nghiệm cho 4 vai trò (Admin, Khoa, Giảng viên, Sinh viên).
-- CHỈ CHẠY TRÊN DATABASE LOCAL/TEST. Mật khẩu chung của mọi tài khoản: Pass@123
-- Mật khẩu được băm BCrypt bằng pgcrypto (tương thích BCrypt.Net của backend).
-- Chạy lại nhiều lần an toàn: tài khoản đã tồn tại theo mã số (maso) sẽ được giữ nguyên.
--
-- Cách chạy (PowerShell, tại thư mục gốc dự án):
--   docker cp "scripts/seed_nguoidung.sql" nckh-postgres:/tmp/seed_nguoidung.sql
--   $dbUser = (docker exec nckh-postgres printenv POSTGRES_USER).Trim()
--   $dbName = (docker exec nckh-postgres printenv POSTGRES_DB).Trim()
--   docker exec nckh-postgres psql -U $dbUser -d $dbName -v ON_ERROR_STOP=1 -c "SET client_encoding TO 'UTF8';" -f /tmp/seed_nguoidung.sql

CREATE EXTENSION IF NOT EXISTS pgcrypto;

BEGIN;

INSERT INTO nguoidung (maso, hoten, email, password_hash, vairohethong, khoa, dakhoa, daxoa, ngaytao)
SELECT v.maso, v.hoten, v.email, crypt('Pass@123', gen_salt('bf', 10)), v.vaitro, v.khoa, false, false, now()
FROM (VALUES
    -- Admin
    ('AD001', 'Quản trị hệ thống', 'ad001@example.edu.vn', 'Admin', NULL),
    -- Khoa
    ('KH001', 'Trần Thị Bình', 'kh001@example.edu.vn', 'Khoa', 'Khoa Công nghệ phần mềm'),
    -- Giảng viên (đủ số lượng để thử GVHD, GVPB và Hội đồng)
    ('GV001', 'Nguyễn Văn An', 'gv001@example.edu.vn', 'GiangVien', 'Khoa Công nghệ phần mềm'),
    ('GV002', 'Lê Thị Cẩm', 'gv002@example.edu.vn', 'GiangVien', 'Khoa Công nghệ phần mềm'),
    ('GV003', 'Phạm Quốc Dũng', 'gv003@example.edu.vn', 'GiangVien', 'Khoa Công nghệ phần mềm'),
    ('GV004', 'Hoàng Minh Em', 'gv004@example.edu.vn', 'GiangVien', 'Khoa Công nghệ phần mềm'),
    ('GV005', 'Vũ Thanh Giang', 'gv005@example.edu.vn', 'GiangVien', 'Khoa Công nghệ phần mềm'),
    ('GV006', 'Đặng Hữu Hải', 'gv006@example.edu.vn', 'GiangVien', 'Khoa Công nghệ phần mềm'),
    -- Sinh viên (đủ để lập nhiều nhóm)
    ('SV001', 'Lê Thịnh', 'sv001@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV002', 'Nguyễn Minh Anh', 'sv002@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV003', 'Trần Quốc Huy', 'sv003@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV004', 'Lê Thu Hà', 'sv004@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV005', 'Phạm Gia Bảo', 'sv005@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV006', 'Võ Ngọc Châu', 'sv006@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV007', 'Đỗ Hoàng Duy', 'sv007@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV008', 'Bùi Khánh Linh', 'sv008@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV009', 'Ngô Anh Khoa', 'sv009@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV010', 'Đinh Thảo My', 'sv010@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV011', 'Phan Tuấn Kiệt', 'sv011@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm'),
    ('SV012', 'Hồ Mai Phương', 'sv012@example.edu.vn', 'SinhVien', 'Khoa Công nghệ phần mềm')
) AS v(maso, hoten, email, vaitro, khoa)
ON CONFLICT DO NOTHING;

COMMIT;

-- Kiểm tra: danh sách tài khoản và mật khẩu Pass@123 có khớp hash hay không.
SELECT manguoidung, maso, hoten, vairohethong,
       (password_hash = crypt('Pass@123', password_hash)) AS mat_khau_pass123_hop_le
FROM nguoidung
WHERE maso ~ '^(AD|KH|GV|SV)[0-9]{3}$'
ORDER BY vairohethong, maso;
