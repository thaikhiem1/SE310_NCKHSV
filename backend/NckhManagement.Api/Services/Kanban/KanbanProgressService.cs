using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Midterm;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.Kanban;

/// <summary>Bộ lọc danh sách tiến độ. Bỏ trống trường nào thì không lọc theo trường đó.</summary>
public sealed class KanbanProgressQuery
{
    public int? MaDot { get; set; }
    public int? MaGiangVien { get; set; }
    public int? MaDeTai { get; set; }
    public string? TuKhoa { get; set; }
    /// <summary>Chỉ nhóm có ít nhất một task quá hạn.</summary>
    public bool ChiQuaHan { get; set; }
    /// <summary>Chỉ nhóm chưa có sprint nào đang chạy.</summary>
    public bool ChuaCoSprint { get; set; }
    /// <summary>quaHan (mặc định), tienDo hoặc ten.</summary>
    public string? SapXep { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed record KanbanProgressItem(
    int MaDeTai, string TenDeTai, int MaDot, string TenDot, string TruongNhom, int SoThanhVien, string GVHD,
    int TongTask, int TaskXong, int ChoDuyet, int QuaHan, int TienDo,
    string? SprintDangChay, DateTimeOffset? HanSprint, string? MilestoneGanNhat, DateTimeOffset? HanMilestone,
    string GiuaKy);

public sealed record KanbanProgressSummary(int SoNhom, int NhomQuaHan, int NhomChuaCoSprint, int TongTaskQuaHan);

public sealed record KanbanProgressPage(KanbanProgressItem[] Items, int Total, int Page, int PageSize, KanbanProgressSummary TongHop);

public sealed record KanbanFilterOption(int Ma, string Ten);

public sealed record KanbanProgressFilters(KanbanFilterOption[] Dots, KanbanFilterOption[] GiangViens);

/// <summary>Khoa theo dõi tiến độ Kanban của các nhóm (chỉ đọc) và xuất file Excel.</summary>
public sealed class KanbanProgressService(AppDbContext db, TimeProvider clock)
{
    private const int MaxPageSize = 100;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private static void RequireFaculty(VaiTroHeThong role)
    {
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw Problem(403, "Chỉ Khoa theo dõi tiến độ các nhóm.");
    }

    // ----- Dữ liệu nền -----

    private sealed record TopicRow(
        int MaDeTai, string TenDeTai, int MaDot, string TenDot, string TruongNhom, int SoThanhVien, int MaGVHD, string GVHD);

    /// <param name="Midterm">Trạng thái báo cáo giữa kỳ theo từng đề tài (ChuaNop, ChoDuyet, CanSua, DaDuyet, KhongYeuCau).</param>
    private sealed record Loaded(
        List<TopicRow> Topics, List<GiaiDoan> Phases, List<TaskRow> Tasks, Dictionary<int, string> Midterm);

    private sealed record TaskRow(
        int MaCongViec, int MaGiaiDoan, string TieuDe, TrangThaiCongViec TrangThai, string? NguoiNhan,
        DateTimeOffset? HanChot, string NguoiTao, DateTimeOffset NgayTao, int SoBinhLuan);

    private async Task<Loaded> LoadAsync(KanbanProgressQuery q, CancellationToken ct)
    {
        var source = db.DeTais.AsNoTracking().Where(t => !t.DaHuy && t.TrangThai == TrangThaiDeTai.DangThucHien);
        if (q.MaDeTai is { } topicId) source = source.Where(t => t.MaDeTai == topicId);
        if (q.MaDot is { } roundId) source = source.Where(t => t.MaDot == roundId);
        if (q.MaGiangVien is { } lecturerId)
            source = source.Where(t => t.VaiTroGiangViens.Any(v => v.MaGiangVien == lecturerId &&
                v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null));
        if (!string.IsNullOrWhiteSpace(q.TuKhoa))
        {
            var pattern = $"%{q.TuKhoa.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            source = source.Where(t => EF.Functions.ILike(t.TenDeTai, pattern));
        }

        var rows = await source.Select(t => new
        {
            t.MaDeTai, t.TenDeTai, t.MaDot, TenDot = t.DotDangKy.TenDot,
            Group = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa).Select(g => new
            {
                g.MaTruongNhom,
                Leader = g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")",
                Members = g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(m => m.MaSinhVien).ToList()
            }).FirstOrDefault(),
            Gvhd = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
                .Select(v => new { v.MaGiangVien, Name = v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")" }).FirstOrDefault()
        }).OrderBy(t => t.MaDeTai).ToListAsync(ct);

        var topics = rows.Select(r =>
        {
            var members = new HashSet<int>(r.Group?.Members ?? []);
            if (r.Group is not null) members.Add(r.Group.MaTruongNhom);
            return new TopicRow(r.MaDeTai, r.TenDeTai, r.MaDot, r.TenDot, r.Group?.Leader ?? "", members.Count,
                r.Gvhd?.MaGiangVien ?? 0, r.Gvhd?.Name ?? "");
        }).ToList();
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var phases = ids.Count == 0 ? [] : await db.GiaiDoans.AsNoTracking().Where(p => ids.Contains(p.MaDeTai) && !p.DaXoa).ToListAsync(ct);
        var phaseIds = phases.Select(p => p.MaGiaiDoan).ToList();
        // Sắp xếp trên truy vấn trước khi chiếu, vì EF không dịch được sắp xếp theo thuộc tính của record dựng trong truy vấn.
        var taskRows = phaseIds.Count == 0 ? [] : await db.CongViecs.AsNoTracking().Where(c => !c.DaXoa && phaseIds.Contains(c.MaGiaiDoan))
            .OrderBy(c => c.MaGiaiDoan).ThenBy(c => c.HanChot == null).ThenBy(c => c.HanChot).ThenBy(c => c.NgayTao)
            .Select(c => new
            {
                c.MaCongViec, c.MaGiaiDoan, c.TieuDe, c.TrangThai,
                NguoiNhan = c.NguoiNhan != null ? c.NguoiNhan.HoTen : null, c.HanChot, NguoiTao = c.NguoiTao.HoTen, c.NgayTao,
                SoBinhLuan = db.BinhLuans.Count(b => b.MaCongViec == c.MaCongViec && !b.DaAn)
            }).ToListAsync(ct);
        var tasks = taskRows.Select(c => new TaskRow(c.MaCongViec, c.MaGiaiDoan, c.TieuDe, c.TrangThai, c.NguoiNhan,
            c.HanChot, c.NguoiTao, c.NgayTao, c.SoBinhLuan)).ToList();
        var midterm = await LoadMidtermAsync(topics, ids, ct);
        return new Loaded(topics, phases, tasks, midterm);
    }

    /// <summary>Trạng thái giữa kỳ của từng đề tài: dựa trên bản nộp mới nhất và kết quả duyệt của GVHD.</summary>
    private async Task<Dictionary<int, string>> LoadMidtermAsync(List<TopicRow> topics, List<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var rounds = topics.Select(t => t.MaDot).Distinct().ToList();
        var enabled = (await db.CauHinhDots.AsNoTracking().Where(c => rounds.Contains(c.MaDot))
            .Select(c => new { c.MaDot, c.BatBaoCaoGiuaKy }).ToListAsync(ct)).ToDictionary(c => c.MaDot, c => c.BatBaoCaoGiuaKy);
        var docs = await db.TaiLieus.AsNoTracking().Where(d => ids.Contains(d.MaDeTai) && d.LoaiTaiLieu == MidtermPolicy.DocumentType)
            .Select(d => new { d.MaDeTai, d.MaTaiLieu, d.PhienBan }).ToListAsync(ct);
        var reviews = await db.PhanBienTaiLieus.AsNoTracking()
            .Where(r => ids.Contains(r.TaiLieu.MaDeTai) && r.TaiLieu.LoaiTaiLieu == MidtermPolicy.DocumentType &&
                r.BuocDuyet == BuocDuyetTaiLieu.GVHDDuyetGiuaKy)
            .Select(r => new { r.MaTaiLieu, r.KetQua, r.ThoiGian }).ToListAsync(ct);
        return topics.ToDictionary(t => t.MaDeTai, t =>
        {
            var latest = docs.Where(d => d.MaDeTai == t.MaDeTai).OrderByDescending(d => d.PhienBan).FirstOrDefault();
            if (latest is null) return enabled.GetValueOrDefault(t.MaDot) ? MidtermPolicy.NotSubmitted : MidtermPolicy.NotRequired;
            var review = reviews.Where(r => r.MaTaiLieu == latest.MaTaiLieu).OrderByDescending(r => r.ThoiGian).FirstOrDefault();
            return MidtermPolicy.Status(true, review is not null, review?.KetQua.ToString());
        });
    }

    private KanbanProgressItem[] BuildItems(Loaded data)
    {
        var now = clock.GetUtcNow();
        return data.Topics.Select(t =>
        {
            var phases = data.Phases.Where(p => p.MaDeTai == t.MaDeTai).ToList();
            var sprintIds = phases.Where(p => p.LoaiGiaiDoan == LoaiGiaiDoan.Sprint).Select(p => p.MaGiaiDoan).ToHashSet();
            var tasks = data.Tasks.Where(x => sprintIds.Contains(x.MaGiaiDoan)).ToList();
            var done = tasks.Count(x => x.TrangThai == TrangThaiCongViec.HoanThanh);
            var overdue = tasks.Count(x => x.TrangThai != TrangThaiCongViec.HoanThanh && x.HanChot is { } due && due < now);
            var running = phases.FirstOrDefault(p => p.LoaiGiaiDoan == LoaiGiaiDoan.Sprint && p.TrangThai == TrangThaiGiaiDoan.DangChay);
            var milestone = phases.Where(p => p.LoaiGiaiDoan == LoaiGiaiDoan.Milestone && p.TrangThai == TrangThaiGiaiDoan.Mo)
                .OrderBy(p => p.NgayKetThuc).FirstOrDefault();
            return new KanbanProgressItem(t.MaDeTai, t.TenDeTai, t.MaDot, t.TenDot, t.TruongNhom, t.SoThanhVien, t.GVHD,
                tasks.Count, done, tasks.Count(x => x.TrangThai == TrangThaiCongViec.ChoDuyet), overdue,
                KanbanPolicy.Progress(done, tasks.Count), running?.TenGiaiDoan, running?.NgayKetThuc,
                milestone?.TenGiaiDoan, milestone?.NgayKetThuc, data.Midterm.GetValueOrDefault(t.MaDeTai, MidtermPolicy.NotRequired));
        }).ToArray();
    }

    private static IEnumerable<KanbanProgressItem> Filter(IEnumerable<KanbanProgressItem> items, KanbanProgressQuery q)
    {
        if (q.ChiQuaHan) items = items.Where(i => i.QuaHan > 0);
        if (q.ChuaCoSprint) items = items.Where(i => i.SprintDangChay is null);
        return q.SapXep switch
        {
            "tienDo" => items.OrderBy(i => i.TienDo).ThenBy(i => i.TenDeTai),
            "ten" => items.OrderBy(i => i.TenDeTai),
            _ => items.OrderByDescending(i => i.QuaHan).ThenBy(i => i.TienDo).ThenBy(i => i.TenDeTai)
        };
    }

    // ----- Danh sách và bộ lọc -----

    public async Task<KanbanProgressFilters> FiltersAsync(VaiTroHeThong role, CancellationToken ct)
    {
        RequireFaculty(role);
        var topics = db.DeTais.AsNoTracking().Where(t => !t.DaHuy && t.TrangThai == TrangThaiDeTai.DangThucHien);
        var dots = await topics.Select(t => new { t.MaDot, t.DotDangKy.TenDot }).Distinct().OrderBy(d => d.TenDot).ToListAsync(ct);
        var lecturers = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null &&
                topics.Any(t => t.MaDeTai == v.MaDeTai))
            .Select(v => new { v.MaGiangVien, Name = v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")" })
            .Distinct().OrderBy(l => l.Name).ToListAsync(ct);
        return new KanbanProgressFilters(dots.Select(d => new KanbanFilterOption(d.MaDot, d.TenDot)).ToArray(),
            lecturers.Select(l => new KanbanFilterOption(l.MaGiangVien, l.Name)).ToArray());
    }

