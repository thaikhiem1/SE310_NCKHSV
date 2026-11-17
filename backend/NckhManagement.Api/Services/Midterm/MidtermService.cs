using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Outlines;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Midterm;

public sealed record MidtermReportInfo(string TenFile, long KichThuoc, string LoaiGoc, bool CoBanGoc);
public sealed record MidtermFileInfo(string TenFile, long KichThuoc);
public sealed record MidtermLink(string Url, string? Nhan);
public sealed record MidtermReviewView(string KetQua, string? NhanXet, string NguoiDuyet, DateTimeOffset ThoiGian);

public sealed record MidtermVersionView(
    int MaTaiLieu, int PhienBan, MidtermReportInfo BaoCao, MidtermFileInfo? SourceCode, MidtermLink[] LienKet,
    DateTimeOffset NgayNop, string NguoiNop, bool NopMuon, MidtermReviewView? DuyetGVHD);

/// <param name="TinhHuong">NoGroup, NoTopic hoặc Ready.</param>
/// <param name="DaBat">Đợt có bật báo cáo giữa kỳ.</param>
/// <param name="TrangThai">ChuaNop, ChoDuyet, CanSua, DaDuyet hoặc KhongYeuCau.</param>
/// <param name="LyDoKhongNop">Lý do người xem là nhóm trưởng mà chưa nộp được lúc này (null nếu nộp được).</param>
public sealed record MidtermView(
    string TinhHuong, int? MaDeTai, string? TenDeTai, bool DaBat, string TrangThai, bool LaNhomTruong, bool CoTheNop,
    string? LyDoKhongNop, DateTimeOffset? MoNop, DateTimeOffset? HanNop, int SoLanDaNop, int SoLanToiDa,
    MidtermVersionView[] PhienBans);

public sealed record MidtermSupervisorItem(
    int MaDeTai, string TenDeTai, string TruongNhom, string TrangThai, int SoLanNop, DateTimeOffset? NgayNopMoiNhat, bool NopMuon);

public sealed record MidtermReviewRequest(string? KetQua, string? NhanXet);

public sealed record MidtermReviewResult(int MaDeTai, string TrangThai);

public sealed record MidtermUpload(string? FileName, Stream Content);

