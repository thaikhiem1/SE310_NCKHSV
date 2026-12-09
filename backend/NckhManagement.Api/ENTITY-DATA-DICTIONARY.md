# Entity, thuộc tính và quan hệ dữ liệu

Tài liệu này được tổng hợp từ các lớp trong `Models/Entities`, enum trong
`Models/Enums`, các lớp `IEntityTypeConfiguration` và `AppDbContext`.
Hiện `AppDbContext` đăng ký **35 entity/table**. Tài liệu hiện chưa liệt kê đầy
đủ tất cả entity. Tài liệu mô tả EF Core model hiện tại, không khẳng định
migration đã được tạo hoặc database đã được cập nhật.

## Quy ước đọc

- `?` nghĩa là thuộc tính nullable; nếu không có `?`, thuộc tính bắt buộc.
- Độ dài `VARCHAR`, `NUMERIC`, kiểu `JSONB`, giá trị mặc định và constraint
  được nêu riêng trong bảng tương ứng.
- Tên bảng và cột PostgreSQL được cấu hình ở dạng chữ thường, không dấu nháy
  (ví dụ `MaNguoiDung` → `manguoidung`). Riêng mật khẩu ánh xạ thành
  `password_hash`.
- `string` dùng cho dữ liệu `JSONB` (`ThangXepLoai`, `Snapshot`, v.v.) là cách
  entity hiện lưu giá trị JSON; ứng dụng cần bảo đảm nội dung là JSON hợp lệ.
- Enum được lưu dưới dạng chuỗi ở những thuộc tính có `.HasConversion<string>()`.

## Danh sách entity và thuộc tính

### Người dùng và đợt đăng ký

#### `NguoiDung` → `nguoidung`

`MaNguoiDung: int` (PK, identity by default), `MaSo: string` (30, unique),
`HoTen: string` (150), `Email: string` (254, unique),
`PasswordHash: string` (200, cột `password_hash`),
`VaiTroHeThong: VaiTroHeThong` (chuỗi tối đa 20),
`DaKhoa: bool`, `DaXoa: bool`, `NgayTao: DateTimeOffset`,
`NgayCapNhat: DateTimeOffset?`.

#### `DotDangKy` → `dotdangky`

`MaDot: int` (PK, identity always), `TenDot: string` (150),
`NgayBatDau: DateTimeOffset`, `NgayKetThuc: DateTimeOffset`,
`TrangThai: TrangThaiDotDangKy` (chuỗi tối đa 20),
`DaKhoaCauHinh: bool`, `MaNguoiTao: int`, `NgayTao: DateTimeOffset`,
`NgayKichHoat: DateTimeOffset?`, `ThuTuKichHoat: int?` (unique),
`DaXoa: bool`, `DuLieuWizardNhap: string?` (`JSONB`).

Navigation: người tạo; danh sách mốc thời gian, lịch rảnh giảng viên, rubric, đề tài, hội đồng,
nhóm, đợt cấm phát sinh và đợt bắt đầu; cấu hình đợt tùy chọn.

#### `CauHinhDot` → `cauhinhdot`

`MaCauHinh: int` (PK, identity always), `MaDot: int` (unique),
`SoTVToiThieu: int`, `SoTVToiDa: int`, `DieuKienTinChi: int`,
`SoDeTaiToiDaGVHD: int`, `NguongTrungLapCanhBao: decimal(5,2)`,
`NguongTrungLapChan: decimal(5,2)`, `SoLanNopLaiBaoCao: int`,
`SoVongSuaDeCuong: int`, `SoTVHoiDongToiThieu: int`,
`NguongChenhLechDiem: decimal(5,2)`, `SoLanBaoVeLaiToiDa: int`,
`SoLanGiaHanHoSo: int`, `SoDotCamDangKy: int`,
`BatBaoCaoGiuaKy: bool`, `ChoPhepBoQuaBuocKanban: bool`,
`TrongSoGVHD: decimal(5,2)`, `TrongSoGVPB: decimal(5,2)`,
`TrongSoHoiDong: decimal(5,2)`, `DiemDat: decimal(5,2)`,
`ThangXepLoai: string` (`JSONB`), `DanhMucHoSoBatBuoc: string` (`JSONB`),
`NgayTao: DateTimeOffset`.

Navigation: một-một với đợt đăng ký.

### Đề tài, nhóm và hội đồng

