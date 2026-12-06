using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseResults;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Completion;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DefenseResults;

/// <summary>
/// Dịch vụ xử lý Phúc khảo / Khiếu nại điểm (UC-40: SV13, K13, GV13).
/// Giữ nguyên lịch sử điểm cũ, tự động tổng hợp và xếp loại lại khi Khoa điều chỉnh điểm.
/// </summary>
public sealed class AppealService(
    AppDbContext db,
    IFileStorage storage,
    TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string[] AllowedExtensions =
        [".pdf", ".docx", ".xlsx", ".zip", ".rar", ".txt", ".png", ".jpg", ".jpeg"];

    private DateTimeOffset Now => clock.GetUtcNow();

    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private static void Require(bool condition, string message, int status = 409)
    {
        if (!condition) throw Problem(status, message);
    }

    private static string RequireText(string? value, string label, int min = 1, int max = 4000)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        Require(trimmed.Length >= min && trimmed.Length <= max,
            min > 1
                ? $"{label} phải từ {min}–{max} ký tự."
                : $"{label} không được để trống và tối đa {max} ký tự.",
            422);
        return trimmed;
    }

    // =========================================================================
    // Danh sách & Chi tiết Phúc khảo theo vai trò (SV13 / K13 / GV13)
    // =========================================================================

    public async Task<List<AppealItemDto>> ListAsync(int actor, VaiTroHeThong role, int? roundId, string? status, CancellationToken ct)
    {
        var query = db.PhucKhaos.AsNoTracking().AsQueryable();

        if (role == VaiTroHeThong.SinhVien)
        {
            query = query.Where(p => p.MaNguoiGui == actor || db.NhomSinhViens.Any(g => !g.DaXoa && g.MaDeTai == p.MaDeTai
                && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao))));
        }
        else if (role == VaiTroHeThong.GiangVien)
        {
            query = query.Where(p => p.MaNguoiDuocChuyen == actor);
        }

        if (roundId.HasValue && roundId.Value > 0)
            query = query.Where(p => p.DeTai.MaDot == roundId.Value);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = status.Trim();
            query = query.Where(p => p.TrangThai == s);
        }

        return await query
            .OrderByDescending(p => p.NgayGui)
            .Take(200)
            .Select(p => new AppealItemDto(
                p.MaPhucKhao,
                p.MaDeTai,
                p.DeTai.TenDeTai,
                p.DeTai.MaDot,
                p.DeTai.DotDangKy.TenDot,
                p.MaDiem,
                p.DiemDanhGia != null ? p.DiemDanhGia.LoaiDiem : "TongHopDiem",
                p.MaTongHop,
                p.MaNguoiGui,
                p.NguoiGui.HoTen,
                p.NguoiGui.MaSo,
                p.LyDo,
                p.MinhChung,
                p.MinhChung != null && p.MinhChung.StartsWith("appeals/"),
                p.TrangThai,
                p.MaNguoiDuocChuyen,
                p.NguoiDuocChuyen != null ? p.NguoiDuocChuyen.HoTen : null,
                p.PhanHoi,
                p.KetQua,
                p.MaNguoiXuLy,
                p.NguoiXuLy != null ? p.NguoiXuLy.HoTen : null,
                p.NgayGui,
                p.NgayXuLy,
                p.DiemCu,
                p.DiemMoi))
            .ToListAsync(ct);
    }

    public async Task<AppealDetailDto> DetailAsync(int appealId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var item = await db.PhucKhaos.AsNoTracking()
            .Where(p => p.MaPhucKhao == appealId)
            .Select(p => new AppealItemDto(
                p.MaPhucKhao,
                p.MaDeTai,
                p.DeTai.TenDeTai,
                p.DeTai.MaDot,
                p.DeTai.DotDangKy.TenDot,
                p.MaDiem,
                p.DiemDanhGia != null ? p.DiemDanhGia.LoaiDiem : "TongHopDiem",
                p.MaTongHop,
                p.MaNguoiGui,
                p.NguoiGui.HoTen,
                p.NguoiGui.MaSo,
                p.LyDo,
                p.MinhChung,
                p.MinhChung != null && p.MinhChung.StartsWith("appeals/"),
                p.TrangThai,
                p.MaNguoiDuocChuyen,
                p.NguoiDuocChuyen != null ? p.NguoiDuocChuyen.HoTen : null,
                p.PhanHoi,
                p.KetQua,
                p.MaNguoiXuLy,
                p.NguoiXuLy != null ? p.NguoiXuLy.HoTen : null,
                p.NgayGui,
                p.NgayXuLy,
                p.DiemCu,
                p.DiemMoi))
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy yêu cầu phúc khảo.");

        await EnsureCanAccessAppealAsync(item, actor, role, ct);

        var reviewers = await LoadAppealReviewerOptionsAsync(item.MaDeTai, ct);

        var audit = await db.NhatKyHeThongs.AsNoTracking()
            .Where(n => (n.LoaiThucThe == "PhucKhao" && n.MaThucThe == appealId)
                || (n.MaDeTai == item.MaDeTai && n.LyDo != null && n.LyDo.Contains("PhucKhao")))
            .OrderByDescending(n => n.ThoiGian)
            .Take(50)
            .Select(n => new AppealAuditItemDto(
                n.MaNhatKy,
                n.HanhDong,
                n.NguoiDung != null ? n.NguoiDung.HoTen : "Hệ thống",
                n.GiaTriCu,
                n.GiaTriMoi,
                n.LyDo,
                n.ThoiGian))
            .ToListAsync(ct);

        var summary = await db.TongHopDiems.AsNoTracking()
            .Where(s => item.MaTongHop.HasValue ? s.MaTongHop == item.MaTongHop.Value : s.MaDeTai == item.MaDeTai)
            .OrderByDescending(s => s.LanBaoVe)
            .FirstOrDefaultAsync(ct);

        DefenseAttemptHistoryDto? summaryDto = null;
        if (summary is not null)
        {
            var sch = await db.LichBaoVes.AsNoTracking()
                .Where(l => l.MaDeTai == summary.MaDeTai && l.LanBaoVe == summary.LanBaoVe)
                .Select(l => new
                {
                    l.MaLich,
                    TenHoiDong = l.HoiDong.TenHoiDong,
                    l.PhongBaoVe,
                    l.ThoiGianBatDau,
                    l.NgayChotDiem,
                    l.NoiDungCanChinhSua,
                    l.HanChinhSua,
                    l.NgayXacNhanChinhSua
                })
                .FirstOrDefaultAsync(ct);

            summaryDto = new DefenseAttemptHistoryDto(
                summary.LanBaoVe, sch?.MaLich, sch?.TenHoiDong, sch?.PhongBaoVe, sch?.ThoiGianBatDau,
                sch?.NgayChotDiem, summary.KetLuanHD, sch?.NoiDungCanChinhSua, sch?.HanChinhSua,
                sch?.NgayXacNhanChinhSua, summary.MaTongHop, summary.DiemGVHD, summary.DiemGVPB,
                summary.DiemHoiDong, summary.DiemTong, summary.XepLoai, summary.KetQuaCuoi,
                summary.TrangThai, summary.NgayCongBo);
        }

        return new AppealDetailDto(item, reviewers, audit, summaryDto);
    }

    // =========================================================================
    // SV13: Sinh viên gửi yêu cầu phúc khảo kèm lý do và minh chứng
    // =========================================================================

    public async Task<AppealItemDto> SubmitAsync(
        int actor, CreateAppealRequest request, IFormFile? evidenceFile, CancellationToken ct)
    {
        var reason = RequireText(request.LyDo, "Lý do phúc khảo", 10, 4000);
        Require(request.MaDiem.HasValue || request.MaTongHop.HasValue,
            "Vui lòng chọn điểm thành phần hoặc bảng điểm tổng hợp cần phúc khảo.", 422);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var topic = await db.DeTais.AsNoTracking()
            .SingleOrDefaultAsync(d => d.MaDeTai == request.MaDeTai && !d.DaHuy, ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");

        var isMember = await db.NhomSinhViens.AnyAsync(g => !g.DaXoa && g.MaDeTai == topic.MaDeTai
            && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)), ct);
        Require(isMember, "Bạn không thuộc nhóm sinh viên của đề tài này.", 403);

        var appealDeadline = await db.MocThoiGians.AsNoTracking()
            .Where(m => m.MaDot == topic.MaDot && m.LoaiMoc == "PhucKhao")
            .Select(m => (DateTimeOffset?)m.HanChot)
            .SingleOrDefaultAsync(ct);

        var latestSummary = await db.TongHopDiems.AsNoTracking()
            .Where(s => s.MaDeTai == topic.MaDeTai)
            .OrderByDescending(s => s.LanBaoVe)
            .FirstOrDefaultAsync(ct) ?? throw Problem(409, "Đề tài chưa có bảng điểm tổng hợp.");

        var hasActiveAppeal = await db.PhucKhaos.AnyAsync(p => p.MaDeTai == topic.MaDeTai && p.NgayXuLy == null, ct);

        Require(
            DefenseScoringPolicy.CanSubmitAppeal(topic.TrangThai, latestSummary.TrangThai, latestSummary.NgayCongBo, appealDeadline, Now, hasActiveAppeal),
            !DefenseScoringPolicy.IsTopicEligibleForAppeal(topic.TrangThai)
                ? "Đề tài không ở trạng thái đã công bố kết quả (hoặc đã mở lượt bảo vệ lại / đã kết thúc); không thể gửi phúc khảo."
                : hasActiveAppeal
                    ? "Đề tài đang có yêu cầu phúc khảo chưa xử lý xong."
                    : !DefenseScoringPolicy.IsPublishedForStudent(latestSummary.TrangThai, latestSummary.NgayCongBo)
                        ? "Chỉ được gửi phúc khảo sau khi Khoa công bố kết quả."
                        : "Đã quá thời hạn gửi phúc khảo của đợt nghiên cứu.");

        decimal oldScore;
        int? targetScoreId = null;
        int? targetSummaryId = latestSummary.MaTongHop;

        if (request.MaDiem.HasValue)
        {
            var score = await db.DiemDanhGias.AsNoTracking()
                .SingleOrDefaultAsync(d => d.MaDiem == request.MaDiem.Value && d.MaDeTai == topic.MaDeTai && d.ThoiGianChot != null, ct)
                ?? throw Problem(404, "Không tìm thấy bản ghi điểm thành phần hợp lệ của đề tài.");
            if (score.LoaiDiem == DefenseScoringPolicy.ScoreCouncil)
            {
                var latestScheduleId = await db.LichBaoVes.AsNoTracking()
                    .Where(l => l.MaDeTai == topic.MaDeTai && l.LanBaoVe == latestSummary.LanBaoVe)
                    .Select(l => (int?)l.MaLich)
                    .FirstOrDefaultAsync(ct);
                Require(latestScheduleId.HasValue && score.MaLich == latestScheduleId.Value,
                    "Chỉ được phúc khảo điểm Hội đồng của lần bảo vệ mới nhất đã công bố.", 422);
            }
            targetScoreId = score.MaDiem;
            oldScore = score.DiemSo;
        }
        else
        {
            var summary = await db.TongHopDiems.AsNoTracking()
                .SingleOrDefaultAsync(s => s.MaTongHop == request.MaTongHop!.Value && s.MaDeTai == topic.MaDeTai, ct)
                ?? throw Problem(404, "Không tìm thấy bảng điểm tổng hợp của đề tài.");
            Require(summary.MaTongHop == latestSummary.MaTongHop,
                "Chỉ được phúc khảo bảng điểm của lần bảo vệ mới nhất.", 422);
            Require(summary.DiemTong.HasValue && DefenseScoringPolicy.IsPublishedForStudent(summary.TrangThai, summary.NgayCongBo),
                "Bảng điểm tổng hợp chưa được công bố.");
            targetSummaryId = summary.MaTongHop;
            oldScore = summary.DiemTong!.Value;
        }

        string? evidenceValue = null;
        string? uploadedEvidenceKey = null;
        try
        {
            if (evidenceFile is not null)
            {
                var fileName = Path.GetFileName(evidenceFile.FileName);
                var ext = Path.GetExtension(fileName).ToLowerInvariant();
                Require(evidenceFile.Length is > 0 and <= 25 * 1024 * 1024 && AllowedExtensions.Contains(ext),
                    "Tệp minh chứng không hợp lệ (tối đa 25 MB; PDF, DOCX, XLSX, ZIP, RAR, TXT, PNG, JPG).", 422);

                await using var stream = evidenceFile.OpenReadStream();
                var header = new byte[8];
                var read = await stream.ReadAtLeastAsync(header.AsMemory(), header.Length, false, ct);
                stream.Position = 0;
                Require(CompletionPolicy.MatchesFileSignature(ext, header.AsSpan(0, read)),
                    "Nội dung tệp minh chứng không khớp định dạng khai báo.", 422);

                evidenceValue = $"appeals/{topic.MaDeTai}/{Guid.NewGuid():N}{ext}";
                await storage.PutAsync(evidenceValue, stream, ext == ".pdf" ? "application/pdf" : "application/octet-stream", ct);
                uploadedEvidenceKey = evidenceValue;
            }
            else if (!string.IsNullOrWhiteSpace(request.MinhChungLink))
            {
                var link = request.MinhChungLink.Trim();
                Require(CompletionPolicy.IsSafeLink(link), "Liên kết minh chứng HTTP/HTTPS không hợp lệ.", 422);
                evidenceValue = link;
            }
            else
            {
                throw Problem(422, "Vui lòng đính kèm tệp minh chứng hoặc liên kết minh chứng.");
            }

            var now = Now;
            var appeal = new PhucKhao
            {
                MaDeTai = topic.MaDeTai,
                MaDiem = targetScoreId,
                MaTongHop = targetSummaryId,
                MaNguoiGui = actor,
                LyDo = reason,
                MinhChung = evidenceValue,
                TrangThai = DefenseScoringPolicy.AppealPending,
                NgayGui = now,
                DiemCu = oldScore
            };

            db.PhucKhaos.Add(appeal);
            await db.SaveChangesAsync(ct);

            AddAudit(actor, topic.MaDeTai, HanhDongNhatKy.Add, "PhucKhao", appeal.MaPhucKhao,
                null,
                new { appeal.MaPhucKhao, appeal.MaDiem, appeal.MaTongHop, appeal.DiemCu, appeal.MinhChung },
                $"GuiPhucKhao: {reason}");

            var facultyIds = await db.NguoiDungs.AsNoTracking()
                .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaXoa && !u.DaKhoa)
                .Select(u => u.MaNguoiDung)
                .ToArrayAsync(ct);

            await NotifyAsync(facultyIds, topic.MaDeTai,
                "Có yêu cầu phúc khảo điểm mới",
                $"{topic.TenDeTai} · Điểm hiện tại: {oldScore:0.00}. Vui lòng tiếp nhận tại màn hình K13.",
                ct);

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return (await DetailAsync(appeal.MaPhucKhao, actor, VaiTroHeThong.SinhVien, ct)).PhucKhao;
        }
        catch
        {
            if (uploadedEvidenceKey is not null)
            {
                try { await storage.DeleteAsync(uploadedEvidenceKey, CancellationToken.None); }
                catch { /* best-effort cleanup */ }
            }
            throw;
        }
    }

    // =========================================================================
    // K13: Khoa tiếp nhận & chuyển GV/Hội đồng liên quan xem xét
    // =========================================================================

    public async Task<AppealItemDto> AssignAsync(int appealId, int actor, AssignAppealRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var appeal = await db.PhucKhaos
            .Include(p => p.DeTai)
            .SingleOrDefaultAsync(p => p.MaPhucKhao == appealId, ct)
            ?? throw Problem(404, "Không tìm thấy yêu cầu phúc khảo.");

        Require(appeal.NgayXuLy is null && appeal.TrangThai != DefenseScoringPolicy.AppealResolved,
            "Yêu cầu phúc khảo đã được xử lý xong.");

        Require(request.GhiChu is null || request.GhiChu.Length <= 2000, "Ghi chú chuyển tối đa 2000 ký tự.", 422);

        var lecturer = await db.NguoiDungs.AsNoTracking()
            .SingleOrDefaultAsync(u => u.MaNguoiDung == request.MaNguoiDuocChuyen
                && u.VaiTroHeThong == VaiTroHeThong.GiangVien && !u.DaXoa && !u.DaKhoa, ct)
            ?? throw Problem(422, "Người được chuyển không phải giảng viên đang hoạt động.");

        var isRelated = await db.VaiTroGiangViens.AnyAsync(v => v.MaDeTai == appeal.MaDeTai && v.MaGiangVien == lecturer.MaNguoiDung, ct)
            || await db.LichBaoVes.AnyAsync(l => l.MaDeTai == appeal.MaDeTai && l.TrangThai != DefenseScoringPolicy.ScheduleCancelled
                && l.HoiDong.ThanhVienHoiDongs.Any(m => m.MaGiangVien == lecturer.MaNguoiDung), ct);
        Require(isRelated, "Chỉ được chuyển phúc khảo cho GVHD, GVPB hoặc thành viên Hội đồng liên quan đến đề tài này.", 422);

        var before = new { appeal.TrangThai, appeal.MaNguoiDuocChuyen };
        appeal.MaNguoiDuocChuyen = lecturer.MaNguoiDung;
        appeal.TrangThai = DefenseScoringPolicy.AppealAssigned;
        // Giữ NgayXuLy = null để CompletionWorker biết phúc khảo vẫn đang chờ xử lý.

        AddAudit(actor, appeal.MaDeTai, HanhDongNhatKy.Update, "PhucKhao", appeal.MaPhucKhao,
            before,
            new { appeal.TrangThai, appeal.MaNguoiDuocChuyen, tenGiangVien = lecturer.HoTen, ghiChu = request.GhiChu?.Trim() },
            string.IsNullOrWhiteSpace(request.GhiChu) ? "ChuyenPhucKhaoGiangVien" : $"ChuyenPhucKhaoGiangVien: {request.GhiChu.Trim()}");

        await NotifyAsync(new[] { lecturer.MaNguoiDung }, appeal.MaDeTai,
            "Khoa chuyển yêu cầu phúc khảo cần phản hồi",
            $"{appeal.DeTai.TenDeTai} · Điểm phúc khảo: {appeal.DiemCu:0.00}. Vui lòng phản hồi tại màn hình GV13.",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return (await DetailAsync(appealId, actor, VaiTroHeThong.Khoa, ct)).PhucKhao;
    }

    // =========================================================================
    // GV13: Giảng viên / Chủ tịch HĐ được chuyển gửi phản hồi cho Khoa
    // =========================================================================

    public async Task<AppealItemDto> RespondAsync(int appealId, int actor, RespondAppealRequest request, CancellationToken ct)
    {
        var responseText = RequireText(request.PhanHoi, "Nội dung phản hồi phúc khảo", 5, 4000);
        if (request.DiemDeXuat.HasValue)
            Require(DefenseScoringPolicy.IsScoreInRange(request.DiemDeXuat.Value),
                "Điểm đề xuất phải trong khoảng 0–10 (tối đa 2 chữ số thập phân).", 422);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var appeal = await db.PhucKhaos
            .Include(p => p.DeTai)
            .SingleOrDefaultAsync(p => p.MaPhucKhao == appealId, ct)
            ?? throw Problem(404, "Không tìm thấy yêu cầu phúc khảo.");

        Require(appeal.MaNguoiDuocChuyen == actor, "Bạn không phải giảng viên được Khoa phân công phản hồi yêu cầu này.", 403);
        Require(appeal.NgayXuLy is null && appeal.TrangThai != DefenseScoringPolicy.AppealResolved,
            "Yêu cầu phúc khảo đã được Khoa chốt kết quả.");

        var before = new { appeal.TrangThai, appeal.PhanHoi };
        var fullResponse = request.DiemDeXuat.HasValue
            ? $"{responseText}\n[Điểm đề xuất sau rà soát: {request.DiemDeXuat.Value:0.00}]"
            : responseText;

        appeal.PhanHoi = fullResponse;
        appeal.TrangThai = DefenseScoringPolicy.AppealResponded;
        // Giữ NgayXuLy = null đến khi Khoa phê duyệt kết quả cuối!

        AddAudit(actor, appeal.MaDeTai, HanhDongNhatKy.Update, "PhucKhao", appeal.MaPhucKhao,
            before,
            new { appeal.TrangThai, appeal.PhanHoi, request.DiemDeXuat },
            "GiangVienPhanHoiPhucKhao");

        var facultyIds = await db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaXoa && !u.DaKhoa)
            .Select(u => u.MaNguoiDung)
            .ToArrayAsync(ct);

        await NotifyAsync(facultyIds, appeal.MaDeTai,
            "Giảng viên đã phản hồi phúc khảo",
            $"{appeal.DeTai.TenDeTai} · Vui lòng xem phản hồi và chốt kết quả phúc khảo tại K13.",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return (await DetailAsync(appealId, actor, VaiTroHeThong.GiangVien, ct)).PhucKhao;
    }

    // =========================================================================
    // K13: Khoa phê duyệt kết quả phúc khảo (Giữ nguyên / Điều chỉnh & tính lại điểm)
    // =========================================================================

    public async Task<AppealDetailDto> DecideAsync(int appealId, int actor, DecideAppealRequest request, CancellationToken ct)
    {
        var decision = request.KetQua?.Trim() ?? string.Empty;
        Require(decision is DefenseScoringPolicy.AppealKeep or DefenseScoringPolicy.AppealAdjust,
            "Kết quả phúc khảo phải là GiuNguyen hoặc DieuChinh.", 422);
        var reason = RequireText(request.LyDo, "Lý do / kết luận xử lý phúc khảo", 5, 4000);

        if (decision == DefenseScoringPolicy.AppealAdjust)
        {
            Require(request.DiemMoi.HasValue && DefenseScoringPolicy.IsScoreInRange(request.DiemMoi.Value),
                "Khi điều chỉnh điểm, bắt buộc nhập điểm mới hợp lệ từ 0–10 (tối đa 2 chữ số thập phân).", 422);
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var appeal = await db.PhucKhaos
            .Include(p => p.DeTai)
            .SingleOrDefaultAsync(p => p.MaPhucKhao == appealId, ct)
            ?? throw Problem(404, "Không tìm thấy yêu cầu phúc khảo.");

        Require(appeal.NgayXuLy is null && appeal.TrangThai != DefenseScoringPolicy.AppealResolved,
            "Yêu cầu phúc khảo đã được xử lý trước đó.");

        var summary = await db.TongHopDiems
            .Where(s => appeal.MaTongHop.HasValue ? s.MaTongHop == appeal.MaTongHop.Value : s.MaDeTai == appeal.MaDeTai)
            .OrderByDescending(s => s.LanBaoVe)
            .FirstOrDefaultAsync(ct) ?? throw Problem(409, "Không tìm thấy bảng tổng hợp điểm của đề tài.");

        var config = await db.CauHinhDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == appeal.DeTai.MaDot, ct)
            ?? throw Problem(409, "Đợt chưa có cấu hình trọng số và thang xếp loại.");

        var schedule = await db.LichBaoVes.AsNoTracking()
            .FirstOrDefaultAsync(l => l.MaDeTai == summary.MaDeTai && l.LanBaoVe == summary.LanBaoVe, ct);

        var beforeSnapshot = new
        {
            appeal.TrangThai,
            appeal.DiemCu,
            summary.DiemGVHD,
            summary.DiemGVPB,
            summary.DiemHoiDong,
            summary.DiemTong,
            summary.XepLoai,
            summary.KetQuaCuoi,
            trangThaiTongHop = summary.TrangThai
        };

        var now = Now;
        appeal.KetQua = decision;
        appeal.DiemMoi = decision == DefenseScoringPolicy.AppealAdjust ? request.DiemMoi!.Value : null;
        appeal.MaNguoiXuLy = actor;
        appeal.NgayXuLy = now;
        appeal.TrangThai = DefenseScoringPolicy.AppealResolved;
        appeal.PhanHoi = string.IsNullOrWhiteSpace(appeal.PhanHoi)
            ? $"[Kết luận Khoa]: {reason}"
            : $"{appeal.PhanHoi}\n[Kết luận Khoa]: {reason}";

        if (decision == DefenseScoringPolicy.AppealAdjust)
        {
            var newScore = request.DiemMoi!.Value;

            if (appeal.MaDiem.HasValue)
            {
                var targetScore = await db.DiemDanhGias.SingleOrDefaultAsync(d => d.MaDiem == appeal.MaDiem.Value, ct)
                    ?? throw Problem(404, "Không tìm thấy bản ghi điểm nguồn cần điều chỉnh.");

                targetScore.DiemSo = newScore;
                if (targetScore.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor)
                {
                    summary.DiemGVHD = newScore;
                }
                else if (targetScore.LoaiDiem == DefenseScoringPolicy.ScoreReviewer)
                {
                    summary.DiemGVPB = newScore;
                }
                else if (targetScore.LoaiDiem == DefenseScoringPolicy.ScoreCouncil && targetScore.MaLich.HasValue)
                {
                    await db.SaveChangesAsync(ct);
                    var councilScores = await db.DiemDanhGias.AsNoTracking()
                        .Where(d => d.MaLich == targetScore.MaLich && d.LoaiDiem == DefenseScoringPolicy.ScoreCouncil && d.ThoiGianChot != null)
                        .Select(d => d.DiemSo)
                        .ToListAsync(ct);
                    if (councilScores.Count > 0)
                        summary.DiemHoiDong = DefenseScoringPolicy.ComputeCouncilAverage(councilScores);
                }

                var recalc = DefenseScoringPolicy.ComputeFinalScore(
                    summary.DiemGVHD, summary.DiemGVPB, summary.DiemHoiDong,
                    config.TrongSoGVHD, config.TrongSoGVPB, config.TrongSoHoiDong,
                    config.DiemDat, schedule?.KetLuan, config.ThangXepLoai);

                Require(recalc.IsComplete, "Thiếu nguồn điểm để tổng hợp lại sau phúc khảo.");
                summary.DiemTong = recalc.DiemTong;
                summary.XepLoai = recalc.XepLoai;
                summary.KetQuaCuoi = recalc.KetQuaCuoi;
            }
            else
            {
                // Phúc khảo trực tiếp điểm tổng hợp
                var isFail = newScore < config.DiemDat || schedule?.KetLuan == KetLuanBaoVe.KhongDat;
                summary.DiemTong = newScore;
                summary.KetQuaCuoi = isFail ? DefenseScoringPolicy.FinalFail : DefenseScoringPolicy.FinalPass;
                summary.XepLoai = DefenseScoringPolicy.ResolveGrade(newScore, summary.KetQuaCuoi, config.ThangXepLoai);
            }

            summary.TrangThai = DefenseScoringPolicy.SummaryAdjusted;
            summary.NgayTinh = now;
            if (summary.NgayCongBo is null)
            {
                summary.NgayCongBo = now;
                summary.MaNguoiCongBo = actor;
            }

            appeal.DeTai.DiemTong = summary.DiemTong;
            appeal.DeTai.XepLoai = summary.XepLoai;
            appeal.DeTai.NgayCapNhat = now;
        }

        var afterSnapshot = new
        {
            appeal.TrangThai,
            appeal.KetQua,
            appeal.DiemCu,
            appeal.DiemMoi,
            summary.DiemGVHD,
            summary.DiemGVPB,
            summary.DiemHoiDong,
            summary.DiemTong,
            summary.XepLoai,
            summary.KetQuaCuoi,
            trangThaiTongHop = summary.TrangThai
        };

        AddAudit(actor, appeal.MaDeTai, HanhDongNhatKy.Approve, "PhucKhao", appeal.MaPhucKhao,
            beforeSnapshot, afterSnapshot, $"QuyetDinhPhucKhao ({decision}): {reason}");

        var students = await db.ThanhVienNhoms.AsNoTracking()
            .Where(m => m.NhomSinhVien.MaDeTai == appeal.MaDeTai && !m.NhomSinhVien.DaXoa && m.TrangThai == TrangThaiThanhVienNhom.DaVao)
            .Select(m => m.MaSinhVien).Distinct().ToListAsync(ct);
        if (appeal.MaNguoiDuocChuyen.HasValue) students.Add(appeal.MaNguoiDuocChuyen.Value);

        var msg = decision == DefenseScoringPolicy.AppealAdjust
            ? $"{appeal.DeTai.TenDeTai} · Điều chỉnh điểm từ {appeal.DiemCu:0.00} → {appeal.DiemMoi:0.00}. Điểm tổng mới: {summary.DiemTong:0.00} ({summary.XepLoai})."
            : $"{appeal.DeTai.TenDeTai} · Kết luận phúc khảo: Giữ nguyên điểm ({appeal.DiemCu:0.00}). Lý do: {reason}";

        await NotifyAsync(students, appeal.MaDeTai, "Kết quả xử lý phúc khảo điểm", msg, ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await DetailAsync(appealId, actor, VaiTroHeThong.Khoa, ct);
    }

    public async Task<(string Path, bool IsFile)> GetEvidenceForDownloadAsync(int appealId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var item = (await DetailAsync(appealId, actor, role, ct)).PhucKhao;
        Require(!string.IsNullOrWhiteSpace(item.MinhChung), "Yêu cầu phúc khảo không có minh chứng đính kèm.", 404);
        return (item.MinhChung!, item.MinhChungLaTep);
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private async Task EnsureCanAccessAppealAsync(AppealItemDto item, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin) return;
        if (role == VaiTroHeThong.GiangVien)
        {
            Require(item.MaNguoiDuocChuyen == actor, "Bạn không được phân công xem yêu cầu phúc khảo này.", 403);
            return;
        }

        var ok = item.MaNguoiGui == actor || await db.NhomSinhViens.AnyAsync(g => !g.DaXoa && g.MaDeTai == item.MaDeTai
            && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)), ct);
        Require(ok, "Bạn không có quyền xem yêu cầu phúc khảo này.", 403);
    }

    private async Task<List<AppealReviewerOptionDto>> LoadAppealReviewerOptionsAsync(int topicId, CancellationToken ct)
    {
        var roleRows = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.NgayKetThuc == null)
            .Select(v => new { v.MaGiangVien, v.GiangVien.MaSo, v.GiangVien.HoTen, v.LoaiVaiTro })
            .ToListAsync(ct);

        var councilRows = await db.LichBaoVes.AsNoTracking()
            .Where(l => l.MaDeTai == topicId && l.TrangThai != DefenseScoringPolicy.ScheduleCancelled)
            .SelectMany(l => l.HoiDong.ThanhVienHoiDongs.Select(m => new
            {
                m.MaGiangVien,
                m.GiangVien.MaSo,
                m.GiangVien.HoTen,
                m.LoaiVaiTro
            }))
            .ToListAsync(ct);

        var combined = roleRows
            .Select(v => new AppealReviewerOptionDto(v.MaGiangVien, v.MaSo, v.HoTen, v.LoaiVaiTro.ToString()))
            .Concat(councilRows.Select(m => new AppealReviewerOptionDto(
                m.MaGiangVien, m.MaSo, m.HoTen, $"Hội đồng ({DefenseScoringPolicy.FormatRole(m.LoaiVaiTro)})")));

        return combined
            .GroupBy(x => x.MaNguoiDung)
            .Select(g => new AppealReviewerOptionDto(
                g.Key,
                g.First().MaSo,
                g.First().HoTen,
                string.Join(" / ", g.Select(x => x.VaiTroLienQuan).Distinct())))
            .OrderBy(x => x.HoTen)
            .ToList();
    }

    private async Task NotifyAsync(IEnumerable<int> userIds, int topicId, string title, string body, CancellationToken ct)
    {
        var now = Now;
        foreach (var uid in userIds.Distinct())
        {
            db.ThongBaos.Add(new ThongBao
            {
                MaNguoiDung = uid,
                LoaiThongBao = "PhucKhaoDiem",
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

    private void AddAudit(int actor, int? topicId, string action, string entityType, long entityId, object? before, object? after, string reason)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = action,
            LoaiThucThe = entityType,
            MaThucThe = entityId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after, Json),
            LyDo = reason,
            ThoiGian = Now
        });
    }
}
