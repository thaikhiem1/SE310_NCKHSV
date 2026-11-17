using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Models.DTOs.GroupResearch;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.DuplicateChecks;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.GroupResearch;

// UC-07/11/12/13. All writes with cross-row invariants use the same transaction advisory lock.
public sealed class GroupResearchService(
    AppDbContext db, IAcademicEligibilityAdapter academic, IDuplicateCheckService duplicates)
{
    private const string ProposalRequestType = "GVHDXacNhan";
    private const string FacultyDecisionRequestType = "KhoaDuyetDeTai";
    private const string MemberChangeType = "ThayDoiThanhVien";
    private const string LeaveType = "RoiNhom";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(310071112)", ct);
        return tx;
    }

    private async Task<NguoiDung> StudentAsync(int id, CancellationToken ct) =>
        await db.NguoiDungs.FirstOrDefaultAsync(x => x.MaNguoiDung == id &&
            x.VaiTroHeThong == VaiTroHeThong.SinhVien && !x.DaKhoa && !x.DaXoa, ct)
        ?? throw Problem(403, "Tài khoản không phải sinh viên đang hoạt động.");

    private async Task<NguoiDung> LecturerAsync(int id, CancellationToken ct) =>
        await db.NguoiDungs.FirstOrDefaultAsync(x => x.MaNguoiDung == id &&
            x.VaiTroHeThong == VaiTroHeThong.GiangVien && !x.DaKhoa && !x.DaXoa, ct)
        ?? throw Problem(422, "Giảng viên không tồn tại hoặc đã bị khóa.");

    private async Task<NguoiDung> FacultyAsync(int id, CancellationToken ct) =>
        await db.NguoiDungs.FirstOrDefaultAsync(x => x.MaNguoiDung == id &&
            x.VaiTroHeThong == VaiTroHeThong.Khoa && !x.DaKhoa && !x.DaXoa, ct)
        ?? throw Problem(403, "Tài khoản không phải bộ phận Khoa đang hoạt động.");

    private async Task<(DotDangKy Round, CauHinhDot Rules)> RulesAsync(int roundId, CancellationToken ct)
    {
        var round = await db.DotDangKys.FirstOrDefaultAsync(x => x.MaDot == roundId && !x.DaXoa, ct)
            ?? throw Problem(404, "Không tìm thấy đợt nghiên cứu.");
        var rules = await db.CauHinhDots.AsNoTracking().FirstOrDefaultAsync(x => x.MaDot == roundId, ct)
            ?? throw Problem(409, "Đợt chưa có cấu hình chính thức.");
        return (round, rules);
    }

    private async Task EnsureRegistrationWindowAsync(DotDangKy round, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        if (round.TrangThai != TrangThaiDotDangKy.DaKichHoat ||
            now < round.NgayBatDau || now > round.NgayKetThuc)
            throw Problem(409, "Đợt chưa kích hoạt hoặc đã hết thời gian hoạt động.");
        var milestone = await db.MocThoiGians.AsNoTracking()
            .Where(x => x.MaDot == round.MaDot && x.LoaiMoc == "DangKyDeTai")
            .Select(x => new { x.ThoiGianBatDau, x.HanChot }).FirstOrDefaultAsync(ct);
        if (milestone?.ThoiGianBatDau is null || now < milestone.ThoiGianBatDau || now > milestone.HanChot)
            throw Problem(409, "Chưa đến hoặc đã hết hạn đăng ký đề tài của đợt.");
    }

    public Task<StudentChoice[]> SearchStudentsAsync(string? query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2) return Task.FromResult(Array.Empty<StudentChoice>());
        var q = query.Trim();
        return db.NguoiDungs.AsNoTracking().Where(x => x.VaiTroHeThong == VaiTroHeThong.SinhVien &&
                !x.DaKhoa && !x.DaXoa && (x.MaSo.Contains(q) || x.HoTen.Contains(q)))
            .OrderBy(x => x.MaSo).Take(15)
            .Select(x => new StudentChoice(x.MaNguoiDung, x.MaSo, x.HoTen)).ToArrayAsync(ct);
    }

    public async Task<StudentEligibilityResult> EligibilityAsync(int roundId, int studentId, CancellationToken ct)
    {
        var (_, rules) = await RulesAsync(roundId, ct);
        var student = await StudentAsync(studentId, ct);
        var result = await academic.GetCreditsAsync(student, ct);
        var errors = new List<string>();
        if (result.Credits is null)
            errors.Add("Chưa có dữ liệu tín chỉ học vụ xác thực để kiểm tra điều kiện.");
        else if (result.Credits < rules.DieuKienTinChi)
            errors.Add($"Sinh viên có {result.Credits} tín chỉ; yêu cầu ít nhất {rules.DieuKienTinChi}.");
        if (await db.ThanhVienNhoms.AsNoTracking().AnyAsync(x => x.MaDot == roundId &&
            x.MaSinhVien == studentId && x.TrangThai == TrangThaiThanhVienNhom.DaVao && !x.NhomSinhVien.DaXoa, ct))
            errors.Add("Sinh viên đã tham gia một nhóm khác trong đợt này.");

        var round = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == roundId)
            .Select(x => new { x.ThuTuKichHoat }).FirstAsync(ct);
        var bans = await db.CamDangKys.AsNoTracking().Where(x => x.MaSinhVien == studentId &&
            x.TrangThai != TrangThaiCamDangKy.MienTru &&
            x.TrangThai != TrangThaiCamDangKy.HetHieuLuc &&
            x.MaDotBatDau != null)
            .Select(x => new
            {
                x.SoDotBiCam,
                x.DotBatDau!.ThuTuKichHoat,
                TenDot = x.DotPhatSinh.TenDot,
                x.DeTai.TenDeTai
            }).ToListAsync(ct);
        foreach (var ban in bans)
        {
            var sequence = round.ThuTuKichHoat;
            if (sequence is not null && ban.ThuTuKichHoat is { } first &&
                sequence >= first && (long)sequence.Value < (long)first + ban.SoDotBiCam)
                errors.Add($"Bị cấm đăng ký do đề tài '{ban.TenDeTai}' của đợt '{ban.TenDot}'.");
        }
        return new StudentEligibilityResult(studentId, errors.Count == 0, result.Credits,
            rules.DieuKienTinChi, result.Source, errors.ToArray());
    }

    private async Task EnsureEligibleAsync(int roundId, int studentId, CancellationToken ct)
    {
        var eligibility = await EligibilityAsync(roundId, studentId, ct);
        if (!eligibility.HopLe) throw Problem(422, string.Join(" ", eligibility.Loi));
    }

    private async Task<NhomSinhVien> GroupAsync(int groupId, CancellationToken ct) =>
        await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaNhom == groupId && !x.DaXoa, ct)
        ?? throw Problem(404, "Không tìm thấy nhóm.");

    private async Task<NhomSinhVien> OwnedGroupAsync(int groupId, int actor, CancellationToken ct)
    {
        var group = await GroupAsync(groupId, ct);
        if (group.MaTruongNhom != actor) throw Problem(403, "Chỉ chủ nhiệm nhóm được thực hiện thao tác này.");
        if (group.MaDeTai != null && await db.DeTais.AsNoTracking().AnyAsync(
            x => x.MaDeTai == group.MaDeTai && x.KhoaNhomVaGVHD, ct))
            throw Problem(409, "Thành phần nhóm đã khóa; phải gửi yêu cầu ngoại lệ cho Khoa.");
        return group;
    }

    private void Audit(int actor, string action, string entity, long id, object? previous = null, object? next = null, string? reason = null)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = entity == "DeTai" ? (int)id : null,
            HanhDong = action switch
            {
                "TaoNhom" or "MoiThanhVien" or "TaoDeXuat" or "GuiGVHDDuyet" or "YeuCauDoiNhom" => HanhDongNhatKy.Add,
                "XoaNhom" => HanhDongNhatKy.Delete,
                "NhanLoiMoi" or "GVHDChapNhan" or "KhoaDuyetDeTai" or "KhoaDuyetHangLoat" => HanhDongNhatKy.Approve,
                "TuChoiLoiMoi" or "GVHDTuChoi" or "KhoaTuChoiDeTai" => HanhDongNhatKy.Reject,
                _ => HanhDongNhatKy.Update
            },
            LoaiThucThe = entity,
            MaThucThe = id,
            GiaTriCu = previous is null ? null : JsonSerializer.Serialize(previous, Json),
            GiaTriMoi = JsonSerializer.Serialize(new { eventCode = action, payload = next }, Json),
            LyDo = reason is null ? action : $"{action}: {reason}",
            ThoiGian = DateTimeOffset.UtcNow
        });
    }

    private void Notify(int userId, string title, string content, string entity, int id)
    {
        db.ThongBaos.Add(new ThongBao
        {
            MaNguoiDung = userId,
            LoaiThongBao = "NghiepVuNghienCuu",
            KenhGui = KenhGuiThongBao.TrongHeThong,
            TieuDe = title,
            NoiDung = content,
            LoaiDoiTuong = entity,
            MaDoiTuong = id,
            TrangThaiGui = TrangThaiGuiThongBao.DaGui,
            DaDoc = false,
            NgayGui = DateTimeOffset.UtcNow,
            NgayTao = DateTimeOffset.UtcNow
        });
    }

    public Task<RoundChoice[]> AllRoundsAsync(CancellationToken ct) =>
        db.DotDangKys.AsNoTracking().Where(x => !x.DaXoa && x.CauHinhDot != null)
            .OrderByDescending(x => x.NgayBatDau)
            .Select(x => new RoundChoice(x.MaDot, x.TenDot, x.NgayBatDau, x.NgayKetThuc))
            .ToArrayAsync(ct);

    public Task<RoundChoice[]> ActiveRoundsAsync(CancellationToken ct) =>
        // An activated round remains the current round even outside its registration window.
        // Eligibility for creating groups/submitting topics is checked separately by EnsureRegistrationWindowAsync.
        db.DotDangKys.AsNoTracking().Where(x => !x.DaXoa && x.TrangThai == TrangThaiDotDangKy.DaKichHoat)
            .OrderByDescending(x => x.NgayBatDau)
            .Select(x => new RoundChoice(x.MaDot, x.TenDot, x.NgayBatDau, x.NgayKetThuc))
            .ToArrayAsync(ct);

    public async Task<GroupView[]> GroupsAsync(int actor, VaiTroHeThong role, int? roundId, CancellationToken ct)
    {
        var query = db.NhomSinhViens.AsNoTracking().Where(x => !x.DaXoa);
        if (roundId is not null) query = query.Where(x => x.MaDot == roundId);
        if (role == VaiTroHeThong.SinhVien)
            query = query.Where(x => x.MaTruongNhom == actor || x.ThanhVienNhoms.Any(m =>
                m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao));
        else if (role == VaiTroHeThong.GiangVien)
        {
            var pendingRequests = await db.YeuCaus.AsNoTracking().Where(x => x.LoaiYeuCau == ProposalRequestType)
                .OrderByDescending(x => x.NgayGui)
                .Select(x => new { x.MaDeTai, x.NoiDungDeXuat }).ToListAsync(ct);
            var pendingTopics = pendingRequests.GroupBy(x => x.MaDeTai)
                .Select(x => x.First()).Where(x => ReadSupervisor(x.NoiDungDeXuat) == actor)
                .Select(x => x.MaDeTai ?? 0).ToArray();
            query = query.Where(x => x.MaDeTai != null &&
                (pendingTopics.Contains(x.MaDeTai.Value) || db.VaiTroGiangViens.Any(v =>
                    v.MaDeTai == x.MaDeTai && v.MaGiangVien == actor && v.NgayKetThuc == null)));
        }
        var ids = await query.OrderByDescending(x => x.NgayTao).Select(x => x.MaNhom).Take(100).ToListAsync(ct);
        var views = new List<GroupView>();
        foreach (var id in ids) views.Add(await ViewAsync(id, ct));
        return views.ToArray();
    }

    public async Task<GroupView> ViewAsync(int groupId, CancellationToken ct)
    {
        var group = await db.NhomSinhViens.AsNoTracking()
            .Where(x => x.MaNhom == groupId && !x.DaXoa)
            .Select(x => new
            {
                x.MaNhom,
                x.MaDot,
                x.MaTruongNhom,
                x.MaDeTai,
                x.DaXoa,
                x.NgayTao,
                TenDot = x.DotDangKy.TenDot,
                TenTruongNhom = x.TruongNhom.HoTen,
                MaSoTruongNhom = x.TruongNhom.MaSo
            })
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy nhóm.");
        var rules = await db.CauHinhDots.AsNoTracking().Where(x => x.MaDot == group.MaDot)
            .Select(x => new { x.SoTVToiThieu, x.SoTVToiDa }).FirstOrDefaultAsync(ct)
            ?? throw Problem(409, "Thiếu cấu hình nhóm của đợt.");
        var members = await db.ThanhVienNhoms.AsNoTracking().Where(x => x.MaNhom == groupId &&
            (x.TrangThai == TrangThaiThanhVienNhom.DaVao || x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan))
            .OrderBy(x => x.NgayMoi)
            .Select(x => new GroupMemberView(x.MaThanhVien, x.MaSinhVien, x.SinhVien.HoTen,
                x.SinhVien.MaSo, x.TrangThai.ToString(), x.NgayMoi, x.NgayThamGia))
            .ToArrayAsync(ct);
        var joinedName = nameof(TrangThaiThanhVienNhom.DaVao);
        // Chủ nhiệm luôn là thành viên: nếu dữ liệu thiếu dòng "Đã tham gia" của chủ nhiệm thì thêm vào danh sách hiển thị.
        if (!members.Any(x => x.MaSinhVien == group.MaTruongNhom && x.TrangThai == joinedName))
            members = [new GroupMemberView(0, group.MaTruongNhom, group.TenTruongNhom, group.MaSoTruongNhom,
                joinedName, group.NgayTao, group.NgayTao), .. members];
        return new GroupView(group.MaNhom, group.MaDot, group.TenDot, group.MaTruongNhom,
            group.TenTruongNhom, group.MaDeTai, group.DaXoa,
            GroupMembership.Count(group.MaTruongNhom,
                members.Where(x => x.TrangThai == joinedName).Select(x => x.MaSinhVien)),
            rules.SoTVToiThieu, rules.SoTVToiDa, members);
    }

    public async Task<GroupView> CreateGroupAsync(CreateGroupRequest request, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        await StudentAsync(actor, ct);
        var (round, _) = await RulesAsync(request.MaDot, ct);
        await EnsureRegistrationWindowAsync(round, ct);
        await EnsureEligibleAsync(round.MaDot, actor, ct);
        var now = DateTimeOffset.UtcNow;
        var group = new NhomSinhVien { MaDot = round.MaDot, MaTruongNhom = actor, NgayTao = now };
        db.NhomSinhViens.Add(group);
        await db.SaveChangesAsync(ct);
        db.ThanhVienNhoms.Add(new ThanhVienNhom
        {
            MaNhom = group.MaNhom,
            MaDot = round.MaDot,
            MaSinhVien = actor,
            TrangThai = TrangThaiThanhVienNhom.DaVao,
            NgayMoi = now,
            NgayThamGia = now,
            MaNguoiMoi = actor
        });
        await ExpireOtherInvitesAsync(actor, round.MaDot, null, ct);
        Audit(actor, "TaoNhom", "NhomSinhVien", group.MaNhom, next: new { group.MaDot, group.MaTruongNhom });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ViewAsync(group.MaNhom, ct);
    }

    public async Task<InvitationView[]> InvitationsAsync(int actor, CancellationToken ct) =>
        await db.ThanhVienNhoms.AsNoTracking().Where(x => x.MaSinhVien == actor &&
            x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan && !x.NhomSinhVien.DaXoa &&
            !db.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.MaDot == x.MaDot &&
                m.TrangThai == TrangThaiThanhVienNhom.DaVao && !m.NhomSinhVien.DaXoa))
            .OrderByDescending(x => x.NgayMoi)
            .Select(x => new InvitationView(x.MaThanhVien, x.MaNhom, x.MaDot,
                x.NhomSinhVien.DotDangKy.TenDot, x.NguoiMoi!.HoTen, x.NgayMoi, x.TrangThai.ToString()))
            .ToArrayAsync(ct);

    // Resolve the student on the server: the client supplies only MSSV, never a trusted user ID.
    public async Task InviteByStudentCodeAsync(int groupId, string? studentCode, int actor, CancellationToken ct)
    {
        var code = studentCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 30)
            throw Problem(422, "Vui lòng nhập mã số sinh viên hợp lệ.");
        var studentId = await db.NguoiDungs.AsNoTracking()
            .Where(x => x.VaiTroHeThong == VaiTroHeThong.SinhVien && !x.DaKhoa && !x.DaXoa && x.MaSo == code)
            .Select(x => x.MaNguoiDung).FirstOrDefaultAsync(ct);
        if (studentId == 0) throw Problem(404, "Không tìm thấy sinh viên với mã số đã nhập.");
        await InviteAsync(groupId, new InviteMemberRequest(studentId), actor, ct);
    }

    public async Task InviteAsync(int groupId, InviteMemberRequest request, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var group = await OwnedGroupAsync(groupId, actor, ct);
        var (round, rules) = await RulesAsync(group.MaDot, ct);
        await EnsureRegistrationWindowAsync(round, ct);
        if (request.MaSinhVien == actor) throw Problem(422, "Chủ nhiệm đã là thành viên nhóm.");
        await EnsureEligibleAsync(group.MaDot, request.MaSinhVien, ct);
        var current = await db.ThanhVienNhoms.CountAsync(x => x.MaNhom == groupId &&
            (x.TrangThai == TrangThaiThanhVienNhom.DaVao ||
             x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan), ct);
        if (current >= rules.SoTVToiDa) throw Problem(409, "Nhóm đã đạt giới hạn thành viên (tính cả lời mời đang chờ).");
        if (await db.ThanhVienNhoms.AnyAsync(x => x.MaNhom == groupId && x.MaSinhVien == request.MaSinhVien &&
            (x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan || x.TrangThai == TrangThaiThanhVienNhom.DaVao), ct))
            throw Problem(409, "Sinh viên đã tham gia hoặc đã được mời vào nhóm.");
        var invitation = new ThanhVienNhom
        {
            MaDot = group.MaDot,
            MaNhom = groupId,
            MaSinhVien = request.MaSinhVien,
            MaNguoiMoi = actor,
            TrangThai = TrangThaiThanhVienNhom.ChoXacNhan,
            NgayMoi = DateTimeOffset.UtcNow
        };
        db.ThanhVienNhoms.Add(invitation);
        await db.SaveChangesAsync(ct);
        Audit(actor, "MoiThanhVien", "NhomSinhVien", groupId, next: new { request.MaSinhVien, invitation.MaThanhVien });
        Notify(request.MaSinhVien, "Lời mời tham gia nhóm nghiên cứu", "Bạn có một lời mời tham gia nhóm cần xác nhận.", "NhomSinhVien", groupId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    // Cancel a pending invitation without a faculty approval request. No member has joined yet.
    public async Task CancelPendingInvitationAsync(int groupId, int invitationId, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var group = await GroupAsync(groupId, ct);
        if (group.MaTruongNhom != actor)
            throw Problem(403, "Chỉ chủ nhiệm nhóm có quyền hủy lời mời.");

        var invitation = await db.ThanhVienNhoms.FirstOrDefaultAsync(x =>
            x.MaThanhVien == invitationId && x.MaNhom == groupId && x.MaDot == group.MaDot &&
            x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan, ct)
            ?? throw Problem(409, "Lời mời không còn ở trạng thái chờ xác nhận.");

        invitation.TrangThai = TrangThaiThanhVienNhom.TuChoi;
        invitation.NgayRoi = DateTimeOffset.UtcNow;
        Audit(actor, "HuyLoiMoi", "NhomSinhVien", groupId,
            previous: new { invitation.MaThanhVien, invitation.MaSinhVien, trangThai = "ChoXacNhan" },
            next: new { invitation.MaThanhVien, invitation.MaSinhVien, trangThai = "TuChoi" });
        Notify(invitation.MaSinhVien, "Lời mời nhóm đã được hủy",
            "Chủ nhiệm nhóm đã hủy lời mời tham gia nhóm nghiên cứu.", "NhomSinhVien", groupId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task ExpireOtherInvitesAsync(int actor, int roundId, int? keepInvitationId, CancellationToken ct)
    {
        var pending = await db.ThanhVienNhoms.Where(x => x.MaSinhVien == actor &&
            x.MaDot == roundId && (keepInvitationId == null || x.MaThanhVien != keepInvitationId) &&
            x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan).ToListAsync(ct);
        foreach (var item in pending)
        {
            item.TrangThai = TrangThaiThanhVienNhom.TuChoi;
            item.NgayRoi = DateTimeOffset.UtcNow;
            var leaderId = await db.NhomSinhViens.AsNoTracking()
                .Where(x => x.MaNhom == item.MaNhom && !x.DaXoa)
                .Select(x => (int?)x.MaTruongNhom).FirstOrDefaultAsync(ct);
            if (leaderId is int leader)
                Notify(leader, "Lời mời tham gia nhóm đã hết hiệu lực",
                    "Sinh viên đã tham gia nhóm khác trong cùng đợt.", "NhomSinhVien", item.MaNhom);
        }
    }

    public async Task DecideInvitationAsync(int invitationId, bool accept, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        await StudentAsync(actor, ct);
        var invite = await db.ThanhVienNhoms.FirstOrDefaultAsync(x => x.MaThanhVien == invitationId &&
            x.MaSinhVien == actor && x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan, ct)
            ?? throw Problem(404, "Lời mời không còn hiệu lực hoặc không thuộc tài khoản của bạn.");
        var group = await GroupAsync(invite.MaNhom, ct);
        if (accept)
        {
            if (group.MaDeTai != null && await db.DeTais.AnyAsync(x => x.MaDeTai == group.MaDeTai && x.KhoaNhomVaGVHD, ct))
                throw Problem(409, "Nhóm đã khóa thành viên.");
            var (round, rules) = await RulesAsync(group.MaDot, ct);
            await EnsureRegistrationWindowAsync(round, ct);
            await EnsureEligibleAsync(group.MaDot, actor, ct);
            var studentIds = await db.ThanhVienNhoms.Where(x => x.MaNhom == group.MaNhom &&
                x.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(x => x.MaSinhVien).Distinct().ToListAsync(ct);
            // A group leader counts once even when older group data has no member row for them.
            if (!studentIds.Contains(group.MaTruongNhom)) studentIds.Add(group.MaTruongNhom);
            var joined = studentIds.Count;
            if (joined >= rules.SoTVToiDa) throw Problem(409, "Nhóm đã đủ số thành viên.");
            invite.TrangThai = TrangThaiThanhVienNhom.DaVao;
            invite.NgayThamGia = DateTimeOffset.UtcNow;
            await ExpireOtherInvitesAsync(actor, group.MaDot, invite.MaThanhVien, ct);
        }
        else
        {
            invite.TrangThai = TrangThaiThanhVienNhom.TuChoi;
            invite.NgayRoi = DateTimeOffset.UtcNow;
        }
        Audit(actor, accept ? "NhanLoiMoi" : "TuChoiLoiMoi", "NhomSinhVien", group.MaNhom,
            next: new { invite.MaSinhVien, invite.MaThanhVien });
        Notify(group.MaTruongNhom, "Phản hồi lời mời nhóm", accept ? "Sinh viên đã chấp nhận lời mời." : "Sinh viên đã từ chối lời mời.", "NhomSinhVien", group.MaNhom);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task RequestChangeAsync(int groupId, string kind, int studentId, string reason, int actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw Problem(422, "Cần nêu lý do thay đổi.");
        await using var tx = await BeginAsync(ct);
        var group = await GroupAsync(groupId, ct);
        if (kind == LeaveType)
        {
            if (actor != studentId || !await db.ThanhVienNhoms.AnyAsync(x => x.MaNhom == groupId &&
                x.MaSinhVien == actor && x.TrangThai == TrangThaiThanhVienNhom.DaVao, ct))
                throw Problem(403, "Bạn không phải thành viên hiện tại của nhóm.");
        }
        else if (group.MaTruongNhom != actor)
            throw Problem(403, "Chỉ chủ nhiệm có thể đề nghị thay đổi thành viên/chủ nhiệm.");
        if (kind != LeaveType && !new[] { "DoiChuNhiem", "ThemThanhVien", "BoThanhVien" }.Contains(kind))
            throw Problem(422, "Loại thay đổi không hợp lệ.");
        if (kind == "ThemThanhVien") await EnsureEligibleAsync(group.MaDot, studentId, ct);
        if (kind == "BoThanhVien" || kind == "DoiChuNhiem")
        {
            if (kind == "BoThanhVien" && studentId == group.MaTruongNhom)
                throw Problem(422, "Không thể bỏ chủ nhiệm; cần thực hiện quy trình đổi chủ nhiệm.");
            if (!await db.ThanhVienNhoms.AsNoTracking().AnyAsync(x =>
                x.MaNhom == groupId && x.MaSinhVien == studentId &&
                x.TrangThai == TrangThaiThanhVienNhom.DaVao, ct))
                throw Problem(422, "Chỉ thành viên đã tham gia mới cần Khoa xét duyệt. Lời mời chờ xác nhận có thể hủy trực tiếp.");
        }
        // NoiDungDeXuat is mapped to PostgreSQL jsonb. Translating string.Contains()
        // here emits invalid `jsonb LIKE jsonb`, so parse the candidate JSON after projection.
        var pendingGroupRequests = await db.YeuCaus.AsNoTracking()
            .Where(x => x.MaDot == group.MaDot && x.LoaiYeuCau == MemberChangeType &&
                x.TrangThai == TrangThaiYeuCau.ChoDuyet && x.MaNguoiGui == actor &&
                x.NoiDungDeXuat != null)
            .Select(x => x.NoiDungDeXuat).ToArrayAsync(ct);
        if (pendingGroupRequests.Any(json => GroupResearchPolicy.RequestReferencesGroup(json, groupId)))
            throw Problem(409, "Bạn đã có yêu cầu thay đổi nhóm đang chờ xử lý.");
        var request = new YeuCau
        {
            LoaiYeuCau = MemberChangeType,
            MaDot = group.MaDot,
            MaDeTai = group.MaDeTai,
            MaNguoiGui = actor,
            LyDo = reason.Trim(),
            TrangThai = TrangThaiYeuCau.ChoDuyet,
            NoiDungDeXuat = JsonSerializer.Serialize(new { maNhom = groupId, loaiThayDoi = kind, maSinhVien = studentId }, Json),
            NgayGui = DateTimeOffset.UtcNow
        };
        db.YeuCaus.Add(request);
        Audit(actor, "YeuCauDoiNhom", "NhomSinhVien", groupId, next: new { kind, studentId }, reason: reason.Trim());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<GroupView> RemoveGroupAsync(int groupId, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var group = await OwnedGroupAsync(groupId, actor, ct);
        if (group.MaDeTai != null) throw Problem(409, "Nhóm đã có đề tài, không thể xóa trực tiếp.");
        group.DaXoa = true;
        var members = await db.ThanhVienNhoms.Where(x => x.MaNhom == groupId &&
            (x.TrangThai == TrangThaiThanhVienNhom.DaVao || x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan)).ToListAsync(ct);
        foreach (var m in members)
        {
            m.TrangThai = TrangThaiThanhVienNhom.DaRoi;
            m.NgayRoi = DateTimeOffset.UtcNow;
        }
        Audit(actor, "XoaNhom", "NhomSinhVien", groupId, next: new { group.DaXoa });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        // A removed group cannot be fetched through the ordinary read API.
        return new GroupView(groupId, group.MaDot, "", actor, "", null, true, 0, 0, 0, []);
    }

    public async Task<TopicHistoryView[]> HistoryAsync(int groupId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        await EnsureGroupReadAsync(groupId, actor, role, ct);
        return await db.NhatKyHeThongs.AsNoTracking().Where(x => x.LoaiThucThe == "NhomSinhVien" && x.MaThucThe == groupId)
            .OrderByDescending(x => x.ThoiGian).Take(100)
            .Select(x => new TopicHistoryView(x.ThoiGian, x.HanhDong, x.LyDo, x.GiaTriCu, x.GiaTriMoi,
                x.NguoiDung == null ? null : x.NguoiDung.HoTen))
            .ToArrayAsync(ct);
    }

    public async Task EnsureGroupReadAsync(int groupId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var group = await GroupAsync(groupId, ct);
        if (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin) return;
        if (role == VaiTroHeThong.SinhVien && (group.MaTruongNhom == actor ||
            await db.ThanhVienNhoms.AnyAsync(x => x.MaNhom == groupId && x.MaSinhVien == actor &&
                x.TrangThai == TrangThaiThanhVienNhom.DaVao, ct))) return;
        if (role == VaiTroHeThong.GiangVien && group.MaDeTai is { } topicId &&
            (await db.VaiTroGiangViens.AnyAsync(x => x.MaDeTai == topicId && x.MaGiangVien == actor && x.NgayKetThuc == null, ct) ||
             await db.DeTais.AnyAsync(x => x.MaDeTai == topicId && x.MaNguoiTao == actor, ct) ||
             (await PendingForTopicAsync(topicId, ct))?.MaGVHD == actor)) return;
        throw Problem(403, "Không có quyền xem thông tin nhóm.");
    }

    private sealed record SupervisorPayload(int MaGVHD);
    private static int ReadSupervisor(string? json)
    {
        try { return JsonSerializer.Deserialize<SupervisorPayload>(json ?? "{}", Json)?.MaGVHD ?? 0; }
        catch (JsonException) { return 0; }
    }
    private async Task<(YeuCau Request, int MaGVHD)?> PendingForTopicAsync(int topicId, CancellationToken ct)
    {
        var pending = await db.YeuCaus.Where(x => x.MaDeTai == topicId &&
            x.LoaiYeuCau == ProposalRequestType && x.TrangThai == TrangThaiYeuCau.ChoDuyet)
            .OrderByDescending(x => x.NgayGui).FirstOrDefaultAsync(ct);
        return pending is null ? null : (pending, ReadSupervisor(pending.NoiDungDeXuat));
    }

    /// <summary>
    /// Kiểm tra mọi thành viên của nhóm (kể cả chủ nhiệm) còn đủ tín chỉ và không bị cấm đăng ký. Dùng ở các đường đăng ký
    /// hoặc đề xuất đề tài, để thành viên mất điều kiện sau khi vào nhóm không bị bỏ sót.
    /// </summary>
    public async Task EnsureMembersEligibleAsync(int groupId, CancellationToken ct)
    {
        var group = await GroupAsync(groupId, ct);
        var memberIds = await db.ThanhVienNhoms.AsNoTracking()
            .Where(x => x.MaNhom == groupId && x.TrangThai == TrangThaiThanhVienNhom.DaVao)
            .Select(x => x.MaSinhVien).Distinct().ToListAsync(ct);
        if (!memberIds.Contains(group.MaTruongNhom)) memberIds.Add(group.MaTruongNhom);
        foreach (var studentId in memberIds)
        {
            var result = await EligibilityAsync(group.MaDot, studentId, ct);
            var student = await db.NguoiDungs.AsNoTracking().Where(x => x.MaNguoiDung == studentId)
                .Select(x => new { x.HoTen, x.MaSo }).FirstAsync(ct);
            if (result.SoTinChi is null || result.SoTinChi < result.TinChiYeuCau)
                throw Problem(422, $"Sinh viên {student.HoTen} ({student.MaSo}) chưa đủ tín chỉ để đăng ký đề tài (yêu cầu {result.TinChiYeuCau}).");
            if (result.Loi.Any(e => e.Contains("Bị cấm đăng ký", StringComparison.Ordinal)))
                throw Problem(422, $"Sinh viên {student.HoTen} ({student.MaSo}) đang bị cấm đăng ký đề tài. " + string.Join(" ", result.Loi.Where(e => e.Contains("Bị cấm đăng ký", StringComparison.Ordinal))));
        }
    }

    /// <summary>
    /// Dùng chung cho mọi đường giữ chỗ GVHD (đăng ký đề tài GV đăng, SV nộp đề xuất). Phải gọi trong một giao dịch:
    /// lấy cùng khóa tư vấn với các thao tác nhóm rồi mới đếm, để hai nhóm đăng ký cùng lúc không vượt hạn mức.
    /// </summary>
    public async Task EnsureSupervisorCapacityAsync(int lecturerId, int roundId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(310071112)", ct);
        var capacity = await CapacityAsync(lecturerId, roundId, ct);
        if (!GroupResearchPolicy.SupervisorHasCapacity(capacity.DaNhan, capacity.DangChoDuyet, capacity.GioiHan))
            throw Problem(409, "Giảng viên đã đạt giới hạn số đề tài hướng dẫn của đợt.");
    }

    public async Task<SupervisorCapacityView> CapacityAsync(int lecturerId, int roundId, CancellationToken ct)
    {
        var lecturer = await LecturerAsync(lecturerId, ct);
        var (_, rules) = await RulesAsync(roundId, ct);
        // A published, unclaimed topic does not consume a supervision slot.
        // Only a topic with an actual group AND accepted guidance is counted.
        var approved = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaGiangVien == lecturerId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
                x.NgayKetThuc == null && x.DeTai.MaDot == roundId &&
                !x.DeTai.DaHuy && !x.DeTai.DaLuuTru &&
                db.NhomSinhViens.Any(g => g.MaDeTai == x.MaDeTai && !g.DaXoa) &&
                x.DeTai.TrangThai != TrangThaiDeTai.NhapDeXuat && x.DeTai.TrangThai != TrangThaiDeTai.GVDang &&
                x.DeTai.TrangThai != TrangThaiDeTai.ChoGVHD && x.DeTai.TrangThai != TrangThaiDeTai.BiTuChoi &&
                x.DeTai.TrangThai != TrangThaiDeTai.Rut && x.DeTai.TrangThai != TrangThaiDeTai.DeCuongKhongDat)
            .Select(x => x.MaDeTai).Distinct().CountAsync(ct);
        // Giữ chỗ: đề tài đã có nhóm và đã có dòng GVHD nhưng GVHD chưa xác nhận (ChoGVHD).
        // Mọi đường (GV đăng + nhóm đăng ký, SV nộp đề xuất) đều tạo dòng GVHD lúc giữ chỗ nên chỉ cần đếm một nguồn.
        var reserved = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaGiangVien == lecturerId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
                x.NgayKetThuc == null && x.DeTai.MaDot == roundId && !x.DeTai.DaHuy &&
                x.DeTai.TrangThai == TrangThaiDeTai.ChoGVHD &&
                db.NhomSinhViens.Any(g => g.MaDeTai == x.MaDeTai && !g.DaXoa))
            .Select(x => x.MaDeTai).Distinct().CountAsync(ct);
        return new SupervisorCapacityView(lecturerId, lecturer.HoTen, roundId,
            rules.SoDeTaiToiDaGVHD, approved, reserved,
            Math.Max(0, rules.SoDeTaiToiDaGVHD - approved - reserved));
    }

    public async Task<SupervisorCapacityView[]> SupervisorsAsync(int roundId, CancellationToken ct)
    {
        await RulesAsync(roundId, ct);
        var lecturers = await db.NguoiDungs.AsNoTracking().Where(x => x.VaiTroHeThong == VaiTroHeThong.GiangVien &&
            !x.DaKhoa && !x.DaXoa).OrderBy(x => x.HoTen).Select(x => x.MaNguoiDung).Take(200).ToListAsync(ct);
        var result = new List<SupervisorCapacityView>();
        foreach (var id in lecturers) result.Add(await CapacityAsync(id, roundId, ct));
        return result.ToArray();
    }

    // A conservative, deterministic name-token overlap check. It is NOT a semantic plagiarism detector.
    private static string[] Tokens(string input)
    {
        var decomposed = input.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? (c == 'đ' ? 'd' : c) : ' ');
        }
        return Regex.Split(sb.ToString(), @"\s+").Where(x => x.Length > 0).Distinct().ToArray();
    }
    private static decimal Similarity(string a, string b)
    {
        var aa = Tokens(a).ToHashSet(); var bb = Tokens(b).ToHashSet();
        return aa.Count == 0 || bb.Count == 0 ? 0 : Math.Round(100m * aa.Intersect(bb).Count() / aa.Union(bb).Count(), 2);
    }
    private async Task<(decimal Percent, string? Topic)> SimilarAsync(int topicId, int roundId, string title, CancellationToken ct)
    {
        var others = await db.DeTais.AsNoTracking().Where(x => x.MaDeTai != topicId &&
            x.TrangThai != "Rut" && x.TrangThai != "TuChoi" &&
            (x.DaLuuTru || x.MaDot == roundId))
            .Select(x => new { x.TenDeTai }).Take(1000).ToListAsync(ct);
        var match = others.Select(x => new { x.TenDeTai, Score = Similarity(title, x.TenDeTai) })
            .OrderByDescending(x => x.Score).FirstOrDefault();
        return (match?.Score ?? 0, match?.TenDeTai);
    }

    public Task<PostedTopicView[]> PostedTopicsAsync(int? roundId, CancellationToken ct)
    {
        var query = db.DeTais.AsNoTracking().Where(x => x.NguonDeXuat == NguonDeXuat.GV_DeXuat &&
            !x.DaHuy && (x.TrangThai == "GVDang" || x.TrangThai == "ChoGVHD" ||
            x.TrangThai == "ChoKhoa" || x.TrangThai == "ChoNopDeCuong"));
        if (roundId.HasValue) query = query.Where(x => x.MaDot == roundId.Value);
        return query.OrderByDescending(x => x.NgayTao).Take(100)
            .Select(x => new PostedTopicView(x.MaDeTai, x.MaDot, x.TenDeTai, x.MoTa, x.MucTieu,
                x.MaNguoiTao, x.NguoiTao.HoTen)).ToArrayAsync(ct);
    }

    public async Task<ProposalView> RegisterPostedTopicAsync(int topicId, RegisterPostedTopicRequest request, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var group = await OwnedGroupAsync(request.MaNhom, actor, ct);
        if (group.MaDeTai != null) throw Problem(409, "Nhóm đã có đề tài.");
        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId &&
            x.MaDot == group.MaDot && x.NguonDeXuat == NguonDeXuat.GV_DeXuat && !x.DaHuy &&
            x.TrangThai == TrangThaiDeTai.GVDang, ct)
            ?? throw Problem(404, "Đề tài GV đăng không tồn tại hoặc không còn nhận đăng ký.");
        if (await db.NhomSinhViens.AnyAsync(x => x.MaDeTai == topicId && !x.DaXoa, ct))
            throw Problem(409, "Đề tài đã được nhóm khác đăng ký.");
        var (round, rules) = await RulesAsync(group.MaDot, ct);
        await EnsureRegistrationWindowAsync(round, ct);
        var members = GroupMembership.ValidMemberIds(group.MaTruongNhom,
            await db.ThanhVienNhoms.Where(x => x.MaNhom == group.MaNhom &&
                x.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(x => x.MaSinhVien).ToListAsync(ct));
        if (!GroupResearchPolicy.MembersValid(members.Count, rules.SoTVToiThieu, rules.SoTVToiDa))
            throw Problem(422, $"Nhóm phải có từ {rules.SoTVToiThieu} đến {rules.SoTVToiDa} thành viên (tính cả chủ nhiệm), hiện có {members.Count}.");
        foreach (var id in members)
        {
            var candidate = await EligibilityAsync(group.MaDot, id, ct);
            if (candidate.SoTinChi is null || candidate.SoTinChi < candidate.TinChiYeuCau ||
                candidate.Loi.Any(e => e.Contains("Bị cấm đăng ký", StringComparison.Ordinal)))
                throw Problem(422, $"Sinh viên #{id} không đủ điều kiện đăng ký đề tài.");
        }
        group.MaDeTai = topicId;
        topic.TrangThai = TrangThaiDeTai.ChoGVHD;
        topic.NgayCapNhat = DateTimeOffset.UtcNow;
        // Có nhóm đăng ký thì mới tạo dòng GVHD (giữ chỗ hạn mức). GV đăng đề tài chưa có dòng này.
        db.VaiTroGiangViens.Add(new VaiTroGiangVien
        {
            MaDeTai = topicId,
            MaGiangVien = topic.MaNguoiTao,
            LoaiVaiTro = LoaiVaiTroGiangVien.GVHD,
            GiaiDoanPhanCong = GiaiDoanPhanCong.HuongDan,
            MaNguoiPhanCong = actor,
            NgayPhanCong = DateTimeOffset.UtcNow
        });
        db.YeuCaus.Add(new YeuCau
        {
            MaDot = topic.MaDot,
            MaDeTai = topicId,
            MaNguoiGui = actor,
            LoaiYeuCau = ProposalRequestType,
            LyDo = "Đăng ký đề tài GV công bố",
            NoiDungDeXuat = JsonSerializer.Serialize(new SupervisorPayload(topic.MaNguoiTao), Json),
            TrangThai = TrangThaiYeuCau.ChoDuyet,
            NgayGui = DateTimeOffset.UtcNow
        });
        Audit(actor, "DangKyDeTaiGV", "DeTai", topicId,
            next: new { group.MaNhom, MaGiangVien = topic.MaNguoiTao });
        Notify(topic.MaNguoiTao, "Nhóm đăng ký đề tài", $"Có nhóm đăng ký đề tài '{topic.TenDeTai}' đang chờ duyệt.", "DeTai", topicId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ProposalAsync(topicId, actor, VaiTroHeThong.SinhVien, ct);
    }

    public async Task<ProposalView> CreateProposalAsync(CreateProposalRequest request, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var group = await OwnedGroupAsync(request.MaNhom, actor, ct);
        var (round, _) = await RulesAsync(group.MaDot, ct);
        await EnsureRegistrationWindowAsync(round, ct);
        if (group.MaDeTai != null) throw Problem(409, "Nhóm đã đăng ký một đề tài.");
        if (string.IsNullOrWhiteSpace(request.TenDeTai)) throw Problem(422, "Tên đề tài không được bỏ trống.");
        var now = DateTimeOffset.UtcNow;
        var topic = new DeTai
        {
            MaDot = group.MaDot,
            TenDeTai = request.TenDeTai.Trim(),
            MoTa = request.MoTa?.Trim(),
            MucTieu = request.MucTieu?.Trim(),
            NguonDeXuat = NguonDeXuat.SV_DeXuat,
            MaNguoiTao = actor,
            TrangThai = TrangThaiDeTai.NhapDeXuat,
            NgayTao = now,
            NgayCapNhat = now
        };
        db.DeTais.Add(topic);
        await db.SaveChangesAsync(ct);
        group.MaDeTai = topic.MaDeTai;
        db.PhienBanDeTais.Add(new PhienBanDeTai
        {
            MaDeTai = topic.MaDeTai,
            SoPhienBan = 1,
            TenDeTai = topic.TenDeTai,
            MoTa = topic.MoTa,
            MucTieu = topic.MucTieu,
            MaNguoiSua = actor,
            NgaySua = now
        });
        Audit(actor, "TaoDeXuat", "DeTai", topic.MaDeTai, next: new { topic.TenDeTai, group.MaNhom });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        // Supervisor is selected on submission so that an unfinished draft does not reserve capacity.
        return await ProposalAsync(topic.MaDeTai, actor, VaiTroHeThong.SinhVien, ct);
    }

    /// <summary>Giữ lại đường dẫn cũ; dùng chung thao tác "chọn đề tài khác".</summary>
    public Task CancelRejectedPostedRegistrationAsync(int topicId, int actor, CancellationToken ct) =>
        ReleaseTopicAsync(topicId, actor, ct);

    /// <summary>
    /// Nhóm trưởng bỏ đề tài hiện tại để chọn hướng khác (đăng ký đề tài giảng viên đăng hoặc tự đề xuất mới).
    /// Chỉ khi đề tài đã kết thúc (từ chối, rút) hoặc là bản nháp do SV tạo mà GVHD đã từ chối.
    /// Đề tài được giữ lại để xem lịch sử; bản nháp bị bỏ thì đánh dấu hủy.
    /// </summary>
    public async Task ReleaseTopicAsync(int topicId, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var (topic, group) = await OwnedProposalAsync(topicId, actor, ct);
        if (!GroupResearchPolicy.CanReleaseTopic(topic.NguonDeXuat.ToString(), topic.TrangThai))
            throw Problem(409, "Chỉ chọn đề tài khác được khi đề tài đã bị từ chối, đã rút hoặc là bản nháp bị GVHD từ chối.");
        var now = DateTimeOffset.UtcNow;
        var before = new { topic.TrangThai, group.MaNhom };
        group.MaDeTai = null;
        if (topic.TrangThai == TrangThaiDeTai.NhapDeXuat)
        {
            topic.DaHuy = true;
            topic.NgayHuy = now;
        }
        topic.NgayCapNhat = now;
        Audit(actor, "ChonDeTaiKhac", "DeTai", topicId, before, new { group.MaNhom, daHuy = topic.DaHuy });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<ProposalView> ReviseAsync(int topicId, ReviseProposalRequest request, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var (topic, _) = await OwnedProposalAsync(topicId, actor, ct);
        if (!GroupResearchPolicy.CanReviseProposal(topic.NguonDeXuat.ToString(), topic.TrangThai))
            throw Problem(409, "Chỉ được sửa đề tài do nhóm tự đề xuất và đang cho phép chỉnh sửa.");
        if (string.IsNullOrWhiteSpace(request.TenDeTai)) throw Problem(422, "Tên đề tài bắt buộc.");
        var before = new { topic.TenDeTai, topic.MoTa, topic.MucTieu };
        topic.TenDeTai = request.TenDeTai.Trim(); topic.MoTa = request.MoTa?.Trim();
        topic.MucTieu = request.MucTieu?.Trim(); topic.NgayCapNhat = DateTimeOffset.UtcNow;
        var last = await db.PhienBanDeTais.Where(x => x.MaDeTai == topicId)
            .MaxAsync(x => (int?)x.SoPhienBan, ct) ?? 0;
        var prevVersion = await db.PhienBanDeTais.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .OrderByDescending(x => x.SoPhienBan)
            .Select(x => new { x.TyLeTrungLapCaoNhat, x.ChiTietTrungLap, x.GiaiTrinhTrungLap, x.LyDoGVChapNhan })
            .FirstOrDefaultAsync(ct);
        db.PhienBanDeTais.Add(new PhienBanDeTai
        {
            MaDeTai = topicId,
            SoPhienBan = last + 1,
            TenDeTai = topic.TenDeTai,
            MoTa = topic.MoTa,
            MucTieu = topic.MucTieu,
            MaNguoiSua = actor,
            LyDoSua = request.LyDoSua?.Trim(),
            TyLeTrungLapCaoNhat = prevVersion?.TyLeTrungLapCaoNhat,
            ChiTietTrungLap = prevVersion?.ChiTietTrungLap,
            GiaiTrinhTrungLap = prevVersion?.GiaiTrinhTrungLap,
            LyDoGVChapNhan = prevVersion?.LyDoGVChapNhan,
            NgaySua = DateTimeOffset.UtcNow
        });
        Audit(actor, "SuaDeXuat", "DeTai", topicId, before,
            new { topic.TenDeTai, topic.MoTa, topic.MucTieu }, request.LyDoSua);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ProposalAsync(topicId, actor, VaiTroHeThong.SinhVien, ct);
    }

    private async Task<(DeTai Topic, NhomSinhVien Group)> OwnedProposalAsync(int topicId, int actor, CancellationToken ct)
    {
        var group = await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaDeTai == topicId &&
            x.MaTruongNhom == actor && !x.DaXoa, ct) ?? throw Problem(403, "Bạn không phải chủ nhiệm của đề xuất.");
        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct)
            ?? throw Problem(404, "Không tìm thấy đề xuất.");
        return (topic, group);
    }

    public async Task<ProposalView> SubmitAsync(int topicId, SubmitProposalRequest payload, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var (topic, group) = await OwnedProposalAsync(topicId, actor, ct);
        if (topic.NguonDeXuat != NguonDeXuat.SV_DeXuat || topic.DaHuy ||
            topic.TrangThai != TrangThaiDeTai.NhapDeXuat)
            throw Problem(409, "Chỉ có thể nộp đề xuất do sinh viên tự tạo và đang ở trạng thái nháp.");
        var (round, rules) = await RulesAsync(group.MaDot, ct);
        await EnsureRegistrationWindowAsync(round, ct);
        var joined = GroupMembership.ValidMemberIds(group.MaTruongNhom,
            await db.ThanhVienNhoms.Where(x => x.MaNhom == group.MaNhom &&
                x.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(x => x.MaSinhVien).ToListAsync(ct));
        if (!GroupResearchPolicy.MembersValid(joined.Count, rules.SoTVToiThieu, rules.SoTVToiDa))
            throw Problem(422, $"Nhóm phải có từ {rules.SoTVToiThieu} đến {rules.SoTVToiDa} thành viên (tính cả chủ nhiệm), hiện có {joined.Count}.");
        // Existing members must be rechecked at the moment of submission; temporarily ignore their own membership.
        foreach (var studentId in joined)
        {
            var snap = await academic.GetCreditsAsync(await StudentAsync(studentId, ct), ct);
            if (snap.Credits is null || snap.Credits < rules.DieuKienTinChi)
                throw Problem(422, $"Sinh viên #{studentId} chưa đủ/chưa được xác nhận tín chỉ.");
            var eligibility = await EligibilityAsync(group.MaDot, studentId, ct);
            if (eligibility.Loi.Any(e => e.Contains("Bị cấm đăng ký", StringComparison.Ordinal)))
                throw Problem(422, string.Join(" ", eligibility.Loi));
        }
        await LecturerAsync(payload.MaGVHD, ct);
        var capacity = await CapacityAsync(payload.MaGVHD, group.MaDot, ct);
        if (!GroupResearchPolicy.SupervisorHasCapacity(capacity.DaNhan, capacity.DangChoDuyet, capacity.GioiHan))
            throw Problem(409, "Giảng viên đã đạt giới hạn số đề tài hướng dẫn của đợt.");

        // Kiểm tra trùng lặp với các đề tài đang chạy song song trong đợt: Chặn thì dừng, Cảnh báo thì cần giải trình.
        var duplicate = await duplicates.CheckAsync(new DuplicateCheckInput(
            group.MaDot, topic.TenDeTai, topic.MoTa, topic.MucTieu, topic.MaDeTai,
            nameof(NguonDeXuat.SV_DeXuat)), ct);
        duplicates.Enforce(duplicate, payload.GiaiTrinhTrungLap);

        var previous = await db.YeuCaus.Where(x => x.MaDeTai == topicId &&
            x.LoaiYeuCau == ProposalRequestType && x.TrangThai == TrangThaiYeuCau.ChoDuyet).ToListAsync(ct);
        if (previous.Count > 0) throw Problem(409, "Đề xuất đã có yêu cầu GVHD đang chờ xử lý.");
        var now = DateTimeOffset.UtcNow;
        db.YeuCaus.Add(new YeuCau
        {
            LoaiYeuCau = ProposalRequestType,
            MaDeTai = topicId,
            MaDot = group.MaDot,
            MaNguoiGui = actor,
            LyDo = "Đề nghị hướng dẫn đề tài",
            TrangThai = TrangThaiYeuCau.ChoDuyet,
            NoiDungDeXuat = JsonSerializer.Serialize(new SupervisorPayload(payload.MaGVHD), Json),
            NgayGui = now
        });
        // Nộp đề xuất là lúc giữ chỗ GVHD: tạo dòng GVHD ngay, tính vào "đang chờ" của hạn mức.
        db.VaiTroGiangViens.Add(new VaiTroGiangVien
        {
            MaDeTai = topicId,
            MaGiangVien = payload.MaGVHD,
            LoaiVaiTro = LoaiVaiTroGiangVien.GVHD,
            GiaiDoanPhanCong = GiaiDoanPhanCong.HuongDan,
            MaNguoiPhanCong = actor,
            NgayPhanCong = now
        });
        var version = await db.PhienBanDeTais.OrderByDescending(x => x.SoPhienBan)
            .FirstAsync(x => x.MaDeTai == topicId, ct);
        var columns = duplicates.ToVersionColumns(duplicate, payload.GiaiTrinhTrungLap);
        version.TyLeTrungLapCaoNhat = columns.TyLeTrungLapCaoNhat;
        version.GiaiTrinhTrungLap = columns.GiaiTrinhTrungLap;
        version.ChiTietTrungLap = columns.ChiTietTrungLap;
        topic.TrangThai = TrangThaiDeTai.ChoGVHD;
        topic.NgayCapNhat = now;
        Audit(actor, "GuiGVHDDuyet", "DeTai", topicId,
            next: new { payload.MaGVHD, columns.TyLeTrungLapCaoNhat });
        Notify(payload.MaGVHD, "Đề tài cần xem xét", $"Bạn có đề xuất '{topic.TenDeTai}' chờ duyệt.", "DeTai", topicId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ProposalAsync(topicId, actor, VaiTroHeThong.SinhVien, ct);
    }

    public async Task<ProposalView> DecideSupervisorAsync(int topicId, SupervisorDecisionRequest request, int actor, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        await LecturerAsync(actor, ct);
        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct)
            ?? throw Problem(404, "Không tìm thấy đề xuất.");
        if (topic.TrangThai != TrangThaiDeTai.ChoGVHD || topic.DaHuy)
            throw Problem(409, "Đề xuất không ở trạng thái chờ GVHD duyệt.");
        // Dòng GVHD được tạo lúc giữ chỗ (nhóm đăng ký hoặc SV nộp đề xuất); chỉ GVHD đó mới được quyết định.
        var supervisorRow = await db.VaiTroGiangViens.FirstOrDefaultAsync(x => x.MaDeTai == topicId &&
            x.MaGiangVien == actor && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && x.NgayKetThuc == null, ct)
            ?? throw Problem(403, "Bạn không phải GVHD được mời duyệt đề xuất này.");
        var pending = await PendingForTopicAsync(topicId, ct);
        if (!request.ChapNhan && string.IsNullOrWhiteSpace(request.LyDo))
            throw Problem(422, "Từ chối đề xuất bắt buộc phải có lý do.");
        var group = await db.NhomSinhViens.FirstAsync(x => x.MaDeTai == topicId && !x.DaXoa, ct);
        var now = DateTimeOffset.UtcNow;
        if (request.ChapNhan)
        {
            // Dòng giữ chỗ của chính đề tài này đang nằm trong "đang chờ", nên chỉ cần bảo đảm tổng đã nhận + đang chờ không vượt.
            var capacity = await CapacityAsync(actor, topic.MaDot, ct);
            if (capacity.DaNhan + capacity.DangChoDuyet > capacity.GioiHan)
                throw Problem(409, "GVHD đã đạt giới hạn đề tài của đợt.");
            var studentIds = await db.ThanhVienNhoms.Where(x => x.MaNhom == group.MaNhom &&
                x.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(x => x.MaSinhVien).Distinct().ToListAsync(ct);
            // A group leader counts once even when older group data has no member row for them.
            studentIds = GroupMembership.ValidMemberIds(group.MaTruongNhom, studentIds).ToList();
            var (_, rules) = await RulesAsync(topic.MaDot, ct);
            if (!GroupResearchPolicy.MembersValid(studentIds.Count, rules.SoTVToiThieu, rules.SoTVToiDa))
                throw Problem(409, "Số thành viên nhóm không còn hợp lệ.");
            foreach (var studentId in studentIds)
            {
                var eligibility = await EligibilityAsync(group.MaDot, studentId, ct);
                if ((eligibility.SoTinChi is null || eligibility.SoTinChi < eligibility.TinChiYeuCau) ||
                    eligibility.Loi.Any(x => x.Contains("Bị cấm đăng ký", StringComparison.Ordinal)))
                    throw Problem(409, $"Thành viên #{studentId} không còn đủ điều kiện đăng ký.");
            }
            if (await db.VaiTroGiangViens.AnyAsync(x => x.MaDeTai == topicId &&
                x.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && x.MaGiangVien == actor && x.NgayKetThuc == null, ct))
                throw Problem(409, "GVHD không được đồng thời là GVPB của cùng đề tài.");
            var version = await db.PhienBanDeTais.OrderByDescending(x => x.SoPhienBan)
                .FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct);
            if (version?.TyLeTrungLapCaoNhat >= rules.NguongTrungLapCanhBao)
            {
                if (string.IsNullOrWhiteSpace(request.LyDo))
                    throw Problem(422, "Đề tài có cảnh báo tương đồng; GVHD phải ghi lý do chấp nhận.");
                version.LyDoGVChapNhan = request.LyDo.Trim();
            }
            topic.TrangThai = TrangThaiDeTai.ChoKhoa;
            topic.NgayGVHDXacNhan = now;
        }
        else
        {
            // GVHD từ chối: nhả chỗ hạn mức (kết thúc dòng GVHD).
            supervisorRow.NgayKetThuc = now;
            supervisorRow.LyDoThayDoi = $"GVHD từ chối: {request.LyDo!.Trim()}";
            if (topic.NguonDeXuat == NguonDeXuat.GV_DeXuat)
            {
                // Đề tài GV đăng được trả về danh mục để nhóm khác đăng ký; nhóm được giải phóng để chọn đề tài khác.
                group.MaDeTai = null;
                topic.TrangThai = TrangThaiDeTai.GVDang;
            }
            else
            {
                // GVHD không nhận hướng dẫn không có nghĩa đề tài bị bác: đưa về bản nháp (giữ nội dung và lịch sử)
                // để nhóm sửa nếu muốn, chọn GVHD khác rồi gửi lại. Nhóm cũng có thể hủy đề xuất để chọn hướng khác.
                topic.TrangThai = TrangThaiDeTai.NhapDeXuat;
            }
        }
        if (pending is { } legacyPending)
        {
            legacyPending.Request.TrangThai = request.ChapNhan ? TrangThaiYeuCau.DaDuyet : TrangThaiYeuCau.TuChoi;
            legacyPending.Request.MaNguoiDuyet = actor;
            legacyPending.Request.NgayDuyet = now;
            legacyPending.Request.GhiChuDuyet = request.LyDo?.Trim();
        }
        topic.NgayCapNhat = now;
        Audit(actor, request.ChapNhan ? "GVHDChapNhan" : "GVHDTuChoi", "DeTai", topicId,
            next: new { topic.TrangThai }, reason: request.LyDo);
        Notify(group.MaTruongNhom, "Kết quả xét duyệt GVHD",
            request.ChapNhan ? "GVHD đã chấp nhận. Đề tài đang chờ Khoa duyệt." :
                topic.NguonDeXuat == NguonDeXuat.GV_DeXuat
                    ? $"GVHD đã từ chối nhóm: {request.LyDo}. Bạn có thể đăng ký đề tài khác hoặc tự đề xuất."
                    : $"GVHD đã từ chối hướng dẫn: {request.LyDo}. Hãy chọn giảng viên khác và gửi lại, hoặc hủy đề xuất để chọn hướng khác.",
                "DeTai", topicId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ProposalAsync(topicId, actor, VaiTroHeThong.GiangVien, ct,
            releasedGroupId: topic.TrangThai == TrangThaiDeTai.GVDang ? group.MaNhom : null, skipAccessCheck: true);
    }

    public async Task<ProposalView> ResubmitToFacultyAsync(
        int topicId,
        ResubmitProposalRequest request,
        int actor,
        VaiTroHeThong role,
        CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (!GroupResearchPolicy.CanResubmitToFaculty(topic.TrangThai))
            throw Problem(409, "Chỉ đề tài đang ở trạng thái Khoa yêu cầu chỉnh sửa mới được nộp lại.");
        if (string.IsNullOrWhiteSpace(request.TenDeTai))
            throw Problem(422, "Tên đề tài không được bỏ trống.");

        var group = await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaDeTai == topicId && !x.DaXoa, ct)
            ?? throw Problem(404, "Đề tài chưa gắn với nhóm nghiên cứu.");
        var activeSupervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaDeTai == topicId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && x.NgayKetThuc == null)
            .Select(x => x.MaGiangVien)
            .FirstOrDefaultAsync(ct);

        if (role == VaiTroHeThong.SinhVien)
        {
            await StudentAsync(actor, ct);
            if (group.MaTruongNhom != actor)
                throw Problem(403, "Chỉ chủ nhiệm nhóm được chỉnh sửa và nộp lại đề tài cho Khoa.");
        }
        else if (role == VaiTroHeThong.GiangVien)
        {
            await LecturerAsync(actor, ct);
            if (activeSupervisorId != actor)
                throw Problem(403, "Chỉ GVHD đang phụ trách đề tài mới được chỉnh sửa và nộp lại cho Khoa.");
        }
        else
        {
            throw Problem(403, "Không có quyền nộp lại đề tài.");
        }

        var (_, rules) = await RulesAsync(topic.MaDot, ct);
        var joined = GroupMembership.ValidMemberIds(group.MaTruongNhom,
            await db.ThanhVienNhoms
                .Where(x => x.MaNhom == group.MaNhom && x.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(x => x.MaSinhVien)
                .ToListAsync(ct));
        if (!GroupResearchPolicy.MembersValid(joined.Count, rules.SoTVToiThieu, rules.SoTVToiDa))
            throw Problem(422, $"Nhóm phải có từ {rules.SoTVToiThieu} đến {rules.SoTVToiDa} thành viên (tính cả chủ nhiệm), hiện có {joined.Count}.");
        foreach (var studentId in joined)
        {
            var eligibility = await EligibilityAsync(group.MaDot, studentId, ct);
            if ((eligibility.SoTinChi is null || eligibility.SoTinChi < eligibility.TinChiYeuCau) ||
                eligibility.Loi.Any(e => e.Contains("Bị cấm đăng ký", StringComparison.Ordinal)))
                throw Problem(422, $"Sinh viên #{studentId} không còn đủ điều kiện đăng ký.");
        }

        var newTitle = request.TenDeTai.Trim();

        var prevVersion = await db.PhienBanDeTais.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .OrderByDescending(x => x.SoPhienBan)
            .Select(x => new { x.GiaiTrinhTrungLap, x.LyDoGVChapNhan })
            .FirstOrDefaultAsync(ct);
        var effectiveExplanation = string.IsNullOrWhiteSpace(request.GiaiTrinhTrungLap)
            ? prevVersion?.GiaiTrinhTrungLap
            : request.GiaiTrinhTrungLap.Trim();
        var duplicate = await duplicates.CheckAsync(new DuplicateCheckInput(
            topic.MaDot, newTitle, request.MoTa?.Trim(), request.MucTieu?.Trim(), topic.MaDeTai,
            topic.NguonDeXuat.ToString()), ct);
        duplicates.Enforce(duplicate, effectiveExplanation);
        var columns = duplicates.ToVersionColumns(duplicate, effectiveExplanation);

        var now = DateTimeOffset.UtcNow;
        var before = new { topic.TenDeTai, topic.MoTa, topic.MucTieu, topic.TrangThai };
        topic.TenDeTai = newTitle;
        topic.MoTa = request.MoTa?.Trim();
        topic.MucTieu = request.MucTieu?.Trim();
        topic.TrangThai = TrangThaiDeTai.ChoKhoa;
        topic.NgayCapNhat = now;

        var last = await db.PhienBanDeTais.Where(x => x.MaDeTai == topicId)
            .MaxAsync(x => (int?)x.SoPhienBan, ct) ?? 0;
        var revisionReason = string.IsNullOrWhiteSpace(request.LyDoSua)
            ? "Chỉnh sửa và nộp lại theo yêu cầu của Khoa"
            : request.LyDoSua.Trim();

        db.PhienBanDeTais.Add(new PhienBanDeTai
        {
            MaDeTai = topicId,
            SoPhienBan = last + 1,
            TenDeTai = topic.TenDeTai,
            MoTa = topic.MoTa,
            MucTieu = topic.MucTieu,
            MaNguoiSua = actor,
            LyDoSua = revisionReason,
            TyLeTrungLapCaoNhat = columns.TyLeTrungLapCaoNhat,
            ChiTietTrungLap = columns.ChiTietTrungLap,
            GiaiTrinhTrungLap = columns.GiaiTrinhTrungLap,
            LyDoGVChapNhan = prevVersion?.LyDoGVChapNhan,
            NgaySua = now
        });

        Audit(actor, "NopLaiKhoaDuyet", "DeTai", topicId, before,
            new { topic.TenDeTai, topic.MoTa, topic.MucTieu, topic.TrangThai, columns.TyLeTrungLapCaoNhat }, revisionReason);

        if (role == VaiTroHeThong.SinhVien && activeSupervisorId != 0)
            Notify(activeSupervisorId, "Nhóm đã nộp lại đề tài cho Khoa",
                $"Đề tài '{topic.TenDeTai}' đã được cập nhật và gửi lại chờ Khoa duyệt.", "DeTai", topicId);
        else if (role == VaiTroHeThong.GiangVien)
            Notify(group.MaTruongNhom, "GVHD đã nộp lại đề tài cho Khoa",
                $"GVHD đã cập nhật đề tài '{topic.TenDeTai}' và gửi lại chờ Khoa duyệt.", "DeTai", topicId);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ProposalAsync(topicId, actor, role, ct);
    }

    public async Task<ProposalView> DecideFacultyAsync(
        int topicId,
        FacultyDecisionRequest request,
        int actor,
        CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        await FacultyAsync(actor, ct);
        await ApplyFacultyDecisionCoreAsync(topicId, request, actor, isBatch: false, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ProposalAsync(topicId, actor, VaiTroHeThong.Khoa, ct);
    }

    public async Task<ProposalView[]> BatchApproveFacultyAsync(
        FacultyBatchApproveRequest request,
        int actor,
        CancellationToken ct)
    {
        var ids = (request.MaDeTais ?? [])
            .Where(x => x > 0)
            .Distinct()
            .ToArray();
        if (ids.Length == 0)
            throw Problem(422, "Vui lòng chọn ít nhất một đề tài để duyệt hàng loạt.");

        await FacultyAsync(actor, ct);
        var decisionRequest = new FacultyDecisionRequest(GroupResearchPolicy.FacultyApprove, request.GhiChu);
        var approvedIds = new List<int>(ids.Length);

        foreach (var topicId in ids)
        {
            await using var tx = await BeginAsync(ct);
            try
            {
                await ApplyFacultyDecisionCoreAsync(topicId, decisionRequest, actor, isBatch: true, ct);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                approvedIds.Add(topicId);
            }
            catch (RegistrationProblem)
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();
            }
        }

        var result = new List<ProposalView>(approvedIds.Count);
        foreach (var topicId in approvedIds)
            result.Add(await ProposalAsync(topicId, actor, VaiTroHeThong.Khoa, ct));
        return result.ToArray();
    }

    private async Task ApplyFacultyDecisionCoreAsync(
        int topicId,
        FacultyDecisionRequest request,
        int actor,
        bool isBatch,
        CancellationToken ct)
    {
        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct)
            ?? throw Problem(404, $"Không tìm thấy đề tài #{topicId}.");
        var decision = request.KetQua?.Trim() ?? "";
        if (!GroupResearchPolicy.IsValidFacultyDecision(decision))
            throw Problem(422, "Kết quả xét duyệt của Khoa không hợp lệ (chỉ nhận Duyet, YeuCauSua, TuChoi).");
        if (!GroupResearchPolicy.CanFacultyDecide(topic.TrangThai, decision))
            throw Problem(409, $"Đề tài #{topicId} không ở trạng thái chờ Khoa duyệt (hiện tại: {topic.TrangThai}).");
        if (GroupResearchPolicy.FacultyDecisionNeedsReason(decision) && string.IsNullOrWhiteSpace(request.LyDo))
            throw Problem(422, "Yêu cầu chỉnh sửa hoặc từ chối đề tài bắt buộc phải nhập lý do.");

        var group = await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaDeTai == topicId && !x.DaXoa, ct)
            ?? throw Problem(409, $"Đề tài #{topicId} chưa gắn với nhóm nghiên cứu hợp lệ.");
        var activeSupervisor = await db.VaiTroGiangViens.FirstOrDefaultAsync(x =>
            x.MaDeTai == topicId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && x.NgayKetThuc == null, ct);

        if (decision == GroupResearchPolicy.FacultyApprove)
        {
            if (activeSupervisor is null)
                throw Problem(409, $"Đề tài #{topicId} chưa có GVHD xác nhận hướng dẫn.");
            var (_, rules) = await RulesAsync(topic.MaDot, ct);
            var studentIds = await db.ThanhVienNhoms
                .Where(x => x.MaNhom == group.MaNhom && x.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(x => x.MaSinhVien).Distinct()
                .ToListAsync(ct);
            studentIds = GroupMembership.ValidMemberIds(group.MaTruongNhom, studentIds).ToList();
            if (!GroupResearchPolicy.MembersValid(studentIds.Count, rules.SoTVToiThieu, rules.SoTVToiDa))
                throw Problem(409, $"Nhóm của đề tài #{topicId} không đủ hoặc vượt số lượng thành viên quy định ({rules.SoTVToiThieu}-{rules.SoTVToiDa}).");
            foreach (var studentId in studentIds)
            {
                var eligibility = await EligibilityAsync(group.MaDot, studentId, ct);
                if ((eligibility.SoTinChi is null || eligibility.SoTinChi < eligibility.TinChiYeuCau) ||
                    eligibility.Loi.Any(x => x.Contains("Bị cấm đăng ký", StringComparison.Ordinal)))
                    throw Problem(409, $"Thành viên #{studentId} của đề tài #{topicId} không còn đủ điều kiện đăng ký.");
            }

            var capacity = await CapacityAsync(activeSupervisor.MaGiangVien, topic.MaDot, ct);
            if (capacity.DaNhan > rules.SoDeTaiToiDaGVHD)
                throw Problem(409, $"GVHD của đề tài #{topicId} đang vượt giới hạn hướng dẫn ({capacity.DaNhan}/{rules.SoDeTaiToiDaGVHD}).");

            if (await db.VaiTroGiangViens.AnyAsync(x =>
                x.MaDeTai == topicId &&
                x.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB &&
                x.MaGiangVien == activeSupervisor.MaGiangVien &&
                x.NgayKetThuc == null, ct))
                throw Problem(409, $"GVHD của đề tài #{topicId} không được đồng thời là GVPB.");
        }

        var now = DateTimeOffset.UtcNow;
        var before = new { topic.TrangThai, topic.KhoaNhomVaGVHD, topic.KhoaTenDeTai, topic.DaLuuTru };
        var outcome = GroupResearchPolicy.ResolveFacultyDecisionOutcome(decision);
        topic.TrangThai = outcome.NextStatus;
        topic.KhoaNhomVaGVHD = outcome.LockGroupAndSupervisor;
        topic.KhoaTenDeTai = outcome.LockTopicTitle;
        if (outcome.ArchiveRejected)
        {
            topic.DaLuuTru = true;
            topic.NgayLuuTru = now;
            if (activeSupervisor is not null)
            {
                activeSupervisor.NgayKetThuc = now;
                activeSupervisor.LyDoThayDoi = string.IsNullOrWhiteSpace(request.LyDo)
                    ? "Khoa từ chối đề tài"
                    : $"Khoa từ chối đề tài: {request.LyDo.Trim()}";
            }
        }
        topic.NgayCapNhat = now;

        if (decision == GroupResearchPolicy.FacultyApprove)
        {
            if (!await db.TaiLieus.AnyAsync(x => x.MaDeTai == topicId, ct))
            {
                db.TaiLieus.Add(new TaiLieu
                {
                    MaDeTai = topicId,
                    MaNguoiNop = actor,
                    LoaiTaiLieu = "KhongGianTaiLieu",
                    KieuNguon = KieuNguonTaiLieu.LienKet,
                    DuongDan = $"/topics/{topicId}/documents",
                    PhienBan = 1,
                    TrangThai = "DaKhoiTao",
                    QuaHan = false,
                    Snapshot = JsonSerializer.Serialize(new { workspaceInitialized = true, initializedBy = actor, initializedAt = now }, Json),
                    GhiChu = "Khởi tạo không gian tài liệu khi Khoa phê duyệt đề tài chính thức.",
                    NgayNop = now
                });
            }
            if (!await db.BinhLuans.AnyAsync(x => x.MaDeTai == topicId, ct))
            {
                db.BinhLuans.Add(new BinhLuan
                {
                    MaDeTai = topicId,
                    MaNguoiViet = actor,
                    NoiDung = "Hệ thống đã khởi tạo không gian tài liệu và thảo luận cho đề tài sau khi Khoa phê duyệt chính thức.",
                    DaAn = false,
                    NgayTao = now
                });
            }
        }

        var note = string.IsNullOrWhiteSpace(request.LyDo) ? null : request.LyDo.Trim();
        db.YeuCaus.Add(new YeuCau
        {
            MaDot = topic.MaDot,
            MaDeTai = topicId,
            MaNguoiGui = group.MaTruongNhom,
            LoaiYeuCau = FacultyDecisionRequestType,
            LyDo = decision switch
            {
                GroupResearchPolicy.FacultyApprove => "Khoa phê duyệt đề tài chính thức",
                GroupResearchPolicy.FacultyRequestRevision => note ?? "Khoa yêu cầu chỉnh sửa đề tài",
                _ => note ?? "Khoa từ chối đề tài"
            },
            NoiDungDeXuat = JsonSerializer.Serialize(new
            {
                ketQua = decision,
                lyDo = note,
                khoaNhomVaGVHD = topic.KhoaNhomVaGVHD,
                khoaTenDeTai = topic.KhoaTenDeTai,
                daLuuTru = topic.DaLuuTru,
                duyetHangLoat = isBatch
            }, Json),
            TrangThai = decision == GroupResearchPolicy.FacultyApprove ? TrangThaiYeuCau.DaDuyet : TrangThaiYeuCau.TuChoi,
            MaNguoiDuyet = actor,
            NgayGui = now,
            NgayDuyet = now,
            GhiChuDuyet = note
        });

        var actionCode = decision switch
        {
            GroupResearchPolicy.FacultyApprove => isBatch ? "KhoaDuyetHangLoat" : "KhoaDuyetDeTai",
            GroupResearchPolicy.FacultyRequestRevision => "KhoaYeuCauSua",
            _ => "KhoaTuChoiDeTai"
        };
        Audit(actor, actionCode, "DeTai", topicId, before,
            new { topic.TrangThai, topic.KhoaNhomVaGVHD, topic.KhoaTenDeTai, topic.DaLuuTru }, note);

        var notifyTitle = decision switch
        {
            GroupResearchPolicy.FacultyApprove => "Đề tài đã được Khoa phê duyệt chính thức",
            GroupResearchPolicy.FacultyRequestRevision => "Khoa yêu cầu chỉnh sửa đề tài",
            _ => "Khoa đã từ chối đề tài"
        };
        var notifyContent = decision switch
        {
            GroupResearchPolicy.FacultyApprove => $"Đề tài '{topic.TenDeTai}' đã được Khoa duyệt chính thức. Nhóm và GVHD đã được khóa.",
            GroupResearchPolicy.FacultyRequestRevision => $"Khoa yêu cầu chỉnh sửa đề tài '{topic.TenDeTai}': {note}",
            _ => $"Đề tài '{topic.TenDeTai}' đã bị Khoa từ chối và lưu trữ: {note}"
        };
        Notify(group.MaTruongNhom, notifyTitle, notifyContent, "DeTai", topicId);
        if (activeSupervisor is not null)
            Notify(activeSupervisor.MaGiangVien, notifyTitle, notifyContent, "DeTai", topicId);
    }

    public async Task<ProposalView[]> ProposalsAsync(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var query = db.DeTais.AsNoTracking().Where(x =>
            db.NhomSinhViens.Any(g => g.MaDeTai == x.MaDeTai && !g.DaXoa));
        if (role == VaiTroHeThong.SinhVien)
            query = query.Where(x => x.MaNguoiTao == actor || db.NhomSinhViens.Any(g => g.MaDeTai == x.MaDeTai &&
                g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)));
        if (role == VaiTroHeThong.GiangVien)
        {
            // Chỉ đề tài mà giảng viên đang là GVHD (dòng phân công còn hiệu lực). GVHD đã bị thay hoặc từ chối
            // không còn thấy đề tài trong danh sách xét duyệt. Người đăng gốc xem ở màn "Đề tài tôi đăng".
            query = query.Where(x => db.VaiTroGiangViens.Any(v => v.MaDeTai == x.MaDeTai &&
                v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null));
        }
        var topicIds = await query.OrderByDescending(x => x.NgayTao).Select(x => x.MaDeTai).Take(100).ToListAsync(ct);
        var result = new List<ProposalView>();
        foreach (var id in topicIds) result.Add(await ProposalAsync(id, actor, role, ct));
        return result.ToArray();
    }

    public async Task<ProposalView> ProposalAsync(
        int topicId, int actor, VaiTroHeThong role, CancellationToken ct, int? releasedGroupId = null,
        bool skipAccessCheck = false)
    {
        var topic = await db.DeTais.AsNoTracking().Where(x => x.MaDeTai == topicId)
            .Select(x => new
            {
                x.MaDeTai,
                x.MaDot,
                x.TenDeTai,
                x.MoTa,
                x.MucTieu,
                x.TrangThai,
                x.NguonDeXuat,
                x.MaNguoiTao,
                x.NgayTao,
                x.KhoaNhomVaGVHD,
                x.KhoaTenDeTai,
                x.DaLuuTru
            })
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy đề xuất.");
        var group = await db.NhomSinhViens.AsNoTracking().Where(x => x.MaDeTai == topicId)
            .Select(x => new { x.MaNhom, x.MaTruongNhom }).FirstOrDefaultAsync(ct);
        // Sau khi GVHD từ chối đề tài GV đăng, nhóm đã được giải phóng; vẫn trả kết quả cho GVHD qua nhóm vừa rời đề tài.
        if (group is null && releasedGroupId is { } releasedId)
            group = await db.NhomSinhViens.AsNoTracking().Where(x => x.MaNhom == releasedId)
                .Select(x => new { x.MaNhom, x.MaTruongNhom }).FirstOrDefaultAsync(ct);
        if (group is null) throw Problem(404, "Đề tài chưa gắn với nhóm nghiên cứu.");
        var requests = await db.YeuCaus.AsNoTracking().Where(x => x.MaDeTai == topicId &&
            x.LoaiYeuCau == ProposalRequestType).OrderByDescending(x => x.NgayGui)
            .Select(x => new { x.MaYeuCau, x.NoiDungDeXuat }).ToListAsync(ct);
        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaDeTai == topicId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)
            .OrderByDescending(x => x.NgayKetThuc == null)
            .ThenByDescending(x => x.NgayPhanCong)
            .Select(x => x.MaGiangVien)
            .FirstOrDefaultAsync(ct);
        if (supervisorId == 0)
            supervisorId = requests.Select(x => ReadSupervisor(x.NoiDungDeXuat)).FirstOrDefault(x => x != 0);
        // Bản nháp (kể cả sau khi GVHD từ chối) chưa có GVHD: không hiện giảng viên đã từ chối như GVHD hiện tại.
        if (topic.TrangThai == TrangThaiDeTai.NhapDeXuat) supervisorId = 0;
        // skipAccessCheck chỉ dùng ngay sau khi người thao tác đã được kiểm quyền và vừa đổi chính phân công của mình
        // (ví dụ GVHD từ chối làm dòng phân công kết thúc), để vẫn trả kết quả cho họ.
        if (!skipAccessCheck && role == VaiTroHeThong.SinhVien && topic.MaNguoiTao != actor &&
            !await db.ThanhVienNhoms.AnyAsync(x => x.MaNhom == group.MaNhom && x.MaSinhVien == actor &&
                x.TrangThai == TrangThaiThanhVienNhom.DaVao, ct)) throw Problem(403, "Không có quyền xem đề xuất.");
        if (!skipAccessCheck && role == VaiTroHeThong.GiangVien && topic.MaNguoiTao != actor &&
            !await db.VaiTroGiangViens.AnyAsync(x => x.MaDeTai == topicId && x.MaGiangVien == actor &&
                x.NgayKetThuc == null, ct))
            throw Problem(403, "Không được phân công đề tài này.");
        var name = supervisorId == 0 ? "Chưa chọn" : await db.NguoiDungs.AsNoTracking().Where(x => x.MaNguoiDung == supervisorId)
            .Select(x => x.HoTen).FirstOrDefaultAsync(ct) ?? "Không còn tài khoản";
        var latestVersion = await db.PhienBanDeTais.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .OrderByDescending(x => x.SoPhienBan)
            .Select(x => new { x.SoPhienBan, x.TyLeTrungLapCaoNhat, x.GiaiTrinhTrungLap, x.LyDoGVChapNhan })
            .FirstOrDefaultAsync(ct);
        var latestNote = await db.YeuCaus.AsNoTracking()
            .Where(x => x.MaDeTai == topicId &&
                (x.LoaiYeuCau == FacultyDecisionRequestType || x.LoaiYeuCau == ProposalRequestType) &&
                x.GhiChuDuyet != null && x.GhiChuDuyet != "")
            .OrderByDescending(x => x.NgayDuyet ?? x.NgayGui)
            .Select(x => x.GhiChuDuyet)
            .FirstOrDefaultAsync(ct);
        return new ProposalView(
            topic.MaDeTai, group.MaNhom, topic.MaDot, topic.NguonDeXuat.ToString(), topic.TenDeTai,
            topic.MoTa, topic.MucTieu, topic.TrangThai, supervisorId, name,
            requests.FirstOrDefault()?.MaYeuCau, topic.NgayTao,
            topic.KhoaNhomVaGVHD, topic.KhoaTenDeTai, topic.DaLuuTru,
            latestVersion?.SoPhienBan ?? 1,
            latestVersion?.TyLeTrungLapCaoNhat,
            latestVersion?.GiaiTrinhTrungLap,
            latestVersion?.LyDoGVChapNhan,
            latestNote);
    }

    public async Task<ProposalVersionView[]> ProposalVersionsAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        await ProposalAsync(topicId, actor, role, ct);
        return await db.PhienBanDeTais.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .OrderByDescending(x => x.SoPhienBan)
            .Select(x => new ProposalVersionView(
                x.MaPhienBan,
                x.MaDeTai,
                x.SoPhienBan,
                x.TenDeTai,
                x.MoTa,
                x.MucTieu,
                x.MaNguoiSua,
                x.NguoiSua.HoTen,
                x.LyDoSua,
                x.NgaySua,
                x.TyLeTrungLapCaoNhat,
                x.GiaiTrinhTrungLap,
                x.LyDoGVChapNhan))
            .ToArrayAsync(ct);
    }

    public async Task<TopicHistoryView[]> ProposalHistoryAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        await ProposalAsync(topicId, actor, role, ct);
        return await db.NhatKyHeThongs.AsNoTracking().Where(x => x.LoaiThucThe == "DeTai" && x.MaThucThe == topicId)
            .OrderBy(x => x.ThoiGian)
            .Select(x => new TopicHistoryView(x.ThoiGian, x.HanhDong, x.LyDo, x.GiaTriCu, x.GiaTriMoi,
                x.NguoiDung == null ? null : x.NguoiDung.HoTen))
            .ToArrayAsync(ct);
    }
}
