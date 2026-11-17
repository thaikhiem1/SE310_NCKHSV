using NckhManagement.Api.Services.Outlines;
using Xunit;

namespace NckhManagement.Api.Tests.Outlines;

public sealed class MilestoneWindowPolicyTests
{
    private static readonly DateTimeOffset PeriodStart = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PeriodEnd = new(2026, 12, 31, 23, 59, 59, TimeSpan.Zero);
    private static DateTimeOffset At(int month, int day) => new(2026, month, day, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void MissingMilestoneMeansOnlyThePeriodLimits()
    {
        Assert.Equal(MilestoneWindowState.Open, MilestoneWindowPolicy.Evaluate(At(7, 1), PeriodStart, PeriodEnd, null));
        Assert.Equal(MilestoneWindowState.OutsidePeriod, MilestoneWindowPolicy.Evaluate(At(1, 1), PeriodStart, PeriodEnd, null));
        Assert.Equal(MilestoneWindowState.OutsidePeriod,
            MilestoneWindowPolicy.Evaluate(new DateTimeOffset(2027, 1, 2, 0, 0, 0, TimeSpan.Zero), PeriodStart, PeriodEnd, null));
    }

    [Fact]
    public void WithinMilestoneWindowIsOpen()
    {
        var m = new MilestoneInfo(At(8, 1), At(8, 31), Required: true);
        Assert.Equal(MilestoneWindowState.Open, MilestoneWindowPolicy.Evaluate(At(8, 15), PeriodStart, PeriodEnd, m));
        Assert.True(MilestoneWindowPolicy.IsAllowed(MilestoneWindowState.Open));
    }

    [Fact]
    public void BeforeOpeningDateIsNotYetOpen()
    {
        var m = new MilestoneInfo(At(8, 1), At(8, 31), Required: false);
        var state = MilestoneWindowPolicy.Evaluate(At(7, 20), PeriodStart, PeriodEnd, m);
        Assert.Equal(MilestoneWindowState.NotYetOpen, state);
        Assert.False(MilestoneWindowPolicy.IsAllowed(state));
        Assert.NotNull(MilestoneWindowPolicy.BlockedMessage(state, "nộp đề cương"));
    }

    [Fact]
    public void MissingOpeningDateMeansOpenFromPeriodStart()
    {
        var m = new MilestoneInfo(null, At(8, 31), Required: true);
        Assert.Equal(MilestoneWindowState.Open, MilestoneWindowPolicy.Evaluate(At(6, 5), PeriodStart, PeriodEnd, m));
    }

    [Fact]
    public void RequiredMilestoneIsAHardDeadline()
    {
        var m = new MilestoneInfo(null, At(8, 31), Required: true);
        var state = MilestoneWindowPolicy.Evaluate(At(9, 1), PeriodStart, PeriodEnd, m);
        Assert.Equal(MilestoneWindowState.OverdueHard, state);
        Assert.False(MilestoneWindowPolicy.IsAllowed(state));
        Assert.False(MilestoneWindowPolicy.IsLate(state));
        Assert.Contains("quá hạn", MilestoneWindowPolicy.BlockedMessage(state, "nộp đề cương"));
    }

    [Fact]
    public void OptionalMilestoneIsASoftDeadlineAndMarksLateness()
    {
        var m = new MilestoneInfo(null, At(8, 31), Required: false);
        var state = MilestoneWindowPolicy.Evaluate(At(9, 1), PeriodStart, PeriodEnd, m);
        Assert.Equal(MilestoneWindowState.OverdueSoft, state);
        Assert.True(MilestoneWindowPolicy.IsAllowed(state));
        Assert.True(MilestoneWindowPolicy.IsLate(state));
        Assert.Null(MilestoneWindowPolicy.BlockedMessage(state, "nộp đề cương"));
    }

    [Fact]
    public void DeadlineDayItselfIsStillOpen()
    {
        var deadline = At(8, 31);
        var m = new MilestoneInfo(null, deadline, Required: true);
        Assert.Equal(MilestoneWindowState.Open, MilestoneWindowPolicy.Evaluate(deadline, PeriodStart, PeriodEnd, m));
    }

    [Fact]
    public void PeriodLimitsWinOverMilestone()
    {
        // Mốc còn hạn nhưng đợt đã kết thúc: vẫn bị chặn vì ngoài vòng đời của đợt.
        var m = new MilestoneInfo(null, new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero), Required: true);
        Assert.Equal(MilestoneWindowState.OutsidePeriod,
            MilestoneWindowPolicy.Evaluate(new DateTimeOffset(2027, 1, 5, 0, 0, 0, TimeSpan.Zero), PeriodStart, PeriodEnd, m));
    }
}
