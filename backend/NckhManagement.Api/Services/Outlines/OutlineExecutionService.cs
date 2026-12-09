using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Outlines;

/// <param name="VaiTroCuaToi">ChuNhiem, GVHD hoặc null (thành viên thường, Khoa).</param>
/// <param name="CoTheXacNhan">Người xem là chủ nhiệm hoặc GVHD, chưa xác nhận, đề tài còn chờ và mốc đang mở.</param>
/// <param name="LyDoKhongXacNhan">Lý do người xem chưa xác nhận được lúc này (null nếu xác nhận được hoặc không phải người cần xác nhận).</param>
public sealed record ExecutionItem(
    int MaDeTai, string TenDeTai, string TruongNhom, string GVHD, DateTimeOffset? NgayDeCuongDat,
    DateTimeOffset? NgayCNDTXacNhan, DateTimeOffset? NgayGVHDXacNhan, DateTimeOffset? MoXacNhan, DateTimeOffset? HanXacNhan,
    string? VaiTroCuaToi, bool CoTheXacNhan, string? LyDoKhongXacNhan, string TrangThai = TrangThaiDeTai.ChoXacNhanThucHien);

public sealed record ExecutionConfirmResult(int MaDeTai, string TrangThai, bool BatDauThucHien);

public sealed record ExecutionRemindResult(int SoNguoiDuocNhac);

/// <summary>Chủ nhiệm và GVHD cùng xác nhận thực hiện đề tài; đủ cả hai thì đề tài sang Đang thực hiện.</summary>
public sealed class OutlineExecutionService(AppDbContext db, IMilestoneProvider milestones, TimeProvider clock)
{
    private const string RemindTitle = "Nhắc xác nhận thực hiện đề tài";
    private static readonly TimeSpan RemindCooldown = TimeSpan.FromHours(6);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private sealed record TopicRow(
        int MaDeTai, int MaDot, string TenDeTai, DateTimeOffset? NgayCN, DateTimeOffset? NgayGV,
        int LeaderId, string Leader, int SupervisorId, string Supervisor);

    // ----- Đọc -----

