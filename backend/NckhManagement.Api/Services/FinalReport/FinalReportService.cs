using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Midterm;
using NckhManagement.Api.Services.Outlines;
using static NckhManagement.Api.Services.FinalReport.FinalReportSupport;

namespace NckhManagement.Api.Services.FinalReport;

/// <summary>
/// Báo cáo cuối kỳ (UC-27) và tài liệu dự án (UC-25). CNĐT nộp bản chốt gồm báo cáo (PDF/DOCX) và source code (file .zip hoặc
/// liên kết); GVHD duyệt hoặc yêu cầu nộp lại. Mỗi lần nộp tạo hai tài liệu cùng số phiên bản: <c>BaoCaoCuoiKy</c> và
/// <c>SourceCode</c> (cùng tên loại với phân hệ hồ sơ lưu trữ, để lúc lưu trữ chọn lại được).
/// </summary>
public sealed class FinalReportService(
    AppDbContext db, IFileStorage storage, IDocumentConverter converter, IMilestoneProvider milestones,
    FinalReportAccessService accessService, TimeProvider clock, ILogger<FinalReportService> logger)
{
    private sealed record ReportSnap(string TenFile, string? TenGoc, long KichThuoc, string LoaiGoc, string? KhoaGoc, string Checksum);
    private sealed record FileSnap(string? TenFile, long KichThuoc, string? Checksum, FinalLink[]? Links, string? Reference, string? TieuDe);
    private sealed record DocRow(
        int MaTaiLieu, int PhienBan, string? Snapshot, DateTimeOffset NgayNop, bool QuaHan, string Nguoi, string DuongDan,
        KieuNguonTaiLieu Kieu, string? GhiChu);
    private sealed record ReviewRow(int MaTaiLieu, KetQuaPhanBienTaiLieu KetQua, string? NhanXet, string Nguoi, DateTimeOffset ThoiGian);

    // ===== Đọc =====

    /// <summary>Báo cáo cuối kỳ của đề tài thuộc nhóm hiện tại của sinh viên.</summary>
    public async Task<FinalReportView> MineAsync(int actor, CancellationToken ct)
    {
        var group = await db.NhomSinhViens.AsNoTracking()
            .Where(g => !g.DaXoa && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m =>
                m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
            .OrderByDescending(g => g.MaDeTai != null).ThenByDescending(g => g.NgayTao)
            .Select(g => new { g.MaDeTai }).FirstOrDefaultAsync(ct);
        if (group is null) return Empty("NoGroup");
        if (group.MaDeTai is null) return Empty("NoTopic");
        return await ViewAsync(group.MaDeTai.Value, actor, VaiTroHeThong.SinhVien, ct);
    }

    private static FinalReportView Empty(string situation) =>
        new(situation, null, null, "", FinalReportPolicy.NotSubmitted, false, false, null, null, null, false, 0, 0, false, false, []);

    public async Task<FinalReportView> ViewAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var access = await accessService.LoadAsync(topicId, actor, role, ct);
        if (access.IsReviewer && !access.IsSupervisor && !access.ReviewerMayRead)
            throw Problem(403, "Báo cáo cuối kỳ chỉ mở cho GVPB sau khi giảng viên hướng dẫn duyệt.");
        return await BuildViewAsync(access, ct);
    }

    private async Task<(List<DocRow> Reports, List<DocRow> Sources, List<ReviewRow> Reviews)> LoadAsync(int topicId, CancellationToken ct)
    {
        var docs = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaDeTai == topicId && (d.LoaiTaiLieu == FinalReportPolicy.ReportType || d.LoaiTaiLieu == FinalReportPolicy.SourceType))
            .OrderByDescending(d => d.PhienBan)
            .Select(d => new { d.LoaiTaiLieu, Row = new DocRow(d.MaTaiLieu, d.PhienBan, d.Snapshot, d.NgayNop, d.QuaHan, d.NguoiNop.HoTen,
                d.DuongDan, d.KieuNguon, d.GhiChu) }).ToListAsync(ct);
        var reviews = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => r.TaiLieu.MaDeTai == topicId && r.TaiLieu.LoaiTaiLieu == FinalReportPolicy.ReportType &&
                r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetCuoiKy)
            .Select(r => new ReviewRow(r.MaTaiLieu, r.KetQua, r.NhanXet, r.NguoiPhanBien.HoTen, r.ThoiGian)).ToListAsync(ct);
        return (docs.Where(d => d.LoaiTaiLieu == FinalReportPolicy.ReportType).Select(d => d.Row).ToList(),
            docs.Where(d => d.LoaiTaiLieu == FinalReportPolicy.SourceType).Select(d => d.Row).ToList(), reviews);
    }

    private static string StatusOf(List<DocRow> reports, List<ReviewRow> reviews)
    {
        if (reports.Count == 0) return FinalReportPolicy.NotSubmitted;
        var review = reviews.Where(r => r.MaTaiLieu == reports[0].MaTaiLieu).OrderByDescending(r => r.ThoiGian).FirstOrDefault();
        return FinalReportPolicy.ReportStatus(true, review is not null, review?.KetQua.ToString());
    }

    internal async Task<string> ReportStatusAsync(int topicId, CancellationToken ct)
    {
        var (reports, _, reviews) = await LoadAsync(topicId, ct);
        return StatusOf(reports, reviews);
    }

    /// <summary>Trạng thái báo cáo (ChuaNop, ChoGVHDDuyet, CanSua, DaDuyet) của nhiều đề tài trong hai truy vấn.</summary>
    internal async Task<Dictionary<int, string>> ReportStatusesAsync(List<int> topicIds, CancellationToken ct)
    {
        var reports = await db.TaiLieus.AsNoTracking()
            .Where(d => topicIds.Contains(d.MaDeTai) && d.LoaiTaiLieu == FinalReportPolicy.ReportType)
            .Select(d => new { d.MaDeTai, d.MaTaiLieu, d.PhienBan }).ToListAsync(ct);
        var reviews = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => topicIds.Contains(r.TaiLieu.MaDeTai) && r.TaiLieu.LoaiTaiLieu == FinalReportPolicy.ReportType &&
                r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetCuoiKy)
            .Select(r => new { r.TaiLieu.MaDeTai, r.MaTaiLieu, r.KetQua, r.ThoiGian }).ToListAsync(ct);
        return topicIds.Distinct().ToDictionary(id => id, id =>
        {
            var latest = reports.Where(r => r.MaDeTai == id).OrderByDescending(r => r.PhienBan).FirstOrDefault();
            if (latest is null) return FinalReportPolicy.NotSubmitted;
            var review = reviews.Where(r => r.MaTaiLieu == latest.MaTaiLieu).OrderByDescending(r => r.ThoiGian).FirstOrDefault();
            return FinalReportPolicy.ReportStatus(true, review is not null, review?.KetQua.ToString());
        });
    }

    /// <summary>Số lần đã nộp báo cáo của nhiều đề tài.</summary>
    internal async Task<Dictionary<int, int>> SubmissionCountsAsync(List<int> topicIds, CancellationToken ct) =>
        (await db.TaiLieus.AsNoTracking()
            .Where(d => topicIds.Contains(d.MaDeTai) && d.LoaiTaiLieu == FinalReportPolicy.ReportType)
            .GroupBy(d => d.MaDeTai).Select(g => new { MaDeTai = g.Key, Count = g.Count() }).ToListAsync(ct))
        .ToDictionary(x => x.MaDeTai, x => x.Count);

    private async Task<FinalReportView> BuildViewAsync(TopicAccess access, CancellationToken ct)
    {
        var maxResubmit = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == access.MaDot)
            .Select(c => c.SoLanNopLaiBaoCao).FirstOrDefaultAsync(ct);
        var (reports, sources, reviews) = await LoadAsync(access.TopicId, ct);
        var status = StatusOf(reports, reviews);
        var info = await milestones.GetForTopicAsync(access.MaDot, MilestoneCodes.FinalReport, access.TopicId, ct);
        var baseInfo = await milestones.GetAsync(access.MaDot, MilestoneCodes.FinalReport, ct);

        string? reason = null;
        var canSubmit = false;
        if (access.IsLeader)
        {
            var check = FinalReportPolicy.CanSubmit(access.TrangThai, access.Cancelled, status, reports.Count, maxResubmit);
            reason = check.Error;
            if (check.Allowed)
            {
                var state = await milestones.CheckForTopicAsync(access.MaDot, MilestoneCodes.FinalReport, access.TopicId, ct);
                reason = MilestoneWindowPolicy.BlockedMessage(state, "nộp báo cáo cuối kỳ");
                canSubmit = reason is null;
            }
        }
        else if (access.Role == VaiTroHeThong.SinhVien) reason = "Chỉ nhóm trưởng nộp báo cáo cuối kỳ.";

        var versions = reports.Select(d =>
        {
            var snap = ReadJson<ReportSnap>(d.Snapshot);
            var source = sources.FirstOrDefault(s => s.PhienBan == d.PhienBan);
            var sourceSnap = ReadJson<FileSnap>(source?.Snapshot);
            var review = reviews.Where(r => r.MaTaiLieu == d.MaTaiLieu).OrderByDescending(r => r.ThoiGian).FirstOrDefault();
            var isZip = source is { Kieu: KieuNguonTaiLieu.Tep };
            return new FinalVersionView(d.PhienBan, d.MaTaiLieu, source?.MaTaiLieu,
                new FinalFileInfo(snap?.TenFile ?? $"bao-cao-cuoi-ky-v{d.PhienBan}.pdf", snap?.KichThuoc ?? 0), snap?.KhoaGoc is not null,
                isZip ? new FinalFileInfo(sourceSnap?.TenFile ?? "source.zip", sourceSnap?.KichThuoc ?? 0) : null,
                sourceSnap?.Links ?? [], sourceSnap?.Reference, d.NgayNop, d.Nguoi, d.QuaHan,
                review is null ? null : new FinalReviewView(review.KetQua.ToString(), review.NhanXet, review.Nguoi, review.ThoiGian));
        }).ToArray();

        var canReview = access.IsSupervisor && FinalReportPolicy.CanReview(access.TrangThai, access.Cancelled, status).Allowed;
        var canRevise = canReview && FinalReportPolicy.CanRequestRevision(reports.Count, maxResubmit).Allowed;
        return new FinalReportView("Ready", access.TopicId, access.TenDeTai, access.TrangThai, status, access.IsLeader, canSubmit, reason,
            info?.Start, info?.Deadline, info is not null && baseInfo is not null && info.Deadline > baseInfo.Deadline,
            reports.Count, FinalReportPolicy.MaxSubmissions(maxResubmit), canReview, canRevise, versions);
    }

    private static T? ReadJson<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<T>(json, Json); }
        catch (JsonException) { return null; }
    }

    // ===== Nộp bản chốt (CNĐT) =====

    public async Task<FinalReportView> SubmitAsync(
        int topicId, FinalUpload report, FinalUpload? sourceZip, string? linksJson, string? linkSnapshot,
        int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.SinhVien) throw Problem(403, "Chỉ nhóm trưởng nộp báo cáo cuối kỳ.");
        var access = await accessService.LoadAsync(topicId, actor, role, ct);
        if (!access.IsLeader) throw Problem(403, "Chỉ nhóm trưởng nộp báo cáo cuối kỳ.");
        var maxResubmit = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == access.MaDot)
            .Select(c => c.SoLanNopLaiBaoCao).FirstOrDefaultAsync(ct);
        var (reports, _, reviews) = await LoadAsync(topicId, ct);
        Require(FinalReportPolicy.CanSubmit(access.TrangThai, access.Cancelled, StatusOf(reports, reviews), reports.Count, maxResubmit));
        var state = await milestones.CheckForTopicAsync(access.MaDot, MilestoneCodes.FinalReport, topicId, ct);
        if (MilestoneWindowPolicy.BlockedMessage(state, "nộp báo cáo cuối kỳ") is { } blocked) throw Problem(409, blocked);

        var links = ParseLinks(linksJson);
        Require(FinalReportPolicy.ValidateSourceChoice(sourceZip is not null, links.Length, linkSnapshot));

        // Đọc vào bộ nhớ để kiểm tra nội dung thật trước khi lưu bất cứ thứ gì.
        var reportBytes = await ReadAllAsync(report.Content, ct);
        var reportKind = OutlineFilePolicy.Validate(report.FileName, reportBytes.Length,
            reportBytes.AsSpan(0, Math.Min(8, reportBytes.Length)), out var reportError) ?? throw Problem(422, reportError!);
        var originalName = OutlineFilePolicy.SafeName(report.FileName);
        byte[]? zipBytes = null;
        if (sourceZip is not null)
        {
            zipBytes = await ReadAllAsync(sourceZip.Content, ct);
            if (!MidtermPolicy.ValidateZip(sourceZip.FileName, zipBytes.Length, zipBytes.AsSpan(0, Math.Min(4, zipBytes.Length)), out var zipError))
                throw Problem(422, zipError!);
        }

        var nextVersion = (reports.Count == 0 ? 0 : reports.Max(d => d.PhienBan)) + 1;
        var prefix = $"cuoiky/{topicId}/v{nextVersion}/{Guid.NewGuid():N}";
        var stored = new List<string>();
        try
        {
            byte[] pdf;
            string? originalKey = null;
            if (reportKind == OutlineFileKind.Pdf) pdf = reportBytes;
            else
            {
                try { pdf = await converter.DocxToPdfAsync(new MemoryStream(reportBytes), originalName, ct); }
                catch (DocumentConversionException conversionError)
                {
                    logger.LogWarning(conversionError, "Chuyển báo cáo cuối kỳ DOCX sang PDF thất bại cho đề tài {TopicId}", topicId);
                    throw Problem(422, "Không chuyển được file sang PDF. Vui lòng nộp lại hoặc nộp bản PDF.");
                }
                originalKey = prefix + ".docx";
                await storage.PutAsync(originalKey, new MemoryStream(reportBytes),
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ct);
                stored.Add(originalKey);
            }
            var pdfKey = prefix + ".pdf";
            await storage.PutAsync(pdfKey, new MemoryStream(pdf), "application/pdf", ct);
            stored.Add(pdfKey);

            var now = clock.GetUtcNow();
            var late = MilestoneWindowPolicy.IsLate(state);
            var pdfName = Path.ChangeExtension(originalName, ".pdf");
            var reportDoc = new TaiLieu
            {
                MaDeTai = topicId, MaNguoiNop = actor, LoaiTaiLieu = FinalReportPolicy.ReportType, KieuNguon = KieuNguonTaiLieu.Tep,
                DuongDan = pdfKey, PhienBan = nextVersion, TrangThai = "DaNop", QuaHan = late, NgayNop = now,
                MaTaiLieuThayThe = reports.Count == 0 ? null : reports[0].MaTaiLieu,
                Snapshot = JsonSerializer.Serialize(new ReportSnap(pdfName, originalName, reportBytes.Length,
                    reportKind == OutlineFileKind.Pdf ? "pdf" : "docx", originalKey, Convert.ToHexString(SHA256.HashData(reportBytes))), Json)
            };
            var sourceDoc = new TaiLieu
            {
                MaDeTai = topicId, MaNguoiNop = actor, LoaiTaiLieu = FinalReportPolicy.SourceType, TrangThai = "DaNop",
                QuaHan = late, NgayNop = now, PhienBan = nextVersion
            };
            if (zipBytes is not null)
            {
                var zipKey = prefix + "-source.zip";
                await storage.PutAsync(zipKey, new MemoryStream(zipBytes), "application/zip", ct);
                stored.Add(zipKey);
                sourceDoc.KieuNguon = KieuNguonTaiLieu.Tep;
                sourceDoc.DuongDan = zipKey;
                sourceDoc.Snapshot = JsonSerializer.Serialize(new FileSnap(MidtermPolicy.SafeName(sourceZip!.FileName, "source.zip"),
                    zipBytes.Length, Convert.ToHexString(SHA256.HashData(zipBytes)), null, null, null), Json);
            }
            else
            {
                sourceDoc.KieuNguon = KieuNguonTaiLieu.LienKet;
                sourceDoc.DuongDan = links[0].Url;
                sourceDoc.Snapshot = JsonSerializer.Serialize(new FileSnap(null, 0, null, links, Trim(linkSnapshot), null), Json);
            }

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Chỉ một lần nộp thắng nếu hai yêu cầu cùng lúc: đổi trạng thái có điều kiện.
            var moved = await db.DeTais.Where(t => t.MaDeTai == topicId && t.TrangThai == TrangThaiDeTai.DangThucHien && !t.DaHuy)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, FinalReportPolicy.TopicStatusAfterSubmit())
                    .SetProperty(t => t.NgayCapNhat, now), ct);
            if (moved != 1) throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");
            db.TaiLieus.Add(reportDoc);
            db.TaiLieus.Add(sourceDoc);
            Audit(db, actor, topicId, HanhDongNhatKy.Add, "NopBaoCaoCuoiKy",
                new { phienBan = nextVersion, tenFile = originalName, nguonSource = zipBytes is null ? "LienKet" : "Zip", nopMuon = late }, now);
            if (access.SupervisorId != 0)
                Notify(db, access.SupervisorId, "Báo cáo cuối kỳ mới được nộp",
                    $"Nhóm đã nộp báo cáo cuối kỳ (lần {nextVersion}) của đề tài \"{access.TenDeTai}\". Vui lòng xem và duyệt.", topicId, now);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await CleanUpAsync(stored);
            throw;
        }
        return await BuildViewAsync(await accessService.LoadAsync(topicId, actor, role, ct), ct);
    }

    private async Task CleanUpAsync(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            try { await storage.DeleteAsync(key, CancellationToken.None); }
            catch (Exception ex) { logger.LogWarning(ex, "Không dọn được file chưa ghi nhận {Key}", key); }
        }
    }

    private static FinalLink[] ParseLinks(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        FinalLink[]? raw;
        try { raw = JsonSerializer.Deserialize<FinalLink[]>(json, Json); }
        catch (JsonException) { throw Problem(422, "Danh sách liên kết không hợp lệ."); }
        if (raw is null || raw.Length == 0) return [];
        if (raw.Length > MidtermPolicy.MaxLinks) throw Problem(422, $"Chỉ nhận tối đa {MidtermPolicy.MaxLinks} liên kết.");
        var result = new List<FinalLink>();
        foreach (var item in raw)
        {
            if (!MidtermPolicy.ValidateLink(item.Url, out var normalized, out var error)) throw Problem(422, $"{error} ({item.Url})");
            var label = item.Nhan?.Trim();
            if (label is { Length: > MidtermPolicy.MaxLabelLength }) throw Problem(422, $"Tên liên kết không quá {MidtermPolicy.MaxLabelLength} ký tự.");
            if (result.Any(l => l.Url == normalized)) continue;
            result.Add(new FinalLink(normalized, string.IsNullOrEmpty(label) ? null : label));
        }
        return result.ToArray();
    }

    private static async Task<byte[]> ReadAllAsync(Stream stream, CancellationToken ct)
    {
        var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    // ===== GVHD duyệt hoặc yêu cầu nộp lại =====

    public async Task<FinalReviewResult> ReviewAsync(
        int topicId, string? result, string? comment, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên hướng dẫn duyệt báo cáo cuối kỳ.");
        var access = await accessService.LoadAsync(topicId, actor, role, ct);
        if (!access.IsSupervisor) throw Problem(403, "Bạn không phải giảng viên hướng dẫn của đề tài này.");
        if (!FinalReportPolicy.IsValidResult(result)) throw Problem(422, "Kết quả duyệt không hợp lệ.");
        var note = Trim(comment);
        if (FinalReportPolicy.ReviewNeedsComment(result!) && note is null) throw Problem(422, "Cần nhập nhận xét khi yêu cầu nộp lại báo cáo.");
        if (note is { Length: > FinalReportPolicy.MaxReviewCommentLength })
            throw Problem(422, $"Nhận xét không quá {FinalReportPolicy.MaxReviewCommentLength} ký tự.");
        var maxResubmit = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == access.MaDot)
            .Select(c => c.SoLanNopLaiBaoCao).FirstOrDefaultAsync(ct);

        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Khóa dòng báo cáo mới nhất để hai lần bấm cùng lúc chỉ có một lần được ghi.
        var latest = (await db.TaiLieus.FromSql(
            $"SELECT * FROM tailieu WHERE madetai = {topicId} AND loaitailieu = {FinalReportPolicy.ReportType} ORDER BY phienban DESC LIMIT 1 FOR UPDATE")
            .ToListAsync(ct)).FirstOrDefault() ?? throw Problem(409, "Nhóm chưa nộp báo cáo cuối kỳ.");
        var reviewed = await db.PhanBienTaiLieus.AnyAsync(r => r.MaTaiLieu == latest.MaTaiLieu &&
            r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetCuoiKy, ct);
        var current = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId).Select(t => new { t.TrangThai, t.DaHuy }).FirstAsync(ct);
        Require(FinalReportPolicy.CanReview(current.TrangThai, current.DaHuy, FinalReportPolicy.ReportStatus(true, reviewed, null)));
        var submitted = await db.TaiLieus.CountAsync(d => d.MaDeTai == topicId && d.LoaiTaiLieu == FinalReportPolicy.ReportType, ct);
        if (result == FinalReportPolicy.ResultRevise) Require(FinalReportPolicy.CanRequestRevision(submitted, maxResubmit));

        var nextStatus = FinalReportPolicy.TopicStatusAfterReview(result!);
        var moved = await db.DeTais.Where(t => t.MaDeTai == topicId && t.TrangThai == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy && !t.DaHuy)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, nextStatus).SetProperty(t => t.NgayCapNhat, now), ct);
        if (moved != 1) throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");

        var outcome = result == FinalReportPolicy.ResultApprove ? KetQuaPhanBienTaiLieu.Duyet : KetQuaPhanBienTaiLieu.YeuCauSua;
        var rounds = await db.PhanBienTaiLieus.CountAsync(r => r.TaiLieu.MaDeTai == topicId &&
            r.TaiLieu.LoaiTaiLieu == FinalReportPolicy.ReportType && r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetCuoiKy, ct);
        db.PhanBienTaiLieus.Add(new PhanBienTaiLieu
        {
            MaTaiLieu = latest.MaTaiLieu, MaNguoiPhanBien = actor, BuocDuyet = BuocDuyetTaiLieu.GVHDDuyetCuoiKy,
            SoVong = rounds + 1, KetQua = outcome, NhanXet = note, ThoiGian = now
        });
        Audit(db, actor, topicId, outcome == KetQuaPhanBienTaiLieu.Duyet ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            "GVHDDuyetBaoCaoCuoiKy", new { ketQua = outcome.ToString(), phienBan = latest.PhienBan, trangThaiDeTai = nextStatus }, now, note);

        var title = outcome == KetQuaPhanBienTaiLieu.Duyet ? "Báo cáo cuối kỳ đã được duyệt" : "GVHD yêu cầu nộp lại báo cáo cuối kỳ";
        var body = outcome == KetQuaPhanBienTaiLieu.Duyet
            ? $"Giảng viên hướng dẫn đã duyệt báo cáo cuối kỳ của đề tài \"{access.TenDeTai}\". Đề tài chuyển sang bước chấm điểm."
            : $"Giảng viên hướng dẫn yêu cầu nộp lại báo cáo cuối kỳ của đề tài \"{access.TenDeTai}\". Vui lòng xem nhận xét và nộp lại.";
        foreach (var userId in await StudentIdsAsync(db, topicId, ct)) Notify(db, userId, title, body, topicId, now);
        if (outcome == KetQuaPhanBienTaiLieu.Duyet && access.ReviewerId != 0)
            Notify(db, access.ReviewerId, "Báo cáo cuối kỳ sẵn sàng để chấm",
                $"Báo cáo cuối kỳ của đề tài \"{access.TenDeTai}\" đã được GVHD duyệt. Vui lòng xem và chấm điểm.", topicId, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new FinalReviewResult(topicId,
            FinalReportPolicy.ReportStatus(true, true, outcome.ToString()), nextStatus);
    }

    // ===== Tài liệu dự án (UC-25) =====

    public async Task<ProjectDocumentsView> ProjectDocumentsAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var access = await accessService.LoadAsync(topicId, actor, role, ct);
        if (access.IsReviewer && !access.IsSupervisor && !access.ReviewerMayRead)
            throw Problem(403, "Tài liệu dự án chỉ mở cho GVPB sau khi giảng viên hướng dẫn duyệt báo cáo.");
        var docs = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == FinalReportPolicy.ProjectDocType)
            .OrderByDescending(d => d.PhienBan)
            .Select(d => new
            {
                d.MaTaiLieu, d.PhienBan, d.Snapshot, d.GhiChu, d.KieuNguon, d.NgayNop, Nguoi = d.NguoiNop.HoTen,
                SoBinhLuan = db.BinhLuans.Count(b => b.MaTaiLieu == d.MaTaiLieu && !b.DaAn)
            }).ToListAsync(ct);
        string? reason = null;
        var canUpload = false;
        if (access.IsMember)
        {
            var check = FinalReportPolicy.CanUploadProjectDocument(access.TrangThai, access.Cancelled);
            canUpload = check.Allowed;
            reason = check.Error;
        }
        else if (access.Role == VaiTroHeThong.SinhVien) reason = "Chỉ thành viên nhóm nộp tài liệu dự án.";
        return new ProjectDocumentsView(access.TopicId, access.TenDeTai, access.TrangThai, canUpload, reason,
            docs.Select(d =>
            {
                var snap = ReadJson<FileSnap>(d.Snapshot);
                var isFile = d.KieuNguon == KieuNguonTaiLieu.Tep;
                return new ProjectDocumentView(d.MaTaiLieu, d.PhienBan, snap?.TieuDe ?? $"Tài liệu {d.PhienBan}", d.GhiChu, isFile,
                    isFile ? new FinalFileInfo(snap?.TenFile ?? "tai-lieu", snap?.KichThuoc ?? 0) : null, snap?.Links ?? [],
                    snap?.Reference, d.NgayNop, d.Nguoi, d.SoBinhLuan);
            }).ToArray());
    }

    /// <summary>Thành viên nhóm nộp một tài liệu dự án: file hoặc liên kết Drive/Git (kèm mô tả phiên bản), mỗi lần là một phiên bản mới.</summary>
    public async Task<ProjectDocumentsView> AddProjectDocumentAsync(
        int topicId, FinalUpload? file, string? linksJson, string? linkSnapshot, string? title, string? description,
        int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.SinhVien) throw Problem(403, "Chỉ thành viên nhóm nộp tài liệu dự án.");
        var access = await accessService.LoadAsync(topicId, actor, role, ct);
        if (!access.IsMember) throw Problem(403, "Chỉ thành viên nhóm nộp tài liệu dự án.");
        Require(FinalReportPolicy.CanUploadProjectDocument(access.TrangThai, access.Cancelled));
        var name = Trim(title);
        if (name is null || name.Length > 150) throw Problem(422, "Tiêu đề tài liệu bắt buộc, tối đa 150 ký tự.");
        var note = Trim(description);
        if (note is { Length: > FinalReportPolicy.MaxNoteLength }) throw Problem(422, $"Mô tả không quá {FinalReportPolicy.MaxNoteLength} ký tự.");

        var links = ParseLinks(linksJson);
        if ((file is null) == (links.Length == 0)) throw Problem(422, "Chọn đúng một nguồn: file hoặc liên kết.");
        if (links.Length > 0) Require(FinalReportPolicy.ValidateSourceChoice(false, links.Length, linkSnapshot));

        var now = clock.GetUtcNow();
        var nextVersion = (await db.TaiLieus.Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == FinalReportPolicy.ProjectDocType)
            .Select(d => (int?)d.PhienBan).MaxAsync(ct) ?? 0) + 1;
        var doc = new TaiLieu
        {
            MaDeTai = topicId, MaNguoiNop = actor, LoaiTaiLieu = FinalReportPolicy.ProjectDocType, TrangThai = "DaNop",
            PhienBan = nextVersion, NgayNop = now, GhiChu = note
        };
        string? storedKey = null;
        try
        {
            if (file is not null)
            {
                var bytes = await ReadAllAsync(file.Content, ct);
                if (!FinalReportPolicy.ValidateProjectFile(file.FileName, bytes.Length, bytes.AsSpan(0, Math.Min(8, bytes.Length)), out var error))
                    throw Problem(422, error!);
                var safe = FinalReportPolicy.SafeName(file.FileName, "tai-lieu");
                storedKey = $"duan/{topicId}/{Guid.NewGuid():N}-{nextVersion}{Path.GetExtension(safe).ToLowerInvariant()}";
                await storage.PutAsync(storedKey, new MemoryStream(bytes), "application/octet-stream", ct);
                doc.KieuNguon = KieuNguonTaiLieu.Tep;
                doc.DuongDan = storedKey;
                doc.Snapshot = JsonSerializer.Serialize(new FileSnap(safe, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)), null, null, name), Json);
            }
            else
            {
                doc.KieuNguon = KieuNguonTaiLieu.LienKet;
                doc.DuongDan = links[0].Url;
                doc.Snapshot = JsonSerializer.Serialize(new FileSnap(null, 0, null, links, Trim(linkSnapshot), name), Json);
            }
            db.TaiLieus.Add(doc);
            Audit(db, actor, topicId, HanhDongNhatKy.Add, "NopTaiLieuDuAn",
                new { tieuDe = name, phienBan = nextVersion, nguon = file is null ? "LienKet" : "Tep" }, now);
            var supervisor = access.SupervisorId;
            if (supervisor != 0)
                Notify(db, supervisor, "Tài liệu dự án mới", $"Nhóm vừa nộp \"{name}\" cho đề tài \"{access.TenDeTai}\".", topicId, now);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            if (storedKey is not null) await CleanUpAsync([storedKey]);
            throw;
        }
        return await ProjectDocumentsAsync(topicId, actor, role, ct);
    }

    // ===== Tải về =====

    /// <param name="kind">bao-cao (PDF), ban-goc (DOCX nếu có); bỏ qua với source code và tài liệu dự án.</param>
    public async Task<(StoredFile File, string Name)> DownloadAsync(int documentId, string? kind, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var doc = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaTaiLieu == documentId && (d.LoaiTaiLieu == FinalReportPolicy.ReportType ||
                d.LoaiTaiLieu == FinalReportPolicy.SourceType || d.LoaiTaiLieu == FinalReportPolicy.ProjectDocType))
            .Select(d => new { d.MaDeTai, d.LoaiTaiLieu, d.KieuNguon, d.DuongDan, d.Snapshot, d.PhienBan }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy tài liệu.");
        var access = await accessService.LoadAsync(doc.MaDeTai, actor, role, ct);
        if (access.IsReviewer && !access.IsSupervisor && !access.ReviewerMayRead)
            throw Problem(403, "GVPB chỉ xem tài liệu sau khi giảng viên hướng dẫn duyệt báo cáo.");
        if (doc.KieuNguon == KieuNguonTaiLieu.LienKet) throw Problem(404, "Tài liệu này là liên kết, hãy mở liên kết trực tiếp.");

        if (doc.LoaiTaiLieu == FinalReportPolicy.ReportType)
        {
            var snap = ReadJson<ReportSnap>(doc.Snapshot) ?? throw Problem(404, "Tài liệu không có file.");
            if (kind == "ban-goc")
            {
                if (snap.KhoaGoc is not { } original) throw Problem(404, "Bản nộp này không có bản gốc DOCX.");
                return (await storage.GetAsync(original, ct), snap.TenGoc ?? snap.TenFile);
            }
            return (await storage.GetAsync(doc.DuongDan, ct), snap.TenFile);
        }
        var file = ReadJson<FileSnap>(doc.Snapshot);
        return (await storage.GetAsync(doc.DuongDan, ct), file?.TenFile ?? $"tai-lieu-v{doc.PhienBan}");
    }
}
