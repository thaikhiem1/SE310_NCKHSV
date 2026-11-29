using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Completion;

public sealed class CompletionArchiveExport(AppDbContext db, IFileStorage storage, CompletionService completion)
{
    private const long MaxBytes = 512L * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private static string FileName(TaiLieu doc)
    {
        string name = doc.LoaiTaiLieu;
        try
        {
            if (doc.Snapshot != null)
            {
                using var parsed = JsonDocument.Parse(doc.Snapshot);
                if ((parsed.RootElement.TryGetProperty("fileName", out var n) || parsed.RootElement.TryGetProperty("tenFile", out n)) && n.ValueKind == JsonValueKind.String)
                    name = n.GetString() ?? name;
            }
        }
        catch (JsonException) { }
        // No path traversal in archive entries; ID prefix makes every filename unique.
        var safe = new string(name.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_').Take(120).ToArray());
        return $"{doc.MaTaiLieu}-v{doc.PhienBan}-{(string.IsNullOrWhiteSpace(safe) ? "file" : safe)}";
    }
    public async Task<Stream> Build(int id, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw new RegistrationProblem(403, "Chỉ Khoa/Admin được xuất bộ hồ sơ.");
        if (!await CompletionPolicy.ArchiveTopics(db.DeTais.AsNoTracking()).AnyAsync(t => t.MaDeTai == id, ct)) throw new RegistrationProblem(404, "Đề tài không thuộc kho lưu trữ.");
        var detail = await completion.Detail(id, actor, role, ct);
        var docs = await db.TaiLieus.AsNoTracking().Where(d => d.MaDeTai == id && d.LoaiTaiLieu != "KhongGianTaiLieu").OrderBy(d => d.MaTaiLieu).ToListAsync(ct);
        var temp = new FileStream(Path.Combine(Path.GetTempPath(), $"nckh-archive-{Guid.NewGuid():N}.zip"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        try
        {
            using (var zip = new ZipArchive(temp, ZipArchiveMode.Create, leaveOpen: true))
            {
                await using (var output = zip.CreateEntry("ho-so.json").Open()) await JsonSerializer.SerializeAsync(output, detail, Json, ct);
                await using (var output = zip.CreateEntry("danh-muc-tai-lieu.json").Open())
                    await JsonSerializer.SerializeAsync(output, docs.Select(d => new { d.MaTaiLieu, d.LoaiTaiLieu, d.PhienBan, d.NgayNop, d.Snapshot, source = d.KieuNguon.ToString(), link = d.KieuNguon == KieuNguonTaiLieu.LienKet && CompletionPolicy.IsSafeLink(d.DuongDan) ? d.DuongDan : null, entry = d.KieuNguon == KieuNguonTaiLieu.Tep ? "tai-lieu/" + FileName(d) : null }), Json, ct);
                long copied = 0;
                var buffer = new byte[81920];
                foreach (var doc in docs.Where(d => d.KieuNguon == KieuNguonTaiLieu.Tep))
                {
                    ct.ThrowIfCancellationRequested();
                    var stored = await storage.GetAsync(doc.DuongDan, ct);
                    await using var input = stored.Content;
                    await using var output = zip.CreateEntry("tai-lieu/" + FileName(doc), CompressionLevel.Fastest).Open();
                    int read;
                    while ((read = await input.ReadAsync(buffer.AsMemory(), ct)) > 0)
                    {
                        copied += read;
                        if (copied > MaxBytes) throw new RegistrationProblem(413, "Bộ hồ sơ vượt 512 MB; vui lòng tải từng tài liệu.");
                        await output.WriteAsync(buffer.AsMemory(0, read), ct);
                    }
                }
            }
            temp.Position = 0;
            return temp;
        }
        catch { await temp.DisposeAsync(); throw; }
    }
}