    public async Task<KanbanProgressPage> ListAsync(KanbanProgressQuery q, VaiTroHeThong role, CancellationToken ct)
    {
        RequireFaculty(role);
        var all = BuildItems(await LoadAsync(q, ct));
        var summary = new KanbanProgressSummary(all.Length, all.Count(i => i.QuaHan > 0),
            all.Count(i => i.SprintDangChay is null), all.Sum(i => i.QuaHan));
        var filtered = Filter(all, q).ToList();
        var size = Math.Clamp(q.PageSize, 1, MaxPageSize);
        var page = Math.Max(1, q.Page);
        return new KanbanProgressPage(filtered.Skip((page - 1) * size).Take(size).ToArray(), filtered.Count, page, size, summary);
    }

    // ----- Xuất Excel -----

    /// <summary>Xuất toàn bộ nhóm khớp bộ lọc (hoặc một nhóm nếu có <c>MaDeTai</c>) thành file xlsx ba sheet.</summary>
    public async Task<(byte[] Content, string FileName)> ExportAsync(KanbanProgressQuery q, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        RequireFaculty(role);
        var data = await LoadAsync(q, ct);
        var items = Filter(BuildItems(data), q).ToList();
        if (q.MaDeTai is not null && items.Count == 0) throw Problem(404, "Không tìm thấy đề tài đang thực hiện.");
        var keep = items.Select(i => i.MaDeTai).ToHashSet();
        var topics = data.Topics.Where(t => keep.Contains(t.MaDeTai)).ToDictionary(t => t.MaDeTai);
        var phases = data.Phases.Where(p => keep.Contains(p.MaDeTai)).ToList();
        var now = clock.GetUtcNow();

        using var workbook = new XLWorkbook();
        WriteOverview(workbook.AddWorksheet("Tổng quan"), items);
        WritePhases(workbook.AddWorksheet("Milestone và sprint"), phases, topics, data.Tasks);
        WriteTasks(workbook.AddWorksheet("Chi tiết task"), phases, topics, data.Tasks, now);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor, MaDeTai = q.MaDeTai, HanhDong = HanhDongNhatKy.Export, LoaiThucThe = "KanbanTienDo",
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                eventCode = "XuatTienDoKanban",
                payload = new { q.MaDot, q.MaGiangVien, q.MaDeTai, q.TuKhoa, q.ChiQuaHan, q.ChuaCoSprint, soNhom = items.Count }
            }, Json),
            LyDo = "XuatTienDoKanban", ThoiGian = now
        });
        await db.SaveChangesAsync(ct);

        var stamp = now.ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMdd-HHmm");
        return (stream.ToArray(), q.MaDeTai is { } id ? $"tien-do-kanban-dt{id}-{stamp}.xlsx" : $"tien-do-kanban-{stamp}.xlsx");
    }

    private const string DateFormat = "dd/MM/yyyy HH:mm";
    private static readonly XLColor OverdueFill = XLColor.FromHtml("#FFE4E6");
    private static readonly XLColor WarnFill = XLColor.FromHtml("#FEF3C7");

    /// <summary>Giờ Việt Nam (UTC+7, không có giờ mùa hè) để người dùng Khoa đọc đúng.</summary>
    private static DateTime? Local(DateTimeOffset? value) => value?.ToOffset(TimeSpan.FromHours(7)).DateTime;

    private static void Header(IXLWorksheet sheet, params string[] titles)
    {
        for (var i = 0; i < titles.Length; i++) sheet.Cell(1, i + 1).Value = titles[i];
        var row = sheet.Row(1);
        row.Style.Font.Bold = true;
        row.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E4FB8");
        row.Style.Font.FontColor = XLColor.White;
        sheet.SheetView.FreezeRows(1);
    }

    private static void Finish(IXLWorksheet sheet, int columns, int rows)
    {
        if (rows > 0) sheet.Range(1, 1, rows + 1, columns).SetAutoFilter();
        sheet.Columns().AdjustToContents(1, Math.Min(rows + 1, 200));
        foreach (var column in sheet.ColumnsUsed()) if (column.Width > 60) column.Width = 60;
    }

    private static void SetDate(IXLCell cell, DateTimeOffset? value)
    {
        if (Local(value) is { } date) { cell.Value = date; cell.Style.DateFormat.Format = DateFormat; }
    }

    private static void WriteOverview(IXLWorksheet sheet, List<KanbanProgressItem> items)
    {
        Header(sheet, "Mã đề tài", "Tên đề tài", "Đợt", "Chủ nhiệm", "GVHD", "Số thành viên", "Tổng task", "Task xong",
            "Chờ duyệt", "Quá hạn", "Tiến độ", "Sprint đang chạy", "Hạn sprint", "Milestone gần nhất", "Hạn milestone", "Báo cáo giữa kỳ");
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var r = i + 2;
            sheet.Cell(r, 1).Value = item.MaDeTai;
            sheet.Cell(r, 2).Value = item.TenDeTai;
            sheet.Cell(r, 3).Value = item.TenDot;
            sheet.Cell(r, 4).Value = item.TruongNhom;
            sheet.Cell(r, 5).Value = item.GVHD;
            sheet.Cell(r, 6).Value = item.SoThanhVien;
            sheet.Cell(r, 7).Value = item.TongTask;
            sheet.Cell(r, 8).Value = item.TaskXong;
            sheet.Cell(r, 9).Value = item.ChoDuyet;
            sheet.Cell(r, 10).Value = item.QuaHan;
            sheet.Cell(r, 11).Value = item.TienDo / 100.0;
            sheet.Cell(r, 11).Style.NumberFormat.Format = "0%";
            sheet.Cell(r, 12).Value = item.SprintDangChay ?? "Chưa có sprint đang chạy";
            SetDate(sheet.Cell(r, 13), item.HanSprint);
            sheet.Cell(r, 14).Value = item.MilestoneGanNhat ?? "";
            SetDate(sheet.Cell(r, 15), item.HanMilestone);
            sheet.Cell(r, 16).Value = MidtermLabel(item.GiuaKy);
            if (item.GiuaKy == MidtermPolicy.NeedsRevision) sheet.Cell(r, 16).Style.Fill.BackgroundColor = WarnFill;
            if (item.QuaHan > 0) sheet.Cell(r, 10).Style.Fill.BackgroundColor = OverdueFill;
            if (item.SprintDangChay is null) sheet.Cell(r, 12).Style.Fill.BackgroundColor = WarnFill;
        }
        Finish(sheet, 16, items.Count);
    }

    private static string MidtermLabel(string status) => status switch
    {
        MidtermPolicy.NotSubmitted => "Chưa nộp", MidtermPolicy.Pending => "Chờ duyệt", MidtermPolicy.NeedsRevision => "Cần sửa",
        MidtermPolicy.Approved => "Đã duyệt", _ => "Không yêu cầu"
    };

    private static string SprintStatus(string status) => status switch
    {
        TrangThaiGiaiDoan.ChuaBatDau => "Chưa bắt đầu", TrangThaiGiaiDoan.DangChay => "Đang chạy", TrangThaiGiaiDoan.DaKetThuc => "Đã kết thúc",
        TrangThaiGiaiDoan.Mo => "Đang mở", TrangThaiGiaiDoan.DaChot => "Đã chốt", _ => status
    };

    private static void WritePhases(IXLWorksheet sheet, List<GiaiDoan> phases, Dictionary<int, TopicRow> topics, List<TaskRow> tasks)
    {
        Header(sheet, "Mã đề tài", "Tên đề tài", "Milestone", "Sprint", "Loại", "Trạng thái", "Bắt đầu", "Kết thúc", "Tổng task", "Task xong", "Tiến độ");
        var milestoneName = phases.Where(p => p.LoaiGiaiDoan == LoaiGiaiDoan.Milestone).ToDictionary(p => p.MaGiaiDoan, p => p.TenGiaiDoan);
        var ordered = phases.OrderBy(p => p.MaDeTai).ThenBy(p => p.NgayBatDau).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var p = ordered[i];
            var r = i + 2;
            var isSprint = p.LoaiGiaiDoan == LoaiGiaiDoan.Sprint;
            var ids = isSprint ? new HashSet<int> { p.MaGiaiDoan }
                : phases.Where(s => s.MaGiaiDoanCha == p.MaGiaiDoan).Select(s => s.MaGiaiDoan).ToHashSet();
            var own = tasks.Where(t => ids.Contains(t.MaGiaiDoan)).ToList();
            var done = own.Count(t => t.TrangThai == TrangThaiCongViec.HoanThanh);
            sheet.Cell(r, 1).Value = p.MaDeTai;
            sheet.Cell(r, 2).Value = topics[p.MaDeTai].TenDeTai;
            sheet.Cell(r, 3).Value = isSprint ? (p.MaGiaiDoanCha is { } parent ? milestoneName.GetValueOrDefault(parent, "") : "") : p.TenGiaiDoan;
            sheet.Cell(r, 4).Value = isSprint ? p.TenGiaiDoan : "";
            sheet.Cell(r, 5).Value = isSprint ? (p.MaGiaiDoanCha is null ? "Sprint lẻ" : "Sprint") : "Milestone";
            sheet.Cell(r, 6).Value = SprintStatus(p.TrangThai);
            SetDate(sheet.Cell(r, 7), p.NgayBatDau);
            SetDate(sheet.Cell(r, 8), p.NgayKetThuc);
            sheet.Cell(r, 9).Value = own.Count;
            sheet.Cell(r, 10).Value = done;
            sheet.Cell(r, 11).Value = KanbanPolicy.Progress(done, own.Count) / 100.0;
            sheet.Cell(r, 11).Style.NumberFormat.Format = "0%";
        }
        Finish(sheet, 11, ordered.Count);
    }

    private static string TaskStatus(TrangThaiCongViec status) => status switch
    {
        TrangThaiCongViec.CanLam => "Cần làm", TrangThaiCongViec.DangLam => "Đang làm",
        TrangThaiCongViec.ChoDuyet => "Chờ duyệt", _ => "Hoàn thành"
    };

    private static void WriteTasks(
        IXLWorksheet sheet, List<GiaiDoan> phases, Dictionary<int, TopicRow> topics, List<TaskRow> tasks, DateTimeOffset now)
    {
        Header(sheet, "Mã đề tài", "Tên đề tài", "Milestone", "Sprint", "Tiêu đề task", "Trạng thái", "Người nhận",
            "Hạn chót", "Quá hạn", "Người tạo", "Ngày tạo", "Số bình luận");
        var byId = phases.ToDictionary(p => p.MaGiaiDoan);
        var rows = tasks.Where(t => byId.ContainsKey(t.MaGiaiDoan)).OrderBy(t => byId[t.MaGiaiDoan].MaDeTai)
            .ThenBy(t => byId[t.MaGiaiDoan].NgayBatDau).ThenBy(t => t.HanChot == null).ThenBy(t => t.HanChot).ToList();
        for (var i = 0; i < rows.Count; i++)
        {
            var t = rows[i];
            var sprint = byId[t.MaGiaiDoan];
            var milestone = sprint.MaGiaiDoanCha is { } parent && byId.TryGetValue(parent, out var m) ? m.TenGiaiDoan : "";
            var overdue = t.TrangThai != TrangThaiCongViec.HoanThanh && t.HanChot is { } due && due < now;
            var r = i + 2;
            sheet.Cell(r, 1).Value = sprint.MaDeTai;
            sheet.Cell(r, 2).Value = topics[sprint.MaDeTai].TenDeTai;
            sheet.Cell(r, 3).Value = milestone;
            sheet.Cell(r, 4).Value = sprint.TenGiaiDoan;
            sheet.Cell(r, 5).Value = t.TieuDe;
            sheet.Cell(r, 6).Value = TaskStatus(t.TrangThai);
            sheet.Cell(r, 7).Value = t.NguoiNhan ?? "Chưa giao";
            SetDate(sheet.Cell(r, 8), t.HanChot);
            sheet.Cell(r, 9).Value = overdue ? "Có" : "Không";
            sheet.Cell(r, 10).Value = t.NguoiTao;
            SetDate(sheet.Cell(r, 11), t.NgayTao);
            sheet.Cell(r, 12).Value = t.SoBinhLuan;
            if (overdue) sheet.Range(r, 1, r, 12).Style.Fill.BackgroundColor = OverdueFill;
        }
        Finish(sheet, 12, rows.Count);
    }
}
