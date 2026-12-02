using NckhManagement.Api.Services.Outlines;
using Xunit;

namespace NckhManagement.Api.Tests.Outlines;

public sealed class MilestoneExtensionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PeriodEnd = new(2027, 4, 30, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(MilestoneCodes.FinalReport, MilestoneExtensions.FinalReport)]
    [InlineData(MilestoneCodes.GradeSupervisor, MilestoneExtensions.GradeSupervisor)]
    [InlineData(MilestoneCodes.GradeReviewer, MilestoneExtensions.GradeReviewer)]
    public void ExtendableMilestonesMapToTheirRequestType(string milestone, string requestType)
    {
        Assert.Equal(requestType, MilestoneExtensions.RequestTypeFor(milestone));
        Assert.Equal(milestone, MilestoneExtensions.MilestoneFor(requestType));
    }

    [Theory]
    [InlineData(MilestoneCodes.SubmitOutline)]
    [InlineData(MilestoneCodes.MidtermReport)]
    [InlineData("BaoVe")]
    public void OtherMilestonesAreNotExtendablePerTopic(string milestone) =>
        Assert.Null(MilestoneExtensions.RequestTypeFor(milestone));

    [Fact]
    public void ExtensionMustBeLaterThanCurrentDeadlineAndNowButWithinThePeriod()
    {
        var current = Now.AddDays(-1);
        Assert.True(MilestoneExtensions.IsValidExtension(current, Now.AddDays(7), Now, PeriodEnd));
        Assert.False(MilestoneExtensions.IsValidExtension(current, current, Now, PeriodEnd));
        Assert.False(MilestoneExtensions.IsValidExtension(current, Now.AddDays(-1).AddHours(1), Now, PeriodEnd));
        Assert.False(MilestoneExtensions.IsValidExtension(current, PeriodEnd.AddDays(1), Now, PeriodEnd));
        Assert.True(MilestoneExtensions.IsValidExtension(current, PeriodEnd, Now, PeriodEnd));
    }

    [Fact]
    public void ExtendedDeadlineReopensAnOverdueRequiredMilestone()
    {
        var periodStart = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var baseInfo = new MilestoneInfo(null, Now.AddDays(-2), Required: true);
        Assert.Equal(MilestoneWindowState.OverdueHard, MilestoneWindowPolicy.Evaluate(Now, periodStart, PeriodEnd, baseInfo));
        var extended = baseInfo with { Deadline = Now.AddDays(5) };
        Assert.Equal(MilestoneWindowState.Open, MilestoneWindowPolicy.Evaluate(Now, periodStart, PeriodEnd, extended));
    }
}
