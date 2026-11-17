using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.TopicRegistrations;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.Topics;

namespace NckhManagement.Api.Services.TopicRegistrations;

public sealed class StudentGroupEligibilityService(AppDbContext db, TimeProvider clock)
{
    private const string RegistrationMilestone = "DangKyDeTai";

    public async Task<IReadOnlyList<StudentLeaderGroup>> GetLeaderGroupsAsync(int actor, CancellationToken ct)
    {
        var groups = await db.NhomSinhViens.AsNoTracking()
            .Include(group => group.DotDangKy).ThenInclude(period => period.CauHinhDot)
            .Include(group => group.DotDangKy).ThenInclude(period => period.MocThoiGians)
            .Include(group => group.DeTai)
            .Where(group => group.MaTruongNhom == actor && !group.DaXoa)
            .OrderByDescending(group => group.MaNhom)
            .ToListAsync(ct);

        var result = new List<StudentLeaderGroup>(groups.Count);
        foreach (var group in groups)
            result.Add(await ToSummaryAsync(group, ct));
        return result;
    }

    public async Task<IReadOnlyList<TopicSupervisorSummary>> GetActiveLecturersAsync(CancellationToken ct) =>
        await db.NguoiDungs.AsNoTracking()
            .Where(user => user.VaiTroHeThong == VaiTroHeThong.GiangVien && !user.DaKhoa && !user.DaXoa)
            .OrderBy(user => user.HoTen).ThenBy(user => user.MaNguoiDung)
            .Select(user => new TopicSupervisorSummary(user.MaNguoiDung, user.HoTen))
            .ToListAsync(ct);

    public async Task<GroupEligibility> EnsureEligibleAsync(int groupId, int actor, CancellationToken ct)
    {
        var group = await LoadGroupAsync(groupId, ct);
        if (group is null)
            throw new RegistrationProblem(404, "Không tìm thấy nhóm sinh viên.");
        if (group.MaTruongNhom != actor)
            throw new RegistrationProblem(403, "Chỉ Chủ nhiệm nhóm mới được gửi đề tài thay mặt nhóm.");
        if (group.MaDeTai is not null)
            throw new RegistrationProblem(409, "Nhóm đã được liên kết với một đề tài.");

        var summary = await ToSummaryAsync(group, ct);
        if (group.DotDangKy.CauHinhDot is null)
            throw new RegistrationProblem(422, "Đợt chưa có cấu hình số thành viên tối thiểu.");
        if (summary.SoThanhVien < summary.SoTVToiThieu)
            throw new RegistrationProblem(422, "Nhóm chưa đủ số thành viên tối thiểu.",
                new() { ["maNhom"] = [$"Nhóm hiện có {summary.SoThanhVien}/{summary.SoTVToiThieu} thành viên hợp lệ."] });
        if (!IsRegistrationOpen(group.DotDangKy))
            throw new RegistrationProblem(409, "Đợt hiện không trong thời gian đăng ký đề tài.");

        return new GroupEligibility(group.MaNhom, group.MaDot, group.MaTruongNhom);
    }

    private Task<NhomSinhVien?> LoadGroupAsync(int groupId, CancellationToken ct) =>
        db.NhomSinhViens.AsNoTracking()
            .Include(group => group.DotDangKy).ThenInclude(period => period.CauHinhDot)
            .Include(group => group.DotDangKy).ThenInclude(period => period.MocThoiGians)
            .Include(group => group.DeTai)
            .FirstOrDefaultAsync(group => group.MaNhom == groupId && !group.DaXoa, ct);

    private async Task<StudentLeaderGroup> ToSummaryAsync(NhomSinhVien group, CancellationToken ct)
    {
        var activeMemberIds = await db.ThanhVienNhoms.AsNoTracking()
            .Where(member => member.MaNhom == group.MaNhom && member.MaDot == group.MaDot
                && member.TrangThai == TrangThaiThanhVienNhom.DaVao)
            .Select(member => member.MaSinhVien)
            .Distinct()
            .ToListAsync(ct);
        var memberCount = GroupResearch.GroupMembership.Count(group.MaTruongNhom, activeMemberIds);
        var minimum = group.DotDangKy.CauHinhDot?.SoTVToiThieu;
        var reasons = new List<string>();
        if (group.MaDeTai is not null)
            reasons.Add("Nhóm đã được liên kết với một đề tài.");
        if (minimum is null)
            reasons.Add("Đợt chưa có cấu hình số thành viên tối thiểu.");
        else if (memberCount < minimum.Value)
            reasons.Add($"Nhóm hiện có {memberCount}/{minimum.Value} thành viên hợp lệ.");
        if (!IsRegistrationOpen(group.DotDangKy))
            reasons.Add("Đợt hiện không trong thời gian đăng ký đề tài.");

        return new StudentLeaderGroup(
            group.MaNhom,
            group.MaDot,
            group.DotDangKy.TenDot,
            group.MaDeTai,
            group.DeTai?.TenDeTai,
            group.DeTai?.TrangThai,
            memberCount,
            minimum,
            reasons.Count == 0,
            reasons);
    }

    private bool IsRegistrationOpen(DotDangKy period)
    {
        var milestone = period.MocThoiGians.FirstOrDefault(item => item.LoaiMoc == RegistrationMilestone);
        return TopicWindowPolicy.IsOpen(
            period.TrangThai,
            period.DaXoa,
            period.NgayBatDau,
            period.NgayKetThuc,
            milestone?.ThoiGianBatDau,
            milestone?.HanChot,
            milestone is not null,
            clock.GetUtcNow());
    }
}

public sealed record GroupEligibility(int MaNhom, int MaDot, int MaTruongNhom);
