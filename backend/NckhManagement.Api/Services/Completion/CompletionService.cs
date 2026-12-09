using System.Data;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Budget;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Completion;

public sealed record DossierDocument(string LoaiHoSo, string? Link, string? Snapshot, int? MaTaiLieu, string? FileKey);
public sealed record OutputInput(string TenSanPham, string LoaiSanPham, string? MoTa, string? LoaiHoSo);
public sealed record DossierInput(string TomTatKetQua, List<DossierDocument> TaiLieu, List<OutputInput> SanPham);
public sealed record DecisionInput(int MaHoSo, bool ChapNhan, string? LyDo);
public sealed record ExtensionInput(int MaHoSo, DateTimeOffset HanMoi, string LyDo);
public sealed record ReasonInput(string LyDo);

public sealed class CompletionService(AppDbContext db, IFileStorage storage, IDocumentConverter converter, TimeProvider clock, ILogger<CompletionService> logger)
{
    private CompletionWriteScope? writeScope;
    private async Task<CompletionWriteScope> BeginWrite(CancellationToken ct)
    {
        writeScope = new CompletionWriteScope(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct), storage, logger);
        return writeScope;
    }
    private DateTimeOffset Now => clock.GetUtcNow();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);
    private static void Require(bool condition, string message, int status = 409) { if (!condition) throw Problem(status, message); }
    private static string Text(string? value, string label, int max = 4000)
    {
        var v = value?.Trim() ?? ""; Require(v.Length > 0 && v.Length <= max, $"{label} bắt buộc, tối đa {max} ký tự.", 422); return v;
    }
    private IQueryable<DeTai> Visible(int actor, VaiTroHeThong role) => CompletionPolicy.VisibleTopics(db, db.DeTais, actor, role);
    private async Task<DeTai> Topic(int id, int actor, VaiTroHeThong role, CancellationToken ct) =>
        await Visible(actor, role).SingleOrDefaultAsync(t => t.MaDeTai == id, ct) ?? throw Problem(404, "Không tìm thấy đề tài hoặc bạn không có quyền truy cập.");
    private Task<HoSoLuuTru?> Latest(int id, CancellationToken ct) => db.HoSoLuuTrus.Where(h => h.MaDeTai == id).OrderByDescending(h => h.LanNop).FirstOrDefaultAsync(ct);
    private Task<CauHinhDot?> Config(int round, CancellationToken ct) => db.CauHinhDots.SingleOrDefaultAsync(c => c.MaDot == round, ct);
    private async Task<DateTimeOffset?> Milestone(int round, string code, CancellationToken ct) => await db.MocThoiGians.Where(m => m.MaDot == round && m.LoaiMoc == code).Select(m => (DateTimeOffset?)m.HanChot).SingleOrDefaultAsync(ct);
    private static string[] Required(CauHinhDot c)
    {
        try { return (JsonSerializer.Deserialize<string[]>(c.DanhMucHoSoBatBuoc, Json) ?? throw new JsonException()).Where(x => !string.IsNullOrWhiteSpace(x)).Concat(new[] { "BaoCaoCuoiKy", "SourceCode" }).Select(CompletionPolicy.CanonicalDocumentType).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); }
        catch (JsonException) { throw Problem(409, "Danh mục hồ sơ của đợt không hợp lệ."); }
    }
    private Task<bool> Leader(int id, int actor, CancellationToken ct) => db.NhomSinhViens.AnyAsync(g => g.MaDeTai == id && !g.DaXoa && g.MaTruongNhom == actor && g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao), ct);
    private Task<bool> Supervisor(int id, int actor, CancellationToken ct) => db.VaiTroGiangViens.AnyAsync(v => v.MaDeTai == id && v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null, ct);
    private Task<int[]> Students(int id, CancellationToken ct) => db.ThanhVienNhoms.Where(m => m.NhomSinhVien.MaDeTai == id && !m.NhomSinhVien.DaXoa && m.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(m => m.MaSinhVien).Distinct().ToArrayAsync(ct);
    private Task<int[]> Supervisors(int id, CancellationToken ct) => db.VaiTroGiangViens.Where(v => v.MaDeTai == id && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null).Select(v => v.MaGiangVien).Distinct().ToArrayAsync(ct);
    private Task<int[]> Faculty(CancellationToken ct) => db.NguoiDungs.Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaXoa && !u.DaKhoa).Select(u => u.MaNguoiDung).ToArrayAsync(ct);
    private async Task Notify(IEnumerable<int> users, int topic, string title, string body, CancellationToken ct, string? key = null)
    {
        foreach (var uid in users.Distinct())
        {
            if (key != null && await db.ThongBaos.AnyAsync(n => n.MaSuKien == key && n.MaNguoiDung == uid && n.KenhGui == KenhGuiThongBao.TrongHeThong, ct)) continue;
            db.ThongBaos.Add(new ThongBao { MaNguoiDung = uid, MaSuKien = key, LoaiThongBao = "NghiepVuNghienCuu", KenhGui = KenhGuiThongBao.TrongHeThong, TieuDe = title, NoiDung = body, LoaiDoiTuong = "DeTai", MaDoiTuong = topic, TrangThaiGui = TrangThaiGuiThongBao.DaGui, NgayGui = Now, NgayTao = Now });
        }
    }
    private void Audit(int? actor, int topic, string evt, object? before, object? after, string? reason = null, string action = HanhDongNhatKy.Update) => db.NhatKyHeThongs.Add(new NhatKyHeThong { MaNguoiDung = actor, MaDeTai = topic, MaThucThe = topic, LoaiThucThe = "DeTai", HanhDong = action, GiaTriCu = JsonSerializer.Serialize(before, Json), GiaTriMoi = JsonSerializer.Serialize(new { eventCode = evt, payload = after }, Json), LyDo = reason ?? evt, ThoiGian = Now });
    private void Transition(DeTai topic, string status, int? actor, string evt, string? reason = null)
    { var old = topic.TrangThai; topic.TrangThai = status; topic.NgayCapNhat = Now; Audit(actor, topic.MaDeTai, evt, new { trangThai = old }, new { trangThai = status }, reason); }
    private async Task<(TongHopDiem? Score, LichBaoVe? Defense, bool Pending, DateTimeOffset? Appeal)> Gate(DeTai t, CancellationToken ct)
    {
        var score = await db.TongHopDiems.Where(s => s.MaDeTai == t.MaDeTai).OrderByDescending(s => s.LanBaoVe).FirstOrDefaultAsync(ct);
        var defense = await db.LichBaoVes.Where(s => s.MaDeTai == t.MaDeTai).OrderByDescending(s => s.LanBaoVe).FirstOrDefaultAsync(ct);
        var pending = await db.PhucKhaos.AnyAsync(p => p.MaDeTai == t.MaDeTai && p.NgayXuLy == null, ct);
        return (score, defense, pending, await Milestone(t.MaDot, "PhucKhao", ct));
    }
    private async Task<bool> Eligible(DeTai t, CancellationToken ct)
    { var g = await Gate(t, ct); return !t.DaHuy && !t.DaLuuTru && CompletionPolicy.CanOpen(g.Score, g.Defense, g.Pending, g.Appeal, Now); }
    private async Task<string[]> Missing(HoSoLuuTru h, CauHinhDot c, CancellationToken ct)
    {
        var kinds = await db.ChiTietHoSoLuuTrus.Where(d => d.MaHoSo == h.MaHoSo && d.TaiLieu.MaDeTai == h.MaDeTai && d.TrangThaiKiemTra != "CanBoSung").Select(d => d.LoaiHoSo).ToArrayAsync(ct);
        var missing = CompletionPolicy.Missing(Required(c), kinds).ToList();
        if (string.IsNullOrWhiteSpace(h.TomTatKetQua)) missing.Add("Tóm tắt kết quả");
        if (!await db.SanPhamDauRas.AnyAsync(p => p.MaDeTai == h.MaDeTai && db.ChiTietHoSoLuuTrus.Any(d => d.MaHoSo == h.MaHoSo && d.MaTaiLieu == p.MaTaiLieu), ct)) missing.Add("Sản phẩm đầu ra");
        return missing.ToArray();
    }
    private async Task EnsureComplete(HoSoLuuTru h, CauHinhDot c, CancellationToken ct)
    { var missing = await Missing(h, c, ct); Require(missing.Length == 0, "Thiếu: " + string.Join(", ", missing), 422); }
    private async Task<HoSoLuuTru> Expected(DeTai t, int dossier, CancellationToken ct)
    { var h = await Latest(t.MaDeTai, ct); Require(h != null && h.MaHoSo == dossier, "Hồ sơ đã thay đổi, vui lòng tải lại."); return h!; }
    private async Task<TaiLieu> NewDocument(DeTai t, int actor, string type, string? link, string? snapshot, IFormFile? file, string? generated, CancellationToken ct)
    {
        var previous = await db.TaiLieus.Where(d => d.MaDeTai == t.MaDeTai && d.LoaiTaiLieu == type).OrderByDescending(d => d.PhienBan).FirstOrDefaultAsync(ct);
        string path; string meta; KieuNguonTaiLieu source;
        if (file != null || generated != null)
        {
            var pdf = generated != null && (type is "BienBanNghiemThu" or "ChungNhan");
            byte[]? generatedBytes = null;
            if (generated != null)
            {
                try { generatedBytes = pdf ? await converter.HtmlToPdfAsync(generated, ct) : Encoding.UTF8.GetBytes(generated); }
                catch (DocumentConversionException) { throw Problem(503, "Không thể tạo PDF. Kiểm tra dịch vụ Gotenberg và thử lại; kết quả chưa được chốt."); }
            }
            var name = file != null ? Path.GetFileName(file.FileName) : type + (pdf ? ".pdf" : ".html");
            if (file != null) Require(file.Length is > 0 and <= 25 * 1024 * 1024 && new[] { ".pdf", ".docx", ".xlsx", ".zip", ".rar", ".txt", ".png", ".jpg", ".jpeg" }.Contains(Path.GetExtension(name).ToLowerInvariant()), "File không hợp lệ (tối đa 25 MB; PDF, DOCX, XLSX, ZIP, RAR, TXT, PNG, JPG).", 422);
            await using var stream = file != null ? file.OpenReadStream() : new MemoryStream(generatedBytes!);
            if (file != null)
            {
                var header = new byte[8]; var count = await stream.ReadAtLeastAsync(header.AsMemory(), header.Length, false, ct); stream.Position = 0;
                Require(CompletionPolicy.MatchesFileSignature(Path.GetExtension(name), header.AsSpan(0, count)), "Nội dung tệp không khớp định dạng đã khai báo.", 422);
            }
            var size = stream.Length; var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct)); stream.Position = 0;
            path = $"completion/{t.MaDeTai}/{Guid.NewGuid():N}";
            (writeScope ?? throw new InvalidOperationException("Completion write transaction required.")).Track(path);
            await storage.PutAsync(path, stream, pdf ? "application/pdf" : generated != null ? "text/html; charset=utf-8" : "application/octet-stream", ct);
            meta = JsonSerializer.Serialize(new { fileName = name, size, checksum = hash }, Json); source = KieuNguonTaiLieu.Tep;
        }
        else
        {
            Require(CompletionPolicy.IsSafeLink(link), "Liên kết HTTP/HTTPS không hợp lệ.", 422);
            path = link!; meta = JsonSerializer.Serialize(new { url = link, reference = Text(snapshot, "Snapshot/commit hash hoặc mô tả phiên bản", 1000) }, Json); source = KieuNguonTaiLieu.LienKet;
        }
        var doc = new TaiLieu { MaDeTai = t.MaDeTai, MaNguoiNop = actor, LoaiTaiLieu = type, KieuNguon = source, DuongDan = path, Snapshot = meta, PhienBan = (previous?.PhienBan ?? 0) + 1, MaTaiLieuThayThe = previous?.MaTaiLieu, TrangThai = "DaNop", NgayNop = Now };
        db.TaiLieus.Add(doc); await db.SaveChangesAsync(ct); return doc;
    }
    private static string Html(string title, string body) => $"<!doctype html><html lang='vi'><meta charset='utf-8'><title>{WebUtility.HtmlEncode(title)}</title><style>body{{font:18px Arial;max-width:800px;margin:60px auto;line-height:1.6}}h1,h2{{text-align:center}}@media print{{body{{margin:20mm}}}}</style><h2>TRƯỜNG ĐẠI HỌC CÔNG NGHỆ THÔNG TIN</h2><h1>{WebUtility.HtmlEncode(title)}</h1>{body}</html>";
    private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? "");
    public async Task<object> List(int actor, VaiTroHeThong role, int? round, CancellationToken ct)
    {
        var query = Visible(actor, role); if (round.HasValue) query = query.Where(t => t.MaDot == round.Value);
        return await query.OrderByDescending(t => t.NgayCapNhat).Select(t => new { t.MaDeTai, t.MaDot, t.TenDeTai, t.TrangThai, t.DaLuuTru }).ToListAsync(ct);
    }
    public async Task<object> ArchiveDetail(int id, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        Require(role is VaiTroHeThong.GiangVien or VaiTroHeThong.Khoa or VaiTroHeThong.Admin, "Sinh viên chỉ được tra cứu metadata trong kho lưu trữ.", 403);
        Require(await CompletionPolicy.ArchiveTopics(Visible(actor, role)).AnyAsync(t => t.MaDeTai == id, ct), "Không tìm thấy hồ sơ lưu trữ hoặc bạn không có quyền truy cập.", 404);
        return await Detail(id, actor, role, ct);
    }
    public async Task<object> Detail(int id, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var t = await Topic(id, actor, role, ct);
        // Failed records remain visible to involved students for result/ban only, and faculty/admin for audit.
        var restricted = t.TrangThai == TrangThaiDeTai.KhongDatNghiemThu && (role is VaiTroHeThong.SinhVien or VaiTroHeThong.GiangVien);
        var h = await Latest(id, ct); var c = await Config(t.MaDot, ct); var gate = await Gate(t, ct);
        var leader = role == VaiTroHeThong.SinhVien && await Leader(id, actor, ct);
        var supervisor = role == VaiTroHeThong.GiangVien && await Supervisor(id, actor, ct);
        var history = restricted ? null : await db.HoSoLuuTrus.Where(x => x.MaDeTai == id).OrderByDescending(x => x.LanNop).Select(x => new { x.MaHoSo, x.LanNop, x.TrangThai, x.HanNop, x.HanNopMoi, x.SoLanGiaHan, x.TomTatKetQua, x.GhiChu, x.NgayXacNhanGVHD, x.NgayKiemTraKhoa, x.NgayTao,
            taiLieu = x.ChiTietHoSos.Where(d => d.LoaiHoSo != "KhaiBaoSanPham").Select(d => new { d.MaTaiLieu, d.LoaiHoSo, d.TrangThaiKiemTra, d.TaiLieu.PhienBan, d.TaiLieu.NgayNop, snapshot = d.TaiLieu.Snapshot }).ToList(),
            sanPham = db.SanPhamDauRas.Where(p => p.MaDeTai == id && x.ChiTietHoSos.Any(d => d.MaTaiLieu == p.MaTaiLieu)).Select(p => new { p.MaSanPham, p.TenSanPham, p.LoaiSanPham, p.MoTa, p.MaTaiLieu, p.NgayKhaiBao, minhChung = p.TaiLieu == null ? null : p.TaiLieu.GhiChu }).ToList() }).ToListAsync(ct);
        var acceptance = await db.NghiemThus.Where(n => n.MaDeTai == id).Select(n => new { n.MaNghiemThu, ketQua = n.KetQua.ToString(), LyDoKhongDat = restricted ? null : n.LyDoKhongDat, NhanXet = restricted ? null : n.NhanXet, n.NgayChot, maBienBan = restricted ? null : n.MaBienBan }).ToListAsync(ct);
        var certificates = restricted ? null : await db.ChungNhans.Where(n => n.MaDeTai == id && (n.TrangThai == "DaCap" || n.TrangThai == "CapLai")).Select(n => new { n.SoHieu, n.NgayCap, n.MaTaiLieu }).ToListAsync(ct);
        var documents = restricted || (h == null && !t.DaLuuTru && role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) ? null : await db.TaiLieus.Where(d => d.MaDeTai == id && d.LoaiTaiLieu != "KhongGianTaiLieu").Select(d => new { d.MaTaiLieu, d.LoaiTaiLieu, d.PhienBan, d.NgayNop }).ToListAsync(ct);
        var missing = h != null && c != null && !restricted ? await Missing(h, c, ct) : Array.Empty<string>();
        var open = !t.DaHuy && !t.DaLuuTru && CompletionPolicy.CanOpen(gate.Score, gate.Defense, gate.Pending, gate.Appeal, Now);
        object? archiveInfo = null;
        if (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin)
        {
            var members = await db.ThanhVienNhoms.Where(m => m.NhomSinhVien.MaDeTai == id).Select(m => new { m.MaSinhVien, m.SinhVien.HoTen, m.SinhVien.MaSo, trangThai = m.TrangThai.ToString(), m.NgayThamGia, m.NgayRoi }).ToListAsync(ct);
            var lecturers = await db.VaiTroGiangViens.Where(v => v.MaDeTai == id).Select(v => new { v.MaGiangVien, v.GiangVien.HoTen, loaiVaiTro = v.LoaiVaiTro.ToString(), giaiDoan = v.GiaiDoanPhanCong.ToString(), v.NgayPhanCong, v.NgayKetThuc }).ToListAsync(ct);
            var scores = await db.TongHopDiems.Where(x => x.MaDeTai == id).Select(x => new { x.LanBaoVe, x.DiemGVHD, x.DiemGVPB, x.DiemHoiDong, x.DiemTong, x.XepLoai, x.KetQuaCuoi, x.TrangThai, x.NgayCongBo }).ToListAsync(ct);
            var assessmentScores = await db.DiemDanhGias.Where(x => x.MaDeTai == id).Select(x => new { x.MaDiem, x.MaLich, x.LoaiDiem, x.NguoiCham.HoTen, x.DiemSo, x.DiemLiet, x.NhanXet, x.ThoiGianChot }).ToListAsync(ct);
            var rubricScores = await db.ChiTietDiems.Where(x => x.DiemDanhGia.MaDeTai == id).Select(x => new { x.MaDiem, x.MaTieuChi, x.Diem, x.NhanXet }).ToListAsync(ct);
            var defenses = await db.LichBaoVes.Where(x => x.MaDeTai == id).Select(x => new { x.LanBaoVe, x.HoiDong.TenHoiDong, x.PhongBaoVe, x.ThoiGianBatDau, x.NgayChotDiem, x.NgayXacNhanChinhSua, ketLuan = x.KetLuan == null ? null : x.KetLuan.ToString() }).ToListAsync(ct);
            var appeals = await db.PhucKhaos.Where(x => x.MaDeTai == id).Select(x => new { x.MaPhucKhao, x.TrangThai, x.LyDo, x.KetQua, x.NgayGui, x.NgayXuLy, x.DiemCu, x.DiemMoi }).ToListAsync(ct);
            var revisions = await db.PhienBanDeTais.Where(x => x.MaDeTai == id).Select(x => new { x.SoPhienBan, x.TenDeTai, x.MoTa, x.MucTieu, x.NgaySua, x.LyDoSua }).ToListAsync(ct);
            var reviews = await db.PhanBienTaiLieus.Where(x => x.TaiLieu.MaDeTai == id).Select(x => new { x.MaTaiLieu, x.SoVong, buocDuyet = x.BuocDuyet.ToString(), ketQua = x.KetQua.ToString(), x.NhanXet, x.ThoiGian }).ToListAsync(ct);
            var budgetEstimates = await db.DuToanKinhPhis.Where(x => x.MaDeTai == id).OrderByDescending(x => x.PhienBan).Select(x => new { x.PhienBan, x.TongDuToan, x.HanMucDuocCap, x.TrangThai, x.NgayDuyetKhoa }).ToListAsync(ct);
            var budgetExpenses = await db.KhoanChiKinhPhis.Where(x => x.MaDeTai == id).OrderByDescending(x => x.NgayTao).Select(x => new { x.LoaiGiaoDich, x.SoTienDeNghi, x.SoTienDuyet, x.TrangThai, x.MaThamChieuGiaiNgan, x.NgayGiaiNgan }).ToListAsync(ct);
            var audit = await db.NhatKyHeThongs.Where(x => x.MaDeTai == id).OrderByDescending(x => x.ThoiGian).Select(x => new { x.MaNhatKy, x.MaNguoiDung, x.HanhDong, x.LyDo, x.GiaTriCu, x.GiaTriMoi, x.ThoiGian }).ToListAsync(ct);
            archiveInfo = new { members, lecturers, scores, assessmentScores, rubricScores, defenses, appeals, revisions, reviews, budgetEstimates, budgetExpenses, audit };
        }
        return new { t.MaDeTai, t.TenDeTai, t.TrangThai, t.DaLuuTru, required = c == null || restricted ? Array.Empty<string>() : Required(c), history, acceptance, certificates, documents, missing, archiveInfo, score = (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin) || gate.Score?.NgayCongBo != null ? gate.Score?.DiemTong : null,
            gate = new { finalResult = gate.Score?.NgayCongBo != null || (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin) ? gate.Score?.KetQuaCuoi : null, scoreLocked = CompletionPolicy.ScoreLocked(gate.Score, gate.Defense), appealPending = gate.Pending, appealDeadline = gate.Appeal, correctionPending = CompletionPolicy.CorrectionPending(gate.Defense) },
            actions = new { submit = leader && open && h != null && CompletionPolicy.CanSubmit(h, Now) && t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru,
                supervisor = supervisor && open && h?.TrangThai == "DaNop" && t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru,
                review = role == VaiTroHeThong.Khoa && open && h?.TrangThai == "DaXacNhanGVHD" && t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru,
                returnForSupplement = role == VaiTroHeThong.Khoa && t.TrangThai == TrangThaiDeTai.ChoNghiemThu && h?.TrangThai == "DaKiemTra",
                failOverdue = role == VaiTroHeThong.Khoa && open && t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru && h != null && (h.TrangThai is "ChoNop" or "CanBoSung" or "QuaHan") && Now > CompletionPolicy.Deadline(h),
                extend = role == VaiTroHeThong.Khoa && open && t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru && h != null && c != null && CompletionPolicy.CanExtend(h, c.SoLanGiaHanHoSo, Now, (CompletionPolicy.Deadline(h) > Now ? CompletionPolicy.Deadline(h) : Now).AddSeconds(1)),
                accept = role == VaiTroHeThong.Khoa && t.TrangThai == TrangThaiDeTai.ChoNghiemThu && open && h?.TrangThai == "DaKiemTra",
                complete = role == VaiTroHeThong.Khoa && open && t.TrangThai == TrangThaiDeTai.NghiemThuDat } };
    }
    public async Task Submit(int id, int actor, int expected, DossierInput input, IFormFileCollection files, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await Topic(id, actor, VaiTroHeThong.SinhVien, ct); Require(await Leader(id, actor, ct), "Chỉ CNĐT được nộp hồ sơ.", 403);
        var h = await Expected(t, expected, ct); Require(t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru && CompletionPolicy.CanSubmit(h, Now) && await Eligible(t, ct), "Chưa đủ điều kiện hoặc đã quá hạn nộp hồ sơ.");
        var c = await Config(t.MaDot, ct) ?? throw Problem(409, "Thiếu cấu hình đợt."); var required = Required(c);
        var summary = Text(input.TomTatKetQua, "Tóm tắt kết quả");
        var documents = input.TaiLieu;
        var products = input.SanPham;
        if (documents is null || products is null || documents.Count is < 1 or > 30 || products.Count is < 1 or > 30 || documents.Any(d => d is null) || products.Any(p => p is null))
            throw Problem(422, "Cần ít nhất một tài liệu và một sản phẩm (tối đa 30 mỗi loại).");
        var types = documents.Select(d => CompletionPolicy.CanonicalDocumentType(Text(d.LoaiHoSo, "Loại hồ sơ", 30))).ToArray();
        Require(types.Distinct(StringComparer.OrdinalIgnoreCase).Count() == types.Length && types.All(x => x.All(ch => char.IsLetterOrDigit(ch) || ch == '_') && !new[] { "KhaiBaoSanPham", "BienBanNghiemThu", "ChungNhan", "KhongGianTaiLieu" }.Contains(x, StringComparer.OrdinalIgnoreCase)), "Loại hồ sơ không hợp lệ hoặc trùng.", 422);
        var missing = CompletionPolicy.Missing(required, types); Require(missing.Length == 0, "Thiếu hồ sơ: " + string.Join(", ", missing), 422);
        // First submission reuses the initialized empty row; later submissions create a fresh dossier, preserving previous versions.
        var old = h;
        if (h.TrangThai == "CanBoSung") { h = new HoSoLuuTru { MaDeTai = id, LanNop = old.LanNop + 1, HanNop = old.HanNop, HanNopMoi = old.HanNopMoi, SoLanGiaHan = old.SoLanGiaHan, NgayTao = Now }; db.HoSoLuuTrus.Add(h); }
        h.TrangThai = "DaNop"; h.NgayTao = Now; h.TomTatKetQua = summary; h.GhiChu = null; await db.SaveChangesAsync(ct);
        var docs = new Dictionary<string, TaiLieu>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in documents)
        {
            var type = CompletionPolicy.CanonicalDocumentType(item.LoaiHoSo); var upload = item.FileKey == null ? null : files.GetFile(item.FileKey);
            Require((item.MaTaiLieu.HasValue ? 1 : 0) + (upload != null ? 1 : 0) + (!string.IsNullOrWhiteSpace(item.Link) ? 1 : 0) == 1, $"{type}: chọn đúng một nguồn tài liệu.", 422);
            TaiLieu doc;
            if (item.MaTaiLieu.HasValue)
            {
                var aliases = CompletionPolicy.DocumentAliases(type);
                var existing = await db.TaiLieus.SingleOrDefaultAsync(d => d.MaTaiLieu == item.MaTaiLieu && d.MaDeTai == id && aliases.Contains(d.LoaiTaiLieu.ToLower()), ct) ?? throw Problem(422, "Tài liệu không thuộc đề tài hoặc sai loại.");
                if (type.Equals("BaoCaoCuoiKy", StringComparison.OrdinalIgnoreCase))
                {
                    // Versions are scoped to the original type code. Compare timestamps across legacy aliases.
                    var existingType = existing.LoaiTaiLieu.ToLowerInvariant();
                    var hasNewer = await db.TaiLieus.AnyAsync(d => d.MaDeTai == id && aliases.Contains(d.LoaiTaiLieu.ToLower()) &&
                        ((d.LoaiTaiLieu.ToLower() == existingType && d.PhienBan > existing.PhienBan) ||
                         (d.LoaiTaiLieu.ToLower() != existingType &&
                          (d.NgayNop > existing.NgayNop || (d.NgayNop == existing.NgayNop && d.MaTaiLieu > existing.MaTaiLieu)))), ct);
                    Require(!hasNewer, "Phải chọn báo cáo cuối kỳ phiên bản mới nhất.", 422);
                }
                Require(existing.KieuNguon == KieuNguonTaiLieu.Tep || (CompletionPolicy.IsSafeLink(existing.DuongDan) && !string.IsNullOrWhiteSpace(existing.Snapshot)), "Liên kết cũ thiếu snapshot.", 422);
                doc = existing;
            }
            else doc = await NewDocument(t, actor, type, item.Link, item.Snapshot, upload, null, ct);
            docs[type] = doc; db.ChiTietHoSoLuuTrus.Add(new ChiTietHoSoLuuTru { MaHoSo = h.MaHoSo, MaTaiLieu = doc.MaTaiLieu, LoaiHoSo = type, BatBuoc = required.Contains(type, StringComparer.OrdinalIgnoreCase) });
        }
        foreach (var p in products)
        {
            var name = Text(p.TenSanPham, "Tên sản phẩm", 250); var type = Text(p.LoaiSanPham, "Loại sản phẩm", 30);
            Require(type is "BaoCao" or "SourceCode" or "BaiBao" or "Khac", "Loại sản phẩm không hợp lệ.", 422);
            Require(p.MoTa == null || p.MoTa.Length <= 4000, "Mô tả sản phẩm tối đa 4000 ký tự.", 422);
            // A declaration document anchors each product to this submission without adding schema fields.
            TaiLieu? evidence = null;
            if (!string.IsNullOrWhiteSpace(p.LoaiHoSo)) Require(docs.TryGetValue(CompletionPolicy.CanonicalDocumentType(p.LoaiHoSo), out evidence), "Minh chứng sản phẩm không thuộc lần nộp.", 422);
            var declaration = await NewDocument(t, actor, "KhaiBaoSanPham", null, null, null, Html("Khai báo sản phẩm", $"<p>{Enc(name)} ({Enc(type)})</p><p>{Enc(p.MoTa)}</p><p>Minh chứng: {evidence?.MaTaiLieu.ToString() ?? "Không đính kèm"}</p>"), ct);
            declaration.GhiChu = JsonSerializer.Serialize(new { loaiHoSo = p.LoaiHoSo == null ? null : CompletionPolicy.CanonicalDocumentType(p.LoaiHoSo), maTaiLieu = evidence?.MaTaiLieu }, Json);
            db.ChiTietHoSoLuuTrus.Add(new ChiTietHoSoLuuTru { MaHoSo = h.MaHoSo, MaTaiLieu = declaration.MaTaiLieu, LoaiHoSo = "KhaiBaoSanPham", BatBuoc = false });
            db.SanPhamDauRas.Add(new SanPhamDauRa { MaDeTai = id, TenSanPham = name, LoaiSanPham = type, MoTa = p.MoTa, MaTaiLieu = declaration.MaTaiLieu, NgayKhaiBao = Now });
        }
        Audit(actor, id, "NopHoSoLuuTru", new { old.MaHoSo }, new { h.MaHoSo, h.LanNop, types });
        await Notify(await Supervisors(id, ct), id, "Hồ sơ cần xác nhận", t.TenDeTai, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task Review(int id, int actor, bool faculty, DecisionInput input, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await Topic(id, actor, faculty ? VaiTroHeThong.Khoa : VaiTroHeThong.GiangVien, ct);
        if (!faculty) Require(await Supervisor(id, actor, ct), "Chỉ GVHD của đề tài được xác nhận.", 403);
        var h = await Expected(t, input.MaHoSo, ct);
        Require(t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru && h.TrangThai == (faculty ? "DaXacNhanGVHD" : "DaNop") && await Eligible(t, ct), "Hồ sơ không ở bước xử lý hợp lệ.");
        var c = await Config(t.MaDot, ct) ?? throw Problem(409, "Thiếu cấu hình đợt."); var reason = input.ChapNhan ? input.LyDo?.Trim() : Text(input.LyDo, "Lý do bổ sung"); Require(reason == null || reason.Length <= 4000, "Nhận xét tối đa 4000 ký tự.", 422);
        if (input.ChapNhan) await EnsureComplete(h, c, ct);
        var before = h.TrangThai; h.TrangThai = input.ChapNhan ? (faculty ? "DaKiemTra" : "DaXacNhanGVHD") : "CanBoSung"; h.GhiChu = reason;
        if (faculty) { h.MaNguoiKiemTraKhoa = actor; h.NgayKiemTraKhoa = Now; if (input.ChapNhan) Transition(t, TrangThaiDeTai.ChoNghiemThu, actor, "KhoaKiemTraHoSo"); }
        else { h.MaNguoiXacNhanGVHD = actor; h.NgayXacNhanGVHD = input.ChapNhan ? Now : null; }
        await db.ChiTietHoSoLuuTrus.Where(d => d.MaHoSo == h.MaHoSo).ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThaiKiemTra, input.ChapNhan ? "Dat" : "CanBoSung"), ct);
        Audit(actor, id, faculty ? "KhoaKiemTraHoSo" : "GVHDXacNhanHoSo", new { trangThai = before }, new { h.MaHoSo, h.TrangThai }, reason, input.ChapNhan ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject);
        await Notify(await Students(id, ct), id, input.ChapNhan ? "Hồ sơ đã được xác nhận" : "Hồ sơ cần bổ sung", t.TenDeTai + " · " + reason, ct);
        if (!faculty && input.ChapNhan) await Notify(await Faculty(ct), id, "Hồ sơ chờ Khoa kiểm tra", t.TenDeTai, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task Extend(int id, int actor, ExtensionInput input, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await Topic(id, actor, VaiTroHeThong.Khoa, ct); var h = await Expected(t, input.MaHoSo, ct); var c = await Config(t.MaDot, ct) ?? throw Problem(409, "Thiếu cấu hình đợt.");
        var next = input.HanMoi.ToUniversalTime(); var reason = Text(input.LyDo, "Lý do gia hạn");
        Require(t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru && await Eligible(t, ct) && CompletionPolicy.CanExtend(h, c.SoLanGiaHanHoSo, Now, next), "Không thể gia hạn hoặc đã hết số lần.");
        var acceptanceDeadline = await Milestone(t.MaDot, "NghiemThu", ct); Require(acceptanceDeadline.HasValue && next < acceptanceDeadline.Value, "Hạn mới phải trước hạn nghiệm thu.", 422);
        var previous = new { h.HanNopMoi, h.SoLanGiaHan, h.TrangThai }; h.HanNopMoi = next; h.SoLanGiaHan++;
        if (h.TrangThai == "QuaHan") h.TrangThai = await db.ChiTietHoSoLuuTrus.AnyAsync(d => d.MaHoSo == h.MaHoSo, ct) ? "CanBoSung" : "ChoNop";
        Audit(actor, id, "GiaHanHoSo", previous, new { h.HanNopMoi, h.SoLanGiaHan, h.TrangThai }, reason, HanhDongNhatKy.Approve);
        await Notify(await Students(id, ct), id, "Hồ sơ được gia hạn", $"{t.TenDeTai}: {next.ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy HH:mm} · {reason}", ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    private async Task<NghiemThu> RecordAcceptance(DeTai t, int? actor, bool pass, string? reason, NguyenNhanKhongDat? cause, CancellationToken ct)
    {
        Require(!await db.NghiemThus.AnyAsync(n => n.MaDeTai == t.MaDeTai && n.NgayChot != null, ct), "Đề tài đã chốt nghiệm thu.");
        var next = (await db.NghiemThus.Where(n => n.MaDeTai == t.MaDeTai).MaxAsync(n => (int?)n.LanNghiemThu, ct) ?? 0) + 1;
        var record = new NghiemThu { MaDeTai = t.MaDeTai, LanNghiemThu = next, KetQua = pass ? KetQuaNghiemThu.Dat : KetQuaNghiemThu.KhongDat, MaNguoiDanhGia = actor, LyDoKhongDat = pass ? null : reason, NguyenNhanKhongDat = cause, NhanXet = reason, NgayDanhGia = Now, NgayChot = Now };
        var doc = await NewDocument(t, actor ?? t.MaNguoiTao, "BienBanNghiemThu", null, null, null, Html("Biên bản nghiệm thu", $"<p>Đề tài #{t.MaDeTai}: {Enc(t.TenDeTai)}</p><p>Kết quả: {(pass ? "Đạt" : "Không đạt")}</p><p>Ngày: {Now.ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy}</p><p>Điểm tổng: {Enc((await Gate(t, ct)).Score?.DiemTong?.ToString())}</p><p>{Enc(reason)}</p>"), ct);
        record.MaBienBan = doc.MaTaiLieu; db.NghiemThus.Add(record); await db.SaveChangesAsync(ct);
        Transition(t, pass ? TrangThaiDeTai.NghiemThuDat : TrangThaiDeTai.KhongDatNghiemThu, actor, pass ? "NghiemThuDat" : "NghiemThuKhongDat", reason);
        if (!pass)
        {
            t.DaLuuTru = false; t.NgayLuuTru = null;
            var c = await Config(t.MaDot, ct) ?? throw Problem(409, "Thiếu cấu hình lệnh cấm."); Require(c.SoDotCamDangKy >= 1, "Số đợt cấm không hợp lệ.");
            foreach (var student in await Students(t.MaDeTai, ct)) db.CamDangKys.Add(new CamDangKy { MaSinhVien = student, MaDeTai = t.MaDeTai, MaDotPhatSinh = t.MaDot, SoDotBiCam = c.SoDotCamDangKy, TrangThai = TrangThaiCamDangKy.ChoHieuLuc, NgayTao = Now, MaNghiemThu = record.MaNghiemThu });
            await Notify(await Students(t.MaDeTai, ct), t.MaDeTai, "Không đạt nghiệm thu – hạn chế đăng ký", $"{t.TenDeTai}: {reason}. Cấm {c.SoDotCamDangKy} đợt tiếp theo.", ct);
        }
        else await Notify(await Students(t.MaDeTai, ct), t.MaDeTai, "Nghiệm thu đạt", t.TenDeTai, ct);
        return record;
    }
    public async Task Accept(int id, int actor, DecisionInput input, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await Topic(id, actor, VaiTroHeThong.Khoa, ct); var h = await Expected(t, input.MaHoSo, ct);
        Require(t.TrangThai == TrangThaiDeTai.ChoNghiemThu && h.TrangThai == "DaKiemTra" && h.NgayXacNhanGVHD.HasValue && h.NgayKiemTraKhoa.HasValue && await Eligible(t, ct), "Chưa đủ điều kiện nghiệm thu.");
        if (input.ChapNhan)
        {
            await EnsureComplete(h, await Config(t.MaDot, ct) ?? throw Problem(409, "Thiếu cấu hình đợt."), ct);
            var budgetCfg = await db.CauHinhKinhPhiDots.AsNoTracking().SingleOrDefaultAsync(c => c.MaDot == t.MaDot, ct);
            var hasPendingEst = await db.DuToanKinhPhis.AsNoTracking().AnyAsync(d => d.MaDeTai == id && (d.TrangThai == BudgetPolicy.EstimatePendingSupervisor || d.TrangThai == BudgetPolicy.EstimatePendingFaculty), ct);
            var expenseRows = await db.KhoanChiKinhPhis.AsNoTracking().Where(k => k.MaDeTai == id).Select(k => new ExpenseLedgerRow(k.LoaiGiaoDich, k.TrangThai, k.SoTienDeNghi, k.SoTienDuyet)).ToListAsync(ct);
            var budgetBlocking = BudgetPolicy.GetSettlementBlockingReasons(budgetCfg?.BatBuocQuyetToanTruocNghiemThu ?? true, hasPendingEst, expenseRows);
            Require(budgetBlocking.Count == 0, string.Join(" ", budgetBlocking));
        }
        Require(input.LyDo == null || input.LyDo.Length <= 4000, "Nhận xét tối đa 4000 ký tự.", 422);
        await RecordAcceptance(t, actor, input.ChapNhan, input.ChapNhan ? input.LyDo : Text(input.LyDo, "Lý do không đạt"), input.ChapNhan ? null : NguyenNhanKhongDat.KhoaNghiemThuKhongDat, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task ReturnForSupplement(int id, int actor, DecisionInput input, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await Topic(id, actor, VaiTroHeThong.Khoa, ct); var h = await Expected(t, input.MaHoSo, ct);
        Require(!t.DaLuuTru && !t.DaHuy && t.TrangThai == TrangThaiDeTai.ChoNghiemThu && h.TrangThai == "DaKiemTra", "Hồ sơ không ở bước chờ nghiệm thu.");
        var reason = Text(input.LyDo, "Lý do bổ sung"); h.TrangThai = "CanBoSung"; h.GhiChu = reason;
        h.MaNguoiKiemTraKhoa = actor; h.NgayKiemTraKhoa = Now;
        await db.ChiTietHoSoLuuTrus.Where(d => d.MaHoSo == h.MaHoSo).ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThaiKiemTra, "CanBoSung"), ct);
        Transition(t, TrangThaiDeTai.ChoNopHoSoLuuTru, actor, "TraHoSoTruocNghiemThu", reason);
        await Notify(await Students(id, ct), id, "Hồ sơ cần bổ sung trước nghiệm thu", reason, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task FailOverdue(int id, int actor, DecisionInput input, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await Topic(id, actor, VaiTroHeThong.Khoa, ct); var h = await Expected(t, input.MaHoSo, ct);
        Require(t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru && await Eligible(t, ct) && (h.TrangThai is "ChoNop" or "CanBoSung" or "QuaHan") && Now > CompletionPolicy.Deadline(h), "Hồ sơ chưa quá hạn hoặc đã được xử lý.");
        h.TrangThai = "QuaHan"; await RecordAcceptance(t, actor, false, Text(input.LyDo, "Lý do không gia hạn/không đạt"), NguyenNhanKhongDat.QuaHanNopHoSo, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task Complete(int id, int actor, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await Topic(id, actor, VaiTroHeThong.Khoa, ct); Require(t.TrangThai == TrangThaiDeTai.NghiemThuDat && !t.DaLuuTru && await Eligible(t, ct), "Chưa đủ điều kiện hoàn tất.");
        var n = await db.NghiemThus.SingleOrDefaultAsync(n => n.MaDeTai == id && n.NgayChot != null && n.KetQua == KetQuaNghiemThu.Dat, ct) ?? throw Problem(409, "Chưa có nghiệm thu đạt đã khóa.");
        var h = await Latest(id, ct) ?? throw Problem(409, "Thiếu hồ sơ."); Require(h.TrangThai == "DaKiemTra", "Hồ sơ chưa được kiểm tra."); await EnsureComplete(h, await Config(t.MaDot, ct) ?? throw Problem(409, "Thiếu cấu hình đợt."), ct);
        var members = await Students(id, ct); Require(members.Length > 0, "Không có thành viên để cấp chứng nhận."); var names = await db.NguoiDungs.Where(u => members.Contains(u.MaNguoiDung)).OrderBy(u => u.MaSo).Select(u => u.HoTen + " (" + u.MaSo + ")").ToListAsync(ct);
        var code = $"CN-{id}-{Guid.NewGuid():N}"; var doc = await NewDocument(t, actor, "ChungNhan", null, null, null, Html("Giấy chứng nhận hoàn thành đề tài NCKH", $"<p>Số hiệu: {code}</p><p>Chứng nhận: {Enc(string.Join(", ", names))}</p><p>Đã hoàn thành đề tài: {Enc(t.TenDeTai)}</p><p>Ngày cấp: {Now.ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy}</p><p>Bản chứng nhận điện tử của hệ thống (chưa ký số).</p>"), ct);
        db.ChungNhans.Add(new ChungNhan { MaDeTai = id, MaNghiemThu = n.MaNghiemThu, MaTaiLieu = doc.MaTaiLieu, SoHieu = code, MaNguoiCap = actor, NgayCap = Now, TrangThai = "DaCap" });
        h.TrangThai = "HoanTat"; Transition(t, TrangThaiDeTai.HoanTat, actor, "XacNhanHoanTat"); Transition(t, TrangThaiDeTai.LuuTru, actor, "LuuTruDeTai"); t.DaLuuTru = true; t.NgayLuuTru = Now;
        await Notify(members.Concat(await Supervisors(id, ct)), id, "Đề tài đã hoàn tất", $"{t.TenDeTai} · Chứng nhận {code}", ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task<object> Bans(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var q = db.CamDangKys.AsNoTracking(); if (role == VaiTroHeThong.SinhVien) q = q.Where(b => b.MaSinhVien == actor);
        return await q.OrderByDescending(b => b.NgayTao).Select(b => new { b.MaCam, b.MaSinhVien, b.SinhVien.HoTen, b.SinhVien.MaSo, b.MaDeTai, b.DeTai.TenDeTai, dotPhatSinh = b.DotPhatSinh.TenDot, dotBatDau = b.DotBatDau == null ? null : b.DotBatDau.TenDot, b.SoDotBiCam, trangThai = b.TrangThai.ToString(), b.LyDoMienTru, b.NgayMienTru }).ToListAsync(ct);
    }
    public async Task Exempt(int id, int actor, string? reason, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var ban = await db.CamDangKys.SingleOrDefaultAsync(b => b.MaCam == id, ct) ?? throw Problem(404, "Không tìm thấy lệnh cấm.");
        Require(ban.TrangThai is TrangThaiCamDangKy.ChoHieuLuc or TrangThaiCamDangKy.DangHieuLuc, "Lệnh cấm không còn hiệu lực hoặc đã miễn trừ."); var why = Text(reason, "Lý do miễn trừ"); var before = ban.TrangThai.ToString();
        ban.TrangThai = TrangThaiCamDangKy.MienTru; ban.MaNguoiMienTru = actor; ban.LyDoMienTru = why; ban.NgayMienTru = Now;
        Audit(actor, ban.MaDeTai, "MienTruCamDangKy", new { ban.MaCam, trangThai = before }, new { ban.MaCam, trangThai = ban.TrangThai.ToString(), ban.MaSinhVien }, why, HanhDongNhatKy.Approve);
        await Notify(new[] { ban.MaSinhVien }, ban.MaDeTai, "Đã miễn trừ lệnh cấm đăng ký", why, ct); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task<TaiLieu> Document(int topic, int docId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var t = await Topic(topic, actor, role, ct); Require(t.TrangThai != TrangThaiDeTai.KhongDatNghiemThu || role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin, "Không có quyền xem hồ sơ không đạt.", 403);
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin) && !t.DaLuuTru)
            Require(await db.HoSoLuuTrus.AnyAsync(h => h.MaDeTai == topic, ct), "Chưa mở hồ sơ lưu trữ.", 403);
        return await db.TaiLieus.AsNoTracking().SingleOrDefaultAsync(d => d.MaTaiLieu == docId && d.MaDeTai == topic && d.LoaiTaiLieu != "KhongGianTaiLieu", ct) ?? throw Problem(404, "Không tìm thấy tài liệu.");
    }
    // Background transition. Never invent upstream score/appeal data.
    public async Task Tick(int id, CancellationToken ct)
    {
        await using var tx = await BeginWrite(ct);
        var t = await db.DeTais.SingleOrDefaultAsync(t => t.MaDeTai == id, ct); if (t == null || t.DaLuuTru || TrangThaiDeTai.IsTerminal(t.TrangThai)) return;
        var c = await Config(t.MaDot, ct); if (c == null) return;
        var g = await Gate(t, ct); var h = await Latest(id, ct);
        if (t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru && !t.DaHuy && CompletionPolicy.CanOpen(g.Score, g.Defense, g.Pending, g.Appeal, Now) && h != null && (h.TrangThai is "ChoNop" or "CanBoSung" or "QuaHan"))
        {
            var deadline = CompletionPolicy.Deadline(h); var days = (int)Math.Ceiling((deadline - Now).TotalDays);
            if (Now > deadline)
            {
                if (h.SoLanGiaHan >= c.SoLanGiaHanHoSo) { h.TrangThai = "QuaHan"; await RecordAcceptance(t, null, false, "Quá hạn nộp hồ sơ lưu trữ, hết lượt gia hạn.", NguyenNhanKhongDat.QuaHanNopHoSo, ct); }
                else { if (h.TrangThai != "QuaHan") { var previous = h.TrangThai; h.TrangThai = "QuaHan"; Audit(null, id, "QuaHanHoSo", new { trangThai = previous }, new { h.MaHoSo, h.TrangThai }); } await Notify(await Faculty(ct), id, "Quá hạn hồ sơ lưu trữ", t.TenDeTai, ct, $"archive:{id}:{h.MaHoSo}:{h.SoLanGiaHan}:late"); }
            }
            else if (days is 7 or 3 or 1) await Notify(await Students(id, ct), id, $"Còn {days} ngày nộp hồ sơ lưu trữ", t.TenDeTai, ct, $"archive:{id}:{h.MaHoSo}:{h.SoLanGiaHan}:T{days}");
        }
        else if (h == null && !t.DaHuy && t.KhoaNhomVaGVHD && CompletionPolicy.CanOpen(g.Score, g.Defense, g.Pending, g.Appeal, Now))
        {
            var deadline = await Milestone(t.MaDot, "HoSoLuuTru", ct); if (!deadline.HasValue) return;
            db.HoSoLuuTrus.Add(new HoSoLuuTru { MaDeTai = id, HanNop = deadline.Value, NgayTao = Now }); Transition(t, TrangThaiDeTai.ChoNopHoSoLuuTru, null, "MoHoSoLuuTru");
            await Notify(await Students(id, ct), id, "Mở nộp hồ sơ lưu trữ", t.TenDeTai, ct);
        }
        else if (h == null && t.KhoaNhomVaGVHD && g.Defense is { } defense && !g.Pending)
        {
            if (CompletionPolicy.CorrectionPending(defense) && defense.HanChinhSua is { } correction && defense.NgayChotDiem.HasValue)
            {
                if (Now > correction)
                    await RecordAcceptance(t, null, false, "Quá hạn chỉnh sửa sau bảo vệ.", NguyenNhanKhongDat.QuaHanChinhSua, ct);
                else
                {
                    var days = (int)Math.Ceiling((correction - Now).TotalDays);
                    if (days is 7 or 3 or 1)
                        await Notify(await Students(id, ct), id, $"Còn {days} ngày hoàn tất chỉnh sửa sau bảo vệ", t.TenDeTai, ct, $"correction:{id}:{defense.MaLich}:T{days}");
                }
            }
            else if (CompletionPolicy.ScoreLocked(g.Score, defense) && g.Score!.KetQuaCuoi == "KhongDat" && g.Appeal.HasValue && Now > g.Appeal.Value && defense.LanBaoVe >= 1 + c.SoLanBaoVeLaiToiDa)
                await RecordAcceptance(t, null, false, "Không đạt sau phúc khảo và hết lượt bảo vệ lại.", NguyenNhanKhongDat.KhongDatSauPhucKhao, ct);
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task<int[]> Candidates(CancellationToken ct) => await db.DeTais.AsNoTracking().Where(t => !t.DaLuuTru && t.TrangThai != TrangThaiDeTai.KhongDatNghiemThu && t.TrangThai != TrangThaiDeTai.NghiemThuDat && (t.TrangThai == TrangThaiDeTai.ChoNopHoSoLuuTru || t.LichBaoVes.Any(l => l.NgayChotDiem != null))).Select(t => t.MaDeTai).ToArrayAsync(ct);
}
