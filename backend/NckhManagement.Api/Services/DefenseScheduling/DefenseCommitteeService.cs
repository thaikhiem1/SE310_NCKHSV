using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DefenseScheduling;

public sealed class DefenseCommitteeService(AppDbContext db, ScheduleConstraintChecker checker)
{
    public async Task<IReadOnlyList<CommitteeDto>> ListAsync(int roundId, CancellationToken ct)
    {
        await EnsureRoundAsync(roundId, ct);
        var councils = await db.HoiDongs.AsNoTracking().Where(x => x.MaDot == roundId)
            .OrderByDescending(x => x.NgayTao).Take(100).ToListAsync(ct);
        var ids = councils.Select(x => x.MaHoiDong).ToArray();
        var members = await db.ThanhVienHoiDongs.AsNoTracking().Where(x => ids.Contains(x.MaHoiDong))
            .Select(x => new { x.MaHoiDong, Item = new CommitteeMemberDto(
                x.MaGiangVien, x.GiangVien.MaSo, x.GiangVien.HoTen, x.LoaiVaiTro.ToString()) }).ToListAsync(ct);
        return councils.Select(x => new CommitteeDto(x.MaHoiDong, x.MaDot, x.TenHoiDong, x.TrangThai,
            x.NgayTao, members.Where(m => m.MaHoiDong == x.MaHoiDong).Select(m => m.Item).ToArray())).ToArray();
    }

