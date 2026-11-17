using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.ConfigChangeRequests;
using NckhManagement.Api.Models.DTOs.Registrations.Configuration;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.ConfigChangeRequests;

/// <summary>
/// Sửa cấu hình đợt đã khóa: Admin gửi yêu cầu kèm lý do, Khoa duyệt hoặc từ chối.
/// Khi duyệt, cấu hình (cauhinhdot, mocthoigian, tieuchirubric) được cập nhật, một phiên bản mới được
/// lưu ở lichsucauhinhdot và nhật ký được ghi trong cùng một giao dịch.
/// </summary>
public sealed class ConfigChangeRequestService(AppDbContext db, RegistrationService registrations)
{
    public const string LoaiYeuCau = "SUA_CAU_HINH_DOT";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string AdvisoryLock = "SELECT pg_advisory_xact_lock(3100404)";
    private const string DoiTuongYeuCau = "YEUCAU";
    private const string DoiTuongDot = "DOTDANGKY";

    public async Task<ConfigChangeList> ListAsync(
        TrangThaiYeuCau? status, int? maDot, int page, int pageSize, CancellationToken ct)
    {
        var scope = db.YeuCaus.AsNoTracking().Where(y => y.LoaiYeuCau == LoaiYeuCau);
        if (maDot is not null) scope = scope.Where(y => y.MaDot == maDot);

        var byStatus = await scope.GroupBy(y => y.TrangThai)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        int CountOf(TrangThaiYeuCau s) => byStatus.Where(x => x.Status == s).Sum(x => x.Count);
        var counts = new ConfigChangeCounts(CountOf(TrangThaiYeuCau.ChoDuyet), CountOf(TrangThaiYeuCau.DaDuyet),
            CountOf(TrangThaiYeuCau.TuChoi), byStatus.Sum(x => x.Count));

        var filtered = status is null ? scope : scope.Where(y => y.TrangThai == status);
        var total = await filtered.CountAsync(ct);

        // Yêu cầu chờ duyệt lên trước, trong mỗi nhóm mới nhất trước.
        var rows = await filtered
            .OrderBy(y => y.TrangThai == TrangThaiYeuCau.ChoDuyet ? 0 : 1)
            .ThenByDescending(y => y.NgayGui).ThenByDescending(y => y.MaYeuCau)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(y => new
            {
                y.MaYeuCau,
                MaDot = y.MaDot ?? 0,
                TenDot = y.DotDangKy!.TenDot,
                TenNguoiGui = y.NguoiGui.HoTen,
                y.TrangThai,
                y.NoiDungDeXuat,
                y.NgayGui
            })
            .ToListAsync(ct);

        var items = rows.Select(r => new ConfigChangeListItem(r.MaYeuCau, r.MaDot, r.TenDot, r.TenNguoiGui,
            r.TrangThai.ToString(), ParseEnvelope(r.NoiDungDeXuat).SoTruongThayDoi, r.NgayGui)).ToList();
        return new ConfigChangeList(items, total, page, pageSize, counts);
    }

