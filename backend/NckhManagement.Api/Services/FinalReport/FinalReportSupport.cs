using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.FinalReport;

/// <summary>Thành phần dùng chung của các dịch vụ báo cáo cuối kỳ: lỗi nghiệp vụ, thông báo, nhật ký, quyền truy cập đề tài.</summary>
internal static class FinalReportSupport
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static RegistrationProblem Problem(int status, string message) => new(status, message);

    public static void Require(FinalReportCheck check)
    {
        if (!check.Allowed) throw Problem(check.Status, check.Error ?? "Thao tác không hợp lệ.");
    }

    /// <param name="eventKey">Mã sự kiện chống gửi trùng (unique theo người nhận và kênh); null thì luôn gửi.</param>
    public static void Notify(
        AppDbContext db, int userId, string title, string content, int topicId, DateTimeOffset now, string? eventKey = null) =>
        db.ThongBaos.Add(new ThongBao
        {
            MaNguoiDung = userId,
            MaSuKien = eventKey,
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

    public static void Audit(
        AppDbContext db, int? actor, int topicId, string action, string eventCode, object payload, DateTimeOffset now,
        string? reason = null, object? before = null) =>
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = action,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = JsonSerializer.Serialize(new { eventCode, payload }, Json),
            LyDo = reason is null ? eventCode : $"{eventCode}: {reason}",
            ThoiGian = now
        });

    public static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static async Task<List<int>> StudentIdsAsync(AppDbContext db, int topicId, CancellationToken ct) =>
        await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .SelectMany(g => g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(m => m.MaSinhVien).Concat(new[] { g.MaTruongNhom })).Distinct().ToListAsync(ct);

    public static async Task<List<int>> FacultyIdsAsync(AppDbContext db, CancellationToken ct) =>
        await db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaKhoa && !u.DaXoa).Select(u => u.MaNguoiDung).ToListAsync(ct);
}

/// <summary>Quyền truy cập một đề tài ở giai đoạn báo cáo cuối kỳ và vai trò của người xem trong đề tài đó.</summary>
public sealed record TopicAccess(
    int TopicId, int MaDot, string TenDeTai, string TrangThai, bool Cancelled, int LeaderId, HashSet<int> MemberIds,
    int SupervisorId, int ReviewerId, int Actor, VaiTroHeThong Role)
{
    public bool IsMember => Role == VaiTroHeThong.SinhVien && (Actor == LeaderId || MemberIds.Contains(Actor));
    public bool IsLeader => Role == VaiTroHeThong.SinhVien && Actor == LeaderId;
    public bool IsSupervisor => Role == VaiTroHeThong.GiangVien && SupervisorId != 0 && Actor == SupervisorId;
    public bool IsReviewer => Role == VaiTroHeThong.GiangVien && ReviewerId != 0 && Actor == ReviewerId;

    /// <summary>GVPB chấm báo cáo chỉ đọc hồ sơ sau khi GVHD đã duyệt báo cáo (độc lập với GVHD khi chấm).</summary>
    public bool ReviewerMayRead => TrangThai is TrangThaiDeTai.ChoChamBaoCaoCuoiKy or TrangThaiDeTai.DuDieuKienBaoVe or TrangThaiDeTai.DaXepLichBaoVe
        or TrangThaiDeTai.DaBaoVe or TrangThaiDeTai.DaCongBoKetQua or TrangThaiDeTai.ChoChinhSuaSauBaoVe
        or TrangThaiDeTai.KhongDuDieuKienBaoVe or TrangThaiDeTai.ChoNopHoSoLuuTru or TrangThaiDeTai.ChoNghiemThu
        or TrangThaiDeTai.NghiemThuDat or TrangThaiDeTai.KhongDatNghiemThu or TrangThaiDeTai.HoanTat or TrangThaiDeTai.LuuTru;
}

