using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.Completion;
using System.Data;
using System.Text.Json;

namespace NckhManagement.Api.Controllers;

[Route("api/completion/archive-index")]
[Authorize(Roles = "Admin")]
public sealed class ArchiveIndexController(AppDbContext db, TimeProvider clock) : GroupResearchControllerBase
{
    public sealed record Input(string? LinhVuc, string? TuKhoa, string? LyDo);
    private async Task Check(int id, CancellationToken ct)
    {
        if (!await CompletionPolicy.ArchiveTopics(db.DeTais).AnyAsync(t => t.MaDeTai == id, ct))
            throw new RegistrationProblem(404, "Đề tài không thuộc kho lưu trữ.");
    }
    private static object? Snapshot(ChiMucLuuTru? row) => row == null ? null : new { row.LinhVuc, row.TuKhoa, row.NgayCapNhat };
    private static string Reason(string? reason) => !string.IsNullOrWhiteSpace(reason) && reason.Trim().Length <= 1000 ? reason.Trim() : throw new RegistrationProblem(422, "Cần lý do (tối đa 1000 ký tự).");
    private void Log(int id, string action, object? before, object? after, string reason) => db.NhatKyHeThongs.Add(new NhatKyHeThong { MaNguoiDung = Actor, MaDeTai = id, MaThucThe = id, LoaiThucThe = "ChiMucLuuTru", HanhDong = action, GiaTriCu = JsonSerializer.Serialize(before), GiaTriMoi = JsonSerializer.Serialize(after), LyDo = reason, ThoiGian = clock.GetUtcNow() });
    [HttpGet("{id:int}")]
    public Task<IActionResult> Read(int id, CancellationToken ct) => Run(async () => { await Check(id, ct); return Ok(new { metadata = Snapshot(await db.ChiMucLuuTrus.AsNoTracking().SingleOrDefaultAsync(x => x.MaDeTai == id, ct)) }); });
    [HttpPut("{id:int}")]
    public Task<IActionResult> Save(int id, Input input, CancellationToken ct) => Run(async () =>
    {
        var reason = Reason(input.LyDo); var field = input.LinhVuc?.Trim() ?? ""; var tags = input.TuKhoa?.Trim() ?? "";
        if (field.Length > 150 || tags.Length > 500 || (field.Length == 0 && tags.Length == 0)) throw new RegistrationProblem(422, "Nhập lĩnh vực hoặc từ khóa hợp lệ (150/500 ký tự).");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct); await Check(id, ct);
        var row = await db.ChiMucLuuTrus.SingleOrDefaultAsync(x => x.MaDeTai == id, ct); var before = Snapshot(row);
        if (row == null) { row = new ChiMucLuuTru { MaDeTai = id }; db.ChiMucLuuTrus.Add(row); }
        row.LinhVuc = field; row.TuKhoa = tags; row.NgayCapNhat = clock.GetUtcNow();
        Log(id, before == null ? HanhDongNhatKy.Add : HanhDongNhatKy.Update, before, Snapshot(row), reason);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return Ok(new { metadata = Snapshot(row) });
    });
    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete(int id, [FromQuery] string? lyDo, CancellationToken ct) => Run(async () =>
    {
        var reason = Reason(lyDo); await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct); await Check(id, ct);
        var row = await db.ChiMucLuuTrus.SingleOrDefaultAsync(x => x.MaDeTai == id, ct) ?? throw new RegistrationProblem(404, "Chưa có chỉ mục kỹ thuật.");
        Log(id, HanhDongNhatKy.Delete, Snapshot(row), null, reason); db.ChiMucLuuTrus.Remove(row);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return NoContent();
    });
}