#### `DeTai` → `detai`

`MaDeTai: int` (PK, identity by default), `MaDot: int`,
`TenDeTai: string` (300), `MoTa: string?` (`TEXT`), `MucTieu: string?` (`TEXT`),
`NguonDeXuat: NguonDeXuat` (chuỗi tối đa 20), `MaNguoiTao: int`,
`TrangThai: string` (40; vòng đời đề tài, GV đăng mới là `GVDang`), `KhoaNhomVaGVHD: bool`, `KhoaTenDeTai: bool`,
`NgayCNDTXacNhan: DateTimeOffset?`, `NgayGVHDXacNhan: DateTimeOffset?`,
`DiemTong: decimal? (5,2)`, `XepLoai: string?` (20),
`NgayCongBo: DateTimeOffset?`, `DaLuuTru: bool`, `NgayLuuTru: DateTimeOffset?`,
`DaHuy: bool`, `NgayHuy: DateTimeOffset?` (ràng buộc `DaHuy = (NgayHuy IS NOT NULL)`),
`NgayTao: DateTimeOffset`, `NgayCapNhat: DateTimeOffset`.

Navigation: đợt đăng ký, người tạo; lịch bảo vệ, nhật ký, vai trò giảng viên,
phiên bản, tài liệu, giai đoạn và các lần nghiệm thu.

#### `NhomSinhVien` → `nhomsinhvien`

`MaNhom: int` (PK, identity by default), `MaDot: int`, `MaDeTai: int?`
(unique), `MaTruongNhom: int`, `DaXoa: bool`, `NgayTao: DateTimeOffset`.

Navigation: đợt, đề tài tùy chọn, trưởng nhóm và danh sách thành viên nhóm.

#### `ThanhVienNhom` → `thanhviennhom`

`MaThanhVien: int` (PK, identity by default), `MaNhom: int`, `MaDot: int`,
`MaSinhVien: int`, `TrangThai: TrangThaiThanhVienNhom` (chuỗi tối đa 20),
`NgayMoi: DateTimeOffset`, `NgayThamGia: DateTimeOffset?`,
`NgayRoi: DateTimeOffset?`, `MaNguoiMoi: int?`,
`MaNguoiDuyetRoi: int?`.

Navigation: nhóm; sinh viên; người mời và người duyệt rời (hai quan hệ tùy chọn).

#### `HoiDong` → `hoidong`

`MaHoiDong: int` (PK, identity by default), `MaDot: int`,
`TenHoiDong: string` (150), `TrangThai: string` (20, mặc định `Nhap`),
`MaNguoiTao: int`, `NgayTao: DateTimeOffset` (mặc định `now()`).

Navigation: đợt, người tạo, thành viên hội đồng và lịch bảo vệ.

#### `ThanhVienHoiDong` → `thanhvienhoidong`

`MaHoiDong: int`, `MaGiangVien: int`, `LoaiVaiTro: LoaiVaiTroHoiDong`
(chuỗi tối đa 15). Khóa chính ghép `(MaHoiDong, MaGiangVien)`.

Navigation: một hội đồng và một người dùng ở vai trò giảng viên.

#### `VaiTroGiangVien` → `vaitrogiangvien`

`MaVaiTro: int` (PK, identity by default), `MaDeTai: int`,
`MaGiangVien: int`, `LoaiVaiTro: LoaiVaiTroGiangVien` (chuỗi tối đa 10),
`GiaiDoanPhanCong: GiaiDoanPhanCong` (chuỗi tối đa 25),
`MaNguoiPhanCong: int`, `NgayPhanCong: DateTimeOffset` (mặc định `now()`),
`NgayKetThuc: DateTimeOffset?`, `LyDoThayDoi: string?` (`TEXT`).

Navigation: đề tài, giảng viên được phân công và người phân công.

### Lịch, rubric và quy trình đề tài

#### `MocThoiGian` → `mocthoigian`

`MaMoc: int` (PK, identity always), `MaDot: int`, `LoaiMoc: string` (40),
`TenMoc: string` (150), `HanChot: DateTimeOffset`, `BatBuoc: bool`,
`ThoiGianBatDau: DateTimeOffset?`.

Navigation: đợt đăng ký và danh sách thông báo gắn với mốc.

#### `LichRanhGiangVien` → `lichranhgiangvien`

