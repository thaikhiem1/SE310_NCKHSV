using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Outlines;

public sealed record FacultyReviewEntry(int SoVong, string KetQua, string? NhanXet, string NguoiPhanBien, DateTimeOffset ThoiGian);

/// <param name="KetQuaGVPB">Kết quả phản biện cuối của GVPB (thường Dat hoặc KhongDat).</param>
public sealed record FacultyOutlinePendingItem(
    int MaDeTai, string TenDeTai, string TruongNhom, string GVHD, string? GVPB, string KetQuaGVPB, string? NhanXetGVPB,
    DateTimeOffset NgayPhanBien, int SoVongDaSua, int SoVongToiDa,
    OutlineVersionView[] BienBans, FacultyReviewEntry[] LichSuPhanBien, bool DaChoNopLaiMotLan);

/// <param name="Dat">Tương thích client cũ (true=Đạt, false=Không đạt); client mới gửi KetQua.</param>
/// <param name="KetQua">Dat, YeuCauSua, KhongDat, NopLaiMotLan.</param>
public sealed record FacultyConfirmRequest(bool? Dat, string? NhanXet, string? KetQua);

public sealed record FacultyConfirmResult(int MaDeTai, string TrangThai);

/// <summary>Khoa xác nhận Đạt / Yêu cầu sửa / Không đạt, và có thể đặc cách nộp mới một lần sau Không đạt.</summary>
public sealed class OutlineFacultyService(AppDbContext db, TimeProvider clock)
{
    private const string DocumentType = "DeCuong";
    public const int MaxCommentLength = 4000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private sealed record MinutesInfo(string TenFile, long KichThuoc, string LoaiGoc, string? KhoaGoc, int PhienBanDeCuong);

    private static void RequireFaculty(VaiTroHeThong role)
    {
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw Problem(403, "Chỉ Khoa xác nhận kết quả đề cương.");
    }

    public async Task<FacultyOutlinePendingItem[]> PendingAsync(VaiTroHeThong role, CancellationToken ct)
    {
        RequireFaculty(role);
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => t.TrangThai == TrangThaiDeTai.ChoKhoaXacNhanDeCuong && !t.DaHuy)
            .Select(t => new
            {
                t.MaDeTai,
                t.TenDeTai,
                t.MaDot,
                Gvhd = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
                    .Select(v => v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")").FirstOrDefault(),
                Gvpb = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
                    .Select(v => v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")").FirstOrDefault(),
            }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var dots = topics.Select(t => t.MaDot).Distinct().ToList();

        var leaders = await db.NhomSinhViens.AsNoTracking()
            .Where(g => g.MaDeTai != null && ids.Contains(g.MaDeTai.Value) && !g.DaXoa)
            .Select(g => new { MaDeTai = g.MaDeTai!.Value, Name = g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")" }).ToListAsync(ct);
        var reviews = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => ids.Contains(r.TaiLieu.MaDeTai) && r.BuocDuyet == BuocDuyetTaiLieu.GVPBPhanBien)
            .Select(r => new { r.TaiLieu.MaDeTai, r.SoVong, r.KetQua, r.NhanXet, r.ThoiGian, Nguoi = r.NguoiPhanBien.HoTen })
            .ToListAsync(ct);
        var minutes = await db.TaiLieus.AsNoTracking()
            .Where(d => ids.Contains(d.MaDeTai) && d.LoaiTaiLieu == OutlineReviewerService.MinutesType)
            .Select(d => new { d.MaTaiLieu, d.MaDeTai, d.PhienBan, d.Snapshot, d.NgayNop, Nguoi = d.NguoiNop.HoTen }).ToListAsync(ct);
        var rounds = await db.CauHinhDots.AsNoTracking().Where(c => dots.Contains(c.MaDot))
            .Select(c => new { c.MaDot, c.SoVongSuaDeCuong }).ToListAsync(ct);
        var retriedIds = await db.NhatKyHeThongs.AsNoTracking().Where(l => l.MaDeTai != null &&
            ids.Contains(l.MaDeTai.Value) && l.LyDo == "KhoaChoNopLaiDeCuongMotLan")
            .Select(l => l.MaDeTai!.Value).Distinct().ToListAsync(ct);

