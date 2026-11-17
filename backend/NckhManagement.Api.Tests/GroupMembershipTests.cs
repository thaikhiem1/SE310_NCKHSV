using NckhManagement.Api.Services.GroupResearch;
using Xunit;

namespace NckhManagement.Api.Tests;

public sealed class GroupMembershipTests
{
    [Fact]
    public void Leader_with_two_joined_members_is_three()
    {
        Assert.Equal(3, GroupMembership.Count(1, [1, 2, 3]));
    }

    [Fact]
    public void Leader_without_own_row_is_still_counted()
    {
        Assert.Equal(3, GroupMembership.Count(1, [2, 3]));
    }

    [Fact]
    public void Leader_alone_is_one()
    {
        Assert.Equal(1, GroupMembership.Count(1, []));
    }

    [Fact]
    public void Duplicates_count_once()
    {
        Assert.Equal(2, GroupMembership.Count(1, [1, 2, 2, 1]));
    }

    [Theory]
    [InlineData(1, 1, 3, true)]
    [InlineData(3, 1, 3, true)]
    [InlineData(4, 1, 3, false)]
    [InlineData(1, 2, 3, false)]
    [InlineData(0, 1, 3, false)]
    public void Range_check(int count, int min, int max, bool expected)
    {
        Assert.Equal(expected, GroupMembership.IsWithinRange(count, min, max));
    }
}