`MaLichRanh: int` (PK, identity by default), `MaGiangVien: int`, `MaDot: int`,
`BatDau: DateTimeOffset`, `KetThuc: DateTimeOffset`, `GhiChu: string?` (250).

Constraint: `KetThuc` phải sau `BatDau`; index `(MaGiangVien, MaDot)`.
Navigation: giảng viên và đợt đăng ký.

#### `TieuChiRubric` → `tieuchirubric`

`MaTieuChi: int` (PK, identity always), `MaDot: int`,
`TenTieuChi: string` (150), `TrongSo: decimal(5,2)`,
`NguongDiemLiet: decimal(5,2)?`, `ThuTu: int`.

Navigation: đợt đăng ký.

#### `LichBaoVe` → `lichbaove`

`MaLich: int` (PK, identity by default), `MaHoiDong: int`, `MaDeTai: int`,
`LanBaoVe: int` (mặc định 1), `PhongBaoVe: string` (50),
`ThoiGianBatDau: DateTimeOffset`, `ThoiGianKetThuc: DateTimeOffset`,
`TrangThai: string` (20, mặc định `DuKien`),
`KetLuan: KetLuanBaoVe?` (chuỗi tối đa 20),
`NoiDungCanChinhSua: string?` (`TEXT`), `HanChinhSua: DateTimeOffset?`,
`MaNguoiXacNhanChinhSua: int?`, `NgayXacNhanChinhSua: DateTimeOffset?`,
`MaNguoiChotDiem: int?`, `NgayChotDiem: DateTimeOffset?`.

Navigation: hội đồng, đề tài, người xác nhận chỉnh sửa và người chốt điểm.

#### `DiemDanhGia` → `diemdanhgia`

`MaDiem: int` (PK, identity by default), `MaDeTai: int`, `MaNguoiCham: int`,
`MaLich: int?`, `LoaiDiem: string` (20), `DiemSo: decimal(5,2)`,
`DiemLiet: bool` (mặc định false), `LyDoDiemLiet: string?` (`TEXT`),
`NhanXet: string?` (`TEXT`), `ThoiGianNhap: DateTimeOffset` (mặc định `now()`),
`ThoiGianChot: DateTimeOffset?`.

Constraint: loại điểm thuộc `DiemGVHD`, `DiemGVPB`, `DiemHoiDong`; điểm từ 0–10;
điểm hội đồng phải gắn lịch bảo vệ, các loại điểm khác không gắn lịch; điểm liệt
phải có lý do. Partial unique indexes giới hạn một điểm GVHD/GVPB mỗi đề tài
và một điểm hội đồng mỗi người chấm/lịch bảo vệ.

Navigation: đề tài, người chấm và lịch bảo vệ tùy chọn.

#### `ChiTietDiem` → `chitietdiem`

`MaDiem: int`, `MaTieuChi: int`, `Diem: decimal(5,2)`,
`NhanXet: string?` (`TEXT`). Khóa chính ghép `(MaDiem, MaTieuChi)`.

Constraint: `Diem` nằm trong khoảng 0–10.

Navigation: điểm đánh giá và tiêu chí rubric.

#### `TongHopDiem` → `tonghopdiem`

`MaTongHop: int` (PK, identity by default), `MaDeTai: int`, `LanBaoVe: int`
(mặc định 1), `DiemGVHD: decimal(5,2)?`, `DiemGVPB: decimal(5,2)?`,
`DiemHoiDong: decimal(5,2)?`, `DiemTong: decimal(5,2)?`,
`XepLoai: string?` (20), `KetLuanHD: string?` (20),
`KetQuaCuoi: string?` (10), `TrangThai: string` (15, mặc định `Nhap`),
`MaNguoiCongBo: int?`, `NgayTinh: DateTimeOffset?`,
`NgayCongBo: DateTimeOffset?`.

Constraint: lần bảo vệ từ 1, mọi điểm đều từ 0–10, kết luận hội đồng thuộc
`Dat`/`DatCoChinhSua`/`KhongDat`, kết quả cuối thuộc `Dat`/`KhongDat`, trạng thái
thuộc `Nhap`/`DaTinh`/`DaCongBo`/`DaDieuChinh`. Cặp `(MaDeTai, LanBaoVe)` là unique.

Navigation: đề tài và người công bố điểm tùy chọn.

#### `HoSoLuuTru` → `hosoluutru`