    public async Task<ConfigChangeDetail> GetDetailAsync(int id, CancellationToken ct)
    {
        var request = await db.YeuCaus.AsNoTracking()
            .Include(y => y.DotDangKy).Include(y => y.NguoiGui).Include(y => y.NguoiDuyet)
            .SingleOrDefaultAsync(y => y.MaYeuCau == id && y.LoaiYeuCau == LoaiYeuCau, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy yêu cầu.");
        var envelope = ParseEnvelope(request.NoiDungDeXuat);
        var impact = request.TrangThai == TrangThaiYeuCau.ChoDuyet
            ? await ComputeImpactAsync(request.MaDot ?? 0, envelope, ct)
            : [];

        return new ConfigChangeDetail(request.MaYeuCau, request.MaDot ?? 0, request.DotDangKy?.TenDot ?? string.Empty,
            request.NguoiGui.HoTen, request.TrangThai.ToString(), request.LyDo,
            envelope.CauHinhTruoc, envelope.CauHinhDeXuat, impact, envelope.PhienBanCoSo, request.NgayGui,
            request.NgayDuyet, request.NguoiDuyet?.HoTen, request.GhiChuDuyet);
    }

    public async Task<ConfigChangeCreated> CreateAsync(
        CreateConfigChangeRequest request, int actor, string? ip, CancellationToken ct)
    {
        var reason = request.LyDo.Trim();
        if (reason.Length == 0)
            throw new RegistrationProblem(422, "Dữ liệu yêu cầu không hợp lệ.",
                new() { ["lyDo"] = ["Vui lòng nhập lý do chỉnh sửa."] });

        await using var tx = await StartLockedTransactionAsync(ct);
        var period = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == request.MaDot && !x.DaXoa)
            .Select(x => new { x.TrangThai, x.DaKhoaCauHinh, x.NgayBatDau, x.NgayKetThuc })
            .SingleOrDefaultAsync(ct) ?? throw new RegistrationProblem(404, "Không tìm thấy đợt.");
        if (period.TrangThai == TrangThaiDotDangKy.KetThuc)
            throw new RegistrationProblem(409, "Đợt đã kết thúc, không thể sửa cấu hình.");
        if (period.TrangThai != TrangThaiDotDangKy.DaKichHoat || !period.DaKhoaCauHinh)
            throw new RegistrationProblem(409, "Đợt chưa khóa cấu hình. Hãy chỉnh sửa trực tiếp trong bước cấu hình đợt.");
        if (await db.YeuCaus.AnyAsync(y => y.MaDot == request.MaDot && y.LoaiYeuCau == LoaiYeuCau &&
                                           y.TrangThai == TrangThaiYeuCau.ChoDuyet, ct))
            throw new RegistrationProblem(409, "Đợt này đang có yêu cầu chờ duyệt. Vui lòng chờ Khoa xử lý trước khi gửi yêu cầu mới.");

        var current = (await registrations.GetWizardAsync(request.MaDot, ct)).DuLieu
            ?? throw new RegistrationProblem(409, "Đợt chưa có cấu hình được ghi nhận.");
        var validation = RegistrationWizardValidator.Validate(request.DuLieuMoi, period.NgayBatDau, period.NgayKetThuc);
        if (!validation.HopLe) throw new RegistrationProblem(422, "Cấu hình chưa hợp lệ.", validation.Loi);
        var changes = ConfigChangeDiff.Compare(current, request.DuLieuMoi);
        if (changes.Count == 0) throw new RegistrationProblem(422, "Không có thay đổi nào so với cấu hình hiện tại.");

        var now = DateTimeOffset.UtcNow;
        var envelope = new ConfigChangeEnvelope(await CurrentVersionAsync(request.MaDot, ct), changes.Count,
            current, request.DuLieuMoi);
        var entity = new YeuCau
        {
            LoaiYeuCau = LoaiYeuCau,
            MaDot = request.MaDot,
            MaNguoiGui = actor,
            LyDo = reason,
            NoiDungDeXuat = JsonSerializer.Serialize(envelope, Json),
            TrangThai = TrangThaiYeuCau.ChoDuyet,
            NgayGui = now
        };
        db.YeuCaus.Add(entity);
        await db.SaveChangesAsync(ct);

        WriteAudit(actor, HanhDongNhatKy.Add, DoiTuongYeuCau, entity.MaYeuCau,
            ConfigChangeDiff.ToMap(changes, useNew: false), ConfigChangeDiff.ToMap(changes, useNew: true), reason, ip, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new ConfigChangeCreated(entity.MaYeuCau, now);
    }

    public async Task<ConfigChangeDetail> ApproveAsync(int id, string? note, int actor, string? ip, CancellationToken ct)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await using var tx = await StartLockedTransactionAsync(ct);
        var request = await RequirePendingAsync(id, ct);
        var maDot = request.MaDot ?? throw new RegistrationProblem(409, "Yêu cầu không gắn với đợt nào.");
        var envelope = ParseEnvelope(request.NoiDungDeXuat);

        var period = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == maDot && !x.DaXoa)
            .Select(x => new { x.TrangThai, x.DaKhoaCauHinh, x.NgayBatDau, x.NgayKetThuc })
            .SingleOrDefaultAsync(ct) ?? throw new RegistrationProblem(404, "Không tìm thấy đợt.");
        if (period.TrangThai != TrangThaiDotDangKy.DaKichHoat || !period.DaKhoaCauHinh)
            throw new RegistrationProblem(409, "Đợt đã kết thúc hoặc không còn ở trạng thái khóa cấu hình.");

