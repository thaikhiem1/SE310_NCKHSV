using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.Registrations.Management;
using NckhManagement.Api.Models.DTOs.Registrations.Configuration;
using NckhManagement.Api.Models.DTOs.Registrations.Activation;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Registrations;

/// <summary>
/// Registration management. Locked configurations cannot be changed via these APIs.
/// Read endpoints project only task-specific DTOs; Entity objects are created only for writes.
/// </summary>
public sealed class RegistrationService(AppDbContext db)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string AdvisoryLock = "SELECT pg_advisory_xact_lock(3100404)";

    public async Task<(List<RegistrationListItem> Items, int Total)> ListAsync(
        int page, int pageSize, CancellationToken ct)
    {
        var query = db.DotDangKys.AsNoTracking().Where(c => !c.DaXoa);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(c => c.NgayTao).ThenByDescending(c => c.MaDot)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new RegistrationListItem(c.MaDot, c.TenDot, c.NgayBatDau,
                c.NgayKetThuc, c.TrangThai.ToString(), c.DaKhoaCauHinh,
                c.MaNguoiTao, c.NguoiTao.HoTen, c.NgayTao, c.NgayKichHoat, c.ThuTuKichHoat))
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<RegistrationListItem?> GetAsync(int id, CancellationToken ct) =>
        db.DotDangKys.AsNoTracking().Where(c => c.MaDot == id && !c.DaXoa)
            .Select(c => new RegistrationListItem(c.MaDot, c.TenDot, c.NgayBatDau,
                c.NgayKetThuc, c.TrangThai.ToString(), c.DaKhoaCauHinh,
                c.MaNguoiTao, c.NguoiTao.HoTen, c.NgayTao, c.NgayKichHoat, c.ThuTuKichHoat))
            .SingleOrDefaultAsync(ct);

    public async Task<RegistrationListItem> CreateAsync(CreateRegistrationRequest request, int actor, CancellationToken ct)
    {
        CheckRegistrationDates(request.TenDot, request.NgayBatDau, request.NgayKetThuc);
        var now = DateTimeOffset.UtcNow;
        var registration = new DotDangKy
        {
            TenDot = request.TenDot.Trim(),
            NgayBatDau = request.NgayBatDau.ToUniversalTime(),
            NgayKetThuc = request.NgayKetThuc.ToUniversalTime(),
            TrangThai = TrangThaiDotDangKy.Nhap,
            DaKhoaCauHinh = false,
            DaXoa = false,
            MaNguoiTao = actor,
            NgayTao = now
        };
        await using var tx = await StartLockedTransactionAsync(ct);
        db.DotDangKys.Add(registration);
        await db.SaveChangesAsync(ct);
        WriteAudit(actor, registration.MaDot, "TaoDot", null, new { registration.TenDot });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (await GetAsync(registration.MaDot, ct))!;
    }

    public async Task<RegistrationListItem> UpdateAsync(int id, UpdateRegistrationRequest request, int actor, CancellationToken ct)
    {
        CheckRegistrationDates(request.TenDot, request.NgayBatDau, request.NgayKetThuc);
        await using var tx = await StartLockedTransactionAsync(ct);
        await RequireDraftAsync(id, ct);
        var updated = await db.DotDangKys.Where(x => x.MaDot == id && x.TrangThai == TrangThaiDotDangKy.Nhap && !x.DaKhoaCauHinh && !x.DaXoa)
            .ExecuteUpdateAsync(x => x.SetProperty(y => y.TenDot, request.TenDot.Trim())
                .SetProperty(y => y.NgayBatDau, request.NgayBatDau.ToUniversalTime())
                .SetProperty(y => y.NgayKetThuc, request.NgayKetThuc.ToUniversalTime()), ct);
        if (updated != 1) throw new RegistrationProblem(409, "Thông tin đợt đã thay đổi và không thể tiếp tục chỉnh sửa.");
        WriteAudit(actor, id, "SuaDot", null, new { request.TenDot, request.NgayBatDau, request.NgayKetThuc });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (await GetAsync(id, ct))!;
    }

    public async Task DeleteDraftAsync(int id, int actor, CancellationToken ct)
    {
        await using var tx = await StartLockedTransactionAsync(ct);
        await RequireDraftAsync(id, ct);
        // Once a registration has dependent business records, it may not be soft-deleted.
        if (await db.DeTais.AnyAsync(x => x.MaDot == id, ct) ||
            await db.NhomSinhViens.AnyAsync(x => x.MaDot == id, ct) ||
            await db.HoiDongs.AnyAsync(x => x.MaDot == id, ct) ||
            await db.YeuCaus.AnyAsync(x => x.MaDot == id, ct) ||
            await db.CamDangKys.AnyAsync(x => x.MaDotPhatSinh == id || x.MaDotBatDau == id, ct) ||
            await db.LichSuCauHinhDots.AnyAsync(x => x.MaDot == id, ct) ||
            await db.CauHinhDots.AnyAsync(x => x.MaDot == id, ct) ||
            await db.MocThoiGians.AnyAsync(x => x.MaDot == id, ct) ||
            await db.TieuChiRubrics.AnyAsync(x => x.MaDot == id, ct))
            throw new RegistrationProblem(409, "Không thể xóa đợt đã có dữ liệu nghiệp vụ liên quan.");

        var updated = await db.DotDangKys.Where(x => x.MaDot == id && x.TrangThai == TrangThaiDotDangKy.Nhap && !x.DaXoa && !x.DaKhoaCauHinh)
            .ExecuteUpdateAsync(x => x.SetProperty(c => c.DaXoa, true), ct);
        if (updated != 1) throw new RegistrationProblem(409, "Không thể xóa đợt ở trạng thái hiện tại.");
        WriteAudit(actor, id, "XoaMemDot", null, new { DaXoa = true });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<RegistrationWizardView> GetWizardAsync(int id, CancellationToken ct)
    {
        var basic = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == id && !x.DaXoa)
            .Select(x => new { x.DuLieuWizardNhap, x.DaKhoaCauHinh, x.TrangThai })
            .SingleOrDefaultAsync(ct) ?? throw new RegistrationProblem(404, "Không tìm thấy đợt.");
        if (!string.IsNullOrWhiteSpace(basic.DuLieuWizardNhap))
            return new RegistrationWizardView(ParseDraft(basic.DuLieuWizardNhap), basic.DaKhoaCauHinh, basic.TrangThai.ToString());

        var rule = await db.CauHinhDots.AsNoTracking().Where(x => x.MaDot == id)
            .Select(x => new
            {
                Rules = new RegistrationRules(x.SoTVToiThieu, x.SoTVToiDa, x.DieuKienTinChi,
                    x.SoDeTaiToiDaGVHD, x.NguongTrungLapCanhBao, x.NguongTrungLapChan,
                    x.SoLanNopLaiBaoCao, x.SoVongSuaDeCuong, x.SoTVHoiDongToiThieu,
                    x.NguongChenhLechDiem, x.SoLanBaoVeLaiToiDa, x.SoLanGiaHanHoSo, x.SoDotCamDangKy),
                x.TrongSoGVHD,
                x.TrongSoGVPB,
                x.TrongSoHoiDong,
                x.DiemDat,
                x.ThangXepLoai,
                x.DanhMucHoSoBatBuoc,
                x.BatBaoCaoGiuaKy
            }).SingleOrDefaultAsync(ct);
        if (rule is null) return new RegistrationWizardView(null, basic.DaKhoaCauHinh, basic.TrangThai.ToString());
        var moc = await db.MocThoiGians.AsNoTracking().Where(x => x.MaDot == id)
            .OrderBy(x => x.MaMoc)
            .Select(x => new RegistrationMilestone(x.LoaiMoc, x.ThoiGianBatDau, x.HanChot, x.BatBuoc)).ToListAsync(ct);
        // Missing optional deadlines were not persisted, because MOCTHOIGIAN.HanChot
        // is non-nullable. Reconstruct them as unchecked in the read-only wizard.
        var mocByCode = moc.ToDictionary(x => x.LoaiMoc, StringComparer.Ordinal);
        moc = RegistrationWizardValidator.Milestones.Keys
            .Where(code => code != "BaoCaoGiuaKy" || rule.BatBaoCaoGiuaKy)
            .Select(code => mocByCode.TryGetValue(code, out var item) ? item :
                new RegistrationMilestone(code, null, null, false)).ToList();
        var rubric = await db.TieuChiRubrics.AsNoTracking().Where(x => x.MaDot == id)
            .OrderBy(x => x.ThuTu)
            .Select(x => new RegistrationRubric(x.ThuTu, x.TrongSo, x.NguongDiemLiet)).ToListAsync(ct);
        var data = new RegistrationWizardRequest(moc, rule.Rules,
            new RegistrationScoring(rule.TrongSoGVHD, rule.TrongSoGVPB, rule.TrongSoHoiDong, rule.DiemDat,
                rubric, JsonSerializer.Deserialize<List<RegistrationGradeBand>>(rule.ThangXepLoai, Json)),
            new RegistrationModules(rule.BatBaoCaoGiuaKy,
                JsonSerializer.Deserialize<List<string>>(rule.DanhMucHoSoBatBuoc, Json)));
        return new RegistrationWizardView(data, basic.DaKhoaCauHinh, basic.TrangThai.ToString());
    }

    public async Task SaveWizardAsync(int id, RegistrationWizardRequest wizard, int actor, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(wizard, Json);
        if (payload.Length > 131072) throw new RegistrationProblem(422, "Dữ liệu cấu hình vượt quá dung lượng cho phép (128 KB).");
        await using var tx = await StartLockedTransactionAsync(ct);
        await RequireDraftAsync(id, ct);
        var updated = await db.DotDangKys.Where(x => x.MaDot == id && !x.DaXoa && !x.DaKhoaCauHinh && x.TrangThai == TrangThaiDotDangKy.Nhap)
            .ExecuteUpdateAsync(x => x.SetProperty(c => c.DuLieuWizardNhap, payload), ct);
        if (updated != 1) throw new RegistrationProblem(409, "Đợt không còn cho phép lưu cấu hình.");
        WriteAudit(actor, id, "LuuNhapCauHinh", null, new { Draft = true });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<RegistrationValidationResult> ValidateAsync(int id, CancellationToken ct)
    {
        var registration = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == id && !x.DaXoa)
            .Select(x => new { x.NgayBatDau, x.NgayKetThuc, x.DuLieuWizardNhap, x.TrangThai, x.DaKhoaCauHinh })
            .SingleOrDefaultAsync(ct) ?? throw new RegistrationProblem(404, "Không tìm thấy đợt.");
        if (registration.TrangThai != TrangThaiDotDangKy.Nhap || registration.DaKhoaCauHinh)
            throw new RegistrationProblem(409, "Chỉ có thể kiểm tra cấu hình trước khi kích hoạt đợt.");
        return RegistrationWizardValidator.Validate(ParseDraft(registration.DuLieuWizardNhap), registration.NgayBatDau, registration.NgayKetThuc);
    }

    public async Task<RegistrationActivationResult> ActivateAsync(int id, int actor, CancellationToken ct)
    {
        await using var tx = await StartLockedTransactionAsync(ct);
        var period = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == id && !x.DaXoa)
            .Select(x => new { x.TrangThai, x.DaKhoaCauHinh, x.NgayBatDau, x.NgayKetThuc, x.DuLieuWizardNhap })
            .SingleOrDefaultAsync(ct) ?? throw new RegistrationProblem(404, "Không tìm thấy đợt.");
        if (period.TrangThai != TrangThaiDotDangKy.Nhap || period.DaKhoaCauHinh)
            throw new RegistrationProblem(409, "Đợt đã kích hoạt/khóa hoặc kết thúc. Không thể kích hoạt lại.");
        if (await db.DotDangKys.AnyAsync(x => x.TrangThai == TrangThaiDotDangKy.DaKichHoat && !x.DaXoa, ct))
            throw new RegistrationProblem(409, "Đang có một đợt hoạt động. Phải kết thúc đợt đó trước.");
        if (await db.CauHinhDots.AnyAsync(x => x.MaDot == id, ct) ||
            await db.MocThoiGians.AnyAsync(x => x.MaDot == id, ct) ||
            await db.TieuChiRubrics.AnyAsync(x => x.MaDot == id, ct))
            throw new RegistrationProblem(409, "Đợt đã có cấu hình được ghi nhận; cần kiểm tra dữ liệu trước khi kích hoạt.");

        var wizard = ParseDraft(period.DuLieuWizardNhap);
        var result = RegistrationWizardValidator.Validate(wizard, period.NgayBatDau, period.NgayKetThuc);
        if (!result.HopLe) throw new RegistrationProblem(422, "Cấu hình chưa hợp lệ.", result.Loi);
        var now = DateTimeOffset.UtcNow;
        var lastSequence = await db.DotDangKys.MaxAsync(x => (int?)x.ThuTuKichHoat, ct) ?? 0;
        if (lastSequence >= int.MaxValue) throw new RegistrationProblem(409, "Đã hết dải thứ tự kích hoạt.");
        var nextSequence = lastSequence + 1;
        var w = wizard!;
        var r = w.QuyTac!;
        var s = w.ChamDiem!;
        var m = w.Module!;

        db.CauHinhDots.Add(new CauHinhDot
        {
            MaDot = id,
            SoTVToiThieu = r.SoTVToiThieu!.Value,
            SoTVToiDa = r.SoTVToiDa!.Value,
            DieuKienTinChi = r.DieuKienTinChi!.Value,
            SoDeTaiToiDaGVHD = r.SoDeTaiToiDaGVHD!.Value,
            NguongTrungLapCanhBao = r.NguongTrungLapCanhBao!.Value,
            NguongTrungLapChan = r.NguongTrungLapChan!.Value,
            SoLanNopLaiBaoCao = r.SoLanNopLaiBaoCao!.Value,
            SoVongSuaDeCuong = r.SoVongSuaDeCuong!.Value,
            SoTVHoiDongToiThieu = r.SoTVHoiDongToiThieu!.Value,
            NguongChenhLechDiem = r.NguongChenhLechDiem!.Value,
            SoLanBaoVeLaiToiDa = r.SoLanBaoVeLaiToiDa!.Value,
            SoLanGiaHanHoSo = r.SoLanGiaHanHoSo!.Value,
            SoDotCamDangKy = r.SoDotCamDangKy!.Value,
            BatBaoCaoGiuaKy = m.BatBaoCaoGiuaKy!.Value,
            ChoPhepBoQuaBuocKanban = false,
            TrongSoGVHD = s.TrongSoGVHD!.Value,
            TrongSoGVPB = s.TrongSoGVPB!.Value,
            TrongSoHoiDong = s.TrongSoHoiDong!.Value,
            DiemDat = s.DiemDat!.Value,
            ThangXepLoai = JsonSerializer.Serialize(s.ThangXepLoai, Json),
            DanhMucHoSoBatBuoc = JsonSerializer.Serialize(m.DanhMucHoSoBatBuoc, Json),
            NgayTao = now
        });
        // Optional unscheduled milestones are drafts only: persisted HanChot is NOT NULL.
        db.MocThoiGians.AddRange(w.MocThoiGian!.Where(x => x.HanChot.HasValue).Select(x => new MocThoiGian
        {
            MaDot = id,
            LoaiMoc = x.LoaiMoc,
            TenMoc = RegistrationWizardValidator.Milestones[x.LoaiMoc],
            ThoiGianBatDau = x.ThoiGianBatDau?.ToUniversalTime(),
            HanChot = x.HanChot!.Value.ToUniversalTime(),
            BatBuoc = x.BatBuoc
        }));
        db.TieuChiRubrics.AddRange(s.Rubric!.Select(x => new TieuChiRubric
        {
            MaDot = id,
            ThuTu = x.ThuTu,
            TenTieuChi = RegistrationWizardValidator.RubricNames[x.ThuTu],
            TrongSo = x.TrongSo!.Value,
            NguongDiemLiet = x.NguongDiemLiet
        }));
        await db.SaveChangesAsync(ct);

        var updated = await db.DotDangKys.Where(x => x.MaDot == id && x.TrangThai == TrangThaiDotDangKy.Nhap && !x.DaXoa && !x.DaKhoaCauHinh)
            .ExecuteUpdateAsync(x => x.SetProperty(y => y.TrangThai, TrangThaiDotDangKy.DaKichHoat)
                .SetProperty(y => y.DaKhoaCauHinh, true).SetProperty(y => y.ThuTuKichHoat, nextSequence)
                .SetProperty(y => y.NgayKichHoat, now)
                .SetProperty(y => y.DuLieuWizardNhap, (string?)null), ct);
        if (updated != 1) throw new RegistrationProblem(409, "Đợt bị thay đổi đồng thời.");

        // Late finalized outcomes must not retroactively ban a registration already active.
        // Only waiting orders from another registration created *before* this activation qualify.
        var bans = await db.CamDangKys.AsNoTracking()
            .Where(x => x.TrangThai == TrangThaiCamDangKy.ChoHieuLuc && x.MaDotBatDau == null &&
                        x.MaDotPhatSinh != id && x.NgayTao < now && x.SoDotBiCam >= 1 &&
                        x.DotPhatSinh.ThuTuKichHoat != null && x.DotPhatSinh.ThuTuKichHoat < nextSequence &&
                        x.NghiemThu.NgayChot != null && x.NghiemThu.KetQua == KetQuaNghiemThu.KhongDat &&
                        x.NghiemThu.MaDeTai == x.MaDeTai && x.DeTai.MaDot == x.MaDotPhatSinh &&
                        x.SinhVien.VaiTroHeThong == VaiTroHeThong.SinhVien && !x.SinhVien.DaXoa)
            .Select(x => x.MaCam).ToListAsync(ct);
        var applied = 0;
        if (bans.Count > 0)
            applied = await db.CamDangKys.Where(x => bans.Contains(x.MaCam) && x.TrangThai == TrangThaiCamDangKy.ChoHieuLuc && x.MaDotBatDau == null)
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.MaDotBatDau, id)
                    .SetProperty(y => y.TrangThai, TrangThaiCamDangKy.DangHieuLuc), ct);

        WriteAudit(actor, id, "KichHoatDot", new { TrangThai = "Nhap" },
            new { TrangThai = "DaKichHoat", ThuTuKichHoat = nextSequence, DaKhoaCauHinh = true, SoLenhCam = applied });
        await QueueAdminNotificationAsync(id, actor, $"Đợt đã kích hoạt: #{id}",
            $"Đợt #{id} đã khóa cấu hình và kích hoạt (thứ tự {nextSequence}).", now, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new RegistrationActivationResult(id, "DaKichHoat", true, nextSequence, now, applied);
    }

    public async Task CloseAsync(int id, int actor, CancellationToken ct)
    {
        await using var tx = await StartLockedTransactionAsync(ct);
        var period = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == id && !x.DaXoa)
            .Select(x => new { x.TrangThai, x.ThuTuKichHoat, x.NgayKetThuc })
            .SingleOrDefaultAsync(ct) ?? throw new RegistrationProblem(404, "Không tìm thấy đợt.");
        if (period.TrangThai != TrangThaiDotDangKy.DaKichHoat || !period.ThuTuKichHoat.HasValue)
            throw new RegistrationProblem(409, "Chỉ được kết thúc đợt đã kích hoạt.");
        var now = DateTimeOffset.UtcNow;
        if (now < period.NgayKetThuc)
            throw new RegistrationProblem(409, "Chưa đến ngày kết thúc vòng đời đợt.");
        // Completion/Archive owns the completion itself; UC04 only checks its finalized signals.
        var unfinished = await db.DeTais.AsNoTracking()
            .Where(t => t.MaDot == id && !t.DaHuy && !(
                (t.DaLuuTru && (t.TrangThai == TrangThaiDeTai.BiTuChoi || t.TrangThai == TrangThaiDeTai.Rut || t.TrangThai == TrangThaiDeTai.DeCuongKhongDat ||
                    t.TrangThai == TrangThaiDeTai.KhongDuDieuKienBaoVe)) ||
                (t.DaLuuTru && (t.TrangThai == TrangThaiDeTai.HoanTat || t.TrangThai == TrangThaiDeTai.LuuTru) &&
                    t.NghiemThus.Any(n => n.NgayChot != null && n.KetQua == KetQuaNghiemThu.Dat)) ||
                (t.TrangThai == TrangThaiDeTai.KhongDatNghiemThu && !t.DaLuuTru &&
                    t.NghiemThus.Any(n => n.NgayChot != null && n.KetQua == KetQuaNghiemThu.KhongDat))))
            .AnyAsync(ct);
        if (unfinished) throw new RegistrationProblem(409, "Còn đề tài chưa lưu trữ hoặc chưa chốt nghiệm thu.");

        var updated = await db.DotDangKys.Where(x => x.MaDot == id && x.TrangThai == TrangThaiDotDangKy.DaKichHoat)
            .ExecuteUpdateAsync(x => x.SetProperty(y => y.TrangThai, TrangThaiDotDangKy.KetThuc), ct);
        if (updated != 1) throw new RegistrationProblem(409, "Trạng thái đợt đã thay đổi.");

        var expiredIds = await (from ban in db.CamDangKys.AsNoTracking()
                                join first in db.DotDangKys.AsNoTracking() on ban.MaDotBatDau equals first.MaDot
                                where ban.TrangThai == TrangThaiCamDangKy.DangHieuLuc && first.ThuTuKichHoat != null &&
                                    first.ThuTuKichHoat.Value + ban.SoDotBiCam - 1 <= period.ThuTuKichHoat.Value
                                select ban.MaCam).ToListAsync(ct);
        if (expiredIds.Count > 0)
            await db.CamDangKys.Where(x => expiredIds.Contains(x.MaCam) && x.TrangThai == TrangThaiCamDangKy.DangHieuLuc)
                .ExecuteUpdateAsync(x => x.SetProperty(y => y.TrangThai, TrangThaiCamDangKy.HetHieuLuc), ct);
        WriteAudit(actor, id, "KetThucDot", new { TrangThai = "DaKichHoat" }, new { TrangThai = "KetThuc" });
        await QueueAdminNotificationAsync(id, actor, $"Đợt đã kết thúc: #{id}", $"Đợt #{id} đã kết thúc.", now, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task RequireDraftAsync(int id, CancellationToken ct)
    {
        var state = await db.DotDangKys.AsNoTracking().Where(x => x.MaDot == id && !x.DaXoa)
            .Select(x => new { x.TrangThai, x.DaKhoaCauHinh }).SingleOrDefaultAsync(ct);
        if (state is null) throw new RegistrationProblem(404, "Không tìm thấy đợt.");
        if (state.TrangThai != TrangThaiDotDangKy.Nhap || state.DaKhoaCauHinh)
            throw new RegistrationProblem(409, "Đợt đã khóa cấu hình hoặc không còn cho phép chỉnh sửa.");
    }

    private static RegistrationWizardRequest? ParseDraft(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<RegistrationWizardRequest>(json, Json); }
        catch (JsonException) { throw new RegistrationProblem(409, "Dữ liệu cấu hình không hợp lệ; vui lòng kiểm tra trước khi kích hoạt."); }
    }

    private static void CheckRegistrationDates(string title, DateTimeOffset start, DateTimeOffset end)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 150)
            errors["tenDot"] = ["Tên đợt bắt buộc và dài tối đa 150 ký tự."];
        if (start == default || end == default || start >= end)
            errors["ngayBatDau"] = ["Ngày bắt đầu phải trước ngày kết thúc."];
        if (errors.Count > 0) throw new RegistrationProblem(422, "Dữ liệu đợt không hợp lệ.", errors);
    }

    private async Task<IDbContextTransaction> StartLockedTransactionAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.Database.ExecuteSqlRawAsync(AdvisoryLock, ct);
        return tx;
    }

    private void WriteAudit(int actor, int id, string action, object? before, object? after)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaThucThe = id,
            LoaiThucThe = "DOTDANGKY",
            HanhDong = action switch
            {
                "TaoDot" => HanhDongNhatKy.Add,
                "XoaMemDot" => HanhDongNhatKy.Delete,
                "KichHoatDot" => HanhDongNhatKy.Lock,
                "SuaDot" or "LuuNhapCauHinh" or "KetThucDot" => HanhDongNhatKy.Update,
                _ => throw new InvalidOperationException("Unexpected registration audit action")
            },
            LyDo = $"Registration:{action}",
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after, Json),
            ThoiGian = DateTimeOffset.UtcNow
        });
    }

    private async Task QueueAdminNotificationAsync(int id, int actor, string title, string content,
        DateTimeOffset now, CancellationToken ct)
    {
        var adminIds = await db.NguoiDungs.AsNoTracking()
            .Where(x => x.VaiTroHeThong == VaiTroHeThong.Admin && !x.DaKhoa && !x.DaXoa)
            .Select(x => x.MaNguoiDung).ToListAsync(ct);
        db.ThongBaos.AddRange(adminIds.Select(adminId => new ThongBao
        {
            MaNguoiDung = adminId,
            LoaiThongBao = "TrangThaiDot",
            KenhGui = KenhGuiThongBao.TrongHeThong,
            TieuDe = title,
            NoiDung = content,
            LoaiDoiTuong = "DOTDANGKY",
            MaDoiTuong = id,
            TrangThaiGui = TrangThaiGuiThongBao.ChoGui,
            DaDoc = false,
            NgayTao = now
        }));
    }
}
