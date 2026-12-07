namespace NckhManagement.Api.Services.Budget;

public sealed record RoundBudgetConfigDto(
    int MaDot,
    string TenDot,
    decimal HanMucToiDaMoiDeTai,
    decimal TyLeTamUngToiDa,
    bool BatBuocQuyetToanTruocNghiemThu,
    bool ChoPhepBoSungDuToan,
    string? GhiChu,
    DateTimeOffset? NgayCapNhat);

public sealed record UpsertRoundBudgetConfigRequest(
    decimal HanMucToiDaMoiDeTai,
    decimal TyLeTamUngToiDa,
    bool BatBuocQuyetToanTruocNghiemThu,
    bool ChoPhepBoSungDuToan,
    string? GhiChu);

public sealed record BudgetItemDto(
    int MaHangMuc,
    string LoaiChiPhi,
    string TenKhoanMuc,
    decimal SoTienDuKien,
    string? GhiChu);

public sealed record BudgetEstimateDto(
    int MaDuToan,
    int MaDeTai,
    int PhienBan,
    decimal TongDuToan,
    decimal? HanMucDuocCap,
    string TrangThai,
    string? LyDo,
    string TenNguoiTao,
    DateTimeOffset? NgayXacNhanGVHD,
    DateTimeOffset? NgayDuyetKhoa,
    DateTimeOffset NgayTao,
    IReadOnlyList<BudgetItemDto> HangMucs);

public sealed record BudgetExpenseDto(
    int MaKhoanChi,
    int MaDeTai,
    int MaDuToan,
    int? MaHangMuc,
    string? TenHangMuc,
    string LoaiGiaoDich,
    decimal SoTienDeNghi,
    decimal? SoTienDuyet,
    string NoiDung,
    int? MaTaiLieuChungTu,
    string? TenChungTu,
    string TrangThai,
    string? MaThamChieuGiaiNgan,
    string? LyDoTuChoi,
    string TenNguoiDeNghi,
    DateTimeOffset? NgayXacNhanGVHD,
    DateTimeOffset? NgayDuyetKhoa,
    DateTimeOffset? NgayGiaiNgan,
    DateTimeOffset NgayTao);

public sealed record TopicBudgetDetailDto(
    int MaDeTai,
    string TenDeTai,
    string TrangThaiDeTai,
    int MaDot,
    string TenDot,
    bool CoTheChinhSua,
    RoundBudgetConfigDto CauHinhDot,
    BudgetLedgerSummary SoCai,
    BudgetEstimateDto? DuToanHienTai,
    IReadOnlyList<BudgetEstimateDto> LichSuDuToan,
    IReadOnlyList<BudgetExpenseDto> KhoanChis,
    IReadOnlyList<string> LyDoChanQuyetToan);

public sealed record TopicBudgetListItemDto(
    int MaDeTai,
    string TenDeTai,
    string TrangThaiDeTai,
    string? TenGVHD,
    decimal? TongDuToan,
    decimal? HanMucDuocCap,
    decimal TongDaChiThucTe,
    decimal TongDangChoDuyet,
    decimal ConLaiKhaDung,
    decimal TamUngChuaQuyetToan,
    string? TrangThaiDuToan,
    int SoKhoanChoDuyet);

public sealed record SaveEstimateItemInput(
    string LoaiChiPhi,
    string TenKhoanMuc,
    decimal SoTienDuKien,
    string? GhiChu);

public sealed record SaveEstimateRequest(
    bool GuiDuyetNgay,
    string? LyDo,
    IReadOnlyList<SaveEstimateItemInput> HangMucs);

public sealed record BudgetDecisionRequest(
    bool ChapNhan,
    decimal? HanMucDuocCap,
    decimal? SoTienDuyet,
    string? LyDo);

public sealed record CreateExpenseRequest(
    int? MaHangMuc,
    string LoaiGiaoDich,
    decimal SoTienDeNghi,
    string NoiDung,
    string? LinkChungTu);

public sealed record DisburseExpenseRequest(
    string MaThamChieuGiaiNgan,
    string? GhiChu);
