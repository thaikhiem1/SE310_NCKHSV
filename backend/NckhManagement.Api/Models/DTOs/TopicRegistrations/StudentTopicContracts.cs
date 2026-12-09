namespace NckhManagement.Api.Models.DTOs.TopicRegistrations;

public sealed record StudentLeaderGroup(
    int MaNhom,
    int MaDot,
    string TenDot,
    int? MaDeTai,
    string? TenDeTai,
    string? TrangThaiDeTai,
    int SoThanhVien,
    int? SoTVToiThieu,
    bool DuDieuKien,
    IReadOnlyList<string> LyDoChuaDuDieuKien);

public sealed record TopicSubmission(
    int MaNhom,
    int MaDeTai,
    string NguonDeXuat,
    string TenDeTai,
    string? MoTa,
    string? MucTieu,
    string TrangThai,
    TopicSupervisorSummary? GiangVienBaoTro,
    DateTimeOffset NgayCapNhat);

public sealed record TopicSupervisorSummary(int Ma, string HoTen);

public sealed record TopicVersion(
    int SoPhienBan,
    string TenDeTai,
    string? MoTa,
    string? MucTieu,
    string? LyDoSua,
    TopicVersionEditor NguoiSua,
    DateTimeOffset NgaySua);

public sealed record TopicVersionEditor(int Ma, string HoTen);

public sealed record TopicVersionComparison(
    TopicVersion From,
    TopicVersion To,
    IReadOnlyList<string> ChangedFields);

public sealed record RegisterGroupTopicRequest(int MaDeTai);

public sealed record CreateStudentTopicProposalRequest(
    string? TenDeTai,
    string? MoTa,
    string? MucTieu,
    int MaGiangVienBaoTro,
    string? GiaiTrinh = null);

public sealed record UpdateStudentTopicProposalRequest(
    string? TenDeTai,
    string? MoTa,
    string? MucTieu,
    string? LyDoSua,
    string? GiaiTrinh = null);
