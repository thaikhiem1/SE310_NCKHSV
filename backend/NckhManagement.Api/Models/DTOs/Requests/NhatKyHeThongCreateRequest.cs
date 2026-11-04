using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.DTOs.Requests;

public class NhatKyHeThongCreateRequest
{
    [Required]
    [AllowedValues(
        HanhDongNhatKy.Login, HanhDongNhatKy.Logout, HanhDongNhatKy.View, HanhDongNhatKy.Add,
        HanhDongNhatKy.Update, HanhDongNhatKy.Cancel, HanhDongNhatKy.Lock, HanhDongNhatKy.Unlock,
        HanhDongNhatKy.AutoLock, HanhDongNhatKy.Delete, HanhDongNhatKy.Export,
        HanhDongNhatKy.Approve, HanhDongNhatKy.Reject,
        ErrorMessage = "hanhDong không hợp lệ.")]
    public string? HanhDong { get; set; }

    [Required]
    [StringLength(40, MinimumLength = 1)]
    public string? LoaiThucThe { get; set; }

    public long? MaThucThe { get; set; }

    /// <summary>Tạm thời do client gửi; sau khi có đăng nhập sẽ lấy từ token.</summary>
    public int? MaNguoiDung { get; set; }

    public int? MaDeTai { get; set; }

    public JsonElement? GiaTriCu { get; set; }

    public JsonElement? GiaTriMoi { get; set; }

    public string? LyDo { get; set; }
}
