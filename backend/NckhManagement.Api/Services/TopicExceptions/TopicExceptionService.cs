using System.Data;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.GroupResearch;
using NckhManagement.Api.Models.DTOs.TopicApprovals;
using NckhManagement.Api.Models.DTOs.TopicExceptions;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.GroupResearch;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.TopicApprovals;

namespace NckhManagement.Api.Services.TopicExceptions;

// UC-14 / ISS-28: Xử lý yêu cầu ngoại lệ sau khi đề tài đã khóa (SV15, K03, S04).
public sealed class TopicExceptionService(
    AppDbContext db,
    GroupResearchService groupResearchService)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private sealed record StoredExceptionPayload(
        string LoaiNgoaiLe,
        int MaNhom,
        int MaDeTai,
        int? MaGVHDCu = null,
        string? TenGVHDCu = null,
        int? MaGVHDMoi = null,
        string? TenGVHDMoi = null,
        string? LoaiThayDoiThanhVien = null,
        int? MaSinhVienCu = null,
        string? TenSinhVienCu = null,
        string? MaSoSinhVienCu = null,
        int? MaSinhVienMoi = null,
        string? TenSinhVienMoi = null,
        string? MaSoSinhVienMoi = null,
        int? MaChuNhiemCu = null,
        string? TenChuNhiemCu = null,
        int? MaChuNhiemMoi = null,
        string? TenChuNhiemMoi = null,
        string? TenDeTaiCu = null,
        string? MoTaCu = null,
        string? MucTieuCu = null,
        string? TenDeTaiMoi = null,
        string? MoTaMoi = null,
        string? MucTieuMoi = null,
        decimal? TyLeTrungLap = null,
        string? GiaiTrinhTrungLap = null,
        string? TomTatTruoc = null,
        string? TomTatSau = null,
        object? GiaTriTruoc = null,
        object? GiaTriSau = null,
        TopicExceptionComparisonField[]? SoSanhTruocSau = null,
        bool DaMoKhoaTamThoi = false,
        bool DaKhoaLaiSauDuyet = false,
        bool KhongPhatSinhLenhCam = true,
        // Legacy fields from RequestChangeAsync
        string? LoaiThayDoi = null,
        int? MaSinhVien = null);

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(310071112)", ct);
        return tx;
    }

    private async Task<NguoiDung> EnsureActiveUserAsync(int actor, CancellationToken ct) =>
        await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(x =>
            x.MaNguoiDung == actor && !x.DaKhoa && !x.DaXoa, ct)
        ?? throw Problem(403, "Tài khoản người dùng không tồn tại hoặc đã bị khóa.");

    private async Task<NguoiDung> EnsureFacultyAsync(int actor, CancellationToken ct) =>
        await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(x =>
            x.MaNguoiDung == actor &&
            x.VaiTroHeThong == VaiTroHeThong.Khoa &&
            !x.DaKhoa &&
            !x.DaXoa, ct)
        ?? throw Problem(403, "Chỉ bộ phận Khoa đang hoạt động mới có quyền duyệt hoặc từ chối yêu cầu ngoại lệ.");

    public async Task<EligibleExceptionTopicView[]> MyLockedTopicsAsync(
        int actor,
        VaiTroHeThong role,
        int? roundId,
        CancellationToken ct)
    {
        await EnsureActiveUserAsync(actor, ct);

        var query = db.DeTais.AsNoTracking()
            .Where(x => db.NhomSinhViens.Any(g => g.MaDeTai == x.MaDeTai && !g.DaXoa) &&
                        (x.KhoaNhomVaGVHD || x.TrangThai == TopicApprovalPolicy.StatusApproved || x.TrangThai == TrangThaiDeTai.Rut));

        if (roundId is > 0)
            query = query.Where(x => x.MaDot == roundId.Value);

        if (role == VaiTroHeThong.SinhVien)
        {
            query = query.Where(x => db.NhomSinhViens.Any(g =>
                g.MaDeTai == x.MaDeTai &&
                !g.DaXoa &&
                (g.MaTruongNhom == actor ||
                 g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao))));
        }
        else if (role == VaiTroHeThong.GiangVien)
        {
            query = query.Where(x => db.VaiTroGiangViens.Any(v =>
                v.MaDeTai == x.MaDeTai &&
                v.MaGiangVien == actor &&
                v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
                v.NgayKetThuc == null));
        }
        else if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin))
        {
            throw Problem(403, "Không có quyền tra cứu đề tài ngoại lệ.");
        }

        var topicIds = await query
            .OrderByDescending(x => x.TrangThai == TopicApprovalPolicy.StatusApproved)
            .ThenByDescending(x => x.NgayCapNhat)
            .Select(x => x.MaDeTai)
            .Take(50)
            .ToListAsync(ct);

        var list = new List<EligibleExceptionTopicView>(topicIds.Count);
        var roundSupervisorsCache = new Dictionary<int, SupervisorCapacityView[]>();

        foreach (var id in topicIds)
        {
            var topic = await db.DeTais.AsNoTracking()
                .Where(x => x.MaDeTai == id)
                .Select(x => new
                {
                    x.MaDeTai,
                    x.MaDot,
                    TenDot = x.DotDangKy.TenDot,
                    x.TenDeTai,
                    x.MoTa,
                    x.MucTieu,
                    x.TrangThai,
                    x.KhoaNhomVaGVHD,
                    x.KhoaTenDeTai
                })
                .SingleAsync(ct);

            var groupId = await db.NhomSinhViens.AsNoTracking()
                .Where(x => x.MaDeTai == id && !x.DaXoa)
                .Select(x => x.MaNhom)
                .FirstAsync(ct);

            var groupView = await groupResearchService.ViewAsync(groupId, ct);

            var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
                .Where(x => x.MaDeTai == id && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)
                .OrderByDescending(x => x.NgayKetThuc == null)
                .ThenByDescending(x => x.NgayPhanCong)
                .Select(x => x.MaGiangVien)
                .FirstOrDefaultAsync(ct);

            var supervisorName = supervisorId == 0
                ? "Chưa phân công"
                : await db.NguoiDungs.AsNoTracking()
                    .Where(x => x.MaNguoiDung == supervisorId)
                    .Select(x => x.HoTen)
                    .FirstOrDefaultAsync(ct) ?? "Không xác định";

            if (!roundSupervisorsCache.TryGetValue(topic.MaDot, out var supervisors))
            {
                supervisors = await groupResearchService.SupervisorsAsync(topic.MaDot, ct);
                roundSupervisorsCache[topic.MaDot] = supervisors;
            }

            list.Add(new EligibleExceptionTopicView(
                topic.MaDeTai,
                TopicApprovalPolicy.FormatTopicCode(topic.MaDeTai),
                topic.MaDot,
                topic.TenDot,
                groupView.MaNhom,
                groupView.MaTruongNhom,
                groupView.TenTruongNhom,
                topic.TenDeTai,
                topic.MoTa,
                topic.MucTieu,
                topic.TrangThai,
                supervisorId,
                supervisorName,
                topic.KhoaNhomVaGVHD,
                topic.KhoaTenDeTai,
                LaTruongNhom: groupView.MaTruongNhom == actor,
                LaGVHD: supervisorId == actor,
                groupView.ThanhVien.Where(m => m.TrangThai == nameof(TrangThaiThanhVienNhom.DaVao)).ToArray(),
                supervisors));
        }

        return list.ToArray();
    }

    public async Task<TopicExceptionView[]> ListAsync(
        int? roundId,
        int? topicId,
        string? kind,
        string? status,
        string? search,
        int actor,
        VaiTroHeThong role,
        CancellationToken ct)
    {
        await EnsureActiveUserAsync(actor, ct);

        var query = db.YeuCaus.AsNoTracking()
            .Where(x => TopicExceptionPolicy.StoredRequestTypes.Contains(x.LoaiYeuCau));

        if (roundId is > 0)
            query = query.Where(x => x.MaDot == roundId.Value);

        if (topicId is > 0)
            query = query.Where(x => x.MaDeTai == topicId.Value);

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            if (Enum.TryParse<TrangThaiYeuCau>(status.Trim(), ignoreCase: true, out var parsedStatus))
                query = query.Where(x => x.TrangThai == parsedStatus);
        }

        if (role == VaiTroHeThong.SinhVien)
        {
            var myTopicIds = await db.NhomSinhViens.AsNoTracking()
                .Where(g => !g.DaXoa && g.MaDeTai != null &&
                            (g.MaTruongNhom == actor ||
                             g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
                .Select(g => g.MaDeTai!.Value)
                .ToArrayAsync(ct);

            query = query.Where(x =>
                x.MaNguoiGui == actor ||
                (x.MaDeTai != null && myTopicIds.Contains(x.MaDeTai.Value)));
        }
        else if (role == VaiTroHeThong.GiangVien)
        {
            var guidedTopicIds = await db.VaiTroGiangViens.AsNoTracking()
                .Where(v => v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)
                .Select(v => v.MaDeTai)
                .Distinct()
                .ToArrayAsync(ct);

            query = query.Where(x =>
                x.MaNguoiGui == actor ||
                (x.MaDeTai != null && guidedTopicIds.Contains(x.MaDeTai.Value)));
        }
        else if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin))
        {
            throw Problem(403, "Không có quyền xem danh sách yêu cầu ngoại lệ.");
        }

        var requestIds = await query
            .OrderByDescending(x => x.TrangThai == TrangThaiYeuCau.ChoDuyet)
            .ThenByDescending(x => x.NgayGui)
            .Select(x => x.MaYeuCau)
            .Take(200)
            .ToListAsync(ct);

        var items = new List<TopicExceptionView>(requestIds.Count);
        foreach (var id in requestIds)
        {
            var view = await BuildExceptionViewAsync(id, ct);
            if (view is not null)
                items.Add(view);
        }

        if (!string.IsNullOrWhiteSpace(kind) &&
            !string.Equals(kind.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedKind = TopicExceptionPolicy.NormalizeExceptionKind(kind);
            items = items
                .Where(x => string.Equals(x.LoaiNgoaiLe, normalizedKind, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            items = items.Where(x =>
                x.MaYeuCauHienThi.ToLowerInvariant().Contains(q) ||
                x.MaDeTaiHienThi.ToLowerInvariant().Contains(q) ||
                x.TenDeTai.ToLowerInvariant().Contains(q) ||
                x.TenLoaiNgoaiLe.ToLowerInvariant().Contains(q) ||
                x.TenNguoiGui.ToLowerInvariant().Contains(q) ||
                x.TenTruongNhom.ToLowerInvariant().Contains(q) ||
                x.TenGVHD.ToLowerInvariant().Contains(q) ||
                x.LyDo.ToLowerInvariant().Contains(q)).ToList();
        }

        return items.ToArray();
    }

    public async Task<TopicExceptionDetailView> DetailAsync(
        int requestId,
        int actor,
        VaiTroHeThong role,
        CancellationToken ct)
    {
        await EnsureActiveUserAsync(actor, ct);

        var view = await BuildExceptionViewAsync(requestId, ct)
            ?? throw Problem(404, $"Không tìm thấy yêu cầu ngoại lệ #{requestId}.");

        await EnsureCanReadTopicExceptionAsync(view.MaDeTai, view.MaNhom, view.MaNguoiGui, actor, role, ct);

        var topicSummary = await TopicSummaryInternalAsync(view.MaDeTai, ct);
        var groupView = await groupResearchService.ViewAsync(view.MaNhom, ct);
        var history = await db.NhatKyHeThongs.AsNoTracking()
            .Where(x => x.MaDeTai == view.MaDeTai ||
                        (x.LoaiThucThe == "DeTai" && x.MaThucThe == view.MaDeTai) ||
                        (x.LoaiThucThe == "NhomSinhVien" && x.MaThucThe == view.MaNhom) ||
                        (x.LoaiThucThe == "YeuCau" && x.MaThucThe == requestId))
            .OrderByDescending(x => x.ThoiGian)
            .Take(50)
            .Select(x => new TopicHistoryView(x.ThoiGian, x.HanhDong, x.LyDo, x.GiaTriCu, x.GiaTriMoi,
                x.NguoiDung == null ? null : x.NguoiDung.HoTen))
            .ToArrayAsync(ct);

        return new TopicExceptionDetailView(view, topicSummary, groupView, history);
    }

    public async Task<TopicExceptionDetailView> CreateAsync(
        int topicId,
        CreateTopicExceptionRequest request,
        int actor,
        VaiTroHeThong role,
        CancellationToken ct)
    {
        var sender = await EnsureActiveUserAsync(actor, ct);

        var effectiveTopicId = topicId > 0 ? topicId : request.MaDeTai;
        if (effectiveTopicId <= 0)
            throw Problem(422, "Vui lòng chọn đề tài cần gửi yêu cầu ngoại lệ.");

        var normalizedKind = TopicExceptionPolicy.NormalizeExceptionKind(request.LoaiNgoaiLe);
        if (!TopicExceptionPolicy.IsValidExceptionKind(normalizedKind))
            throw Problem(422, "Loại yêu cầu ngoại lệ không hợp lệ (chỉ nhận RutNhom, RutDeTai, DoiGVHD, DoiThanhVien, DoiChuNhiem, DoiTenDeTai).");

        var reason = request.LyDo?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(reason))
            throw Problem(422, "Yêu cầu ngoại lệ bắt buộc phải ghi rõ lý do.");

        await using var tx = await BeginAsync(ct);

        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == effectiveTopicId, ct)
            ?? throw Problem(404, $"Không tìm thấy đề tài #{effectiveTopicId}.");

        var group = await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaDeTai == effectiveTopicId && !x.DaXoa, ct)
            ?? throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(effectiveTopicId)} chưa gắn với nhóm nghiên cứu hợp lệ.");

        var isGroupLeader = group.MaTruongNhom == actor;
        var isGroupMember = await db.ThanhVienNhoms.AsNoTracking().AnyAsync(x =>
            x.MaNhom == group.MaNhom &&
            x.MaSinhVien == actor &&
            x.TrangThai == TrangThaiThanhVienNhom.DaVao, ct);
        var activeSupervisor = await db.VaiTroGiangViens.AsNoTracking().FirstOrDefaultAsync(x =>
            x.MaDeTai == effectiveTopicId &&
            x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
            x.NgayKetThuc == null, ct);
        var isActiveSupervisor = activeSupervisor?.MaGiangVien == actor;

        if (!isGroupLeader && !isGroupMember && !isActiveSupervisor)
            throw Problem(403, "Bạn không liên quan đến đề tài này nên không có quyền gửi yêu cầu ngoại lệ.");

        if (!TopicExceptionPolicy.CanActorSubmitException(role, isGroupLeader, isGroupMember, isActiveSupervisor, normalizedKind))
        {
            throw Problem(403, role == VaiTroHeThong.SinhVien
                ? "Chỉ Chủ nhiệm đề tài mới được gửi loại yêu cầu ngoại lệ này; thành viên nhóm chỉ được gửi yêu cầu rút khỏi nhóm."
                : "Bạn không có quyền gửi loại yêu cầu ngoại lệ này cho đề tài.");
        }

        if (!TopicExceptionPolicy.CanTopicAcceptException(topic.TrangThai, topic.KhoaNhomVaGVHD, topic.DaLuuTru))
            throw Problem(409, $"Chỉ đề tài đã được Khoa duyệt và đang khóa Nhóm & GVHD mới áp dụng quy trình ngoại lệ (trạng thái hiện tại: {topic.TrangThai}).");

        var hasPendingSameKind = await db.YeuCaus.AsNoTracking().AnyAsync(x =>
            x.MaDeTai == effectiveTopicId &&
            x.TrangThai == TrangThaiYeuCau.ChoDuyet &&
            (x.LoaiYeuCau == normalizedKind ||
             (normalizedKind == TopicExceptionPolicy.KindLeaveGroup && x.LoaiYeuCau == TopicExceptionPolicy.LegacyLeaveGroup) ||
             (normalizedKind == TopicExceptionPolicy.KindChangeMember && x.LoaiYeuCau == TopicExceptionPolicy.LegacyChangeMember)), ct);

        if (hasPendingSameKind)
            throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(effectiveTopicId)} đang có một yêu cầu '{TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)}' chờ Khoa xét duyệt.");

        var rules = await db.CauHinhDots.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaDot == topic.MaDot, ct)
            ?? throw Problem(409, "Đợt nghiên cứu chưa có cấu hình chính thức.");

        var payload = await ValidateAndBuildPayloadAsync(
            topic,
            group,
            rules,
            activeSupervisor,
            normalizedKind,
            request,
            actor,
            role,
            isGroupLeader,
            ct);

        var now = DateTimeOffset.UtcNow;
        var entity = new YeuCau
        {
            MaDot = topic.MaDot,
            MaDeTai = topic.MaDeTai,
            MaNguoiGui = actor,
            LoaiYeuCau = normalizedKind,
            LyDo = reason,
            NoiDungDeXuat = JsonSerializer.Serialize(payload, Json),
            TrangThai = TrangThaiYeuCau.ChoDuyet,
            NgayGui = now
        };

        db.YeuCaus.Add(entity);
        await db.SaveChangesAsync(ct);

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topic.MaDeTai,
            HanhDong = HanhDongNhatKy.Add,
            LoaiThucThe = "DeTai",
            MaThucThe = topic.MaDeTai,
            GiaTriCu = JsonSerializer.Serialize(payload.GiaTriTruoc, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = $"GuiYeuCauNgoaiLe_{normalizedKind}",
                maYeuCau = entity.MaYeuCau,
                loaiNgoaiLe = normalizedKind,
                trangThaiYeuCau = TrangThaiYeuCau.ChoDuyet.ToString(),
                giaTriDeXuat = payload.GiaTriSau
            }, Json),
            LyDo = $"Gửi yêu cầu ngoại lệ ({TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)}): {reason}",
            ThoiGian = now
        });

        var notifyTitle = $"Yêu cầu ngoại lệ mới: {TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)}";
        var notifyContent = $"{sender.HoTen} đã gửi yêu cầu '{TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)}' cho đề tài '{topic.TenDeTai}'. Lý do: {reason}";

        if (group.MaTruongNhom != actor)
            AddNotification(group.MaTruongNhom, notifyTitle, notifyContent, topic.MaDeTai, now);
        if (activeSupervisor is not null && activeSupervisor.MaGiangVien != actor)
            AddNotification(activeSupervisor.MaGiangVien, notifyTitle, notifyContent, topic.MaDeTai, now);

        var facultyUserIds = await db.NguoiDungs.AsNoTracking()
            .Where(x => x.VaiTroHeThong == VaiTroHeThong.Khoa && !x.DaKhoa && !x.DaXoa)
            .Select(x => x.MaNguoiDung)
            .Take(10)
            .ToListAsync(ct);
        foreach (var facultyId in facultyUserIds)
            AddNotification(facultyId, notifyTitle, notifyContent, topic.MaDeTai, now);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await DetailAsync(entity.MaYeuCau, actor, role, ct);
    }

    public async Task<TopicExceptionDetailView> ApproveAsync(
        int requestId,
        ApproveTopicExceptionRequest? request,
        int actor,
        CancellationToken ct)
    {
        await EnsureFacultyAsync(actor, ct);

        await using var tx = await BeginAsync(ct);

        var yeuCau = await db.YeuCaus.FirstOrDefaultAsync(x => x.MaYeuCau == requestId, ct)
            ?? throw Problem(404, $"Không tìm thấy yêu cầu ngoại lệ #{requestId}.");

        if (!TopicExceptionPolicy.StoredRequestTypes.Contains(yeuCau.LoaiYeuCau))
            throw Problem(422, $"Yêu cầu #{requestId} không phải là yêu cầu ngoại lệ sau khóa.");

        if (yeuCau.TrangThai != TrangThaiYeuCau.ChoDuyet)
            throw Problem(409, $"Yêu cầu ngoại lệ {TopicExceptionPolicy.FormatRequestCode(requestId)} đã được xử lý trước đó (trạng thái: {yeuCau.TrangThai}).");

        var stored = ParsePayload(yeuCau.LoaiYeuCau, yeuCau.MaDeTai, yeuCau.MaNguoiGui, yeuCau.NoiDungDeXuat);
        var topicId = yeuCau.MaDeTai ?? stored.MaDeTai;
        if (topicId <= 0 && stored.MaNhom > 0)
        {
            topicId = await db.NhomSinhViens.AsNoTracking()
                .Where(g => g.MaNhom == stored.MaNhom && !g.DaXoa)
                .Select(g => g.MaDeTai ?? 0)
                .FirstOrDefaultAsync(ct);
        }

        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct)
            ?? throw Problem(404, $"Không tìm thấy đề tài liên quan đến yêu cầu ngoại lệ #{requestId}.");

        var group = await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaDeTai == topic.MaDeTai && !x.DaXoa, ct)
            ?? throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(topic.MaDeTai)} chưa gắn với nhóm nghiên cứu hợp lệ.");

        if (!TopicExceptionPolicy.CanTopicAcceptException(topic.TrangThai, topic.KhoaNhomVaGVHD, topic.DaLuuTru))
            throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(topic.MaDeTai)} không còn ở trạng thái khóa hợp lệ để áp dụng ngoại lệ (trạng thái hiện tại: {topic.TrangThai}).");

        var rules = await db.CauHinhDots.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaDot == topic.MaDot, ct)
            ?? throw Problem(409, "Đợt nghiên cứu chưa có cấu hình chính thức.");

        var normalizedKind = TopicExceptionPolicy.NormalizeExceptionKind(stored.LoaiNgoaiLe);
        var now = DateTimeOffset.UtcNow;
        var previousLockGroupAndSupervisor = topic.KhoaNhomVaGVHD;
        var previousLockTitle = topic.KhoaTenDeTai;

        // Bước 1: Mở khóa tạm thời có phạm vi (Scoped Temporary Unlock)
        topic.KhoaNhomVaGVHD = false;
        if (normalizedKind is TopicExceptionPolicy.KindChangeTitle or TopicExceptionPolicy.KindWithdrawTopic)
            topic.KhoaTenDeTai = false;

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topic.MaDeTai,
            HanhDong = HanhDongNhatKy.Unlock,
            LoaiThucThe = "DeTai",
            MaThucThe = topic.MaDeTai,
            GiaTriCu = JsonSerializer.Serialize(new
            {
                khoaNhomVaGVHD = previousLockGroupAndSupervisor,
                khoaTenDeTai = previousLockTitle
            }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "MoKhoaTamThoiNgoaiLe",
                maYeuCau = yeuCau.MaYeuCau,
                loaiNgoaiLe = normalizedKind,
                phamViMoKhoa = TopicExceptionPolicy.GetUnlockScopeLabel(normalizedKind),
                khoaNhomVaGVHD = topic.KhoaNhomVaGVHD,
                khoaTenDeTai = topic.KhoaTenDeTai
            }, Json),
            LyDo = $"Mở khóa tạm thời có phạm vi để áp dụng yêu cầu ngoại lệ {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)} ({TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)})",
            ThoiGian = now
        });

        // Bước 2: Kiểm tra lại ràng buộc & Áp dụng thay đổi
        var appliedPayload = await ApplyExceptionChangeCoreAsync(
            yeuCau,
            stored,
            normalizedKind,
            topic,
            group,
            rules,
            actor,
            now,
            ct);

        // Bước 3: Khóa lại (Re-lock) sau khi áp dụng thay đổi
        var postLockState = TopicExceptionPolicy.ResolvePostApprovalLockState(
            normalizedKind,
            previousLockGroupAndSupervisor,
            previousLockTitle,
            topic.TrangThai);

        topic.TrangThai = postLockState.NextTopicStatus;
        topic.KhoaNhomVaGVHD = postLockState.RelockGroupAndSupervisor;
        topic.KhoaTenDeTai = postLockState.RelockTitle;
        if (postLockState.ArchiveTopic)
        {
            topic.DaLuuTru = true;
            topic.NgayLuuTru = now;
        }
        topic.NgayCapNhat = now;

        var note = string.IsNullOrWhiteSpace(request?.GhiChu)
            ? $"Khoa đã phê duyệt yêu cầu ngoại lệ ({TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)}), áp dụng thay đổi và khóa lại đề tài."
            : request!.GhiChu!.Trim();

        var finalPayload = appliedPayload with
        {
            DaMoKhoaTamThoi = true,
            DaKhoaLaiSauDuyet = true,
            KhongPhatSinhLenhCam = !postLockState.CreateAcademicBan
        };

        yeuCau.LoaiYeuCau = normalizedKind;
        yeuCau.MaDeTai = topic.MaDeTai;
        yeuCau.NoiDungDeXuat = JsonSerializer.Serialize(finalPayload, Json);
        yeuCau.TrangThai = TrangThaiYeuCau.DaDuyet;
        yeuCau.MaNguoiDuyet = actor;
        yeuCau.NgayDuyet = now;
        yeuCau.GhiChuDuyet = note;

        // Bước 4: Ghi nhật ký hệ thống giá trị Trước và Sau + Khóa lại
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topic.MaDeTai,
            HanhDong = HanhDongNhatKy.Approve,
            LoaiThucThe = "DeTai",
            MaThucThe = topic.MaDeTai,
            GiaTriCu = JsonSerializer.Serialize(finalPayload.GiaTriTruoc, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = $"KhoaDuyetNgoaiLe_{normalizedKind}",
                maYeuCau = yeuCau.MaYeuCau,
                loaiNgoaiLe = normalizedKind,
                moKhoaTamThoi = true,
                daKhoaLai = true,
                khongPhatSinhLenhCam = finalPayload.KhongPhatSinhLenhCam,
                giaTriSau = finalPayload.GiaTriSau
            }, Json),
            LyDo = $"Khoa duyệt ngoại lệ {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)} ({TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)}): {note}",
            ThoiGian = now.AddMilliseconds(1)
        });

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topic.MaDeTai,
            HanhDong = HanhDongNhatKy.Lock,
            LoaiThucThe = "DeTai",
            MaThucThe = topic.MaDeTai,
            GiaTriCu = JsonSerializer.Serialize(new
            {
                khoaNhomVaGVHD = false,
                khoaTenDeTai = false
            }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "KhoaLaiSauNgoaiLe",
                maYeuCau = yeuCau.MaYeuCau,
                trangThaiDeTai = topic.TrangThai,
                khoaNhomVaGVHD = topic.KhoaNhomVaGVHD,
                khoaTenDeTai = topic.KhoaTenDeTai,
                daLuuTru = topic.DaLuuTru
            }, Json),
            LyDo = $"Khóa lại đề tài sau khi áp dụng ngoại lệ {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)}",
            ThoiGian = now.AddMilliseconds(2)
        });

        // Bước 5: Gửi thông báo kết quả
        var notifyTitle = $"Khoa đã phê duyệt yêu cầu ngoại lệ ({TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)})";
        var notifyContent = $"Yêu cầu {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)} của đề tài '{topic.TenDeTai}' đã được Khoa phê duyệt. Thay đổi đã được áp dụng và đề tài đã khóa lại. Ghi chú: {note}";

        var recipients = new HashSet<int> { yeuCau.MaNguoiGui, group.MaTruongNhom };
        if (finalPayload.MaGVHDCu is > 0)
            recipients.Add(finalPayload.MaGVHDCu.Value);
        if (finalPayload.MaGVHDMoi is > 0)
            recipients.Add(finalPayload.MaGVHDMoi.Value);
        if (finalPayload.MaSinhVienCu is > 0)
            recipients.Add(finalPayload.MaSinhVienCu.Value);
        if (finalPayload.MaSinhVienMoi is > 0)
            recipients.Add(finalPayload.MaSinhVienMoi.Value);
        if (finalPayload.MaChuNhiemMoi is > 0)
            recipients.Add(finalPayload.MaChuNhiemMoi.Value);

        foreach (var recipientId in recipients)
            AddNotification(recipientId, notifyTitle, notifyContent, topic.MaDeTai, now);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await DetailAsync(requestId, actor, VaiTroHeThong.Khoa, ct);
    }

    public async Task<TopicExceptionDetailView> RejectAsync(
        int requestId,
        RejectTopicExceptionRequest request,
        int actor,
        CancellationToken ct)
    {
        await EnsureFacultyAsync(actor, ct);

        var reason = request.LyDo?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(reason))
            throw Problem(422, "Từ chối yêu cầu ngoại lệ bắt buộc phải nhập lý do.");

        await using var tx = await BeginAsync(ct);

        var yeuCau = await db.YeuCaus.FirstOrDefaultAsync(x => x.MaYeuCau == requestId, ct)
            ?? throw Problem(404, $"Không tìm thấy yêu cầu ngoại lệ #{requestId}.");

        if (!TopicExceptionPolicy.StoredRequestTypes.Contains(yeuCau.LoaiYeuCau))
            throw Problem(422, $"Yêu cầu #{requestId} không phải là yêu cầu ngoại lệ sau khóa.");

        if (yeuCau.TrangThai != TrangThaiYeuCau.ChoDuyet)
            throw Problem(409, $"Yêu cầu ngoại lệ {TopicExceptionPolicy.FormatRequestCode(requestId)} đã được xử lý trước đó (trạng thái: {yeuCau.TrangThai}).");

        var stored = ParsePayload(yeuCau.LoaiYeuCau, yeuCau.MaDeTai, yeuCau.MaNguoiGui, yeuCau.NoiDungDeXuat);
        var topicId = yeuCau.MaDeTai ?? stored.MaDeTai;
        if (topicId <= 0 && stored.MaNhom > 0)
        {
            topicId = await db.NhomSinhViens.AsNoTracking()
                .Where(g => g.MaNhom == stored.MaNhom && !g.DaXoa)
                .Select(g => g.MaDeTai ?? 0)
                .FirstOrDefaultAsync(ct);
        }

        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct)
            ?? throw Problem(404, $"Không tìm thấy đề tài liên quan đến yêu cầu ngoại lệ #{requestId}.");

        var group = await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaDeTai == topic.MaDeTai && !x.DaXoa, ct)
            ?? throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(topic.MaDeTai)} chưa gắn với nhóm nghiên cứu hợp lệ.");

        var normalizedKind = TopicExceptionPolicy.NormalizeExceptionKind(stored.LoaiNgoaiLe);
        var now = DateTimeOffset.UtcNow;

        yeuCau.TrangThai = TrangThaiYeuCau.TuChoi;
        yeuCau.MaNguoiDuyet = actor;
        yeuCau.NgayDuyet = now;
        yeuCau.GhiChuDuyet = reason;

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topic.MaDeTai,
            HanhDong = HanhDongNhatKy.Reject,
            LoaiThucThe = "DeTai",
            MaThucThe = topic.MaDeTai,
            GiaTriCu = JsonSerializer.Serialize(stored.GiaTriTruoc ?? new
            {
                trangThaiYeuCau = TrangThaiYeuCau.ChoDuyet.ToString(),
                trangThaiDeTai = topic.TrangThai,
                khoaNhomVaGVHD = topic.KhoaNhomVaGVHD
            }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = $"KhoaTuChoiNgoaiLe_{normalizedKind}",
                maYeuCau = yeuCau.MaYeuCau,
                loaiNgoaiLe = normalizedKind,
                trangThaiYeuCau = TrangThaiYeuCau.TuChoi.ToString(),
                lyDoTuChoi = reason,
                giuNguyenKhoa = topic.KhoaNhomVaGVHD
            }, Json),
            LyDo = $"Khoa từ chối ngoại lệ {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)} ({TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)}): {reason}",
            ThoiGian = now
        });

        var notifyTitle = $"Khoa đã từ chối yêu cầu ngoại lệ ({TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind)})";
        var notifyContent = $"Yêu cầu {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)} của đề tài '{topic.TenDeTai}' đã bị Khoa từ chối. Đề tài giữ nguyên trạng thái khóa. Lý do: {reason}";

        var recipients = new HashSet<int> { yeuCau.MaNguoiGui, group.MaTruongNhom };
        var activeSupervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaDeTai == topic.MaDeTai && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && x.NgayKetThuc == null)
            .Select(x => x.MaGiangVien)
            .FirstOrDefaultAsync(ct);
        if (activeSupervisorId > 0)
            recipients.Add(activeSupervisorId);

        foreach (var recipientId in recipients)
            AddNotification(recipientId, notifyTitle, notifyContent, topic.MaDeTai, now);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await DetailAsync(requestId, actor, VaiTroHeThong.Khoa, ct);
    }

    private async Task<StoredExceptionPayload> ValidateAndBuildPayloadAsync(
        DeTai topic,
        NhomSinhVien group,
        CauHinhDot rules,
        VaiTroGiangVien? activeSupervisor,
        string normalizedKind,
        CreateTopicExceptionRequest request,
        int actor,
        VaiTroHeThong role,
        bool isGroupLeader,
        CancellationToken ct)
    {
        var currentLeader = await db.NguoiDungs.AsNoTracking()
            .Where(x => x.MaNguoiDung == group.MaTruongNhom)
            .Select(x => new { x.MaNguoiDung, x.HoTen, x.MaSo })
            .SingleAsync(ct);

        var currentSupervisorId = activeSupervisor?.MaGiangVien ?? 0;
        var currentSupervisorName = currentSupervisorId == 0
            ? "Chưa phân công"
            : await db.NguoiDungs.AsNoTracking()
                .Where(x => x.MaNguoiDung == currentSupervisorId)
                .Select(x => x.HoTen)
                .FirstOrDefaultAsync(ct) ?? "Không xác định";

        var activeMembers = await db.ThanhVienNhoms.AsNoTracking()
            .Where(x => x.MaNhom == group.MaNhom && x.TrangThai == TrangThaiThanhVienNhom.DaVao)
            .OrderBy(x => x.NgayMoi)
            .Select(x => new
            {
                x.MaThanhVien,
                x.MaSinhVien,
                x.SinhVien.HoTen,
                x.SinhVien.MaSo
            })
            .ToListAsync(ct);

        switch (normalizedKind)
        {
            case TopicExceptionPolicy.KindLeaveGroup:
            {
                var targetStudentId = request.MaSinhVienCu ?? (role == VaiTroHeThong.SinhVien ? actor : 0);
                if (role == VaiTroHeThong.SinhVien && !isGroupLeader && targetStudentId != actor)
                    throw Problem(403, "Thành viên nhóm chỉ có thể gửi yêu cầu rút chính mình khỏi nhóm.");

                if (targetStudentId <= 0)
                    throw Problem(422, "Vui lòng chọn thành viên cần rút khỏi nhóm.");

                var targetMember = activeMembers.FirstOrDefault(x => x.MaSinhVien == targetStudentId)
                    ?? throw Problem(422, "Sinh viên được chọn không phải là thành viên đang tham gia nhóm.");

                if (targetStudentId == group.MaTruongNhom)
                    throw Problem(422, "Chủ nhiệm đề tài không thể rút nhóm trực tiếp khi chưa chuyển quyền Chủ nhiệm. Vui lòng gửi yêu cầu 'Đổi Chủ nhiệm' trước hoặc chọn 'Rút đề tài'.");

                var countCheck = TopicExceptionPolicy.ValidateMemberCountAfterChange(
                    activeMembers.Count,
                    TopicExceptionPolicy.KindLeaveGroup,
                    rules.SoTVToiThieu,
                    rules.SoTVToiDa);
                if (!countCheck.Valid)
                    throw Problem(422, countCheck.Error!);

                var beforeMembersText = string.Join(", ", activeMembers.Select(m => $"{m.HoTen} ({m.MaSo})"));
                var afterMembers = activeMembers.Where(m => m.MaSinhVien != targetStudentId).ToList();
                var afterMembersText = string.Join(", ", afterMembers.Select(m => $"{m.HoTen} ({m.MaSo})"));

                var comparisons = new[]
                {
                    new TopicExceptionComparisonField(
                        "ThanhVienRoiNhom",
                        "Thành viên rút khỏi nhóm",
                        $"{targetMember.HoTen} ({targetMember.MaSo}) — Đang tham gia",
                        $"{targetMember.HoTen} ({targetMember.MaSo}) — Đã rời nhóm (DaRoi)"),
                    new TopicExceptionComparisonField(
                        "SoLuongThanhVien",
                        "Số lượng thành viên nhóm",
                        $"{activeMembers.Count} thành viên ({beforeMembersText})",
                        $"{afterMembers.Count} thành viên ({afterMembersText})")
                };

                return new StoredExceptionPayload(
                    LoaiNgoaiLe: normalizedKind,
                    MaNhom: group.MaNhom,
                    MaDeTai: topic.MaDeTai,
                    MaSinhVienCu: targetMember.MaSinhVien,
                    TenSinhVienCu: targetMember.HoTen,
                    MaSoSinhVienCu: targetMember.MaSo,
                    TomTatTruoc: $"Nhóm #{group.MaNhom} ({activeMembers.Count} TV): {beforeMembersText}",
                    TomTatSau: $"Nhóm #{group.MaNhom} ({afterMembers.Count} TV): Rút {targetMember.HoTen} ({targetMember.MaSo})",
                    GiaTriTruoc: new
                    {
                        maNhom = group.MaNhom,
                        soThanhVien = activeMembers.Count,
                        thanhVien = activeMembers.Select(m => new { m.MaSinhVien, m.HoTen, m.MaSo, trangThai = "DaVao" })
                    },
                    GiaTriSau: new
                    {
                        maNhom = group.MaNhom,
                        soThanhVien = afterMembers.Count,
                        sinhVienRoiNhom = new { targetMember.MaSinhVien, targetMember.HoTen, targetMember.MaSo, trangThai = "DaRoi" },
                        thanhVienConLai = afterMembers.Select(m => new { m.MaSinhVien, m.HoTen, m.MaSo, trangThai = "DaVao" })
                    },
                    SoSanhTruocSau: comparisons);
            }

            case TopicExceptionPolicy.KindWithdrawTopic:
            {
                var comparisons = new[]
                {
                    new TopicExceptionComparisonField(
                        "TrangThaiDeTai",
                        "Trạng thái đề tài",
                        $"{topic.TrangThai} (Đang thực hiện — Đã khóa Nhóm & GVHD)",
                        "Rut (Đã rút có phê duyệt của Khoa)"),
                    new TopicExceptionComparisonField(
                        "LuuTruHoSo",
                        "Lưu trữ & Lệnh cấm học vụ",
                        "Chưa lưu trữ",
                        "Lưu trữ kèm nhãn 'Rút' — KHÔNG phát sinh lệnh cấm đăng ký")
                };

                return new StoredExceptionPayload(
                    LoaiNgoaiLe: normalizedKind,
                    MaNhom: group.MaNhom,
                    MaDeTai: topic.MaDeTai,
                    MaGVHDCu: currentSupervisorId,
                    TenGVHDCu: currentSupervisorName,
                    TomTatTruoc: $"Đề tài {TopicApprovalPolicy.FormatTopicCode(topic.MaDeTai)} đang ở trạng thái '{topic.TrangThai}' (GVHD: {currentSupervisorName})",
                    TomTatSau: $"Chuyển trạng thái sang 'Rut', lưu trữ hồ sơ kèm nhãn, giải phóng phân công GVHD, không phát sinh lệnh cấm đăng ký",
                    GiaTriTruoc: new
                    {
                        maDeTai = topic.MaDeTai,
                        tenDeTai = topic.TenDeTai,
                        trangThai = topic.TrangThai,
                        daLuuTru = topic.DaLuuTru,
                        khoaNhomVaGVHD = topic.KhoaNhomVaGVHD,
                        maGVHD = currentSupervisorId,
                        tenGVHD = currentSupervisorName
                    },
                    GiaTriSau: new
                    {
                        maDeTai = topic.MaDeTai,
                        tenDeTai = topic.TenDeTai,
                        trangThai = TrangThaiDeTai.Rut,
                        daLuuTru = true,
                        khoaNhomVaGVHD = true,
                        phatSinhLenhCam = false
                    },
                    SoSanhTruocSau: comparisons,
                    KhongPhatSinhLenhCam: true);
            }

            case TopicExceptionPolicy.KindChangeSupervisor:
            {
                var newSupervisorId = request.MaGVHDMoi ?? 0;
                if (newSupervisorId <= 0)
                    throw Problem(422, "Vui lòng chọn giảng viên hướng dẫn (GVHD) mới.");

                var newSupervisor = await db.NguoiDungs.AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.MaNguoiDung == newSupervisorId &&
                        x.VaiTroHeThong == VaiTroHeThong.GiangVien &&
                        !x.DaKhoa &&
                        !x.DaXoa, ct)
                    ?? throw Problem(422, "Giảng viên hướng dẫn mới không tồn tại hoặc đã bị khóa.");

                var isReviewer = await db.VaiTroGiangViens.AsNoTracking().AnyAsync(x =>
                    x.MaDeTai == topic.MaDeTai &&
                    x.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB &&
                    x.MaGiangVien == newSupervisorId &&
                    x.NgayKetThuc == null, ct);

                var capacity = await groupResearchService.CapacityAsync(newSupervisorId, topic.MaDot, ct);
                var supervisorCheck = TopicExceptionPolicy.ValidateSupervisorConstraint(
                    currentSupervisorId,
                    newSupervisorId,
                    capacity.DaNhan + capacity.DangChoDuyet,
                    capacity.GioiHan,
                    isReviewer);

                if (!supervisorCheck.Valid)
                    throw Problem(422, supervisorCheck.Error!);

                var comparisons = new[]
                {
                    new TopicExceptionComparisonField(
                        "GVHD",
                        "Giảng viên hướng dẫn (GVHD)",
                        $"{currentSupervisorName} (#{currentSupervisorId})",
                        $"{newSupervisor.HoTen} (#{newSupervisor.MaNguoiDung}) — Đang nhận {capacity.DaNhan}/{capacity.GioiHan} đề tài"),
                    new TopicExceptionComparisonField(
                        "KiemTraGVPB",
                        "Kiểm tra xung đột GVPB & Tải hướng dẫn",
                        "Đang khóa phân công GVHD",
                        $"Hợp lệ (Khác GVPB, còn trống {capacity.ConLai} suất hướng dẫn)")
                };

                return new StoredExceptionPayload(
                    LoaiNgoaiLe: normalizedKind,
                    MaNhom: group.MaNhom,
                    MaDeTai: topic.MaDeTai,
                    MaGVHDCu: currentSupervisorId,
                    TenGVHDCu: currentSupervisorName,
                    MaGVHDMoi: newSupervisor.MaNguoiDung,
                    TenGVHDMoi: newSupervisor.HoTen,
                    TomTatTruoc: $"GVHD hiện tại: {currentSupervisorName}",
                    TomTatSau: $"GVHD mới: {newSupervisor.HoTen} (Tải hiện tại: {capacity.DaNhan}/{capacity.GioiHan})",
                    GiaTriTruoc: new
                    {
                        maGVHD = currentSupervisorId,
                        tenGVHD = currentSupervisorName,
                        loaiVaiTro = LoaiVaiTroGiangVien.GVHD.ToString()
                    },
                    GiaTriSau: new
                    {
                        maGVHD = newSupervisor.MaNguoiDung,
                        tenGVHD = newSupervisor.HoTen,
                        loaiVaiTro = LoaiVaiTroGiangVien.GVHD.ToString(),
                        taiHuongDan = $"{capacity.DaNhan + 1}/{capacity.GioiHan}"
                    },
                    SoSanhTruocSau: comparisons);
            }

            case TopicExceptionPolicy.KindChangeMember:
            {
                var action = string.IsNullOrWhiteSpace(request.LoaiThayDoiThanhVien)
                    ? (request.MaSinhVienCu is > 0 && (request.MaSinhVienMoi is > 0 || !string.IsNullOrWhiteSpace(request.MaSoSinhVienMoi))
                        ? TopicExceptionPolicy.MemberActionReplace
                        : request.MaSinhVienCu is > 0
                            ? TopicExceptionPolicy.MemberActionRemove
                            : TopicExceptionPolicy.MemberActionAdd)
                    : request.LoaiThayDoiThanhVien.Trim();

                if (!TopicExceptionPolicy.IsValidMemberAction(action))
                    throw Problem(422, "Hình thức đổi thành viên không hợp lệ (chỉ nhận ThemThanhVien, BoThanhVien, ThayTheThanhVien).");

                var countCheck = TopicExceptionPolicy.ValidateMemberCountAfterChange(
                    activeMembers.Count,
                    action,
                    rules.SoTVToiThieu,
                    rules.SoTVToiDa);
                if (!countCheck.Valid)
                    throw Problem(422, countCheck.Error!);

                int? oldStudentId = null;
                string? oldStudentName = null;
                string? oldStudentCode = null;

                if (action is TopicExceptionPolicy.MemberActionRemove or TopicExceptionPolicy.MemberActionReplace)
                {
                    var targetOldId = request.MaSinhVienCu ?? 0;
                    if (targetOldId <= 0)
                        throw Problem(422, "Vui lòng chọn thành viên hiện tại trong nhóm cần bớt hoặc thay thế.");
                    if (targetOldId == group.MaTruongNhom)
                        throw Problem(422, "Không thể bớt hoặc thay thế trực tiếp Chủ nhiệm đề tài. Vui lòng thực hiện Đổi Chủ nhiệm trước.");

                    var oldMember = activeMembers.FirstOrDefault(x => x.MaSinhVien == targetOldId)
                        ?? throw Problem(422, "Sinh viên cần bớt/thay thế không phải là thành viên đang tham gia nhóm.");

                    oldStudentId = oldMember.MaSinhVien;
                    oldStudentName = oldMember.HoTen;
                    oldStudentCode = oldMember.MaSo;
                }

                int? newStudentId = null;
                string? newStudentName = null;
                string? newStudentCode = null;

                if (action is TopicExceptionPolicy.MemberActionAdd or TopicExceptionPolicy.MemberActionReplace)
                {
                    var resolvedNewStudent = await ResolveNewStudentAsync(request.MaSinhVienMoi, request.MaSoSinhVienMoi, ct);
                    if (activeMembers.Any(x => x.MaSinhVien == resolvedNewStudent.MaNguoiDung))
                        throw Problem(422, $"Sinh viên {resolvedNewStudent.HoTen} ({resolvedNewStudent.MaSo}) đã là thành viên trong nhóm.");

                    var eligibility = await groupResearchService.EligibilityAsync(topic.MaDot, resolvedNewStudent.MaNguoiDung, ct);
                    if (!eligibility.HopLe)
                        throw Problem(422, $"Thành viên mới {resolvedNewStudent.HoTen} ({resolvedNewStudent.MaSo}) không đủ điều kiện: {string.Join(" ", eligibility.Loi)}");

                    newStudentId = resolvedNewStudent.MaNguoiDung;
                    newStudentName = resolvedNewStudent.HoTen;
                    newStudentCode = resolvedNewStudent.MaSo;
                }

                var beforeMembersText = string.Join(", ", activeMembers.Select(m => $"{m.HoTen} ({m.MaSo})"));
                var afterMemberLabels = activeMembers
                    .Where(m => m.MaSinhVien != oldStudentId)
                    .Select(m => $"{m.HoTen} ({m.MaSo})")
                    .ToList();
                if (newStudentId is > 0)
                    afterMemberLabels.Add($"{newStudentName} ({newStudentCode})");
                var afterMembersText = string.Join(", ", afterMemberLabels);

                var actionLabel = action switch
                {
                    TopicExceptionPolicy.MemberActionAdd => $"Thêm thành viên {newStudentName} ({newStudentCode})",
                    TopicExceptionPolicy.MemberActionRemove => $"Bớt thành viên {oldStudentName} ({oldStudentCode})",
                    _ => $"Thay thế {oldStudentName} ({oldStudentCode}) bằng {newStudentName} ({newStudentCode})"
                };

                var comparisons = new[]
                {
                    new TopicExceptionComparisonField(
                        "ThayDoiThanhVien",
                        "Nội dung thay đổi thành viên",
                        oldStudentId is > 0 ? $"{oldStudentName} ({oldStudentCode})" : "Chưa có trong nhóm",
                        newStudentId is > 0 ? $"{newStudentName} ({newStudentCode}) — Đủ tín chỉ, hợp lệ" : $"Rời nhóm ({oldStudentName})"),
                    new TopicExceptionComparisonField(
                        "DanhSachThanhVien",
                        "Thành phần nhóm (Trước -> Sau)",
                        $"{activeMembers.Count} TV: {beforeMembersText}",
                        $"{countCheck.NextCount} TV: {afterMembersText}")
                };

                return new StoredExceptionPayload(
                    LoaiNgoaiLe: normalizedKind,
                    MaNhom: group.MaNhom,
                    MaDeTai: topic.MaDeTai,
                    LoaiThayDoiThanhVien: action,
                    MaSinhVienCu: oldStudentId,
                    TenSinhVienCu: oldStudentName,
                    MaSoSinhVienCu: oldStudentCode,
                    MaSinhVienMoi: newStudentId,
                    TenSinhVienMoi: newStudentName,
                    MaSoSinhVienMoi: newStudentCode,
                    TomTatTruoc: $"{activeMembers.Count} thành viên: {beforeMembersText}",
                    TomTatSau: $"{actionLabel} -> Nhóm có {countCheck.NextCount} thành viên",
                    GiaTriTruoc: new
                    {
                        maNhom = group.MaNhom,
                        soThanhVien = activeMembers.Count,
                        thanhVien = activeMembers.Select(m => new { m.MaSinhVien, m.HoTen, m.MaSo })
                    },
                    GiaTriSau: new
                    {
                        maNhom = group.MaNhom,
                        loaiThayDoiThanhVien = action,
                        soThanhVien = countCheck.NextCount,
                        sinhVienCu = oldStudentId is null ? null : new { maSinhVien = oldStudentId, hoTen = oldStudentName, maSo = oldStudentCode },
                        sinhVienMoi = newStudentId is null ? null : new { maSinhVien = newStudentId, hoTen = newStudentName, maSo = newStudentCode }
                    },
                    SoSanhTruocSau: comparisons);
            }

            case TopicExceptionPolicy.KindChangeLeader:
            {
                var newLeaderId = request.MaChuNhiemMoi ?? request.MaSinhVienMoi ?? 0;
                if (newLeaderId <= 0)
                    throw Problem(422, "Vui lòng chọn thành viên sẽ nhận vai trò Chủ nhiệm đề tài mới.");
                if (newLeaderId == group.MaTruongNhom)
                    throw Problem(422, "Chủ nhiệm mới phải khác với Chủ nhiệm hiện tại của nhóm.");

                var newLeader = activeMembers.FirstOrDefault(x => x.MaSinhVien == newLeaderId)
                    ?? throw Problem(422, "Chủ nhiệm đề tài mới bắt buộc phải là thành viên đang tham gia chính thức trong nhóm.");

                var comparisons = new[]
                {
                    new TopicExceptionComparisonField(
                        "ChuNhiemDeTai",
                        "Chủ nhiệm đề tài (CNĐT)",
                        $"{currentLeader.HoTen} ({currentLeader.MaSo})",
                        $"{newLeader.HoTen} ({newLeader.MaSo})"),
                    new TopicExceptionComparisonField(
                        "ThanhPhanNhom",
                        "Tư cách thành viên nhóm",
                        $"CNĐT: {currentLeader.HoTen}",
                        $"CNĐT mới: {newLeader.HoTen} ({currentLeader.HoTen} tiếp tục là thành viên nhóm)")
                };

                return new StoredExceptionPayload(
                    LoaiNgoaiLe: normalizedKind,
                    MaNhom: group.MaNhom,
                    MaDeTai: topic.MaDeTai,
                    MaChuNhiemCu: currentLeader.MaNguoiDung,
                    TenChuNhiemCu: $"{currentLeader.HoTen} ({currentLeader.MaSo})",
                    MaChuNhiemMoi: newLeader.MaSinhVien,
                    TenChuNhiemMoi: $"{newLeader.HoTen} ({newLeader.MaSo})",
                    TomTatTruoc: $"Chủ nhiệm hiện tại: {currentLeader.HoTen} ({currentLeader.MaSo})",
                    TomTatSau: $"Chủ nhiệm mới: {newLeader.HoTen} ({newLeader.MaSo})",
                    GiaTriTruoc: new
                    {
                        maNhom = group.MaNhom,
                        maTruongNhom = currentLeader.MaNguoiDung,
                        tenTruongNhom = currentLeader.HoTen,
                        maSoTruongNhom = currentLeader.MaSo
                    },
                    GiaTriSau: new
                    {
                        maNhom = group.MaNhom,
                        maTruongNhom = newLeader.MaSinhVien,
                        tenTruongNhom = newLeader.HoTen,
                        maSoTruongNhom = newLeader.MaSo
                    },
                    SoSanhTruocSau: comparisons);
            }

            case TopicExceptionPolicy.KindChangeTitle:
            {
                var newTitle = request.TenDeTaiMoi?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(newTitle))
                    throw Problem(422, "Vui lòng nhập tên đề tài mới.");

                var newDescription = string.IsNullOrWhiteSpace(request.MoTaMoi)
                    ? topic.MoTa
                    : request.MoTaMoi.Trim();
                var newObjective = string.IsNullOrWhiteSpace(request.MucTieuMoi)
                    ? topic.MucTieu
                    : request.MucTieuMoi.Trim();

                if (string.Equals(newTitle, topic.TenDeTai, StringComparison.Ordinal) &&
                    string.Equals(newDescription ?? string.Empty, topic.MoTa ?? string.Empty, StringComparison.Ordinal) &&
                    string.Equals(newObjective ?? string.Empty, topic.MucTieu ?? string.Empty, StringComparison.Ordinal))
                {
                    throw Problem(422, "Tên đề tài hoặc nội dung đề xuất mới phải có sự thay đổi so với hiện tại.");
                }

                var similarity = await CalculateTitleSimilarityAsync(topic.MaDeTai, topic.MaDot, newTitle, ct);
                if (similarity.Percent >= rules.NguongTrungLapChan)
                    throw Problem(422, $"Tên đề tài mới tương đồng {similarity.Percent}% với '{similarity.MatchedTitle}', vượt ngưỡng chặn {rules.NguongTrungLapChan}%.");

                var explanation = request.GiaiTrinhTrungLap?.Trim();
                if (similarity.Percent >= rules.NguongTrungLapCanhBao && string.IsNullOrWhiteSpace(explanation))
                    throw Problem(422, $"Tên đề tài mới có cảnh báo trùng lặp {similarity.Percent}% với '{similarity.MatchedTitle}'. Vui lòng nhập giải trình trùng lặp.");

                var comparisons = new List<TopicExceptionComparisonField>
                {
                    new(
                        "TenDeTai",
                        "Tên đề tài nghiên cứu",
                        topic.TenDeTai,
                        newTitle),
                    new(
                        "MoTaDeTai",
                        "Mô tả & Mục tiêu",
                        $"Mô tả: {topic.MoTa ?? "Chưa cập nhật"} | Mục tiêu: {topic.MucTieu ?? "Chưa cập nhật"}",
                        $"Mô tả: {newDescription ?? "Chưa cập nhật"} | Mục tiêu: {newObjective ?? "Chưa cập nhật"}"),
                    new(
                        "TyLeTrungLap",
                        "Kiểm tra trùng lặp tên đề tài",
                        "Phiên bản hiện hành đã duyệt",
                        $"Độ tương đồng cao nhất: {similarity.Percent}% (Ngưỡng chặn: {rules.NguongTrungLapChan}%)")
                };

                return new StoredExceptionPayload(
                    LoaiNgoaiLe: normalizedKind,
                    MaNhom: group.MaNhom,
                    MaDeTai: topic.MaDeTai,
                    TenDeTaiCu: topic.TenDeTai,
                    MoTaCu: topic.MoTa,
                    MucTieuCu: topic.MucTieu,
                    TenDeTaiMoi: newTitle,
                    MoTaMoi: newDescription,
                    MucTieuMoi: newObjective,
                    TyLeTrungLap: similarity.Percent,
                    GiaiTrinhTrungLap: explanation,
                    TomTatTruoc: $"Tên cũ: {topic.TenDeTai}",
                    TomTatSau: $"Tên mới: {newTitle} (Trùng lặp: {similarity.Percent}%)",
                    GiaTriTruoc: new
                    {
                        tenDeTai = topic.TenDeTai,
                        moTa = topic.MoTa,
                        mucTieu = topic.MucTieu
                    },
                    GiaTriSau: new
                    {
                        tenDeTai = newTitle,
                        moTa = newDescription,
                        mucTieu = newObjective,
                        tyLeTrungLap = similarity.Percent,
                        giaiTrinhTrungLap = explanation
                    },
                    SoSanhTruocSau: comparisons.ToArray());
            }

            default:
                throw Problem(422, "Loại yêu cầu ngoại lệ không được hỗ trợ.");
        }
    }

    private async Task<StoredExceptionPayload> ApplyExceptionChangeCoreAsync(
        YeuCau yeuCau,
        StoredExceptionPayload stored,
        string normalizedKind,
        DeTai topic,
        NhomSinhVien group,
        CauHinhDot rules,
        int actor,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var activeSupervisor = await db.VaiTroGiangViens.FirstOrDefaultAsync(x =>
            x.MaDeTai == topic.MaDeTai &&
            x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
            x.NgayKetThuc == null, ct);

        var activeMembers = await db.ThanhVienNhoms
            .Where(x => x.MaNhom == group.MaNhom && x.TrangThai == TrangThaiThanhVienNhom.DaVao)
            .Include(x => x.SinhVien)
            .ToListAsync(ct);

        switch (normalizedKind)
        {
            case TopicExceptionPolicy.KindLeaveGroup:
            {
                var targetStudentId = stored.MaSinhVienCu ?? stored.MaSinhVien ?? yeuCau.MaNguoiGui;
                var memberRow = activeMembers.FirstOrDefault(x => x.MaSinhVien == targetStudentId)
                    ?? throw Problem(409, "Sinh viên yêu cầu rút nhóm không còn ở trạng thái tham gia nhóm.");

                if (targetStudentId == group.MaTruongNhom)
                    throw Problem(409, "Không thể duyệt cho Chủ nhiệm rút nhóm khi chưa chuyển quyền Chủ nhiệm đề tài.");

                var countCheck = TopicExceptionPolicy.ValidateMemberCountAfterChange(
                    activeMembers.Count,
                    TopicExceptionPolicy.KindLeaveGroup,
                    rules.SoTVToiThieu,
                    rules.SoTVToiDa);
                if (!countCheck.Valid)
                    throw Problem(409, countCheck.Error!);

                memberRow.TrangThai = TrangThaiThanhVienNhom.DaRoi;
                memberRow.NgayRoi = now;
                memberRow.MaNguoiDuyetRoi = actor;

                return stored with
                {
                    MaSinhVienCu = memberRow.MaSinhVien,
                    TenSinhVienCu = memberRow.SinhVien.HoTen,
                    MaSoSinhVienCu = memberRow.SinhVien.MaSo
                };
            }

            case TopicExceptionPolicy.KindWithdrawTopic:
            {
                // Rút đề tài kết thúc cả phân công phản biện đang hiệu lực (nếu đề tài đang ở giai đoạn đề cương).
                var activeReviewers = await db.VaiTroGiangViens
                    .Where(x => x.MaDeTai == topic.MaDeTai && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && x.NgayKetThuc == null)
                    .ToListAsync(ct);
                foreach (var reviewer in activeReviewers)
                {
                    reviewer.NgayKetThuc = now;
                    reviewer.LyDoThayDoi = $"Khoa phê duyệt rút đề tài ({TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)})";
                }

                if (activeSupervisor is not null)
                {
                    activeSupervisor.NgayKetThuc = now;
                    activeSupervisor.LyDoThayDoi = $"Khoa phê duyệt rút đề tài ({TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)}): {yeuCau.LyDo}";
                }

                // Rút đề tài có phê duyệt của Khoa -> chuyển trạng thái "Rut", lưu trữ kèm nhãn, KHÔNG phát sinh lệnh cấm đăng ký.
                return stored with
                {
                    MaGVHDCu = activeSupervisor?.MaGiangVien ?? stored.MaGVHDCu,
                    KhongPhatSinhLenhCam = true
                };
            }

            case TopicExceptionPolicy.KindChangeSupervisor:
            {
                var newSupervisorId = stored.MaGVHDMoi ?? 0;
                var newSupervisor = await db.NguoiDungs.AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.MaNguoiDung == newSupervisorId &&
                        x.VaiTroHeThong == VaiTroHeThong.GiangVien &&
                        !x.DaKhoa &&
                        !x.DaXoa, ct)
                    ?? throw Problem(409, "Giảng viên hướng dẫn mới không còn hoạt động.");

                var isReviewer = await db.VaiTroGiangViens.AsNoTracking().AnyAsync(x =>
                    x.MaDeTai == topic.MaDeTai &&
                    x.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB &&
                    x.MaGiangVien == newSupervisorId &&
                    x.NgayKetThuc == null, ct);

                var activeGuidedCount = await db.VaiTroGiangViens.AsNoTracking().CountAsync(x =>
                    x.MaGiangVien == newSupervisorId &&
                    x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
                    x.NgayKetThuc == null &&
                    x.DeTai.MaDot == topic.MaDot &&
                    x.DeTai.TrangThai != TopicApprovalPolicy.StatusRejected &&
                    x.DeTai.TrangThai != TrangThaiDeTai.Rut, ct);

                var currentSupervisorId = activeSupervisor?.MaGiangVien ?? 0;
                var supervisorCheck = TopicExceptionPolicy.ValidateSupervisorConstraint(
                    currentSupervisorId,
                    newSupervisorId,
                    activeGuidedCount,
                    rules.SoDeTaiToiDaGVHD,
                    isReviewer);

                if (!supervisorCheck.Valid)
                    throw Problem(409, supervisorCheck.Error!);

                if (activeSupervisor is not null)
                {
                    activeSupervisor.NgayKetThuc = now;
                    activeSupervisor.LyDoThayDoi = $"Đổi GVHD theo yêu cầu ngoại lệ {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)}: {yeuCau.LyDo}";
                }

                db.VaiTroGiangViens.Add(new VaiTroGiangVien
                {
                    MaDeTai = topic.MaDeTai,
                    MaGiangVien = newSupervisorId,
                    LoaiVaiTro = LoaiVaiTroGiangVien.GVHD,
                    GiaiDoanPhanCong = GiaiDoanPhanCong.HuongDan,
                    MaNguoiPhanCong = actor,
                    NgayPhanCong = now,
                    LyDoThayDoi = $"Phân công GVHD mới theo ngoại lệ {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)}"
                });

                return stored with
                {
                    MaGVHDCu = currentSupervisorId,
                    MaGVHDMoi = newSupervisor.MaNguoiDung,
                    TenGVHDMoi = newSupervisor.HoTen
                };
            }

            case TopicExceptionPolicy.KindChangeMember:
            {
                var action = stored.LoaiThayDoiThanhVien ?? stored.LoaiThayDoi ?? TopicExceptionPolicy.MemberActionAdd;
                var countCheck = TopicExceptionPolicy.ValidateMemberCountAfterChange(
                    activeMembers.Count,
                    action,
                    rules.SoTVToiThieu,
                    rules.SoTVToiDa);
                if (!countCheck.Valid)
                    throw Problem(409, countCheck.Error!);

                if (action is TopicExceptionPolicy.MemberActionRemove or TopicExceptionPolicy.MemberActionReplace)
                {
                    var oldStudentId = stored.MaSinhVienCu ?? stored.MaSinhVien ?? 0;
                    if (oldStudentId == group.MaTruongNhom)
                        throw Problem(409, "Không thể bớt hoặc thay thế trực tiếp Chủ nhiệm đề tài.");

                    var oldMemberRow = activeMembers.FirstOrDefault(x => x.MaSinhVien == oldStudentId)
                        ?? throw Problem(409, "Thành viên cần bớt/thay thế không còn tham gia trong nhóm.");

                    oldMemberRow.TrangThai = TrangThaiThanhVienNhom.DaRoi;
                    oldMemberRow.NgayRoi = now;
                    oldMemberRow.MaNguoiDuyetRoi = actor;
                }

                if (action is TopicExceptionPolicy.MemberActionAdd or TopicExceptionPolicy.MemberActionReplace)
                {
                    var newStudentId = stored.MaSinhVienMoi ?? stored.MaSinhVien ?? 0;
                    if (newStudentId <= 0)
                        throw Problem(409, "Thiếu thông tin thành viên mới cần thêm vào nhóm.");

                    var eligibility = await groupResearchService.EligibilityAsync(topic.MaDot, newStudentId, ct);
                    if (!eligibility.HopLe)
                        throw Problem(409, $"Thành viên mới #{newStudentId} không còn đủ điều kiện tham gia nhóm: {string.Join(" ", eligibility.Loi)}");

                    var existingRow = await db.ThanhVienNhoms.FirstOrDefaultAsync(x =>
                        x.MaNhom == group.MaNhom &&
                        x.MaSinhVien == newStudentId &&
                        x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan, ct);

                    if (existingRow is not null)
                    {
                        existingRow.TrangThai = TrangThaiThanhVienNhom.DaVao;
                        existingRow.NgayThamGia = now;
                    }
                    else
                    {
                        db.ThanhVienNhoms.Add(new ThanhVienNhom
                        {
                            MaDot = topic.MaDot,
                            MaNhom = group.MaNhom,
                            MaSinhVien = newStudentId,
                            MaNguoiMoi = actor,
                            TrangThai = TrangThaiThanhVienNhom.DaVao,
                            NgayMoi = now,
                            NgayThamGia = now
                        });
                    }

                    var otherPendingInvites = await db.ThanhVienNhoms
                        .Where(x => x.MaDot == topic.MaDot &&
                                    x.MaSinhVien == newStudentId &&
                                    x.MaNhom != group.MaNhom &&
                                    x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan)
                        .ToListAsync(ct);
                    foreach (var pendingInvite in otherPendingInvites)
                    {
                        pendingInvite.TrangThai = TrangThaiThanhVienNhom.TuChoi;
                        pendingInvite.NgayRoi = now;
                    }
                }

                return stored;
            }

            case TopicExceptionPolicy.KindChangeLeader:
            {
                var newLeaderId = stored.MaChuNhiemMoi ?? stored.MaSinhVien ?? 0;
                var newLeaderMember = activeMembers.FirstOrDefault(x => x.MaSinhVien == newLeaderId)
                    ?? throw Problem(409, "Chủ nhiệm đề tài mới phải là thành viên đang tham gia chính thức trong nhóm.");

                if (newLeaderId == group.MaTruongNhom)
                    throw Problem(409, "Sinh viên được chọn đã là Chủ nhiệm hiện tại của nhóm.");

                var oldLeaderId = group.MaTruongNhom;
                group.MaTruongNhom = newLeaderMember.MaSinhVien;

                return stored with
                {
                    MaChuNhiemCu = oldLeaderId,
                    MaChuNhiemMoi = newLeaderMember.MaSinhVien,
                    TenChuNhiemMoi = $"{newLeaderMember.SinhVien.HoTen} ({newLeaderMember.SinhVien.MaSo})"
                };
            }

            case TopicExceptionPolicy.KindChangeTitle:
            {
                var newTitle = stored.TenDeTaiMoi?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(newTitle))
                    throw Problem(409, "Yêu cầu đổi tên đề tài thiếu tên đề tài mới hợp lệ.");

                var similarity = await CalculateTitleSimilarityAsync(topic.MaDeTai, topic.MaDot, newTitle, ct);
                if (similarity.Percent >= rules.NguongTrungLapChan)
                    throw Problem(409, $"Tên đề tài mới tương đồng {similarity.Percent}% với '{similarity.MatchedTitle}', vượt ngưỡng chặn {rules.NguongTrungLapChan}%.");

                var oldTitle = topic.TenDeTai;
                var oldMoTa = topic.MoTa;
                var oldMucTieu = topic.MucTieu;

                topic.TenDeTai = newTitle;
                if (stored.MoTaMoi is not null)
                    topic.MoTa = stored.MoTaMoi;
                if (stored.MucTieuMoi is not null)
                    topic.MucTieu = stored.MucTieuMoi;

                var lastVersion = await db.PhienBanDeTais
                    .Where(x => x.MaDeTai == topic.MaDeTai)
                    .MaxAsync(x => (int?)x.SoPhienBan, ct) ?? 0;

                db.PhienBanDeTais.Add(new PhienBanDeTai
                {
                    MaDeTai = topic.MaDeTai,
                    SoPhienBan = lastVersion + 1,
                    TenDeTai = topic.TenDeTai,
                    MoTa = topic.MoTa,
                    MucTieu = topic.MucTieu,
                    MaNguoiSua = yeuCau.MaNguoiGui,
                    LyDoSua = $"Đổi tên đề tài theo yêu cầu ngoại lệ {TopicExceptionPolicy.FormatRequestCode(yeuCau.MaYeuCau)}: {yeuCau.LyDo}",
                    TyLeTrungLapCaoNhat = similarity.Percent,
                    ChiTietTrungLap = JsonSerializer.Serialize(new
                    {
                        matchedTitle = similarity.MatchedTitle,
                        method = "name-token-overlap-exception"
                    }, Json),
                    GiaiTrinhTrungLap = stored.GiaiTrinhTrungLap,
                    NgaySua = now
                });

                return stored with
                {
                    TenDeTaiCu = oldTitle,
                    MoTaCu = oldMoTa,
                    MucTieuCu = oldMucTieu,
                    TenDeTaiMoi = topic.TenDeTai,
                    MoTaMoi = topic.MoTa,
                    MucTieuMoi = topic.MucTieu,
                    TyLeTrungLap = similarity.Percent
                };
            }

            default:
                throw Problem(422, "Loại yêu cầu ngoại lệ không hợp lệ.");
        }
    }

    private async Task EnsureCanReadTopicExceptionAsync(
        int topicId,
        int groupId,
        int senderId,
        int actor,
        VaiTroHeThong role,
        CancellationToken ct)
    {
        if (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin)
            return;

        if (senderId == actor)
            return;

        if (role == VaiTroHeThong.SinhVien)
        {
            var canRead = await db.NhomSinhViens.AsNoTracking().AnyAsync(g =>
                g.MaNhom == groupId &&
                !g.DaXoa &&
                (g.MaTruongNhom == actor ||
                 g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)), ct);
            if (canRead)
                return;
        }
        else if (role == VaiTroHeThong.GiangVien)
        {
            var canRead = await db.VaiTroGiangViens.AsNoTracking().AnyAsync(v =>
                v.MaDeTai == topicId &&
                v.MaGiangVien == actor &&
                v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD, ct);
            if (canRead)
                return;
        }

        throw Problem(403, "Bạn không có quyền xem yêu cầu ngoại lệ của đề tài này.");
    }

    private async Task<NguoiDung> ResolveNewStudentAsync(
        int? studentId,
        string? studentCode,
        CancellationToken ct)
    {
        if (studentId is > 0)
        {
            return await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(x =>
                x.MaNguoiDung == studentId.Value &&
                x.VaiTroHeThong == VaiTroHeThong.SinhVien &&
                !x.DaKhoa &&
                !x.DaXoa, ct)
                ?? throw Problem(404, $"Không tìm thấy sinh viên #{studentId.Value} đang hoạt động.");
        }

        var code = studentCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            throw Problem(422, "Vui lòng chọn hoặc nhập mã số sinh viên (MSSV) của thành viên mới.");

        return await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(x =>
            x.VaiTroHeThong == VaiTroHeThong.SinhVien &&
            !x.DaKhoa &&
            !x.DaXoa &&
            x.MaSo.ToUpper() == code, ct)
            ?? throw Problem(404, $"Không tìm thấy sinh viên đang hoạt động với MSSV '{code}'.");
    }

    private async Task<TopicExceptionView?> BuildExceptionViewAsync(int requestId, CancellationToken ct)
    {
        var req = await db.YeuCaus.AsNoTracking()
            .Where(x => x.MaYeuCau == requestId)
            .Select(x => new
            {
                x.MaYeuCau,
                x.MaDot,
                TenDot = x.DotDangKy != null ? x.DotDangKy.TenDot : null,
                x.MaDeTai,
                x.MaNguoiGui,
                TenNguoiGui = x.NguoiGui.HoTen,
                MaSoNguoiGui = x.NguoiGui.MaSo,
                VaiTroNguoiGui = x.NguoiGui.VaiTroHeThong.ToString(),
                x.LoaiYeuCau,
                x.LyDo,
                TrangThai = x.TrangThai.ToString(),
                x.NoiDungDeXuat,
                x.MaNguoiDuyet,
                TenNguoiDuyet = x.NguoiDuyet != null ? x.NguoiDuyet.HoTen : null,
                x.GhiChuDuyet,
                x.NgayGui,
                x.NgayDuyet
            })
            .SingleOrDefaultAsync(ct);

        if (req is null)
            return null;

        var stored = ParsePayload(req.LoaiYeuCau, req.MaDeTai, req.MaNguoiGui, req.NoiDungDeXuat);
        var topicId = req.MaDeTai ?? stored.MaDeTai;
        if (topicId <= 0 && stored.MaNhom > 0)
        {
            topicId = await db.NhomSinhViens.AsNoTracking()
                .Where(g => g.MaNhom == stored.MaNhom && !g.DaXoa)
                .Select(g => g.MaDeTai ?? 0)
                .FirstOrDefaultAsync(ct);
        }

        if (topicId <= 0)
            return null;

        var topic = await db.DeTais.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .Select(x => new
            {
                x.MaDeTai,
                x.MaDot,
                TenDot = x.DotDangKy.TenDot,
                x.TenDeTai,
                x.TrangThai,
                x.KhoaNhomVaGVHD,
                x.KhoaTenDeTai
            })
            .FirstOrDefaultAsync(ct);

        if (topic is null)
            return null;

        var group = await db.NhomSinhViens.AsNoTracking()
            .Where(x => x.MaDeTai == topicId && !x.DaXoa)
            .Select(x => new
            {
                x.MaNhom,
                x.MaTruongNhom,
                TenTruongNhom = x.TruongNhom.HoTen
            })
            .FirstOrDefaultAsync(ct);

        var groupId = group?.MaNhom ?? stored.MaNhom;
        var leaderId = group?.MaTruongNhom ?? 0;
        var leaderName = group?.TenTruongNhom ?? "Không xác định";

        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaDeTai == topicId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)
            .OrderByDescending(x => x.NgayKetThuc == null)
            .ThenByDescending(x => x.NgayPhanCong)
            .Select(x => x.MaGiangVien)
            .FirstOrDefaultAsync(ct);

        var supervisorName = supervisorId == 0
            ? "Chưa phân công"
            : await db.NguoiDungs.AsNoTracking()
                .Where(x => x.MaNguoiDung == supervisorId)
                .Select(x => x.HoTen)
                .FirstOrDefaultAsync(ct) ?? "Không xác định";

        var normalizedKind = TopicExceptionPolicy.NormalizeExceptionKind(stored.LoaiNgoaiLe);
        var comparisons = stored.SoSanhTruocSau is { Length: > 0 }
            ? stored.SoSanhTruocSau
            : BuildFallbackComparisons(normalizedKind, topic.TenDeTai, leaderName, supervisorName, stored);

        var beforeSummary = !string.IsNullOrWhiteSpace(stored.TomTatTruoc)
            ? stored.TomTatTruoc!
            : string.Join(" · ", comparisons.Select(c => $"{c.NhanHienThi}: {c.GiaTriTruoc}"));

        var afterSummary = !string.IsNullOrWhiteSpace(stored.TomTatSau)
            ? stored.TomTatSau!
            : string.Join(" · ", comparisons.Select(c => $"{c.NhanHienThi}: {c.GiaTriSau}"));

        var beforeJson = stored.GiaTriTruoc is not null
            ? JsonSerializer.Serialize(stored.GiaTriTruoc, Json)
            : null;
        var afterJson = stored.GiaTriSau is not null
            ? JsonSerializer.Serialize(stored.GiaTriSau, Json)
            : null;

        var approved = string.Equals(req.TrangThai, nameof(TrangThaiYeuCau.DaDuyet), StringComparison.Ordinal);

        return new TopicExceptionView(
            req.MaYeuCau,
            TopicExceptionPolicy.FormatRequestCode(req.MaYeuCau),
            req.MaDot ?? topic.MaDot,
            req.TenDot ?? topic.TenDot,
            topic.MaDeTai,
            TopicApprovalPolicy.FormatTopicCode(topic.MaDeTai),
            topic.TenDeTai,
            topic.TrangThai,
            groupId,
            leaderId,
            leaderName,
            supervisorId,
            supervisorName,
            normalizedKind,
            TopicExceptionPolicy.GetExceptionKindLabel(normalizedKind),
            TopicExceptionPolicy.GetUnlockScopeLabel(normalizedKind),
            req.MaNguoiGui,
            req.TenNguoiGui,
            req.MaSoNguoiGui,
            req.VaiTroNguoiGui,
            req.LyDo,
            req.TrangThai,
            beforeSummary,
            afterSummary,
            beforeJson,
            afterJson,
            comparisons,
            topic.KhoaNhomVaGVHD,
            topic.KhoaTenDeTai,
            DaMoKhoaTamThoi: stored.DaMoKhoaTamThoi || approved,
            DaKhoaLaiSauDuyet: stored.DaKhoaLaiSauDuyet || (approved && topic.KhoaNhomVaGVHD),
            KhongPhatSinhLenhCam: stored.KhongPhatSinhLenhCam,
            req.MaNguoiDuyet,
            req.TenNguoiDuyet,
            req.GhiChuDuyet,
            req.NgayGui,
            req.NgayDuyet);
    }

    private static StoredExceptionPayload ParsePayload(
        string requestType,
        int? topicId,
        int senderId,
        string? rawJson)
    {
        var fallbackKind = TopicExceptionPolicy.NormalizeExceptionKind(requestType);
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return new StoredExceptionPayload(
                LoaiNgoaiLe: fallbackKind,
                MaNhom: 0,
                MaDeTai: topicId ?? 0,
                MaSinhVienCu: fallbackKind == TopicExceptionPolicy.KindLeaveGroup ? senderId : null);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<StoredExceptionPayload>(rawJson, Json);
            if (parsed is null)
            {
                return new StoredExceptionPayload(
                    LoaiNgoaiLe: fallbackKind,
                    MaNhom: 0,
                    MaDeTai: topicId ?? 0);
            }

            var effectiveKind = !string.IsNullOrWhiteSpace(parsed.LoaiNgoaiLe)
                ? TopicExceptionPolicy.NormalizeExceptionKind(parsed.LoaiNgoaiLe)
                : !string.IsNullOrWhiteSpace(parsed.LoaiThayDoi)
                    ? parsed.LoaiThayDoi switch
                    {
                        "RoiNhom" => TopicExceptionPolicy.KindLeaveGroup,
                        "DoiChuNhiem" => TopicExceptionPolicy.KindChangeLeader,
                        _ => TopicExceptionPolicy.KindChangeMember
                    }
                    : fallbackKind;

            return parsed with
            {
                LoaiNgoaiLe = effectiveKind,
                MaDeTai = parsed.MaDeTai > 0 ? parsed.MaDeTai : (topicId ?? 0)
            };
        }
        catch (JsonException)
        {
            return new StoredExceptionPayload(
                LoaiNgoaiLe: fallbackKind,
                MaNhom: 0,
                MaDeTai: topicId ?? 0);
        }
    }

    private static TopicExceptionComparisonField[] BuildFallbackComparisons(
        string normalizedKind,
        string currentTopicTitle,
        string leaderName,
        string supervisorName,
        StoredExceptionPayload stored) =>
        normalizedKind switch
        {
            TopicExceptionPolicy.KindChangeSupervisor =>
            [
                new TopicExceptionComparisonField(
                    "GVHD",
                    "Giảng viên hướng dẫn",
                    stored.TenGVHDCu ?? supervisorName,
                    stored.TenGVHDMoi ?? $"Giảng viên #{stored.MaGVHDMoi}")
            ],
            TopicExceptionPolicy.KindChangeLeader =>
            [
                new TopicExceptionComparisonField(
                    "ChuNhiemDeTai",
                    "Chủ nhiệm đề tài",
                    stored.TenChuNhiemCu ?? leaderName,
                    stored.TenChuNhiemMoi ?? $"Sinh viên #{stored.MaChuNhiemMoi ?? stored.MaSinhVien}")
            ],
            TopicExceptionPolicy.KindChangeTitle =>
            [
                new TopicExceptionComparisonField(
                    "TenDeTai",
                    "Tên đề tài",
                    stored.TenDeTaiCu ?? currentTopicTitle,
                    stored.TenDeTaiMoi ?? currentTopicTitle)
            ],
            TopicExceptionPolicy.KindWithdrawTopic =>
            [
                new TopicExceptionComparisonField(
                    "TrangThaiDeTai",
                    "Trạng thái đề tài",
                    "DaDuyet (Đang thực hiện)",
                    "Rut (Đã rút có phê duyệt, không cấm đăng ký)")
            ],
            _ =>
            [
                new TopicExceptionComparisonField(
                    "ThanhVienNhom",
                    "Thành phần nhóm",
                    stored.TomTatTruoc ?? $"Nhóm của {leaderName}",
                    stored.TomTatSau ?? "Cập nhật thành viên nhóm theo yêu cầu ngoại lệ")
            ]
        };

    private async Task<FacultyTopicSummaryView> TopicSummaryInternalAsync(int topicId, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .Select(x => new
            {
                x.MaDeTai,
                x.MaDot,
                TenDot = x.DotDangKy.TenDot,
                x.TenDeTai,
                x.MoTa,
                x.MucTieu,
                x.TrangThai,
                x.NguonDeXuat,
                x.KhoaNhomVaGVHD,
                x.KhoaTenDeTai,
                x.DaLuuTru,
                x.NgayLuuTru,
                x.NgayTao,
                x.NgayCapNhat
            })
            .SingleOrDefaultAsync(ct)
            ?? throw Problem(404, $"Không tìm thấy đề tài #{topicId}.");

        var group = await db.NhomSinhViens.AsNoTracking()
            .Where(x => x.MaDeTai == topicId && !x.DaXoa)
            .Select(x => new
            {
                x.MaNhom,
                x.MaTruongNhom,
                TenTruongNhom = x.TruongNhom.HoTen,
                SoThanhVien = x.ThanhVienNhoms.Count(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao)
            })
            .FirstOrDefaultAsync(ct)
            ?? throw Problem(404, $"Đề tài #{topicId} chưa gắn với nhóm nghiên cứu.");

        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaDeTai == topicId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)
            .OrderByDescending(x => x.NgayKetThuc == null)
            .ThenByDescending(x => x.NgayPhanCong)
            .Select(x => x.MaGiangVien)
            .FirstOrDefaultAsync(ct);

        var supervisorName = supervisorId == 0
            ? "Chưa phân công"
            : await db.NguoiDungs.AsNoTracking()
                .Where(x => x.MaNguoiDung == supervisorId)
                .Select(x => x.HoTen)
                .FirstOrDefaultAsync(ct) ?? "Không còn tài khoản";

        var latestVersion = await db.PhienBanDeTais.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .OrderByDescending(x => x.SoPhienBan)
            .Select(x => new
            {
                x.SoPhienBan,
                x.TyLeTrungLapCaoNhat,
                x.GiaiTrinhTrungLap,
                x.LyDoGVChapNhan
            })
            .FirstOrDefaultAsync(ct);

        var hasDocWorkspace = await db.TaiLieus.AsNoTracking().AnyAsync(x => x.MaDeTai == topicId, ct);
        var hasCommentWorkspace = await db.BinhLuans.AsNoTracking().AnyAsync(x => x.MaDeTai == topicId, ct);

        return new FacultyTopicSummaryView(
            topic.MaDeTai,
            TopicApprovalPolicy.FormatTopicCode(topic.MaDeTai),
            topic.MaDot,
            topic.TenDot,
            group.MaNhom,
            group.MaTruongNhom,
            group.TenTruongNhom,
            group.SoThanhVien,
            topic.NguonDeXuat.ToString(),
            topic.TenDeTai,
            topic.MoTa,
            topic.MucTieu,
            topic.TrangThai,
            supervisorId,
            supervisorName,
            topic.KhoaNhomVaGVHD,
            topic.KhoaTenDeTai,
            topic.DaLuuTru,
            topic.NgayLuuTru,
            latestVersion?.SoPhienBan ?? 1,
            latestVersion?.TyLeTrungLapCaoNhat,
            latestVersion?.GiaiTrinhTrungLap,
            latestVersion?.LyDoGVChapNhan,
            GhiChuXetDuyet: null,
            hasDocWorkspace,
            hasCommentWorkspace,
            topic.NgayTao,
            topic.NgayCapNhat);
    }

    private void AddNotification(
        int userId,
        string title,
        string content,
        int topicId,
        DateTimeOffset now)
    {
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
    }

    private static string[] NormalizeTokens(string input)
    {
        var decomposed = input.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            sb.Append(char.IsLetterOrDigit(c) ? (c == 'đ' ? 'd' : c) : ' ');
        }

        return Regex.Split(sb.ToString(), @"\s+")
            .Where(x => x.Length > 0)
            .Distinct()
            .ToArray();
    }

    private static decimal ComputeSimilarity(string a, string b)
    {
        var aa = NormalizeTokens(a).ToHashSet();
        var bb = NormalizeTokens(b).ToHashSet();
        return aa.Count == 0 || bb.Count == 0
            ? 0
            : Math.Round(100m * aa.Intersect(bb).Count() / aa.Union(bb).Count(), 2);
    }

    private async Task<(decimal Percent, string? MatchedTitle)> CalculateTitleSimilarityAsync(
        int topicId,
        int roundId,
        string candidateTitle,
        CancellationToken ct)
    {
        var others = await db.DeTais.AsNoTracking()
            .Where(x => x.MaDeTai != topicId &&
                        x.TrangThai != TrangThaiDeTai.Rut &&
                        x.TrangThai != TopicApprovalPolicy.StatusRejected &&
                        !x.DaHuy && x.TrangThai != TrangThaiDeTai.KhongDatNghiemThu && x.TrangThai != TrangThaiDeTai.DeCuongKhongDat && x.TrangThai != TrangThaiDeTai.BiTuChoi &&
            ((!x.DaLuuTru && x.MaDot == roundId) || (x.DaLuuTru && (x.TrangThai == TrangThaiDeTai.HoanTat || x.TrangThai == TrangThaiDeTai.LuuTru) &&
                x.NghiemThus.Any(n => n.KetQua == KetQuaNghiemThu.Dat && n.NgayChot != null))))
            .Select(x => new { x.TenDeTai })
            .Take(1000)
            .ToListAsync(ct);

        var match = others
            .Select(x => new { x.TenDeTai, Score = ComputeSimilarity(candidateTitle, x.TenDeTai) })
            .OrderByDescending(x => x.Score)
            .FirstOrDefault();

        return (match?.Score ?? 0m, match?.TenDeTai);
    }
}
