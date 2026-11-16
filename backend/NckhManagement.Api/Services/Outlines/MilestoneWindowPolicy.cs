namespace NckhManagement.Api.Services.Outlines;

/// <summary>Một mốc thời gian của đợt. <c>null</c> khi đợt không có dòng mốc đó.</summary>
/// <param name="Start">Thời điểm mở (có thể trống).</param>
/// <param name="Deadline">Hạn chót.</param>
/// <param name="Required">Mốc bắt buộc: hạn cứng. Không bắt buộc: hạn mềm.</param>
public sealed record MilestoneInfo(DateTimeOffset? Start, DateTimeOffset Deadline, bool Required);

public enum MilestoneWindowState
{
    /// <summary>Đang trong thời gian cho phép.</summary>
    Open,
    /// <summary>Chưa đến ngày mở của mốc.</summary>
    NotYetOpen,
    /// <summary>Quá hạn của mốc bắt buộc: chặn.</summary>
    OverdueHard,
    /// <summary>Quá hạn của mốc không bắt buộc: vẫn cho thao tác, đánh dấu nộp muộn.</summary>
    OverdueSoft,
    /// <summary>Ngoài vòng đời của đợt (trước ngày bắt đầu hoặc sau ngày kết thúc).</summary>
    OutsidePeriod
}

/// <summary>
/// Quy tắc cửa sổ thời gian cho các bước có mốc (nộp đề cương, phản biện, xác nhận thực hiện). Thuần logic.
/// <list type="bullet">
/// <item>Không có dòng mốc: không giới hạn riêng, chỉ bị giới hạn bởi vòng đời của đợt.</item>
/// <item>Có mốc bắt buộc: hạn cứng (quá hạn thì chặn).</item>
/// <item>Có mốc không bắt buộc: hạn mềm (quá hạn vẫn cho, đánh dấu muộn).</item>
/// </list>
/// </summary>
public static class MilestoneWindowPolicy
{
    public static MilestoneWindowState Evaluate(
        DateTimeOffset now, DateTimeOffset periodStart, DateTimeOffset periodEnd, MilestoneInfo? milestone)
    {
        if (now < periodStart || now > periodEnd) return MilestoneWindowState.OutsidePeriod;
        if (milestone is null) return MilestoneWindowState.Open;
        if (milestone.Start is { } start && now < start) return MilestoneWindowState.NotYetOpen;
        if (now > milestone.Deadline)
            return milestone.Required ? MilestoneWindowState.OverdueHard : MilestoneWindowState.OverdueSoft;
        return MilestoneWindowState.Open;
    }

    /// <summary>Có được thực hiện thao tác của bước này không.</summary>
    public static bool IsAllowed(MilestoneWindowState state) =>
        state is MilestoneWindowState.Open or MilestoneWindowState.OverdueSoft;

    /// <summary>Thao tác được phép nhưng đã muộn so với hạn mềm.</summary>
    public static bool IsLate(MilestoneWindowState state) => state == MilestoneWindowState.OverdueSoft;

    /// <summary>Thông báo gửi người dùng khi bị chặn; <c>null</c> nếu được phép.</summary>
    public static string? BlockedMessage(MilestoneWindowState state, string stepName) => state switch
    {
        MilestoneWindowState.NotYetOpen => $"Chưa đến thời gian {stepName}.",
        MilestoneWindowState.OverdueHard => $"Đã quá hạn {stepName}.",
        MilestoneWindowState.OutsidePeriod => "Đợt hiện không trong vòng đời cho phép thao tác.",
        _ => null
    };
}
