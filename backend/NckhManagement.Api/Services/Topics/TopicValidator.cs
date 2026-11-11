using NckhManagement.Api.Models.DTOs.Topics;

namespace NckhManagement.Api.Services.Topics;

/// <summary>Kiểm tra dữ liệu đề tài độc lập với EF; kiểm thử được không cần database.</summary>
public static class TopicValidator
{
    public const int MaxTitleLength = 300;

    public static Dictionary<string, string[]> Validate(string? tenDeTai, string? moTa, string? mucTieu)
    {
        var errors = new Dictionary<string, string[]>();
        var title = tenDeTai?.Trim();
        if (string.IsNullOrEmpty(title)) errors["tenDeTai"] = ["Tên đề tài là bắt buộc."];
        else if (title.Length > MaxTitleLength) errors["tenDeTai"] = [$"Tên đề tài tối đa {MaxTitleLength} ký tự."];
        if (string.IsNullOrWhiteSpace(moTa)) errors["moTa"] = ["Mô tả là bắt buộc."];
        if (string.IsNullOrWhiteSpace(mucTieu)) errors["mucTieu"] = ["Mục tiêu là bắt buộc."];
        return errors;
    }

    public static string? ValidateFilters(int page, int pageSize, string? trangThai = null, string? trangThaiDuyet = null)
    {
        if (page < 1 || pageSize < 1 || pageSize > 50) return "Trang phải ≥ 1; pageSize từ 1 đến 50.";
        if (trangThai is not null && trangThai is not (TrangThaiNhomLoc.ChuaCoNhom or TrangThaiNhomLoc.DaCoNhom))
            return "trangThai phải là ChuaCoNhom hoặc DaCoNhom.";
        if (trangThaiDuyet is not null && trangThaiDuyet is not ("ChoDuyet" or "DaDuyet" or "TuChoi"))
            return "trangThaiDuyet không hợp lệ.";
        return null;
    }
}