`MaHoSo: int` (PK, identity by default), `MaDeTai: int`, `LanNop: int`
(mặc định 1), `TrangThai: string` (25, mặc định `ChoNop`), `HanNop: DateTimeOffset`,
`SoLanGiaHan: int` (mặc định 0), `HanNopMoi: DateTimeOffset?`,
`MaNguoiXacNhanGVHD: int?`, `NgayXacNhanGVHD: DateTimeOffset?`,
`MaNguoiKiemTraKhoa: int?`, `NgayKiemTraKhoa: DateTimeOffset?`,
`TomTatKetQua: string?` (`TEXT`), `GhiChu: string?` (`TEXT`),
`NgayTao: DateTimeOffset` (mặc định `now()`).

Cặp `(MaDeTai, LanNop)` là unique. Trạng thái thuộc `ChoNop`, `DaNop`,
`CanBoSung`, `DaXacNhanGVHD`, `DaKiemTra`, `QuaHan`, `HoanTat`.

#### `ChiTietHoSoLuuTru` → `chitiethosoluutru`

Khóa chính ghép `(MaHoSo, MaTaiLieu)`, `LoaiHoSo: string` (30),
`BatBuoc: bool` (mặc định true), `TrangThaiKiemTra: string` (20,
mặc định `ChoKiemTra`) và `GhiChu: string?` (`TEXT`).

Navigation: hồ sơ lưu trữ và tài liệu.

#### `SanPhamDauRa` → `sanphamdaura`

`MaSanPham: int` (PK, identity by default), `MaDeTai: int`,
`TenSanPham: string` (250), `LoaiSanPham: string` (30),
`MoTa: string?` (`TEXT`), `MaTaiLieu: int?`,
`NgayKhaiBao: DateTimeOffset` (mặc định `now()`).

Navigation: đề tài và tài liệu tùy chọn.

#### `ChungNhan` → `chungnhan`

`MaChungNhan: int` (PK, identity by default), `MaDeTai: int`,
`SoHieu: string` (50, unique), `MaNghiemThu: int`, `MaTaiLieu: int?`,
`NgayCap: DateTimeOffset` (mặc định `now()`), `MaNguoiCap: int`,
`TrangThai: string` (20, mặc định `DaCap`).

Trạng thái thuộc `DaCap`, `ThuHoi`, `CapLai`; partial unique
`MaDeTai` áp dụng cho trạng thái `DaCap` hoặc `CapLai`.

#### `PhucKhao` → `phuckhao`

`MaPhucKhao: int` (PK, identity by default), `MaDeTai: int`, `MaDiem: int?`,
`MaTongHop: int?`, `MaNguoiGui: int`, `LyDo: string` (`TEXT`),
`MinhChung: string?` (1000), `TrangThai: string` (20, mặc định `ChoXuLy`),
`MaNguoiDuocChuyen: int?`, `PhanHoi: string?` (`TEXT`),
`KetQua: string?` (20), `MaNguoiXuLy: int?`, `NgayGui: DateTimeOffset`
(mặc định `now()`), `NgayXuLy: DateTimeOffset?`, `DiemCu: decimal(5,2)`,
`DiemMoi: decimal(5,2)?`.

Ít nhất một trong `MaDiem` hoặc `MaTongHop` phải có giá trị. Khi `KetQua` là
`DieuChinh`, `DiemMoi` là bắt buộc. Kết quả thuộc `GiuNguyen` hoặc `DieuChinh`.
Navigation: đề tài, điểm đánh giá/điểm tổng hợp tùy chọn, người gửi, người được
chuyển và người xử lý.

#### `PhienBanDeTai` → `phienbandetai`

`MaPhienBan: int` (PK, identity by default), `MaDeTai: int`,
`SoPhienBan: int`, `TenDeTai: string` (300), `MoTa: string?` (`TEXT`),
`MucTieu: string?` (`TEXT`), `MaNguoiSua: int`, `LyDoSua: string?` (`TEXT`),
`NgaySua: DateTimeOffset` (mặc định `now()`),
`TyLeTrungLapCaoNhat: decimal(5,2)?`,
`GiaiTrinhTrungLap: string?` (`TEXT`), `LyDoGVChapNhan: string?` (`TEXT`),
`ChiTietTrungLap: string?` (`JSONB`).

Navigation: đề tài và người sửa.

#### `GiaiDoan` → `giaidoan`

