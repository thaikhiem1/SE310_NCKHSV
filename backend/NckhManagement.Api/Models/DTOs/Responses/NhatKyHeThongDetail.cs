using System.Text.Json;

namespace NckhManagement.Api.Models.DTOs.Responses;

public record NhatKyHeThongDetail(
    long MaNhatKy,
    int? MaNguoiDung,
    int? MaDeTai,
    string HanhDong,
    string LoaiThucThe,
    long? MaThucThe,
    JsonElement? GiaTriCu,
    JsonElement? GiaTriMoi,
    string? LyDo,
    string? DiaChiIP,
    DateTimeOffset ThoiGian);
