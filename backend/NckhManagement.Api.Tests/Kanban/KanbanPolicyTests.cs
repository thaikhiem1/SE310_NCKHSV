using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Kanban;
using Xunit;

namespace NckhManagement.Api.Tests.Kanban;

public sealed class KanbanPolicyTests
{
    [Theory]
    [InlineData("DangThucHien", false, true)]
    [InlineData("ChoXacNhanThucHien", false, false)]
    [InlineData("DangThucHien", true, false)]
    [InlineData("DeCuongKhongDat", false, false)]
    public void BoardOpensOnlyWhileExecutingAndNotCancelled(string status, bool cancelled, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.BoardIsOpen(status, cancelled));

    [Fact]
    public void OnlySupervisorManagesMilestonesAndOnlyLeaderManagesSprints()
    {
        Assert.True(KanbanPolicy.CanManageMilestone(KanbanRole.Supervisor));
        Assert.False(KanbanPolicy.CanManageMilestone(KanbanRole.Leader));
        Assert.True(KanbanPolicy.CanManageSprint(KanbanRole.Leader));
        Assert.False(KanbanPolicy.CanManageSprint(KanbanRole.Member));
        Assert.False(KanbanPolicy.CanManageSprint(KanbanRole.Supervisor));
    }

    [Fact]
    public void LeaderAndMembersCreateTasksButOnlyLeaderAssignsOthers()
    {
        Assert.True(KanbanPolicy.CanCreateTask(KanbanRole.Member));
        Assert.False(KanbanPolicy.CanCreateTask(KanbanRole.Supervisor));
        Assert.True(KanbanPolicy.CanAssignOthers(KanbanRole.Leader));
        Assert.False(KanbanPolicy.CanAssignOthers(KanbanRole.Member));
    }

    [Theory]
    [InlineData("Mo", 0, true)]
    [InlineData("Mo", 1, false)]
    [InlineData("DaChot", 0, false)]
    public void MilestoneDeletionNeedsOpenAndNoChildSprints(string status, int children, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanDeleteMilestone(status, children).Allowed);

    [Theory]
    [InlineData("Mo", 2, 0, 0, true)]
    [InlineData("Mo", 0, 0, 0, false)]
    [InlineData("Mo", 2, 1, 0, false)]
    [InlineData("Mo", 2, 0, 3, false)]
    [InlineData("DaChot", 2, 0, 0, false)]
    public void MilestoneClosesOnlyWhenAllChildSprintsEndedAndTasksDone(
        string status, int sprints, int unfinishedSprints, int unfinishedTasks, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanCloseMilestone(status, sprints, unfinishedSprints, unfinishedTasks).Allowed);

    [Fact]
    public void ClosedMilestoneCannotBeEdited()
    {
        Assert.True(KanbanPolicy.CanEditMilestone(TrangThaiGiaiDoan.Mo).Allowed);
        Assert.False(KanbanPolicy.CanEditMilestone(TrangThaiGiaiDoan.DaChot).Allowed);
    }

