namespace NckhManagement.Api.Models.DTOs.DefenseResults;

public sealed record RubricCriterionDto(
    int MaTieuChi,
    int ThuTu,
    string TenTieuChi,
    decimal TrongSo,
    decimal? NguongDiemLiet);

public sealed record RubricScoreItemInput(
    int MaTieuChi,
    decimal Diem,
    string? NhanXet);

public sealed record SubmitCouncilScoreRequest(
    List<RubricScoreItemInput> ChiTiet,
    string? NhanXet,
    bool XacNhanDiemLiet,
    string? LyDoDiemLiet);

public sealed record FinalizeCouncilScoreRequest(
    string KetLuan,
    string? NoiDungCanChinhSua,
    DateTimeOffset? HanChinhSua,
    bool XacNhanChenhLech,
    string? GhiChuChot);

public sealed record SaveDefenseMinutesRequest(
    string? NoiDungBienBan,
    string? NoiDungCanChinhSua,
    DateTimeOffset? HanChinhSua,
    string? LinkTaiLieu,
    string? Snapshot);

public sealed record SubmitPostDefenseEditRequest(
    string? GhiChu,
    string? LinkTaiLieu,
    string? Snapshot);

public sealed record ConfirmPostDefenseEditRequest(
    bool ChapNhan,
    string? NhanXet);

public sealed record PublishResultsRequest(
    List<int>? MaDeTais);

public sealed record RetakeDefenseRequest(
    string LyDo);

public sealed record CreateAppealRequest(
    int MaDeTai,
    int? MaDiem,
    int? MaTongHop,
    string LyDo,
    string? MinhChungLink);

public sealed record AssignAppealRequest(
    int MaNguoiDuocChuyen,
    string? GhiChu);

public sealed record RespondAppealRequest(
    string PhanHoi,
    decimal? DiemDeXuat);

public sealed record DecideAppealRequest(
    string KetQua,
    decimal? DiemMoi,
    string LyDo);

public sealed record CouncilScoreDetailDto(
    int MaTieuChi,
    int ThuTu,
    string TenTieuChi,
    decimal TrongSo,
    decimal? NguongDiemLiet,
    decimal Diem,
    string? NhanXet,
    bool VuotNguongLiet);

public sealed record MyCouncilScoreDto(
    int MaDiem,
    decimal DiemSo,
    bool DiemLiet,
    string? LyDoDiemLiet,
    string? NhanXet,
    DateTimeOffset ThoiGianNhap,
    DateTimeOffset? ThoiGianChot,
    List<CouncilScoreDetailDto> ChiTiet);

public sealed record CouncilMemberStatusDto(
    int MaGiangVien,
    string MaSo,
    string HoTen,
    string VaiTro,
    bool DaCham,
    DateTimeOffset? ThoiGianNhap,
    decimal? DiemSo,
    bool? DiemLiet,
    string? LyDoDiemLiet,
    string? NhanXet,
    List<CouncilScoreDetailDto>? ChiTiet);

public sealed record CouncilValidationDto(
    bool CoTheChot,
    bool ChuTichDaCham,
    bool ThuKyDaCham,
    int SoThanhVienDaCham,
    int SoThanhVienToiThieu,
    decimal? DiemThapNhat,
    decimal? DiemCaoNhat,
    decimal? DoLechDiem,
    decimal NguongChenhLechDiem,
    bool CanhBaoChenhLech,
    bool CoDiemLiet,
    List<string> ThanhVienChuaCham,
    List<string> LyDoChan);

public sealed record DefenseDocumentDto(
    int MaTaiLieu,
    string LoaiTaiLieu,
    string KieuNguon,
    int PhienBan,
    string TrangThai,
    string? GhiChu,
    string? Snapshot,
    string NguoiNop,
    DateTimeOffset NgayNop);

public sealed record DefenseSessionItemDto(
    int MaLich,
    int MaHoiDong,
    string TenHoiDong,
    int MaDot,
    string TenDot,
    int MaDeTai,
    string TenDeTai,
    string TrangThaiDeTai,
    int LanBaoVe,
    string PhongBaoVe,
    DateTimeOffset ThoiGianBatDau,
    DateTimeOffset ThoiGianKetThuc,
    string TrangThaiLich,
    string VaiTroCuaToi,
    bool DaDenGioCham,
    bool CoTheNhapDiem,
    bool DaChotDiem,
    DateTimeOffset? NgayChotDiem,
    string? KetLuan,
    string? NoiDungCanChinhSua,
    DateTimeOffset? HanChinhSua,
    DateTimeOffset? NgayXacNhanChinhSua,
    string? NguoiXacNhanChinhSua,
    bool ToiDaCham,
    decimal? DiemCuaToi,
    int SoThanhVienDaCham,
    int TongThanhVienHoiDong,
    int SoThanhVienToiThieu,
    bool CoDiemGVHD,
    bool CoDiemGVPB,
    List<string> ThanhVienNhom,
    string? TenGVHD);

public sealed record DefenseSessionDetailDto(
    DefenseSessionItemDto Phien,
    List<RubricCriterionDto> Rubric,
    MyCouncilScoreDto? DiemCuaToi,
    List<CouncilMemberStatusDto> ThanhVienHoiDong,
    CouncilValidationDto KiemTraChot,
    decimal? DiemGVHD,
    decimal? DiemGVPB,
    decimal? DiemHoiDongDuKien,
    decimal TrongSoGVHD,
    decimal TrongSoGVPB,
    decimal TrongSoHoiDong,
    decimal DiemDat,
    List<DefenseDocumentDto> BienBanBaoVe,
    List<DefenseDocumentDto> BanChinhSua);

