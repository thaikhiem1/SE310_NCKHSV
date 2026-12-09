-- CHỈ CHẠY TRONG DATABASE LOCAL ĐỂ DEMO UC48, không chạy trên database dùng chung.
-- Các tài khoản này không có mật khẩu đăng nhập; dùng DevelopmentIdentity opt-in.
INSERT INTO nguoidung (maso, hoten, email, password_hash, vairohethong, dakhoa, daxoa, ngaytao)
VALUES
 ('DEMO_UC48_ADMIN', 'Admin thử nghiệm UC48', 'uc48-admin@example.invalid', 'DEVELOPMENT_ONLY_NO_LOGIN', 'Admin', false, false, now()),
 ('DEMO_UC48_SV', 'Lê Thịnh', 'uc48-sv@example.invalid', 'DEVELOPMENT_ONLY_NO_LOGIN', 'SinhVien', false, false, now()),
 ('DEMO_UC48_GV', 'Giảng viên thử nghiệm', 'uc48-gv@example.invalid', 'DEVELOPMENT_ONLY_NO_LOGIN', 'GiangVien', false, false, now())
ON CONFLICT (maso) DO NOTHING;

SELECT manguoidung, maso, hoten, vairohethong
FROM nguoidung WHERE maso IN ('DEMO_UC48_ADMIN', 'DEMO_UC48_SV', 'DEMO_UC48_GV') ORDER BY manguoidung;
