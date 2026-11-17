using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Outlines;

public sealed record OutlinePendingItem(
    int MaDeTai, string TenDeTai, string TruongNhom, string[] ThanhVien, int PhienBan, DateTimeOffset NgayNop,
    bool NopMuon, int LanNopLai);

public sealed record OutlineReviewRequest(bool Dat, string? NhanXet);

public sealed record OutlineReviewResult(int MaDeTai, string TrangThai);

/// <summary>GVHD kiểm tra đề cương: đạt thì chuyển Khoa phân công GVPB, chưa đạt thì trả về nhóm (không tính vòng phản biện).</summary>
public sealed class OutlineSupervisorService(AppDbContext db, TimeProvider clock)
{
    private const string DocumentType = "DeCuong";
    public const int MaxCommentLength = 4000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    /// <summary>Đề tài đang chờ GVHD này kiểm tra đề cương, kèm thông tin nhóm và lần nộp mới nhất.</summary>
    public async Task<OutlinePendingItem[]> PendingAsync(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên hướng dẫn kiểm tra đề cương.");
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => t.TrangThai == TrangThaiDeTai.ChoGVHDKiemTra && !t.DaHuy &&
                t.VaiTroGiangViens.Any(v => v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null))
            .Select(t => new { t.MaDeTai, t.TenDeTai })
            .ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();

