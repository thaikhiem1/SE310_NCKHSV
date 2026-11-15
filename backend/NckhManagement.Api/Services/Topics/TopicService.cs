using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Models.DTOs.Topics;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.DuplicateChecks;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Topics;

public sealed class TopicService(AppDbContext db, TimeProvider clock, IDuplicateCheckService duplicates)
{
    private const string MilestoneCode = "DangKyDeTai";
    private const string EntityType = "DETAI";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ----- Giảng viên -----

    public async Task<TopicDetail> CreateAsync(CreateTopicRequest request, int actor, string? ip, CancellationToken ct)
    {
        var errors = TopicValidator.Validate(request.TenDeTai, request.MoTa, request.MucTieu);
        if (errors.Count > 0) throw new RegistrationProblem(422, "Dữ liệu đề tài không hợp lệ.", errors);

        var period = await db.DotDangKys.AsNoTracking().FirstOrDefaultAsync(p => p.MaDot == request.MaDot && !p.DaXoa, ct)
            ?? throw new RegistrationProblem(422, "Đợt không tồn tại.",
                new() { ["maDot"] = ["Đợt không tồn tại."] });
        await EnsureWindowOpenAsync(period, ct);

        var title = request.TenDeTai!.Trim();
        var description = request.MoTa!.Trim();
        var objective = request.MucTieu!.Trim();

        // Kiểm tra trùng lặp trước khi mở giao dịch ghi: bị chặn hoặc thiếu giải trình thì 422 và chưa ghi gì.
        var duplicate = await duplicates.CheckAsync(new DuplicateCheckInput(
            period.MaDot, title, description, objective, null, nameof(NguonDeXuat.GV_DeXuat)), ct);
        duplicates.Enforce(duplicate, request.GiaiTrinh);

        var now = clock.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var topic = new DeTai
        {
            MaDot = period.MaDot,
            TenDeTai = title,
            MoTa = description,
            MucTieu = objective,
            NguonDeXuat = NguonDeXuat.GV_DeXuat,
            MaNguoiTao = actor,
            TrangThai = TrangThaiDeTai.GVDang,
            NgayTao = now,
            NgayCapNhat = now
        };
        db.DeTais.Add(topic);
        await db.SaveChangesAsync(ct);

        db.VaiTroGiangViens.Add(new VaiTroGiangVien
        {
            MaDeTai = topic.MaDeTai,
            MaGiangVien = actor,
            LoaiVaiTro = LoaiVaiTroGiangVien.GVHD,
            GiaiDoanPhanCong = GiaiDoanPhanCong.HuongDan,
            MaNguoiPhanCong = actor,
            NgayPhanCong = now
        });
        var columns = duplicates.ToVersionColumns(duplicate, request.GiaiTrinh);
        db.PhienBanDeTais.Add(new PhienBanDeTai
        {
            MaDeTai = topic.MaDeTai,
            SoPhienBan = 1,
            TenDeTai = title,
            MoTa = description,
            MucTieu = objective,
            MaNguoiSua = actor,
            NgaySua = now,
            TyLeTrungLapCaoNhat = columns.TyLeTrungLapCaoNhat,
            GiaiTrinhTrungLap = columns.GiaiTrinhTrungLap,
            ChiTietTrungLap = columns.ChiTietTrungLap
        });
        WriteAudit(actor, HanhDongNhatKy.Add, topic.MaDeTai, null, Snapshot(topic), ip, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetOwnDetailAsync(topic.MaDeTai, actor, ct);
    }

    public async Task<TopicDetail> UpdateAsync(int id, UpdateTopicRequest request, int actor, string? ip, CancellationToken ct)
    {
        var errors = TopicValidator.Validate(request.TenDeTai, request.MoTa, request.MucTieu);
        if (errors.Count > 0) throw new RegistrationProblem(422, "Dữ liệu đề tài không hợp lệ.", errors);

        var before = await LoadEditableAsync(id, actor, ct);
        var title = request.TenDeTai!.Trim();
        var description = request.MoTa!.Trim();
        var objective = request.MucTieu!.Trim();
        var now = clock.GetUtcNow();

        // Chỉ kiểm tra trùng và tạo phiên bản mới khi nội dung thật sự đổi.
        var contentChanged = before.TenDeTai != title || before.MoTa != description || before.MucTieu != objective;
        DuplicateCheckResult? duplicate = null;
        if (contentChanged)
        {
            duplicate = await duplicates.CheckAsync(new DuplicateCheckInput(
                before.MaDot, title, description, objective, id, nameof(NguonDeXuat.GV_DeXuat)), ct);
            duplicates.Enforce(duplicate, request.GiaiTrinh);
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.DeTais
            .Where(t => t.MaDeTai == id && t.MaNguoiTao == actor && !t.DaHuy
                && !db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa))
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.TenDeTai, title)
                .SetProperty(t => t.MoTa, description)
                .SetProperty(t => t.MucTieu, objective)
                .SetProperty(t => t.NgayCapNhat, now), ct);
        if (rows == 0) throw new RegistrationProblem(409, "Đề tài đã có nhóm đăng ký hoặc đã thay đổi. Vui lòng tải lại.");

