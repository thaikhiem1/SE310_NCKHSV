using System.Data;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Completion;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Budget;

/// <summary>Dịch vụ quản lý kinh phí đề tài: cấu hình đợt, dự toán, tạm ứng, thanh toán, hoàn ứng và quyết toán (UC-50..UC-55).</summary>
public sealed class BudgetService(AppDbContext db, IFileStorage storage, IDocumentConverter converter)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string[] AllowedReceiptExtensions = [".pdf", ".png", ".jpg", ".jpeg", ".docx", ".xlsx"];

    private static DateTimeOffset Now => DateTimeOffset.UtcNow;
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    /// <summary>Kiểm tra điều kiện nghiệp vụ; ném ngoại lệ HTTP nếu không đạt.</summary>
    private static void Require(bool condition, string message, int status = 409)
    {
        if (!condition) throw Problem(status, message);
    }

    /// <summary>Chuẩn hóa và kiểm tra chuỗi bắt buộc theo độ dài.</summary>
    private static string RequireText(string? value, string label, int min = 3, int max = 2000)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length < min || trimmed.Length > max)
            throw Problem(422, $"{label} phải từ {min} đến {max} ký tự.");
        return trimmed;
    }

    /// <summary>Ghi nhật ký audit cho mọi thao tác thay đổi kinh phí.</summary>
    private void AddAudit(int actor, int? topicId, string action, string entityType, int entityId, object? before, object? after, string reason) =>
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            MaThucThe = entityId,
            LoaiThucThe = entityType,
            HanhDong = action,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after, Json),
            LyDo = reason,
            ThoiGian = Now
        });

    /// <summary>Gửi thông báo trong hệ thống tới danh sách người dùng liên quan.</summary>
    private async Task NotifyAsync(IEnumerable<int> userIds, int topicId, string title, string body, CancellationToken ct)
    {
        var now = Now;
        foreach (var uid in userIds.Distinct())
        {
            db.ThongBaos.Add(new ThongBao
            {
                MaNguoiDung = uid,
                LoaiThongBao = "KinhPhiDeTai",
                KenhGui = KenhGuiThongBao.TrongHeThong,
                TieuDe = title,
                NoiDung = body,
                LoaiDoiTuong = "DeTai",
                MaDoiTuong = topicId,
                TrangThaiGui = TrangThaiGuiThongBao.DaGui,
                NgayGui = now,
                NgayTao = now
            });
        }
        await Task.CompletedTask;
    }

    // =========================================================================
    // UC-50: Cấu hình định mức kinh phí theo Đợt
    // =========================================================================

    /// <summary>Lấy cấu hình kinh phí của một Đợt (trả mặc định nếu chưa cấu hình riêng).</summary>
    public async Task<RoundBudgetConfigDto> GetRoundConfigAsync(int roundId, CancellationToken ct)
    {
        var round = await db.DotDangKys.AsNoTracking()
            .Where(d => d.MaDot == roundId && !d.DaXoa)
            .Select(d => new { d.MaDot, d.TenDot })
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy đợt nghiên cứu.");

        var cfg = await db.CauHinhKinhPhiDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == roundId, ct);

        return cfg is null
            ? new RoundBudgetConfigDto(round.MaDot, round.TenDot, 0m, 50m, true, true, null, null)
            : new RoundBudgetConfigDto(round.MaDot, round.TenDot, cfg.HanMucToiDaMoiDeTai, cfg.TyLeTamUngToiDa,
                cfg.BatBuocQuyetToanTruocNghiemThu, cfg.ChoPhepBoSungDuToan, cfg.GhiChu, cfg.NgayCapNhat);
    }

    /// <summary>Admin tạo hoặc cập nhật cấu hình định mức kinh phí của Đợt.</summary>
    public async Task<RoundBudgetConfigDto> UpsertRoundConfigAsync(
        int roundId, int actor, UpsertRoundBudgetConfigRequest request, CancellationToken ct)
    {
        var (valid, err) = BudgetPolicy.ValidateRoundConfig(request.HanMucToiDaMoiDeTai, request.TyLeTamUngToiDa);
        Require(valid, err ?? "Cấu hình kinh phí không hợp lệ.", 422);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var round = await db.DotDangKys.AsNoTracking()
            .Where(d => d.MaDot == roundId && !d.DaXoa)
            .Select(d => new { d.MaDot, d.TenDot })
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy đợt nghiên cứu.");

        var cfg = await db.CauHinhKinhPhiDots.SingleOrDefaultAsync(c => c.MaDot == roundId, ct);
        var before = cfg is null ? null : new
        {
            cfg.HanMucToiDaMoiDeTai, cfg.TyLeTamUngToiDa, cfg.BatBuocQuyetToanTruocNghiemThu, cfg.ChoPhepBoSungDuToan, cfg.GhiChu
        };

        if (cfg is null)
        {
            cfg = new CauHinhKinhPhiDot { MaDot = roundId };
            db.CauHinhKinhPhiDots.Add(cfg);
        }

        cfg.HanMucToiDaMoiDeTai = decimal.Round(request.HanMucToiDaMoiDeTai, 0, MidpointRounding.AwayFromZero);
        cfg.TyLeTamUngToiDa = decimal.Round(request.TyLeTamUngToiDa, 2, MidpointRounding.AwayFromZero);
        cfg.BatBuocQuyetToanTruocNghiemThu = request.BatBuocQuyetToanTruocNghiemThu;
        cfg.ChoPhepBoSungDuToan = request.ChoPhepBoSungDuToan;
        cfg.GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim();
        cfg.MaNguoiCapNhat = actor;
        cfg.NgayCapNhat = Now;

        await db.SaveChangesAsync(ct);

        AddAudit(actor, null, before is null ? HanhDongNhatKy.Add : HanhDongNhatKy.Update,
            "CauHinhKinhPhiDot", cfg.MaCauHinhKinhPhi, before,
            new { cfg.HanMucToiDaMoiDeTai, cfg.TyLeTamUngToiDa, cfg.BatBuocQuyetToanTruocNghiemThu, cfg.ChoPhepBoSungDuToan, cfg.GhiChu },
            "CauHinhKinhPhiDot");

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new RoundBudgetConfigDto(round.MaDot, round.TenDot, cfg.HanMucToiDaMoiDeTai, cfg.TyLeTamUngToiDa,
            cfg.BatBuocQuyetToanTruocNghiemThu, cfg.ChoPhepBoSungDuToan, cfg.GhiChu, cfg.NgayCapNhat);
    }

    // =========================================================================
    // Xem danh sách & chi tiết kinh phí minh bạch theo vai trò
    // =========================================================================

    /// <summary>Lấy danh sách tổng hợp kinh phí các đề tài theo vai trò (SV, GVHD, Khoa/Admin).</summary>
    public async Task<List<TopicBudgetListItemDto>> ListTopicsBudgetAsync(
        int actor, VaiTroHeThong role, int? roundId, CancellationToken ct)
    {
        var visibleStatuses = TrangThaiDeTai.ExecutionStartedStatuses.ToArray();
        var query = db.DeTais.AsNoTracking().Where(t => visibleStatuses.Contains(t.TrangThai));
        if (roundId.HasValue) query = query.Where(t => t.MaDot == roundId.Value);

        if (role == VaiTroHeThong.SinhVien)
        {
            query = query.Where(t => db.NhomSinhViens.Any(g => !g.DaXoa && g.MaDeTai == t.MaDeTai
                && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao))));
        }
        else if (role == VaiTroHeThong.GiangVien)
        {
            query = query.Where(t => t.VaiTroGiangViens.Any(v => v.MaGiangVien == actor
                && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null));
        }

        var topics = await query.OrderByDescending(t => t.NgayCapNhat)
            .Select(t => new { t.MaDeTai, t.TenDeTai, t.TrangThai })
            .ToListAsync(ct);

        var ids = topics.Select(t => t.MaDeTai).ToArray();
        if (ids.Length == 0) return [];

        var supervisors = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => ids.Contains(v.MaDeTai) && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => new { v.MaDeTai, v.GiangVien.HoTen })
            .ToListAsync(ct);
        var supMap = supervisors.GroupBy(x => x.MaDeTai).ToDictionary(g => g.Key, g => g.First().HoTen);

        var estimates = await db.DuToanKinhPhis.AsNoTracking()
            .Where(d => ids.Contains(d.MaDeTai))
            .OrderByDescending(d => d.PhienBan)
            .Select(d => new { d.MaDeTai, d.TongDuToan, d.HanMucDuocCap, d.TrangThai, d.PhienBan })
            .ToListAsync(ct);

        var expenses = await db.KhoanChiKinhPhis.AsNoTracking()
            .Where(k => ids.Contains(k.MaDeTai))
            .Select(k => new { k.MaDeTai, k.LoaiGiaoDich, k.TrangThai, k.SoTienDeNghi, k.SoTienDuyet })
            .ToListAsync(ct);

        return topics.Select(t =>
        {
            var topicEstimates = estimates.Where(e => e.MaDeTai == t.MaDeTai).ToList();
            var activeApproved = topicEstimates.FirstOrDefault(e => e.TrangThai == BudgetPolicy.EstimateApproved);
            var latestEstimate = topicEstimates.FirstOrDefault();
            var topicExpenses = expenses.Where(e => e.MaDeTai == t.MaDeTai)
                .Select(e => new ExpenseLedgerRow(e.LoaiGiaoDich, e.TrangThai, e.SoTienDeNghi, e.SoTienDuyet))
                .ToList();
            var ledger = BudgetPolicy.ComputeLedger(activeApproved?.HanMucDuocCap, topicExpenses);
            var pendingCount = topicExpenses.Count(e => e.TrangThai is BudgetPolicy.ExpensePendingSupervisor or BudgetPolicy.ExpensePendingFaculty or BudgetPolicy.ExpenseApproved);

            return new TopicBudgetListItemDto(
                MaDeTai: t.MaDeTai,
                TenDeTai: t.TenDeTai,
                TrangThaiDeTai: t.TrangThai,
                TenGVHD: supMap.TryGetValue(t.MaDeTai, out var sName) ? sName : null,
                TongDuToan: latestEstimate?.TongDuToan,
                HanMucDuocCap: activeApproved?.HanMucDuocCap,
                TongDaChiThucTe: ledger.TongDaChiThucTe,
                TongDangChoDuyet: ledger.TongDangChoDuyet,
                ConLaiKhaDung: ledger.ConLaiKhaDung,
                TamUngChuaQuyetToan: ledger.TamUngChuaQuyetToan,
                TrangThaiDuToan: latestEstimate?.TrangThai,
                SoKhoanChoDuyet: pendingCount);
        }).ToList();
    }

    /// <summary>Lấy chi tiết sổ cái, lịch sử dự toán và các khoản chi của một đề tài.</summary>
    public async Task<TopicBudgetDetailDto> GetTopicBudgetDetailAsync(
        int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var topic = await EnsureCanReadAsync(topicId, actor, role, ct);
        Require(BudgetPolicy.CanAccessBudget(topic.TrangThai),
            "Chức năng kinh phí chỉ mở khi đề tài chính thức bước vào giai đoạn thực hiện.");

        var roundConfig = await GetRoundConfigAsync(topic.MaDot, ct);

        var estimates = await db.DuToanKinhPhis.AsNoTracking()
            .Where(d => d.MaDeTai == topicId)
            .OrderByDescending(d => d.PhienBan)
            .Select(d => new BudgetEstimateDto(
                d.MaDuToan,
                d.MaDeTai,
                d.PhienBan,
                d.TongDuToan,
                d.HanMucDuocCap,
                d.TrangThai,
                d.LyDo,
                d.NguoiTao.HoTen,
                d.NgayXacNhanGVHD,
                d.NgayDuyetKhoa,
                d.NgayTao,
                d.HangMucs.OrderBy(h => h.MaHangMuc).Select(h => new BudgetItemDto(
                    h.MaHangMuc, h.LoaiChiPhi, h.TenKhoanMuc, h.SoTienDuKien, h.GhiChu)).ToList()))
            .ToListAsync(ct);

        var expenses = await db.KhoanChiKinhPhis.AsNoTracking()
            .Where(k => k.MaDeTai == topicId)
            .OrderByDescending(k => k.NgayTao)
            .Select(k => new BudgetExpenseDto(
                k.MaKhoanChi,
                k.MaDeTai,
                k.MaDuToan,
                k.MaHangMuc,
                k.HangMuc != null ? k.HangMuc.TenKhoanMuc : null,
                k.LoaiGiaoDich,
                k.SoTienDeNghi,
                k.SoTienDuyet,
                k.NoiDung,
                k.MaTaiLieuChungTu,
                k.TaiLieuChungTu != null ? k.TaiLieuChungTu.GhiChu ?? k.TaiLieuChungTu.DuongDan : null,
                k.TrangThai,
                k.MaThamChieuGiaiNgan,
                k.LyDoTuChoi,
                k.NguoiDeNghi.HoTen,
                k.NgayXacNhanGVHD,
                k.NgayDuyetKhoa,
                k.NgayGiaiNgan,
                k.NgayTao))
            .ToListAsync(ct);

        var approvedEstimate = estimates.FirstOrDefault(e => e.TrangThai == BudgetPolicy.EstimateApproved);
        var currentEstimate = estimates.FirstOrDefault(e => e.TrangThai != BudgetPolicy.EstimateReplaced) ?? estimates.FirstOrDefault();

        var ledgerRows = expenses.Select(e => new ExpenseLedgerRow(e.LoaiGiaoDich, e.TrangThai, e.SoTienDeNghi, e.SoTienDuyet)).ToList();
        var ledger = BudgetPolicy.ComputeLedger(approvedEstimate?.HanMucDuocCap, ledgerRows);

        var hasPendingEstimate = estimates.Any(e => e.TrangThai is BudgetPolicy.EstimatePendingSupervisor or BudgetPolicy.EstimatePendingFaculty);
        var blocking = BudgetPolicy.GetSettlementBlockingReasons(roundConfig.BatBuocQuyetToanTruocNghiemThu, hasPendingEstimate, ledgerRows);

        return new TopicBudgetDetailDto(
            MaDeTai: topic.MaDeTai,
            TenDeTai: topic.TenDeTai,
            TrangThaiDeTai: topic.TrangThai,
            MaDot: topic.MaDot,
            TenDot: roundConfig.TenDot,
            CoTheChinhSua: BudgetPolicy.CanMutateBudget(topic.TrangThai, topic.DaHuy, topic.DaLuuTru),
            CauHinhDot: roundConfig,
            SoCai: ledger,
            DuToanHienTai: currentEstimate,
            LichSuDuToan: estimates,
            KhoanChis: expenses,
            LyDoChanQuyetToan: blocking);
    }

    // =========================================================================
    // UC-51: CNĐT lập / chỉnh sửa / gửi duyệt dự toán kinh phí
    // =========================================================================

    /// <summary>CNĐT lưu nháp hoặc gửi duyệt dự toán kinh phí cho đề tài đang thực hiện.</summary>
    public async Task<BudgetEstimateDto> SaveEstimateAsync(
        int topicId, int actor, SaveEstimateRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var topic = await LoadMutableTopicForLeaderAsync(topicId, actor, null, ct);
        var roundCfg = await GetRoundConfigAsync(topic.MaDot, ct);

        var rules = (request.HangMucs ?? []).Select(x => new BudgetItemRule(x.LoaiChiPhi.Trim(), x.TenKhoanMuc.Trim(), x.SoTienDuKien)).ToList();
        var (valid, err, total) = BudgetPolicy.ValidateEstimateItems(rules, roundCfg.HanMucToiDaMoiDeTai);
        Require(valid, err ?? "Danh sách hạng mục dự toán không hợp lệ.", 422);

        var existingApproved = await db.DuToanKinhPhis.AnyAsync(d => d.MaDeTai == topicId && d.TrangThai == BudgetPolicy.EstimateApproved, ct);
        if (existingApproved && !roundCfg.ChoPhepBoSungDuToan)
            throw Problem(409, "Đợt nghiên cứu không cho phép lập dự toán bổ sung sau khi đã duyệt.");

        var pending = await db.DuToanKinhPhis.AnyAsync(d => d.MaDeTai == topicId
            && (d.TrangThai == BudgetPolicy.EstimatePendingSupervisor || d.TrangThai == BudgetPolicy.EstimatePendingFaculty), ct);
        Require(!pending, "Đề tài đang có phiên bản dự toán chờ duyệt; không thể tạo mới lúc này.");

        // Nếu đang có bản Nhap thì cập nhật lại; ngược lại tăng PhienBan mới
        var draft = await db.DuToanKinhPhis.Include(d => d.HangMucs)
            .FirstOrDefaultAsync(d => d.MaDeTai == topicId && d.TrangThai == BudgetPolicy.EstimateDraft, ct);

        var nextStatus = request.GuiDuyetNgay ? BudgetPolicy.EstimatePendingSupervisor : BudgetPolicy.EstimateDraft;
        var now = Now;

        if (draft is null)
        {
            var maxVersion = await db.DuToanKinhPhis.Where(d => d.MaDeTai == topicId).MaxAsync(d => (int?)d.PhienBan, ct) ?? 0;
            draft = new DuToanKinhPhi
            {
                MaDeTai = topicId,
                PhienBan = maxVersion + 1,
                TongDuToan = total,
                TrangThai = nextStatus,
                LyDo = string.IsNullOrWhiteSpace(request.LyDo) ? null : request.LyDo.Trim(),
                MaNguoiTao = actor,
                NgayTao = now,
                NgayCapNhat = now
            };
            db.DuToanKinhPhis.Add(draft);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            draft.TongDuToan = total;
            draft.TrangThai = nextStatus;
            draft.LyDo = string.IsNullOrWhiteSpace(request.LyDo) ? null : request.LyDo.Trim();
            draft.NgayCapNhat = now;
            db.HangMucDuToans.RemoveRange(draft.HangMucs);
            await db.SaveChangesAsync(ct);
        }

        foreach (var item in request.HangMucs!)
        {
            db.HangMucDuToans.Add(new HangMucDuToan
            {
                MaDuToan = draft.MaDuToan,
                LoaiChiPhi = item.LoaiChiPhi.Trim(),
                TenKhoanMuc = item.TenKhoanMuc.Trim(),
                SoTienDuKien = decimal.Round(item.SoTienDuKien, 0, MidpointRounding.AwayFromZero),
                GhiChu = string.IsNullOrWhiteSpace(item.GhiChu) ? null : item.GhiChu.Trim()
            });
        }

        AddAudit(actor, topicId, HanhDongNhatKy.Add, "DuToanKinhPhi", draft.MaDuToan,
            null, new { draft.PhienBan, draft.TongDuToan, draft.TrangThai },
            request.GuiDuyetNgay ? "GuiDuyetDuToanKinhPhi" : "LuuNhapDuToanKinhPhi");

        if (request.GuiDuyetNgay)
        {
            var supIds = await SupervisorIdsAsync(topicId, ct);
            await NotifyAsync(supIds, topicId, "Có dự toán kinh phí mới chờ xác nhận",
                $"{topic.TenDeTai} · Phiên bản v{draft.PhienBan} ({draft.TongDuToan:N0} đ).", ct);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var detail = await GetTopicBudgetDetailAsync(topicId, actor, VaiTroHeThong.SinhVien, ct);
        return detail.LichSuDuToan.First(e => e.MaDuToan == draft.MaDuToan);
    }

    // =========================================================================
    // UC-52 & UC-53: GVHD xác nhận & Khoa phê duyệt dự toán kinh phí
    // =========================================================================

    /// <summary>GVHD xác nhận hoặc trả lại dự toán kinh phí của đề tài mình hướng dẫn (UC-52).</summary>
    public async Task<BudgetEstimateDto> SupervisorDecideEstimateAsync(
        int estimateId, int actor, BudgetDecisionRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var estimate = await db.DuToanKinhPhis.Include(d => d.DeTai)
            .SingleOrDefaultAsync(d => d.MaDuToan == estimateId, ct)
            ?? throw Problem(404, "Không tìm thấy dự toán kinh phí.");

        Require(BudgetPolicy.CanMutateBudget(estimate.DeTai.TrangThai, estimate.DeTai.DaHuy, estimate.DeTai.DaLuuTru),
            "Đề tài đã khóa kinh phí, không thể duyệt dự toán.");
        Require(await IsSupervisorAsync(estimate.MaDeTai, actor, ct), "Bạn không phải GVHD của đề tài này.", 403);
        Require(estimate.TrangThai == BudgetPolicy.EstimatePendingSupervisor, "Dự toán không ở trạng thái chờ GVHD xác nhận.");

        var before = new { estimate.TrangThai, estimate.LyDo };
        var now = Now;

        if (request.ChapNhan)
        {
            estimate.TrangThai = BudgetPolicy.EstimatePendingFaculty;
            estimate.MaNguoiXacNhanGVHD = actor;
            estimate.NgayXacNhanGVHD = now;
            estimate.LyDo = string.IsNullOrWhiteSpace(request.LyDo) ? estimate.LyDo : request.LyDo.Trim();
        }
        else
        {
            estimate.TrangThai = BudgetPolicy.EstimateRejected;
            estimate.MaNguoiXacNhanGVHD = actor;
            estimate.NgayXacNhanGVHD = now;
            estimate.LyDo = RequireText(request.LyDo, "Lý do từ chối dự toán", 5, 2000);
        }
        estimate.NgayCapNhat = now;

        AddAudit(actor, estimate.MaDeTai,
            request.ChapNhan ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            "DuToanKinhPhi", estimate.MaDuToan, before,
            new { estimate.TrangThai, estimate.LyDo },
            request.ChapNhan ? "GVHDXacNhanDuToan" : $"GVHDTuChoiDuToan: {estimate.LyDo}");

        var recipients = request.ChapNhan ? await FacultyIdsAsync(ct) : await StudentIdsAsync(estimate.MaDeTai, ct);
        await NotifyAsync(recipients, estimate.MaDeTai,
            request.ChapNhan ? "GVHD đã xác nhận dự toán kinh phí" : "GVHD trả lại dự toán kinh phí",
            $"{estimate.DeTai.TenDeTai} · v{estimate.PhienBan} ({estimate.TongDuToan:N0} đ).", ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var detail = await GetTopicBudgetDetailAsync(estimate.MaDeTai, actor, VaiTroHeThong.GiangVien, ct);
        return detail.LichSuDuToan.First(e => e.MaDuToan == estimate.MaDuToan);
    }

    /// <summary>Khoa phê duyệt dự toán, cấp hạn mức chính thức hoặc từ chối (UC-53).</summary>
    public async Task<BudgetEstimateDto> FacultyDecideEstimateAsync(
        int estimateId, int actor, BudgetDecisionRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var estimate = await db.DuToanKinhPhis.Include(d => d.DeTai)
            .SingleOrDefaultAsync(d => d.MaDuToan == estimateId, ct)
            ?? throw Problem(404, "Không tìm thấy dự toán kinh phí.");

        Require(BudgetPolicy.CanMutateBudget(estimate.DeTai.TrangThai, estimate.DeTai.DaHuy, estimate.DeTai.DaLuuTru),
            "Đề tài đã khóa kinh phí, không thể duyệt dự toán.");
        Require(estimate.TrangThai == BudgetPolicy.EstimatePendingFaculty, "Dự toán không ở trạng thái chờ Khoa phê duyệt.");

        var roundCfg = await GetRoundConfigAsync(estimate.DeTai.MaDot, ct);
        var before = new { estimate.TrangThai, estimate.HanMucDuocCap, estimate.LyDo };
        var now = Now;

        if (request.ChapNhan)
        {
            var cap = decimal.Round(request.HanMucDuocCap ?? estimate.TongDuToan, 0, MidpointRounding.AwayFromZero);
            Require(cap > 0m && cap <= estimate.TongDuToan,
                "Hạn mức được cấp phải lớn hơn 0 và không vượt quá tổng dự toán đề xuất.", 422);
            if (roundCfg.HanMucToiDaMoiDeTai > 0m)
                Require(cap <= roundCfg.HanMucToiDaMoiDeTai, $"Hạn mức được cấp vượt trần của Đợt ({roundCfg.HanMucToiDaMoiDeTai:N0} đ).", 422);

            // Kiểm tra tổng đã chi + đang chờ không vượt hạn mức mới nếu là dự toán bổ sung
            var existingExpenses = await db.KhoanChiKinhPhis.AsNoTracking()
                .Where(k => k.MaDeTai == estimate.MaDeTai)
                .Select(k => new ExpenseLedgerRow(k.LoaiGiaoDich, k.TrangThai, k.SoTienDeNghi, k.SoTienDuyet))
                .ToListAsync(ct);
            var currentLedger = BudgetPolicy.ComputeLedger(cap, existingExpenses);
            Require(cap >= currentLedger.TongDaChiThucTe + currentLedger.TongDangChoDuyet,
                $"Hạn mức mới ({cap:N0} đ) nhỏ hơn tổng số tiền đã giải ngân & đang chờ ({currentLedger.TongDaChiThucTe + currentLedger.TongDangChoDuyet:N0} đ).", 409);

            // Chuyển bản đã duyệt cũ sang ThayThe (nhưng giữ liên kết KhoanChiKinhPhi cũ nguyên vẹn)
            var previousApproved = await db.DuToanKinhPhis
                .Where(d => d.MaDeTai == estimate.MaDeTai && d.TrangThai == BudgetPolicy.EstimateApproved && d.MaDuToan != estimate.MaDuToan)
                .ToListAsync(ct);
            foreach (var old in previousApproved)
            {
                old.TrangThai = BudgetPolicy.EstimateReplaced;
                old.NgayCapNhat = now;
            }

            estimate.TrangThai = BudgetPolicy.EstimateApproved;
            estimate.HanMucDuocCap = cap;
            estimate.MaNguoiDuyetKhoa = actor;
            estimate.NgayDuyetKhoa = now;
            estimate.LyDo = string.IsNullOrWhiteSpace(request.LyDo) ? estimate.LyDo : request.LyDo.Trim();
        }
        else
        {
            estimate.TrangThai = BudgetPolicy.EstimateRejected;
            estimate.MaNguoiDuyetKhoa = actor;
            estimate.NgayDuyetKhoa = now;
            estimate.LyDo = RequireText(request.LyDo, "Lý do từ chối dự toán", 5, 2000);
        }
        estimate.NgayCapNhat = now;

        AddAudit(actor, estimate.MaDeTai,
            request.ChapNhan ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            "DuToanKinhPhi", estimate.MaDuToan, before,
            new { estimate.TrangThai, estimate.HanMucDuocCap, estimate.LyDo },
            request.ChapNhan ? "KhoaDuyetDuToanKinhPhi" : $"KhoaTuChoiDuToan: {estimate.LyDo}");

        var recipients = (await StudentIdsAsync(estimate.MaDeTai, ct)).Concat(await SupervisorIdsAsync(estimate.MaDeTai, ct));
        await NotifyAsync(recipients, estimate.MaDeTai,
            request.ChapNhan ? "Khoa đã phê duyệt hạn mức kinh phí" : "Khoa từ chối dự toán kinh phí",
            request.ChapNhan
                ? $"{estimate.DeTai.TenDeTai} · Hạn mức được cấp: {estimate.HanMucDuocCap:N0} đ."
                : $"{estimate.DeTai.TenDeTai} · Lý do: {estimate.LyDo}",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var detail = await GetTopicBudgetDetailAsync(estimate.MaDeTai, actor, VaiTroHeThong.Khoa, ct);
        return detail.LichSuDuToan.First(e => e.MaDuToan == estimate.MaDuToan);
    }

    // =========================================================================
    // UC-54: Đề nghị tạm ứng, thanh toán, hoàn ứng & giải ngân minh bạch
    // =========================================================================

    /// <summary>CNĐT tạo đề nghị tạm ứng, thanh toán hoặc hoàn ứng kèm chứng từ (UC-54).</summary>
    public async Task<BudgetExpenseDto> CreateExpenseAsync(
        int topicId, int actor, CreateExpenseRequest request, IFormFile? receiptFile, CancellationToken ct)
    {
        var description = RequireText(request.NoiDung, "Nội dung khoản chi", 5, 2000);
        var txType = request.LoaiGiaoDich?.Trim() ?? string.Empty;
        var amount = decimal.Round(request.SoTienDeNghi, 0, MidpointRounding.AwayFromZero);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var topic = await LoadMutableTopicForLeaderAsync(topicId, actor, txType, ct);
        var roundCfg = await GetRoundConfigAsync(topic.MaDot, ct);

        var approvedEstimate = await db.DuToanKinhPhis
            .Include(d => d.HangMucs)
            .Where(d => d.MaDeTai == topicId && d.TrangThai == BudgetPolicy.EstimateApproved)
            .OrderByDescending(d => d.PhienBan)
            .FirstOrDefaultAsync(ct) ?? throw Problem(409, "Đề tài chưa có dự toán được Khoa phê duyệt.");

        if (request.MaHangMuc.HasValue)
        {
            Require(approvedEstimate.HangMucs.Any(h => h.MaHangMuc == request.MaHangMuc.Value),
                "Hạng mục chi phí không thuộc dự toán đang hiệu lực của đề tài.", 422);
        }

        var existingExpenses = await db.KhoanChiKinhPhis.AsNoTracking()
            .Where(k => k.MaDeTai == topicId)
            .Select(k => new ExpenseLedgerRow(k.LoaiGiaoDich, k.TrangThai, k.SoTienDeNghi, k.SoTienDuyet))
            .ToListAsync(ct);

        var ledger = BudgetPolicy.ComputeLedger(approvedEstimate.HanMucDuocCap, existingExpenses);
        var hasReceipt = receiptFile is not null || !string.IsNullOrWhiteSpace(request.LinkChungTu);

        var (valid, err) = BudgetPolicy.ValidateExpenseRequest(txType, amount, hasReceipt, ledger, roundCfg.TyLeTamUngToiDa);
        Require(valid, err ?? "Đề nghị chi kinh phí không hợp lệ.", 422);

        TaiLieu? receiptDoc = null;
        string? uploadedKey = null;
        try
        {
            if (hasReceipt)
            {
                (receiptDoc, uploadedKey) = await SaveReceiptDocumentAsync(topic, actor, request.LinkChungTu, receiptFile, description, ct);
            }

            var now = Now;
            var expense = new KhoanChiKinhPhi
            {
                MaDeTai = topicId,
                MaDuToan = approvedEstimate.MaDuToan,
                MaHangMuc = request.MaHangMuc,
                LoaiGiaoDich = txType,
                SoTienDeNghi = amount,
                NoiDung = description,
                MaTaiLieuChungTu = receiptDoc?.MaTaiLieu,
                TrangThai = BudgetPolicy.ExpensePendingSupervisor,
                MaNguoiDeNghi = actor,
                NgayTao = now,
                NgayCapNhat = now
            };
            db.KhoanChiKinhPhis.Add(expense);
            await db.SaveChangesAsync(ct);

            AddAudit(actor, topicId, HanhDongNhatKy.Add, "KhoanChiKinhPhi", expense.MaKhoanChi,
                null, new { expense.LoaiGiaoDich, expense.SoTienDeNghi, expense.MaHangMuc, expense.MaTaiLieuChungTu },
                $"DeNghiKinhPhi ({txType})");

            await NotifyAsync(await SupervisorIdsAsync(topicId, ct), topicId,
                $"Đề nghị {FormatTxType(txType)} mới cần xác nhận",
                $"{topic.TenDeTai} · {amount:N0} đ · {description}", ct);

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var detail = await GetTopicBudgetDetailAsync(topicId, actor, VaiTroHeThong.SinhVien, ct);
            return detail.KhoanChis.First(k => k.MaKhoanChi == expense.MaKhoanChi);
        }
        catch
        {
            if (uploadedKey is not null)
            {
                try { await storage.DeleteAsync(uploadedKey, CancellationToken.None); }
                catch { /* bỏ qua lỗi dọn tệp tạm */ }
            }
            throw;
        }
    }

    /// <summary>GVHD xác nhận hoặc từ chối đề nghị chi/tạm ứng/hoàn ứng (UC-54).</summary>
    public async Task<BudgetExpenseDto> SupervisorDecideExpenseAsync(
        int expenseId, int actor, BudgetDecisionRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var expense = await db.KhoanChiKinhPhis.Include(k => k.DeTai)
            .SingleOrDefaultAsync(k => k.MaKhoanChi == expenseId, ct)
            ?? throw Problem(404, "Không tìm thấy khoản chi kinh phí.");

        Require(BudgetPolicy.CanMutateTransaction(expense.DeTai.TrangThai, expense.DeTai.DaHuy, expense.DeTai.DaLuuTru, expense.LoaiGiaoDich),
            "Đề tài đã khóa kinh phí.");
        Require(await IsSupervisorAsync(expense.MaDeTai, actor, ct), "Bạn không phải GVHD của đề tài này.", 403);
        Require(expense.TrangThai == BudgetPolicy.ExpensePendingSupervisor, "Khoản chi không ở trạng thái chờ GVHD xác nhận.");

        var before = new { expense.TrangThai, expense.LyDoTuChoi };
        var now = Now;

        if (request.ChapNhan)
        {
            expense.TrangThai = BudgetPolicy.ExpensePendingFaculty;
            expense.MaNguoiXacNhanGVHD = actor;
            expense.NgayXacNhanGVHD = now;
        }
        else
        {
            expense.TrangThai = BudgetPolicy.ExpenseRejected;
            expense.MaNguoiXacNhanGVHD = actor;
            expense.NgayXacNhanGVHD = now;
            expense.LyDoTuChoi = RequireText(request.LyDo, "Lý do từ chối khoản chi", 5, 2000);
        }
        expense.NgayCapNhat = now;

        AddAudit(actor, expense.MaDeTai,
            request.ChapNhan ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            "KhoanChiKinhPhi", expense.MaKhoanChi, before,
            new { expense.TrangThai, expense.LyDoTuChoi },
            request.ChapNhan ? "GVHDXacNhanKhoanChi" : $"GVHDTuChoiKhoanChi: {expense.LyDoTuChoi}");

        var recipients = request.ChapNhan ? await FacultyIdsAsync(ct) : await StudentIdsAsync(expense.MaDeTai, ct);
        await NotifyAsync(recipients, expense.MaDeTai,
            request.ChapNhan ? $"GVHD đã xác nhận khoản {FormatTxType(expense.LoaiGiaoDich)}" : $"GVHD từ chối khoản {FormatTxType(expense.LoaiGiaoDich)}",
            $"{expense.DeTai.TenDeTai} · {expense.SoTienDeNghi:N0} đ.", ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var detail = await GetTopicBudgetDetailAsync(expense.MaDeTai, actor, VaiTroHeThong.GiangVien, ct);
        return detail.KhoanChis.First(k => k.MaKhoanChi == expense.MaKhoanChi);
    }

    /// <summary>Khoa phê duyệt hoặc từ chối khoản chi/tạm ứng/hoàn ứng (UC-54).</summary>
    public async Task<BudgetExpenseDto> FacultyDecideExpenseAsync(
        int expenseId, int actor, BudgetDecisionRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var expense = await db.KhoanChiKinhPhis.Include(k => k.DeTai)
            .SingleOrDefaultAsync(k => k.MaKhoanChi == expenseId, ct)
            ?? throw Problem(404, "Không tìm thấy khoản chi kinh phí.");

        Require(BudgetPolicy.CanMutateTransaction(expense.DeTai.TrangThai, expense.DeTai.DaHuy, expense.DeTai.DaLuuTru, expense.LoaiGiaoDich),
            "Đề tài đã khóa kinh phí.");
        Require(expense.TrangThai == BudgetPolicy.ExpensePendingFaculty, "Khoản chi không ở trạng thái chờ Khoa duyệt.");

        var before = new { expense.TrangThai, expense.SoTienDuyet, expense.LyDoTuChoi };
        var now = Now;

        if (request.ChapNhan)
        {
            var approvedAmount = decimal.Round(request.SoTienDuyet ?? expense.SoTienDeNghi, 0, MidpointRounding.AwayFromZero);
            Require(approvedAmount > 0m && approvedAmount <= expense.SoTienDeNghi,
                "Số tiền duyệt phải lớn hơn 0 và không vượt quá số tiền đề nghị.", 422);

            expense.TrangThai = BudgetPolicy.ExpenseApproved;
            expense.SoTienDuyet = approvedAmount;
            expense.MaNguoiDuyetKhoa = actor;
            expense.NgayDuyetKhoa = now;
        }
        else
        {
            expense.TrangThai = BudgetPolicy.ExpenseRejected;
            expense.MaNguoiDuyetKhoa = actor;
            expense.NgayDuyetKhoa = now;
            expense.LyDoTuChoi = RequireText(request.LyDo, "Lý do từ chối khoản chi", 5, 2000);
        }
        expense.NgayCapNhat = now;

        AddAudit(actor, expense.MaDeTai,
            request.ChapNhan ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            "KhoanChiKinhPhi", expense.MaKhoanChi, before,
            new { expense.TrangThai, expense.SoTienDuyet, expense.LyDoTuChoi },
            request.ChapNhan ? "KhoaDuyetKhoanChi" : $"KhoaTuChoiKhoanChi: {expense.LyDoTuChoi}");

        await NotifyAsync(await StudentIdsAsync(expense.MaDeTai, ct), expense.MaDeTai,
            request.ChapNhan ? $"Khoa đã duyệt khoản {FormatTxType(expense.LoaiGiaoDich)}" : $"Khoa từ chối khoản {FormatTxType(expense.LoaiGiaoDich)}",
            request.ChapNhan
                ? $"{expense.DeTai.TenDeTai} · Số tiền duyệt: {expense.SoTienDuyet:N0} đ (chờ xác nhận giải ngân)."
                : $"{expense.DeTai.TenDeTai} · Lý do: {expense.LyDoTuChoi}",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var detail = await GetTopicBudgetDetailAsync(expense.MaDeTai, actor, VaiTroHeThong.Khoa, ct);
        return detail.KhoanChis.First(k => k.MaKhoanChi == expense.MaKhoanChi);
    }

    /// <summary>Khoa xác nhận đã giải ngân / thu hoàn ứng kèm mã tham chiếu chứng từ kế toán (UC-54).</summary>
    public async Task<BudgetExpenseDto> DisburseExpenseAsync(
        int expenseId, int actor, DisburseExpenseRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var expense = await db.KhoanChiKinhPhis.Include(k => k.DeTai)
            .SingleOrDefaultAsync(k => k.MaKhoanChi == expenseId, ct)
            ?? throw Problem(404, "Không tìm thấy khoản chi kinh phí.");

        Require(BudgetPolicy.CanMutateTransaction(expense.DeTai.TrangThai, expense.DeTai.DaHuy, expense.DeTai.DaLuuTru, expense.LoaiGiaoDich),
            "Đề tài đã khóa kinh phí.");
        Require(expense.TrangThai == BudgetPolicy.ExpenseApproved, "Chỉ xác nhận giải ngân cho khoản chi đã được Khoa duyệt.");

        var now = Now;
        var refCode = string.IsNullOrWhiteSpace(request.MaThamChieuGiaiNgan)
            ? $"{(expense.LoaiGiaoDich == BudgetPolicy.TxRefund ? "PT" : "UNC")}-{now.ToOffset(TimeSpan.FromHours(7)):yyyyMMdd}-{expense.MaKhoanChi:D4}"
            : RequireText(request.MaThamChieuGiaiNgan, "Mã chứng từ / ủy nhiệm chi", 3, 100);

        var before = new { expense.TrangThai, expense.MaThamChieuGiaiNgan, expense.NgayGiaiNgan };
        expense.TrangThai = BudgetPolicy.ExpenseDisbursed;
        expense.MaThamChieuGiaiNgan = refCode;
        expense.MaNguoiGiaiNgan = actor;
        expense.NgayGiaiNgan = now;
        expense.NgayCapNhat = now;

        AddAudit(actor, expense.MaDeTai, HanhDongNhatKy.Update, "KhoanChiKinhPhi", expense.MaKhoanChi,
            before, new { expense.TrangThai, expense.MaThamChieuGiaiNgan, expense.NgayGiaiNgan, ghiChu = request.GhiChu?.Trim() },
            $"XacNhanGiaiNgan ({refCode})");

        await NotifyAsync((await StudentIdsAsync(expense.MaDeTai, ct)).Concat(await SupervisorIdsAsync(expense.MaDeTai, ct)),
            expense.MaDeTai,
            $"Đã xác nhận giải ngân {FormatTxType(expense.LoaiGiaoDich)}",
            $"{expense.DeTai.TenDeTai} · Số tiền: {(expense.SoTienDuyet ?? expense.SoTienDeNghi):N0} đ · Mã CT: {refCode}.",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var detail = await GetTopicBudgetDetailAsync(expense.MaDeTai, actor, VaiTroHeThong.Khoa, ct);
        return detail.KhoanChis.First(k => k.MaKhoanChi == expense.MaKhoanChi);
    }

    /// <summary>Tải tệp chứng từ kinh phí theo quyền đọc đề tài.</summary>
    public async Task<TaiLieu> GetReceiptDocumentAsync(int docId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var doc = await db.TaiLieus.AsNoTracking()
            .SingleOrDefaultAsync(d => d.MaTaiLieu == docId && d.LoaiTaiLieu == BudgetPolicy.ReceiptDocType, ct)
            ?? throw Problem(404, "Không tìm thấy chứng từ kinh phí.");

        await EnsureCanReadAsync(doc.MaDeTai, actor, role, ct);
        return doc;
    }

    /// <summary>Xuất Bảng quyết toán kinh phí của một đề tài ra file PDF (UC-55).</summary>
    public async Task<(byte[] PdfBytes, string FileName)> ExportTopicSettlementPdfAsync(
        int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var detail = await GetTopicBudgetDetailAsync(topicId, actor, role, ct);

        var itemRows = new StringBuilder();
        if (detail.DuToanHienTai is { HangMucs.Count: > 0 } est)
        {
            var idx = 1;
            foreach (var h in est.HangMucs)
            {
                itemRows.Append("<tr>")
                    .Append($"<td class='c'>{idx++}</td>")
                    .Append($"<td>{Enc(FormatCategory(h.LoaiChiPhi))}</td>")
                    .Append($"<td>{Enc(h.TenKhoanMuc)}</td>")
                    .Append($"<td class='n'>{h.SoTienDuKien:N0} đ</td>")
                    .Append($"<td>{Enc(h.GhiChu ?? "—")}</td>")
                    .Append("</tr>");
            }
        }
        else
        {
            itemRows.Append("<tr><td colspan='5' class='c'>Chưa có hạng mục dự toán.</td></tr>");
        }

        var expenseRows = new StringBuilder();
        if (detail.KhoanChis.Count > 0)
        {
            var idx = 1;
            foreach (var k in detail.KhoanChis)
            {
                expenseRows.Append("<tr>")
                    .Append($"<td class='c'>{idx++}</td>")
                    .Append($"<td>{Enc(FormatTxType(k.LoaiGiaoDich))}</td>")
                    .Append($"<td>{Enc(k.NoiDung)}</td>")
                    .Append($"<td class='n'>{k.SoTienDeNghi:N0} đ</td>")
                    .Append($"<td class='n'>{(k.SoTienDuyet.HasValue ? $"{k.SoTienDuyet.Value:N0} đ" : "—")}</td>")
                    .Append($"<td class='c'>{Enc(FormatExpenseStatus(k.TrangThai))}</td>")
                    .Append($"<td class='c'>{Enc(k.MaThamChieuGiaiNgan ?? "—")}</td>")
                    .Append("</tr>");
            }
        }
        else
        {
            expenseRows.Append("<tr><td colspan='7' class='c'>Chưa phát sinh khoản tạm ứng, thanh toán hay hoàn ứng nào.</td></tr>");
        }

        var html = BuildPdfHtml(
            "BẢNG QUYẾT TOÁN KINH PHÍ ĐỀ TÀI NCKH SINH VIÊN",
            $"<p><b>Mã đề tài:</b> DT-{detail.MaDeTai:D3} · <b>Đợt:</b> {Enc(detail.TenDot)} · <b>Trạng thái:</b> {Enc(detail.TrangThaiDeTai)}</p>" +
            $"<p><b>Tên đề tài:</b> {Enc(detail.TenDeTai)}</p>" +
            $"<p class='sub'>Ngày xuất: {Now.ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy HH:mm}</p>" +
            "<table><thead><tr><th>Hạn mức được cấp</th><th>Đã chi thực tế</th><th>Đang chờ duyệt</th><th>Còn lại khả dụng</th><th>Tạm ứng chưa quyết toán</th></tr></thead>" +
            $"<tbody><tr><td class='n b'>{detail.SoCai.HanMucDuocCap:N0} đ</td><td class='n'>{detail.SoCai.TongDaChiThucTe:N0} đ</td><td class='n'>{detail.SoCai.TongDangChoDuyet:N0} đ</td><td class='n b'>{detail.SoCai.ConLaiKhaDung:N0} đ</td><td class='n'>{detail.SoCai.TamUngChuaQuyetToan:N0} đ</td></tr></tbody></table>" +
            $"<h3>1. Dự toán kinh phí {(detail.DuToanHienTai is null ? "" : $"(Phiên bản v{detail.DuToanHienTai.PhienBan} · {FormatEstimateStatus(detail.DuToanHienTai.TrangThai)})")}</h3>" +
            $"<table><thead><tr><th>STT</th><th>Nhóm chi phí</th><th>Khoản mục</th><th>Số tiền dự kiến</th><th>Ghi chú</th></tr></thead><tbody>{itemRows}</tbody></table>" +
            "<h3>2. Chi tiết tạm ứng, thanh toán &amp; hoàn ứng</h3>" +
            $"<table><thead><tr><th>STT</th><th>Loại</th><th>Nội dung</th><th>Đề nghị</th><th>Khoa duyệt</th><th>Trạng thái</th><th>Mã CT/UNC</th></tr></thead><tbody>{expenseRows}</tbody></table>" +
            "<table style='margin-top:24px;border:none'><tr><td style='border:none;text-align:center;width:33%'><b>Chủ nhiệm đề tài</b><br/><small>(Ký, ghi rõ họ tên)</small></td>" +
            "<td style='border:none;text-align:center;width:33%'><b>GV Hướng dẫn</b><br/><small>(Ký, ghi rõ họ tên)</small></td>" +
            "<td style='border:none;text-align:center;width:34%'><b>Đại diện Khoa / Kế toán</b><br/><small>(Ký, đóng dấu)</small></td></tr></table>");

        byte[] pdf;
        try { pdf = await converter.HtmlToPdfAsync(html, ct); }
        catch (DocumentConversionException)
        {
            throw Problem(503, "Không thể tạo file PDF bảng quyết toán. Vui lòng kiểm tra dịch vụ chuyển đổi Gotenberg và thử lại.");
        }

        AddAudit(actor, topicId, HanhDongNhatKy.Export, "DuToanKinhPhi", topicId, null,
            new { topicId, detail.SoCai.HanMucDuocCap, detail.SoCai.TongDaChiThucTe, detail.SoCai.TamUngChuaQuyetToan },
            "XuatBangQuyetToanKinhPhiPDF");
        await db.SaveChangesAsync(ct);

        return (pdf, $"quyet-toan-kinh-phi-DT-{topicId:D3}.pdf");
    }

    /// <summary>Xuất Báo cáo tổng hợp kinh phí toàn Đợt ra file PDF cho Khoa/Admin (UC-55).</summary>
    public async Task<(byte[] PdfBytes, string FileName)> ExportRoundBudgetPdfAsync(
        int roundId, int actor, CancellationToken ct)
    {
        var roundCfg = await GetRoundConfigAsync(roundId, ct);
        var items = await ListTopicsBudgetAsync(actor, VaiTroHeThong.Khoa, roundId, ct);

        var rows = new StringBuilder();
        var stt = 1;
        foreach (var item in items)
        {
            rows.Append("<tr>")
                .Append($"<td class='c'>{stt++}</td>")
                .Append($"<td class='c'>DT-{item.MaDeTai:D3}</td>")
                .Append($"<td>{Enc(item.TenDeTai)}<br/><small>GVHD: {Enc(item.TenGVHD ?? "—")}</small></td>")
                .Append($"<td class='n'>{(item.TongDuToan.HasValue ? $"{item.TongDuToan.Value:N0} đ" : "—")}</td>")
                .Append($"<td class='n'>{(item.HanMucDuocCap.HasValue ? $"{item.HanMucDuocCap.Value:N0} đ" : "—")}</td>")
                .Append($"<td class='n'>{item.TongDaChiThucTe:N0} đ</td>")
                .Append($"<td class='n'>{item.TongDangChoDuyet:N0} đ</td>")
                .Append($"<td class='n'>{item.ConLaiKhaDung:N0} đ</td>")
                .Append($"<td class='n'>{item.TamUngChuaQuyetToan:N0} đ</td>")
                .Append("</tr>");
        }

        var sumCap = items.Sum(x => x.HanMucDuocCap ?? 0m);
        var sumSpent = items.Sum(x => x.TongDaChiThucTe);
        var sumPending = items.Sum(x => x.TongDangChoDuyet);
        var sumRemain = items.Sum(x => x.ConLaiKhaDung);
        var sumAdvance = items.Sum(x => x.TamUngChuaQuyetToan);

        rows.Append("<tr style='background:#f1f5f9;font-weight:bold'>")
            .Append("<td colspan='4' class='c'>TỔNG CỘNG TOÀN ĐỢT</td>")
            .Append($"<td class='n'>{sumCap:N0} đ</td>")
            .Append($"<td class='n'>{sumSpent:N0} đ</td>")
            .Append($"<td class='n'>{sumPending:N0} đ</td>")
            .Append($"<td class='n'>{sumRemain:N0} đ</td>")
            .Append($"<td class='n'>{sumAdvance:N0} đ</td>")
            .Append("</tr>");

        var html = BuildPdfHtml(
            "BÁO CÁO TỔNG HỢP KINH PHÍ ĐỀ TÀI NCKH",
            $"<p class='sub'>Đợt: <b>{Enc(roundCfg.TenDot)}</b> · Trần/đề tài: {(roundCfg.HanMucToiDaMoiDeTai > 0 ? $"{roundCfg.HanMucToiDaMoiDeTai:N0} đ" : "Không giới hạn")} · Tạm ứng tối đa: {roundCfg.TyLeTamUngToiDa:0.##}%</p>" +
            $"<p class='sub'>Ngày xuất: {Now.ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy HH:mm} · Số đề tài: {items.Count}</p>" +
            "<table><thead><tr>" +
            "<th>STT</th><th>Mã ĐT</th><th>Tên đề tài &amp; GVHD</th><th>Dự toán</th><th>Hạn mức cấp</th><th>Đã chi thực tế</th><th>Đang chờ</th><th>Còn lại</th><th>Tạm ứng treo</th>" +
            $"</tr></thead><tbody>{rows}</tbody></table>");

        byte[] pdf;
        try { pdf = await converter.HtmlToPdfAsync(html, ct); }
        catch (DocumentConversionException)
        {
            throw Problem(503, "Không thể tạo file PDF báo cáo kinh phí. Vui lòng kiểm tra dịch vụ chuyển đổi Gotenberg và thử lại.");
        }

        AddAudit(actor, null, HanhDongNhatKy.Export, "DotDangKy", roundId, null,
            new { roundId, soDeTai = items.Count, sumCap, sumSpent, sumAdvance },
            "XuatBaoCaoKinhPhiDotPDF");
        await db.SaveChangesAsync(ct);

        return (pdf, $"bao-cao-kinh-phi-dot-{roundId}.pdf");
    }

    // =========================================================================
    // UC-55: Kiểm tra quyết toán kinh phí cho Nghiệm thu (gọi từ CompletionService)
    // =========================================================================

    /// <summary>Trả về các lý do chặn nghiệm thu đạt nếu đề tài chưa quyết toán xong kinh phí.</summary>
    public async Task<IReadOnlyList<string>> GetSettlementBlockingReasonsAsync(int topicId, int roundId, CancellationToken ct)
    {
        var cfg = await db.CauHinhKinhPhiDots.AsNoTracking().SingleOrDefaultAsync(c => c.MaDot == roundId, ct);
        var requireSettlement = cfg?.BatBuocQuyetToanTruocNghiemThu ?? true;

        var hasPendingEstimate = await db.DuToanKinhPhis.AsNoTracking()
            .AnyAsync(d => d.MaDeTai == topicId && (d.TrangThai == BudgetPolicy.EstimatePendingSupervisor || d.TrangThai == BudgetPolicy.EstimatePendingFaculty), ct);

        var expenses = await db.KhoanChiKinhPhis.AsNoTracking()
            .Where(k => k.MaDeTai == topicId)
            .Select(k => new ExpenseLedgerRow(k.LoaiGiaoDich, k.TrangThai, k.SoTienDeNghi, k.SoTienDuyet))
            .ToListAsync(ct);

        return BudgetPolicy.GetSettlementBlockingReasons(requireSettlement, hasPendingEstimate, expenses);
    }

    // =========================================================================
    // Helper nội bộ
    // =========================================================================

    /// <summary>Tải đề tài và kiểm tra quyền xem kinh phí của người dùng hiện tại.</summary>
    private async Task<DeTai> EnsureCanReadAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking().SingleOrDefaultAsync(t => t.MaDeTai == topicId, ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");

        if (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin)
            return topic;

        if (role == VaiTroHeThong.SinhVien)
        {
            var isMember = await db.NhomSinhViens.AnyAsync(g => !g.DaXoa && g.MaDeTai == topicId
                && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)), ct);
            Require(isMember, "Bạn không thuộc nhóm sinh viên của đề tài này.", 403);
            return topic;
        }

        if (role == VaiTroHeThong.GiangVien)
        {
            Require(await IsSupervisorAsync(topicId, actor, ct), "Chỉ GVHD của đề tài mới được xem kinh phí đề tài này.", 403);
            return topic;
        }

        throw Problem(403, "Không có quyền truy cập kinh phí đề tài.");
    }

    /// <summary>Tải đề tài và kiểm tra quyền CNĐT + trạng thái còn được sửa/chi kinh phí (hoặc hoàn ứng thu hồi).</summary>
    private async Task<DeTai> LoadMutableTopicForLeaderAsync(int topicId, int actor, string? txType, CancellationToken ct)
    {
        var topic = await db.DeTais.SingleOrDefaultAsync(t => t.MaDeTai == topicId, ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");

        var isLeader = await db.NhomSinhViens.AnyAsync(g => !g.DaXoa && g.MaDeTai == topicId && g.MaTruongNhom == actor, ct);
        Require(isLeader, "Chỉ Chủ nhiệm đề tài mới có quyền lập dự toán hoặc đề nghị chi kinh phí.", 403);
        Require(BudgetPolicy.CanMutateTransaction(topic.TrangThai, topic.DaHuy, topic.DaLuuTru, txType ?? string.Empty),
            "Đề tài chưa bắt đầu thực hiện hoặc đã khóa kinh phí để lưu trữ/nghiệm thu.");

        return topic;
    }

    /// <summary>Lưu tệp hoặc liên kết chứng từ kinh phí vào bảng TaiLieu.</summary>
    private async Task<(TaiLieu Doc, string? UploadedKey)> SaveReceiptDocumentAsync(
        DeTai topic, int actor, string? link, IFormFile? file, string note, CancellationToken ct)
    {
        KieuNguonTaiLieu source;
        string path;
        string? snapshot = null;
        string? uploadedKey = null;

        if (file is not null)
        {
            var fileName = Path.GetFileName(file.FileName);
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            Require(file.Length is > 0 and <= 25 * 1024 * 1024 && AllowedReceiptExtensions.Contains(ext),
                "Chứng từ phải là PDF, PNG, JPG, DOCX hoặc XLSX (tối đa 25 MB).", 422);

            await using var stream = file.OpenReadStream();
            var header = new byte[8];
            var read = await stream.ReadAtLeastAsync(header.AsMemory(), header.Length, false, ct);
            stream.Position = 0;
            Require(CompletionPolicy.MatchesFileSignature(ext, header.AsSpan(0, read)),
                "Nội dung tệp chứng từ không khớp định dạng khai báo.", 422);

            uploadedKey = $"budget/{topic.MaDeTai}/{Guid.NewGuid():N}{ext}";
            await storage.PutAsync(uploadedKey, stream, ext == ".pdf" ? "application/pdf" : "application/octet-stream", ct);
            source = KieuNguonTaiLieu.Tep;
            path = uploadedKey;
            snapshot = JsonSerializer.Serialize(new { fileName, size = file.Length }, Json);
        }
        else
        {
            var url = link!.Trim();
            Require(CompletionPolicy.IsSafeLink(url), "Liên kết chứng từ HTTP/HTTPS không hợp lệ.", 422);
            source = KieuNguonTaiLieu.LienKet;
            path = url;
            snapshot = JsonSerializer.Serialize(new { url }, Json);
        }

        var nextVersion = (await db.TaiLieus.Where(d => d.MaDeTai == topic.MaDeTai && d.LoaiTaiLieu == BudgetPolicy.ReceiptDocType)
            .MaxAsync(d => (int?)d.PhienBan, ct) ?? 0) + 1;

        var doc = new TaiLieu
        {
            MaDeTai = topic.MaDeTai,
            MaNguoiNop = actor,
            LoaiTaiLieu = BudgetPolicy.ReceiptDocType,
            KieuNguon = source,
            DuongDan = path,
            PhienBan = nextVersion,
            TrangThai = "DaNop",
            Snapshot = snapshot,
            GhiChu = note.Length > 200 ? note[..200] : note,
            NgayNop = Now
        };
        db.TaiLieus.Add(doc);
        await db.SaveChangesAsync(ct);
        return (doc, uploadedKey);
    }

    private Task<bool> IsSupervisorAsync(int topicId, int lecturerId, CancellationToken ct) =>
        db.VaiTroGiangViens.AnyAsync(v => v.MaDeTai == topicId && v.MaGiangVien == lecturerId
            && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null, ct);

    private Task<int[]> SupervisorIdsAsync(int topicId, CancellationToken ct) =>
        db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).Distinct().ToArrayAsync(ct);

    private Task<int[]> StudentIdsAsync(int topicId, CancellationToken ct) =>
        db.NhomSinhViens.AsNoTracking().Where(g => !g.DaXoa && g.MaDeTai == topicId)
            .SelectMany(g => g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(m => m.MaSinhVien)
                .Concat(new[] { g.MaTruongNhom }))
            .Distinct().ToArrayAsync(ct);

    private Task<int[]> FacultyIdsAsync(CancellationToken ct) =>
        db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaKhoa && !u.DaXoa)
            .Select(u => u.MaNguoiDung).ToArrayAsync(ct);

    private static string FormatTxType(string txType) => txType switch
    {
        BudgetPolicy.TxAdvance => "Tạm ứng",
        BudgetPolicy.TxPayment => "Thanh toán",
        BudgetPolicy.TxRefund => "Hoàn ứng",
        _ => txType
    };

    private static string FormatCategory(string cat) => cat switch
    {
        "VatTuThietBi" => "Vật tư / Thiết bị",
        "DuLieuCloud" => "Dữ liệu / Cloud / API",
        "InAnKhaoSat" => "In ấn / Khảo sát",
        "CongBoKhoaHoc" => "Công bố khoa học",
        "Khac" => "Khác",
        _ => cat
    };

    private static string FormatEstimateStatus(string st) => st switch
    {
        BudgetPolicy.EstimateDraft => "Bản nháp",
        BudgetPolicy.EstimatePendingSupervisor => "Chờ GVHD",
        BudgetPolicy.EstimatePendingFaculty => "Chờ Khoa",
        BudgetPolicy.EstimateApproved => "Đã duyệt",
        BudgetPolicy.EstimateRejected => "Từ chối",
        BudgetPolicy.EstimateReplaced => "Đã thay thế",
        _ => st
    };

    private static string FormatExpenseStatus(string st) => st switch
    {
        BudgetPolicy.ExpensePendingSupervisor => "Chờ GVHD",
        BudgetPolicy.ExpensePendingFaculty => "Chờ Khoa",
        BudgetPolicy.ExpenseApproved => "Đã duyệt",
        BudgetPolicy.ExpenseDisbursed => "Đã giải ngân",
        BudgetPolicy.ExpenseRejected => "Từ chối",
        _ => st
    };

    private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string BuildPdfHtml(string title, string body) =>
        "<!doctype html><html lang='vi'><head><meta charset='utf-8'>" +
        "<style>" +
        "body{font-family:Arial,Helvetica,sans-serif;font-size:12px;color:#0f172a;margin:20px;}" +
        "h1{font-size:16px;text-align:center;margin:4px 0 8px;}" +
        "h2{font-size:13px;text-align:center;margin:0;color:#334155;font-weight:normal;}" +
        "h3{font-size:13px;margin:14px 0 6px;}" +
        ".sub{font-size:11px;color:#475569;margin:4px 0;}" +
        "table{width:100%;border-collapse:collapse;margin-top:8px;}" +
        "th,td{border:1px solid #cbd5e1;padding:6px 8px;vertical-align:top;}" +
        "th{background:#f1f5f9;font-size:11px;text-transform:uppercase;}" +
        ".c{text-align:center;} .n{text-align:right;} .b{font-weight:bold;}" +
        "</style></head><body>" +
        "<h2>TRƯỜNG ĐẠI HỌC CÔNG NGHỆ THÔNG TIN</h2>" +
        $"<h1>{Enc(title)}</h1>{body}</body></html>";
}