/// <summary>
/// Báo cáo giữa kỳ: nhóm trưởng nộp gói (báo cáo PDF/DOCX, source code .zip, liên kết https), GVHD duyệt hoặc yêu cầu sửa.
/// Không tính điểm và không đổi trạng thái đề tài.
/// </summary>
public sealed class MidtermService(
    AppDbContext db, IFileStorage storage, IDocumentConverter converter, IMilestoneProvider milestones, TimeProvider clock,
    ILogger<MidtermService> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private sealed record SnapZip(string TenFile, long KichThuoc, string Khoa);
    private sealed record SnapLink(string Url, string? Nhan);
    private sealed record Snap(
        string TenFile, long KichThuoc, string LoaiGoc, string? KhoaGoc, string KhoaPdf, SnapZip? Zip, SnapLink[]? Links);

    private sealed record Access(
        int TopicId, int MaDot, string TenDeTai, string TrangThai, bool Cancelled, int LeaderId, int SupervisorId, bool Member);

    // ----- Quyền xem -----

    private async Task<Access> LoadAccessAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.MaDot, t.TenDeTai, t.TrangThai, t.DaHuy }).FirstOrDefaultAsync(ct)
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
        var leaderId = group?.MaTruongNhom ?? 0;
        var member = role == VaiTroHeThong.SinhVien && (actor == leaderId || (group?.Members.Contains(actor) ?? false));
        var allowed = member || (role == VaiTroHeThong.GiangVien && actor == supervisorId) ||
                      role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin;
        if (!allowed) throw Problem(403, "Bạn không có quyền xem báo cáo giữa kỳ của đề tài này.");
        return new Access(topic.MaDeTai, topic.MaDot, topic.TenDeTai, topic.TrangThai, topic.DaHuy, leaderId, supervisorId, member);
    }

    // ----- Đọc -----

    /// <summary>Báo cáo giữa kỳ của đề tài thuộc nhóm hiện tại của sinh viên.</summary>
    public async Task<MidtermView> MineAsync(int actor, CancellationToken ct)
    {
        var group = await db.NhomSinhViens.AsNoTracking()
            .Where(g => !g.DaXoa && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m =>
                m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
            .OrderByDescending(g => g.MaDeTai != null).ThenByDescending(g => g.NgayTao)
            .Select(g => new { g.MaDeTai }).FirstOrDefaultAsync(ct);
        if (group is null) return Empty("NoGroup");
        if (group.MaDeTai is null) return Empty("NoTopic");
        return await BuildViewAsync(group.MaDeTai.Value, actor, VaiTroHeThong.SinhVien, ct);
    }

    public async Task<MidtermView> ViewAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct) =>
        await BuildViewAsync(topicId, actor, role, ct);

    private static MidtermView Empty(string situation) =>
        new(situation, null, null, false, MidtermPolicy.NotSubmitted, false, false, null, null, null, 0, 0, []);

    private sealed record DocRow(int MaTaiLieu, int PhienBan, string? Snapshot, DateTimeOffset NgayNop, bool QuaHan, string Nguoi);
    private sealed record ReviewRow(int MaTaiLieu, KetQuaPhanBienTaiLieu KetQua, string? NhanXet, string Nguoi, DateTimeOffset ThoiGian);

    private async Task<(List<DocRow> Docs, List<ReviewRow> Reviews)> LoadDocsAsync(int topicId, CancellationToken ct)
    {
        var docs = await db.TaiLieus.AsNoTracking().Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == MidtermPolicy.DocumentType)
            .OrderByDescending(d => d.PhienBan)
            .Select(d => new DocRow(d.MaTaiLieu, d.PhienBan, d.Snapshot, d.NgayNop, d.QuaHan, d.NguoiNop.HoTen)).ToListAsync(ct);
        var reviews = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => r.TaiLieu.MaDeTai == topicId && r.TaiLieu.LoaiTaiLieu == MidtermPolicy.DocumentType &&
                r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetGiuaKy)
            .Select(r => new ReviewRow(r.MaTaiLieu, r.KetQua, r.NhanXet, r.NguoiPhanBien.HoTen, r.ThoiGian)).ToListAsync(ct);
        return (docs, reviews);
    }

    private static string StatusOf(List<DocRow> docs, List<ReviewRow> reviews)
    {
        if (docs.Count == 0) return MidtermPolicy.NotSubmitted;
        var review = reviews.Where(r => r.MaTaiLieu == docs[0].MaTaiLieu).OrderByDescending(r => r.ThoiGian).FirstOrDefault();
        return MidtermPolicy.Status(true, review is not null, review?.KetQua.ToString());
    }

    private async Task<MidtermView> BuildViewAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var access = await LoadAccessAsync(topicId, actor, role, ct);
        var config = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == access.MaDot)
            .Select(c => new { c.BatBaoCaoGiuaKy, c.SoLanNopLaiBaoCao }).FirstOrDefaultAsync(ct);
        var enabled = config?.BatBaoCaoGiuaKy ?? false;
        var maxResubmit = config?.SoLanNopLaiBaoCao ?? 0;
        var (docs, reviews) = await LoadDocsAsync(topicId, ct);
        var status = enabled || docs.Count > 0 ? StatusOf(docs, reviews) : MidtermPolicy.NotRequired;

        var isLeader = role == VaiTroHeThong.SinhVien && actor == access.LeaderId;
        var info = await milestones.GetAsync(access.MaDot, MilestoneCodes.MidtermReport, ct);
        string? reason = null;
        var canSubmit = false;
        if (isLeader)
        {
            var check = MidtermPolicy.CanSubmit(access.TrangThai, access.Cancelled, enabled, status, docs.Count, maxResubmit);
            reason = check.Error;
            if (check.Allowed)
            {
                var state = await milestones.CheckAsync(access.MaDot, MilestoneCodes.MidtermReport, ct);
                reason = MilestoneWindowPolicy.BlockedMessage(state, "nộp báo cáo giữa kỳ");
                canSubmit = reason is null;
            }
        }
        else if (role == VaiTroHeThong.SinhVien) reason = "Chỉ nhóm trưởng nộp báo cáo giữa kỳ.";

        var versions = docs.Select(d =>
        {
            var snap = ReadSnap(d.Snapshot);
            var review = reviews.Where(r => r.MaTaiLieu == d.MaTaiLieu).OrderByDescending(r => r.ThoiGian).FirstOrDefault();
            return new MidtermVersionView(d.MaTaiLieu, d.PhienBan,
                new MidtermReportInfo(snap?.TenFile ?? $"baocao-giuaky-v{d.PhienBan}", snap?.KichThuoc ?? 0, snap?.LoaiGoc ?? "pdf", snap?.KhoaGoc is not null),
                snap?.Zip is { } zip ? new MidtermFileInfo(zip.TenFile, zip.KichThuoc) : null,
                (snap?.Links ?? []).Select(l => new MidtermLink(l.Url, l.Nhan)).ToArray(),
                d.NgayNop, d.Nguoi, d.QuaHan,
                review is null ? null : new MidtermReviewView(review.KetQua.ToString(), review.NhanXet, review.Nguoi, review.ThoiGian));
        }).ToArray();

        return new MidtermView("Ready", access.TopicId, access.TenDeTai, enabled, status, isLeader, canSubmit, reason,
            info?.Start, info?.Deadline, docs.Count, 1 + maxResubmit, versions);
    }

    private static Snap? ReadSnap(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<Snap>(json, Json); }
        catch (JsonException) { return null; }
    }

    // ----- Nộp (nhóm trưởng) -----

    public async Task<MidtermView> SubmitAsync(
        int topicId, MidtermUpload report, MidtermUpload? sourceCode, string? linksJson, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.SinhVien) throw Problem(403, "Chỉ nhóm trưởng nộp báo cáo giữa kỳ.");
        var access = await LoadAccessAsync(topicId, actor, role, ct);
        if (access.LeaderId != actor) throw Problem(403, "Chỉ nhóm trưởng nộp báo cáo giữa kỳ.");
        var config = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == access.MaDot)
            .Select(c => new { c.BatBaoCaoGiuaKy, c.SoLanNopLaiBaoCao }).FirstOrDefaultAsync(ct);
        var (docs, reviews) = await LoadDocsAsync(topicId, ct);
        var check = MidtermPolicy.CanSubmit(access.TrangThai, access.Cancelled, config?.BatBaoCaoGiuaKy ?? false,
            StatusOf(docs, reviews), docs.Count, config?.SoLanNopLaiBaoCao ?? 0);
        if (!check.Allowed) throw Problem(409, check.Error!);
        var state = await milestones.CheckAsync(access.MaDot, MilestoneCodes.MidtermReport, ct);
        if (MilestoneWindowPolicy.BlockedMessage(state, "nộp báo cáo giữa kỳ") is { } blocked) throw Problem(409, blocked);

        var links = ParseLinks(linksJson);

        // Đọc vào bộ nhớ để kiểm tra nội dung thật trước khi lưu bất cứ thứ gì.
        var reportBytes = await ReadAllAsync(report.Content, ct);
        var reportKind = OutlineFilePolicy.Validate(report.FileName, reportBytes.Length,
            reportBytes.AsSpan(0, Math.Min(8, reportBytes.Length)), out var reportError) ?? throw Problem(422, reportError!);
        var reportName = OutlineFilePolicy.SafeName(report.FileName);
        byte[]? zipBytes = null;
        if (sourceCode is not null)
        {
            zipBytes = await ReadAllAsync(sourceCode.Content, ct);
            if (!MidtermPolicy.ValidateZip(sourceCode.FileName, zipBytes.Length, zipBytes.AsSpan(0, Math.Min(4, zipBytes.Length)), out var zipError))
                throw Problem(422, zipError!);
        }

        var nextVersion = (docs.Count == 0 ? 0 : docs.Max(d => d.PhienBan)) + 1;
        var previous = docs.Count == 0 ? (int?)null : docs[0].MaTaiLieu;
        var prefix = $"giuaky/{topicId}/v{nextVersion}/{Guid.NewGuid():N}";

        byte[] pdf;
        string? originalKey = null;
        if (reportKind == OutlineFileKind.Pdf) pdf = reportBytes;
        else
        {
            try { pdf = await converter.DocxToPdfAsync(new MemoryStream(reportBytes), reportName, ct); }
            catch (DocumentConversionException conversionError)
            {
                logger.LogWarning(conversionError, "Chuyển báo cáo giữa kỳ DOCX sang PDF thất bại cho đề tài {TopicId}", topicId);
                throw Problem(422, "Không chuyển được file sang PDF. Vui lòng nộp lại hoặc nộp bản PDF.");
            }
            originalKey = prefix + ".docx";
            await storage.PutAsync(originalKey, new MemoryStream(reportBytes),
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ct);
        }
        var pdfKey = prefix + ".pdf";
        await storage.PutAsync(pdfKey, new MemoryStream(pdf), "application/pdf", ct);

        SnapZip? zipInfo = null;
        if (zipBytes is not null)
        {
            var zipKey = prefix + "-source.zip";
            await storage.PutAsync(zipKey, new MemoryStream(zipBytes), "application/zip", ct);
            zipInfo = new SnapZip(MidtermPolicy.SafeName(sourceCode!.FileName, "source.zip"), zipBytes.Length, zipKey);
        }

        var now = clock.GetUtcNow();
        db.TaiLieus.Add(new TaiLieu
        {
            MaDeTai = topicId,
            MaNguoiNop = actor,
            LoaiTaiLieu = MidtermPolicy.DocumentType,
            KieuNguon = KieuNguonTaiLieu.Tep,
            DuongDan = pdfKey,
            PhienBan = nextVersion,
            TrangThai = "DaNop",
            QuaHan = MilestoneWindowPolicy.IsLate(state),
            Snapshot = JsonSerializer.Serialize(new Snap(reportName, reportBytes.Length,
                reportKind == OutlineFileKind.Pdf ? "pdf" : "docx", originalKey, pdfKey, zipInfo, links), Json),
            NgayNop = now,
            MaTaiLieuThayThe = previous
        });
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = HanhDongNhatKy.Add,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "NopBaoCaoGiuaKy",
                payload = new { phienBan = nextVersion, tenFile = reportName, coSourceCode = zipInfo is not null, soLienKet = links.Length }
            }, Json),
            LyDo = "NopBaoCaoGiuaKy",
            ThoiGian = now
        });
        if (access.SupervisorId != 0)
            Notify(access.SupervisorId, "Báo cáo giữa kỳ mới được nộp",
                $"Nhóm đã nộp báo cáo giữa kỳ (lần {nextVersion}) của đề tài \"{access.TenDeTai}\". Vui lòng xem và duyệt.", topicId, now);
        await db.SaveChangesAsync(ct);
        return await BuildViewAsync(topicId, actor, role, ct);
    }

    private static SnapLink[] ParseLinks(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        MidtermLink[]? raw;
        try { raw = JsonSerializer.Deserialize<MidtermLink[]>(json, Json); }
        catch (JsonException) { throw Problem(422, "Danh sách liên kết không hợp lệ."); }
        if (raw is null || raw.Length == 0) return [];
        if (raw.Length > MidtermPolicy.MaxLinks) throw Problem(422, $"Chỉ nhận tối đa {MidtermPolicy.MaxLinks} liên kết.");
        var result = new List<SnapLink>();
        foreach (var item in raw)
        {
            if (!MidtermPolicy.ValidateLink(item.Url, out var normalized, out var error)) throw Problem(422, $"{error} ({item.Url})");
            var label = item.Nhan?.Trim();
            if (label is { Length: > MidtermPolicy.MaxLabelLength }) throw Problem(422, $"Tên liên kết không quá {MidtermPolicy.MaxLabelLength} ký tự.");
            if (result.Any(l => l.Url == normalized)) continue;
            result.Add(new SnapLink(normalized, string.IsNullOrEmpty(label) ? null : label));
        }
        return result.ToArray();
    }

    private static async Task<byte[]> ReadAllAsync(Stream stream, CancellationToken ct)
    {
        var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    // ----- GVHD duyệt -----

    public async Task<MidtermSupervisorItem[]> SupervisorListAsync(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên hướng dẫn duyệt báo cáo giữa kỳ.");
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => !t.DaHuy && t.TrangThai == TrangThaiDeTai.DangThucHien &&
                t.VaiTroGiangViens.Any(v => v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null) &&
                db.CauHinhDots.Any(c => c.MaDot == t.MaDot && c.BatBaoCaoGiuaKy))
            .Select(t => new
            {
                t.MaDeTai,
                t.TenDeTai,
                Leader = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa)
                    .Select(g => g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")").FirstOrDefault()
            }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var docs = await db.TaiLieus.AsNoTracking().Where(d => ids.Contains(d.MaDeTai) && d.LoaiTaiLieu == MidtermPolicy.DocumentType)
            .Select(d => new { d.MaDeTai, d.MaTaiLieu, d.PhienBan, d.NgayNop, d.QuaHan }).ToListAsync(ct);
        var reviews = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => ids.Contains(r.TaiLieu.MaDeTai) && r.TaiLieu.LoaiTaiLieu == MidtermPolicy.DocumentType &&
                r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetGiuaKy)
            .Select(r => new { r.TaiLieu.MaDeTai, r.MaTaiLieu, r.KetQua, r.ThoiGian }).ToListAsync(ct);

        return topics.Select(t =>
        {
            var own = docs.Where(d => d.MaDeTai == t.MaDeTai).OrderByDescending(d => d.PhienBan).ToList();
            var latest = own.FirstOrDefault();
            var review = latest is null ? null : reviews.Where(r => r.MaTaiLieu == latest.MaTaiLieu).OrderByDescending(r => r.ThoiGian).FirstOrDefault();
            var status = MidtermPolicy.Status(latest is not null, review is not null, review?.KetQua.ToString());
            return new MidtermSupervisorItem(t.MaDeTai, t.TenDeTai, t.Leader ?? "", status, own.Count, latest?.NgayNop, latest?.QuaHan ?? false);
        }).OrderBy(i => i.TrangThai switch
        {
            MidtermPolicy.Pending => 0,
            MidtermPolicy.NeedsRevision => 1,
            MidtermPolicy.NotSubmitted => 2,
            _ => 3
        }).ThenBy(i => i.NgayNopMoiNhat).ToArray();
    }

    public async Task<MidtermReviewResult> ReviewAsync(
        int topicId, string? result, string? comment, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên hướng dẫn duyệt báo cáo giữa kỳ.");
        var access = await LoadAccessAsync(topicId, actor, role, ct);
        if (access.SupervisorId != actor) throw Problem(403, "Bạn không phải giảng viên hướng dẫn của đề tài này.");
        if (access.Cancelled || access.TrangThai != TrangThaiDeTai.DangThucHien)
            throw Problem(409, "Đề tài không ở giai đoạn thực hiện.");
        if (!MidtermPolicy.IsValidResult(result)) throw Problem(422, "Kết quả duyệt không hợp lệ.");
        var note = comment?.Trim();
        if (MidtermPolicy.ReviewNeedsComment(result!) && string.IsNullOrWhiteSpace(note))
            throw Problem(422, "Cần nhập nhận xét khi yêu cầu sửa báo cáo.");
        if (note is { Length: > MidtermPolicy.MaxCommentLength })
            throw Problem(422, $"Nhận xét không quá {MidtermPolicy.MaxCommentLength} ký tự.");

        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Khóa dòng bản nộp mới nhất để hai lần bấm cùng lúc chỉ có một lần được ghi.
        var latest = (await db.TaiLieus.FromSql(
            $"SELECT * FROM tailieu WHERE madetai = {topicId} AND loaitailieu = {MidtermPolicy.DocumentType} ORDER BY phienban DESC LIMIT 1 FOR UPDATE")
            .ToListAsync(ct)).FirstOrDefault() ?? throw Problem(409, "Nhóm chưa nộp báo cáo giữa kỳ.");
        var reviewed = await db.PhanBienTaiLieus.AnyAsync(r => r.MaTaiLieu == latest.MaTaiLieu &&
            r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetGiuaKy, ct);
        var status = MidtermPolicy.Status(true, reviewed, null);
        var check = MidtermPolicy.CanReview(status);
        if (!check.Allowed) throw Problem(409, check.Error!);

        var rounds = await db.PhanBienTaiLieus.CountAsync(r => r.TaiLieu.MaDeTai == topicId &&
            r.TaiLieu.LoaiTaiLieu == MidtermPolicy.DocumentType && r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetGiuaKy, ct);
        var outcome = result == MidtermPolicy.ResultApprove ? KetQuaPhanBienTaiLieu.Duyet : KetQuaPhanBienTaiLieu.YeuCauSua;
        db.PhanBienTaiLieus.Add(new PhanBienTaiLieu
        {
            MaTaiLieu = latest.MaTaiLieu,
            MaNguoiPhanBien = actor,
            BuocDuyet = BuocDuyetTaiLieu.GVHDDuyetGiuaKy,
            SoVong = rounds + 1,
            KetQua = outcome,
            NhanXet = note,
            ThoiGian = now
        });
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = outcome == KetQuaPhanBienTaiLieu.Duyet ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "GVHDDuyetGiuaKy",
                payload = new { ketQua = outcome.ToString(), phienBan = latest.PhienBan }
            }, Json),
            LyDo = $"GVHDDuyetGiuaKy: {outcome}",
            ThoiGian = now
        });

        var students = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .SelectMany(g => g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(m => m.MaSinhVien).Concat(new[] { g.MaTruongNhom })).Distinct().ToListAsync(ct);
        var title = outcome == KetQuaPhanBienTaiLieu.Duyet ? "Báo cáo giữa kỳ đã được duyệt" : "GVHD yêu cầu sửa báo cáo giữa kỳ";
        var body = outcome == KetQuaPhanBienTaiLieu.Duyet
            ? $"Giảng viên hướng dẫn đã duyệt báo cáo giữa kỳ của đề tài \"{access.TenDeTai}\"."
            : $"Giảng viên hướng dẫn yêu cầu sửa báo cáo giữa kỳ của đề tài \"{access.TenDeTai}\". Vui lòng xem nhận xét và nộp lại.";
        foreach (var userId in students) Notify(userId, title, body, topicId, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new MidtermReviewResult(topicId, MidtermPolicy.Status(true, true, outcome.ToString()));
    }

    // ----- Tải về -----

    /// <param name="kind">bao-cao (PDF), ban-goc (DOCX nếu có) hoặc source (zip).</param>
    public async Task<(StoredFile File, string Name)> DownloadAsync(int documentId, string kind, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var doc = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaTaiLieu == documentId && d.LoaiTaiLieu == MidtermPolicy.DocumentType)
            .Select(d => new { d.MaDeTai, d.Snapshot }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy tài liệu.");
        await LoadAccessAsync(doc.MaDeTai, actor, role, ct);
        var snap = ReadSnap(doc.Snapshot) ?? throw Problem(404, "Tài liệu không có file.");
        switch (kind)
        {
            case "bao-cao": return (await storage.GetAsync(snap.KhoaPdf, ct), Path.ChangeExtension(snap.TenFile, ".pdf"));
            case "ban-goc" when snap.KhoaGoc is { } original: return (await storage.GetAsync(original, ct), snap.TenFile);
            case "source" when snap.Zip is { } zip: return (await storage.GetAsync(zip.Khoa, ct), zip.TenFile);
            default: throw Problem(404, "Không có file này trong bản nộp.");
        }
    }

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
}
