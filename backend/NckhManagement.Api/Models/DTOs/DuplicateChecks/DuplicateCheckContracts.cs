namespace NckhManagement.Api.Models.DTOs.DuplicateChecks;

/// <summary>
/// Các mức kết quả kiểm tra trùng lặp. Nguồn đề xuất bị chặn thì mức <see cref="Chan"/> không được lưu vào DB
/// (bị 422 trước khi ghi); chỉ khi cấu hình cho nguồn nào đó chỉ cảnh báo thì mức này mới có thể được lưu.
/// </summary>
public static class MucTrungLap
{
    public const string KhongTrung = "KhongTrung";
    public const string CanhBao = "CanhBao";
    public const string Chan = "Chan";
}

/// <summary>
/// Đầu vào kiểm tra trùng. <see cref="MaDeTai"/> chỉ có khi sửa hoặc gửi lại, để loại chính đề tài đó
/// (mọi phiên bản của nó) khỏi kho so khớp. <see cref="NguonDeXuat"/> là GV_DeXuat hoặc SV_DeXuat.
/// </summary>
public sealed record DuplicateCheckInput(
    int MaDot, string? TenDeTai, string? MoTa, string? MucTieu, int? MaDeTai = null, string? NguonDeXuat = null);

/// <summary>
/// Thân yêu cầu của API kiểm tra thử. Nguồn đề xuất không nhận từ client: backend suy ra từ vai trò người gọi
/// (SinhVien thì SV_DeXuat, GiangVien thì GV_DeXuat) để client không tự khai nguồn có chính sách nhẹ hơn.
/// </summary>
public sealed record CheckDuplicateRequest(
    int MaDot, string? TenDeTai, string? MoTa, string? MucTieu, int? MaDeTai = null);

/// <summary>Một đề tài trong kho so khớp (phiên bản mới nhất của đề tài đó).</summary>
public sealed record KhoCandidate(
    int MaDeTai, int MaDot, string TenDeTai, string? MoTa, string? MucTieu, bool DaLuuTru);

/// <summary>Một đề tài bị coi là trùng. Các tỷ lệ tính theo thang 0–100.</summary>
public sealed record DuplicateMatch(
    int MaDeTai, string TenDeTai, int MaDot, bool DaLuuTru,
    double TyLe, double TyLeTen, double? TyLeNoiDung);

/// <summary>Kết quả kiểm tra trùng trả cho người gọi.</summary>
public sealed record DuplicateCheckResult(
    string MucTrung,
    double TyLeCaoNhat,
    double NguongCanhBao,
    double NguongChan,
    bool ChoPhepDiTiep,
    bool CanGiaiTrinh,
    IReadOnlyList<DuplicateMatch> DeTaiTrung);

/// <summary>
/// Phong bì lưu trong phienbandetai.chitiettrunglap (jsonb). Ghi cả mức và hai ngưỡng tại thời điểm gửi,
/// vì Admin có thể sửa ngưỡng giữa đợt mà kết quả cũ vẫn phải giữ nguyên.
/// </summary>
public sealed record DuplicateEnvelope(
    string Muc,
    double NguongCanhBao,
    double NguongChan,
    int PhienBanThuatToan,
    IReadOnlyList<DuplicateMatch> DeTaiTrung);

/// <summary>Kết quả đã lưu của một phiên bản đề tài, trả cho API xem lại.</summary>
public sealed record StoredDuplicateResult(
    int MaPhienBan, int MaDeTai, int SoPhienBan,
    double? TyLeTrungLapCaoNhat, string? GiaiTrinhTrungLap, string? LyDoGVChapNhan,
    DuplicateEnvelope? ChiTiet);

/// <summary>Giá trị cần gán vào các cột kết quả của một dòng phienbandetai.</summary>
public sealed record VersionDuplicateColumns(
    decimal TyLeTrungLapCaoNhat, string ChiTietTrungLap, string? GiaiTrinhTrungLap);
