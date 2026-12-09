using System.Net;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Midterm;

/// <summary>Kết quả kiểm tra một thao tác: <c>Error</c> là thông báo cho người dùng nếu bị từ chối.</summary>
public sealed record MidtermCheck(bool Allowed, string? Error = null)
{
    public static readonly MidtermCheck Ok = new(true);
    public static MidtermCheck Deny(string error) => new(false, error);
}

/// <summary>
/// Luật nghiệp vụ của báo cáo giữa kỳ (UC-24): mở theo đợt, không tính điểm, không chặn bước nào của đề tài.
/// Mỗi lần nộp là một gói gồm báo cáo (PDF hoặc DOCX, bắt buộc), source code .zip và các liên kết https (tùy chọn).
/// Thuần logic, không dùng cơ sở dữ liệu, để kiểm thử độc lập.
/// </summary>
public static class MidtermPolicy
{
    public const string DocumentType = "BaoCaoGiuaKy";
    public const long MaxZipBytes = 50L * 1024 * 1024;
    public const int MaxLinks = 5;
    public const int MaxUrlLength = 500;
    public const int MaxLabelLength = 100;
    public const int MaxCommentLength = 4000;

    // Trạng thái suy ra từ các bản nộp và kết quả duyệt của GVHD.
    public const string NotSubmitted = "ChuaNop";
    public const string Pending = "ChoDuyet";
    public const string NeedsRevision = "CanSua";
    public const string Approved = "DaDuyet";
    /// <summary>Đợt không bật báo cáo giữa kỳ.</summary>
    public const string NotRequired = "KhongYeuCau";

    public const string ResultApprove = "Duyet";
    public const string ResultRevise = "YeuCauSua";

    private static readonly byte[] ZipMagic = [0x50, 0x4B, 0x03, 0x04];

    /// <param name="hasSubmission">Đã có ít nhất một bản nộp.</param>
    /// <param name="latestReviewed">Bản nộp mới nhất đã được GVHD duyệt hoặc yêu cầu sửa.</param>
    /// <param name="latestResult">Kết quả của lần duyệt bản mới nhất (Duyet hoặc YeuCauSua).</param>
    public static string Status(bool hasSubmission, bool latestReviewed, string? latestResult)
    {
        if (!hasSubmission) return NotSubmitted;
        if (!latestReviewed) return Pending;
        return latestResult == ResultApprove ? Approved : NeedsRevision;
    }

    public static bool IsValidResult(string? result) => result is ResultApprove or ResultRevise;

    public static bool ReviewNeedsComment(string result) => result == ResultRevise;

    /// <summary>
    /// Có nộp (hoặc nộp lại) được không. Lần đầu không tính vào số lần nộp lại; sau đó tối đa
    /// <paramref name="maxResubmissions"/> lần. Hết lượt chỉ chặn việc nộp thêm, không ảnh hưởng đề tài.
    /// </summary>
    public static MidtermCheck CanSubmit(
        string? topicStatus, bool cancelled, bool enabled, string status, int submittedCount, int maxResubmissions)
    {
        if (cancelled || topicStatus != TrangThaiDeTai.DangThucHien)
            return MidtermCheck.Deny("Đề tài chưa ở giai đoạn thực hiện nên chưa nộp báo cáo giữa kỳ.");
        if (!enabled) return MidtermCheck.Deny("Đợt này không yêu cầu báo cáo giữa kỳ.");
        if (status == Pending) return MidtermCheck.Deny("Báo cáo đang chờ giảng viên hướng dẫn duyệt.");
        if (status == Approved) return MidtermCheck.Deny("Báo cáo giữa kỳ đã được duyệt.");
        if (submittedCount >= 1 + Math.Max(0, maxResubmissions))
            return MidtermCheck.Deny($"Nhóm đã dùng hết {1 + Math.Max(0, maxResubmissions)} lần nộp báo cáo giữa kỳ.");
        return MidtermCheck.Ok;
    }

    /// <summary>GVHD chỉ duyệt khi bản nộp mới nhất đang chờ.</summary>
    public static MidtermCheck CanReview(string status) =>
        status == Pending ? MidtermCheck.Ok : MidtermCheck.Deny("Không có báo cáo nào đang chờ duyệt.");

    /// <summary>Kiểm tra file source code: đuôi .zip, dung lượng tối đa 50 MB và nội dung thật (không chỉ tin đuôi file).</summary>
    public static bool ValidateZip(string? fileName, long length, ReadOnlySpan<byte> header, out string? error)
    {
        error = null;
        if (!string.Equals(Path.GetExtension(fileName ?? string.Empty), ".zip", StringComparison.OrdinalIgnoreCase))
            error = "Source code chỉ nhận file .zip.";
        else if (length <= 0) error = "File source code rỗng.";
        else if (length > MaxZipBytes) error = $"File source code vượt quá {MaxZipBytes / (1024 * 1024)} MB.";
        else if (!header.StartsWith(ZipMagic)) error = "Nội dung file không phải file zip hợp lệ.";
        return error is null;
    }

    /// <summary>
    /// Kiểm tra liên kết: chỉ https, không kèm tài khoản, không dùng địa chỉ IP, localhost hay tên miền nội bộ, cổng mặc định.
    /// Hệ thống không tải nội dung liên kết, chỉ lưu để người duyệt bấm mở.
    /// </summary>
    public static bool ValidateLink(string? url, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        var value = url?.Trim();
        if (string.IsNullOrEmpty(value)) { error = "Liên kết không được để trống."; return false; }
        if (value.Length > MaxUrlLength) { error = $"Liên kết không quá {MaxUrlLength} ký tự."; return false; }
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) { error = "Liên kết không hợp lệ."; return false; }
        if (uri.Scheme != Uri.UriSchemeHttps) { error = "Chỉ nhận liên kết https."; return false; }
        if (!string.IsNullOrEmpty(uri.UserInfo)) { error = "Liên kết không được kèm tên đăng nhập hoặc mật khẩu."; return false; }
        if (!uri.IsDefaultPort) { error = "Liên kết phải dùng cổng mặc định."; return false; }
        var host = uri.Host.ToLowerInvariant().TrimEnd('.');
        if (IPAddress.TryParse(host.Trim('[', ']'), out _) || Uri.CheckHostName(host) is UriHostNameType.IPv4 or UriHostNameType.IPv6)
        { error = "Liên kết không được dùng địa chỉ IP."; return false; }
        if (!host.Contains('.') || host == "localhost" || host.EndsWith(".localhost") || host.EndsWith(".local") ||
            host.EndsWith(".internal") || host.EndsWith(".lan") || host.EndsWith(".home"))
        { error = "Liên kết phải là tên miền công khai."; return false; }
        normalized = uri.AbsoluteUri;
        return true;
    }

    /// <summary>Tên hiển thị của file, bỏ đường dẫn và giới hạn độ dài.</summary>
    public static string SafeName(string? fileName, string fallback)
    {
        var name = Path.GetFileName((fileName ?? fallback).Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(name)) name = fallback;
        return name.Length <= 150 ? name : name[^150..];
    }
}
