using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Outlines;

/// <param name="TrangThai">ChoPhanCongGVPB (chưa có GVPB) hoặc ChoPhanBien (đang có GVPB, có thể đổi).</param>
public sealed record OutlineAssignmentItem(
    int MaDeTai, string TenDeTai, string TrangThai, string TruongNhom, string GVHD, int MaGVHD,
    int? MaGVPB, string? GVPB, int PhienBan, DateTimeOffset NgayNop);

public sealed record ReviewerCandidate(int MaGiangVien, string MaSo, string HoTen, int DangPhanBien);

public sealed record AssignReviewerRequest(int MaGiangVien, string? LyDo);

public sealed record ReviewerPendingItem(
    int MaDeTai, string TenDeTai, string TruongNhom, string[] ThanhVien, int PhienBan, DateTimeOffset NgayNop,
    bool NopMuon, int SoVongDaSua, int SoVongToiDa, bool DaNopLai);

/// <param name="KetQua">Dat, YeuCauSua hoặc KhongDat.</param>
public sealed record ReviewerReviewRequest(string KetQua, string? NhanXet);

public sealed record ReviewerReviewResult(int MaDeTai, string TrangThai, bool BiEpKhongDat);

/// <summary>Khoa phân công (hoặc đổi) GVPB cho đề cương, và GVPB phản biện đề cương.</summary>
public sealed class OutlineReviewerService(
    AppDbContext db, IFileStorage storage, IDocumentConverter converter, TimeProvider clock, ILogger<OutlineReviewerService> logger)
{
    private const string DocumentType = "DeCuong";
    /// <summary>Loại tài liệu của biên bản phản biện do GVPB nộp (lưu cùng bảng tailieu với đề cương).</summary>
    public const string MinutesType = "BienBanPhanBien";
    private sealed record MinutesSnapshot(string TenFile, long KichThuoc, string LoaiGoc, string? KhoaGoc, string KhoaPdf, int PhienBanDeCuong);
    public const int MaxCommentLength = 4000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private static void RequireFaculty(VaiTroHeThong role)
    {
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw Problem(403, "Chỉ Khoa phân công giảng viên phản biện.");
    }

    // ----- Khoa phân công -----

    /// <summary>Đề tài cần phân công GVPB (chờ phân công) hoặc đang phản biện (để đổi GVPB).</summary>
    public async Task<OutlineAssignmentItem[]> AssignmentsAsync(VaiTroHeThong role, CancellationToken ct)
    {
        RequireFaculty(role);
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => !t.DaHuy && (t.TrangThai == TrangThaiDeTai.ChoPhanCongGVPB || t.TrangThai == TrangThaiDeTai.ChoPhanBien))
            .Select(t => new
            {
                t.MaDeTai,
                t.TenDeTai,
                t.TrangThai,
                Gvhd = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
                    .Select(v => new { v.MaGiangVien, v.GiangVien.HoTen, v.GiangVien.MaSo }).FirstOrDefault(),
                Gvpb = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
                    .Select(v => new { v.MaGiangVien, v.GiangVien.HoTen, v.GiangVien.MaSo }).FirstOrDefault(),
            }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var docs = await db.TaiLieus.AsNoTracking().Where(d => ids.Contains(d.MaDeTai) && d.LoaiTaiLieu == DocumentType)
            .Select(d => new { d.MaDeTai, d.PhienBan, d.NgayNop }).ToListAsync(ct);
        var leaders = await db.NhomSinhViens.AsNoTracking()
            .Where(g => g.MaDeTai != null && ids.Contains(g.MaDeTai.Value) && !g.DaXoa)
            .Select(g => new { MaDeTai = g.MaDeTai!.Value, Name = g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")" }).ToListAsync(ct);

        return topics.Select(t =>
        {
            var latest = docs.Where(d => d.MaDeTai == t.MaDeTai).OrderByDescending(d => d.PhienBan).FirstOrDefault();
            return new OutlineAssignmentItem(t.MaDeTai, t.TenDeTai, t.TrangThai,
                leaders.FirstOrDefault(l => l.MaDeTai == t.MaDeTai)?.Name ?? "",
                t.Gvhd is null ? "" : $"{t.Gvhd.HoTen} ({t.Gvhd.MaSo})", t.Gvhd?.MaGiangVien ?? 0,
                t.Gvpb?.MaGiangVien, t.Gvpb is null ? null : $"{t.Gvpb.HoTen} ({t.Gvpb.MaSo})",
                latest?.PhienBan ?? 0, latest?.NgayNop ?? default);
        }).OrderBy(i => i.TrangThai == TrangThaiDeTai.ChoPhanCongGVPB ? 0 : 1).ThenBy(i => i.NgayNop).ToArray();
    }

    /// <summary>Giảng viên có thể làm GVPB của đề tài (không phải GVHD của chính đề tài), kèm số đề tài đang phản biện.</summary>
    public async Task<ReviewerCandidate[]> CandidatesAsync(int topicId, VaiTroHeThong role, CancellationToken ct)
    {
        RequireFaculty(role);
        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct);
        // Sắp xếp trên kiểu ẩn danh rồi mới đổi sang record, vì EF không dịch được sắp xếp theo thuộc tính của record dựng trong truy vấn.
        var rows = await db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.GiangVien && !u.DaKhoa && !u.DaXoa && u.MaNguoiDung != supervisorId)
            .Select(u => new
            {
                u.MaNguoiDung,
                u.MaSo,
                u.HoTen,
                Active = db.VaiTroGiangViens.Count(v => v.MaGiangVien == u.MaNguoiDung &&
                    v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
            })
            .OrderBy(x => x.Active).ThenBy(x => x.MaSo).ToListAsync(ct);
        return rows.Select(x => new ReviewerCandidate(x.MaNguoiDung, x.MaSo, x.HoTen, x.Active)).ToArray();
    }

    public async Task AssignAsync(int topicId, int reviewerId, string? reason, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.Khoa) throw Problem(403, "Chỉ Khoa được phân công giảng viên phản biện.");
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.TenDeTai, t.TrangThai, t.DaHuy }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (topic.DaHuy || !OutlinePolicy.CanAssignReviewer(topic.TrangThai))
            throw Problem(409, "Đề tài không ở bước phân công giảng viên phản biện.");

        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct);
        if (supervisorId <= 0) throw Problem(409, "Đề tài chưa có GVHD đang hiệu lực.");
        if (!OutlinePolicy.ReviewerIsValid(supervisorId, reviewerId))
            throw Problem(422, "Giảng viên phản biện không được là giảng viên hướng dẫn của đề tài.");
        if (!await db.NguoiDungs.AnyAsync(u => u.MaNguoiDung == reviewerId && u.VaiTroHeThong == VaiTroHeThong.GiangVien &&
                !u.DaKhoa && !u.DaXoa, ct))
            throw Problem(422, "Giảng viên được chọn không hợp lệ hoặc đã bị khóa.");

        var now = clock.GetUtcNow();
        var transition = OutlinePolicy.AssignReviewer(topic.TrangThai);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Khóa dòng đề tài để phân công và thay GVPB có cùng trạng thái vẫn tuần tự.
        var lockedTopic = (await db.DeTais.FromSql($"SELECT * FROM detai WHERE madetai = {topicId} FOR UPDATE")
            .AsNoTracking().ToListAsync(ct)).FirstOrDefault()
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (lockedTopic.DaHuy || lockedTopic.TrangThai != topic.TrangThai)
            throw Problem(409, "Đề tài vừa được thay đổi. Vui lòng tải lại.");
        var current = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
            .Select(v => (int?)v.MaGiangVien).FirstOrDefaultAsync(ct);
        if (current == reviewerId) throw Problem(409, "Giảng viên này đang là GVPB của đề tài.");
        var changing = current is not null;
        if (changing && string.IsNullOrWhiteSpace(reason)) throw Problem(422, "Cần nhập lý do khi đổi GVPB.");
        var updated = await db.DeTais.Where(t => t.MaDeTai == topicId && t.TrangThai == topic.TrangThai)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, transition.NextStatus).SetProperty(t => t.NgayCapNhat, now), ct);
        if (updated != 1) throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");
        // Kết thúc GVPB cũ trước khi thêm GVPB mới (mỗi đề tài chỉ có một GVPB đang hiệu lực).
        await db.VaiTroGiangViens
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.NgayKetThuc, now).SetProperty(v => v.LyDoThayDoi, reason), ct);
        db.VaiTroGiangViens.Add(new VaiTroGiangVien
        {
            MaDeTai = topicId,
            MaGiangVien = reviewerId,
            LoaiVaiTro = LoaiVaiTroGiangVien.GVPB,
            GiaiDoanPhanCong = GiaiDoanPhanCong.PhanBienDeCuong,
            MaNguoiPhanCong = actor,
            NgayPhanCong = now
        });
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = HanhDongNhatKy.Update,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(new { trangThai = topic.TrangThai, gvpb = current }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = changing ? "DoiGVPB" : "PhanCongGVPB",
                payload = new { gvpb = reviewerId, trangThai = transition.NextStatus }
            }, Json),
            LyDo = changing ? $"DoiGVPB: {reason}" : "PhanCongGVPB",
            ThoiGian = now
        });
        Add(reviewerId, "Bạn được phân công phản biện đề cương",
            $"Bạn được phân công phản biện đề cương của đề tài \"{topic.TenDeTai}\". Vui lòng xem và gửi kết quả.", topicId, now);
        if (current is { } oldReviewer)
            Add(oldReviewer, "Bạn không còn là GVPB của đề tài", $"Khoa đã đổi giảng viên phản biện của đề tài \"{topic.TenDeTai}\".", topicId, now);
        if (supervisorId != 0)
            Add(supervisorId, "Đề tài đã có giảng viên phản biện", $"Đề cương của đề tài \"{topic.TenDeTai}\" đã được phân công phản biện.", topicId, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    // ----- GVPB phản biện -----

    public async Task<ReviewerPendingItem[]> PendingAsync(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên phản biện xem danh sách này.");
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => t.TrangThai == TrangThaiDeTai.ChoPhanBien && !t.DaHuy &&
                t.VaiTroGiangViens.Any(v => v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null))
            .Select(t => new { t.MaDeTai, t.TenDeTai, t.MaDot }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var docs = await db.TaiLieus.AsNoTracking().Where(d => ids.Contains(d.MaDeTai) && d.LoaiTaiLieu == DocumentType)
            .Select(d => new { d.MaTaiLieu, d.MaDeTai, d.PhienBan, d.NgayNop, d.QuaHan }).ToListAsync(ct);
        var reviews = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => ids.Contains(r.TaiLieu.MaDeTai) && r.BuocDuyet == BuocDuyetTaiLieu.GVPBPhanBien)
            .Select(r => new { r.TaiLieu.MaDeTai, r.KetQua }).ToListAsync(ct);
        var groups = await db.NhomSinhViens.AsNoTracking()
            .Where(g => g.MaDeTai != null && ids.Contains(g.MaDeTai.Value) && !g.DaXoa)
            .Select(g => new
            {
                MaDeTai = g.MaDeTai!.Value,
                Leader = g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")",
                Members = g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao && m.MaSinhVien != g.MaTruongNhom)
                    .Select(m => m.SinhVien.HoTen + " (" + m.SinhVien.MaSo + ")").ToList()
            }).ToListAsync(ct);
        var maxRounds = await db.CauHinhDots.AsNoTracking().Where(c => topics.Select(t => t.MaDot).Contains(c.MaDot))
            .Select(c => new { c.MaDot, c.SoVongSuaDeCuong }).ToListAsync(ct);

        return topics.Select(t =>
        {
            var latest = docs.Where(d => d.MaDeTai == t.MaDeTai).OrderByDescending(d => d.PhienBan).First();
            var used = OutlinePolicy.CountRevisionRounds(reviews.Where(r => r.MaDeTai == t.MaDeTai)
                .Select(r => ("GVPBPhanBien", r.KetQua.ToString())));
            var group = groups.FirstOrDefault(g => g.MaDeTai == t.MaDeTai);
            return new ReviewerPendingItem(t.MaDeTai, t.TenDeTai, group?.Leader ?? "", group?.Members.ToArray() ?? [],
                latest.PhienBan, latest.NgayNop, latest.QuaHan, used,
                maxRounds.FirstOrDefault(m => m.MaDot == t.MaDot)?.SoVongSuaDeCuong ?? 0,
                docs.Count(d => d.MaDeTai == t.MaDeTai) > 1);
        }).OrderBy(i => i.NgayNop).ToArray();
    }

    public async Task<ReviewerReviewResult> ReviewAsync(
        int topicId, string? result, string? comment, string? minutesName, Stream? minutes, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên phản biện gửi kết quả.");
        if (!OutlinePolicy.IsValidReviewerResult(result)) throw Problem(422, "Kết quả phản biện không hợp lệ.");
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.MaDot, t.TenDeTai, t.TrangThai, t.DaHuy }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (!await db.VaiTroGiangViens.AnyAsync(v => v.MaDeTai == topicId && v.MaGiangVien == actor &&
                v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null, ct))
            throw Problem(403, "Bạn không phải giảng viên phản biện của đề tài này.");
        if (topic.DaHuy || topic.TrangThai != TrangThaiDeTai.ChoPhanBien)
            throw Problem(409, "Đề tài không ở bước chờ phản biện.");

        var note = comment?.Trim();
        if (OutlinePolicy.ReviewerNeedsReason(result!) && string.IsNullOrWhiteSpace(note))
            throw Problem(422, "Cần nhập nhận xét khi yêu cầu sửa hoặc đánh giá không đạt.");
        if (note is { Length: > MaxCommentLength }) throw Problem(422, $"Nhận xét không quá {MaxCommentLength} ký tự.");

        // Đạt hoặc Không đạt chuyển Khoa xác nhận nên bắt buộc có biên bản; Yêu cầu sửa thì biên bản không bắt buộc.
        if (minutes is null && result != "YeuCauSua") throw Problem(422, "Cần nộp biên bản phản biện (PDF hoặc DOCX).");

        var latest = await db.TaiLieus.AsNoTracking().Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == DocumentType)
            .OrderByDescending(d => d.PhienBan).Select(d => new { d.MaTaiLieu, d.PhienBan }).FirstOrDefaultAsync(ct)
            ?? throw Problem(409, "Đề tài chưa có đề cương nào được nộp.");
        var maxRounds = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == topic.MaDot)
            .Select(c => c.SoVongSuaDeCuong).FirstOrDefaultAsync(ct);
        var history = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => r.TaiLieu.MaDeTai == topicId && r.BuocDuyet == BuocDuyetTaiLieu.GVPBPhanBien)
            .Select(r => r.KetQua).ToListAsync(ct);
        var roundsUsed = OutlinePolicy.CountRevisionRounds(history.Select(r => ("GVPBPhanBien", r.ToString())));

        var transition = OutlinePolicy.ReviewerReview(topic.TrangThai, result!, roundsUsed, maxRounds);
        // Khi vượt số vòng, kết luận cuối cùng là Không đạt: cũng phải có biên bản như các kết luận cuối khác.
        if (transition.ForcedFail && minutes is null)
            throw Problem(422, "Đã vượt số vòng sửa: kết quả sẽ là Không đạt, cần nộp biên bản phản biện.");
        var now = clock.GetUtcNow();
        var recorded = transition.ForcedFail ? KetQuaPhanBienTaiLieu.KhongDat
            : Enum.Parse<KetQuaPhanBienTaiLieu>(result!);
        var recordedNote = transition.ForcedFail
            ? $"{note}\n\n[Hệ thống] Đã vượt số vòng sửa tối đa ({maxRounds}) nên kết quả được ghi là Không đạt."
            : note;

        var saved = minutes is null ? null : await StoreMinutesAsync(topicId, latest.PhienBan, minutesName, minutes, actor, now, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var updated = await db.DeTais.Where(t => t.MaDeTai == topicId && t.TrangThai == TrangThaiDeTai.ChoPhanBien)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, transition.NextStatus).SetProperty(t => t.NgayCapNhat, now), ct);
        if (updated != 1) throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");
        if (saved is not null) db.TaiLieus.Add(saved);
        db.PhanBienTaiLieus.Add(new PhanBienTaiLieu
        {
            MaTaiLieu = latest.MaTaiLieu,
            MaNguoiPhanBien = actor,
            BuocDuyet = BuocDuyetTaiLieu.GVPBPhanBien,
            SoVong = roundsUsed + 1,
            KetQua = recorded,
            NhanXet = recordedNote,
            ThoiGian = now
        });
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = recorded == KetQuaPhanBienTaiLieu.Dat ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(new { trangThai = topic.TrangThai }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "GVPBPhanBienDeCuong",
                payload = new { ketQua = recorded.ToString(), phienBan = latest.PhienBan, coBienBan = saved is not null, trangThai = transition.NextStatus, epKhongDat = transition.ForcedFail }
            }, Json),
            LyDo = $"GVPBPhanBienDeCuong: {recorded}",
            ThoiGian = now
        });
        await NotifyReviewAsync(topicId, topic.TenDeTai, transition, recorded, now, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new ReviewerReviewResult(topicId, transition.NextStatus, transition.ForcedFail);
    }

    /// <summary>Kiểm tra, chuyển sang PDF nếu cần và lưu file biên bản; trả về dòng tailieu (chưa SaveChanges).</summary>
    private async Task<TaiLieu> StoreMinutesAsync(
        int topicId, int outlineVersion, string? fileName, Stream upload, int actor, DateTimeOffset now, CancellationToken ct)
    {
        var buffer = new MemoryStream();
        await upload.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var kind = OutlineFilePolicy.Validate(fileName, bytes.Length, bytes.AsSpan(0, Math.Min(8, bytes.Length)), out var error)
            ?? throw Problem(422, error!);
        var safeName = OutlineFilePolicy.SafeName(fileName);
        var version = (await db.TaiLieus.Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == MinutesType)
            .MaxAsync(d => (int?)d.PhienBan, ct) ?? 0) + 1;

        var prefix = $"bienban-phanbien/{topicId}/v{version}/{Guid.NewGuid():N}";
        byte[] pdf;
        string? originalKey = null;
        if (kind == OutlineFileKind.Pdf) pdf = bytes;
        else
        {
            try { pdf = await converter.DocxToPdfAsync(new MemoryStream(bytes), safeName, ct); }
            catch (DocumentConversionException conversionError)
            {
                logger.LogWarning(conversionError, "Chuyển biên bản DOCX sang PDF thất bại cho đề tài {TopicId}", topicId);
                throw Problem(422, "Không chuyển được file sang PDF. Vui lòng nộp lại hoặc nộp bản PDF.");
            }
            originalKey = prefix + ".docx";
            await storage.PutAsync(originalKey, new MemoryStream(bytes),
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ct);
        }
        var pdfKey = prefix + ".pdf";
        await storage.PutAsync(pdfKey, new MemoryStream(pdf), "application/pdf", ct);

        return new TaiLieu
        {
            MaDeTai = topicId,
            MaNguoiNop = actor,
            LoaiTaiLieu = MinutesType,
            KieuNguon = KieuNguonTaiLieu.Tep,
            DuongDan = pdfKey,
            PhienBan = version,
            TrangThai = "DaNop",
            NgayNop = now,
            Snapshot = JsonSerializer.Serialize(new MinutesSnapshot(safeName, bytes.Length,
                kind == OutlineFileKind.Pdf ? "pdf" : "docx", originalKey, pdfKey, outlineVersion), Json)
        };
    }

    private async Task NotifyReviewAsync(
        int topicId, string topicName, OutlineTransition transition, KetQuaPhanBienTaiLieu result, DateTimeOffset now, CancellationToken ct)
    {
        if (transition.NextStatus == TrangThaiDeTai.DeCuongCanSua)
        {
            var memberIds = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
                .SelectMany(g => g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao)
                    .Select(m => m.MaSinhVien).Concat(new[] { g.MaTruongNhom })).Distinct().ToListAsync(ct);
            foreach (var userId in memberIds)
                Add(userId, "GVPB yêu cầu sửa đề cương", $"Giảng viên phản biện yêu cầu sửa đề cương của đề tài \"{topicName}\". Vui lòng xem nhận xét và nộp lại.", topicId, now);
            return;
        }
        var khoaIds = await db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaKhoa && !u.DaXoa).Select(u => u.MaNguoiDung).ToListAsync(ct);
        var label = result == KetQuaPhanBienTaiLieu.Dat ? "Đạt" : "Không đạt";
        foreach (var userId in khoaIds)
            Add(userId, "Đề cương chờ Khoa xác nhận", $"GVPB đã đánh giá đề cương của đề tài \"{topicName}\": {label}. Cần Khoa xác nhận kết quả.", topicId, now);
    }

    private void Add(int userId, string title, string content, int topicId, DateTimeOffset now) =>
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
