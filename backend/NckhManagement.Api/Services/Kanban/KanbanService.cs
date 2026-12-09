using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Kanban;

/// <summary>Bảng Kanban của đề tài đang thực hiện: milestone, sprint, task và bình luận. Quyền và luật nằm ở <see cref="KanbanPolicy"/>.</summary>
public sealed class KanbanService(AppDbContext db, TimeProvider clock)
{
    private const int MaxName = 150, MaxTitle = 250, MaxText = 4000, MaxComment = 2000;
    private static readonly string[] Columns = [KanbanPolicy.TaskTodo, KanbanPolicy.TaskDoing, KanbanPolicy.TaskReview, KanbanPolicy.TaskDone];
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private sealed record Ctx(
        int TopicId, string TopicName, string TopicStatus, bool Cancelled, int LeaderId, int SupervisorId,
        HashSet<int> MemberIds, KanbanRole Role, bool Viewer, bool AllowSkip,
        DateTimeOffset RoundStart, DateTimeOffset RoundEnd)
    {
        public bool Open => KanbanPolicy.BoardIsOpen(TopicStatus, Cancelled);
    }

    // ----- Ngữ cảnh và quyền -----

    private async Task<Ctx> LoadCtxAsync(int topicId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.TenDeTai, t.TrangThai, t.DaHuy, t.MaDot, t.DotDangKy.NgayBatDau, t.DotDangKy.NgayKetThuc })
            .FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        var group = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .Select(g => new
            {
                g.MaTruongNhom,
                Members = g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(m => m.MaSinhVien).ToList()
            }).FirstOrDefaultAsync(ct);
        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct);
        var allowSkip = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == topic.MaDot)
            .Select(c => c.ChoPhepBoQuaBuocKanban).FirstOrDefaultAsync(ct);

        var leaderId = group?.MaTruongNhom ?? 0;
        var members = new HashSet<int>(group?.Members ?? []) { leaderId };
        members.Remove(0);
        var role = sysRole switch
        {
            VaiTroHeThong.SinhVien when actor == leaderId => KanbanRole.Leader,
            VaiTroHeThong.SinhVien when members.Contains(actor) => KanbanRole.Member,
            VaiTroHeThong.GiangVien when actor == supervisorId => KanbanRole.Supervisor,
            VaiTroHeThong.Khoa => KanbanRole.Faculty,
            _ => KanbanRole.None
        };
        // Khoa và Admin xem mọi bảng; Khoa được bình luận (UC-26), Admin chỉ xem.
        var viewer = sysRole is VaiTroHeThong.Khoa or VaiTroHeThong.Admin;
        if (role == KanbanRole.None && !viewer) throw Problem(403, "Bạn không có quyền xem bảng Kanban của đề tài này.");
        return new Ctx(topic.MaDeTai, topic.TenDeTai, topic.TrangThai, topic.DaHuy, leaderId, supervisorId, members, role, viewer, allowSkip,
            topic.NgayBatDau, topic.NgayKetThuc);
    }

    private static void RequireOpen(Ctx ctx)
    {
        if (!ctx.Open) throw Problem(409, "Bảng Kanban chỉ mở khi đề tài đang thực hiện.");
    }

    /// <summary>Milestone và sprint phải nằm trong khung thời gian của đợt.</summary>
    private static void RequireInRound(Ctx ctx, DateTimeOffset start, DateTimeOffset end)
    {
        if (!KanbanPolicy.PhaseFitsRound(start, end, ctx.RoundStart, ctx.RoundEnd))
            throw Problem(422, "Khoảng ngày phải nằm trong thời gian của đợt " +
                $"({ctx.RoundStart.ToOffset(VietnamOffset):dd/MM/yyyy} – {ctx.RoundEnd.ToOffset(VietnamOffset):dd/MM/yyyy}).");
    }

    private static void Require(KanbanCheck check)
    {
        if (!check.Allowed) throw Problem(check.Status, check.Error ?? "Thao tác không hợp lệ.");
    }

    private static void RequireRole(bool allowed, string message)
    {
        if (!allowed) throw Problem(403, message);
    }

    private async Task<GiaiDoan> LoadPhaseAsync(int phaseId, string type, CancellationToken ct)
    {
        var phase = await db.GiaiDoans.FirstOrDefaultAsync(p => p.MaGiaiDoan == phaseId && !p.DaXoa, ct);
        if (phase is null || phase.LoaiGiaiDoan.ToString() != type)
            throw Problem(404, type == "Milestone" ? "Không tìm thấy milestone." : "Không tìm thấy sprint.");
        return phase;
    }

    // ----- Đọc -----

    /// <summary>
    /// Đề tài đã bắt đầu thực hiện của người dùng: sinh viên thấy đề tài của nhóm, GVHD thấy các đề tài hướng dẫn.
    /// Đề tài đang thực hiện mở bảng để sửa; đề tài đã qua giai đoạn thực hiện chỉ xem (căn cứ chấm điểm quá trình).
    /// </summary>
    public async Task<KanbanTopicItem[]> TopicsAsync(int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var visible = TrangThaiDeTai.ExecutionStartedStatuses.ToArray();
        IQueryable<DeTai> source = db.DeTais.AsNoTracking()
            .Where(t => !t.DaHuy && visible.Contains(t.TrangThai));
        if (sysRole == VaiTroHeThong.SinhVien)
            source = source.Where(t => db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa &&
                (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao))));
        else if (sysRole == VaiTroHeThong.GiangVien)
            source = source.Where(t => t.VaiTroGiangViens.Any(v => v.MaGiangVien == actor &&
                v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null));
        else if (sysRole is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw Problem(403, "Bạn không có quyền xem Kanban.");

        var topics = await source.Select(t => new
        {
            t.MaDeTai,
            t.TenDeTai,
            t.TrangThai,
            Leader = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa)
                .Select(g => g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")").FirstOrDefault()
        }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var tasks = await db.CongViecs.AsNoTracking()
            .Where(c => !c.DaXoa && !c.GiaiDoan.DaXoa && ids.Contains(c.GiaiDoan.MaDeTai))
            .Select(c => new { c.GiaiDoan.MaDeTai, c.TrangThai }).ToListAsync(ct);
        return topics.Select(t =>
        {
            var own = tasks.Where(x => x.MaDeTai == t.MaDeTai).ToList();
            var done = own.Count(x => x.TrangThai == TrangThaiCongViec.HoanThanh);
            return new KanbanTopicItem(t.MaDeTai, t.TenDeTai, t.Leader ?? "", own.Count, done, KanbanPolicy.Progress(done, own.Count),
                own.Count(x => x.TrangThai == TrangThaiCongViec.ChoDuyet), t.TrangThai, KanbanPolicy.BoardIsOpen(t.TrangThai, false));
        }).OrderByDescending(i => i.BangMo).ThenByDescending(i => i.ChoDuyet).ThenBy(i => i.TenDeTai).ToArray();
    }

    public async Task<KanbanBoardView> BoardAsync(int topicId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var ctx = await LoadCtxAsync(topicId, actor, sysRole, ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    private async Task<KanbanBoardView> BuildBoardAsync(Ctx ctx, int actor, CancellationToken ct)
    {
        var phases = await db.GiaiDoans.AsNoTracking().Where(p => p.MaDeTai == ctx.TopicId && !p.DaXoa)
            .OrderBy(p => p.NgayBatDau).ToListAsync(ct);
        var phaseIds = phases.Select(p => p.MaGiaiDoan).ToList();
        var tasks = await db.CongViecs.AsNoTracking().Where(c => !c.DaXoa && phaseIds.Contains(c.MaGiaiDoan))
            .Select(c => new
            {
                c.MaCongViec,
                c.MaGiaiDoan,
                c.TieuDe,
                c.MoTa,
                c.TrangThai,
                c.MaNguoiNhan,
                NguoiNhan = c.NguoiNhan != null ? c.NguoiNhan.HoTen : null,
                c.HanChot,
                c.MaNguoiTao,
                NguoiTao = c.NguoiTao.HoTen,
                c.NgayTao,
                SoBinhLuan = db.BinhLuans.Count(b => b.MaCongViec == c.MaCongViec && !b.DaAn)
            }).OrderBy(c => c.HanChot == null).ThenBy(c => c.HanChot).ThenBy(c => c.NgayTao).ToListAsync(ct);
        var members = await db.NguoiDungs.AsNoTracking().Where(u => ctx.MemberIds.Contains(u.MaNguoiDung))
            .Select(u => new { u.MaNguoiDung, u.MaSo, u.HoTen }).ToListAsync(ct);

        var sprints = phases.Where(p => p.LoaiGiaiDoan == LoaiGiaiDoan.Sprint).ToList();
        var sprintStatus = sprints.ToDictionary(s => s.MaGiaiDoan, s => s.TrangThai);
        var taskViews = tasks.Select(t =>
        {
            var status = t.TrangThai.ToString();
            var isMine = t.MaNguoiNhan == actor || (t.MaNguoiNhan is null && t.MaNguoiTao == actor);
            var sprintState = sprintStatus.GetValueOrDefault(t.MaGiaiDoan, TrangThaiGiaiDoan.DaKetThuc);
            var movable = ctx.Open && !ctx.Viewer && KanbanPolicy.CanMoveIn(sprintState).Allowed
                ? Columns.Where(to => KanbanPolicy.CheckMove(ctx.Role, isMine, status, to, ctx.AllowSkip, "x").Allowed).ToArray()
                : [];
            var editable = ctx.Open && sprintState != TrangThaiGiaiDoan.DaKetThuc;
            return new KanbanTaskView(t.MaCongViec, t.MaGiaiDoan, t.TieuDe, t.MoTa, status, t.MaNguoiNhan, t.NguoiNhan, t.HanChot,
                t.MaNguoiTao, t.NguoiTao, t.NgayTao, t.SoBinhLuan, movable,
                editable && KanbanPolicy.CanEditTask(ctx.Role, isMine),
                editable && KanbanPolicy.CanDeleteTask(ctx.Role, t.MaNguoiTao == actor, status).Allowed);
        }).ToArray();

        (int total, int done) Count(IEnumerable<int> sprintIds)
        {
            var set = sprintIds.ToHashSet();
            var own = tasks.Where(t => set.Contains(t.MaGiaiDoan)).ToList();
            return (own.Count, own.Count(t => t.TrangThai == TrangThaiCongViec.HoanThanh));
        }

        var sprintViews = sprints.Select(s =>
        {
            var (total, done) = Count([s.MaGiaiDoan]);
            return new KanbanSprintView(s.MaGiaiDoan, s.TenGiaiDoan, s.NgayBatDau, s.NgayKetThuc, s.TrangThai, s.MaGiaiDoanCha,
                total, done, KanbanPolicy.Progress(done, total));
        }).ToArray();
        var milestoneViews = phases.Where(p => p.LoaiGiaiDoan == LoaiGiaiDoan.Milestone).Select(m =>
        {
            var children = sprints.Where(s => s.MaGiaiDoanCha == m.MaGiaiDoan).Select(s => s.MaGiaiDoan).ToList();
            var (total, done) = Count(children);
            return new KanbanMilestoneView(m.MaGiaiDoan, m.TenGiaiDoan, m.NgayBatDau, m.NgayKetThuc, m.TrangThai,
                children.Count, total, done, KanbanPolicy.Progress(done, total));
        }).ToArray();

        var closedReason = KanbanPolicy.ClosedReason(ctx.TopicStatus, ctx.Cancelled);
        var roleName = ctx.Role switch
        {
            KanbanRole.Leader => "NhomTruong",
            KanbanRole.Member => "ThanhVien",
            KanbanRole.Supervisor => "GVHD",
            KanbanRole.Faculty => "Khoa",
            _ => "XemChiDoc"
        };
        return new KanbanBoardView(ctx.TopicId, ctx.TopicName, ctx.TopicStatus, ctx.Open, closedReason, roleName,
            ctx.Open && KanbanPolicy.CanManageMilestone(ctx.Role), ctx.Open && KanbanPolicy.CanManageSprint(ctx.Role),
            ctx.Open && KanbanPolicy.CanCreateTask(ctx.Role), ctx.Open && KanbanPolicy.CanAssignOthers(ctx.Role), ctx.AllowSkip,
            ctx.Open && KanbanPolicy.CanComment(ctx.Role), ctx.Open && KanbanPolicy.CanApproveTask(ctx.Role),
            members.Select(m => new KanbanMember(m.MaNguoiDung, m.MaSo, m.HoTen, m.MaNguoiDung == ctx.LeaderId))
                .OrderByDescending(m => m.LaNhomTruong).ThenBy(m => m.MaSo).ToArray(),
            milestoneViews, sprintViews, taskViews);
    }

    /// <summary>
    /// Tóm tắt tiến độ Kanban của một đề tài: căn cứ để GVHD chấm điểm quá trình (UC-28). Ai xem được bảng thì xem
    /// được tóm tắt; số lần bị trả về đếm từ nhật ký thao tác trả task của GVHD.
    /// </summary>
    public async Task<KanbanSummaryView> SummaryAsync(int topicId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var ctx = await LoadCtxAsync(topicId, actor, sysRole, ct);
        var now = clock.GetUtcNow();
        var sprints = await db.GiaiDoans.AsNoTracking()
            .Where(p => p.MaDeTai == topicId && !p.DaXoa && p.LoaiGiaiDoan == LoaiGiaiDoan.Sprint)
            .OrderBy(p => p.NgayBatDau).ToListAsync(ct);
        var sprintIds = sprints.Select(s => s.MaGiaiDoan).ToList();
        var tasks = await db.CongViecs.AsNoTracking().Where(c => !c.DaXoa && sprintIds.Contains(c.MaGiaiDoan))
            .Select(c => new { c.MaCongViec, c.MaGiaiDoan, c.TrangThai, c.MaNguoiNhan, c.MaNguoiTao, c.HanChot, c.NgayCapNhat })
            .ToListAsync(ct);
        var returnedTaskIds = await db.NhatKyHeThongs.AsNoTracking()
            .Where(n => n.MaDeTai == topicId && n.LoaiThucThe == "Kanban" && n.HanhDong == HanhDongNhatKy.Reject && n.MaThucThe != null)
            .Select(n => n.MaThucThe!.Value).ToListAsync(ct);
        var members = await db.NguoiDungs.AsNoTracking().Where(u => ctx.MemberIds.Contains(u.MaNguoiDung))
            .Select(u => new { u.MaNguoiDung, u.MaSo, u.HoTen }).ToListAsync(ct);

        bool Done(TrangThaiCongViec s) => s == TrangThaiCongViec.HoanThanh;
        bool Late(TrangThaiCongViec s, DateTimeOffset? due) =>
            KanbanPolicy.TaskReminder(now, due, s.ToString()) == KanbanReminder.Overdue;

        var sprintViews = sprints.Select(s =>
        {
            var own = tasks.Where(t => t.MaGiaiDoan == s.MaGiaiDoan).ToList();
            var done = own.Count(t => Done(t.TrangThai));
            return new KanbanSummarySprint(s.MaGiaiDoan, s.TenGiaiDoan, s.TrangThai, s.NgayBatDau, s.NgayKetThuc,
                own.Count, done, KanbanPolicy.Progress(done, own.Count), own.Count(t => Late(t.TrangThai, t.HanChot)));
        }).ToArray();
        var memberViews = members.Select(m =>
        {
            var own = tasks.Where(t => (t.MaNguoiNhan ?? t.MaNguoiTao) == m.MaNguoiDung).ToList();
            var ids = own.Select(t => (long)t.MaCongViec).ToHashSet();
            var done = own.Count(t => Done(t.TrangThai));
            return new KanbanSummaryMember(m.MaNguoiDung, m.MaSo, m.HoTen, m.MaNguoiDung == ctx.LeaderId,
                own.Count, done, KanbanPolicy.Progress(done, own.Count), own.Count(t => Late(t.TrangThai, t.HanChot)),
                returnedTaskIds.Count(ids.Contains));
        }).OrderByDescending(m => m.LaNhomTruong).ThenBy(m => m.MaSo).ToArray();
        var totalDone = tasks.Count(t => Done(t.TrangThai));
        return new KanbanSummaryView(ctx.TopicId, ctx.TopicName, ctx.TopicStatus, ctx.Open,
            tasks.Count, totalDone, tasks.Count(t => t.TrangThai == TrangThaiCongViec.ChoDuyet),
            tasks.Count(t => Late(t.TrangThai, t.HanChot)), KanbanPolicy.Progress(totalDone, tasks.Count),
            returnedTaskIds.Count, sprints.Count, sprints.Count(s => s.TrangThai == TrangThaiGiaiDoan.DaKetThuc),
            tasks.Count == 0 ? null : tasks.Max(t => t.NgayCapNhat), sprintViews, memberViews);
    }

    // ----- Milestone (GVHD) -----

    public async Task<KanbanBoardView> CreateMilestoneAsync(
        int topicId, MilestoneRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var ctx = await LoadCtxAsync(topicId, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageMilestone(ctx.Role), "Chỉ giảng viên hướng dẫn quản lý milestone.");
        var name = ValidatePhase(request.Ten, request.NgayBatDau, request.NgayKetThuc);
        RequireInRound(ctx, request.NgayBatDau, request.NgayKetThuc);
        var now = clock.GetUtcNow();
        var milestone = new GiaiDoan
        {
            MaDeTai = topicId,
            TenGiaiDoan = name,
            LoaiGiaiDoan = LoaiGiaiDoan.Milestone,
            TrangThai = TrangThaiGiaiDoan.Mo,
            NgayBatDau = request.NgayBatDau,
            NgayKetThuc = request.NgayKetThuc,
            MaNguoiTao = actor,
            NgayTao = now
        };
        db.GiaiDoans.Add(milestone);
        await db.SaveChangesAsync(ct);
        Audit(actor, topicId, HanhDongNhatKy.Add, "MilestoneTao", milestone.MaGiaiDoan, new { ten = name }, null, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> UpdateMilestoneAsync(
        int milestoneId, MilestoneRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var milestone = await LoadPhaseAsync(milestoneId, "Milestone", ct);
        var ctx = await LoadCtxAsync(milestone.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageMilestone(ctx.Role), "Chỉ giảng viên hướng dẫn quản lý milestone.");
        Require(KanbanPolicy.CanEditMilestone(milestone.TrangThai));
        var name = ValidatePhase(request.Ten, request.NgayBatDau, request.NgayKetThuc);
        RequireInRound(ctx, request.NgayBatDau, request.NgayKetThuc);
        var children = await db.GiaiDoans.AsNoTracking().Where(s => s.MaGiaiDoanCha == milestoneId && !s.DaXoa).ToListAsync(ct);
        if (children.Any(s => !KanbanPolicy.SprintFitsMilestone(s.NgayBatDau, s.NgayKetThuc, request.NgayBatDau, request.NgayKetThuc)))
            throw Problem(422, "Khoảng ngày mới không chứa hết các sprint con.");
        var before = new { ten = milestone.TenGiaiDoan, milestone.NgayBatDau, milestone.NgayKetThuc };
        milestone.TenGiaiDoan = name;
        milestone.NgayBatDau = request.NgayBatDau;
        milestone.NgayKetThuc = request.NgayKetThuc;
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Update, "MilestoneSua", milestoneId, new { ten = name }, before, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> DeleteMilestoneAsync(int milestoneId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var milestone = await LoadPhaseAsync(milestoneId, "Milestone", ct);
        var ctx = await LoadCtxAsync(milestone.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageMilestone(ctx.Role), "Chỉ giảng viên hướng dẫn quản lý milestone.");
        var children = await db.GiaiDoans.CountAsync(s => s.MaGiaiDoanCha == milestoneId && !s.DaXoa, ct);
        Require(KanbanPolicy.CanDeleteMilestone(milestone.TrangThai, children));
        var now = clock.GetUtcNow();
        milestone.DaXoa = true;
        milestone.NgayXoa = now;
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Delete, "MilestoneXoa", milestoneId, new { ten = milestone.TenGiaiDoan }, null, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> CloseMilestoneAsync(int milestoneId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var milestone = await LoadPhaseAsync(milestoneId, "Milestone", ct);
        var ctx = await LoadCtxAsync(milestone.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageMilestone(ctx.Role), "Chỉ giảng viên hướng dẫn quản lý milestone.");
        var children = await db.GiaiDoans.AsNoTracking().Where(s => s.MaGiaiDoanCha == milestoneId && !s.DaXoa)
            .Select(s => new { s.MaGiaiDoan, s.TrangThai }).ToListAsync(ct);
        var childIds = children.Select(c => c.MaGiaiDoan).ToList();
        var unfinishedTasks = await db.CongViecs.CountAsync(c => childIds.Contains(c.MaGiaiDoan) && !c.DaXoa &&
            c.TrangThai != TrangThaiCongViec.HoanThanh, ct);
        Require(KanbanPolicy.CanCloseMilestone(milestone.TrangThai, children.Count,
            children.Count(c => c.TrangThai != TrangThaiGiaiDoan.DaKetThuc), unfinishedTasks));
        var now = clock.GetUtcNow();
        var rows = await db.GiaiDoans.Where(p => p.MaGiaiDoan == milestoneId && p.TrangThai == TrangThaiGiaiDoan.Mo)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TrangThai, TrangThaiGiaiDoan.DaChot), ct);
        if (rows != 1) throw Problem(409, "Milestone vừa được xử lý ở nơi khác. Vui lòng tải lại.");
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Lock, "MilestoneChot", milestoneId, new { ten = milestone.TenGiaiDoan }, null, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    // ----- Sprint (nhóm trưởng) -----

    public async Task<KanbanBoardView> CreateSprintAsync(
        int topicId, SprintRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var ctx = await LoadCtxAsync(topicId, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageSprint(ctx.Role), "Chỉ nhóm trưởng quản lý sprint.");
        var name = ValidatePhase(request.Ten, request.NgayBatDau, request.NgayKetThuc);
        RequireInRound(ctx, request.NgayBatDau, request.NgayKetThuc);
        await CheckParentAsync(topicId, request.MaMilestone, request.NgayBatDau, request.NgayKetThuc, ct);
        var now = clock.GetUtcNow();
        var sprint = new GiaiDoan
        {
            MaDeTai = topicId,
            TenGiaiDoan = name,
            LoaiGiaiDoan = LoaiGiaiDoan.Sprint,
            TrangThai = TrangThaiGiaiDoan.ChuaBatDau,
            NgayBatDau = request.NgayBatDau,
            NgayKetThuc = request.NgayKetThuc,
            MaGiaiDoanCha = request.MaMilestone,
            MaNguoiTao = actor,
            NgayTao = now
        };
        db.GiaiDoans.Add(sprint);
        await db.SaveChangesAsync(ct);
        Audit(actor, topicId, HanhDongNhatKy.Add, "SprintTao", sprint.MaGiaiDoan, new { ten = name, milestone = request.MaMilestone }, null, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> UpdateSprintAsync(
        int sprintId, SprintRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var sprint = await LoadPhaseAsync(sprintId, "Sprint", ct);
        var ctx = await LoadCtxAsync(sprint.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageSprint(ctx.Role), "Chỉ nhóm trưởng quản lý sprint.");
        Require(KanbanPolicy.CanEditSprint(sprint.TrangThai));
        var name = ValidatePhase(request.Ten, request.NgayBatDau, request.NgayKetThuc);
        RequireInRound(ctx, request.NgayBatDau, request.NgayKetThuc);
        await CheckParentAsync(ctx.TopicId, request.MaMilestone, request.NgayBatDau, request.NgayKetThuc, ct);
        var before = new { ten = sprint.TenGiaiDoan, milestone = sprint.MaGiaiDoanCha, sprint.NgayBatDau, sprint.NgayKetThuc };
        sprint.TenGiaiDoan = name;
        sprint.NgayBatDau = request.NgayBatDau;
        sprint.NgayKetThuc = request.NgayKetThuc;
        sprint.MaGiaiDoanCha = request.MaMilestone;
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Update, "SprintSua", sprintId, new { ten = name, milestone = request.MaMilestone }, before, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> StartSprintAsync(int sprintId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var sprint = await LoadPhaseAsync(sprintId, "Sprint", ct);
        var ctx = await LoadCtxAsync(sprint.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageSprint(ctx.Role), "Chỉ nhóm trưởng quản lý sprint.");
        var anotherRunning = await db.GiaiDoans.AnyAsync(p => p.MaDeTai == ctx.TopicId && !p.DaXoa &&
            p.TrangThai == TrangThaiGiaiDoan.DangChay && p.MaGiaiDoan != sprintId, ct);
        Require(KanbanPolicy.CanStartSprint(sprint.TrangThai, anotherRunning));
        var rows = await db.GiaiDoans.Where(p => p.MaGiaiDoan == sprintId && p.TrangThai == TrangThaiGiaiDoan.ChuaBatDau)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TrangThai, TrangThaiGiaiDoan.DangChay), ct);
        if (rows != 1) throw Problem(409, "Sprint vừa được xử lý ở nơi khác. Vui lòng tải lại.");
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Update, "SprintBatDau", sprintId, new { ten = sprint.TenGiaiDoan }, null, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    /// <summary>
    /// Kết thúc sprint đang chạy. Có <see cref="EndSprintRequest.MaSprintTiepTheo"/> thì các task chưa hoàn thành chuyển
    /// sang sprint đó (giữ nguyên cột); không có thì chúng ở lại sprint đã kết thúc. Hệ thống ghi tiến độ của sprint
    /// (task xong / tổng task) vào nhật ký và báo cho GVHD cùng tiến độ chung của đề tài.
    /// </summary>
    public async Task<KanbanBoardView> EndSprintAsync(
        int sprintId, EndSprintRequest? request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var sprint = await LoadPhaseAsync(sprintId, "Sprint", ct);
        var ctx = await LoadCtxAsync(sprint.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageSprint(ctx.Role), "Chỉ nhóm trưởng quản lý sprint.");
        Require(KanbanPolicy.CanEndSprint(sprint.TrangThai));
        GiaiDoan? next = null;
        if (request?.MaSprintTiepTheo is { } nextId)
        {
            next = await db.GiaiDoans.AsNoTracking().FirstOrDefaultAsync(p => p.MaGiaiDoan == nextId && p.MaDeTai == ctx.TopicId &&
                !p.DaXoa && p.LoaiGiaiDoan == LoaiGiaiDoan.Sprint, ct) ?? throw Problem(422, "Sprint nhận task không hợp lệ.");
            Require(KanbanPolicy.CanCarryOverTo(sprintId, nextId, next.TrangThai));
        }

        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.GiaiDoans.Where(p => p.MaGiaiDoan == sprintId && p.TrangThai == TrangThaiGiaiDoan.DangChay)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TrangThai, TrangThaiGiaiDoan.DaKetThuc), ct);
        if (rows != 1) throw Problem(409, "Sprint vừa được xử lý ở nơi khác. Vui lòng tải lại.");
        var tasks = await db.CongViecs.AsNoTracking().Where(c => c.MaGiaiDoan == sprintId && !c.DaXoa)
            .Select(c => c.TrangThai).ToListAsync(ct);
        var total = tasks.Count;
        var done = tasks.Count(t => t == TrangThaiCongViec.HoanThanh);
        var carried = 0;
        if (next is not null)
            carried = await db.CongViecs.Where(c => c.MaGiaiDoan == sprintId && !c.DaXoa && c.TrangThai != TrangThaiCongViec.HoanThanh)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.MaGiaiDoan, next.MaGiaiDoan).SetProperty(c => c.NgayCapNhat, now), ct);
        var topicTasks = await db.CongViecs.AsNoTracking()
            .Where(c => !c.DaXoa && !c.GiaiDoan.DaXoa && c.GiaiDoan.MaDeTai == ctx.TopicId).Select(c => c.TrangThai).ToListAsync(ct);
        var topicProgress = KanbanPolicy.Progress(topicTasks.Count(t => t == TrangThaiCongViec.HoanThanh), topicTasks.Count);
        var sprintProgress = KanbanPolicy.Progress(done, total);

        Audit(actor, ctx.TopicId, HanhDongNhatKy.Update, "SprintKetThuc", sprintId,
            new { ten = sprint.TenGiaiDoan, tongTask = total, taskXong = done, tienDo = sprintProgress, tienDoDeTai = topicProgress,
                soTaskChuyen = carried, sprintNhan = next?.MaGiaiDoan }, null, now);
        if (ctx.SupervisorId != 0 && ctx.SupervisorId != actor)
        {
            var unfinished = total - done;
            var remainder = unfinished == 0 ? "Không còn task dở dang."
                : next is not null ? $"{carried} task chưa xong đã chuyển sang sprint \"{next.TenGiaiDoan}\"."
                : $"{unfinished} task chưa xong vẫn nằm trong sprint đã kết thúc.";
            Notify(ctx.SupervisorId, "Sprint đã kết thúc",
                $"Sprint \"{sprint.TenGiaiDoan}\" của đề tài \"{ctx.TopicName}\" kết thúc: {done}/{total} task hoàn thành ({sprintProgress}%). " +
                $"Tiến độ chung của đề tài: {topicProgress}%. {remainder}", ctx.TopicId, now);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> DeleteSprintAsync(int sprintId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var sprint = await LoadPhaseAsync(sprintId, "Sprint", ct);
        var ctx = await LoadCtxAsync(sprint.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanManageSprint(ctx.Role), "Chỉ nhóm trưởng quản lý sprint.");
        var tasks = await db.CongViecs.CountAsync(c => c.MaGiaiDoan == sprintId && !c.DaXoa, ct);
        Require(KanbanPolicy.CanDeleteSprint(sprint.TrangThai, tasks));
        var now = clock.GetUtcNow();
        sprint.DaXoa = true;
        sprint.NgayXoa = now;
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Delete, "SprintXoa", sprintId, new { ten = sprint.TenGiaiDoan }, null, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    /// <summary>Kiểm tra milestone cha: cùng đề tài, còn mở, và chứa trọn khoảng ngày của sprint.</summary>
    private async Task CheckParentAsync(int topicId, int? milestoneId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct)
    {
        if (milestoneId is null) return;
        var parent = await db.GiaiDoans.AsNoTracking().FirstOrDefaultAsync(p => p.MaGiaiDoan == milestoneId && p.MaDeTai == topicId &&
            !p.DaXoa && p.LoaiGiaiDoan == LoaiGiaiDoan.Milestone, ct) ?? throw Problem(422, "Milestone được chọn không hợp lệ.");
        if (parent.TrangThai == TrangThaiGiaiDoan.DaChot) throw Problem(409, "Milestone đã chốt, không thêm sprint vào được.");
        if (!KanbanPolicy.SprintFitsMilestone(start, end, parent.NgayBatDau, parent.NgayKetThuc))
            throw Problem(422, "Sprint phải nằm trong khoảng ngày của milestone.");
    }

    private static string ValidatePhase(string? name, DateTimeOffset start, DateTimeOffset end)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) throw Problem(422, "Tên là bắt buộc.");
        if (trimmed.Length > MaxName) throw Problem(422, $"Tên không quá {MaxName} ký tự.");
        if (end <= start) throw Problem(422, "Ngày kết thúc phải sau ngày bắt đầu.");
        return trimmed;
    }

    // ----- Task -----

    public async Task<KanbanBoardView> CreateTaskAsync(
        int sprintId, TaskRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var sprint = await LoadPhaseAsync(sprintId, "Sprint", ct);
        var ctx = await LoadCtxAsync(sprint.MaDeTai, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanCreateTask(ctx.Role), "Chỉ nhóm trưởng và thành viên nhóm tạo task.");
        Require(KanbanPolicy.CanCreateTaskIn(sprint.TrangThai));
        var (title, description) = ValidateTask(request, sprint, ctx, actor, currentAssignee: null);
        var now = clock.GetUtcNow();
        var task = new CongViec
        {
            MaGiaiDoan = sprintId,
            MaNguoiNhan = request.MaNguoiNhan,
            TieuDe = title,
            MoTa = description,
            TrangThai = TrangThaiCongViec.CanLam,
            HanChot = request.HanChot,
            MaNguoiTao = actor,
            NgayTao = now,
            NgayCapNhat = now
        };
        db.CongViecs.Add(task);
        if (request.MaNguoiNhan is { } assignee && assignee != actor)
            Notify(assignee, "Bạn được giao một task", $"Task \"{title}\" của đề tài \"{ctx.TopicName}\" được giao cho bạn.", ctx.TopicId, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> UpdateTaskAsync(
        int taskId, TaskRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var (task, sprint, ctx) = await LoadTaskAsync(taskId, actor, sysRole, ct);
        RequireOpen(ctx);
        Require(KanbanPolicy.CanCreateTaskIn(sprint.TrangThai));
        RequireRole(KanbanPolicy.CanEditTask(ctx.Role, IsMine(task, actor)), "Bạn chỉ sửa được task của mình.");
        var (title, description) = ValidateTask(request, sprint, ctx, actor, task.MaNguoiNhan);
        var now = clock.GetUtcNow();
        var oldAssignee = task.MaNguoiNhan;
        task.TieuDe = title;
        task.MoTa = description;
        task.HanChot = request.HanChot;
        task.MaNguoiNhan = request.MaNguoiNhan;
        task.NgayCapNhat = now;
        if (request.MaNguoiNhan != oldAssignee)
        {
            if (request.MaNguoiNhan is { } added && added != actor)
                Notify(added, "Bạn được giao một task", $"Task \"{title}\" của đề tài \"{ctx.TopicName}\" được giao cho bạn.", ctx.TopicId, now);
            if (oldAssignee is { } removed && removed != actor)
                Notify(removed, "Bạn không còn phụ trách task", $"Task \"{title}\" của đề tài \"{ctx.TopicName}\" đã được giao cho người khác.", ctx.TopicId, now);
        }
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> MoveTaskAsync(
        int taskId, MoveTaskRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var (task, sprint, ctx) = await LoadTaskAsync(taskId, actor, sysRole, ct);
        RequireOpen(ctx);
        Require(KanbanPolicy.CanMoveIn(sprint.TrangThai));
        var to = request.TrangThai?.Trim();
        if (to is null || !Columns.Contains(to)) throw Problem(422, "Cột đích không hợp lệ.");
        var from = task.TrangThai.ToString();
        var reason = request.LyDo?.Trim();
        Require(KanbanPolicy.CheckMove(ctx.Role, IsMine(task, actor), from, to, ctx.AllowSkip, reason));
        if (reason is { Length: > MaxComment }) throw Problem(422, $"Lý do không quá {MaxComment} ký tự.");

        var target = Enum.Parse<TrangThaiCongViec>(to);
        var source = task.TrangThai;
        var now = clock.GetUtcNow();
        // Chỉ chuyển khi task vẫn ở cột cũ: hai người kéo cùng lúc thì một người nhận lỗi tải lại.
        var rows = await db.CongViecs.Where(c => c.MaCongViec == taskId && c.TrangThai == source && !c.DaXoa)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.TrangThai, target).SetProperty(c => c.NgayCapNhat, now), ct);
        if (rows != 1) throw Problem(409, "Task vừa được chuyển ở nơi khác. Vui lòng tải lại.");

        var returned = to == KanbanPolicy.TaskDoing && ctx.Role == KanbanRole.Supervisor;
        if (returned)
            db.BinhLuans.Add(new BinhLuan { MaDeTai = ctx.TopicId, MaNguoiViet = actor, MaCongViec = taskId, NoiDung = $"Trả về: {reason}", NgayTao = now });
        var action = to == KanbanPolicy.TaskDone ? HanhDongNhatKy.Approve : returned ? HanhDongNhatKy.Reject : HanhDongNhatKy.Update;
        Audit(actor, ctx.TopicId, action, "KanbanChuyenCot", taskId, new { tieuDe = task.TieuDe, tu = from, den = to },
            null, now, returned ? reason : null);

        if (to == KanbanPolicy.TaskReview && ctx.SupervisorId != 0 && ctx.SupervisorId != actor)
            Notify(ctx.SupervisorId, "Có task chờ duyệt", $"Task \"{task.TieuDe}\" của đề tài \"{ctx.TopicName}\" đang chờ bạn duyệt.", ctx.TopicId, now);
        var recipient = task.MaNguoiNhan ?? task.MaNguoiTao;
        if (ctx.Role == KanbanRole.Supervisor)
        {
            if (to == KanbanPolicy.TaskDone)
                Notify(recipient, "Task đã được duyệt", $"Task \"{task.TieuDe}\" của đề tài \"{ctx.TopicName}\" đã được giảng viên hướng dẫn duyệt.", ctx.TopicId, now);
            else
                Notify(recipient, "Task bị trả về", $"Task \"{task.TieuDe}\" bị trả về: {reason}", ctx.TopicId, now);
        }
        else if (to == KanbanPolicy.TaskDone && recipient != actor)
            Notify(recipient, "Task đã được duyệt", $"Task \"{task.TieuDe}\" của đề tài \"{ctx.TopicName}\" đã được chủ nhiệm đề tài duyệt hoàn thành.", ctx.TopicId, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    public async Task<KanbanBoardView> DeleteTaskAsync(int taskId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var (task, sprint, ctx) = await LoadTaskAsync(taskId, actor, sysRole, ct);
        RequireOpen(ctx);
        Require(KanbanPolicy.CanCreateTaskIn(sprint.TrangThai));
        Require(KanbanPolicy.CanDeleteTask(ctx.Role, task.MaNguoiTao == actor, task.TrangThai.ToString()));
        var now = clock.GetUtcNow();
        task.DaXoa = true;
        task.NgayCapNhat = now;
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Delete, "KanbanXoaTask", taskId, new { tieuDe = task.TieuDe }, null, now);
        await db.SaveChangesAsync(ct);
        return await BuildBoardAsync(ctx, actor, ct);
    }

    private async Task<(CongViec Task, GiaiDoan Sprint, Ctx Ctx)> LoadTaskAsync(
        int taskId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var task = await db.CongViecs.Include(c => c.GiaiDoan).FirstOrDefaultAsync(c => c.MaCongViec == taskId && !c.DaXoa, ct)
            ?? throw Problem(404, "Không tìm thấy task.");
        if (task.GiaiDoan.DaXoa) throw Problem(404, "Không tìm thấy task.");
        var ctx = await LoadCtxAsync(task.GiaiDoan.MaDeTai, actor, sysRole, ct);
        return (task, task.GiaiDoan, ctx);
    }

    private static bool IsMine(CongViec task, int actor) =>
        task.MaNguoiNhan == actor || (task.MaNguoiNhan is null && task.MaNguoiTao == actor);

    private static (string Title, string? Description) ValidateTask(
        TaskRequest request, GiaiDoan sprint, Ctx ctx, int actor, int? currentAssignee)
    {
        var title = request.TieuDe?.Trim();
        if (string.IsNullOrWhiteSpace(title)) throw Problem(422, "Tiêu đề là bắt buộc.");
        if (title.Length > MaxTitle) throw Problem(422, $"Tiêu đề không quá {MaxTitle} ký tự.");
        var description = request.MoTa?.Trim();
        if (description is { Length: > MaxText }) throw Problem(422, $"Mô tả không quá {MaxText} ký tự.");
        if (request.MaNguoiNhan is { } assignee)
        {
            if (!ctx.MemberIds.Contains(assignee)) throw Problem(422, "Người nhận phải là thành viên của nhóm.");
            // Chỉ nhóm trưởng giao việc cho người khác; thành viên chỉ giữ nguyên hoặc tự nhận.
            if (assignee != actor && assignee != currentAssignee && !KanbanPolicy.CanAssignOthers(ctx.Role))
                throw Problem(403, "Chỉ nhóm trưởng giao task cho người khác.");
        }
        else if (currentAssignee is not null && !KanbanPolicy.CanAssignOthers(ctx.Role) && currentAssignee != actor)
            throw Problem(403, "Chỉ nhóm trưởng thay đổi người nhận task.");
        if (request.HanChot is { } due && (due < sprint.NgayBatDau || due > sprint.NgayKetThuc))
            throw Problem(422, "Hạn chót phải nằm trong khoảng ngày của sprint.");
        return (title, string.IsNullOrWhiteSpace(description) ? null : description);
    }

    // ----- Bình luận -----

    public async Task<KanbanCommentView[]> CommentsAsync(int taskId, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var (_, _, ctx) = await LoadTaskAsync(taskId, actor, sysRole, ct);
        return await ListCommentsAsync(taskId, ctx.Role == KanbanRole.Supervisor, ct);
    }

    public async Task<KanbanCommentView[]> AddCommentAsync(
        int taskId, CommentRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var (task, _, ctx) = await LoadTaskAsync(taskId, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(KanbanPolicy.CanComment(ctx.Role), "Bạn không có quyền bình luận.");
        var content = request.NoiDung?.Trim();
        if (string.IsNullOrWhiteSpace(content)) throw Problem(422, "Nội dung bình luận là bắt buộc.");
        if (content.Length > MaxComment) throw Problem(422, $"Bình luận không quá {MaxComment} ký tự.");
        var now = clock.GetUtcNow();
        db.BinhLuans.Add(new BinhLuan { MaDeTai = ctx.TopicId, MaNguoiViet = actor, MaCongViec = taskId, NoiDung = content, NgayTao = now });
        var recipients = new[] { task.MaNguoiNhan, task.MaNguoiTao }.Where(id => id is not null && id != actor).Select(id => id!.Value).Distinct();
        foreach (var userId in recipients)
            Notify(userId, "Bình luận mới trên task", $"Có bình luận mới trên task \"{task.TieuDe}\" của đề tài \"{ctx.TopicName}\".", ctx.TopicId, now);
        await db.SaveChangesAsync(ct);
        return await ListCommentsAsync(taskId, ctx.Role == KanbanRole.Supervisor, ct);
    }

    public async Task<KanbanCommentView[]> HideCommentAsync(
        int commentId, HideCommentRequest request, int actor, VaiTroHeThong sysRole, CancellationToken ct)
    {
        var comment = await db.BinhLuans.FirstOrDefaultAsync(b => b.MaBinhLuan == commentId && b.MaCongViec != null, ct)
            ?? throw Problem(404, "Không tìm thấy bình luận.");
        var (_, _, ctx) = await LoadTaskAsync(comment.MaCongViec!.Value, actor, sysRole, ct);
        RequireOpen(ctx);
        RequireRole(ctx.Role == KanbanRole.Supervisor, "Chỉ giảng viên hướng dẫn ẩn bình luận.");
        var reason = request.LyDo?.Trim();
        if (string.IsNullOrWhiteSpace(reason)) throw Problem(422, "Cần nhập lý do ẩn bình luận.");
        if (comment.DaAn) throw Problem(409, "Bình luận đã bị ẩn.");
        comment.DaAn = true;
        comment.MaNguoiAn = actor;
        comment.LyDoAn = reason;
        Audit(actor, ctx.TopicId, HanhDongNhatKy.Update, "KanbanAnBinhLuan", commentId, new { }, null, clock.GetUtcNow(), reason);
        await db.SaveChangesAsync(ct);
        return await ListCommentsAsync(comment.MaCongViec!.Value, true, ct);
    }

    private async Task<KanbanCommentView[]> ListCommentsAsync(int taskId, bool seeHidden, CancellationToken ct)
    {
        var rows = await db.BinhLuans.AsNoTracking().Where(b => b.MaCongViec == taskId).OrderBy(b => b.NgayTao)
            .Select(b => new { b.MaBinhLuan, b.MaNguoiViet, Name = b.NguoiViet.HoTen, b.NoiDung, b.NgayTao, b.DaAn, b.LyDoAn }).ToListAsync(ct);
        return rows.Select(b => new KanbanCommentView(b.MaBinhLuan, b.MaNguoiViet, b.Name,
            b.DaAn && !seeHidden ? "Bình luận đã bị ẩn." : b.NoiDung, b.NgayTao, b.DaAn, seeHidden ? b.LyDoAn : null)).ToArray();
    }

    // ----- Thông báo và nhật ký -----

    private void Notify(int userId, string title, string content, int topicId, DateTimeOffset now) =>
        db.ThongBaos.Add(new ThongBao
        {
            MaNguoiDung = userId,
            LoaiThongBao = "NghiepVuNghienCuu",
            KenhGui = KenhGuiThongBao.TrongHeThong,
            TieuDe = title,
            NoiDung = content,
            LoaiDoiTuong = "DeTai",
            MaDoiTuong = topicId,
            TrangThaiGui = TrangThaiGuiThongBao.DaGui,
            DaDoc = false,
            NgayGui = now,
            NgayTao = now
        });

    private void Audit(int actor, int topicId, string action, string eventCode, long entityId, object after, object? before,
        DateTimeOffset now, string? reason = null) =>
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = action,
            LoaiThucThe = "Kanban",
            MaThucThe = entityId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = JsonSerializer.Serialize(new { eventCode, payload = after }, Json),
            LyDo = reason is null ? eventCode : $"{eventCode}: {reason}",
            ThoiGian = now
        });
}