        var docs = await db.TaiLieus.AsNoTracking()
            .Where(d => ids.Contains(d.MaDeTai) && d.LoaiTaiLieu == DocumentType)
            .Select(d => new { d.MaDeTai, d.PhienBan, d.NgayNop, d.QuaHan })
            .ToListAsync(ct);
        var groups = await db.NhomSinhViens.AsNoTracking()
            .Where(g => g.MaDeTai != null && ids.Contains(g.MaDeTai.Value) && !g.DaXoa)
            .Select(g => new
            {
                MaDeTai = g.MaDeTai!.Value,
                Leader = g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")",
                Members = g.ThanhVienNhoms
                    .Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao && m.MaSinhVien != g.MaTruongNhom)
                    .Select(m => m.SinhVien.HoTen + " (" + m.SinhVien.MaSo + ")").ToList()
            }).ToListAsync(ct);

        return topics.Select(t =>
        {
            var topicDocs = docs.Where(d => d.MaDeTai == t.MaDeTai).OrderByDescending(d => d.PhienBan).ToList();
            var latest = topicDocs.FirstOrDefault();
            var group = groups.FirstOrDefault(g => g.MaDeTai == t.MaDeTai);
            return new OutlinePendingItem(t.MaDeTai, t.TenDeTai, group?.Leader ?? "", group?.Members.ToArray() ?? [],
                latest?.PhienBan ?? 0, latest?.NgayNop ?? default, latest?.QuaHan ?? false, Math.Max(0, topicDocs.Count - 1));
        }).Where(i => i.PhienBan > 0).OrderBy(i => i.NgayNop).ToArray();
    }

    public async Task<OutlineReviewResult> ReviewAsync(
        int topicId, bool pass, string? comment, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên hướng dẫn kiểm tra đề cương.");
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.TenDeTai, t.TrangThai, t.DaHuy }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (!await db.VaiTroGiangViens.AnyAsync(v => v.MaDeTai == topicId && v.MaGiangVien == actor &&
                v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null, ct))
            throw Problem(403, "Bạn không phải giảng viên hướng dẫn của đề tài này.");
        if (topic.DaHuy || topic.TrangThai != TrangThaiDeTai.ChoGVHDKiemTra)
            throw Problem(409, "Đề tài không ở bước chờ GVHD kiểm tra đề cương.");

        var note = comment?.Trim();
        if (OutlinePolicy.SupervisorNeedsReason(pass) && string.IsNullOrWhiteSpace(note))
            throw Problem(422, "Cần nhập nhận xét khi trả đề cương về.");
        if (note is { Length: > MaxCommentLength })
            throw Problem(422, $"Nhận xét không quá {MaxCommentLength} ký tự.");

        var latest = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == DocumentType)
            .OrderByDescending(d => d.PhienBan).Select(d => new { d.MaTaiLieu, d.PhienBan }).FirstOrDefaultAsync(ct)
            ?? throw Problem(409, "Đề tài chưa có đề cương nào được nộp.");

        // Khoa đã phân công GVPB ở vòng trước: sau khi GVHD kiểm tra lại,
        // chuyển thẳng đến GVPB đang hiệu lực, không tạo phân công trùng.
        var activeReviewer = pass ? await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
            .Select(v => (int?)v.MaGiangVien).FirstOrDefaultAsync(ct) : null;
        var transition = OutlinePolicy.SupervisorReview(topic.TrangThai, pass, activeReviewer is not null);
        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Chỉ đổi khi trạng thái còn là chờ GVHD kiểm tra: hai lần bấm cùng lúc thì chỉ một lần có hiệu lực.
        var updated = await db.DeTais.Where(t => t.MaDeTai == topicId && t.TrangThai == TrangThaiDeTai.ChoGVHDKiemTra)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, transition.NextStatus)
                .SetProperty(t => t.NgayCapNhat, now), ct);
        if (updated != 1) throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");

        var round = await db.PhanBienTaiLieus.CountAsync(r => r.MaTaiLieu == latest.MaTaiLieu &&
            r.BuocDuyet == BuocDuyetTaiLieu.GVHDKiemTra, ct) + 1;
        db.PhanBienTaiLieus.Add(new PhanBienTaiLieu
        {
            MaTaiLieu = latest.MaTaiLieu, MaNguoiPhanBien = actor, BuocDuyet = BuocDuyetTaiLieu.GVHDKiemTra, SoVong = round,
            KetQua = pass ? KetQuaPhanBienTaiLieu.Dat : KetQuaPhanBienTaiLieu.YeuCauSua, NhanXet = note, ThoiGian = now
        });
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor, MaDeTai = topicId, HanhDong = pass ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            LoaiThucThe = "DeTai", MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(new { trangThai = topic.TrangThai }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = pass ? "GVHDDuyetDeCuong" : "GVHDTraVeDeCuong",
                payload = new { phienBan = latest.PhienBan, trangThai = transition.NextStatus }
            }, Json),
            LyDo = pass ? "GVHDDuyetDeCuong" : $"GVHDTraVeDeCuong: {note}", ThoiGian = now
        });
        await NotifyAsync(topicId, topic.TenDeTai, pass, activeReviewer, now, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new OutlineReviewResult(topicId, transition.NextStatus);
    }

    private async Task NotifyAsync(int topicId, string topicName, bool pass, int? reviewerId, DateTimeOffset now, CancellationToken ct)
    {
        var memberIds = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .SelectMany(g => g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(m => m.MaSinhVien).Concat(new[] { g.MaTruongNhom }))
            .Distinct().ToListAsync(ct);
        var title = pass ? "GVHD đã duyệt đề cương" : "GVHD yêu cầu sửa đề cương";
        var content = pass
            ? $"Đề cương của đề tài \"{topicName}\" đã được GVHD duyệt. { (reviewerId is null ? "Chuyển Khoa phân công giảng viên phản biện." : "Chuyển GVPB hiện tại phản biện lại phiên bản mới.") }"
            : $"GVHD yêu cầu sửa đề cương của đề tài \"{topicName}\". Vui lòng xem nhận xét và nộp lại.";
        foreach (var userId in memberIds) Add(userId, title, content, topicId, now);

        if (!pass) return;
        if (reviewerId is { } currentReviewer)
        {
            Add(currentReviewer, "Đề cương được nộp lại chờ phản biện",
                $"GVHD đã duyệt lại đề cương của đề tài \"{topicName}\". Vui lòng phản biện phiên bản mới.", topicId, now);
            return;
        }
        var khoaIds = await db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaKhoa && !u.DaXoa)
            .Select(u => u.MaNguoiDung).ToListAsync(ct);
        foreach (var userId in khoaIds)
            Add(userId, "Đề cương chờ phân công GVPB", $"Đề tài \"{topicName}\" đã qua kiểm tra của GVHD, cần phân công giảng viên phản biện.", topicId, now);
    }

    private void Add(int userId, string title, string content, int topicId, DateTimeOffset now) =>
        db.ThongBaos.Add(new ThongBao
        {
            MaNguoiDung = userId, LoaiThongBao = "NghiepVuNghienCuu", KenhGui = KenhGuiThongBao.TrongHeThong,
            TieuDe = title, NoiDung = content, LoaiDoiTuong = "DeTai", MaDoiTuong = topicId,
            TrangThaiGui = TrangThaiGuiThongBao.DaGui, DaDoc = false, NgayGui = now, NgayTao = now
        });
}