    public async Task<CommitteeDto> CreateAsync(CreateCommitteeRequest request, int actorId,
        CancellationToken ct)
    {
        await EnsureRoundAsync(request.MaDot, ct);
        var name = ValidateName(request.TenHoiDong);
        var members = ValidateMembers(request.ThanhVien);
        await EnsureLecturersAsync(members, ct);
        var readiness = await ReadinessAsync(request.MaDot, members, ct: ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var council = new HoiDong
        {
            MaDot = request.MaDot, TenHoiDong = name, MaNguoiTao = actorId,
            TrangThai = readiness.SanSang ? "SanSang" : "Nhap", NgayTao = DateTimeOffset.UtcNow
        };
        db.HoiDongs.Add(council);
        foreach (var member in members)
            db.ThanhVienHoiDongs.Add(new ThanhVienHoiDong
            {
                HoiDong = council, MaGiangVien = member.MaGiangVien,
                LoaiVaiTro = member.Role
            });
        await db.SaveChangesAsync(ct);
        db.NhatKyHeThongs.Add(Audit(actorId, "ADD", "HoiDong", council.MaHoiDong, null,
            new { council.MaDot, council.TenHoiDong, members }, "Tạo Hội đồng."));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (await ListAsync(request.MaDot, ct)).Single(x => x.MaHoiDong == council.MaHoiDong);
    }

    public async Task<CommitteeDto> UpdateAsync(int councilId, UpdateCommitteeRequest request,
        int actorId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var council = await RequireAsync(councilId, ct);
        var name = ValidateName(request.TenHoiDong);
        var members = ValidateMembers(request.ThanhVien);
        await EnsureLecturersAsync(members, ct);
        var readiness = await ReadinessAsync(council.MaDot, members, ct: ct);
        var schedules = await db.LichBaoVes.AsNoTracking().Where(x => x.MaHoiDong == councilId &&
            x.TrangThai != "DaHuy").ToListAsync(ct);
        if (schedules.Count > 0 && !readiness.SanSang)
            throw new RegistrationProblem(422,
                $"Hội đồng đã có lịch nên không thể thiếu vị trí: {string.Join(", ", readiness.ViTriConThieu)}.");
        var proposedMemberIds = members.Select(x => x.MaGiangVien).ToArray();
        var conflicts = new List<ScheduleConflictDto>();
        foreach (var schedule in schedules)
            conflicts.AddRange(await checker.CheckAsync(councilId, schedule.MaDeTai,
                schedule.MaPhong, schedule.PhongBaoVe, schedule.ThoiGianBatDau,
                schedule.ThoiGianKetThuc, council.MaDot, schedule.MaLich,
                proposedMemberIds, ct));
        if (conflicts.Count > 0) throw new ScheduleConflictException(conflicts);
        var oldValue = new { council.TenHoiDong, council.TrangThai };
        db.ThanhVienHoiDongs.RemoveRange(
            await db.ThanhVienHoiDongs.Where(x => x.MaHoiDong == councilId).ToListAsync(ct));
        foreach (var member in members)
            db.ThanhVienHoiDongs.Add(new ThanhVienHoiDong
            {
                MaHoiDong = councilId, MaGiangVien = member.MaGiangVien, LoaiVaiTro = member.Role
            });
        council.TenHoiDong = name;
        council.TrangThai = schedules.Count > 0 ? "DaXepLich" :
            readiness.SanSang ? "SanSang" : "Nhap";
        db.NhatKyHeThongs.Add(Audit(actorId, "UPDATE", "HoiDong", councilId, oldValue,
            new { council.TenHoiDong, council.TrangThai, members }, "Cập nhật Hội đồng."));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (await ListAsync(council.MaDot, ct)).Single(x => x.MaHoiDong == councilId);
    }

    public async Task DeleteAsync(int councilId, int actorId, CancellationToken ct)
    {
        var council = await RequireAsync(councilId, ct);
        var hasSchedules = await db.LichBaoVes.AnyAsync(x => x.MaHoiDong == councilId &&
            x.TrangThai != "DaHuy", ct);
        if (!DefenseSchedulingPolicies.CanDeleteCommittee(hasSchedules))
            throw new RegistrationProblem(409, "Hội đồng đã có lịch bảo vệ, không thể xóa.");
        var before = new { council.MaHoiDong, council.MaDot, council.TenHoiDong };
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        db.ThanhVienHoiDongs.RemoveRange(
            await db.ThanhVienHoiDongs.Where(x => x.MaHoiDong == councilId).ToListAsync(ct));
        db.HoiDongs.Remove(council);
        db.NhatKyHeThongs.Add(Audit(actorId, "DELETE", "HoiDong", councilId, before, null, "Xóa Hội đồng."));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<CommitteeReadinessDto> GetReadinessAsync(int councilId, CancellationToken ct)
    {
        var council = await RequireAsync(councilId, ct);
        var members = await db.ThanhVienHoiDongs.AsNoTracking().Where(x => x.MaHoiDong == councilId)
            .Select(x => new ValidatedMember(x.MaGiangVien, x.LoaiVaiTro)).ToListAsync(ct);
        return await ReadinessAsync(council.MaDot, members, councilId, ct);
    }

    public async Task EnsureCouncilReadyForTopicAsync(int councilId, int topicId, int roundId,
        CancellationToken ct)
    {
        var council = await db.HoiDongs.AsNoTracking().SingleOrDefaultAsync(x => x.MaHoiDong == councilId, ct)
            ?? throw new RegistrationProblem(422, "Không tìm thấy Hội đồng.");
        if (council.MaDot != roundId)
            throw new RegistrationProblem(422, "Hội đồng không thuộc đợt của đề tài.");
        var members = await db.ThanhVienHoiDongs.AsNoTracking().Where(x => x.MaHoiDong == councilId)
            .Select(x => new ValidatedMember(x.MaGiangVien, x.LoaiVaiTro)).ToListAsync(ct);
        var readiness = await ReadinessAsync(roundId, members, councilId, ct);
        if (!readiness.SanSang)
            throw new RegistrationProblem(409,
                $"Hội đồng chưa sẵn sàng: {string.Join(", ", readiness.ViTriConThieu)}.");
        var supervisors = await db.VaiTroGiangViens.AsNoTracking().Where(x => x.MaDeTai == topicId &&
                x.NgayKetThuc == null && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)
            .Select(x => x.MaGiangVien).ToArrayAsync(ct);
        if (members.Any(x => supervisors.Contains(x.MaGiangVien)))
            throw new ScheduleConflictException(
                [new("GVHD_HOIDONG", supervisors.First(x => members.Any(m => m.MaGiangVien == x)),
                    null, null, "GVHD của đề tài không được tham gia Hội đồng.", topicId)]);
    }

    private async Task<CommitteeReadinessDto> ReadinessAsync(int roundId,
        IReadOnlyCollection<ValidatedMember> members, int councilId = 0, CancellationToken ct = default)
    {
        var minimum = await db.CauHinhDots.AsNoTracking().Where(x => x.MaDot == roundId)
            .Select(x => (int?)x.SoTVHoiDongToiThieu).SingleOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(409, "Đợt chưa có cấu hình số Ủy viên tối thiểu.");
        var missing = DefenseSchedulingPolicies.MissingCommitteePositions(minimum,
            members.Select(x => (x.MaGiangVien, x.Role)));
        return new(councilId, missing.Count == 0, missing);
    }

    private static List<ValidatedMember> ValidateMembers(
        IEnumerable<CommitteeMemberRequest>? requests)
    {
        var items = requests?.ToList() ?? [];
        if (items.Select(x => x.MaGiangVien).Any(x => x <= 0))
            throw new RegistrationProblem(422, "Mã giảng viên không hợp lệ.");
        if (items.Select(x => x.MaGiangVien).Distinct().Count() != items.Count)
            throw new RegistrationProblem(422, "Một giảng viên không được giữ hai vị trí trong cùng Hội đồng.");
        var result = new List<ValidatedMember>();
        foreach (var item in items)
        {
            if (!Enum.TryParse<LoaiVaiTroHoiDong>(item.LoaiVaiTro?.Trim(), true, out var role) ||
                !Enum.IsDefined(role))
                throw new RegistrationProblem(422, "Vai trò Hội đồng chỉ gồm ChuTich, ThuKy hoặc UyVien.");
            result.Add(new(item.MaGiangVien, role));
        }
        return result;
    }

    private async Task EnsureLecturersAsync(IReadOnlyCollection<ValidatedMember> members,
        CancellationToken ct)
    {
        var ids = members.Select(x => x.MaGiangVien).ToArray();
        var valid = await db.NguoiDungs.CountAsync(x => ids.Contains(x.MaNguoiDung) &&
            x.VaiTroHeThong == VaiTroHeThong.GiangVien && !x.DaKhoa && !x.DaXoa, ct);
        if (valid != ids.Length)
            throw new RegistrationProblem(422, "Danh sách có người dùng không phải Giảng viên đang hoạt động.");
    }

    private async Task EnsureRoundAsync(int roundId, CancellationToken ct)
    {
        if (!await db.DotDangKys.AnyAsync(x => x.MaDot == roundId && !x.DaXoa, ct))
            throw new RegistrationProblem(404, "Không tìm thấy đợt đăng ký.");
    }

    private async Task<HoiDong> RequireAsync(int id, CancellationToken ct) =>
        await db.HoiDongs.SingleOrDefaultAsync(x => x.MaHoiDong == id, ct)
        ?? throw new RegistrationProblem(404, "Không tìm thấy Hội đồng.");

    private static string ValidateName(string? name)
    {
        var value = name?.Trim() ?? "";
        if (value.Length is < 3 or > 150)
            throw new RegistrationProblem(422, "Tên Hội đồng phải từ 3–150 ký tự.");
        return value;
    }

    private static NhatKyHeThong Audit(int actorId, string action, string entity, long entityId,
        object? before, object? after, string reason) => new()
    {
        MaNguoiDung = actorId, HanhDong = action, LoaiThucThe = entity, MaThucThe = entityId,
        GiaTriCu = before is null ? null : JsonSerializer.Serialize(before),
        GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after), LyDo = reason,
        ThoiGian = DateTimeOffset.UtcNow
    };

    private sealed record ValidatedMember(int MaGiangVien, LoaiVaiTroHoiDong Role);
}
