using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.DTOs.AuditLogs;

// Nhật ký hệ thống: xem danh sách có lọc/phân trang, xem chi tiết và ghi nhật ký cho các module khác.

/// <summary>Bộ lọc danh sách; tất cả đều tùy chọn và kết hợp được với nhau.</summary>
public sealed record AuditLogQuery(
    int? MaNguoiDung = null, int? MaDeTai = null, string? HanhDong = null,
    string? LoaiThucThe = null, long? MaThucThe = null,
    DateTimeOffset? TuNgay = null, DateTimeOffset? DenNgay = null,
    int Page = 1, int PageSize = 20);

/// <summary>Ghi một dòng nhật ký. Thời gian và địa chỉ IP do server điền.</summary>
public sealed record CreateAuditLogRequest(
    [param: Required, AllowedValues(
        HanhDongNhatKy.Login, HanhDongNhatKy.Logout, HanhDongNhatKy.View, HanhDongNhatKy.Add,
        HanhDongNhatKy.Update, HanhDongNhatKy.Cancel, HanhDongNhatKy.Lock, HanhDongNhatKy.Unlock,
        HanhDongNhatKy.AutoLock, HanhDongNhatKy.Delete, HanhDongNhatKy.Export,
        HanhDongNhatKy.Approve, HanhDongNhatKy.Reject,
        ErrorMessage = "hanhDong không hợp lệ.")] string HanhDong,
    [param: Required, StringLength(40, MinimumLength = 1)] string LoaiThucThe,
    long? MaThucThe = null,
    int? MaNguoiDung = null,
    int? MaDeTai = null,
    JsonElement? GiaTriCu = null,
    JsonElement? GiaTriMoi = null,
    string? LyDo = null);

public sealed record AuditLogCreated(long MaNhatKy, DateTimeOffset ThoiGian);

public sealed record AuditLogListItem(
    long MaNhatKy, int? MaNguoiDung, int? MaDeTai, string HanhDong,
    string LoaiThucThe, long? MaThucThe, DateTimeOffset ThoiGian);

public sealed record AuditLogList(
    List<AuditLogListItem> Items, int Page, int PageSize, int TotalItems, int TotalPages);

public sealed record AuditLogDetail(
    long MaNhatKy, int? MaNguoiDung, int? MaDeTai, string HanhDong,
    string LoaiThucThe, long? MaThucThe, JsonElement? GiaTriCu, JsonElement? GiaTriMoi,
    string? LyDo, string? DiaChiIP, DateTimeOffset ThoiGian);
