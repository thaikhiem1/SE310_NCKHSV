using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.TopicApprovals;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.GroupResearch;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.TopicApprovals;

// UC-13 / ISS-27: Khoa duyệt đề tài chính thức, khóa GVHD và nhóm, khởi tạo không gian tài liệu & bình luận.
public sealed class TopicApprovalService(
    AppDbContext db,
    GroupResearchService groupResearchService)
{
    private const string ProposalRequestType = "GVHDXacNhan";
    private const string FacultyDecisionRequestType = "KhoaDuyetDeTai";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(310071112)", ct);
        return tx;
    }

    private async Task<NguoiDung> EnsureFacultyAsync(int actor, CancellationToken ct) =>
        await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(x =>
            x.MaNguoiDung == actor &&
            x.VaiTroHeThong == VaiTroHeThong.Khoa &&
            !x.DaKhoa &&
            !x.DaXoa, ct)
        ?? throw Problem(403, "Chỉ tài khoản bộ phận Khoa đang hoạt động mới có quyền thực hiện thao tác này.");

    public async Task<FacultyTopicSummaryView[]> ListAsync(
        int? roundId,
        string? status,
        string? search,
        int actor,
        CancellationToken ct)
    {
        await EnsureFacultyAsync(actor, ct);

        var query = db.DeTais.AsNoTracking()
            .Where(x => db.NhomSinhViens.Any(g => g.MaDeTai == x.MaDeTai && !g.DaXoa));

        if (roundId is > 0)
            query = query.Where(x => x.MaDot == roundId.Value);

        if (!string.IsNullOrWhiteSpace(status) &&
            !string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = status.Trim();
            query = query.Where(x => x.TrangThai == normalizedStatus);
        }

        var topicIds = await query
            .OrderByDescending(x => x.TrangThai == TopicApprovalPolicy.StatusPendingFaculty)
            .ThenByDescending(x => x.NgayCapNhat)
            .Select(x => x.MaDeTai)
            .Take(200)
            .ToListAsync(ct);

        var list = new List<FacultyTopicSummaryView>(topicIds.Count);
        foreach (var id in topicIds)
            list.Add(await SummaryInternalAsync(id, ct));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            list = list.Where(item =>
                item.MaDeTaiHienThi.ToLowerInvariant().Contains(q) ||
                item.MaDeTai.ToString().Contains(q) ||
                item.MaNhom.ToString().Contains(q) ||
                item.TenDeTai.ToLowerInvariant().Contains(q) ||
                item.TenTruongNhom.ToLowerInvariant().Contains(q) ||
                item.TenGVHD.ToLowerInvariant().Contains(q)).ToList();
        }

        return list.ToArray();
    }

    public async Task<FacultyTopicDetailView> DetailAsync(int topicId, int actor, CancellationToken ct)
    {
        await EnsureFacultyAsync(actor, ct);
        var summary = await SummaryInternalAsync(topicId, ct);
        var group = await groupResearchService.ViewAsync(summary.MaNhom, ct);
        var capacity = summary.MaGVHD > 0
            ? await groupResearchService.CapacityAsync(summary.MaGVHD, summary.MaDot, ct)
            : null;
        var workspace = await WorkspaceAsync(topicId, ct);
        var versions = await groupResearchService.ProposalVersionsAsync(topicId, actor, VaiTroHeThong.Khoa, ct);
        var history = await groupResearchService.ProposalHistoryAsync(topicId, actor, VaiTroHeThong.Khoa, ct);

        return new FacultyTopicDetailView(summary, group, capacity, workspace, versions, history);
    }

    public Task<FacultyTopicDetailView> ApproveAsync(
        int topicId,
        FacultyApproveTopicRequest? request,
        int actor,
        CancellationToken ct) =>
        DecideAsync(
            topicId,
            new FacultyTopicDecisionRequest(TopicApprovalPolicy.DecisionApprove, request?.GhiChu),
            actor,
            ct);

    public Task<FacultyTopicDetailView> RequestRevisionAsync(
        int topicId,
        FacultyReasonRequest request,
        int actor,
        CancellationToken ct) =>
        DecideAsync(
            topicId,
            new FacultyTopicDecisionRequest(TopicApprovalPolicy.DecisionRequestRevision, request.LyDo),
            actor,
            ct);

    public Task<FacultyTopicDetailView> RejectAsync(
        int topicId,
        FacultyReasonRequest request,
        int actor,
        CancellationToken ct) =>
        DecideAsync(
            topicId,
            new FacultyTopicDecisionRequest(TopicApprovalPolicy.DecisionReject, request.LyDo),
            actor,
            ct);

    public async Task<FacultyTopicDetailView> DecideAsync(
        int topicId,
        FacultyTopicDecisionRequest request,
        int actor,
        CancellationToken ct)
    {
        await EnsureFacultyAsync(actor, ct);
        await using var tx = await BeginAsync(ct);
        await ApplyDecisionCoreAsync(topicId, request.KetQua, request.LyDo, actor, isBatch: false, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await DetailAsync(topicId, actor, ct);
    }

    public async Task<FacultyBatchApproveResponse> BatchApproveAsync(
        FacultyTopicBatchApproveRequest request,
        int actor,
        CancellationToken ct)
    {
        await EnsureFacultyAsync(actor, ct);

        var ids = (request.MaDeTais ?? [])
            .Where(x => x > 0)
            .Distinct()
            .ToArray();
        if (ids.Length == 0)
            throw Problem(422, "Vui lòng chọn ít nhất một đề tài để duyệt hàng loạt.");

        var results = new List<FacultyBatchApproveItemResult>(ids.Length);

        foreach (var topicId in ids)
        {
            await using var tx = await BeginAsync(ct);
            try
            {
                await ApplyDecisionCoreAsync(
                    topicId,
                    TopicApprovalPolicy.DecisionApprove,
                    request.GhiChu,
                    actor,
                    isBatch: true,
                    ct);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                var summary = await SummaryInternalAsync(topicId, ct);
                results.Add(new FacultyBatchApproveItemResult(
                    summary.MaDeTai,
                    summary.MaDeTaiHienThi,
                    summary.TenDeTai,
                    summary.MaNhom,
                    ThanhCong: true,
                    summary.TrangThai,
                    summary.KhoaNhomVaGVHD,
                    summary.KhoaTenDeTai,
                    summary.DaKhoiTaoTaiLieu,
                    summary.DaKhoiTaoBinhLuan,
                    "Đã phê duyệt chính thức, khóa Nhóm & GVHD và khởi tạo không gian tài liệu/bình luận."));
            }
            catch (RegistrationProblem ex)
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();

                var fallback = await db.DeTais.AsNoTracking()
                    .Where(x => x.MaDeTai == topicId)
                    .Select(x => new
                    {
                        x.MaDeTai,
                        x.TenDeTai,
                        x.TrangThai,
                        x.KhoaNhomVaGVHD,
                        x.KhoaTenDeTai,
                        MaNhom = db.NhomSinhViens
                            .Where(g => g.MaDeTai == x.MaDeTai && !g.DaXoa)
                            .Select(g => (int?)g.MaNhom)
                            .FirstOrDefault() ?? 0
                    })
                    .FirstOrDefaultAsync(ct);

                results.Add(new FacultyBatchApproveItemResult(
                    topicId,
                    TopicApprovalPolicy.FormatTopicCode(topicId),
                    fallback?.TenDeTai ?? $"Đề tài #{topicId}",
                    fallback?.MaNhom ?? 0,
                    ThanhCong: false,
                    fallback?.TrangThai ?? "KhongXacDinh",
                    fallback?.KhoaNhomVaGVHD ?? false,
                    fallback?.KhoaTenDeTai ?? false,
                    DaKhoiTaoTaiLieu: false,
                    DaKhoiTaoBinhLuan: false,
                    ex.Message));
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();

                results.Add(new FacultyBatchApproveItemResult(
                    topicId,
                    TopicApprovalPolicy.FormatTopicCode(topicId),
                    $"Đề tài #{topicId}",
                    0,
                    ThanhCong: false,
                    "LoiDongThoi",
                    KhoaNhomVaGVHD: false,
                    KhoaTenDeTai: false,
                    DaKhoiTaoTaiLieu: false,
                    DaKhoiTaoBinhLuan: false,
                    "Xung đột dữ liệu khi cập nhật đề tài. Vui lòng thử lại."));
            }
        }

        return TopicApprovalPolicy.BuildBatchResponse(results);
    }

    private async Task ApplyDecisionCoreAsync(
        int topicId,
        string? rawDecision,
        string? rawReason,
        int actor,
        bool isBatch,
        CancellationToken ct)
    {
        var topic = await db.DeTais.FirstOrDefaultAsync(x => x.MaDeTai == topicId, ct)
            ?? throw Problem(404, $"Không tìm thấy đề tài #{topicId}.");
        if (!TopicApprovalPolicy.CanFacultyDecide(topic.TrangThai))
            throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(topicId)} không ở trạng thái chờ Khoa duyệt (trạng thái hiện tại: {topic.TrangThai}).");

        var decision = rawDecision?.Trim() ?? "";
        if (!TopicApprovalPolicy.IsValidDecision(decision))
            throw Problem(422, "Kết quả xét duyệt không hợp lệ (chỉ nhận Duyet, YeuCauSua, TuChoi).");
        if (TopicApprovalPolicy.NeedsReason(decision) && string.IsNullOrWhiteSpace(rawReason))
            throw Problem(422, "Yêu cầu chỉnh sửa hoặc từ chối đề tài bắt buộc phải nhập lý do.");

        var group = await db.NhomSinhViens.FirstOrDefaultAsync(x => x.MaDeTai == topicId && !x.DaXoa, ct)
            ?? throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(topicId)} chưa gắn với nhóm nghiên cứu hợp lệ.");

        var activeSupervisor = await db.VaiTroGiangViens.FirstOrDefaultAsync(x =>
            x.MaDeTai == topicId &&
            x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
            x.NgayKetThuc == null, ct);

        if (decision == TopicApprovalPolicy.DecisionApprove)
        {
            if (activeSupervisor is null)
                throw Problem(409, $"Đề tài {TopicApprovalPolicy.FormatTopicCode(topicId)} chưa có GVHD xác nhận hướng dẫn.");

            var rules = await db.CauHinhDots.AsNoTracking()
                .FirstOrDefaultAsync(x => x.MaDot == topic.MaDot, ct)
                ?? throw Problem(409, "Đợt nghiên cứu chưa có cấu hình chính thức.");

            var studentIds = await db.ThanhVienNhoms
                .Where(x => x.MaNhom == group.MaNhom && x.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(x => x.MaSinhVien).Distinct()
                .ToListAsync(ct);
            if (!studentIds.Contains(group.MaTruongNhom)) studentIds.Add(group.MaTruongNhom);

            if (!GroupResearchPolicy.MembersValid(studentIds.Count, rules.SoTVToiThieu, rules.SoTVToiDa))
                throw Problem(409, $"Nhóm #{group.MaNhom} có {studentIds.Count} thành viên (quy định từ {rules.SoTVToiThieu} đến {rules.SoTVToiDa}).");

            foreach (var studentId in studentIds)
            {
                var eligibility = await groupResearchService.EligibilityAsync(group.MaDot, studentId, ct);
                if (eligibility.SoTinChi is null ||
                    eligibility.SoTinChi < eligibility.TinChiYeuCau ||
                    eligibility.Loi.Any(x => x.Contains("Bị cấm đăng ký", StringComparison.Ordinal)))
                {
                    throw Problem(409, $"Thành viên #{studentId} trong nhóm #{group.MaNhom} không đủ điều kiện học vụ hoặc đang bị cấm đăng ký.");
                }
            }

            // Use the same accepted-supervision count as the GVHD dashboard.
            // Published topics and unaccepted registration requests never consume accepted slots.
            var capacity = await groupResearchService.CapacityAsync(activeSupervisor.MaGiangVien, topic.MaDot, ct);
            if (capacity.DaNhan > rules.SoDeTaiToiDaGVHD)
                throw Problem(409, $"GVHD của đề tài {TopicApprovalPolicy.FormatTopicCode(topicId)} đang vượt giới hạn hướng dẫn ({capacity.DaNhan}/{rules.SoDeTaiToiDaGVHD}).");

            if (await db.VaiTroGiangViens.AnyAsync(x =>
                x.MaDeTai == topicId &&
                x.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB &&
                x.MaGiangVien == activeSupervisor.MaGiangVien &&
                x.NgayKetThuc == null, ct))
            {
                throw Problem(409, $"GVHD của đề tài {TopicApprovalPolicy.FormatTopicCode(topicId)} không được đồng thời là GVPB.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var before = new
        {
            topic.TrangThai,
            topic.KhoaNhomVaGVHD,
            topic.KhoaTenDeTai,
            topic.DaLuuTru
        };

        var outcome = TopicApprovalPolicy.ResolveOutcome(decision);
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
                activeSupervisor.LyDoThayDoi = string.IsNullOrWhiteSpace(rawReason)
                    ? "Khoa từ chối đề tài"
                    : $"Khoa từ chối đề tài: {rawReason.Trim()}";
            }
        }

        topic.NgayCapNhat = now;

        if (outcome.InitializeWorkspace)
        {
            var pendingInvites = await db.ThanhVienNhoms
                .Where(x => x.MaNhom == group.MaNhom && x.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan)
                .ToListAsync(ct);
            foreach (var invite in pendingInvites)
            {
                invite.TrangThai = TrangThaiThanhVienNhom.TuChoi;
                invite.NgayRoi = now;
            }

            await InitializeWorkspaceAsync(topicId, actor, now, ct);
        }

        var note = string.IsNullOrWhiteSpace(rawReason) ? null : rawReason.Trim();
        db.YeuCaus.Add(new YeuCau
        {
            MaDot = topic.MaDot,
            MaDeTai = topicId,
            MaNguoiGui = group.MaTruongNhom,
            LoaiYeuCau = FacultyDecisionRequestType,
            LyDo = decision switch
            {
                TopicApprovalPolicy.DecisionApprove => "Khoa phê duyệt đề tài chính thức",
                TopicApprovalPolicy.DecisionRequestRevision => note ?? "Khoa yêu cầu chỉnh sửa đề tài",
                _ => note ?? "Khoa từ chối đề tài"
            },
            NoiDungDeXuat = JsonSerializer.Serialize(new
            {
                ketQua = decision,
                lyDo = note,
                khoaNhomVaGVHD = topic.KhoaNhomVaGVHD,
                khoaTenDeTai = topic.KhoaTenDeTai,
                daLuuTru = topic.DaLuuTru,
                khoiTaoKhongGianTaiLieu = outcome.InitializeWorkspace,
                khoiTaoKhongGianBinhLuan = outcome.InitializeWorkspace,
                duyetHangLoat = isBatch
            }, Json),
            TrangThai = decision == TopicApprovalPolicy.DecisionApprove
                ? TrangThaiYeuCau.DaDuyet
                : TrangThaiYeuCau.TuChoi,
            MaNguoiDuyet = actor,
            NgayGui = now,
            NgayDuyet = now,
            GhiChuDuyet = note
        });

        var actionCode = decision switch
        {
            TopicApprovalPolicy.DecisionApprove => isBatch ? "KhoaDuyetHangLoat" : "KhoaDuyetDeTai",
            TopicApprovalPolicy.DecisionRequestRevision => "KhoaYeuCauSua",
            _ => "KhoaTuChoiDeTai"
        };

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = decision switch
            {
                TopicApprovalPolicy.DecisionApprove => HanhDongNhatKy.Approve,
                TopicApprovalPolicy.DecisionReject => HanhDongNhatKy.Reject,
                _ => HanhDongNhatKy.Update
            },
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(before, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = actionCode,
                payload = new
                {
                    topic.TrangThai,
                    topic.KhoaNhomVaGVHD,
                    topic.KhoaTenDeTai,
                    topic.DaLuuTru,
                    workspaceInitialized = outcome.InitializeWorkspace
                }
            }, Json),
            LyDo = note is null ? actionCode : $"{actionCode}: {note}",
            ThoiGian = now
        });

        var notifyTitle = decision switch
        {
            TopicApprovalPolicy.DecisionApprove => "Đề tài đã được Khoa phê duyệt chính thức",
            TopicApprovalPolicy.DecisionRequestRevision => "Khoa yêu cầu chỉnh sửa đề tài",
            _ => "Khoa đã từ chối đề tài"
        };
        var notifyContent = decision switch
        {
            TopicApprovalPolicy.DecisionApprove =>
                $"Đề tài '{topic.TenDeTai}' đã được Khoa duyệt chính thức. Nhóm & GVHD đã được khóa, không gian tài liệu và bình luận đã được khởi tạo.",
            TopicApprovalPolicy.DecisionRequestRevision =>
                $"Khoa yêu cầu chỉnh sửa đề tài '{topic.TenDeTai}': {note}",
            _ =>
                $"Đề tài '{topic.TenDeTai}' đã bị Khoa từ chối và lưu trữ kèm nhãn: {note}"
        };

        AddNotification(group.MaTruongNhom, notifyTitle, notifyContent, topicId, now);
        if (activeSupervisor is not null)
            AddNotification(activeSupervisor.MaGiangVien, notifyTitle, notifyContent, topicId, now);
    }

    private async Task InitializeWorkspaceAsync(
        int topicId,
        int actor,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var hasDocWorkspace = await db.TaiLieus.AnyAsync(x => x.MaDeTai == topicId, ct);
        if (!hasDocWorkspace)
        {
            db.TaiLieus.Add(new TaiLieu
            {
                MaDeTai = topicId,
                MaNguoiNop = actor,
                LoaiTaiLieu = TopicApprovalPolicy.WorkspaceDocumentType,
                KieuNguon = KieuNguonTaiLieu.LienKet,
                DuongDan = $"/topics/{topicId}/documents",
                PhienBan = 1,
                TrangThai = TopicApprovalPolicy.WorkspaceDocumentStatus,
                QuaHan = false,
                Snapshot = JsonSerializer.Serialize(new
                {
                    workspaceInitialized = true,
                    initializedBy = actor,
                    initializedAt = now
                }, Json),
                GhiChu = "Khởi tạo không gian tài liệu khi Khoa phê duyệt đề tài chính thức.",
                NgayNop = now
            });
        }

        var hasCommentWorkspace = await db.BinhLuans.AnyAsync(x => x.MaDeTai == topicId, ct);
        if (!hasCommentWorkspace)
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

    private async Task<TopicWorkspaceView> WorkspaceAsync(int topicId, CancellationToken ct)
    {
        var docCount = await db.TaiLieus.AsNoTracking().CountAsync(x => x.MaDeTai == topicId, ct);
        var commentCount = await db.BinhLuans.AsNoTracking().CountAsync(x => x.MaDeTai == topicId, ct);
        var initDoc = await db.TaiLieus.AsNoTracking()
            .Where(x => x.MaDeTai == topicId)
            .OrderBy(x => x.NgayNop)
            .Select(x => new { x.DuongDan, x.NgayNop })
            .FirstOrDefaultAsync(ct);

        return new TopicWorkspaceView(
            DaKhoiTaoTaiLieu: docCount > 0,
            DaKhoiTaoBinhLuan: commentCount > 0,
            SoTaiLieu: docCount,
            SoBinhLuan: commentCount,
            DuongDanKhongGian: initDoc?.DuongDan ?? (docCount > 0 ? $"/topics/{topicId}/documents" : null),
            NgayKhoiTao: initDoc?.NgayNop);
    }

    private async Task<FacultyTopicSummaryView> SummaryInternalAsync(int topicId, CancellationToken ct)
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
                    + (x.ThanhVienNhoms.Any(m => m.MaSinhVien == x.MaTruongNhom && m.TrangThai == TrangThaiThanhVienNhom.DaVao) ? 0 : 1)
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

        var latestNote = await db.YeuCaus.AsNoTracking()
            .Where(x => x.MaDeTai == topicId &&
                (x.LoaiYeuCau == FacultyDecisionRequestType || x.LoaiYeuCau == ProposalRequestType) &&
                x.GhiChuDuyet != null &&
                x.GhiChuDuyet != "")
            .OrderByDescending(x => x.NgayDuyet ?? x.NgayGui)
            .Select(x => x.GhiChuDuyet)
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
            latestNote,
            hasDocWorkspace,
            hasCommentWorkspace,
            topic.NgayTao,
            topic.NgayCapNhat);
    }
}
