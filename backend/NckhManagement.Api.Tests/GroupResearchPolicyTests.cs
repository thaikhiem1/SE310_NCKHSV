using NckhManagement.Api.Services.GroupResearch;
using Xunit;

namespace NckhManagement.Api.Tests;

public class GroupResearchPolicyTests
{
    [Theory]
    [InlineData(1, 2, 5, false)]
    [InlineData(2, 2, 5, true)]
    [InlineData(5, 2, 5, true)]
    [InlineData(6, 2, 5, false)]
    public void GroupRequiresMinimumBeforeSubmission(int actual, int minimum, int maximum, bool valid) =>
        Assert.Equal(valid, GroupResearchPolicy.MembersValid(actual, minimum, maximum));

    [Theory]
    [InlineData(1, 1, 2, false)]
    [InlineData(1, 0, 2, true)]
    [InlineData(0, 2, 2, false)]
    public void SupervisorReservationsCountAgainstLimit(int approved, int pending, int limit, bool available) =>
        Assert.Equal(available, GroupResearchPolicy.SupervisorHasCapacity(approved, pending, limit));

    [Fact]
    public void SupervisorApprovalReplacesOnePendingReservation()
    {
        Assert.True(GroupResearchPolicy.SupervisorCanApprove(1, 1, 2));
        Assert.False(GroupResearchPolicy.SupervisorCanApprove(2, 1, 2));
    }

    [Fact]
    public void RejectionAndSimilarityWarningNeedReason()
    {
        Assert.True(GroupResearchPolicy.NeedsDecisionReason(false, 0, 60));
        Assert.True(GroupResearchPolicy.NeedsDecisionReason(true, 65, 60));
        Assert.False(GroupResearchPolicy.NeedsDecisionReason(true, 30, 60));
    }
}
