namespace NckhManagement.Api.Models.DTOs.Responses;

public record NhatKyHeThongListItem(
    long MaNhatKy,
    int? MaNguoiDung,
    int? MaDeTai,
    string HanhDong,
    string LoaiThucThe,
    long? MaThucThe,
    DateTimeOffset ThoiGian);