    /// <summary>
    /// Đề tài của nhóm sinh viên: đang chờ xác nhận thực hiện (mọi đợt) hoặc đã bắt đầu thực hiện trong đợt đang kích hoạt,
    /// để sinh viên thấy kết quả sau khi bấm xác nhận.
    /// </summary>
    public async Task<ExecutionItem[]> MineAsync(int actor, CancellationToken ct) =>
        await BuildAsync(Rows(includeStarted: true).Where(t => db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa &&
            (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))),
            actor, VaiTroHeThong.SinhVien, ct);

    public async Task<ExecutionItem[]> SupervisorAsync(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên hướng dẫn xem danh sách này.");
        return await BuildAsync(Rows().Where(t => db.VaiTroGiangViens.Any(v => v.MaDeTai == t.MaDeTai &&
            v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)), actor, role, ct);
    }

    public async Task<ExecutionItem[]> FacultyAsync(VaiTroHeThong role, CancellationToken ct)
    {
        RequireFaculty(role);
        return await BuildAsync(Rows(), 0, role, ct);
    }

    private IQueryable<DeTai> Rows(bool includeStarted = false) =>
        db.DeTais.AsNoTracking().Where(t => !t.DaHuy && (t.TrangThai == TrangThaiDeTai.ChoXacNhanThucHien ||
            (includeStarted && t.TrangThai == TrangThaiDeTai.DangThucHien &&
             t.DotDangKy.TrangThai == TrangThaiDotDangKy.DaKichHoat)));

    private async Task<ExecutionItem[]> BuildAsync(IQueryable<DeTai> source, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var topics = await source.Select(t => new
        {
            t.MaDeTai,
            t.MaDot,
            t.TenDeTai,
            t.NgayCNDTXacNhan,
            t.NgayGVHDXacNhanThucHien,
            t.TrangThai,
            Group = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa)
                .Select(g => new { g.MaTruongNhom, Name = g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")" }).FirstOrDefault(),
            Gvhd = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
                .Select(v => new { v.MaGiangVien, Name = v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")" }).FirstOrDefault(),
        }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var passed = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => ids.Contains(r.TaiLieu.MaDeTai) && r.BuocDuyet == BuocDuyetTaiLieu.KhoaXacNhan)
            .Select(r => new { r.TaiLieu.MaDeTai, r.ThoiGian }).ToListAsync(ct);

        var result = new List<ExecutionItem>();
        foreach (var t in topics)
        {
            var info = await milestones.GetAsync(t.MaDot, MilestoneCodes.ConfirmExecution, ct);
            var state = await milestones.CheckAsync(t.MaDot, MilestoneCodes.ConfirmExecution, ct);
            var myRole = MyRole(role, actor, t.Group?.MaTruongNhom ?? 0, t.Gvhd?.MaGiangVien ?? 0);
            var done = myRole == "ChuNhiem" ? t.NgayCNDTXacNhan is not null : t.NgayGVHDXacNhanThucHien is not null;
            string? blocked = null;
            if (myRole is not null && !done) blocked = MilestoneWindowPolicy.BlockedMessage(state, "xác nhận thực hiện");
            result.Add(new ExecutionItem(t.MaDeTai, t.TenDeTai, t.Group?.Name ?? "", t.Gvhd?.Name ?? "",
                passed.Where(p => p.MaDeTai == t.MaDeTai).Select(p => (DateTimeOffset?)p.ThoiGian).OrderByDescending(x => x).FirstOrDefault(),
                t.NgayCNDTXacNhan, t.NgayGVHDXacNhanThucHien, info?.Start, info?.Deadline,
                myRole, myRole is not null && !done && blocked is null, blocked, t.TrangThai));
        }
        // Đề tài còn chờ lên trước, đề tài đã bắt đầu xuống sau.
        return result.OrderBy(i => i.TrangThai == TrangThaiDeTai.ChoXacNhanThucHien ? 0 : 1)
            .ThenBy(i => i.NgayDeCuongDat ?? DateTimeOffset.MaxValue).ToArray();
    }

    private static string? MyRole(VaiTroHeThong role, int actor, int leaderId, int supervisorId) => role switch
    {
        VaiTroHeThong.SinhVien when leaderId == actor => "ChuNhiem",
        VaiTroHeThong.GiangVien when supervisorId == actor => "GVHD",
        _ => null
    };

    private static void RequireFaculty(VaiTroHeThong role)
    {
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw Problem(403, "Chỉ Khoa theo dõi và nhắc xác nhận thực hiện.");
    }

    // ----- Xác nhận -----

    public async Task<ExecutionConfirmResult> ConfirmAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var head = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDot, t.DaHuy, t.TrangThai }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (head.DaHuy || !OutlinePolicy.CanConfirmExecution(head.TrangThai))
            throw Problem(409, "Đề tài không ở bước chờ xác nhận thực hiện.");

        var leaderId = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
            .Select(g => g.MaTruongNhom).FirstOrDefaultAsync(ct);
        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct);
        var myRole = MyRole(role, actor, leaderId, supervisorId)
            ?? throw Problem(403, "Chỉ chủ nhiệm và giảng viên hướng dẫn của đề tài mới xác nhận thực hiện.");

        var state = await milestones.CheckAsync(head.MaDot, MilestoneCodes.ConfirmExecution, ct);
        if (MilestoneWindowPolicy.BlockedMessage(state, "xác nhận thực hiện") is { } blocked) throw Problem(409, blocked);

        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Khóa dòng đề tài: chủ nhiệm và GVHD bấm cùng lúc vẫn được xử lý lần lượt nên không bị kẹt ở trạng thái chờ.
        var topic = (await db.DeTais.FromSql($"SELECT * FROM detai WHERE madetai = {topicId} FOR UPDATE").ToListAsync(ct)).FirstOrDefault()
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (topic.DaHuy || !OutlinePolicy.CanConfirmExecution(topic.TrangThai))
            throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");

        if (myRole == "ChuNhiem")
        {
            if (topic.NgayCNDTXacNhan is not null) throw Problem(409, "Bạn đã xác nhận thực hiện đề tài này.");
            topic.NgayCNDTXacNhan = now;
        }
        else
        {
            if (topic.NgayGVHDXacNhanThucHien is not null) throw Problem(409, "Bạn đã xác nhận thực hiện đề tài này.");
            topic.NgayGVHDXacNhanThucHien = now;
        }
        var oldStatus = topic.TrangThai;
        var next = OutlinePolicy.StatusAfterExecutionConfirm(topic.NgayCNDTXacNhan is not null, topic.NgayGVHDXacNhanThucHien is not null);
        var started = next == TrangThaiDeTai.DangThucHien;
        topic.TrangThai = next;
        if (started) topic.KhoaTenDeTai = true;
        topic.NgayCapNhat = now;

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = HanhDongNhatKy.Approve,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriCu = JsonSerializer.Serialize(new { trangThai = oldStatus }, Json),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "XacNhanThucHien",
                payload = new { vaiTro = myRole, batDauThucHien = started, trangThai = next, muon = MilestoneWindowPolicy.IsLate(state) }
            }, Json),
            LyDo = $"XacNhanThucHien: {myRole}",
            ThoiGian = now
        });

        if (started) await NotifyStartedAsync(topic, leaderId, supervisorId, now, ct);
        else
        {
            var other = myRole == "ChuNhiem" ? supervisorId : leaderId;
            var who = myRole == "ChuNhiem" ? "Chủ nhiệm" : "Giảng viên hướng dẫn";
            if (other != 0)
                Add(other, "Đã có người xác nhận thực hiện đề tài",
                    $"{who} đã xác nhận thực hiện đề tài \"{topic.TenDeTai}\". Đến lượt bạn xác nhận.", topicId, now);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new ExecutionConfirmResult(topicId, next, started);
    }

    private async Task NotifyStartedAsync(DeTai topic, int leaderId, int supervisorId, DateTimeOffset now, CancellationToken ct)
    {
        var students = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topic.MaDeTai && !g.DaXoa)
            .SelectMany(g => g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao)
                .Select(m => m.MaSinhVien).Concat(new[] { g.MaTruongNhom })).Distinct().ToListAsync(ct);
        var faculty = await db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaKhoa && !u.DaXoa).Select(u => u.MaNguoiDung).ToListAsync(ct);
        foreach (var userId in students.Concat(new[] { supervisorId }).Concat(faculty).Where(id => id != 0).Distinct())
            Add(userId, "Đề tài bắt đầu thực hiện",
                $"Chủ nhiệm và giảng viên hướng dẫn đã xác nhận. Đề tài \"{topic.TenDeTai}\" chuyển sang giai đoạn thực hiện.", topic.MaDeTai, now);
    }

    // ----- Khoa nhắc -----

    public async Task<ExecutionRemindResult> RemindAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.Khoa) throw Problem(403, "Chỉ Khoa được nhắc xác nhận thực hiện.");
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.TenDeTai, t.TrangThai, t.DaHuy, t.NgayCNDTXacNhan, t.NgayGVHDXacNhanThucHien }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        if (topic.DaHuy || !OutlinePolicy.CanConfirmExecution(topic.TrangThai))
            throw Problem(409, "Đề tài không ở bước chờ xác nhận thực hiện.");

        var missing = new List<int>();
        if (topic.NgayCNDTXacNhan is null)
            missing.Add(await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai == topicId && !g.DaXoa)
                .Select(g => g.MaTruongNhom).FirstOrDefaultAsync(ct));
        if (topic.NgayGVHDXacNhanThucHien is null)
            missing.Add(await db.VaiTroGiangViens.AsNoTracking()
                .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
                .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct));
        missing = missing.Where(id => id != 0).ToList();
        if (missing.Count == 0) throw Problem(409, "Cả hai bên đã xác nhận, không cần nhắc.");

        // Chặn nhắc dồn dập: mỗi người chỉ được nhắc lại sau một khoảng nghỉ.
        var now = clock.GetUtcNow();
        var since = now - RemindCooldown;
        var recent = await db.ThongBaos.AsNoTracking().CountAsync(n => n.TieuDe == RemindTitle && n.MaDoiTuong == topicId &&
            missing.Contains(n.MaNguoiDung) && n.NgayTao > since, ct);
        if (recent > 0) throw Problem(409, $"Đã nhắc gần đây. Chỉ nhắc lại sau {(int)RemindCooldown.TotalHours} giờ.");

        foreach (var userId in missing)
            Add(userId, RemindTitle, $"Đề tài \"{topic.TenDeTai}\" đang chờ bạn xác nhận thực hiện. Vui lòng xác nhận sớm.", topicId, now);
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = HanhDongNhatKy.Update,
            LoaiThucThe = "DeTai",
            MaThucThe = topicId,
            GiaTriMoi = JsonSerializer.Serialize(new { eventCode = "NhacXacNhanThucHien", payload = new { soNguoi = missing.Count } }, Json),
            LyDo = "NhacXacNhanThucHien",
            ThoiGian = now
        });
        await db.SaveChangesAsync(ct);
        return new ExecutionRemindResult(missing.Count);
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