`MaGiaiDoan: int` (PK, identity by default), `MaDeTai: int`,
`TenGiaiDoan: string` (150), `LoaiGiaiDoan: LoaiGiaiDoan`
(chuỗi tối đa 10, mặc định `Sprint`), `NgayBatDau: DateTimeOffset`,
`NgayKetThuc: DateTimeOffset`, `MaNguoiTao: int`,
`NgayTao: DateTimeOffset` (mặc định `now()`).

Navigation: đề tài, người tạo và danh sách công việc.

#### `CongViec` → `congviec`

`MaCongViec: int` (PK, identity by default), `MaGiaiDoan: int`,
`MaNguoiNhan: int?`, `TieuDe: string` (250), `MoTa: string?` (`TEXT`),
`TrangThai: TrangThaiCongViec` (chuỗi tối đa 20, mặc định `CanLam`),
`HanChot: DateTimeOffset?`, `DaXoa: bool` (mặc định false),
`MaNguoiTao: int`, `NgayTao: DateTimeOffset` (mặc định `now()`),
`NgayCapNhat: DateTimeOffset` (mặc định `now()`).

Navigation: giai đoạn, người nhận tùy chọn và người tạo.

### Tài liệu, đánh giá và trao đổi

#### `TaiLieu` → `tailieu`

`MaTaiLieu: int` (PK, identity by default), `MaDeTai: int`, `MaNguoiNop: int`,
`LoaiTaiLieu: string` (30), `KieuNguon: KieuNguonTaiLieu`
(chuỗi tối đa 10), `DuongDan: string` (1000), `PhienBan: int` (mặc định 1),
`TrangThai: string` (30), `QuaHan: bool` (mặc định false),
`Snapshot: string?` (`JSONB`), `GhiChu: string?` (`TEXT`),
`NgayNop: DateTimeOffset` (mặc định `now()`), `MaTaiLieuThayThe: int?`.

Navigation: đề tài, người nộp, tài liệu thay thế (tự tham chiếu) và các lượt
phản biện.

#### `PhanBienTaiLieu` → `phanbientailieu`

`MaPhanBien: int` (PK, identity by default), `MaTaiLieu: int`,
`MaNguoiPhanBien: int`, `BuocDuyet: BuocDuyetTaiLieu` (chuỗi tối đa 30),
`SoVong: int` (mặc định 1), `KetQua: KetQuaPhanBienTaiLieu`
(chuỗi tối đa 20), `NhanXet: string?` (`TEXT`),
`ThoiGian: DateTimeOffset` (mặc định `now()`).

Navigation: tài liệu và người phản biện.

#### `NghiemThu` → `nghiemthu`

`MaNghiemThu: int` (PK, identity by default), `MaDeTai: int`,
`LanNghiemThu: int` (mặc định 1), `KetQua: KetQuaNghiemThu` (chuỗi tối đa 20),
`MaNguoiDanhGia: int?`, `LyDoKhongDat: string?` (`TEXT`),
`NguyenNhanKhongDat: NguyenNhanKhongDat?` (chuỗi tối đa 30),
`NhanXet: string?` (`TEXT`), `MaBienBan: int?`,
`NgayDanhGia: DateTimeOffset` (mặc định `now()`), `NgayChot: DateTimeOffset?`.

Navigation: đề tài, người đánh giá tùy chọn và biên bản tài liệu tùy chọn.

#### `BinhLuan` → `binhluan`

`MaBinhLuan: int` (PK, identity by default), `MaDeTai: int`, `MaNguoiViet: int`,
`MaTaiLieu: int?`, `MaCongViec: int?`, `MaBinhLuanCha: int?`,
`NoiDung: string` (`TEXT`), `DaAn: bool` (mặc định false),
`MaNguoiAn: int?`, `LyDoAn: string?` (`TEXT`),
`NgayTao: DateTimeOffset` (mặc định `now()`).

Navigation: đề tài, người viết, tài liệu/công việc tùy chọn, bình luận cha/con
và người ẩn tùy chọn.

### Nhật ký và thông báo

#### `NhatKyHeThong` → `nhatkyhethong`

`MaNhatKy: long` (PK, identity by default), `MaNguoiDung: int?`,
`MaDeTai: int?`, `HanhDong: string` (50), `LoaiThucThe: string` (40),
`MaThucThe: long?`, `GiaTriCu: string?` (`JSONB`),
`GiaTriMoi: string?` (`JSONB`), `LyDo: string?` (`TEXT`),
`DiaChiIP: string?` (45), `ThoiGian: DateTimeOffset` (mặc định `now()`).