        if (duplicate is not null)
            await AddVersionAsync(id, actor, before, title, description, objective, duplicate, request.GiaiTrinh, now, ct);

        var after = before with
        {
            TenDeTai = title, MoTa = description, MucTieu = objective
        };
        WriteAudit(actor, HanhDongNhatKy.Update, id, before, after, ip, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetOwnDetailAsync(id, actor, ct);
    }

    public async Task<TopicDetail> CancelAsync(int id, int actor, string? ip, CancellationToken ct)
    {
        var before = await LoadEditableAsync(id, actor, ct);
        var now = clock.GetUtcNow();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.DeTais
            .Where(t => t.MaDeTai == id && t.MaNguoiTao == actor && !t.DaHuy
                && !db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa))
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.DaHuy, true)
                .SetProperty(t => t.NgayHuy, now)
                .SetProperty(t => t.NgayCapNhat, now), ct);
        if (rows == 0) throw new RegistrationProblem(409, "Đề tài đã có nhóm đăng ký hoặc đã thay đổi. Vui lòng tải lại.");

        WriteAudit(actor, HanhDongNhatKy.Cancel, id, before, before with { DaHuy = true }, ip, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetOwnDetailAsync(id, actor, ct);
    }

    public async Task<PagedResult<TopicListItem>> GetMineAsync(MyTopicsQuery q, int actor, CancellationToken ct)
    {
        var query = db.DeTais.AsNoTracking()
            .Where(t => t.NguonDeXuat == NguonDeXuat.GV_DeXuat && t.MaNguoiTao == actor);
        if (q.MaDot is { } dot) query = query.Where(t => t.MaDot == dot);
        if (q.TrangThai is { } status) query = query.Where(t => t.TrangThai == status);
        if (q.DaHuy is { } cancelled) query = query.Where(t => t.DaHuy == cancelled);
        if (q.CoNhom is { } hasGroup)
            query = query.Where(t => db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa) == hasGroup);
        query = ApplyKeyword(query, q.Keyword);
        return await PageAsync(query, q.Page, q.PageSize, ct);
    }

    public async Task<TopicDetail> GetOwnDetailAsync(int id, int actor, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == id)
            .Select(ToDetail()).FirstOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy đề tài.");
        var owner = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == id).Select(t => t.MaNguoiTao).FirstAsync(ct);
        if (owner != actor) throw new RegistrationProblem(403, "Bạn không có quyền xem đề tài này.");
        return topic;
    }

    // ----- Sinh viên -----

    public async Task<PagedResult<TopicListItem>> GetCatalogueAsync(TopicCatalogueQuery q, CancellationToken ct)
    {
        var query = Catalogue();
        if (q.MaDot is { } dot) query = query.Where(t => t.MaDot == dot);
        if (q.MaGiangVien is { } lecturer)
            query = query.Where(t => db.VaiTroGiangViens.Any(v => v.MaDeTai == t.MaDeTai
                && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null && v.MaGiangVien == lecturer));
        if (q.TrangThai is { } status)
        {
            var wantGroup = status == TrangThaiNhomLoc.DaCoNhom;
            query = query.Where(t => db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa) == wantGroup);
        }
        query = ApplyKeyword(query, q.Keyword);
        return await PageAsync(query, q.Page, q.PageSize, ct);
    }

    public async Task<TopicDetail> GetCatalogueDetailAsync(int id, CancellationToken ct) =>
        await Catalogue().Where(t => t.MaDeTai == id).Select(ToDetail()).FirstOrDefaultAsync(ct)
        ?? throw new RegistrationProblem(404, "Không tìm thấy đề tài.");

    public async Task<IReadOnlyList<TopicSupervisor>> GetCatalogueLecturersAsync(CancellationToken ct) =>
        await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null
                && v.DeTai.NguonDeXuat == NguonDeXuat.GV_DeXuat && !v.DeTai.DaHuy
                && (v.DeTai.TrangThai == TrangThaiDeTai.GVDang
                    || v.DeTai.TrangThai == TrangThaiDeTai.ChoGVHD
                    || v.DeTai.TrangThai == TrangThaiDeTai.ChoKhoa
                    || v.DeTai.TrangThai == "ChoKhoaDuyet"
                    || v.DeTai.TrangThai == "KhoaYeuCauSua"
                    || v.DeTai.TrangThai == "DaDuyet"
                    || v.DeTai.TrangThai == TrangThaiDeTai.ChoNopDeCuong))
            .Select(v => new { v.MaGiangVien, v.GiangVien.HoTen })
            .Distinct().OrderBy(l => l.HoTen)
            .Select(l => new TopicSupervisor(l.MaGiangVien, l.HoTen))
            .ToListAsync(ct);

    // ----- Helpers -----

    /// <summary>
    /// Thêm một phiên bản đề tài kèm kết quả kiểm tra trùng. Đề tài đăng trước khi có lịch sử phiên bản
    /// được ghi lại nội dung cũ thành phiên bản 1 để không mất lịch sử.
    /// </summary>
    private async Task AddVersionAsync(
        int topicId, int actor, TopicSnapshot before, string title, string description, string objective,
        DuplicateCheckResult duplicate, string? explanation, DateTimeOffset now, CancellationToken ct)
    {
        var latest = await db.PhienBanDeTais.Where(v => v.MaDeTai == topicId)
            .Select(v => (int?)v.SoPhienBan).MaxAsync(ct);
        if (latest is null)
        {
            var createdAt = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
                .Select(t => t.NgayTao).FirstAsync(ct);
            db.PhienBanDeTais.Add(new PhienBanDeTai
            {
                MaDeTai = topicId,
                SoPhienBan = 1,
                TenDeTai = before.TenDeTai,
                MoTa = before.MoTa,
                MucTieu = before.MucTieu,
                MaNguoiSua = actor,
                NgaySua = createdAt
            });
            latest = 1;
        }

        var columns = duplicates.ToVersionColumns(duplicate, explanation);
        db.PhienBanDeTais.Add(new PhienBanDeTai
        {
            MaDeTai = topicId,
            SoPhienBan = latest.Value + 1,
            TenDeTai = title,
            MoTa = description,
            MucTieu = objective,
            MaNguoiSua = actor,
            NgaySua = now,
            TyLeTrungLapCaoNhat = columns.TyLeTrungLapCaoNhat,
            GiaiTrinhTrungLap = columns.GiaiTrinhTrungLap,
            ChiTietTrungLap = columns.ChiTietTrungLap
        });
    }

    public async Task<IReadOnlyList<TopicPeriodOption>> GetPeriodsAsync(CancellationToken ct) =>
        await db.DotDangKys.AsNoTracking()
            .Where(p => !p.DaXoa && p.TrangThai != TrangThaiDotDangKy.Nhap)
            .OrderByDescending(p => p.NgayBatDau)
            .Select(p => new TopicPeriodOption(p.MaDot, p.TenDot, p.TrangThai == TrangThaiDotDangKy.DaKichHoat))
            .ToListAsync(ct);

    private IQueryable<DeTai> Catalogue() => db.DeTais.AsNoTracking()
        .Where(t => t.NguonDeXuat == NguonDeXuat.GV_DeXuat && !t.DaHuy && (t.TrangThai == TrangThaiDeTai.GVDang
            || t.TrangThai == TrangThaiDeTai.ChoGVHD
            || t.TrangThai == TrangThaiDeTai.ChoKhoa
            || t.TrangThai == "ChoKhoaDuyet"
            || t.TrangThai == "KhoaYeuCauSua"
            || t.TrangThai == "DaDuyet"
            || t.TrangThai == TrangThaiDeTai.ChoNopDeCuong));

    private static IQueryable<DeTai> ApplyKeyword(IQueryable<DeTai> query, string? keyword)
    {
        var text = keyword?.Trim();
        if (string.IsNullOrEmpty(text)) return query;
        var pattern = $"%{text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
        return query.Where(t => EF.Functions.ILike(t.TenDeTai, pattern)
            || (t.MoTa != null && EF.Functions.ILike(t.MoTa, pattern))
            || (t.MucTieu != null && EF.Functions.ILike(t.MucTieu, pattern)));
    }

    private async Task<PagedResult<TopicListItem>> PageAsync(IQueryable<DeTai> query, int page, int pageSize, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(t => t.NgayTao).ThenByDescending(t => t.MaDeTai)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ToListItem()).ToListAsync(ct);
        return new PagedResult<TopicListItem>(items, page, pageSize, total);
    }

    private System.Linq.Expressions.Expression<Func<DeTai, TopicListItem>> ToListItem() => t => new TopicListItem(
        t.MaDeTai, t.MaDot, t.TenDeTai,
        db.VaiTroGiangViens.Where(v => v.MaDeTai == t.MaDeTai && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => new TopicSupervisor(v.MaGiangVien, v.GiangVien.HoTen)).FirstOrDefault(),
        t.TrangThai, t.DaHuy,
        db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa));

    private System.Linq.Expressions.Expression<Func<DeTai, TopicDetail>> ToDetail() => t => new TopicDetail(
        t.MaDeTai, t.MaDot, t.TenDeTai,
        db.VaiTroGiangViens.Where(v => v.MaDeTai == t.MaDeTai && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => new TopicSupervisor(v.MaGiangVien, v.GiangVien.HoTen)).FirstOrDefault(),
        t.TrangThai, t.DaHuy,
        db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa),
        t.MoTa, t.MucTieu, t.NgayTao, t.NgayCapNhat);

    private sealed record TopicSnapshot(
        int MaDeTai, int MaDot, string TenDeTai, string? MoTa, string? MucTieu, string TrangThai, bool DaHuy);

    private static TopicSnapshot Snapshot(DeTai t) =>
        new(t.MaDeTai, t.MaDot, t.TenDeTai, t.MoTa, t.MucTieu, t.TrangThai, t.DaHuy);

    /// <summary>Kiểm tra tồn tại, chủ sở hữu, chưa hủy, chưa có nhóm và còn trong cửa sổ đăng.</summary>
    private async Task<TopicSnapshot> LoadEditableAsync(int id, int actor, CancellationToken ct)
    {
        var topic = await db.DeTais.AsNoTracking().FirstOrDefaultAsync(t => t.MaDeTai == id && t.NguonDeXuat == NguonDeXuat.GV_DeXuat, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy đề tài.");
        if (topic.MaNguoiTao != actor) throw new RegistrationProblem(403, "Bạn không có quyền thay đổi đề tài của giảng viên khác.");
        if (topic.DaHuy) throw new RegistrationProblem(409, "Đề tài đã bị hủy.");
        if (await db.NhomSinhViens.AnyAsync(g => g.MaDeTai == id && !g.DaXoa, ct))
            throw new RegistrationProblem(409, "Đề tài đã có nhóm đăng ký nên không thể sửa hoặc hủy.");

        var period = await db.DotDangKys.AsNoTracking().FirstAsync(p => p.MaDot == topic.MaDot, ct);
        await EnsureWindowOpenAsync(period, ct);
        return Snapshot(topic);
    }

    private async Task EnsureWindowOpenAsync(DotDangKy period, CancellationToken ct)
    {
        var milestone = await db.MocThoiGians.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MaDot == period.MaDot && m.LoaiMoc == MilestoneCode, ct);
        var open = TopicWindowPolicy.IsOpen(period.TrangThai, period.DaXoa, period.NgayBatDau, period.NgayKetThuc,
            milestone?.ThoiGianBatDau, milestone?.HanChot, milestone is not null, clock.GetUtcNow());
        if (!open) throw new RegistrationProblem(409, "Đợt hiện không trong thời gian cho phép đăng hoặc sửa đề tài.");
    }

    private void WriteAudit(int actor, string action, int topicId, object? before, object? after, string? ip, DateTimeOffset at) =>
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = action,
            LoaiThucThe = EntityType,
            MaThucThe = topicId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after, Json),
            DiaChiIP = ip,
            ThoiGian = at
        });
}