    [Fact]
    public void SprintMustFitInsideItsMilestone()
    {
        var s = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var e = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);
        Assert.True(KanbanPolicy.SprintFitsMilestone(s.AddDays(2), e.AddDays(-2), s, e));
        Assert.True(KanbanPolicy.SprintFitsMilestone(s, e, s, e));
        Assert.False(KanbanPolicy.SprintFitsMilestone(s.AddDays(-1), e, s, e));
        Assert.False(KanbanPolicy.SprintFitsMilestone(s, e.AddDays(1), s, e));
    }

    [Theory]
    [InlineData("ChuaBatDau", false, true)]
    [InlineData("ChuaBatDau", true, false)]
    [InlineData("DangChay", false, false)]
    [InlineData("DaKetThuc", false, false)]
    public void SprintStartsOnlyWhenNotStartedAndNoOtherRunning(string status, bool anotherRunning, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanStartSprint(status, anotherRunning).Allowed);

    [Theory]
    [InlineData("DangChay", true)]
    [InlineData("ChuaBatDau", false)]
    [InlineData("DaKetThuc", false)]
    public void OnlyRunningSprintCanEnd(string status, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanEndSprint(status).Allowed);

    [Theory]
    [InlineData("ChuaBatDau", 0, true)]
    [InlineData("ChuaBatDau", 2, false)]
    [InlineData("DangChay", 0, false)]
    public void SprintDeletionNeedsNotStartedAndEmpty(string status, int tasks, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanDeleteSprint(status, tasks).Allowed);

    [Theory]
    [InlineData("DangChay", true)]
    [InlineData("ChuaBatDau", false)]
    [InlineData("DaKetThuc", false)]
    public void TasksMoveOnlyInRunningSprint(string status, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanMoveIn(status).Allowed);

    [Theory]
    [InlineData("ChuaBatDau", true)]
    [InlineData("DangChay", true)]
    [InlineData("DaKetThuc", false)]
    public void TasksCannotBeAddedToEndedSprint(string status, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanCreateTaskIn(status).Allowed);

    // ----- Chuyển cột -----

    [Theory]
    [InlineData("CanLam", "DangLam", true)]
    [InlineData("DangLam", "ChoDuyet", true)]
    [InlineData("ChoDuyet", "DangLam", true)]
    [InlineData("DangLam", "CanLam", true)]
    [InlineData("CanLam", "ChoDuyet", false)]
    [InlineData("ChoDuyet", "CanLam", false)]
    public void LeaderMovesToAdjacentColumnsOnly(string from, string to, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CheckMove(KanbanRole.Leader, true, from, to, allowSkip: false, null).Allowed);

    [Fact]
    public void SkippingColumnsIsAllowedWhenTheRoundPermitsIt() =>
        Assert.True(KanbanPolicy.CheckMove(KanbanRole.Leader, true, "CanLam", "ChoDuyet", allowSkip: true, null).Allowed);

    [Fact]
    public void LeaderApprovesPendingTasksButMembersNever()
    {
        // CNĐT nghiệm thu task của nhóm (UC-22); thành viên không tự duyệt.
        Assert.True(KanbanPolicy.CheckMove(KanbanRole.Leader, false, "ChoDuyet", "HoanThanh", false, null).Allowed);
        Assert.True(KanbanPolicy.CheckMove(KanbanRole.Leader, true, "ChoDuyet", "HoanThanh", false, null).Allowed);
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Member, true, "ChoDuyet", "HoanThanh", true, null).Allowed);
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Leader, true, "HoanThanh", "DangLam", true, null).Allowed);
    }

    [Theory]
    [InlineData("CanLam")]
    [InlineData("DangLam")]
    public void DoneIsReachableOnlyFromReviewEvenWhenSkippingIsAllowed(string from) =>
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Leader, true, from, "HoanThanh", allowSkip: true, null).Allowed);

    [Fact]
    public void FacultyCommentsButNeverMovesTasks()
    {
        Assert.True(KanbanPolicy.CanComment(KanbanRole.Faculty));
        Assert.False(KanbanPolicy.CanComment(KanbanRole.None));
        Assert.Equal(403, KanbanPolicy.CheckMove(KanbanRole.Faculty, false, "ChoDuyet", "HoanThanh", false, null).Status);
        Assert.Equal(403, KanbanPolicy.CheckMove(KanbanRole.Faculty, false, "CanLam", "DangLam", false, null).Status);
        Assert.False(KanbanPolicy.CanEditTask(KanbanRole.Faculty, true));
        Assert.False(KanbanPolicy.CanCreateTask(KanbanRole.Faculty));
        Assert.False(KanbanPolicy.CanDeleteTask(KanbanRole.Faculty, true, "CanLam").Allowed);
    }

    [Fact]
    public void MemberMovesOnlyOwnTasks()
    {
        Assert.True(KanbanPolicy.CheckMove(KanbanRole.Member, true, "CanLam", "DangLam", false, null).Allowed);
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Member, false, "CanLam", "DangLam", false, null).Allowed);
        Assert.True(KanbanPolicy.CheckMove(KanbanRole.Leader, false, "CanLam", "DangLam", false, null).Allowed);
    }

    [Fact]
    public void SupervisorApprovesOrReturnsPendingTasksOnly()
    {
        Assert.True(KanbanPolicy.CheckMove(KanbanRole.Supervisor, false, "ChoDuyet", "HoanThanh", false, null).Allowed);
        Assert.True(KanbanPolicy.CheckMove(KanbanRole.Supervisor, false, "ChoDuyet", "DangLam", false, "Cần bổ sung").Allowed);
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Supervisor, false, "ChoDuyet", "DangLam", false, "  ").Allowed);
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Supervisor, false, "DangLam", "ChoDuyet", false, null).Allowed);
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Supervisor, false, "CanLam", "DangLam", false, null).Allowed);
    }

    [Fact]
    public void MovingToTheSameColumnOrWithoutRoleIsRejected()
    {
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.Leader, true, "CanLam", "CanLam", false, null).Allowed);
        Assert.False(KanbanPolicy.CheckMove(KanbanRole.None, true, "CanLam", "DangLam", false, null).Allowed);
    }

    [Fact]
    public void LeaderEditsAnyTaskMemberOnlyOwn()
    {
        Assert.True(KanbanPolicy.CanEditTask(KanbanRole.Leader, false));
        Assert.True(KanbanPolicy.CanEditTask(KanbanRole.Member, true));
        Assert.False(KanbanPolicy.CanEditTask(KanbanRole.Member, false));
        Assert.False(KanbanPolicy.CanEditTask(KanbanRole.Supervisor, true));
    }

    [Theory]
    [InlineData(KanbanRole.Leader, false, "DangLam", true)]
    [InlineData(KanbanRole.Member, true, "CanLam", true)]
    [InlineData(KanbanRole.Member, false, "CanLam", false)]
    [InlineData(KanbanRole.Supervisor, false, "CanLam", false)]
    [InlineData(KanbanRole.Leader, false, "HoanThanh", false)]
    public void TaskDeletionRules(KanbanRole role, bool creator, string status, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanDeleteTask(role, creator, status).Allowed);

    [Fact]
    public void PermissionDenialsAreForbiddenAndStateDenialsAreConflicts()
    {
        Assert.Equal(403, KanbanPolicy.CheckMove(KanbanRole.Member, false, "CanLam", "DangLam", false, null).Status);
        Assert.Equal(403, KanbanPolicy.CheckMove(KanbanRole.Member, true, "ChoDuyet", "HoanThanh", false, null).Status);
        Assert.Equal(403, KanbanPolicy.CheckMove(KanbanRole.None, true, "CanLam", "DangLam", false, null).Status);
        Assert.Equal(403, KanbanPolicy.CheckMove(KanbanRole.Supervisor, false, "CanLam", "DangLam", false, null).Status);
        Assert.Equal(422, KanbanPolicy.CheckMove(KanbanRole.Supervisor, false, "ChoDuyet", "DangLam", false, " ").Status);
        Assert.Equal(409, KanbanPolicy.CheckMove(KanbanRole.Leader, true, "CanLam", "ChoDuyet", false, null).Status);
        Assert.Equal(409, KanbanPolicy.CheckMove(KanbanRole.Leader, true, "HoanThanh", "DangLam", false, null).Status);
        Assert.Equal(403, KanbanPolicy.CanDeleteTask(KanbanRole.Member, false, "CanLam").Status);
        Assert.Equal(409, KanbanPolicy.CanDeleteTask(KanbanRole.Leader, false, "HoanThanh").Status);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 4, 75)]
    [InlineData(1, 3, 33)]
    [InlineData(4, 4, 100)]
    public void ProgressIsPercentOfDoneTasks(int done, int total, int expected) =>
        Assert.Equal(expected, KanbanPolicy.Progress(done, total));

    // ----- Khung đợt và bảng chỉ đọc -----

    [Fact]
    public void PhaseMustFitInsideTheRound()
    {
        var s = new DateTimeOffset(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
        var e = s.AddMonths(4);
        Assert.True(KanbanPolicy.PhaseFitsRound(s, e, s, e));
        Assert.True(KanbanPolicy.PhaseFitsRound(s.AddDays(7), s.AddDays(21), s, e));
        Assert.False(KanbanPolicy.PhaseFitsRound(s.AddDays(-1), s.AddDays(10), s, e));
        Assert.False(KanbanPolicy.PhaseFitsRound(s.AddDays(10), e.AddDays(1), s, e));
    }

    [Theory]
    [InlineData("DangThucHien", false, true)]
    [InlineData("ChoChamBaoCaoCuoiKy", false, true)]
    [InlineData("LuuTru", false, true)]
    [InlineData("ChoXacNhanThucHien", false, false)]
    [InlineData("DangThucHien", true, false)]
    public void BoardStaysVisibleAfterExecutionStarts(string status, bool cancelled, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.BoardIsVisible(status, cancelled));

    [Fact]
    public void ClosedReasonExplainsReadOnlyBoard()
    {
        Assert.Null(KanbanPolicy.ClosedReason("DangThucHien", false));
        Assert.Contains("chỉ còn xem", KanbanPolicy.ClosedReason("ChoChamBaoCaoCuoiKy", false));
        Assert.Contains("hủy", KanbanPolicy.ClosedReason("DangThucHien", true));
        Assert.Contains("bắt đầu thực hiện", KanbanPolicy.ClosedReason("ChoXacNhanThucHien", false));
    }

    // ----- Nhắc hạn và kết thúc sprint -----

    [Fact]
    public void TaskReminderFlagsDueSoonAndOverdueOnlyForUnfinishedTasks()
    {
        var now = new DateTimeOffset(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);
        Assert.Equal(KanbanReminder.None, KanbanPolicy.TaskReminder(now, null, "DangLam"));
        Assert.Equal(KanbanReminder.None, KanbanPolicy.TaskReminder(now, now.AddDays(3), "DangLam"));
        Assert.Equal(KanbanReminder.DueSoon, KanbanPolicy.TaskReminder(now, now.AddHours(20), "CanLam"));
        Assert.Equal(KanbanReminder.DueSoon, KanbanPolicy.TaskReminder(now, now.AddHours(24), "ChoDuyet"));
        Assert.Equal(KanbanReminder.Overdue, KanbanPolicy.TaskReminder(now, now.AddMinutes(-1), "DangLam"));
        Assert.Equal(KanbanReminder.None, KanbanPolicy.TaskReminder(now, now.AddDays(-2), "HoanThanh"));
    }

    [Fact]
    public void ReminderKeysChangeWhenTheDeadlineChanges()
    {
        var due = new DateTimeOffset(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);
        var soon = KanbanPolicy.TaskReminderKey(7, due, KanbanReminder.DueSoon);
        Assert.NotEqual(soon, KanbanPolicy.TaskReminderKey(7, due, KanbanReminder.Overdue));
        Assert.NotEqual(soon, KanbanPolicy.TaskReminderKey(7, due.AddDays(1), KanbanReminder.DueSoon));
        Assert.Equal(soon, KanbanPolicy.TaskReminderKey(7, due.ToOffset(TimeSpan.FromHours(7)), KanbanReminder.DueSoon));
        Assert.True(KanbanPolicy.TaskReminderKey(int.MaxValue, DateTimeOffset.MaxValue, KanbanReminder.Overdue).Length <= 120);
        Assert.True(KanbanPolicy.SprintOverdueKey(int.MaxValue, DateTimeOffset.MaxValue).Length <= 120);
    }

    [Fact]
    public void SprintIsOverdueOnlyWhileStillRunningPastItsEnd()
    {
        var now = new DateTimeOffset(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);
        Assert.True(KanbanPolicy.SprintOverdue(now, "DangChay", now.AddDays(-1)));
        Assert.False(KanbanPolicy.SprintOverdue(now, "DangChay", now.AddDays(1)));
        Assert.False(KanbanPolicy.SprintOverdue(now, "DaKetThuc", now.AddDays(-1)));
    }

    [Theory]
    [InlineData(1, 2, "ChuaBatDau", true)]
    [InlineData(1, 2, "DangChay", true)]
    [InlineData(1, 2, "DaKetThuc", false)]
    [InlineData(1, 1, "ChuaBatDau", false)]
    public void UnfinishedTasksCarryOverOnlyToAnotherActiveSprint(int source, int target, string status, bool expected) =>
        Assert.Equal(expected, KanbanPolicy.CanCarryOverTo(source, target, status).Allowed);
}