Navigation: người dùng và đề tài đều tùy chọn. `LoaiThucThe` + `MaThucThe`
là cặp tham chiếu linh hoạt, không có FK đến một bảng cụ thể.

#### `ThongBao` → `thongbao`

`MaThongBao: long` (PK, identity by default), `MaNguoiDung: int`,
`LoaiThongBao: string` (30), `KenhGui: KenhGuiThongBao` (chuỗi tối đa 20),
`TieuDe: string` (250), `NoiDung: string` (`TEXT`),
`LoaiDoiTuong: string?` (40), `MaDoiTuong: long?`, `MaMoc: int?`,
`SoNgayTruocHan: int?`, `NgayNhac: DateTimeOffset?`,
`TrangThaiGui: TrangThaiGuiThongBao` (chuỗi tối đa 20, mặc định `ChoGui`),
`DaDoc: bool` (mặc định false), `NgayGui: DateTimeOffset?`,
`NgayTao: DateTimeOffset` (mặc định `now()`).

Navigation: người nhận và mốc thời gian tùy chọn. Cặp loại đối tượng/mã đối
tượng không có FK đa hình.

#### `MauThongBao` → `mauthongbao`

`MaMau: int` (PK, identity by default), `LoaiThongBao: string` (30),
`KenhGui: KenhGuiThongBao` (chuỗi tối đa 20), `TieuDeMau: string` (250),
`NoiDungMau: string` (`TEXT`), `Bat: bool` (mặc định true),
`MaNguoiCapNhat: int?`,
`NgayCapNhat: DateTimeOffset` (mặc định `now()`).

Navigation: người cập nhật tùy chọn.

## Constraint, index và mặc định đáng chú ý