        var version = await CurrentVersionAsync(maDot, ct);
        if (version != envelope.PhienBanCoSo)
            throw new RegistrationProblem(409, "Cấu hình đợt đã thay đổi kể từ khi gửi yêu cầu. Hãy từ chối và gửi lại yêu cầu mới.");
        var validation = RegistrationWizardValidator.Validate(envelope.CauHinhDeXuat, period.NgayBatDau, period.NgayKetThuc);
        if (!validation.HopLe) throw new RegistrationProblem(422, "Cấu hình đề xuất không còn hợp lệ.", validation.Loi);
        var current = (await registrations.GetWizardAsync(maDot, ct)).DuLieu
            ?? throw new RegistrationProblem(409, "Đợt chưa có cấu hình được ghi nhận.");
        var changes = ConfigChangeDiff.Compare(current, envelope.CauHinhDeXuat);
        if (changes.Count == 0)
            throw new RegistrationProblem(409, "Cấu hình hiện tại đã trùng với đề xuất; hãy từ chối yêu cầu này.");

        var now = DateTimeOffset.UtcNow;
        await ClaimAsync(id, TrangThaiYeuCau.DaDuyet, actor, note, now, ct);
        await ApplyAsync(maDot, envelope.CauHinhDeXuat, ct);
        db.LichSuCauHinhDots.Add(new LichSuCauHinhDot
        {
            MaDot = maDot,
            MaYeuCau = id,
            MaNguoiThayDoi = actor,
            PhienBan = version + 1,
            GiaTriCu = JsonSerializer.Serialize(current, Json),
            GiaTriMoi = JsonSerializer.Serialize(envelope.CauHinhDeXuat, Json),
            LyDo = request.LyDo,
            NgayThayDoi = now
        });
        WriteAudit(actor, HanhDongNhatKy.Approve, DoiTuongYeuCau, id,
            new { TrangThai = "ChoDuyet" }, new { TrangThai = "DaDuyet" }, note, ip, now);
        WriteAudit(actor, HanhDongNhatKy.Update, DoiTuongDot, maDot,
            ConfigChangeDiff.ToMap(changes, useNew: false), ConfigChangeDiff.ToMap(changes, useNew: true), request.LyDo, ip, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await GetDetailAsync(id, ct);
    }

