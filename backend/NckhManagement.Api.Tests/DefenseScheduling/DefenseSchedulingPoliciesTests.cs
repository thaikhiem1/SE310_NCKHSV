using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.DefenseScheduling;
using NckhManagement.Api.Services.FinalReport;
using Xunit;

namespace NckhManagement.Api.Tests.DefenseScheduling;

public sealed class DefenseSchedulingPoliciesTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 20, 8, 0, 0, TimeSpan.Zero);

    // ----- Đề tài nào được xếp lịch -----

    [Theory]
    [InlineData("DuDieuKienBaoVe", false, true)]
    [InlineData("DuDieuKienBaoVe", true, false)]
    [InlineData("ChoChamBaoCaoCuoiKy", false, false)]
    [InlineData("DaXepLichBaoVe", false, false)]
    [InlineData("Rut", false, false)]
    [InlineData("KhongDuDieuKienBaoVe", false, false)]
    [InlineData(null, false, false)]
    public void OnlyEligibleTopicsCanBeScheduled(string? status, bool cancelled, bool expected) =>
        Assert.Equal(expected, DefenseSchedulingPolicies.CanScheduleTopic(status, cancelled));

    [Theory]
    [InlineData("DuKien", false, true)]
    [InlineData("ChinhThuc", false, true)]
    [InlineData("DaHuy", false, false)]
    [InlineData("DaBaoVe", true, false)]
    [InlineData("ChinhThuc", true, false)]
    public void OnlyOpenSchedulesBlockANewOne(string status, bool finalized, bool expected) =>
        Assert.Equal(expected, DefenseSchedulingPolicies.BlocksNewSchedule(status, finalized ? T0 : null));

    // ----- Hội đồng -----

    [Fact]
    public void CommitteeNeedsOnePresidentOneSecretaryAndEnoughCommissioners()
    {
        var full = new (int, LoaiVaiTroHoiDong)[]
        {
            (1, LoaiVaiTroHoiDong.ChuTich), (2, LoaiVaiTroHoiDong.ThuKy), (3, LoaiVaiTroHoiDong.UyVien)
        };
        Assert.Empty(DefenseSchedulingPolicies.MissingCommitteePositions(3, full));
        Assert.Contains("UyVien (còn thiếu 1)", DefenseSchedulingPolicies.MissingCommitteePositions(4, full));
        Assert.Contains("ChuTich", DefenseSchedulingPolicies.MissingCommitteePositions(3, full.Skip(1)));
        Assert.Contains("ThuKy", DefenseSchedulingPolicies.MissingCommitteePositions(3, full.Where(x => x.Item2 != LoaiVaiTroHoiDong.ThuKy)));
    }

    [Fact]
    public void CommitteeRejectsTwoPresidentsAndTheSameLecturerTwice()
    {
        var twoPresidents = new (int, LoaiVaiTroHoiDong)[]
        {
            (1, LoaiVaiTroHoiDong.ChuTich), (2, LoaiVaiTroHoiDong.ChuTich), (3, LoaiVaiTroHoiDong.ThuKy), (4, LoaiVaiTroHoiDong.UyVien)
        };
        Assert.Contains("ChuTich (chỉ được 1)", DefenseSchedulingPolicies.MissingCommitteePositions(3, twoPresidents));
        var duplicated = new (int, LoaiVaiTroHoiDong)[]
        {
            (1, LoaiVaiTroHoiDong.ChuTich), (1, LoaiVaiTroHoiDong.UyVien), (3, LoaiVaiTroHoiDong.ThuKy)
        };
        Assert.Contains("GiangVienTrungViTri", DefenseSchedulingPolicies.MissingCommitteePositions(3, duplicated));
    }

    [Fact]
    public void SupervisorInTheCommitteeIsAConflict() =>
        Assert.True(DefenseSchedulingPolicies.HasSupervisorConflict([1, 2, 3], [3]));

    [Fact]
    public void SupervisorOutsideTheCommitteeIsFine() =>
        Assert.False(DefenseSchedulingPolicies.HasSupervisorConflict([1, 2, 3], [9]));

    // ----- Giờ và phòng -----

    [Theory]
    [InlineData(8, 9, 9, 10, false)]
    [InlineData(8, 10, 9, 11, true)]
    [InlineData(9, 10, 8, 11, true)]
    [InlineData(8, 9, 8, 9, true)]
    [InlineData(10, 11, 8, 9, false)]
    public void TimeRangesOverlapOnlyWhenTheyShareTime(int s1, int e1, int s2, int e2, bool expected) =>
        Assert.Equal(expected, DefenseSchedulingPolicies.IsOverlapping(
            T0.AddHours(s1 - 8), T0.AddHours(e1 - 8), T0.AddHours(s2 - 8), T0.AddHours(e2 - 8)));

    [Fact]
    public void RoomsConflictByIdOrByNameIgnoringCase()
    {
        Assert.True(DefenseSchedulingPolicies.HasRoomConflict(1, "A101", 1, "khác"));
        Assert.False(DefenseSchedulingPolicies.HasRoomConflict(1, "A101", 2, "A101"));
        Assert.True(DefenseSchedulingPolicies.HasRoomConflict(null, " a101 ", null, "A101"));
        Assert.False(DefenseSchedulingPolicies.HasRoomConflict(null, "A101", null, "A102"));
    }

    [Fact]
    public void RoomSlotsAreCutIntoOneHourCandidatesWithoutDuplicates()
    {
        var slots = new[]
        {
            new DefenseSchedulingPolicies.RoomSlotCandidate(1, "A101", T0, T0.AddHours(3)),
            new DefenseSchedulingPolicies.RoomSlotCandidate(1, "A101", T0.AddHours(2), T0.AddHours(4)),
            new DefenseSchedulingPolicies.RoomSlotCandidate(2, "A102", T0, T0.AddMinutes(90))
        };
        var result = DefenseSchedulingPolicies.EnumerateOneHourSlots(slots).ToArray();
        Assert.Equal(4, result.Count(x => x.MaPhong == 1));
        Assert.Single(result, x => x.MaPhong == 2);
        Assert.Equal(result, result.OrderBy(x => x.BatDau).ThenBy(x => x.MaPhong).ToArray());
    }

    // ----- Duyệt và đổi lịch -----

    [Fact]
    public void ScheduleCanBeApprovedOrChangedOnlyWithoutConflicts()
    {
        var conflict = new ScheduleConflictDto("PHONG_TRUNG_GIO");
        Assert.True(DefenseSchedulingPolicies.CanApprove([]));
        Assert.False(DefenseSchedulingPolicies.CanApprove([conflict]));
        Assert.True(DefenseSchedulingPolicies.CanApplyScheduleChange([]));
        Assert.False(DefenseSchedulingPolicies.CanApplyScheduleChange([conflict]));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    public void ScheduleChangeIsOnlyPossibleBeforeTheDefenseStarts(int hoursAhead, bool expected) =>
        Assert.Equal(expected, DefenseSchedulingPolicies.CanRequestOrDecideScheduleChange(T0.AddHours(hoursAhead), T0));

    [Theory]
    [InlineData("DuKien", true)]
    [InlineData("ChinhThuc", false)]
    [InlineData("DaHuy", false)]
    public void OnlyDraftsCanBeDeleted(string status, bool expected) =>
        Assert.Equal(expected, DefenseSchedulingPolicies.CanDeleteSchedule(status));

    // ----- Nối với luồng đề tài -----

    [Fact]
    public void ScheduledTopicStaysVisibleButIsNotLocked()
    {
        Assert.True(TrangThaiDeTai.HasStartedExecution(TrangThaiDeTai.DaXepLichBaoVe));
        Assert.False(TrangThaiDeTai.IsLocked(TrangThaiDeTai.DaXepLichBaoVe));
        Assert.False(TrangThaiDeTai.IsTerminal(TrangThaiDeTai.DaXepLichBaoVe));
    }

    [Theory]
    [InlineData("DangThucHien", false)]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy", false)]
    [InlineData("ChoChamBaoCaoCuoiKy", true)]
    [InlineData("DuDieuKienBaoVe", true)]
    [InlineData("DaXepLichBaoVe", true)]
    public void ReviewerKeepsReadingTheReportAfterTheDefenseIsScheduled(string status, bool expected)
    {
        var access = new TopicAccess(1, 1, "Đề tài", status, false, 10, [10], 20, 30, 30, VaiTroHeThong.GiangVien);
        Assert.Equal(expected, access.ReviewerMayRead);
    }
}