public sealed record ScoreSummaryRowDto(
    int? MaTongHop,
    int MaDeTai,
    string TenDeTai,
    string TrangThaiDeTai,
    int MaDot,
    string TenDot,
    int LanBaoVe,
    int? MaLich,
    string? TenHoiDong,
    DateTimeOffset? NgayChotDiem,
    decimal? DiemGVHD,
    decimal? DiemGVPB,
    decimal? DiemHoiDong,
    decimal? DiemTong,
    string? XepLoai,
    string? KetLuanHD,
    string? KetQuaCuoi,
    string TrangThaiTongHop,
    DateTimeOffset? NgayTinh,
    DateTimeOffset? NgayCongBo,
    string? NguoiCongBo,
    List<string> NguonThieu,
    List<string> ThanhVienNhom,
    string? TenGVHD,
    bool CoTheCongBo,
    bool CoTheBaoVeLai,
    bool DangCoPhucKhao,
    int SoLanBaoVeLaiToiDa);

public sealed record RoundScoreboardDto(
    int MaDot,
    string TenDot,
    decimal TrongSoGVHD,
    decimal TrongSoGVPB,
    decimal TrongSoHoiDong,
    decimal DiemDat,
    int SoLanBaoVeLaiToiDa,
    DateTimeOffset? HanPhucKhao,
    List<ScoreSummaryRowDto> DanhSach);

public sealed record ScoreSourceItemDto(
    int MaDiem,
    string LoaiDiem,
    string TenNguoiCham,
    string? VaiTroHoiDong,
    decimal DiemSo,
    bool DiemLiet,
    string? LyDoDiemLiet,
    string? NhanXet,
    DateTimeOffset? ThoiGianChot,
    List<CouncilScoreDetailDto> ChiTiet);

public sealed record DefenseAttemptHistoryDto(
    int LanBaoVe,
    int? MaLich,
    string? TenHoiDong,
    string? PhongBaoVe,
    DateTimeOffset? ThoiGianBatDau,
    DateTimeOffset? NgayChotDiem,
    string? KetLuanHD,
    string? NoiDungCanChinhSua,
    DateTimeOffset? HanChinhSua,
    DateTimeOffset? NgayXacNhanChinhSua,
    int? MaTongHop,
    decimal? DiemGVHD,
    decimal? DiemGVPB,
    decimal? DiemHoiDong,
    decimal? DiemTong,
    string? XepLoai,
    string? KetQuaCuoi,
    string TrangThaiTongHop,
    DateTimeOffset? NgayCongBo);

public sealed record TopicResultDetailDto(
    int MaDeTai,
    string TenDeTai,
    string TrangThaiDeTai,
    int MaDot,
    string TenDot,
    bool DaCongBo,
    DateTimeOffset? NgayCongBo,
    decimal TrongSoGVHD,
    decimal TrongSoGVPB,
    decimal TrongSoHoiDong,
    decimal DiemDat,
    DateTimeOffset? HanPhucKhao,
    bool CoTheGuiPhucKhao,
    bool CanChinhSuaSauBaoVe,
    bool DaXacNhanChinhSua,
    DateTimeOffset? HanChinhSua,
    string? NoiDungCanChinhSua,
    int? MaLichHienTai,
    DefenseAttemptHistoryDto? KetQuaHienTai,
    List<DefenseAttemptHistoryDto> LichSuBaoVe,
    List<ScoreSourceItemDto> NguonDiem,
    List<DefenseDocumentDto> BienBanBaoVe,
    List<DefenseDocumentDto> BanChinhSua);

public sealed record PostDefenseEditItemDto(
    int MaLich,
    int MaDeTai,
    string TenDeTai,
    string TrangThaiDeTai,
    int LanBaoVe,
    string TenHoiDong,
    string? KetLuan,
    string? NoiDungCanChinhSua,
    DateTimeOffset? HanChinhSua,
    bool QuaHan,
    int? SoNgayConLai,
    DateTimeOffset? NgayXacNhanChinhSua,
    string? NguoiXacNhanChinhSua,
    bool CoTheNop,
    List<DefenseDocumentDto> BienBanBaoVe,
    List<DefenseDocumentDto> BanChinhSua);

public sealed record AppealReviewerOptionDto(
    int MaNguoiDung,
    string MaSo,
    string HoTen,
    string VaiTroLienQuan);

public sealed record AppealAuditItemDto(
    long MaNhatKy,
    string HanhDong,
    string? NguoiThucHien,
    string? GiaTriCu,
    string? GiaTriMoi,
    string? LyDo,
    DateTimeOffset ThoiGian);

public sealed record AppealItemDto(
    int MaPhucKhao,
    int MaDeTai,
    string TenDeTai,
    int MaDot,
    string TenDot,
    int? MaDiem,
    string? LoaiDiemPhucKhao,
    int? MaTongHop,
    int MaNguoiGui,
    string TenNguoiGui,
    string MaSoNguoiGui,
    string LyDo,
    string? MinhChung,
    bool MinhChungLaTep,
    string TrangThai,
    int? MaNguoiDuocChuyen,
    string? TenNguoiDuocChuyen,
    string? PhanHoi,
    string? KetQua,
    int? MaNguoiXuLy,
    string? TenNguoiXuLy,
    DateTimeOffset NgayGui,
    DateTimeOffset? NgayXuLy,
    decimal DiemCu,
    decimal? DiemMoi);

public sealed record AppealDetailDto(
    AppealItemDto PhucKhao,
    List<AppealReviewerOptionDto> GiangVienLienQuan,
    List<AppealAuditItemDto> LichSuXuLy,
    DefenseAttemptHistoryDto? BangDiemHienTai);
