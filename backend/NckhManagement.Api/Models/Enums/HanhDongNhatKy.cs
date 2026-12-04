namespace NckhManagement.Api.Models.Enums;

/// <summary>
/// Các giá trị hợp lệ của nhatkyhethong.hanhdong. Dùng làm nguồn duy nhất cho
/// validation request và CHECK constraint ck_nhatkyhethong_hanhdong.
/// </summary>
public static class HanhDongNhatKy
{
    public const string Login = "LOGIN";
    public const string Logout = "LOGOUT";
    public const string View = "VIEW";
    public const string Add = "ADD";
    public const string Update = "UPDATE";
    public const string Cancel = "CANCEL";
    public const string Lock = "LOCK";
    public const string Unlock = "UNLOCK";
    public const string AutoLock = "AUTO_LOCK";
    public const string Delete = "DELETE";
    public const string Export = "EXPORT";
    public const string Approve = "APPROVE";
    public const string Reject = "REJECT";
    public const string SchedulePreview = "XepLich.XemTruoc";
    public const string ScheduleManual = "XepLich.ChinhTay";
    public const string ScheduleApprove = "XepLich.DuyetLich";
    public const string ScheduleChange = "XepLich.DoiLich";
    public const string ScheduleDraftDelete = "XepLich.XoaDuKien";

    public static readonly IReadOnlyList<string> All =
    [
        Login, Logout, View, Add, Update, Cancel, Lock, Unlock,
        AutoLock, Delete, Export, Approve, Reject, SchedulePreview, ScheduleManual,
        ScheduleApprove, ScheduleChange, ScheduleDraftDelete,
    ];
}
