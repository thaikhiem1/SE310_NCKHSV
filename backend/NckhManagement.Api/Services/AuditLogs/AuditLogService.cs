using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.AuditLogs;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.AuditLogs;

/// <summary>
/// Nhật ký hệ thống: đọc (danh sách, chi tiết) và ghi cho các module khác.
/// </summary>
public sealed class AuditLogService(AppDbContext db)
{
    public async Task<AuditLogList> ListAsync(AuditLogQuery query, CancellationToken ct)
    {
        if (query.TuNgay is not null && query.DenNgay is not null && query.TuNgay > query.DenNgay)
            throw new RegistrationProblem(422, "Bộ lọc nhật ký không hợp lệ.",
                new() { ["denNgay"] = ["Đến ngày phải sau hoặc bằng từ ngày."] });

        var logs = db.NhatKyHeThongs.AsNoTracking().AsQueryable();
        if (query.MaNguoiDung is not null) logs = logs.Where(l => l.MaNguoiDung == query.MaNguoiDung);
        if (query.MaDeTai is not null) logs = logs.Where(l => l.MaDeTai == query.MaDeTai);
        if (!string.IsNullOrWhiteSpace(query.HanhDong)) logs = logs.Where(l => l.HanhDong == query.HanhDong);
        if (!string.IsNullOrWhiteSpace(query.LoaiThucThe)) logs = logs.Where(l => l.LoaiThucThe == query.LoaiThucThe);
        if (query.MaThucThe is not null) logs = logs.Where(l => l.MaThucThe == query.MaThucThe);
        if (query.TuNgay is not null) logs = logs.Where(l => l.ThoiGian >= query.TuNgay);
        if (query.DenNgay is not null) logs = logs.Where(l => l.ThoiGian <= query.DenNgay);

        var total = await logs.CountAsync(ct);
        var items = await logs
            .OrderByDescending(l => l.ThoiGian).ThenByDescending(l => l.MaNhatKy)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(l => new AuditLogListItem(l.MaNhatKy, l.MaNguoiDung, l.MaDeTai, l.HanhDong,
                l.LoaiThucThe, l.MaThucThe, l.ThoiGian))
            .ToListAsync(ct);

        return new AuditLogList(items, query.Page, query.PageSize, total,
            (int)Math.Ceiling(total / (double)query.PageSize));
    }

    public async Task<AuditLogDetail> GetAsync(long id, CancellationToken ct)
    {
        var log = await db.NhatKyHeThongs.AsNoTracking().SingleOrDefaultAsync(l => l.MaNhatKy == id, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy nhật ký.");

        return new AuditLogDetail(log.MaNhatKy, log.MaNguoiDung, log.MaDeTai, log.HanhDong,
            log.LoaiThucThe, log.MaThucThe, ParseJson(log.GiaTriCu), ParseJson(log.GiaTriMoi),
            log.LyDo, log.DiaChiIP, log.ThoiGian);
    }

    /// <summary>Ghi một dòng nhật ký. Các service nghiệp vụ gọi trực tiếp hàm này.</summary>
    public async Task<AuditLogCreated> WriteAsync(CreateAuditLogRequest request, string? ipAddress, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.MaNguoiDung is not null &&
            !await db.NguoiDungs.AnyAsync(u => u.MaNguoiDung == request.MaNguoiDung, ct))
            errors["maNguoiDung"] = ["Mã người dùng không tồn tại."];
        if (request.MaDeTai is not null &&
            !await db.DeTais.AnyAsync(d => d.MaDeTai == request.MaDeTai, ct))
            errors["maDeTai"] = ["Mã đề tài không tồn tại."];
        if (errors.Count > 0) throw new RegistrationProblem(422, "Dữ liệu nhật ký không hợp lệ.", errors);

        var log = new NhatKyHeThong
        {
            MaNguoiDung = request.MaNguoiDung,
            MaDeTai = request.MaDeTai,
            HanhDong = request.HanhDong,
            LoaiThucThe = request.LoaiThucThe.Trim(),
            MaThucThe = request.MaThucThe,
            GiaTriCu = request.GiaTriCu?.GetRawText(),
            GiaTriMoi = request.GiaTriMoi?.GetRawText(),
            LyDo = string.IsNullOrWhiteSpace(request.LyDo) ? null : request.LyDo.Trim(),
            DiaChiIP = ipAddress,
            ThoiGian = DateTimeOffset.UtcNow
        };
        db.NhatKyHeThongs.Add(log);
        await db.SaveChangesAsync(ct);
        return new AuditLogCreated(log.MaNhatKy, log.ThoiGian);
    }

    private static JsonElement? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