| Bảng | Constraint / index / mặc định |
|---|---|
| `nguoidung` | Unique `MaSo`, `Email`; vai trò thuộc `SinhVien`, `GiangVien`, `Khoa`, `Admin`; `DaKhoa` và `DaXoa` mặc định false; `NgayTao` mặc định `now()`. |
| `dotdangky` | Trạng thái thuộc `Nhap`, `DaKichHoat`, `KetThuc`; `ThuTuKichHoat` unique; `DaXoa` mặc định false; `NgayTao` mặc định `now()`. |
| `cauhinhdot` | `MaDot` unique; quan hệ một-một với đợt. |
| `detai` | Nguồn đề xuất chỉ `GV_DeXuat`/`SV_DeXuat`; `DiemTong` trong khoảng 0–10; nếu `DaLuuTru = true` thì `NgayLuuTru` phải có; trạng thái mặc định `ChoGVHDXacNhan`; các cờ khóa/lưu trữ mặc định false; hai ngày tạo/cập nhật mặc định `now()`. |
| `lichbaove` | `LanBaoVe >= 1`; kết luận thuộc `Dat`, `DatCoChinhSua`, `KhongDat`; unique `(MaDeTai, LanBaoVe)`; lần bảo vệ mặc định 1, trạng thái mặc định `DuKien`. |
| `thanhvienhoidong` | PK ghép `(MaHoiDong, MaGiangVien)`; vai trò thuộc `ChuTich`, `ThuKy`, `UyVien`. |
| `vaitrogiangvien` | Loại vai trò thuộc `GVHD`, `GVPB`; giai đoạn thuộc `HuongDan`, `PhanBienDeCuong`, `ChamBaoCao`; `GVHD` chỉ đi với `HuongDan`, `GVPB` chỉ đi với hai giai đoạn phản biện. |
| `phienbandetai` | `SoPhienBan >= 1`; unique `(MaDeTai, SoPhienBan)`; ngày sửa mặc định `now()`. |
| `nhomsinhvien` | Unique `(MaNhom, MaDot)` làm alternate key; `MaDeTai` unique nhưng nullable; `DaXoa` mặc định false; ngày tạo mặc định `now()`. |
| `thanhviennhom` | Trạng thái thuộc `ChoXacNhan`, `DaVao`, `DaRoi`, `TuChoi`; unique index có filter: `(MaSinhVien, MaDot)` khi `DaVao`; `(MaNhom, MaSinhVien)` khi `ChoXacNhan` hoặc `DaVao`; ngày mời mặc định `now()`. |
| `tailieu` | Kiểu nguồn thuộc `Tep`, `LienKet`; `PhienBan >= 1`; phiên bản mặc định 1, quá hạn mặc định false, ngày nộp mặc định `now()`. |
| `phanbientailieu` | Bước duyệt thuộc `GVHDKiemTra`, `GVPBPhanBien`, `KhoaXacNhan`; kết quả thuộc `Dat`, `YeuCauSua`, `KhongDat`, `Duyet`, `TuChoi`; `SoVong >= 1`; vòng mặc định 1, thời gian mặc định `now()`. |
| `giaidoan` | Loại thuộc `Sprint`, `Milestone`; ngày kết thúc phải sau ngày bắt đầu; loại mặc định `Sprint`, ngày tạo mặc định `now()`. |
| `congviec` | Trạng thái thuộc `CanLam`, `DangLam`, `ChoDuyet`, `HoanThanh`; trạng thái mặc định `CanLam`; `DaXoa` mặc định false; tạo/cập nhật mặc định `now()`. |
| `binhluan` | Tài liệu và công việc không thể đồng thời khác null; nếu `DaAn = true` thì cần người ẩn và lý do; `DaAn` mặc định false, ngày tạo mặc định `now()`. Hai trường mục tiêu cùng null vẫn được constraint hiện tại cho phép. |
| `nghiemthu` | Kết quả thuộc `Dat`, `KhongDat`; nguyên nhân không đạt thuộc bốn giá trị trong enum; lần nghiệm thu `>= 1`; unique `(MaDeTai, LanNghiemThu)`; nếu không đạt phải có lý do và nguyên nhân; lần mặc định 1, ngày đánh giá mặc định `now()`. |
| `camdangky` | Trạng thái thuộc `ChoHieuLuc`, `DangHieuLuc`, `HetHieuLuc`, `MienTru`; mã cấm dùng identity always. |
| `thongbao` | Kênh thuộc `TrongHeThong`, `Email`, `ZaloZNS`; trạng thái gửi thuộc `ChoGui`, `DaGui`, `Loi`; trạng thái mặc định `ChoGui`, `DaDoc` mặc định false, ngày tạo mặc định `now()`. |
| `mauthongbao` | Kênh thuộc `TrongHeThong`, `Email`, `ZaloZNS`; unique `(LoaiThongBao, KenhGui)` và unique `(MaMau, LoaiThongBao, KenhGui)`; bật mặc định true, ngày cập nhật mặc định `now()`. |
| `mocthoigian`, `tieuchirubric`, `hoidong`, `nhatkyhethong` | Không có check/index bổ sung được cấu hình ngoài PK/FK; cấu hình thời gian/precision xem thuộc tính ở trên. `HoiDong.NgayTao` mặc định `now()`. |

## Quan hệ giữa các bảng

`1 — N` nghĩa là một bản ghi phía trái có thể liên quan nhiều bản ghi phía phải.
`1 — 0..1` là quan hệ một-một với phía phụ thuộc có thể tồn tại hoặc không.

