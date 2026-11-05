using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.DTOs.Notifications;

public sealed class NotificationQuery
{
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
    [StringLength(100)] public string? Search { get; set; }
    [StringLength(30)] public string? LoaiThongBao { get; set; }
    public bool? DaDoc { get; set; }
    [EnumDataType(typeof(KenhGuiThongBao))] public KenhGuiThongBao? KenhGui { get; set; }
    public bool? Bat { get; set; }
}

public sealed record NotificationItem(long MaThongBao, string LoaiThongBao, string KenhGui,
    string TieuDe, string NoiDung, bool DaDoc, string TrangThaiGui, DateTimeOffset NgayTao,
    DateTimeOffset? NgayGui, string? LoaiDoiTuong, long? MaDoiTuong, string? LoiGui)
{
    public static NotificationItem From(ThongBao x) => new(x.MaThongBao, x.LoaiThongBao,
        x.KenhGui.ToString(), x.TieuDe, x.NoiDung, x.DaDoc, x.TrangThaiGui.ToString(),
        x.NgayTao, x.NgayGui, x.LoaiDoiTuong, x.MaDoiTuong, x.LoiGui);
}

public sealed record NotificationTemplateItem(int MaMau, string LoaiThongBao, string KenhGui,
    string TieuDeMau, string NoiDungMau, bool Bat, DateTimeOffset NgayCapNhat,
    IReadOnlyList<string> Bien)
{
    public static NotificationTemplateItem From(MauThongBao x, IReadOnlyList<string> bien) =>
        new(x.MaMau, x.LoaiThongBao, x.KenhGui.ToString(), x.TieuDeMau,
            x.NoiDungMau, x.Bat, x.NgayCapNhat, bien);
}

public sealed class NotificationTemplateRequest
{
    [Required, RegularExpression("^[A-Za-z][A-Za-z0-9_-]{0,29}$")]
    public string LoaiThongBao { get; set; } = string.Empty;
    [JsonConverter(typeof(JsonStringEnumConverter<KenhGuiThongBao>))]
    [EnumDataType(typeof(KenhGuiThongBao))] public KenhGuiThongBao KenhGui { get; set; }
    [Required, StringLength(250)] public string TieuDeMau { get; set; } = string.Empty;
    [Required, StringLength(10000)] public string NoiDungMau { get; set; } = string.Empty;
    public bool Bat { get; set; } = true;
}

public sealed class RenderNotificationRequest
{
    public Dictionary<string, string> Bien { get; set; } = new();
}

public sealed class SendNotificationRequest
{
    [Range(1, int.MaxValue)] public int MaMau { get; set; }
    [Required, MinLength(1), MaxLength(100)] public List<int> MaNguoiNhan { get; set; } = new();
    [Required, RegularExpression("^[A-Za-z0-9][A-Za-z0-9:_.-]{0,119}$")]
    public string MaSuKien { get; set; } = string.Empty;
    public Dictionary<string, string> Bien { get; set; } = new();
    [StringLength(40)] public string? LoaiDoiTuong { get; set; }
    [Range(1, long.MaxValue)] public long? MaDoiTuong { get; set; }
}

public sealed record RenderedNotification(string TieuDe, string NoiDung);
public sealed record NotificationDeliveryResult(string TrangThaiGui, string? LoiGui);
public sealed record NotificationSendItem(long MaThongBao, int MaNguoiDung, bool DaTonTai,
    string TrangThaiGui, string? LoiGui);
public sealed record NotificationRecipient(int MaNguoiDung, string MaSo, string HoTen);
public sealed record NotificationCurrentUser(int MaNguoiDung, string HoTen, string VaiTro);
