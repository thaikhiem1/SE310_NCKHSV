using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Services;

public class NhatKyHeThongService
{
    private readonly AppDbContext _db;

    /// <summary>
    /// Ghi một dòng nhật ký. Các service nghiệp vụ gọi trực tiếp hàm này.
    /// Trả về lỗi (thay vì ném exception) khi mã người dùng/đề tài không tồn tại.
    /// </summary>
    public async Task<(NhatKyHeThongCreated? Created, string? Error)> WriteAsync(
        NhatKyHeThongCreateRequest request, string? ipAddress, CancellationToken ct)
    {
        if (request.MaNguoiDung is not null
            && !await _db.NguoiDungs.AnyAsync(u => u.MaNguoiDung == request.MaNguoiDung, ct))
            return (null, "maNguoiDung không tồn tại.");

        if (request.MaDeTai is not null
            && !await _db.DeTais.AnyAsync(d => d.MaDeTai == request.MaDeTai, ct))
            return (null, "maDeTai không tồn tại.");

        var log = new NhatKyHeThong
        {
            MaNguoiDung = request.MaNguoiDung,
            MaDeTai = request.MaDeTai,
            HanhDong = request.HanhDong!,
            LoaiThucThe = request.LoaiThucThe!.Trim(),
            MaThucThe = request.MaThucThe,
            GiaTriCu = request.GiaTriCu?.GetRawText(),
            GiaTriMoi = request.GiaTriMoi?.GetRawText(),
            LyDo = string.IsNullOrWhiteSpace(request.LyDo) ? null : request.LyDo.Trim(),
            DiaChiIP = ipAddress,
            ThoiGian = DateTimeOffset.UtcNow,
        };

        _db.NhatKyHeThongs.Add(log);
        await _db.SaveChangesAsync(ct);

        return (new NhatKyHeThongCreated(log.MaNhatKy, log.ThoiGian), null);
    }

    public NhatKyHeThongService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<NhatKyHeThongListItem>> GetListAsync(
        NhatKyHeThongQuery query, CancellationToken ct)
    {
        var logs = _db.NhatKyHeThongs.AsNoTracking().AsQueryable();

        if (query.MaNguoiDung is not null)
            logs = logs.Where(l => l.MaNguoiDung == query.MaNguoiDung);
        if (query.MaDeTai is not null)
            logs = logs.Where(l => l.MaDeTai == query.MaDeTai);
        if (!string.IsNullOrWhiteSpace(query.HanhDong))
            logs = logs.Where(l => l.HanhDong == query.HanhDong);
        if (!string.IsNullOrWhiteSpace(query.LoaiThucThe))
            logs = logs.Where(l => l.LoaiThucThe == query.LoaiThucThe);
        if (query.MaThucThe is not null)
            logs = logs.Where(l => l.MaThucThe == query.MaThucThe);
        if (query.TuNgay is not null)
            logs = logs.Where(l => l.ThoiGian >= query.TuNgay);
        if (query.DenNgay is not null)
            logs = logs.Where(l => l.ThoiGian <= query.DenNgay);

        var total = await logs.CountAsync(ct);

        var items = await logs
            .OrderByDescending(l => l.ThoiGian)
            .ThenByDescending(l => l.MaNhatKy)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(l => new NhatKyHeThongListItem(
                l.MaNhatKy, l.MaNguoiDung, l.MaDeTai, l.HanhDong,
                l.LoaiThucThe, l.MaThucThe, l.ThoiGian))
            .ToListAsync(ct);

        return new PagedResult<NhatKyHeThongListItem>(items, query.Page, query.PageSize, total);
    }

    public async Task<NhatKyHeThongDetail?> GetByIdAsync(long id, CancellationToken ct)
    {
        var log = await _db.NhatKyHeThongs.AsNoTracking()
            .FirstOrDefaultAsync(l => l.MaNhatKy == id, ct);

        if (log is null)
            return null;

        return new NhatKyHeThongDetail(
            log.MaNhatKy, log.MaNguoiDung, log.MaDeTai, log.HanhDong,
            log.LoaiThucThe, log.MaThucThe,
            ParseJson(log.GiaTriCu), ParseJson(log.GiaTriMoi),
            log.LyDo, log.DiaChiIP, log.ThoiGian);
    }

    private static JsonElement? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }
}