| Quan hệ | Diễn giải |
|---|---|
| `DotDangKy 1 — N MocThoiGian` | Mỗi mốc thuộc một đợt; xóa đợt cascade sang mốc. |
| `DotDangKy 1 — N TieuChiRubric` | Các tiêu chí rubric thuộc một đợt; xóa đợt cascade sang tiêu chí. |
| `DotDangKy 1 — 0..1 CauHinhDot` | Mỗi cấu hình thuộc đúng một đợt; `MaDot` unique và xóa đợt cascade cấu hình. |
| `DotDangKy 1 — N DeTai/HoiDong/NhomSinhVien` | Đợt là khóa ngoại bắt buộc ở các bảng con. |
| `NguoiDung 1 — N DotDangKy/DeTai/HoiDong` | Mỗi đợt, đề tài hoặc hội đồng có đúng một người tạo. |
| `NguoiDung 1 — N DeTai/HoiDong/GiaiDoan/CongViec` | Các quan hệ thể hiện người tạo; mỗi entity con lưu FK người tạo riêng. |
| `DeTai 1 — N VaiTroGiangVien/PhienBanDeTai/TaiLieu/GiaiDoan/LichBaoVe/NghiemThu` | Lưu phân công, lịch sử phiên bản, tài liệu và tiến trình của đề tài. |
| `NguoiDung N — N HoiDong` qua `ThanhVienHoiDong` | Bảng nối giữ thêm vai trò; cặp hội đồng/giảng viên là PK ghép. |
| `NhomSinhVien 1 — N ThanhVienNhom` | FK ghép `(MaNhom, MaDot)` bảo đảm thành viên trỏ tới đúng nhóm trong đúng đợt. |
| `NguoiDung 1 — N NhomSinhVien` | `MaTruongNhom` xác định trưởng nhóm. |
| `NhomSinhVien 0..1 — 0..1 DeTai` | `MaDeTai` nullable và unique: nhóm có thể chưa có đề tài; một đề tài không được gán cho nhiều nhóm. |
| `DotDangKy 1 — N CamDangKy` | Hai quan hệ riêng: đợt phát sinh lệnh cấm và đợt bắt đầu cấm; FK đợt bắt đầu nullable. |
| `NghiemThu 1 — N CamDangKy` | Mỗi bản ghi cấm trỏ đến một lần nghiệm thu; bản ghi nghiệm thu có thể liên quan nhiều bản ghi cấm. |
| `NguoiDung 1 — N` các vai trò nghiệp vụ | Người dùng có thể là thành viên hội đồng, giảng viên/người phân công, người sửa phiên bản, trưởng nhóm/thành viên/người mời/người duyệt rời, người nộp/phản biện tài liệu, người tạo giai đoạn/công việc, người nhận công việc, người viết/ẩn bình luận, người đánh giá nghiệm thu, người nhận thông báo, người cập nhật mẫu, người tạo nhật ký hoặc người miễn trừ lệnh cấm. |
| `HoiDong 1 — N LichBaoVe` và `DeTai 1 — N LichBaoVe` | Một lịch gắn một hội đồng và một đề tài. |
| `MocThoiGian 1 — N ThongBao` | Thông báo có thể gắn với một mốc tùy chọn. |
| `TaiLieu 1 — N PhanBienTaiLieu` | Một tài liệu có thể có nhiều lượt/đợt phản biện. |
| `TaiLieu 1 — N TaiLieu` (tự tham chiếu) | Tài liệu có thể tham chiếu tài liệu thay thế; FK nullable. |
| `GiaiDoan 1 — N CongViec` | Mỗi công việc thuộc một giai đoạn. Người nhận công việc là tùy chọn; người tạo bắt buộc. |
| `BinhLuan` tự tham chiếu | Bình luận có thể là trả lời của một bình luận cha; FK cha nullable. |
| `TaiLieu 1 — N NghiemThu` | Biên bản nghiệm thu là tài liệu tùy chọn được tham chiếu bởi một hoặc nhiều lần nghiệm thu. |
| `NhatKyHeThong` / `ThongBao` tới đối tượng | Nhật ký có FK tùy chọn tới người dùng/đề tài. `LoaiThucThe + MaThucThe` và `LoaiDoiTuong + MaDoiTuong` là tham chiếu đa hình, không có FK thật đến nhiều bảng. |

Các FK không khai báo cascade trong configuration đang dùng `DeleteBehavior.Restrict`;
ngoại lệ cascade được cấu hình rõ là từ `DotDangKy` tới `MocThoiGian`,
`TieuChiRubric` và `CauHinhDot`.

## Enum có trong model

`VaiTroHeThong`, `TrangThaiDotDangKy`, `NguonDeXuat`,
`LoaiVaiTroHoiDong`, `KetLuanBaoVe`, `LoaiVaiTroGiangVien`,
`GiaiDoanPhanCong`, `LoaiGiaiDoan`, `TrangThaiThanhVienNhom`,
`KieuNguonTaiLieu`, `BuocDuyetTaiLieu`, `KetQuaPhanBienTaiLieu`,
`TrangThaiCongViec`, `KetQuaNghiemThu`, `NguyenNhanKhongDat`,
`TrangThaiCamDangKy`, `KenhGuiThongBao`, `TrangThaiGuiThongBao`.

Việc dùng C# enum không tự giới hạn giá trị khi ghi trực tiếp qua database.
Những tập giá trị cần ràng buộc được bảo vệ thêm bằng `CHECK` constraint trong
configuration; các chuỗi như `HoiDong.TrangThai`, `DeTai.TrangThai`,
`TaiLieu.LoaiTaiLieu` và `TaiLieu.TrangThai` hiện chưa có check constraint.