        return topics.Where(t => reviews.Any(r => r.MaDeTai == t.MaDeTai)).Select(t =>
        {
            var history = reviews.Where(r => r.MaDeTai == t.MaDeTai).OrderBy(r => r.ThoiGian).ToList();
            var last = history[^1];
            var used = OutlinePolicy.CountRevisionRounds(history.Select(r => ("GVPBPhanBien", r.KetQua.ToString())));
            var files = minutes.Where(m => m.MaDeTai == t.MaDeTai).OrderByDescending(m => m.PhienBan).Select(m =>
            {
                var info = ReadMinutes(m.Snapshot);
                return new OutlineVersionView(m.MaTaiLieu, m.PhienBan, info?.TenFile ?? $"bienban-v{m.PhienBan}",
                    info?.KichThuoc ?? 0, info?.LoaiGoc ?? "pdf", info?.KhoaGoc is not null, m.NgayNop, m.Nguoi, false);
            }).ToArray();
            return new FacultyOutlinePendingItem(t.MaDeTai, t.TenDeTai,
                leaders.FirstOrDefault(l => l.MaDeTai == t.MaDeTai)?.Name ?? "", t.Gvhd ?? "", t.Gvpb,
                last.KetQua.ToString(), last.NhanXet, last.ThoiGian, used,
                rounds.FirstOrDefault(r => r.MaDot == t.MaDot)?.SoVongSuaDeCuong ?? 0, files,
                history.Select(r => new FacultyReviewEntry(r.SoVong, r.KetQua.ToString(), r.NhanXet, r.Nguoi, r.ThoiGian)).ToArray(),
                retriedIds.Contains(t.MaDeTai));
        }).OrderBy(i => i.NgayPhanBien).ToArray();
    }

    public async Task<FacultyConfirmResult> ConfirmAsync(
        int topicId, string? outcome, string? comment, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        // Admin chỉ theo dõi; quyết định xét duyệt thuộc về Khoa.
        if (role != VaiTroHeThong.Khoa) throw Problem(403, "Chỉ Khoa được xác nhận kết quả đề cương.");
        if (!OutlinePolicy.IsValidFacultyResult(outcome)) throw Problem(422, "Kết quả xác nhận không hợp lệ.");
        var result = outcome!;
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.TenDeTai, t.TrangThai, t.DaHuy, t.MaDot }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (topic.DaHuy || topic.TrangThai != TrangThaiDeTai.ChoKhoaXacNhanDeCuong)
            throw Problem(409, "Đề tài không ở bước chờ Khoa xác nhận đề cương.");

        var lastReview = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => r.TaiLieu.MaDeTai == topicId && r.BuocDuyet == BuocDuyetTaiLieu.GVPBPhanBien)
            .OrderByDescending(r => r.ThoiGian).Select(r => new { r.KetQua }).FirstOrDefaultAsync(ct)
            ?? throw Problem(409, "Đề tài chưa có kết quả phản biện.");
        // Khoa là người quyết định cuối: được xác nhận khác kết quả GVPB, nhưng phải nêu lý do.
        var pass = result == OutlinePolicy.ResultPass;
        var revise = result is OutlinePolicy.ResultRevise or OutlinePolicy.ResultResubmitOnce;
        var differs = (result is OutlinePolicy.ResultPass or OutlinePolicy.ResultFail) &&
            pass != (lastReview.KetQua == KetQuaPhanBienTaiLieu.Dat);
        var note = comment?.Trim();
        if ((OutlinePolicy.FacultyNeedsReason(result) || differs) && string.IsNullOrWhiteSpace(note))
            throw Problem(422, "Khoa phải nhập lý do khi không đạt, yêu cầu sửa, cho nộp lại hoặc quyết định khác GVPB.");
        if (note is { Length: > MaxCommentLength }) throw Problem(422, $"Nhận xét không quá {MaxCommentLength} ký tự.");

        if (result == OutlinePolicy.ResultResubmitOnce)
        {
            if (lastReview.KetQua != KetQuaPhanBienTaiLieu.KhongDat)
                throw Problem(422, "Chỉ cho nộp đề cương mới một lần khi GVPB kết luận Không đạt.");
            // Lưu quyết định đặc biệt vào audit; không thêm cột/migration.
            if (await db.NhatKyHeThongs.AnyAsync(l => l.MaDeTai == topicId &&
                l.LyDo == "KhoaChoNopLaiDeCuongMotLan", ct))
                throw Problem(409, "Đề tài này đã được Khoa cho nộp lại một lần sau Không đạt.");
        }
        else if (result == OutlinePolicy.ResultRevise)
        {
            // Không cho dùng yêu cầu sửa thông thường để lách giới hạn một lần nộp mới sau Không đạt.
            if (lastReview.KetQua == KetQuaPhanBienTaiLieu.KhongDat)
                throw Problem(422, "GVPB đã kết luận Không đạt. Khoa chỉ có thể cho nộp mới một lần theo quyết định đặc biệt.");
            var used = await db.PhanBienTaiLieus.CountAsync(r => r.TaiLieu.MaDeTai == topicId &&
                r.BuocDuyet == BuocDuyetTaiLieu.GVPBPhanBien &&
                r.KetQua == KetQuaPhanBienTaiLieu.YeuCauSua, ct);
            var max = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == topic.MaDot)
                .Select(c => c.SoVongSuaDeCuong).FirstOrDefaultAsync(ct);
            if (used >= max) throw Problem(409,
                "Đã dùng hết số vòng sửa đề cương theo cấu hình. Khoa có thể cho nộp lại một lần sau kết quả Không đạt.");
        }

        var latestDoc = await db.TaiLieus.AsNoTracking().Where(d => d.MaDeTai == topicId && d.LoaiTaiLieu == DocumentType)
            .OrderByDescending(d => d.PhienBan).Select(d => new { d.MaTaiLieu, d.PhienBan }).FirstOrDefaultAsync(ct)
            ?? throw Problem(409, "Đề tài chưa có đề cương.");
        var transition = OutlinePolicy.FacultyConfirm(topic.TrangThai, result);
        var ends = OutlinePolicy.FailureEndsTopic(transition.NextStatus);
        var now = clock.GetUtcNow();

        // Người nhận thông báo lấy trước khi kết thúc phân công GVHD và GVPB.
        var recipients = await RecipientsAsync(topicId, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var updated = await db.DeTais.Where(t => t.MaDeTai == topicId && t.TrangThai == TrangThaiDeTai.ChoKhoaXacNhanDeCuong)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, transition.NextStatus)
                .SetProperty(t => t.DaLuuTru, t => ends || t.DaLuuTru)
                .SetProperty(t => t.NgayLuuTru, t => ends ? now : t.NgayLuuTru)
                // Bắt đầu bước xác nhận thực hiện từ trạng thái sạch: chưa ai xác nhận.
                .SetProperty(t => t.NgayCNDTXacNhan, t => (DateTimeOffset?)null)
                .SetProperty(t => t.NgayGVHDXacNhanThucHien, t => (DateTimeOffset?)null)
                .SetProperty(t => t.NgayCapNhat, now), ct);
        if (updated != 1) throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");
        if (ends)
        {
            // Không đạt là kết thúc: kết thúc phân công GVHD và GVPB, không tạo lệnh cấm đăng ký.
            await db.VaiTroGiangViens.Where(v => v.MaDeTai == topicId && v.NgayKetThuc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.NgayKetThuc, now)
                    .SetProperty(v => v.LyDoThayDoi, "Đề cương không đạt"), ct);
        }
        db.PhanBienTaiLieus.Add(new PhanBienTaiLieu
        {
            MaTaiLieu = latestDoc.MaTaiLieu,
            MaNguoiPhanBien = actor,
            BuocDuyet = BuocDuyetTaiLieu.KhoaXacNhan,
            SoVong = 1,
            KetQua = pass ? KetQuaPhanBienTaiLieu.Dat : revise
                ? KetQuaPhanBienTaiLieu.YeuCauSua : KetQuaPhanBienTaiLieu.KhongDat,
            NhanXet = note,
            ThoiGian = now
        });
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = pass ? HanhDongNhatKy.Approve : revise ? HanhDongNhatKy.Update : HanhDongNhatKy.Reject,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(new { trangThai = topic.TrangThai }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "KhoaXacNhanDeCuong",
                payload = new { ketQua = result, khacGVPB = differs, phienBan = latestDoc.PhienBan, trangThai = transition.NextStatus }
            }, Json),
            LyDo = result == OutlinePolicy.ResultResubmitOnce ? "KhoaChoNopLaiDeCuongMotLan" : $"KhoaXacNhanDeCuong: {result}",
            ThoiGian = now
        });
        var title = pass ? "Đề cương đã được Khoa xác nhận đạt" : revise
            ? "Khoa yêu cầu nộp lại đề cương" : "Đề cương không đạt";
        var body = pass
            ? $"Khoa đã xác nhận đề cương của đề tài \"{topic.TenDeTai}\" đạt. Chủ nhiệm và GVHD vui lòng xác nhận thực hiện."
            : revise ? $"Khoa yêu cầu sửa/nộp lại đề cương của đề tài \"{topic.TenDeTai}\". Vui lòng xem nhận xét và nộp phiên bản mới trong hạn."
            : $"Khoa đã xác nhận đề cương của đề tài \"{topic.TenDeTai}\" không đạt. Đề tài kết thúc.";
        foreach (var userId in recipients)
            db.ThongBaos.Add(new ThongBao
            {
                MaNguoiDung = userId,
                LoaiThongBao = "NghiepVuNghienCuu",
                KenhGui = KenhGuiThongBao.TrongHeThong,
                TieuDe = title,
                NoiDung = body,
                LoaiDoiTuong = "DeTai",
                MaDoiTuong = topicId,
                TrangThaiGui = TrangThaiGuiThongBao.DaGui,
                DaDoc = false,
                NgayGui = now,
                NgayTao = now
            });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new FacultyConfirmResult(topicId, transition.NextStatus);
    }

    /// <summary>Nhóm (chủ nhiệm và thành viên đã vào), GVHD và GVPB đang hiệu lực.</summary>
    private async Task<List<int>> RecipientsAsync(int topicId, CancellationToken ct)
    {
        var students = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .SelectMany(g => g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(m => m.MaSinhVien).Concat(new[] { g.MaTruongNhom })).Distinct().ToListAsync(ct);
        var staff = await db.VaiTroGiangViens.AsNoTracking().Where(v => v.MaDeTai == topicId && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).Distinct().ToListAsync(ct);
        return students.Concat(staff).Distinct().ToList();
    }

    private static MinutesInfo? ReadMinutes(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<MinutesInfo>(json, Json); }
        catch (JsonException) { return null; }
    }
}
