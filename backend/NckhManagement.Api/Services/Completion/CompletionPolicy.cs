using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Completion;

public static class CompletionPolicy
{
    // Metadata is searchable by every authenticated role. Full dossier access is a separate rule.
    public static IQueryable<DeTai> ArchiveTopics(IQueryable<DeTai> topics) => topics.Where(t => t.DaLuuTru && !t.DaHuy &&
        (t.TrangThai == TrangThaiDeTai.BiTuChoi || t.TrangThai == TrangThaiDeTai.Rut || t.TrangThai == TrangThaiDeTai.DeCuongKhongDat ||
         t.TrangThai == TrangThaiDeTai.KhongDuDieuKienBaoVe ||
         ((t.TrangThai == TrangThaiDeTai.HoanTat || t.TrangThai == TrangThaiDeTai.LuuTru) &&
          t.NghiemThus.Any(n => n.KetQua == KetQuaNghiemThu.Dat && n.NgayChot != null))));

    public static IQueryable<DeTai> VisibleTopics(AppDbContext db, IQueryable<DeTai> topics, int actor, VaiTroHeThong role) => role switch
    {
        VaiTroHeThong.Khoa or VaiTroHeThong.Admin => topics,
        VaiTroHeThong.SinhVien => topics.Where(t => db.NhomSinhViens.Any(g => g.MaDeTai == t.MaDeTai && !g.DaXoa &&
            g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao))),
        VaiTroHeThong.GiangVien => topics.Where(t => t.TrangThai != TrangThaiDeTai.KhongDatNghiemThu &&
            (t.VaiTroGiangViens.Any(v => v.MaGiangVien == actor && (v.NgayKetThuc == null || t.DaLuuTru)) ||
             t.LichBaoVes.Any(l => db.ThanhVienHoiDongs.Any(m => m.MaHoiDong == l.MaHoiDong && m.MaGiangVien == actor)))),
        _ => topics.Where(t => false)
    };
    public static bool ScoreLocked(TongHopDiem? score, LichBaoVe? defense) =>
        score is { NgayCongBo: not null, DiemTong: not null, DiemGVHD: not null, DiemGVPB: not null, DiemHoiDong: not null, TrangThai: "DaCongBo" or "DaDieuChinh" }
        && defense is { NgayChotDiem: not null } && score.LanBaoVe == defense.LanBaoVe;
    public static bool CorrectionPending(LichBaoVe? defense) => defense is not null &&
        (defense.KetLuan == KetLuanBaoVe.DatCoChinhSua || !string.IsNullOrWhiteSpace(defense.NoiDungCanChinhSua)) &&
        defense.NgayXacNhanChinhSua == null;
    public static bool CanOpen(TongHopDiem? score, LichBaoVe? defense, bool pendingAppeal, DateTimeOffset? appealDeadline, DateTimeOffset now) =>
        ScoreLocked(score, defense) && score!.KetQuaCuoi == "Dat" && !CorrectionPending(defense) &&
        !pendingAppeal && appealDeadline.HasValue && now > appealDeadline.Value;
    public static DateTimeOffset Deadline(HoSoLuuTru dossier) => dossier.HanNopMoi ?? dossier.HanNop;
    public static string CanonicalDocumentType(string value) => value.Trim().ToUpperInvariant() switch
    {
        "BAO_CAO_CUOI_KY" or "BAOCAOCUOIKY" => "BaoCaoCuoiKy",
        "SOURCE_CODE" or "SOURCECODE" => "SourceCode",
        _ => value.Trim()
    };
    public static string[] DocumentAliases(string value) => CanonicalDocumentType(value) switch
    {
        "BaoCaoCuoiKy" => ["baocaocuoiky", "bao_cao_cuoi_ky"],
        "SourceCode" => ["sourcecode", "source_code"],
        _ => [value.Trim().ToLowerInvariant()]
    };
    public static string[] Missing(IEnumerable<string> required, IEnumerable<string> submitted) =>
        required.Select(CanonicalDocumentType).Except(submitted.Select(CanonicalDocumentType), StringComparer.OrdinalIgnoreCase).ToArray();
    public static bool CanExtend(HoSoLuuTru h, int max, DateTimeOffset now, DateTimeOffset next) =>
        (h.TrangThai is "ChoNop" or "CanBoSung" or "QuaHan") && h.SoLanGiaHan < max && next > now && next > Deadline(h);
    public static bool CanSubmit(HoSoLuuTru h, DateTimeOffset now) =>
        (h.TrangThai is "ChoNop" or "CanBoSung") && now <= Deadline(h);
    public static bool MatchesFileSignature(string extension, ReadOnlySpan<byte> header) => extension.ToLowerInvariant() switch
    {
        ".pdf" => header.StartsWith("%PDF-"u8),
        ".docx" or ".xlsx" or ".zip" => header.StartsWith(new byte[] { 0x50, 0x4b, 0x03, 0x04 }) || header.StartsWith(new byte[] { 0x50, 0x4b, 0x05, 0x06 }),
        ".rar" => header.StartsWith(new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1a, 0x07 }),
        ".png" => header.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
        ".jpg" or ".jpeg" => header.StartsWith(new byte[] { 0xff, 0xd8, 0xff }),
        ".txt" => header.Length > 0 && !header.Contains((byte)0),
        _ => false
    };
    public static bool IsSafeLink(string? value) => value is { Length: > 0 and <= 1000 } &&
        Uri.TryCreate(value, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http") && string.IsNullOrEmpty(u.UserInfo);
}