public sealed class FinalReportAccessService(AppDbContext db)
{
    /// <summary>Tải quyền truy cập; từ chối nếu người xem không thuộc nhóm, không phải GVHD/GVPB của đề tài và không phải Khoa/Admin.</summary>
    public async Task<TopicAccess> LoadAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.MaDot, t.TenDeTai, t.TrangThai, t.DaHuy }).FirstOrDefaultAsync(ct)
            ?? throw FinalReportSupport.Problem(404, "Không tìm thấy đề tài.");
        var group = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .Select(g => new
            {
                g.MaTruongNhom,
                Members = g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(m => m.MaSinhVien).ToList()
            }).FirstOrDefaultAsync(ct);
        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct);
        var reviewerId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null &&
                v.GiaiDoanPhanCong == GiaiDoanPhanCong.ChamBaoCao)
            .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct);
        var access = new TopicAccess(topic.MaDeTai, topic.MaDot, topic.TenDeTai, topic.TrangThai, topic.DaHuy,
            group?.MaTruongNhom ?? 0, new HashSet<int>(group?.Members ?? []), supervisorId, reviewerId, actor, role);
        var allowed = access.IsMember || access.IsSupervisor || access.IsReviewer || role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin;
        if (!allowed) throw FinalReportSupport.Problem(403, "Bạn không có quyền xem tài liệu của đề tài này.");
        return access;
    }
}

/// <summary>
/// Hạn của các mốc báo cáo cuối kỳ cho nhiều đề tài trong vài truy vấn: hạn của đợt, cộng gia hạn đã duyệt cho từng đề tài
/// (lấy hạn lớn hơn). Dùng cho danh sách của Khoa và tiến trình nhắc hạn.
/// </summary>
internal sealed class FinalDeadlines
{
    public static readonly string[] Codes =
        [Outlines.MilestoneCodes.FinalReport, Outlines.MilestoneCodes.GradeSupervisor, Outlines.MilestoneCodes.GradeReviewer];

    private readonly Dictionary<(int Dot, string Code), DateTimeOffset> baseDeadlines = [];
    private readonly Dictionary<(int Topic, string Code), DateTimeOffset> extensions = [];

    public static async Task<FinalDeadlines> LoadAsync(AppDbContext db, List<int> roundIds, List<int> topicIds, CancellationToken ct)
    {
        var book = new FinalDeadlines();
        var milestones = await db.MocThoiGians.AsNoTracking()
            .Where(m => roundIds.Contains(m.MaDot) && Codes.Contains(m.LoaiMoc))
            .Select(m => new { m.MaDot, m.LoaiMoc, m.HanChot }).ToListAsync(ct);
        foreach (var m in milestones) book.baseDeadlines[(m.MaDot, m.LoaiMoc)] = m.HanChot;
        var requests = await db.YeuCaus.AsNoTracking()
            .Where(y => y.MaDeTai != null && topicIds.Contains(y.MaDeTai.Value) && Outlines.MilestoneExtensions.AllTypes.Contains(y.LoaiYeuCau) &&
                y.TrangThai == TrangThaiYeuCau.DaDuyet && y.HanMoi != null)
            .Select(y => new { MaDeTai = y.MaDeTai!.Value, y.LoaiYeuCau, HanMoi = y.HanMoi!.Value }).ToListAsync(ct);
        foreach (var r in requests)
        {
            if (Outlines.MilestoneExtensions.MilestoneFor(r.LoaiYeuCau) is not { } code) continue;
            var key = (r.MaDeTai, code);
            if (!book.extensions.TryGetValue(key, out var current) || r.HanMoi > current) book.extensions[key] = r.HanMoi;
        }
        return book;
    }

    public DateTimeOffset? Effective(int topicId, int dot, string code)
    {
        if (!baseDeadlines.TryGetValue((dot, code), out var deadline)) return null;
        return extensions.TryGetValue((topicId, code), out var extended) && extended > deadline ? extended : deadline;
    }

    public bool Extended(int topicId, int dot, string code) =>
        baseDeadlines.TryGetValue((dot, code), out var deadline) && extensions.TryGetValue((topicId, code), out var extended) && extended > deadline;
}
