using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Outlines;

public sealed record OutlineVersionView(
    int MaTaiLieu, int PhienBan, string TenFile, long KichThuoc, string LoaiGoc, bool CoBanGoc,
    DateTimeOffset NgayNop, string NguoiNop, bool NopMuon, string? LienKet = null);

public sealed record OutlineReturnView(string Buoc, string KetQua, string? NhanXet, DateTimeOffset ThoiGian);

public sealed record OutlineLinkRequest(string? Url);

/// <param name="TinhHuong">NoGroup, NoTopic, Ready.</param>
/// <param name="LyDoKhongNop">Lý do người xem không nộp được lúc này (null nếu nộp được).</param>
public sealed record OutlineView(
    string TinhHuong, int? MaDeTai, string? TenDeTai, string? TrangThai, bool LaChuNhiem, bool CoTheNop,
    string? LyDoKhongNop, DateTimeOffset? HanNop, OutlineReturnView? TraVe, OutlineVersionView[] PhienBans);

public sealed class OutlineSubmissionService(
    AppDbContext db, IFileStorage storage, IDocumentConverter converter, IMilestoneProvider milestones, TimeProvider clock,
    ILogger<OutlineSubmissionService> logger)
{
    private const string DocumentType = "DeCuong";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private sealed record FileInfoSnapshot(string TenFile, long KichThuoc, string LoaiGoc, string? KhoaGoc, string KhoaPdf);

    // ----- Đọc -----

    /// <summary>Đề cương của nhóm hiện tại của sinh viên (chủ nhiệm hoặc thành viên đã vào nhóm).</summary>
    public async Task<OutlineView> MineAsync(int actor, CancellationToken ct)
    {
        var group = await db.NhomSinhViens.AsNoTracking()
            .Where(g => !g.DaXoa && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m =>
                m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
            .OrderByDescending(g => g.MaDeTai != null).ThenByDescending(g => g.NgayTao)
            .Select(g => new { g.MaNhom, g.MaDeTai, g.MaTruongNhom }).FirstOrDefaultAsync(ct);
        if (group is null) return Empty("NoGroup");
        if (group.MaDeTai is null) return Empty("NoTopic");
        return await BuildViewAsync(group.MaDeTai.Value, actor, VaiTroHeThong.SinhVien, ct);
    }

    public async Task<OutlineView> ViewAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        await EnsureCanViewAsync(topicId, actor, role, ct);
        return await BuildViewAsync(topicId, actor, role, ct);
    }

    private static OutlineView Empty(string situation) =>
        new(situation, null, null, null, false, false, null, null, null, []);

    private async Task<OutlineView> BuildViewAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.MaDot, t.TenDeTai, t.TrangThai, t.DaHuy }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        var leaderId = await LeaderIdAsync(topicId, ct);
        var isLeader = role == VaiTroHeThong.SinhVien && leaderId == actor;

        var docs = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == DocumentType)
            .OrderByDescending(d => d.PhienBan)
            .Select(d => new { d.MaTaiLieu, d.PhienBan, d.KieuNguon, d.DuongDan, d.Snapshot,
                d.NgayNop, d.QuaHan, Nguoi = d.NguoiNop.HoTen })
            .ToListAsync(ct);
        var versions = docs.Select(d =>
        {
            var isLink = d.KieuNguon == KieuNguonTaiLieu.LienKet;
            var info = isLink ? null : ReadSnapshot(d.Snapshot);
            return new OutlineVersionView(d.MaTaiLieu, d.PhienBan,
                isLink ? "Liên kết đề cương" : info?.TenFile ?? $"decuong-v{d.PhienBan}",
                info?.KichThuoc ?? 0, isLink ? "link" : info?.LoaiGoc ?? "pdf", info?.KhoaGoc is not null,
                d.NgayNop, d.Nguoi, d.QuaHan, isLink ? d.DuongDan : null);
        }).ToArray();

        OutlineReturnView? returned = null;
        if (topic.TrangThai == TrangThaiDeTai.DeCuongCanSua && docs.Count > 0)
        {
            var latestId = docs[0].MaTaiLieu;
            var review = await db.PhanBienTaiLieus.AsNoTracking().Where(r => r.MaTaiLieu == latestId)
                .OrderByDescending(r => r.ThoiGian).Select(r => new { r.BuocDuyet, r.KetQua, r.NhanXet, r.ThoiGian })
                .FirstOrDefaultAsync(ct);
            if (review is not null)
            {
                // GVPB phải phản biện độc lập: không lộ nhận xét GVHD cho GVPB của
                // phiên bản hiện tại trước khi người này nộp kết quả của chính mình.
                var isReviewer = role == VaiTroHeThong.GiangVien &&
                    await db.VaiTroGiangViens.AsNoTracking().AnyAsync(v => v.MaDeTai == topicId &&
                        v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null, ct);
                var submitted = !isReviewer || await db.PhanBienTaiLieus.AsNoTracking()
                    .AnyAsync(r => r.MaTaiLieu == latestId && r.MaNguoiPhanBien == actor &&
                        r.BuocDuyet == BuocDuyetTaiLieu.GVPBPhanBien, ct);
                if (review.BuocDuyet != BuocDuyetTaiLieu.GVHDKiemTra ||
                    OutlinePolicy.CanViewSupervisorComments(isReviewer, submitted))
                    returned = new OutlineReturnView(review.BuocDuyet.ToString(), review.KetQua.ToString(), review.NhanXet, review.ThoiGian);
            }
        }

        string? reason = null;
        DateTimeOffset? deadline = null;
        var canSubmit = false;
        if (isLeader)
        {
            if (topic.DaHuy) reason = "Đề tài đã bị hủy.";
            else if (!OutlinePolicy.CanSubmit(topic.TrangThai))
                reason = topic.TrangThai is TrangThaiDeTai.ChoGVHDKiemTra or TrangThaiDeTai.ChoPhanCongGVPB or
                    TrangThaiDeTai.ChoPhanBien or TrangThaiDeTai.ChoKhoaXacNhanDeCuong
                    ? "Đề cương đã nộp và đang được xét duyệt."
                    : "Đề tài chưa đến hoặc đã qua bước nộp đề cương.";
            else
            {
                var code = await MilestoneForAsync(topicId, topic.TrangThai, ct);
                var info = await milestones.GetAsync(topic.MaDot, code, ct);
                deadline = info?.Deadline;
                var state = await milestones.CheckAsync(topic.MaDot, code, ct);
                reason = MilestoneWindowPolicy.BlockedMessage(state, "nộp đề cương");
                canSubmit = reason is null;
            }
        }
        else if (role == VaiTroHeThong.SinhVien)
            reason = "Chỉ chủ nhiệm nộp đề cương.";

        return new OutlineView("Ready", topic.MaDeTai, topic.TenDeTai, topic.TrangThai, isLeader, canSubmit, reason,
            deadline, returned, versions);
    }

    // ----- Nộp -----

    public async Task<OutlineView> SubmitAsync(int topicId, string? fileName, Stream upload, int actor,
        VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.SinhVien) throw Problem(403, "Chỉ chủ nhiệm nộp đề cương.");
        var topic = await db.DeTais.FirstOrDefaultAsync(t => t.MaDeTai == topicId, ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (await LeaderIdAsync(topicId, ct) != actor) throw Problem(403, "Chỉ chủ nhiệm nộp đề cương.");
        if (topic.DaHuy) throw Problem(409, "Đề tài đã bị hủy.");
        if (!OutlinePolicy.CanSubmit(topic.TrangThai))
            throw Problem(409, "Đề tài không ở bước nộp đề cương.");

        var returnedBy = await ReturnedByAsync(topicId, topic.TrangThai, ct);
        var code = returnedBy is OutlineReturnSource.GVPB or OutlineReturnSource.Khoa
            ? MilestoneCodes.ReviewOutline : MilestoneCodes.SubmitOutline;
        var state = await milestones.CheckAsync(topic.MaDot, code, ct);
        if (MilestoneWindowPolicy.BlockedMessage(state, "nộp đề cương") is { } blocked) throw Problem(409, blocked);

        // Đọc file vào bộ nhớ (tối đa 20 MB) để kiểm tra nội dung và chuyển đổi.
        var buffer = new MemoryStream();
        await upload.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var kind = OutlineFilePolicy.Validate(fileName, bytes.Length, bytes.AsSpan(0, Math.Min(8, bytes.Length)), out var error)
            ?? throw Problem(422, error!);
        var safeName = OutlineFilePolicy.SafeName(fileName);

        var nextVersion = (await db.TaiLieus.Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == DocumentType)
            .MaxAsync(d => (int?)d.PhienBan, ct) ?? 0) + 1;
        var previous = await db.TaiLieus.Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == DocumentType)
            .OrderByDescending(d => d.PhienBan).Select(d => (int?)d.MaTaiLieu).FirstOrDefaultAsync(ct);

        var prefix = $"decuong/{topicId}/v{nextVersion}/{Guid.NewGuid():N}";
        byte[] pdf;
        string? originalKey = null;
        if (kind == OutlineFileKind.Pdf) pdf = bytes;
        else
        {
            try
            {
                pdf = await converter.DocxToPdfAsync(new MemoryStream(bytes), safeName, ct);
            }
            catch (DocumentConversionException conversionError)
            {
                logger.LogWarning(conversionError, "Chuyển DOCX sang PDF thất bại cho đề tài {TopicId}", topicId);
                throw Problem(422, "Không chuyển được file sang PDF. Vui lòng nộp lại hoặc nộp bản PDF.");
            }
            originalKey = prefix + ".docx";
            await storage.PutAsync(originalKey, new MemoryStream(bytes),
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ct);
        }
        var pdfKey = prefix + ".pdf";
        await storage.PutAsync(pdfKey, new MemoryStream(pdf), "application/pdf", ct);

        var now = clock.GetUtcNow();
        var transition = OutlinePolicy.Submit(topic.TrangThai, returnedBy);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Serialize submissions for the same topic; a second tab cannot create a duplicate version.
        var lockedTopic = (await db.DeTais.FromSql($"SELECT * FROM detai WHERE madetai = {topicId} FOR UPDATE")
            .AsNoTracking().ToListAsync(ct)).FirstOrDefault();
        if (lockedTopic is null || lockedTopic.TrangThai != topic.TrangThai || lockedTopic.DaHuy)
            throw Problem(409, "Đề cương vừa được nộp hoặc trạng thái đã thay đổi. Vui lòng tải lại.");
        var oldStatus = topic.TrangThai;
        db.TaiLieus.Add(new TaiLieu
        {
            MaDeTai = topicId,
            MaNguoiNop = actor,
            LoaiTaiLieu = DocumentType,
            KieuNguon = KieuNguonTaiLieu.Tep,
            DuongDan = pdfKey,
            PhienBan = nextVersion,
            TrangThai = "DaNop",
            QuaHan = MilestoneWindowPolicy.IsLate(state),
            Snapshot = JsonSerializer.Serialize(new FileInfoSnapshot(safeName, bytes.Length,
                kind == OutlineFileKind.Pdf ? "pdf" : "docx", originalKey, pdfKey), Json),
            NgayNop = now,
            MaTaiLieuThayThe = previous
        });
        topic.TrangThai = transition.NextStatus;
        topic.NgayCapNhat = now;
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = HanhDongNhatKy.Update,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(new { trangThai = oldStatus }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "NopDeCuong",
                payload = new { phienBan = nextVersion, tenFile = safeName, trangThai = transition.NextStatus }
            }, Json),
            LyDo = "NopDeCuong",
            ThoiGian = now
        });
        await NotifyReviewerAsync(topicId, topic.TenDeTai, transition.NextStatus, now, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await BuildViewAsync(topicId, actor, role, ct);
    }

    /// <summary>Nộp liên kết Drive/Git như một phiên bản riêng; không sao lưu nội dung của dịch vụ ngoài.</summary>
    public async Task<OutlineView> SubmitLinkAsync(int topicId, string? rawUrl, int actor,
        VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.SinhVien) throw Problem(403, "Chỉ chủ nhiệm nộp đề cương.");
        var url = OutlineLinkPolicy.Validate(rawUrl, out var error) ?? throw Problem(422, error!);
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDot, t.TrangThai, t.TenDeTai, t.DaHuy }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (await LeaderIdAsync(topicId, ct) != actor) throw Problem(403, "Chỉ chủ nhiệm nộp đề cương.");
        if (topic.DaHuy || !OutlinePolicy.CanSubmit(topic.TrangThai))
            throw Problem(409, "Đề tài không ở bước nộp đề cương.");
        var returnedBy = await ReturnedByAsync(topicId, topic.TrangThai, ct);
        var milestoneCode = returnedBy is OutlineReturnSource.GVPB or OutlineReturnSource.Khoa
            ? MilestoneCodes.ReviewOutline : MilestoneCodes.SubmitOutline;
        var state = await milestones.CheckAsync(topic.MaDot, milestoneCode, ct);
        if (MilestoneWindowPolicy.BlockedMessage(state, "nộp đề cương") is { } blocked)
            throw Problem(409, blocked);

        var now = clock.GetUtcNow();
        var transition = OutlinePolicy.Submit(topic.TrangThai, returnedBy);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var lockedTopic = (await db.DeTais.FromSql($"SELECT * FROM detai WHERE madetai = {topicId} FOR UPDATE")
            .ToListAsync(ct)).FirstOrDefault() ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (lockedTopic.TrangThai != topic.TrangThai || lockedTopic.DaHuy)
            throw Problem(409, "Đề cương vừa được nộp hoặc trạng thái đã thay đổi. Vui lòng tải lại.");

        var previous = await db.TaiLieus.AsNoTracking().Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == DocumentType)
            .OrderByDescending(d => d.PhienBan).Select(d => new { d.MaTaiLieu, d.PhienBan }).FirstOrDefaultAsync(ct);
        var nextVersion = (previous?.PhienBan ?? 0) + 1;
        db.TaiLieus.Add(new TaiLieu
        {
            MaDeTai = topicId, MaNguoiNop = actor, LoaiTaiLieu = DocumentType,
            KieuNguon = KieuNguonTaiLieu.LienKet, DuongDan = url, PhienBan = nextVersion,
            TrangThai = "DaNop", QuaHan = MilestoneWindowPolicy.IsLate(state),
            NgayNop = now, MaTaiLieuThayThe = previous?.MaTaiLieu,
            Snapshot = JsonSerializer.Serialize(new { url, loai = "DriveGit", nguoiNop = actor, thoiGian = now }, Json)
        });
        lockedTopic.TrangThai = transition.NextStatus;
        lockedTopic.NgayCapNhat = now;
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor, MaDeTai = topicId, HanhDong = HanhDongNhatKy.Update,
            LoaiThucThe = "DeTai", MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(new { trangThai = topic.TrangThai }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "NopLienKetDeCuong",
                payload = new { phienBan = nextVersion, lienKet = url, trangThai = transition.NextStatus }
            }, Json),
            LyDo = "NopLienKetDeCuong", ThoiGian = now
        });
        await NotifyReviewerAsync(topicId, topic.TenDeTai, transition.NextStatus, now, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await BuildViewAsync(topicId, actor, role, ct);
    }

    // ----- Tải về -----

    public async Task<(StoredFile File, string Name)> DownloadAsync(
        int documentId, bool original, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var doc = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaTaiLieu == documentId && (d.LoaiTaiLieu == DocumentType || d.LoaiTaiLieu == OutlineReviewerService.MinutesType))
            .Select(d => new { d.MaDeTai, d.KieuNguon, d.Snapshot, d.PhienBan }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy tài liệu.");
        await EnsureCanViewAsync(doc.MaDeTai, actor, role, ct);
        if (doc.KieuNguon == KieuNguonTaiLieu.LienKet)
            throw Problem(422, "Đề cương dạng liên kết: mở URL từ danh sách phiên bản, không có file để tải.");
        var info = ReadSnapshot(doc.Snapshot) ?? throw Problem(404, "Tài liệu không có file.");
        var key = original ? info.KhoaGoc : info.KhoaPdf;
        if (key is null) throw Problem(404, "Không có bản gốc của tài liệu này.");
        var name = original ? info.TenFile : Path.ChangeExtension(info.TenFile, ".pdf");
        return (await storage.GetAsync(key, ct), name);
    }

    // ----- Hỗ trợ -----

    private static FileInfoSnapshot? ReadSnapshot(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<FileInfoSnapshot>(json, Json); }
        catch (JsonException) { return null; }
    }

    private async Task<int?> LeaderIdAsync(int topicId, CancellationToken ct) =>
        await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .Select(g => (int?)g.MaTruongNhom).FirstOrDefaultAsync(ct);

    /// <summary>Ai đã trả đề cương về: lấy từ nhận xét gần nhất trên các bản nộp.</summary>
    private async Task<OutlineReturnSource?> ReturnedByAsync(int topicId, string status, CancellationToken ct)
    {
        if (status != TrangThaiDeTai.DeCuongCanSua) return null;
        var latestStep = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => r.TaiLieu.MaDeTai == topicId && r.TaiLieu.LoaiTaiLieu == DocumentType)
            .OrderByDescending(r => r.ThoiGian).Select(r => (BuocDuyetTaiLieu?)r.BuocDuyet).FirstOrDefaultAsync(ct);
        return latestStep switch
        {
            BuocDuyetTaiLieu.GVPBPhanBien => OutlineReturnSource.GVPB,
            BuocDuyetTaiLieu.KhoaXacNhan => OutlineReturnSource.Khoa,
            _ => OutlineReturnSource.GVHD
        };
    }

    private async Task<string> MilestoneForAsync(int topicId, string status, CancellationToken ct) =>
        await ReturnedByAsync(topicId, status, ct) is OutlineReturnSource.GVPB or OutlineReturnSource.Khoa
            ? MilestoneCodes.ReviewOutline : MilestoneCodes.SubmitOutline;

    private async Task EnsureCanViewAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin) return;
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaNguoiTao }).FirstOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy đề tài.");
        bool allowed = role switch
        {
            VaiTroHeThong.SinhVien => await db.NhomSinhViens.AnyAsync(g => g.MaDeTai == topicId && !g.DaXoa &&
                (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m =>
                    m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)), ct),
            VaiTroHeThong.GiangVien => topic.MaNguoiTao == actor || await db.VaiTroGiangViens.AnyAsync(v =>
                v.MaDeTai == topicId && v.MaGiangVien == actor && v.NgayKetThuc == null, ct),
            _ => false
        };
        if (!allowed) throw Problem(403, "Bạn không có quyền xem đề cương của đề tài này.");
    }

    private async Task NotifyReviewerAsync(int topicId, string topicName, string nextStatus, DateTimeOffset now, CancellationToken ct)
    {
        var role = nextStatus == TrangThaiDeTai.ChoPhanBien ? LoaiVaiTroGiangVien.GVPB : LoaiVaiTroGiangVien.GVHD;
        var recipient = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == role && v.NgayKetThuc == null)
            .Select(v => (int?)v.MaGiangVien).FirstOrDefaultAsync(ct);
        if (recipient is null) return;
        db.ThongBaos.Add(new ThongBao
        {
            MaNguoiDung = recipient.Value,
            LoaiThongBao = "NghiepVuNghienCuu",
            KenhGui = KenhGuiThongBao.TrongHeThong,
            TieuDe = "Đề cương mới được nộp",
            NoiDung = $"Nhóm đã nộp đề cương cho đề tài \"{topicName}\". Vui lòng kiểm tra.",
            LoaiDoiTuong = "DeTai",
            MaDoiTuong = topicId,
            TrangThaiGui = TrangThaiGuiThongBao.DaGui,
            DaDoc = false,
            NgayGui = now,
            NgayTao = now
        });
    }
}