    public async Task<ConfigChangeDetail> RejectAsync(int id, string? note, int actor, string? ip, CancellationToken ct)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is null)
            throw new RegistrationProblem(422, "Dữ liệu yêu cầu không hợp lệ.",
                new() { ["ghiChu"] = ["Vui lòng nhập lý do từ chối."] });

        await using var tx = await StartLockedTransactionAsync(ct);
        await RequirePendingAsync(id, ct);
        var now = DateTimeOffset.UtcNow;
        await ClaimAsync(id, TrangThaiYeuCau.TuChoi, actor, note, now, ct);
        WriteAudit(actor, HanhDongNhatKy.Reject, DoiTuongYeuCau, id,
            new { TrangThai = "ChoDuyet" }, new { TrangThai = "TuChoi" }, note, ip, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await GetDetailAsync(id, ct);
    }

    private async Task<YeuCau> RequirePendingAsync(int id, CancellationToken ct)
    {
        var request = await db.YeuCaus.AsNoTracking()
            .SingleOrDefaultAsync(y => y.MaYeuCau == id && y.LoaiYeuCau == LoaiYeuCau, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy yêu cầu.");
        if (request.TrangThai != TrangThaiYeuCau.ChoDuyet)
            throw new RegistrationProblem(409, "Yêu cầu đã được xử lý và không thể thay đổi.");
        return request;
    }

    /// <summary>Chuyển trạng thái có điều kiện: nếu hai người cùng bấm, chỉ một người được chấp nhận.</summary>
    private async Task ClaimAsync(int id, TrangThaiYeuCau next, int actor, string? note, DateTimeOffset now, CancellationToken ct)
    {
        var updated = await db.YeuCaus.Where(y => y.MaYeuCau == id && y.TrangThai == TrangThaiYeuCau.ChoDuyet)
            .ExecuteUpdateAsync(y => y.SetProperty(x => x.TrangThai, next)
                .SetProperty(x => x.MaNguoiDuyet, (int?)actor)
                .SetProperty(x => x.NgayDuyet, (DateTimeOffset?)now)
                .SetProperty(x => x.GhiChuDuyet, note), ct);
        if (updated != 1) throw new RegistrationProblem(409, "Yêu cầu vừa được xử lý bởi người khác. Vui lòng tải lại.");
    }

    /// <summary>Áp cấu hình mới lên 3 bảng cấu hình của đợt (cauhinhdot, mocthoigian, tieuchirubric).</summary>
    private async Task ApplyAsync(int maDot, RegistrationWizardRequest wizard, CancellationToken ct)
    {
        var config = await db.CauHinhDots.SingleOrDefaultAsync(x => x.MaDot == maDot, ct)
            ?? throw new RegistrationProblem(409, "Đợt chưa có cấu hình được ghi nhận.");
        var milestones = await db.MocThoiGians.Where(x => x.MaDot == maDot).ToListAsync(ct);
        var rubrics = await db.TieuChiRubrics.Where(x => x.MaDot == maDot).ToListAsync(ct);
        var r = wizard.QuyTac!;
        var s = wizard.ChamDiem!;
        var m = wizard.Module!;

        config.SoTVToiThieu = r.SoTVToiThieu!.Value; config.SoTVToiDa = r.SoTVToiDa!.Value;
        config.DieuKienTinChi = r.DieuKienTinChi!.Value; config.SoDeTaiToiDaGVHD = r.SoDeTaiToiDaGVHD!.Value;
        config.NguongTrungLapCanhBao = r.NguongTrungLapCanhBao!.Value; config.NguongTrungLapChan = r.NguongTrungLapChan!.Value;
        config.SoLanNopLaiBaoCao = r.SoLanNopLaiBaoCao!.Value; config.SoVongSuaDeCuong = r.SoVongSuaDeCuong!.Value;
        config.SoTVHoiDongToiThieu = r.SoTVHoiDongToiThieu!.Value; config.NguongChenhLechDiem = r.NguongChenhLechDiem!.Value;
        config.SoLanBaoVeLaiToiDa = r.SoLanBaoVeLaiToiDa!.Value; config.SoLanGiaHanHoSo = r.SoLanGiaHanHoSo!.Value;
        config.SoDotCamDangKy = r.SoDotCamDangKy!.Value; config.BatBaoCaoGiuaKy = m.BatBaoCaoGiuaKy!.Value;
        config.TrongSoGVHD = s.TrongSoGVHD!.Value; config.TrongSoGVPB = s.TrongSoGVPB!.Value;
        config.TrongSoHoiDong = s.TrongSoHoiDong!.Value; config.DiemDat = s.DiemDat!.Value;
        config.ThangXepLoai = JsonSerializer.Serialize(s.ThangXepLoai, Json);
        config.DanhMucHoSoBatBuoc = JsonSerializer.Serialize(m.DanhMucHoSoBatBuoc, Json);

        var proposedCodes = wizard.MocThoiGian!.Select(x => x.LoaiMoc).ToHashSet();
        foreach (var item in wizard.MocThoiGian!)
        {
            var existing = milestones.FirstOrDefault(x => x.LoaiMoc == item.LoaiMoc);
            if (existing is null)
            {
                db.MocThoiGians.Add(new MocThoiGian
                {
                    MaDot = maDot,
                    LoaiMoc = item.LoaiMoc,
                    TenMoc = RegistrationWizardValidator.Milestones[item.LoaiMoc],
                    ThoiGianBatDau = item.ThoiGianBatDau?.ToUniversalTime(),
                    HanChot = item.HanChot!.Value.ToUniversalTime(),
                    BatBuoc = item.BatBuoc
                });
                continue;
            }
            existing.ThoiGianBatDau = item.ThoiGianBatDau?.ToUniversalTime();
            existing.HanChot = item.HanChot!.Value.ToUniversalTime();
            existing.BatBuoc = item.BatBuoc;
        }
        foreach (var removed in milestones.Where(x => !proposedCodes.Contains(x.LoaiMoc)))
        {
            // Thông báo nhắc hạn đã gắn với mốc thì không được xóa mốc (khóa ngoại Restrict).
            if (await db.ThongBaos.AnyAsync(x => x.MaMoc == removed.MaMoc, ct))
                throw new RegistrationProblem(409, $"Không thể bỏ mốc {removed.TenMoc} vì đã có thông báo gắn với mốc này.");
            db.MocThoiGians.Remove(removed);
        }
        foreach (var item in s.Rubric!)
        {
            var existing = rubrics.FirstOrDefault(x => x.ThuTu == item.ThuTu);
            if (existing is null) continue;
            existing.TrongSo = item.TrongSo!.Value;
            existing.NguongDiemLiet = item.NguongDiemLiet;
        }
    }

    /// <summary>Tác động lên dữ liệu đang có, tính từ dữ liệu thật tại thời điểm xem (chỉ yêu cầu chờ duyệt).</summary>
    private async Task<List<string>> ComputeImpactAsync(int maDot, ConfigChangeEnvelope envelope, CancellationToken ct)
    {
        var notes = new List<string>();
        var before = envelope.CauHinhTruoc.QuyTac;
        var after = envelope.CauHinhDeXuat.QuyTac;
        var changes = ConfigChangeDiff.Compare(envelope.CauHinhTruoc, envelope.CauHinhDeXuat);

        if (after?.SoTVToiDa is { } max && max < (before?.SoTVToiDa ?? int.MaxValue))
        {
            var n = await db.NhomSinhViens.AsNoTracking().CountAsync(g => g.MaDot == maDot && !g.DaXoa &&
                (g.ThanhVienNhoms.Count(t => t.TrangThai == TrangThaiThanhVienNhom.DaVao) + (g.ThanhVienNhoms.Any(t => t.MaSinhVien == g.MaTruongNhom && t.TrangThai == TrangThaiThanhVienNhom.DaVao) ? 0 : 1)) > max, ct);
            if (n > 0) notes.Add($"{n} nhóm hiện có nhiều hơn {max} thành viên (mức tối đa mới).");
        }
        if (after?.SoTVToiThieu is { } min && min > (before?.SoTVToiThieu ?? 0))
        {
            var n = await db.NhomSinhViens.AsNoTracking().CountAsync(g => g.MaDot == maDot && !g.DaXoa &&
                (g.ThanhVienNhoms.Count(t => t.TrangThai == TrangThaiThanhVienNhom.DaVao) + (g.ThanhVienNhoms.Any(t => t.MaSinhVien == g.MaTruongNhom && t.TrangThai == TrangThaiThanhVienNhom.DaVao) ? 0 : 1)) < min, ct);
            if (n > 0) notes.Add($"{n} nhóm hiện có ít hơn {min} thành viên (mức tối thiểu mới).");
        }
        if (after?.SoDeTaiToiDaGVHD is { } limit && limit < (before?.SoDeTaiToiDaGVHD ?? int.MaxValue))
        {
            var n = await db.VaiTroGiangViens.AsNoTracking()
                .Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null && v.DeTai.MaDot == maDot)
                .GroupBy(v => v.MaGiangVien).Where(g => g.Count() > limit).CountAsync(ct);
            if (n > 0) notes.Add($"{n} giảng viên đang hướng dẫn nhiều hơn {limit} đề tài (mức tối đa mới).");
        }

        var changedCodes = changes.Where(c => c.Key.StartsWith("mocThoiGian.")).Select(c => c.Key.Split('.')[1]).Distinct().ToList();
        if (changedCodes.Count > 0)
        {
            var pending = await db.ThongBaos.AsNoTracking().CountAsync(t => t.TrangThaiGui == TrangThaiGuiThongBao.ChoGui &&
                t.MaMoc != null && db.MocThoiGians.Any(m => m.MaMoc == t.MaMoc && m.MaDot == maDot && changedCodes.Contains(m.LoaiMoc)), ct);
            if (pending > 0) notes.Add($"{pending} thông báo nhắc hạn đang chờ gửi gắn với các mốc bị đổi.");
        }
        if (changes.Any(c => c.Key.StartsWith("chamDiem.")))
        {
            var scored = await db.DeTais.AsNoTracking().CountAsync(t => t.MaDot == maDot && t.DiemTong != null, ct);
            if (scored > 0) notes.Add($"{scored} đề tài đã có điểm tổng; thay đổi trọng số hoặc thang điểm có thể ảnh hưởng kết quả.");
        }
        return notes;
    }

    private async Task<int> CurrentVersionAsync(int maDot, CancellationToken ct) =>
        await db.LichSuCauHinhDots.Where(h => h.MaDot == maDot).MaxAsync(h => (int?)h.PhienBan, ct) ?? 0;

    private static ConfigChangeEnvelope ParseEnvelope(string? json)
    {
        try
        {
            return string.IsNullOrWhiteSpace(json) ? throw new JsonException()
                : JsonSerializer.Deserialize<ConfigChangeEnvelope>(json, Json) ?? throw new JsonException();
        }
        catch (JsonException)
        {
            throw new RegistrationProblem(409, "Dữ liệu yêu cầu không hợp lệ; vui lòng liên hệ quản trị viên.");
        }
    }

    private async Task<IDbContextTransaction> StartLockedTransactionAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlRawAsync(AdvisoryLock, ct);
        return tx;
    }

    private void WriteAudit(int actor, string action, string entityType, long entityId,
        object? before, object? after, string? reason, string? ip, DateTimeOffset at)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            HanhDong = action,
            LoaiThucThe = entityType,
            MaThucThe = entityId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after, Json),
            LyDo = reason,
            DiaChiIP = ip,
            ThoiGian = at
        });
    }
}
