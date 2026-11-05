using System.Text.Json;

namespace NckhManagement.Api.Models.DTOs.Registrations.Configuration;

// Configuration-specific contracts, separate from registration-management DTOs and EF entities.
// Null step properties allow incomplete draft persistence; activation requires all sections.
public sealed record RegistrationWizardRequest(
    List<RegistrationMilestone>? MocThoiGian,
    RegistrationRules? QuyTac,
    RegistrationScoring? ChamDiem,
    RegistrationModules? Module);

public sealed record RegistrationMilestone(
    string LoaiMoc, DateTimeOffset? ThoiGianBatDau,
    DateTimeOffset? HanChot, bool BatBuoc);

public sealed record RegistrationRules(
    int? SoTVToiThieu, int? SoTVToiDa, int? DieuKienTinChi,
    int? SoDeTaiToiDaGVHD, decimal? NguongTrungLapCanhBao,
    decimal? NguongTrungLapChan, int? SoLanNopLaiBaoCao,
    int? SoVongSuaDeCuong, int? SoTVHoiDongToiThieu,
    decimal? NguongChenhLechDiem, int? SoLanBaoVeLaiToiDa,
    int? SoLanGiaHanHoSo, int? SoDotCamDangKy);

public sealed record RegistrationScoring(
    decimal? TrongSoGVHD, decimal? TrongSoGVPB, decimal? TrongSoHoiDong,
    decimal? DiemDat, List<RegistrationRubric>? Rubric,
    List<RegistrationGradeBand>? ThangXepLoai);

public sealed record RegistrationRubric(int ThuTu, decimal? TrongSo, decimal? NguongDiemLiet);
public sealed record RegistrationGradeBand(string Ten, decimal Tu, decimal Den);

public sealed record RegistrationModules(bool? BatBaoCaoGiuaKy, List<string>? DanhMucHoSoBatBuoc);

public sealed record RegistrationValidationResult(bool HopLe, Dictionary<string, string[]> Loi);

public sealed record RegistrationWizardView(RegistrationWizardRequest? DuLieu, bool DaKhoaCauHinh, string TrangThai);
