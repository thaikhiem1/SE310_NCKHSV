using System.Data;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseResults;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Completion;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DefenseResults;

/// <summary>
/// Dịch vụ xử lý toàn bộ nghiệp vụ Bảo vệ, Chấm điểm Hội đồng, Tổng hợp &amp; Công bố,
/// Xuất bảng điểm PDF, Biên bản &amp; Chỉnh sửa sau bảo vệ, và Bảo vệ lại (UC-34..UC-39).
/// </summary>
public sealed class DefenseScoringService(
    AppDbContext db,
    IFileStorage storage,
    IDocumentConverter converter,
    TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string[] AllowedFileExtensions =
        [".pdf", ".docx", ".xlsx", ".zip", ".rar", ".txt", ".png", ".jpg", ".jpeg"];

    private DateTimeOffset Now => clock.GetUtcNow();

    private static RegistrationProblem Problem(int status, string message) => new(status, message);

    private static void Require(bool condition, string message, int status = 409)
    {
        if (!condition) throw Problem(status, message);
    }

    private static string RequireText(string? value, string label, int min = 1, int max = 4000)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        Require(trimmed.Length >= min && trimmed.Length <= max,
            min > 1
                ? $"{label} phải từ {min}–{max} ký tự."
                : $"{label} không được để trống và tối đa {max} ký tự.",
            422);
        return trimmed;
    }

    // =========================================================================
    // UC-34 & UC-35 & UC-38 (GV10, GV11, GV12): Phiên bảo vệ của Giảng viên HĐ
    // =========================================================================

    public async Task<List<DefenseSessionItemDto>> GetLecturerSessionsAsync(int actor, int? roundId, CancellationToken ct)
    {
        var query = db.LichBaoVes.AsNoTracking()
            .Where(l => l.TrangThai != DefenseScoringPolicy.ScheduleCancelled
                && l.HoiDong.ThanhVienHoiDongs.Any(m => m.MaGiangVien == actor));

        if (roundId.HasValue && roundId.Value > 0)
            query = query.Where(l => l.HoiDong.MaDot == roundId.Value);

        var schedules = await query
            .OrderByDescending(l => l.ThoiGianBatDau)
            .Take(200)
            .Select(l => new
            {
                l.MaLich,
                l.MaHoiDong,
                TenHoiDong = l.HoiDong.TenHoiDong,
                l.HoiDong.MaDot,
                TenDot = l.HoiDong.DotDangKy.TenDot,
                l.MaDeTai,
                TenDeTai = l.DeTai.TenDeTai,
                TrangThaiDeTai = l.DeTai.TrangThai,
                l.LanBaoVe,
                l.PhongBaoVe,
                l.ThoiGianBatDau,
                l.ThoiGianKetThuc,
                TrangThaiLich = l.TrangThai,
                l.NgayChotDiem,
                l.KetLuan,
                l.NoiDungCanChinhSua,
                l.HanChinhSua,
                l.NgayXacNhanChinhSua,
                NguoiXacNhanChinhSua = l.NguoiXacNhanChinhSua != null ? l.NguoiXacNhanChinhSua.HoTen : null,
                VaiTroCuaToi = l.HoiDong.ThanhVienHoiDongs
                    .Where(m => m.MaGiangVien == actor)
                    .Select(m => m.LoaiVaiTro)
                    .FirstOrDefault(),
                TongThanhVien = l.HoiDong.ThanhVienHoiDongs.Count()
            })
            .ToListAsync(ct);

        if (schedules.Count == 0) return new List<DefenseSessionItemDto>();

        var scheduleIds = schedules.Select(s => s.MaLich).ToArray();
        var topicIds = schedules.Select(s => s.MaDeTai).Distinct().ToArray();
        var roundIds = schedules.Select(s => s.MaDot).Distinct().ToArray();

        var minMembersByRound = await db.CauHinhDots.AsNoTracking()
            .Where(c => roundIds.Contains(c.MaDot))
            .ToDictionaryAsync(c => c.MaDot, c => Math.Max(3, c.SoTVHoiDongToiThieu), ct);

        var councilScores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => d.LoaiDiem == DefenseScoringPolicy.ScoreCouncil && d.MaLich != null && scheduleIds.Contains(d.MaLich.Value))
            .Select(d => new { MaLich = d.MaLich!.Value, d.MaNguoiCham, d.DiemSo })
            .ToListAsync(ct);

        var preScores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => topicIds.Contains(d.MaDeTai)
                && (d.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor || d.LoaiDiem == DefenseScoringPolicy.ScoreReviewer)
                && d.ThoiGianChot != null)
            .Select(d => new { d.MaDeTai, d.LoaiDiem })
            .ToListAsync(ct);

        var membersMap = await LoadTopicMembersMapAsync(topicIds, ct);
        var supervisorMap = await LoadTopicSupervisorMapAsync(topicIds, ct);

        var now = Now;
        return schedules.Select(s =>
        {
            var myScore = councilScores.FirstOrDefault(x => x.MaLich == s.MaLich && x.MaNguoiCham == actor);
            var scoredCount = councilScores.Count(x => x.MaLich == s.MaLich);
            var minMembers = minMembersByRound.TryGetValue(s.MaDot, out var m) ? m : 3;
            var opened = DefenseScoringPolicy.CanOpenCouncilScoring(s.TrangThaiLich, s.ThoiGianBatDau, s.NgayChotDiem, now);

            return new DefenseSessionItemDto(
                MaLich: s.MaLich,
                MaHoiDong: s.MaHoiDong,
                TenHoiDong: s.TenHoiDong,
                MaDot: s.MaDot,
                TenDot: s.TenDot,
                MaDeTai: s.MaDeTai,
                TenDeTai: s.TenDeTai,
                TrangThaiDeTai: s.TrangThaiDeTai,
                LanBaoVe: s.LanBaoVe,
                PhongBaoVe: s.PhongBaoVe,
                ThoiGianBatDau: s.ThoiGianBatDau,
                ThoiGianKetThuc: s.ThoiGianKetThuc,
                TrangThaiLich: s.TrangThaiLich,
                VaiTroCuaToi: s.VaiTroCuaToi.ToString(),
                DaDenGioCham: now >= s.ThoiGianBatDau,
                CoTheNhapDiem: opened,
                DaChotDiem: s.NgayChotDiem.HasValue,
                NgayChotDiem: s.NgayChotDiem,
                KetLuan: s.KetLuan?.ToString(),
                NoiDungCanChinhSua: s.NoiDungCanChinhSua,
                HanChinhSua: s.HanChinhSua,
                NgayXacNhanChinhSua: s.NgayXacNhanChinhSua,
                NguoiXacNhanChinhSua: s.NguoiXacNhanChinhSua,
                ToiDaCham: myScore is not null,
                DiemCuaToi: myScore?.DiemSo,
                SoThanhVienDaCham: scoredCount,
                TongThanhVienHoiDong: s.TongThanhVien,
                SoThanhVienToiThieu: minMembers,
                CoDiemGVHD: preScores.Any(p => p.MaDeTai == s.MaDeTai && p.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor),
                CoDiemGVPB: preScores.Any(p => p.MaDeTai == s.MaDeTai && p.LoaiDiem == DefenseScoringPolicy.ScoreReviewer),
                ThanhVienNhom: membersMap.TryGetValue(s.MaDeTai, out var mems) ? mems : new List<string>(),
                TenGVHD: supervisorMap.TryGetValue(s.MaDeTai, out var sup) ? sup : null);
        }).ToList();
    }

    public async Task<DefenseSessionDetailDto> GetDefenseSessionDetailAsync(
        int sessionId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var schedule = await db.LichBaoVes.AsNoTracking()
            .Where(l => l.MaLich == sessionId)
            .Select(l => new
            {
                l.MaLich,
                l.MaHoiDong,
                TenHoiDong = l.HoiDong.TenHoiDong,
                l.HoiDong.MaDot,
                TenDot = l.HoiDong.DotDangKy.TenDot,
                l.MaDeTai,
                TenDeTai = l.DeTai.TenDeTai,
                TrangThaiDeTai = l.DeTai.TrangThai,
                l.LanBaoVe,
                l.PhongBaoVe,
                l.ThoiGianBatDau,
                l.ThoiGianKetThuc,
                TrangThaiLich = l.TrangThai,
                l.NgayChotDiem,
                l.KetLuan,
                l.NoiDungCanChinhSua,
                l.HanChinhSua,
                l.NgayXacNhanChinhSua,
                NguoiXacNhanChinhSua = l.NguoiXacNhanChinhSua != null ? l.NguoiXacNhanChinhSua.HoTen : null
            })
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy phiên bảo vệ.");

        var members = await db.ThanhVienHoiDongs.AsNoTracking()
            .Where(m => m.MaHoiDong == schedule.MaHoiDong)
            .OrderBy(m => m.LoaiVaiTro)
            .ThenBy(m => m.GiangVien.HoTen)
            .Select(m => new
            {
                m.MaGiangVien,
                m.GiangVien.MaSo,
                m.GiangVien.HoTen,
                m.LoaiVaiTro
            })
            .ToListAsync(ct);

        var myMembership = members.FirstOrDefault(m => m.MaGiangVien == actor);
        var isFacultyOrAdmin = role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin;
        Require(isFacultyOrAdmin || myMembership is not null, "Bạn không phải thành viên của Hội đồng chấm phiên bảo vệ này.", 403);

        var config = await db.CauHinhDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == schedule.MaDot, ct)
            ?? throw Problem(409, "Đợt nghiên cứu chưa có cấu hình chấm điểm.");

        var rubric = await db.TieuChiRubrics.AsNoTracking()
            .Where(r => r.MaDot == schedule.MaDot)
            .OrderBy(r => r.ThuTu)
            .Select(r => new RubricCriterionDto(r.MaTieuChi, r.ThuTu, r.TenTieuChi, r.TrongSo, r.NguongDiemLiet))
            .ToListAsync(ct);
        var rubricMap = rubric.ToDictionary(r => r.MaTieuChi);

        var councilScores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => d.MaLich == sessionId && d.LoaiDiem == DefenseScoringPolicy.ScoreCouncil)
            .Select(d => new
            {
                d.MaDiem,
                d.MaNguoiCham,
                d.DiemSo,
                d.DiemLiet,
                d.LyDoDiemLiet,
                d.NhanXet,
                d.ThoiGianNhap,
                d.ThoiGianChot,
                ChiTiet = d.ChiTietDiems.Select(c => new { c.MaTieuChi, c.Diem, c.NhanXet }).ToList()
            })
            .ToListAsync(ct);

        var preScores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => d.MaDeTai == schedule.MaDeTai
                && (d.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor || d.LoaiDiem == DefenseScoringPolicy.ScoreReviewer)
                && d.ThoiGianChot != null)
            .Select(d => new { d.LoaiDiem, d.DiemSo })
            .ToListAsync(ct);

        var diemGvhd = preScores.FirstOrDefault(p => p.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor)?.DiemSo;
        var diemGvpb = preScores.FirstOrDefault(p => p.LoaiDiem == DefenseScoringPolicy.ScoreReviewer)?.DiemSo;

        var isFinalized = schedule.NgayChotDiem.HasValue;
        var isChair = myMembership?.LoaiVaiTro == LoaiVaiTroHoiDong.ChuTich;

        // UC-34: Trước khi chốt điểm, thành viên Hội đồng KHÔNG được xem điểm của thành viên khác.
        var canRevealAllMemberScores = isFinalized || isFacultyOrAdmin;

        MyCouncilScoreDto? myScoreDto = null;
        var myRawScore = councilScores.FirstOrDefault(s => s.MaNguoiCham == actor);
        if (myRawScore is not null)
        {
            myScoreDto = new MyCouncilScoreDto(
                myRawScore.MaDiem,
                myRawScore.DiemSo,
                myRawScore.DiemLiet,
                myRawScore.LyDoDiemLiet,
                myRawScore.NhanXet,
                myRawScore.ThoiGianNhap,
                myRawScore.ThoiGianChot,
                BuildScoreDetails(myRawScore.ChiTiet.Select(c => (c.MaTieuChi, c.Diem, c.NhanXet)), rubricMap));
        }

        var memberStates = members.Select(m =>
        {
            var sc = councilScores.FirstOrDefault(x => x.MaNguoiCham == m.MaGiangVien);
            return new CouncilMemberScoreState(m.MaGiangVien, m.HoTen, m.LoaiVaiTro, sc?.DiemSo, sc?.DiemLiet ?? false);
        }).ToList();

        var validation = DefenseScoringPolicy.ValidateCouncilScoring(
            memberStates, config.SoTVHoiDongToiThieu, config.NguongChenhLechDiem);

        var memberDtos = members.Select(m =>
        {
            var sc = councilScores.FirstOrDefault(x => x.MaNguoiCham == m.MaGiangVien);
            var revealThis = canRevealAllMemberScores || m.MaGiangVien == actor;
            return new CouncilMemberStatusDto(
                MaGiangVien: m.MaGiangVien,
                MaSo: m.MaSo,
                HoTen: m.HoTen,
                VaiTro: m.LoaiVaiTro.ToString(),
                DaCham: sc is not null,
                ThoiGianNhap: sc?.ThoiGianNhap,
                DiemSo: revealThis ? sc?.DiemSo : null,
                DiemLiet: revealThis ? sc?.DiemLiet : null,
                LyDoDiemLiet: revealThis ? sc?.LyDoDiemLiet : null,
                NhanXet: revealThis ? sc?.NhanXet : null,
                ChiTiet: revealThis && sc is not null
                    ? BuildScoreDetails(sc.ChiTiet.Select(c => (c.MaTieuChi, c.Diem, c.NhanXet)), rubricMap)
                    : null);
        }).ToList();

        // Trước khi chốt: chỉ Chủ tịch (hoặc Khoa/Admin) thấy thống kê độ lệch & biên độ điểm để kiểm soát chốt điểm (UC-35).
        var revealValidationNumbers = isChair || isFinalized || isFacultyOrAdmin;
        var validationDto = new CouncilValidationDto(
            CoTheChot: validation.CanFinalize && !isFinalized && schedule.TrangThaiLich == DefenseScoringPolicy.ScheduleOfficial,
            ChuTichDaCham: validation.ChairScored,
            ThuKyDaCham: validation.SecretaryScored,
            SoThanhVienDaCham: validation.ScoredCount,
            SoThanhVienToiThieu: validation.RequiredMinimum,
            DiemThapNhat: revealValidationNumbers ? validation.MinScore : null,
            DiemCaoNhat: revealValidationNumbers ? validation.MaxScore : null,
            DoLechDiem: revealValidationNumbers ? validation.Discrepancy : null,
            NguongChenhLechDiem: validation.DiscrepancyThreshold,
            CanhBaoChenhLech: revealValidationNumbers && validation.HasDiscrepancyWarning,
            CoDiemLiet: revealValidationNumbers && validation.HasFailingScore,
            ThanhVienChuaCham: validation.MissingMembers.ToList(),
            LyDoChan: validation.BlockingReasons.ToList());

        decimal? expectedCouncilAvg = (isChair || isFinalized || isFacultyOrAdmin) && councilScores.Count > 0
            ? DefenseScoringPolicy.ComputeCouncilAverage(councilScores.Select(s => s.DiemSo).ToList())
            : null;

        var docs = await LoadDefenseDocumentsAsync(schedule.MaDeTai, ct);
        var membersMap = await LoadTopicMembersMapAsync(new[] { schedule.MaDeTai }, ct);
        var supervisorMap = await LoadTopicSupervisorMapAsync(new[] { schedule.MaDeTai }, ct);

        var now = Now;
        var itemDto = new DefenseSessionItemDto(
            MaLich: schedule.MaLich,
            MaHoiDong: schedule.MaHoiDong,
            TenHoiDong: schedule.TenHoiDong,
            MaDot: schedule.MaDot,
            TenDot: schedule.TenDot,
            MaDeTai: schedule.MaDeTai,
            TenDeTai: schedule.TenDeTai,
            TrangThaiDeTai: schedule.TrangThaiDeTai,
            LanBaoVe: schedule.LanBaoVe,
            PhongBaoVe: schedule.PhongBaoVe,
            ThoiGianBatDau: schedule.ThoiGianBatDau,
            ThoiGianKetThuc: schedule.ThoiGianKetThuc,
            TrangThaiLich: schedule.TrangThaiLich,
            VaiTroCuaToi: myMembership?.LoaiVaiTro.ToString() ?? role.ToString(),
            DaDenGioCham: now >= schedule.ThoiGianBatDau,
            CoTheNhapDiem: myMembership is not null && DefenseScoringPolicy.CanOpenCouncilScoring(schedule.TrangThaiLich, schedule.ThoiGianBatDau, schedule.NgayChotDiem, now),
            DaChotDiem: isFinalized,
            NgayChotDiem: schedule.NgayChotDiem,
            KetLuan: schedule.KetLuan?.ToString(),
            NoiDungCanChinhSua: schedule.NoiDungCanChinhSua,
            HanChinhSua: schedule.HanChinhSua,
            NgayXacNhanChinhSua: schedule.NgayXacNhanChinhSua,
            NguoiXacNhanChinhSua: schedule.NguoiXacNhanChinhSua,
            ToiDaCham: myRawScore is not null,
            DiemCuaToi: myRawScore?.DiemSo,
            SoThanhVienDaCham: councilScores.Count,
            TongThanhVienHoiDong: members.Count,
            SoThanhVienToiThieu: Math.Max(3, config.SoTVHoiDongToiThieu),
            CoDiemGVHD: diemGvhd.HasValue,
            CoDiemGVPB: diemGvpb.HasValue,
            ThanhVienNhom: membersMap.TryGetValue(schedule.MaDeTai, out var mems) ? mems : new List<string>(),
            TenGVHD: supervisorMap.TryGetValue(schedule.MaDeTai, out var sup) ? sup : null);

        return new DefenseSessionDetailDto(
            Phien: itemDto,
            Rubric: rubric,
            DiemCuaToi: myScoreDto,
            ThanhVienHoiDong: memberDtos,
            KiemTraChot: validationDto,
            DiemGVHD: isFinalized || isFacultyOrAdmin ? diemGvhd : null,
            DiemGVPB: isFinalized || isFacultyOrAdmin ? diemGvpb : null,
            DiemHoiDongDuKien: expectedCouncilAvg,
            TrongSoGVHD: config.TrongSoGVHD,
            TrongSoGVPB: config.TrongSoGVPB,
            TrongSoHoiDong: config.TrongSoHoiDong,
            DiemDat: config.DiemDat,
            BienBanBaoVe: docs.Where(d => d.LoaiTaiLieu == DefenseScoringPolicy.DocDefenseMinutes).ToList(),
            BanChinhSua: docs.Where(d => d.LoaiTaiLieu == DefenseScoringPolicy.DocPostDefenseEdit).ToList());
    }

    // =========================================================================
    // UC-34: Thành viên Hội đồng nhập / cập nhật điểm độc lập theo Rubric
    // =========================================================================

    public async Task<MyCouncilScoreDto> SubmitCouncilScoreAsync(
        int sessionId, int actor, SubmitCouncilScoreRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var schedule = await db.LichBaoVes
            .Include(l => l.HoiDong)
            .Include(l => l.DeTai)
            .SingleOrDefaultAsync(l => l.MaLich == sessionId, ct)
            ?? throw Problem(404, "Không tìm thấy phiên bảo vệ.");

        var isMember = await db.ThanhVienHoiDongs.AnyAsync(
            m => m.MaHoiDong == schedule.MaHoiDong && m.MaGiangVien == actor, ct);
        Require(isMember, "Bạn không thuộc Hội đồng của phiên bảo vệ này.", 403);
        Require(schedule.TrangThai == DefenseScoringPolicy.ScheduleOfficial,
            "Chỉ được nhập điểm cho lịch bảo vệ đã công bố chính thức.");
        Require(schedule.NgayChotDiem is null,
            "Chủ tịch Hội đồng đã chốt điểm; không thể chỉnh sửa điểm đã khóa.");
        Require(Now >= schedule.ThoiGianBatDau,
            "Chức năng nhập điểm chỉ mở khi đến giờ bảo vệ theo lịch đã duyệt.");

        var rubricEntities = await db.TieuChiRubrics.AsNoTracking()
            .Where(r => r.MaDot == schedule.HoiDong.MaDot)
            .OrderBy(r => r.ThuTu)
            .ToListAsync(ct);

        var rules = rubricEntities
            .Select(r => new RubricCriterionRule(r.MaTieuChi, r.ThuTu, r.TenTieuChi, r.TrongSo, r.NguongDiemLiet))
            .ToList();

        var inputValues = (request.ChiTiet ?? new List<RubricScoreItemInput>())
            .Select(c => new RubricScoreValue(c.MaTieuChi, c.Diem, c.NhanXet?.Trim()))
            .ToList();

        var evaluation = DefenseScoringPolicy.EvaluateRubricScores(rules, inputValues);
        Require(evaluation.IsValid, evaluation.Error ?? "Dữ liệu điểm Rubric không hợp lệ.", 422);

        var comment = RequireText(request.NhanXet, "Nhận xét chung", 3, 4000);
        string? failingReason = null;

        if (evaluation.HasFailingScore)
        {
            Require(request.XacNhanDiemLiet,
                $"Phát hiện tiêu chí dưới ngưỡng điểm liệt ({string.Join(", ", evaluation.FailedCriteriaNames)}). Bắt buộc xác nhận lần 2 và nhập lý do điểm liệt.",
                422);
            failingReason = RequireText(request.LyDoDiemLiet, "Lý do điểm liệt", 5, 2000);
        }

        foreach (var item in inputValues)
            Require(item.NhanXet is null || item.NhanXet.Length <= 2000, "Nhận xét từng tiêu chí tối đa 2000 ký tự.", 422);

        var existing = await db.DiemDanhGias
            .Include(d => d.ChiTietDiems)
            .SingleOrDefaultAsync(d => d.MaLich == sessionId
                && d.MaNguoiCham == actor
                && d.LoaiDiem == DefenseScoringPolicy.ScoreCouncil, ct);

        object? beforeSnapshot = existing is null
            ? null
            : new
            {
                existing.DiemSo,
                existing.DiemLiet,
                existing.LyDoDiemLiet,
                existing.NhanXet,
                chiTiet = existing.ChiTietDiems.Select(c => new { c.MaTieuChi, c.Diem, c.NhanXet }).ToList()
            };

        var isUpdate = existing is not null;
        if (existing is null)
        {
            existing = new DiemDanhGia
            {
                MaDeTai = schedule.MaDeTai,
                MaNguoiCham = actor,
                MaLich = schedule.MaLich,
                LoaiDiem = DefenseScoringPolicy.ScoreCouncil,
                DiemSo = evaluation.WeightedScore,
                DiemLiet = evaluation.HasFailingScore,
                LyDoDiemLiet = failingReason,
                NhanXet = comment,
                ThoiGianNhap = Now
            };
            db.DiemDanhGias.Add(existing);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            Require(existing.ThoiGianChot is null, "Điểm đã được khóa, không thể cập nhật.");
            existing.DiemSo = evaluation.WeightedScore;
            existing.DiemLiet = evaluation.HasFailingScore;
            existing.LyDoDiemLiet = failingReason;
            existing.NhanXet = comment;
            existing.ThoiGianNhap = Now;
            db.ChiTietDiems.RemoveRange(existing.ChiTietDiems);
            await db.SaveChangesAsync(ct);
        }

        foreach (var entry in inputValues)
        {
            db.ChiTietDiems.Add(new ChiTietDiem
            {
                MaDiem = existing.MaDiem,
                MaTieuChi = entry.MaTieuChi,
                Diem = entry.Diem,
                NhanXet = string.IsNullOrWhiteSpace(entry.NhanXet) ? null : entry.NhanXet
            });
        }

        var afterSnapshot = new
        {
            existing.MaDiem,
            existing.MaLich,
            existing.DiemSo,
            existing.DiemLiet,
            existing.LyDoDiemLiet,
            existing.NhanXet,
            chiTiet = inputValues.Select(c => new { c.MaTieuChi, c.Diem, c.NhanXet }).ToList()
        };

        AddAudit(actor, schedule.MaDeTai, isUpdate ? HanhDongNhatKy.Update : HanhDongNhatKy.Add,
            "DiemDanhGia", existing.MaDiem, beforeSnapshot, afterSnapshot,
            isUpdate ? "CapNhatDiemHoiDong" : "NhapDiemHoiDong");

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var rubricMap = rubricEntities.ToDictionary(
            r => r.MaTieuChi,
            r => new RubricCriterionDto(r.MaTieuChi, r.ThuTu, r.TenTieuChi, r.TrongSo, r.NguongDiemLiet));

        return new MyCouncilScoreDto(
            existing.MaDiem,
            existing.DiemSo,
            existing.DiemLiet,
            existing.LyDoDiemLiet,
            existing.NhanXet,
            existing.ThoiGianNhap,
            existing.ThoiGianChot,
            BuildScoreDetails(inputValues.Select(c => (c.MaTieuChi, c.Diem, c.NhanXet)), rubricMap));
    }

    // =========================================================================
    // UC-35 & UC-36: Chủ tịch Hội đồng chốt điểm + tự động tổng hợp điểm
    // =========================================================================

    public async Task<ScoreSummaryRowDto> FinalizeCouncilScoresAsync(
        int sessionId, int actor, FinalizeCouncilScoreRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var schedule = await db.LichBaoVes
            .Include(l => l.HoiDong)
            .Include(l => l.DeTai)
            .SingleOrDefaultAsync(l => l.MaLich == sessionId, ct)
            ?? throw Problem(404, "Không tìm thấy phiên bảo vệ.");

        var chair = await db.ThanhVienHoiDongs.AsNoTracking()
            .SingleOrDefaultAsync(m => m.MaHoiDong == schedule.MaHoiDong && m.MaGiangVien == actor, ct);
        Require(chair is { LoaiVaiTro: LoaiVaiTroHoiDong.ChuTich },
            "Chỉ Chủ tịch Hội đồng mới có quyền chốt điểm bảo vệ.", 403);
        Require(schedule.TrangThai == DefenseScoringPolicy.ScheduleOfficial,
            "Lịch bảo vệ không ở trạng thái chính thức để chốt điểm.");
        Require(schedule.NgayChotDiem is null, "Phiên bảo vệ này đã được chốt điểm trước đó.");
        Require(Now >= schedule.ThoiGianBatDau, "Chưa đến giờ bảo vệ theo lịch; không thể chốt điểm.");

        Require(Enum.TryParse<KetLuanBaoVe>(request.KetLuan?.Trim(), true, out var conclusion),
            "Kết luận Hội đồng phải là Dat, DatCoChinhSua hoặc KhongDat.", 422);

        string? editContent = null;
        DateTimeOffset? editDeadline = null;
        if (conclusion == KetLuanBaoVe.DatCoChinhSua)
        {
            editContent = RequireText(request.NoiDungCanChinhSua, "Nội dung cần chỉnh sửa sau bảo vệ", 5, 4000);
            Require(request.HanChinhSua.HasValue, "Cần nhập hạn hoàn tất chỉnh sửa sau bảo vệ.", 422);
            editDeadline = request.HanChinhSua!.Value.ToUniversalTime();
            Require(editDeadline.Value > Now, "Hạn chỉnh sửa sau bảo vệ phải lớn hơn thời điểm hiện tại.", 422);
        }

        var config = await db.CauHinhDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == schedule.HoiDong.MaDot, ct)
            ?? throw Problem(409, "Đợt chưa có cấu hình chấm điểm.");

        var councilMembers = await db.ThanhVienHoiDongs.AsNoTracking()
            .Where(m => m.MaHoiDong == schedule.MaHoiDong)
            .Select(m => new { m.MaGiangVien, m.GiangVien.HoTen, m.LoaiVaiTro })
            .ToListAsync(ct);

        var councilScores = await db.DiemDanhGias
            .Where(d => d.MaLich == sessionId && d.LoaiDiem == DefenseScoringPolicy.ScoreCouncil)
            .ToListAsync(ct);

        var memberStates = councilMembers.Select(m =>
        {
            var sc = councilScores.FirstOrDefault(x => x.MaNguoiCham == m.MaGiangVien);
            return new CouncilMemberScoreState(m.MaGiangVien, m.HoTen, m.LoaiVaiTro, sc?.DiemSo, sc?.DiemLiet ?? false);
        }).ToList();

        var validation = DefenseScoringPolicy.ValidateCouncilScoring(
            memberStates, config.SoTVHoiDongToiThieu, config.NguongChenhLechDiem);

        Require(validation.CanFinalize, string.Join(" ", validation.BlockingReasons), 409);

        if (validation.HasDiscrepancyWarning)
        {
            Require(request.XacNhanChenhLech,
                $"Điểm giữa các thành viên Hội đồng chênh lệch {validation.Discrepancy:0.00} điểm (vượt ngưỡng {validation.DiscrepancyThreshold:0.00}). Vui lòng kiểm tra lại hoặc đánh dấu xác nhận chênh lệch để tiếp tục chốt.",
                422);
        }

        var now = Now;
        foreach (var score in councilScores)
            score.ThoiGianChot = now;

        var beforeSchedule = new
        {
            schedule.TrangThai,
            schedule.KetLuan,
            schedule.NgayChotDiem,
            schedule.NoiDungCanChinhSua,
            schedule.HanChinhSua
        };

        schedule.KetLuan = conclusion;
        schedule.NoiDungCanChinhSua = editContent;
        schedule.HanChinhSua = editDeadline;
        schedule.MaNguoiChotDiem = actor;
        schedule.NgayChotDiem = now;
        schedule.TrangThai = DefenseScoringPolicy.ScheduleDefended;
        schedule.PhienBan++;

        schedule.DeTai.TrangThai = TrangThaiDeTai.DaBaoVe;
        schedule.DeTai.NgayCapNhat = now;

        var councilAvg = DefenseScoringPolicy.ComputeCouncilAverage(councilScores.Select(s => s.DiemSo).ToList());
        var summary = await UpsertScoreSummaryInternalAsync(schedule, config, councilAvg, now, ct);

        AddAudit(actor, schedule.MaDeTai, HanhDongNhatKy.Lock, "LichBaoVe", schedule.MaLich,
            beforeSchedule,
            new
            {
                trangThaiLich = schedule.TrangThai,
                ketLuan = conclusion.ToString(),
                schedule.NgayChotDiem,
                diemHoiDong = councilAvg,
                summary.DiemGVHD,
                summary.DiemGVPB,
                summary.DiemTong,
                summary.XepLoai,
                summary.KetQuaCuoi,
                trangThaiTongHop = summary.TrangThai,
                ghiChuChot = request.GhiChuChot?.Trim()
            },
            string.IsNullOrWhiteSpace(request.GhiChuChot) ? "ChotDiemHoiDong" : request.GhiChuChot.Trim());

        var facultyIds = await FacultyUsersAsync(ct);
        var memberIds = councilMembers.Select(m => m.MaGiangVien).ToArray();
        await NotifyAsync(facultyIds.Concat(memberIds), schedule.MaDeTai,
            "Hội đồng đã chốt điểm bảo vệ",
            $"{schedule.DeTai.TenDeTai} (Lần {schedule.LanBaoVe}) · Kết luận HĐ: {DefenseScoringPolicy.FormatConclusion(conclusion)}.",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var board = await GetRoundScoreboardAsync(schedule.HoiDong.MaDot, ct);
        return board.DanhSach.Single(x => x.MaDeTai == schedule.MaDeTai && x.LanBaoVe == schedule.LanBaoVe);
    }

    // =========================================================================
    // UC-36 & UC-37 & UC-39 (K12): Bảng tổng hợp điểm theo đợt, tổng hợp lại, công bố, PDF, bảo vệ lại
    // =========================================================================

    public async Task<RoundScoreboardDto> GetRoundScoreboardAsync(int roundId, CancellationToken ct)
    {
        var round = await db.DotDangKys.AsNoTracking()
            .Where(d => d.MaDot == roundId && !d.DaXoa)
            .Select(d => new { d.MaDot, d.TenDot })
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy đợt nghiên cứu.");

        var config = await db.CauHinhDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == roundId, ct)
            ?? throw Problem(409, "Đợt nghiên cứu chưa có cấu hình chấm điểm.");

        var appealDeadline = await db.MocThoiGians.AsNoTracking()
            .Where(m => m.MaDot == roundId && m.LoaiMoc == "PhucKhao")
            .Select(m => (DateTimeOffset?)m.HanChot)
            .SingleOrDefaultAsync(ct);

        var topics = await db.DeTais.AsNoTracking()
            .Where(d => d.MaDot == roundId && !d.DaHuy
                && (d.LichBaoVes.Any(l => l.TrangThai != DefenseScoringPolicy.ScheduleCancelled)
                    || d.TongHopDiems.Any()))
            .OrderByDescending(d => d.NgayCapNhat)
            .Select(d => new { d.MaDeTai, d.TenDeTai, d.TrangThai })
            .ToListAsync(ct);

        if (topics.Count == 0)
        {
            return new RoundScoreboardDto(
                round.MaDot, round.TenDot,
                config.TrongSoGVHD, config.TrongSoGVPB, config.TrongSoHoiDong,
                config.DiemDat, config.SoLanBaoVeLaiToiDa, appealDeadline,
                new List<ScoreSummaryRowDto>());
        }

        var topicIds = topics.Select(t => t.MaDeTai).ToArray();

        var schedules = await db.LichBaoVes.AsNoTracking()
            .Where(l => topicIds.Contains(l.MaDeTai) && l.TrangThai != DefenseScoringPolicy.ScheduleCancelled)
            .Select(l => new
            {
                l.MaLich,
                l.MaDeTai,
                l.LanBaoVe,
                TenHoiDong = l.HoiDong.TenHoiDong,
                l.NgayChotDiem,
                l.KetLuan
            })
            .ToListAsync(ct);

        var summaries = await db.TongHopDiems.AsNoTracking()
            .Where(s => topicIds.Contains(s.MaDeTai))
            .Select(s => new
            {
                s.MaTongHop,
                s.MaDeTai,
                s.LanBaoVe,
                s.DiemGVHD,
                s.DiemGVPB,
                s.DiemHoiDong,
                s.DiemTong,
                s.XepLoai,
                s.KetLuanHD,
                s.KetQuaCuoi,
                s.TrangThai,
                s.NgayTinh,
                s.NgayCongBo,
                NguoiCongBo = s.NguoiCongBo != null ? s.NguoiCongBo.HoTen : null
            })
            .ToListAsync(ct);

        var scores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => topicIds.Contains(d.MaDeTai) && d.ThoiGianChot != null)
            .Select(d => new { d.MaDeTai, d.MaLich, d.LoaiDiem, d.DiemSo })
            .ToListAsync(ct);

        var pendingAppealTopics = await db.PhucKhaos.AsNoTracking()
            .Where(p => topicIds.Contains(p.MaDeTai) && p.NgayXuLy == null)
            .Select(p => p.MaDeTai)
            .Distinct()
            .ToListAsync(ct);
        var pendingSet = pendingAppealTopics.ToHashSet();

        var membersMap = await LoadTopicMembersMapAsync(topicIds, ct);
        var supervisorMap = await LoadTopicSupervisorMapAsync(topicIds, ct);

        var rows = new List<ScoreSummaryRowDto>();
        foreach (var topic in topics)
        {
            var attempts = schedules.Where(s => s.MaDeTai == topic.MaDeTai).Select(s => s.LanBaoVe)
                .Union(summaries.Where(s => s.MaDeTai == topic.MaDeTai).Select(s => s.LanBaoVe))
                .OrderByDescending(x => x)
                .ToList();

            var latestAttempt = attempts.FirstOrDefault();
            foreach (var attempt in attempts)
            {
                var sch = schedules.FirstOrDefault(s => s.MaDeTai == topic.MaDeTai && s.LanBaoVe == attempt);
                var sum = summaries.FirstOrDefault(s => s.MaDeTai == topic.MaDeTai && s.LanBaoVe == attempt);

                var gvhd = sum?.DiemGVHD ?? scores.FirstOrDefault(d => d.MaDeTai == topic.MaDeTai && d.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor)?.DiemSo;
                var gvpb = sum?.DiemGVPB ?? scores.FirstOrDefault(d => d.MaDeTai == topic.MaDeTai && d.LoaiDiem == DefenseScoringPolicy.ScoreReviewer)?.DiemSo;
                decimal? hd = sum?.DiemHoiDong;
                if (!hd.HasValue && sch is { NgayChotDiem: not null })
                {
                    var hdList = scores.Where(d => d.MaLich == sch.MaLich && d.LoaiDiem == DefenseScoringPolicy.ScoreCouncil)
                        .Select(d => d.DiemSo).ToList();
                    if (hdList.Count > 0) hd = DefenseScoringPolicy.ComputeCouncilAverage(hdList);
                }

                var missing = new List<string>();
                if (!gvhd.HasValue) missing.Add("Điểm GVHD");
                if (!gvpb.HasValue) missing.Add("Điểm GVPB");
                if (!hd.HasValue) missing.Add("Điểm Hội đồng");

                var summaryStatus = sum?.TrangThai ?? DefenseScoringPolicy.SummaryDraft;
                var hasPendingAppeal = pendingSet.Contains(topic.MaDeTai);
                var isLatest = attempt == latestAttempt;
                var canPublish = sum is not null
                    && missing.Count == 0
                    && sch?.NgayChotDiem != null
                    && summaryStatus == DefenseScoringPolicy.SummaryCalculated;
                var canRetake = isLatest
                    && topic.TrangThai != TrangThaiDeTai.DuDieuKienBaoVe
                    && !TrangThaiDeTai.IsTerminal(topic.TrangThai)
                    && DefenseScoringPolicy.CanRequestRetake(
                        sum?.TrangThai, sum?.NgayCongBo, sum?.KetQuaCuoi,
                        attempt, config.SoLanBaoVeLaiToiDa, hasPendingAppeal);

                rows.Add(new ScoreSummaryRowDto(
                    MaTongHop: sum?.MaTongHop,
                    MaDeTai: topic.MaDeTai,
                    TenDeTai: topic.TenDeTai,
                    TrangThaiDeTai: topic.TrangThai,
                    MaDot: round.MaDot,
                    TenDot: round.TenDot,
                    LanBaoVe: attempt,
                    MaLich: sch?.MaLich,
                    TenHoiDong: sch?.TenHoiDong,
                    NgayChotDiem: sch?.NgayChotDiem,
                    DiemGVHD: gvhd,
                    DiemGVPB: gvpb,
                    DiemHoiDong: hd,
                    DiemTong: sum?.DiemTong,
                    XepLoai: sum?.XepLoai,
                    KetLuanHD: sum?.KetLuanHD ?? sch?.KetLuan?.ToString(),
                    KetQuaCuoi: sum?.KetQuaCuoi,
                    TrangThaiTongHop: summaryStatus,
                    NgayTinh: sum?.NgayTinh,
                    NgayCongBo: sum?.NgayCongBo,
                    NguoiCongBo: sum?.NguoiCongBo,
                    NguonThieu: missing,
                    ThanhVienNhom: membersMap.TryGetValue(topic.MaDeTai, out var mems) ? mems : new List<string>(),
                    TenGVHD: supervisorMap.TryGetValue(topic.MaDeTai, out var sup) ? sup : null,
                    CoTheCongBo: canPublish,
                    CoTheBaoVeLai: canRetake,
                    DangCoPhucKhao: hasPendingAppeal,
                    SoLanBaoVeLaiToiDa: config.SoLanBaoVeLaiToiDa));
            }
        }

        return new RoundScoreboardDto(
            round.MaDot, round.TenDot,
            config.TrongSoGVHD, config.TrongSoGVPB, config.TrongSoHoiDong,
            config.DiemDat, config.SoLanBaoVeLaiToiDa, appealDeadline,
            rows);
    }

    public async Task<ScoreSummaryRowDto> RecalculateTopicSummaryAsync(int topicId, int actor, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var schedule = await db.LichBaoVes
            .Include(l => l.HoiDong)
            .Include(l => l.DeTai)
            .Where(l => l.MaDeTai == topicId && l.TrangThai != DefenseScoringPolicy.ScheduleCancelled)
            .OrderByDescending(l => l.LanBaoVe)
            .FirstOrDefaultAsync(ct) ?? throw Problem(404, "Đề tài chưa có lịch bảo vệ.");

        Require(schedule.NgayChotDiem.HasValue, "Hội đồng chưa chốt điểm; chưa thể tổng hợp điểm.");

        var config = await db.CauHinhDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == schedule.HoiDong.MaDot, ct)
            ?? throw Problem(409, "Đợt chưa có cấu hình chấm điểm.");

        var councilScores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => d.MaLich == schedule.MaLich && d.LoaiDiem == DefenseScoringPolicy.ScoreCouncil && d.ThoiGianChot != null)
            .Select(d => d.DiemSo)
            .ToListAsync(ct);

        Require(councilScores.Count > 0, "Thiếu nguồn Điểm Hội đồng đã chốt.");

        var councilAvg = DefenseScoringPolicy.ComputeCouncilAverage(councilScores);
        var summary = await UpsertScoreSummaryInternalAsync(schedule, config, councilAvg, Now, ct);

        if (summary.TrangThai == DefenseScoringPolicy.SummaryDraft)
        {
            var missing = new List<string>();
            if (!summary.DiemGVHD.HasValue) missing.Add("Điểm GVHD");
            if (!summary.DiemGVPB.HasValue) missing.Add("Điểm GVPB");
            if (!summary.DiemHoiDong.HasValue) missing.Add("Điểm Hội đồng");
            throw Problem(409, $"Không thể tổng hợp điểm vì thiếu nguồn điểm đã chốt: {string.Join(", ", missing)}.");
        }

        AddAudit(actor, topicId, HanhDongNhatKy.Update, "TongHopDiem", summary.MaTongHop,
            null,
            new { summary.LanBaoVe, summary.DiemGVHD, summary.DiemGVPB, summary.DiemHoiDong, summary.DiemTong, summary.XepLoai, summary.KetQuaCuoi },
            "TongHopDiemTuDong");

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var board = await GetRoundScoreboardAsync(schedule.HoiDong.MaDot, ct);
        return board.DanhSach.Single(x => x.MaDeTai == topicId && x.LanBaoVe == schedule.LanBaoVe);
    }

    public async Task<object> PublishRoundResultsAsync(int roundId, int actor, PublishResultsRequest? request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var round = await db.DotDangKys.AsNoTracking()
            .SingleOrDefaultAsync(d => d.MaDot == roundId && !d.DaXoa, ct)
            ?? throw Problem(404, "Không tìm thấy đợt nghiên cứu.");

        var targetIds = request?.MaDeTais?.Where(id => id > 0).Distinct().ToArray();

        var summaryQuery = db.TongHopDiems
            .Include(s => s.DeTai)
            .Where(s => s.DeTai.MaDot == roundId && !s.DeTai.DaHuy && s.TrangThai == DefenseScoringPolicy.SummaryCalculated);

        if (targetIds is { Length: > 0 })
            summaryQuery = summaryQuery.Where(s => targetIds.Contains(s.MaDeTai));

        var summaries = (await summaryQuery.ToListAsync(ct))
            .Where(s => !TrangThaiDeTai.IsTerminal(s.DeTai.TrangThai))
            .GroupBy(s => s.MaDeTai)
            .Select(g => g.OrderByDescending(x => x.LanBaoVe).First())
            .ToList();
        Require(summaries.Count > 0, "Không có đề tài nào ở trạng thái đã tổng hợp đủ 3 nguồn điểm để công bố.");

        var now = Now;
        var publishedTopics = new List<object>();

        foreach (var summary in summaries)
        {
            var schedule = await db.LichBaoVes.AsNoTracking()
                .SingleOrDefaultAsync(l => l.MaDeTai == summary.MaDeTai && l.LanBaoVe == summary.LanBaoVe, ct);

            Require(schedule is { NgayChotDiem: not null },
                $"Đề tài #{summary.MaDeTai} chưa chốt điểm Hội đồng cho lần bảo vệ {summary.LanBaoVe}.");
            Require(summary.DiemGVHD.HasValue && summary.DiemGVPB.HasValue && summary.DiemHoiDong.HasValue && summary.DiemTong.HasValue,
                $"Đề tài #{summary.MaDeTai} chưa đủ 3 nguồn điểm để công bố.");

            var before = new
            {
                summary.TrangThai,
                summary.NgayCongBo,
                trangThaiDeTai = summary.DeTai.TrangThai
            };

            summary.TrangThai = DefenseScoringPolicy.SummaryPublished;
            summary.MaNguoiCongBo = actor;
            summary.NgayCongBo = now;

            summary.DeTai.DiemTong = summary.DiemTong;
            summary.DeTai.XepLoai = summary.XepLoai;
            summary.DeTai.NgayCongBo = now;
            summary.DeTai.NgayCapNhat = now;
            summary.DeTai.TrangThai = schedule!.KetLuan == KetLuanBaoVe.DatCoChinhSua && schedule.NgayXacNhanChinhSua is null
                ? TrangThaiDeTai.ChoChinhSuaSauBaoVe
                : TrangThaiDeTai.DaCongBoKetQua;

            AddAudit(actor, summary.MaDeTai, HanhDongNhatKy.Approve, "TongHopDiem", summary.MaTongHop,
                before,
                new
                {
                    summary.TrangThai,
                    summary.NgayCongBo,
                    summary.DiemTong,
                    summary.XepLoai,
                    summary.KetQuaCuoi,
                    trangThaiDeTai = summary.DeTai.TrangThai
                },
                "CongBoKetQuaBaoVe");

            var students = await TopicStudentIdsAsync(summary.MaDeTai, ct);
            var supervisors = await TopicSupervisorIdsAsync(summary.MaDeTai, ct);
            await NotifyAsync(students.Concat(supervisors), summary.MaDeTai,
                "Đã công bố kết quả bảo vệ đề tài",
                $"{summary.DeTai.TenDeTai} · Điểm tổng: {summary.DiemTong:0.00} ({summary.XepLoai}).",
                ct);

            publishedTopics.Add(new
            {
                summary.MaDeTai,
                summary.DeTai.TenDeTai,
                summary.LanBaoVe,
                summary.DiemTong,
                summary.XepLoai,
                summary.KetQuaCuoi
            });
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new
        {
            round.MaDot,
            soLuongCongBo = publishedTopics.Count,
            message = $"Đã công bố kết quả cho {publishedTopics.Count} đề tài.",
            danhSach = publishedTopics
        };
    }

    public async Task<(byte[] PdfBytes, string FileName)> ExportRoundScoreboardPdfAsync(int roundId, int actor, CancellationToken ct)
    {
        var board = await GetRoundScoreboardAsync(roundId, ct);
        var calculated = board.DanhSach.Where(r => r.DiemTong.HasValue).OrderBy(r => r.MaDeTai).ThenBy(r => r.LanBaoVe).ToList();
        Require(calculated.Count > 0, "Đợt chưa có đề tài nào đã tổng hợp điểm để xuất bảng điểm PDF.");

        var rowsHtml = new StringBuilder();
        var stt = 1;
        foreach (var r in calculated)
        {
            rowsHtml.Append("<tr>")
                .Append($"<td class='c'>{stt++}</td>")
                .Append($"<td class='c'>DT-{r.MaDeTai:D3}</td>")
                .Append($"<td>{Enc(r.TenDeTai)}<br/><small>{Enc(string.Join(", ", r.ThanhVienNhom))}</small></td>")
                .Append($"<td class='c'>{r.LanBaoVe}</td>")
                .Append($"<td class='n'>{r.DiemGVHD:0.00}</td>")
                .Append($"<td class='n'>{r.DiemGVPB:0.00}</td>")
                .Append($"<td class='n'>{r.DiemHoiDong:0.00}</td>")
                .Append($"<td class='n b'>{r.DiemTong:0.00}</td>")
                .Append($"<td class='c'>{Enc(r.XepLoai)}</td>")
                .Append($"<td class='c'>{(r.KetQuaCuoi == DefenseScoringPolicy.FinalPass ? "Đạt" : "Không đạt")}</td>")
                .Append("</tr>");
        }

        var html = BuildPdfHtml(
            $"BẢNG TỔNG HỢP ĐIỂM BẢO VỆ NCKH SINH VIÊN",
            $"<p class='sub'>Đợt: <b>{Enc(board.TenDot)}</b> · Trọng số: GVHD {board.TrongSoGVHD:0.##}% · GVPB {board.TrongSoGVPB:0.##}% · Hội đồng {board.TrongSoHoiDong:0.##}% · Điểm đạt: {board.DiemDat:0.00}</p>" +
            $"<p class='sub'>Ngày xuất: {Now.ToOffset(TimeSpan.FromHours(7)):dd/MM/yyyy HH:mm}</p>" +
            "<table><thead><tr>" +
            "<th>STT</th><th>Mã ĐT</th><th>Tên đề tài &amp; Nhóm SV</th><th>Lần</th>" +
            "<th>GVHD</th><th>GVPB</th><th>Hội đồng</th><th>Điểm tổng</th><th>Xếp loại</th><th>Kết quả</th>" +
            $"</tr></thead><tbody>{rowsHtml}</tbody></table>");

        byte[] pdf;
        try { pdf = await converter.HtmlToPdfAsync(html, ct); }
        catch (DocumentConversionException)
        {
            throw Problem(503, "Không thể tạo file PDF bảng điểm. Vui lòng kiểm tra dịch vụ chuyển đổi Gotenberg và thử lại.");
        }

        AddAudit(actor, null, HanhDongNhatKy.Export, "DotDangKy", roundId, null,
            new { maDot = roundId, soDeTai = calculated.Count }, "XuatBangDiemPDFDot");
        await db.SaveChangesAsync(ct);

        return (pdf, $"bang-diem-dot-{roundId}.pdf");
    }

    public async Task<(byte[] PdfBytes, string FileName)> ExportTopicScoreboardPdfAsync(
        int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var result = await GetTopicResultAsync(topicId, actor, role, ct);
        Require(result.KetQuaHienTai?.DiemTong != null,
            role == VaiTroHeThong.SinhVien
                ? "Kết quả chưa được Khoa công bố nên chưa thể xuất bảng điểm PDF."
                : "Đề tài chưa có bảng điểm tổng hợp để xuất PDF.");

        var cur = result.KetQuaHienTai!;
        var sourceRows = new StringBuilder();
        foreach (var src in result.NguonDiem)
        {
            var label = src.LoaiDiem switch
            {
                DefenseScoringPolicy.ScoreSupervisor => "GV Hướng dẫn",
                DefenseScoringPolicy.ScoreReviewer => "GV Phản biện",
                DefenseScoringPolicy.ScoreCouncil => $"Hội đồng ({src.VaiTroHoiDong ?? "Thành viên"})",
                _ => src.LoaiDiem
            };
            sourceRows.Append("<tr>")
                .Append($"<td>{Enc(label)}</td>")
                .Append($"<td>{Enc(src.TenNguoiCham)}</td>")
                .Append($"<td class='n'>{src.DiemSo:0.00}</td>")
                .Append($"<td>{Enc(src.NhanXet ?? "—")}</td>")
                .Append("</tr>");
        }

        var html = BuildPdfHtml(
            $"PHIẾU ĐIỂM BẢO VỆ ĐỀ TÀI NCKH SINH VIÊN",
            $"<p><b>Mã đề tài:</b> DT-{result.MaDeTai:D3} · <b>Đợt:</b> {Enc(result.TenDot)}</p>" +
            $"<p><b>Tên đề tài:</b> {Enc(result.TenDeTai)}</p>" +
            $"<p><b>Lần bảo vệ:</b> {cur.LanBaoVe} · <b>Hội đồng:</b> {Enc(cur.TenHoiDong ?? "—")} · <b>Ngày công bố:</b> {(result.NgayCongBo.HasValue ? result.NgayCongBo.Value.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm") : "Chưa công bố")}</p>" +
            "<table><thead><tr><th>Điểm GVHD</th><th>Điểm GVPB</th><th>Điểm Hội đồng</th><th>Điểm tổng</th><th>Xếp loại</th><th>Kết luận HĐ</th><th>Kết quả cuối</th></tr></thead>" +
            $"<tbody><tr><td class='n'>{cur.DiemGVHD:0.00}</td><td class='n'>{cur.DiemGVPB:0.00}</td><td class='n'>{cur.DiemHoiDong:0.00}</td><td class='n b'>{cur.DiemTong:0.00}</td><td class='c'>{Enc(cur.XepLoai)}</td><td class='c'>{Enc(cur.KetLuanHD)}</td><td class='c b'>{(cur.KetQuaCuoi == DefenseScoringPolicy.FinalPass ? "Đạt" : "Không đạt")}</td></tr></tbody></table>" +
            $"<p class='sub'>Trọng số áp dụng: GVHD {result.TrongSoGVHD:0.##}% · GVPB {result.TrongSoGVPB:0.##}% · Hội đồng {result.TrongSoHoiDong:0.##}% · Ngưỡng đạt: {result.DiemDat:0.00}</p>" +
            "<h3>Chi tiết nhận xét từng nguồn chấm</h3>" +
            $"<table><thead><tr><th>Nguồn</th><th>Người chấm</th><th>Điểm</th><th>Nhận xét</th></tr></thead><tbody>{sourceRows}</tbody></table>");

        byte[] pdf;
        try { pdf = await converter.HtmlToPdfAsync(html, ct); }
        catch (DocumentConversionException)
        {
            throw Problem(503, "Không thể tạo file PDF phiếu điểm. Vui lòng kiểm tra dịch vụ chuyển đổi Gotenberg và thử lại.");
        }

        AddAudit(actor, topicId, HanhDongNhatKy.Export, "TongHopDiem", cur.MaTongHop ?? topicId, null,
            new { topicId, cur.LanBaoVe, cur.DiemTong }, "XuatPhieuDiemPDF");
        await db.SaveChangesAsync(ct);

        return (pdf, $"phieu-diem-DT-{topicId:D3}.pdf");
    }

    // =========================================================================
    // UC-39: Khoa mở lượt Bảo vệ lại (khi Không đạt và còn lượt)
    // =========================================================================

    public async Task<object> ApproveRetakeDefenseAsync(int topicId, int actor, RetakeDefenseRequest request, CancellationToken ct)
    {
        var reason = RequireText(request.LyDo, "Lý do mở lượt bảo vệ lại", 5, 2000);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var topic = await db.DeTais.SingleOrDefaultAsync(d => d.MaDeTai == topicId && !d.DaHuy, ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");

        Require(!TrangThaiDeTai.IsTerminal(topic.TrangThai), "Đề tài đã kết thúc, không thể bảo vệ lại.");

        var config = await db.CauHinhDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == topic.MaDot, ct)
            ?? throw Problem(409, "Đợt chưa có cấu hình số lần bảo vệ lại.");

        var latestSchedule = await db.LichBaoVes
            .Where(l => l.MaDeTai == topicId && l.TrangThai != DefenseScoringPolicy.ScheduleCancelled)
            .OrderByDescending(l => l.LanBaoVe)
            .FirstOrDefaultAsync(ct) ?? throw Problem(409, "Đề tài chưa có lịch bảo vệ trước đó.");

        Require(latestSchedule.NgayChotDiem.HasValue, "Lần bảo vệ hiện tại chưa chốt điểm.");

        var latestSummary = await db.TongHopDiems
            .Where(s => s.MaDeTai == topicId && s.LanBaoVe == latestSchedule.LanBaoVe)
            .SingleOrDefaultAsync(ct);

        var hasPendingAppeal = await db.PhucKhaos.AnyAsync(p => p.MaDeTai == topicId && p.NgayXuLy == null, ct);

        Require(
            DefenseScoringPolicy.CanRequestRetake(
                latestSummary?.TrangThai, latestSummary?.NgayCongBo, latestSummary?.KetQuaCuoi,
                latestSchedule.LanBaoVe, config.SoLanBaoVeLaiToiDa, hasPendingAppeal),
            hasPendingAppeal
                ? "Đề tài đang có yêu cầu phúc khảo chưa xử lý; chưa thể mở bảo vệ lại."
                : "Đề tài không đủ điều kiện bảo vệ lại (phải đã công bố Không đạt và còn lượt bảo vệ lại).");

        var oldStatus = topic.TrangThai;
        topic.TrangThai = TrangThaiDeTai.DuDieuKienBaoVe;
        topic.NgayCapNhat = Now;

        AddAudit(actor, topicId, HanhDongNhatKy.Approve, "DeTai", topicId,
            new { trangThai = oldStatus, lanBaoVeTruoc = latestSchedule.LanBaoVe },
            new { trangThai = topic.TrangThai, lanBaoVeTiepTheo = latestSchedule.LanBaoVe + 1, giuDiemGVHDVaGVPB = true },
            $"MoBaoVeLai: {reason}");

        var recipients = (await TopicStudentIdsAsync(topicId, ct)).Concat(await TopicSupervisorIdsAsync(topicId, ct));
        await NotifyAsync(recipients, topicId,
            "Khoa đã phê duyệt cho bảo vệ lại",
            $"{topic.TenDeTai} được mở lượt bảo vệ lần {latestSchedule.LanBaoVe + 1}. Điểm GVHD và GVPB được giữ nguyên; chờ Khoa xếp lịch Hội đồng mới.",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new
        {
            topic.MaDeTai,
            trangThaiMoi = topic.TrangThai,
            lanBaoVeTiepTheo = latestSchedule.LanBaoVe + 1,
            message = $"Đã mở lượt bảo vệ lần {latestSchedule.LanBaoVe + 1}. Bạn có thể chuyển sang màn hình K10 để xếp lịch Hội đồng mới."
        };
    }

    // =========================================================================
    // UC-37 (SV11 & S04): Xem kết quả & bảng điểm (ẩn hoàn toàn trước khi công bố với SV)
    // =========================================================================

    public async Task<List<TopicResultDetailDto>> GetStudentResultsAsync(int actor, CancellationToken ct)
    {
        var topicIds = await db.NhomSinhViens.AsNoTracking()
            .Where(g => !g.DaXoa && g.MaDeTai != null
                && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
            .OrderByDescending(g => g.NgayTao)
            .Select(g => g.MaDeTai!.Value)
            .Distinct()
            .ToListAsync(ct);

        var results = new List<TopicResultDetailDto>();
        foreach (var id in topicIds)
            results.Add(await GetTopicResultAsync(id, actor, VaiTroHeThong.SinhVien, ct));
        return results;
    }

    public async Task<TopicResultDetailDto> GetTopicResultAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        await EnsureCanReadTopicResultAsync(topicId, actor, role, ct);

        var topic = await db.DeTais.AsNoTracking()
            .Where(d => d.MaDeTai == topicId)
            .Select(d => new
            {
                d.MaDeTai,
                d.TenDeTai,
                d.TrangThai,
                d.MaDot,
                TenDot = d.DotDangKy.TenDot,
                d.NgayCongBo
            })
            .SingleOrDefaultAsync(ct) ?? throw Problem(404, "Không tìm thấy đề tài.");

        var config = await db.CauHinhDots.AsNoTracking()
            .SingleOrDefaultAsync(c => c.MaDot == topic.MaDot, ct);

        var appealDeadline = await db.MocThoiGians.AsNoTracking()
            .Where(m => m.MaDot == topic.MaDot && m.LoaiMoc == "PhucKhao")
            .Select(m => (DateTimeOffset?)m.HanChot)
            .SingleOrDefaultAsync(ct);

        var schedules = await db.LichBaoVes.AsNoTracking()
            .Where(l => l.MaDeTai == topicId && l.TrangThai != DefenseScoringPolicy.ScheduleCancelled)
            .OrderByDescending(l => l.LanBaoVe)
            .Select(l => new
            {
                l.MaLich,
                l.LanBaoVe,
                TenHoiDong = l.HoiDong.TenHoiDong,
                l.PhongBaoVe,
                l.ThoiGianBatDau,
                l.NgayChotDiem,
                l.KetLuan,
                l.NoiDungCanChinhSua,
                l.HanChinhSua,
                l.NgayXacNhanChinhSua
            })
            .ToListAsync(ct);

        var summaries = await db.TongHopDiems.AsNoTracking()
            .Where(s => s.MaDeTai == topicId)
            .OrderByDescending(s => s.LanBaoVe)
            .ToListAsync(ct);

        var publishedSummaries = summaries
            .Where(s => DefenseScoringPolicy.IsPublishedForStudent(s.TrangThai, s.NgayCongBo))
            .ToList();
        var effectiveSummary = role == VaiTroHeThong.SinhVien
            ? publishedSummaries.FirstOrDefault()
            : summaries.FirstOrDefault();
        var effectiveSchedule = effectiveSummary is not null
            ? schedules.FirstOrDefault(s => s.LanBaoVe == effectiveSummary.LanBaoVe) ?? schedules.FirstOrDefault()
            : schedules.FirstOrDefault();
        var isPublished = effectiveSummary is not null
            && DefenseScoringPolicy.IsPublishedForStudent(effectiveSummary.TrangThai, effectiveSummary.NgayCongBo);
        var canViewScores = role != VaiTroHeThong.SinhVien || isPublished;

        var history = new List<DefenseAttemptHistoryDto>();
        if (canViewScores)
        {
            var attempts = schedules.Select(s => s.LanBaoVe).Union(summaries.Select(s => s.LanBaoVe)).OrderByDescending(x => x);
            foreach (var att in attempts)
            {
                var sch = schedules.FirstOrDefault(s => s.LanBaoVe == att);
                var sum = summaries.FirstOrDefault(s => s.LanBaoVe == att);
                if (role == VaiTroHeThong.SinhVien && !DefenseScoringPolicy.IsPublishedForStudent(sum?.TrangThai, sum?.NgayCongBo))
                    continue;

                history.Add(new DefenseAttemptHistoryDto(
                    LanBaoVe: att,
                    MaLich: sch?.MaLich,
                    TenHoiDong: sch?.TenHoiDong,
                    PhongBaoVe: sch?.PhongBaoVe,
                    ThoiGianBatDau: sch?.ThoiGianBatDau,
                    NgayChotDiem: sch?.NgayChotDiem,
                    KetLuanHD: sum?.KetLuanHD ?? sch?.KetLuan?.ToString(),
                    NoiDungCanChinhSua: sch?.NoiDungCanChinhSua,
                    HanChinhSua: sch?.HanChinhSua,
                    NgayXacNhanChinhSua: sch?.NgayXacNhanChinhSua,
                    MaTongHop: sum?.MaTongHop,
                    DiemGVHD: sum?.DiemGVHD,
                    DiemGVPB: sum?.DiemGVPB,
                    DiemHoiDong: sum?.DiemHoiDong,
                    DiemTong: sum?.DiemTong,
                    XepLoai: sum?.XepLoai,
                    KetQuaCuoi: sum?.KetQuaCuoi,
                    TrangThaiTongHop: sum?.TrangThai ?? DefenseScoringPolicy.SummaryDraft,
                    NgayCongBo: sum?.NgayCongBo));
            }
        }

        var sourceScores = new List<ScoreSourceItemDto>();
        if (canViewScores)
        {
            var rubricMap = await db.TieuChiRubrics.AsNoTracking()
                .Where(r => r.MaDot == topic.MaDot)
                .OrderBy(r => r.ThuTu)
                .ToDictionaryAsync(
                    r => r.MaTieuChi,
                    r => new RubricCriterionDto(r.MaTieuChi, r.ThuTu, r.TenTieuChi, r.TrongSo, r.NguongDiemLiet),
                    ct);

            var latestScheduleId = effectiveSchedule?.MaLich;
            var rawScores = await db.DiemDanhGias.AsNoTracking()
                .Where(d => d.MaDeTai == topicId && d.ThoiGianChot != null
                    && (d.LoaiDiem != DefenseScoringPolicy.ScoreCouncil || d.MaLich == latestScheduleId))
                .Select(d => new
                {
                    d.MaDiem,
                    d.LoaiDiem,
                    d.MaNguoiCham,
                    TenNguoiCham = d.NguoiCham.HoTen,
                    d.DiemSo,
                    d.DiemLiet,
                    d.LyDoDiemLiet,
                    d.NhanXet,
                    d.ThoiGianChot,
                    MaHoiDong = d.LichBaoVe != null ? (int?)d.LichBaoVe.MaHoiDong : null,
                    ChiTiet = d.ChiTietDiems.Select(c => new { c.MaTieuChi, c.Diem, c.NhanXet }).ToList()
                })
                .ToListAsync(ct);

            var councilRoleRows = latestScheduleId.HasValue
                ? await db.ThanhVienHoiDongs.AsNoTracking()
                    .Where(m => db.LichBaoVes.Any(l => l.MaLich == latestScheduleId.Value && l.MaHoiDong == m.MaHoiDong))
                    .Select(m => new { m.MaGiangVien, m.LoaiVaiTro })
                    .ToListAsync(ct)
                : [];
            var councilRoleMap = councilRoleRows.ToDictionary(m => m.MaGiangVien, m => m.LoaiVaiTro.ToString());

            foreach (var sc in rawScores.OrderBy(x => x.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor ? 0 : x.LoaiDiem == DefenseScoringPolicy.ScoreReviewer ? 1 : 2))
            {
                councilRoleMap.TryGetValue(sc.MaNguoiCham, out var hdRole);
                sourceScores.Add(new ScoreSourceItemDto(
                    sc.MaDiem,
                    sc.LoaiDiem,
                    sc.TenNguoiCham,
                    sc.LoaiDiem == DefenseScoringPolicy.ScoreCouncil ? hdRole : null,
                    sc.DiemSo,
                    sc.DiemLiet,
                    sc.LyDoDiemLiet,
                    sc.NhanXet,
                    sc.ThoiGianChot,
                    BuildScoreDetails(sc.ChiTiet.Select(c => (c.MaTieuChi, c.Diem, c.NhanXet)), rubricMap)));
            }
        }

        var hasActiveAppeal = await db.PhucKhaos.AnyAsync(p => p.MaDeTai == topicId && p.NgayXuLy == null, ct);
        var docs = canViewScores ? await LoadDefenseDocumentsAsync(topicId, ct) : new List<DefenseDocumentDto>();

        var needsCorrection = isPublished && effectiveSchedule is not null
            && (effectiveSchedule.KetLuan == KetLuanBaoVe.DatCoChinhSua || !string.IsNullOrWhiteSpace(effectiveSchedule.NoiDungCanChinhSua));

        return new TopicResultDetailDto(
            MaDeTai: topic.MaDeTai,
            TenDeTai: topic.TenDeTai,
            TrangThaiDeTai: topic.TrangThai,
            MaDot: topic.MaDot,
            TenDot: topic.TenDot,
            DaCongBo: isPublished,
            NgayCongBo: isPublished ? effectiveSummary!.NgayCongBo : null,
            TrongSoGVHD: config?.TrongSoGVHD ?? 0m,
            TrongSoGVPB: config?.TrongSoGVPB ?? 0m,
            TrongSoHoiDong: config?.TrongSoHoiDong ?? 0m,
            DiemDat: config?.DiemDat ?? 5m,
            HanPhucKhao: appealDeadline,
            CoTheGuiPhucKhao: role == VaiTroHeThong.SinhVien && DefenseScoringPolicy.CanSubmitAppeal(topic.TrangThai, effectiveSummary?.TrangThai, effectiveSummary?.NgayCongBo, appealDeadline, Now, hasActiveAppeal),
            CanChinhSuaSauBaoVe: needsCorrection,
            DaXacNhanChinhSua: effectiveSchedule?.NgayXacNhanChinhSua != null,
            HanChinhSua: needsCorrection ? effectiveSchedule!.HanChinhSua : null,
            NoiDungCanChinhSua: needsCorrection ? effectiveSchedule!.NoiDungCanChinhSua : null,
            MaLichHienTai: effectiveSchedule?.MaLich,
            KetQuaHienTai: history.FirstOrDefault(),
            LichSuBaoVe: history,
            NguonDiem: sourceScores,
            BienBanBaoVe: docs.Where(d => d.LoaiTaiLieu == DefenseScoringPolicy.DocDefenseMinutes).ToList(),
            BanChinhSua: docs.Where(d => d.LoaiTaiLieu == DefenseScoringPolicy.DocPostDefenseEdit).ToList());
    }

    // =========================================================================
    // UC-38 (GV12 & SV12): Biên bản bảo vệ & Chỉnh sửa sau bảo vệ
    // =========================================================================

    public async Task<DefenseDocumentDto?> SaveDefenseMinutesAsync(
        int sessionId, int actor, SaveDefenseMinutesRequest request, IFormFile? file, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var schedule = await db.LichBaoVes
            .Include(l => l.HoiDong)
            .Include(l => l.DeTai)
            .SingleOrDefaultAsync(l => l.MaLich == sessionId, ct)
            ?? throw Problem(404, "Không tìm thấy phiên bảo vệ.");

        var member = await db.ThanhVienHoiDongs.AsNoTracking()
            .SingleOrDefaultAsync(m => m.MaHoiDong == schedule.MaHoiDong && m.MaGiangVien == actor, ct);
        Require(member is { LoaiVaiTro: LoaiVaiTroHoiDong.ThuKy or LoaiVaiTroHoiDong.ChuTich },
            "Chỉ Thư ký hoặc Chủ tịch Hội đồng mới có quyền lập biên bản và yêu cầu chỉnh sửa.", 403);
        Require(schedule.TrangThai != DefenseScoringPolicy.ScheduleCancelled, "Lịch bảo vệ đã bị hủy.");

        var hasMinutesText = !string.IsNullOrWhiteSpace(request.NoiDungBienBan);
        var hasLink = !string.IsNullOrWhiteSpace(request.LinkTaiLieu);
        var hasCorrectionUpdate = !string.IsNullOrWhiteSpace(request.NoiDungCanChinhSua) || request.HanChinhSua.HasValue;
        Require(file is not null || hasMinutesText || hasLink || hasCorrectionUpdate,
            "Vui lòng nhập nội dung biên bản, tải tệp biên bản, nhập liên kết hoặc cập nhật yêu cầu chỉnh sửa.", 422);

        if (hasCorrectionUpdate)
        {
            Require(schedule.KetLuan is null or KetLuanBaoVe.DatCoChinhSua,
                "Chỉ được thiết lập nội dung hoặc hạn chỉnh sửa sau bảo vệ khi kết luận Hội đồng là Đạt có chỉnh sửa.");
        }

        if (!string.IsNullOrWhiteSpace(request.NoiDungCanChinhSua))
        {
            Require(schedule.NgayXacNhanChinhSua is null, "Bản chỉnh sửa sau bảo vệ đã được xác nhận hoàn tất.");
            schedule.NoiDungCanChinhSua = RequireText(request.NoiDungCanChinhSua, "Nội dung cần chỉnh sửa", 5, 4000);
        }

        if (request.HanChinhSua.HasValue)
        {
            Require(schedule.NgayXacNhanChinhSua is null, "Bản chỉnh sửa sau bảo vệ đã được xác nhận hoàn tất.");
            var deadline = request.HanChinhSua.Value.ToUniversalTime();
            Require(deadline > Now, "Hạn chỉnh sửa sau bảo vệ phải lớn hơn thời điểm hiện tại.", 422);
            schedule.HanChinhSua = deadline;
        }

        TaiLieu? createdDoc = null;
        if (file is not null || hasLink || hasMinutesText)
        {
            createdDoc = await SaveDefenseDocumentAsync(
                schedule.DeTai, actor, DefenseScoringPolicy.DocDefenseMinutes,
                request.LinkTaiLieu, request.Snapshot, file,
                hasMinutesText && file is null && !hasLink ? request.NoiDungBienBan!.Trim() : null,
                $"Biên bản bảo vệ lần {schedule.LanBaoVe}", ct);
        }

        AddAudit(actor, schedule.MaDeTai, HanhDongNhatKy.Update, "LichBaoVe", schedule.MaLich,
            null,
            new
            {
                maTaiLieuBienBan = createdDoc?.MaTaiLieu,
                schedule.NoiDungCanChinhSua,
                schedule.HanChinhSua
            },
            "LuuBienBanBaoVe");

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        if (createdDoc is null) return null;
        var uploader = await db.NguoiDungs.AsNoTracking().Where(u => u.MaNguoiDung == actor).Select(u => u.HoTen).SingleAsync(ct);
        return new DefenseDocumentDto(createdDoc.MaTaiLieu, createdDoc.LoaiTaiLieu, createdDoc.KieuNguon.ToString(),
            createdDoc.PhienBan, createdDoc.TrangThai, createdDoc.GhiChu, createdDoc.Snapshot, uploader, createdDoc.NgayNop);
    }

    public async Task<List<PostDefenseEditItemDto>> GetStudentPostDefenseEditsAsync(int actor, CancellationToken ct)
    {
        var topicIds = await db.NhomSinhViens.AsNoTracking()
            .Where(g => !g.DaXoa && g.MaDeTai != null
                && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
            .Select(g => g.MaDeTai!.Value)
            .Distinct()
            .ToListAsync(ct);

        if (topicIds.Count == 0) return new List<PostDefenseEditItemDto>();

        var publishedTopics = await db.TongHopDiems.AsNoTracking()
            .Where(s => topicIds.Contains(s.MaDeTai) && s.NgayCongBo != null
                && (s.TrangThai == DefenseScoringPolicy.SummaryPublished || s.TrangThai == DefenseScoringPolicy.SummaryAdjusted))
            .Select(s => new { s.MaDeTai, s.LanBaoVe })
            .ToListAsync(ct);

        var schedules = await db.LichBaoVes.AsNoTracking()
            .Where(l => topicIds.Contains(l.MaDeTai)
                && l.NgayChotDiem != null
                && (l.KetLuan == KetLuanBaoVe.DatCoChinhSua || l.NoiDungCanChinhSua != null))
            .OrderByDescending(l => l.LanBaoVe)
            .Select(l => new
            {
                l.MaLich,
                l.MaDeTai,
                TenDeTai = l.DeTai.TenDeTai,
                TrangThaiDeTai = l.DeTai.TrangThai,
                l.LanBaoVe,
                TenHoiDong = l.HoiDong.TenHoiDong,
                l.KetLuan,
                l.NoiDungCanChinhSua,
                l.HanChinhSua,
                l.NgayXacNhanChinhSua,
                NguoiXacNhanChinhSua = l.NguoiXacNhanChinhSua != null ? l.NguoiXacNhanChinhSua.HoTen : null
            })
            .ToListAsync(ct);

        var items = new List<PostDefenseEditItemDto>();
        var now = Now;
        foreach (var s in schedules)
        {
            if (!publishedTopics.Any(p => p.MaDeTai == s.MaDeTai && p.LanBaoVe == s.LanBaoVe))
                continue;

            var docs = await LoadDefenseDocumentsAsync(s.MaDeTai, ct);
            var overdue = s.HanChinhSua.HasValue && now > s.HanChinhSua.Value && s.NgayXacNhanChinhSua is null;
            int? daysLeft = s.HanChinhSua.HasValue ? (int)Math.Ceiling((s.HanChinhSua.Value - now).TotalDays) : null;

            items.Add(new PostDefenseEditItemDto(
                MaLich: s.MaLich,
                MaDeTai: s.MaDeTai,
                TenDeTai: s.TenDeTai,
                TrangThaiDeTai: s.TrangThaiDeTai,
                LanBaoVe: s.LanBaoVe,
                TenHoiDong: s.TenHoiDong,
                KetLuan: s.KetLuan?.ToString(),
                NoiDungCanChinhSua: s.NoiDungCanChinhSua,
                HanChinhSua: s.HanChinhSua,
                QuaHan: overdue,
                SoNgayConLai: daysLeft,
                NgayXacNhanChinhSua: s.NgayXacNhanChinhSua,
                NguoiXacNhanChinhSua: s.NguoiXacNhanChinhSua,
                CoTheNop: s.NgayXacNhanChinhSua is null && !overdue && !TrangThaiDeTai.IsTerminal(s.TrangThaiDeTai),
                BienBanBaoVe: docs.Where(d => d.LoaiTaiLieu == DefenseScoringPolicy.DocDefenseMinutes).ToList(),
                BanChinhSua: docs.Where(d => d.LoaiTaiLieu == DefenseScoringPolicy.DocPostDefenseEdit).ToList()));
        }

        return items;
    }

    public async Task<DefenseDocumentDto> SubmitPostDefenseEditAsync(
        int sessionId, int actor, SubmitPostDefenseEditRequest request, IFormFile? file, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var schedule = await db.LichBaoVes
            .Include(l => l.DeTai)
            .SingleOrDefaultAsync(l => l.MaLich == sessionId, ct)
            ?? throw Problem(404, "Không tìm thấy phiên bảo vệ.");

        var isMember = await db.NhomSinhViens.AnyAsync(g => !g.DaXoa && g.MaDeTai == schedule.MaDeTai
            && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)), ct);
        Require(isMember, "Bạn không thuộc nhóm sinh viên của đề tài này.", 403);

        var isPublished = await db.TongHopDiems.AnyAsync(s => s.MaDeTai == schedule.MaDeTai
            && s.LanBaoVe == schedule.LanBaoVe && s.NgayCongBo != null
            && (s.TrangThai == DefenseScoringPolicy.SummaryPublished || s.TrangThai == DefenseScoringPolicy.SummaryAdjusted), ct);
        Require(isPublished, "Chỉ được nộp bản chỉnh sửa sau khi Khoa công bố kết quả.");
        Require(schedule.KetLuan == KetLuanBaoVe.DatCoChinhSua || !string.IsNullOrWhiteSpace(schedule.NoiDungCanChinhSua),
            "Đề tài không có yêu cầu chỉnh sửa sau bảo vệ.");
        Require(schedule.NgayXacNhanChinhSua is null, "Bản chỉnh sửa sau bảo vệ đã được xác nhận hoàn tất.");
        Require(!schedule.HanChinhSua.HasValue || Now <= schedule.HanChinhSua.Value,
            "Đã quá hạn nộp bản chỉnh sửa sau bảo vệ.");
        Require(file is not null || !string.IsNullOrWhiteSpace(request.LinkTaiLieu),
            "Vui lòng tải tệp bản chỉnh sửa hoặc cung cấp liên kết tài liệu.", 422);

        var doc = await SaveDefenseDocumentAsync(
            schedule.DeTai, actor, DefenseScoringPolicy.DocPostDefenseEdit,
            request.LinkTaiLieu, request.Snapshot, file, null,
            string.IsNullOrWhiteSpace(request.GhiChu) ? $"Bản chỉnh sửa sau bảo vệ lần {schedule.LanBaoVe}" : request.GhiChu.Trim(),
            ct);

        AddAudit(actor, schedule.MaDeTai, HanhDongNhatKy.Add, "TaiLieu", doc.MaTaiLieu,
            null,
            new { doc.MaTaiLieu, doc.PhienBan, doc.LoaiTaiLieu, doc.GhiChu, maLich = schedule.MaLich },
            "NopBanChinhSuaSauBaoVe");

        var councilOfficers = await db.ThanhVienHoiDongs.AsNoTracking()
            .Where(m => m.MaHoiDong == schedule.MaHoiDong
                && (m.LoaiVaiTro == LoaiVaiTroHoiDong.ChuTich || m.LoaiVaiTro == LoaiVaiTroHoiDong.ThuKy))
            .Select(m => m.MaGiangVien)
            .ToArrayAsync(ct);

        await NotifyAsync(councilOfficers, schedule.MaDeTai,
            "Nhóm sinh viên đã nộp bản chỉnh sửa sau bảo vệ",
            $"{schedule.DeTai.TenDeTai} · Phiên bản v{doc.PhienBan}. Vui lòng kiểm tra và xác nhận tại GV12.",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var uploader = await db.NguoiDungs.AsNoTracking().Where(u => u.MaNguoiDung == actor).Select(u => u.HoTen).SingleAsync(ct);
        return new DefenseDocumentDto(doc.MaTaiLieu, doc.LoaiTaiLieu, doc.KieuNguon.ToString(),
            doc.PhienBan, doc.TrangThai, doc.GhiChu, doc.Snapshot, uploader, doc.NgayNop);
    }

    public async Task<object> ConfirmPostDefenseEditAsync(
        int sessionId, int actor, ConfirmPostDefenseEditRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var schedule = await db.LichBaoVes
            .Include(l => l.DeTai)
            .SingleOrDefaultAsync(l => l.MaLich == sessionId, ct)
            ?? throw Problem(404, "Không tìm thấy phiên bảo vệ.");

        var member = await db.ThanhVienHoiDongs.AsNoTracking()
            .SingleOrDefaultAsync(m => m.MaHoiDong == schedule.MaHoiDong && m.MaGiangVien == actor, ct);
        Require(member is { LoaiVaiTro: LoaiVaiTroHoiDong.ChuTich or LoaiVaiTroHoiDong.ThuKy },
            "Chỉ Chủ tịch hoặc Thư ký Hội đồng mới có quyền xác nhận bản chỉnh sửa sau bảo vệ.", 403);
        Require(schedule.KetLuan == KetLuanBaoVe.DatCoChinhSua || !string.IsNullOrWhiteSpace(schedule.NoiDungCanChinhSua),
            "Phiên bảo vệ này không có yêu cầu chỉnh sửa sau bảo vệ.");
        Require(schedule.NgayXacNhanChinhSua is null, "Bản chỉnh sửa sau bảo vệ đã được xác nhận trước đó.");

        var latestEditDoc = await db.TaiLieus
            .Where(t => t.MaDeTai == schedule.MaDeTai && t.LoaiTaiLieu == DefenseScoringPolicy.DocPostDefenseEdit)
            .OrderByDescending(t => t.PhienBan)
            .FirstOrDefaultAsync(ct) ?? throw Problem(409, "Nhóm sinh viên chưa nộp bản chỉnh sửa nào để xác nhận.");

        var note = request.ChapNhan
            ? request.NhanXet?.Trim()
            : RequireText(request.NhanXet, "Lý do yêu cầu chỉnh sửa lại", 5, 2000);

        var now = Now;
        var before = new
        {
            schedule.NgayXacNhanChinhSua,
            trangThaiTaiLieu = latestEditDoc.TrangThai,
            trangThaiDeTai = schedule.DeTai.TrangThai
        };

        if (request.ChapNhan)
        {
            schedule.MaNguoiXacNhanChinhSua = actor;
            schedule.NgayXacNhanChinhSua = now;
            schedule.PhienBan++;
            latestEditDoc.TrangThai = "DaXacNhan";
            if (schedule.DeTai.TrangThai == TrangThaiDeTai.ChoChinhSuaSauBaoVe)
            {
                schedule.DeTai.TrangThai = TrangThaiDeTai.DaCongBoKetQua;
                schedule.DeTai.NgayCapNhat = now;
            }
        }
        else
        {
            latestEditDoc.TrangThai = "CanSuaLai";
            latestEditDoc.GhiChu = note;
        }

        AddAudit(actor, schedule.MaDeTai,
            request.ChapNhan ? HanhDongNhatKy.Approve : HanhDongNhatKy.Reject,
            "LichBaoVe", schedule.MaLich,
            before,
            new
            {
                schedule.NgayXacNhanChinhSua,
                trangThaiTaiLieu = latestEditDoc.TrangThai,
                trangThaiDeTai = schedule.DeTai.TrangThai,
                nhanXet = note
            },
            request.ChapNhan ? "XacNhanChinhSuaSauBaoVe" : $"YeuCauSuaLaiSauBaoVe: {note}");

        var students = await TopicStudentIdsAsync(schedule.MaDeTai, ct);
        var faculty = await FacultyUsersAsync(ct);
        await NotifyAsync(
            request.ChapNhan ? students.Concat(faculty) : students,
            schedule.MaDeTai,
            request.ChapNhan ? "Đã xác nhận hoàn tất chỉnh sửa sau bảo vệ" : "Yêu cầu nộp lại bản chỉnh sửa sau bảo vệ",
            request.ChapNhan
                ? $"{schedule.DeTai.TenDeTai} đã được Hội đồng xác nhận hoàn tất chỉnh sửa."
                : $"{schedule.DeTai.TenDeTai} · Lý do: {note}",
            ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new
        {
            schedule.MaLich,
            chapNhan = request.ChapNhan,
            schedule.NgayXacNhanChinhSua,
            message = request.ChapNhan
                ? "Đã xác nhận nhóm hoàn tất chỉnh sửa sau bảo vệ."
                : "Đã trả về yêu cầu nhóm sinh viên tiếp tục chỉnh sửa."
        };
    }

    public async Task<TaiLieu> GetDefenseDocumentForDownloadAsync(int docId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var doc = await db.TaiLieus.AsNoTracking()
            .SingleOrDefaultAsync(t => t.MaTaiLieu == docId
                && (t.LoaiTaiLieu == DefenseScoringPolicy.DocDefenseMinutes || t.LoaiTaiLieu == DefenseScoringPolicy.DocPostDefenseEdit), ct)
            ?? throw Problem(404, "Không tìm thấy tài liệu bảo vệ.");

        await EnsureCanReadTopicResultAsync(doc.MaDeTai, actor, role, ct);
        if (role == VaiTroHeThong.SinhVien)
        {
            var published = await db.TongHopDiems.AsNoTracking()
                .AnyAsync(s => s.MaDeTai == doc.MaDeTai && s.NgayCongBo != null
                    && (s.TrangThai == DefenseScoringPolicy.SummaryPublished || s.TrangThai == DefenseScoringPolicy.SummaryAdjusted), ct);
            Require(published, "Chỉ được tải tài liệu bảo vệ sau khi Khoa công bố kết quả.", 403);
        }
        return doc;
    }

    // =========================================================================
    // Helper nội bộ
    // =========================================================================

    private async Task<TongHopDiem> UpsertScoreSummaryInternalAsync(
        LichBaoVe schedule, CauHinhDot config, decimal councilAvg, DateTimeOffset now, CancellationToken ct)
    {
        var preScores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => d.MaDeTai == schedule.MaDeTai
                && (d.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor || d.LoaiDiem == DefenseScoringPolicy.ScoreReviewer)
                && d.ThoiGianChot != null)
            .Select(d => new { d.LoaiDiem, d.DiemSo })
            .ToListAsync(ct);

        var diemGvhd = preScores.FirstOrDefault(p => p.LoaiDiem == DefenseScoringPolicy.ScoreSupervisor)?.DiemSo;
        var diemGvpb = preScores.FirstOrDefault(p => p.LoaiDiem == DefenseScoringPolicy.ScoreReviewer)?.DiemSo;

        var calc = DefenseScoringPolicy.ComputeFinalScore(
            diemGvhd, diemGvpb, councilAvg,
            config.TrongSoGVHD, config.TrongSoGVPB, config.TrongSoHoiDong,
            config.DiemDat, schedule.KetLuan, config.ThangXepLoai);

        var summary = await db.TongHopDiems
            .SingleOrDefaultAsync(s => s.MaDeTai == schedule.MaDeTai && s.LanBaoVe == schedule.LanBaoVe, ct);

        if (summary is null)
        {
            summary = new TongHopDiem
            {
                MaDeTai = schedule.MaDeTai,
                LanBaoVe = schedule.LanBaoVe
            };
            db.TongHopDiems.Add(summary);
        }

        summary.DiemGVHD = diemGvhd;
        summary.DiemGVPB = diemGvpb;
        summary.DiemHoiDong = councilAvg;
        summary.KetLuanHD = schedule.KetLuan?.ToString();

        if (calc.IsComplete)
        {
            summary.DiemTong = calc.DiemTong;
            summary.XepLoai = calc.XepLoai;
            summary.KetQuaCuoi = calc.KetQuaCuoi;
            summary.NgayTinh = now;
            if (summary.TrangThai is DefenseScoringPolicy.SummaryDraft or "")
                summary.TrangThai = DefenseScoringPolicy.SummaryCalculated;
        }
        else
        {
            summary.DiemTong = null;
            summary.XepLoai = null;
            summary.KetQuaCuoi = null;
            summary.TrangThai = DefenseScoringPolicy.SummaryDraft;
        }

        await db.SaveChangesAsync(ct);
        return summary;
    }

    private async Task<TaiLieu> SaveDefenseDocumentAsync(
        DeTai topic, int actor, string docType,
        string? link, string? snapshot, IFormFile? file, string? textContent, string note, CancellationToken ct)
    {
        var previous = await db.TaiLieus
            .Where(t => t.MaDeTai == topic.MaDeTai && t.LoaiTaiLieu == docType)
            .OrderByDescending(t => t.PhienBan)
            .FirstOrDefaultAsync(ct);

        Require(snapshot is null || snapshot.Length <= 1000, "Thông tin snapshot tối đa 1000 ký tự.", 422);
        Require(note.Length <= 2000, "Ghi chú tài liệu tối đa 2000 ký tự.", 422);

        string path;
        string meta;
        KieuNguonTaiLieu source;
        string? uploadedObjectKey = null;

        try
        {
            if (file is not null)
            {
                var fileName = Path.GetFileName(file.FileName);
                var ext = Path.GetExtension(fileName).ToLowerInvariant();
                Require(file.Length is > 0 and <= 25 * 1024 * 1024 && AllowedFileExtensions.Contains(ext),
                    "Tệp không hợp lệ (tối đa 25 MB; định dạng PDF, DOCX, XLSX, ZIP, RAR, TXT, PNG, JPG).", 422);

                await using var stream = file.OpenReadStream();
                var header = new byte[8];
                var read = await stream.ReadAtLeastAsync(header.AsMemory(), header.Length, false, ct);
                stream.Position = 0;
                Require(CompletionPolicy.MatchesFileSignature(ext, header.AsSpan(0, read)),
                    "Nội dung tệp không khớp với định dạng mở rộng.", 422);

                var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
                stream.Position = 0;
                path = $"defense/{topic.MaDeTai}/{docType.ToLowerInvariant()}-{Guid.NewGuid():N}{ext}";
                await storage.PutAsync(path, stream, ext == ".pdf" ? "application/pdf" : "application/octet-stream", ct);
                uploadedObjectKey = path;
                meta = JsonSerializer.Serialize(new { fileName, size = file.Length, checksum = hash }, Json);
                source = KieuNguonTaiLieu.Tep;
            }
            else if (!string.IsNullOrWhiteSpace(link))
            {
                var cleanLink = link.Trim();
                Require(CompletionPolicy.IsSafeLink(cleanLink), "Liên kết HTTP/HTTPS không hợp lệ.", 422);
                path = cleanLink;
                meta = JsonSerializer.Serialize(new { url = cleanLink, reference = snapshot?.Trim() }, Json);
                source = KieuNguonTaiLieu.LienKet;
            }
            else
            {
                var cleanText = RequireText(textContent, "Nội dung biên bản", 5, 20000);
                var bytes = Encoding.UTF8.GetBytes(cleanText);
                var hash = Convert.ToHexString(SHA256.HashData(bytes));
                path = $"defense/{topic.MaDeTai}/bien-ban-{Guid.NewGuid():N}.txt";
                await using var mem = new MemoryStream(bytes);
                await storage.PutAsync(path, mem, "text/plain; charset=utf-8", ct);
                uploadedObjectKey = path;
                meta = JsonSerializer.Serialize(new { fileName = $"bien-ban-v{(previous?.PhienBan ?? 0) + 1}.txt", size = bytes.Length, checksum = hash, noiDung = cleanText }, Json);
                source = KieuNguonTaiLieu.Tep;
            }

            var doc = new TaiLieu
            {
                MaDeTai = topic.MaDeTai,
                MaNguoiNop = actor,
                LoaiTaiLieu = docType,
                KieuNguon = source,
                DuongDan = path,
                PhienBan = (previous?.PhienBan ?? 0) + 1,
                MaTaiLieuThayThe = previous?.MaTaiLieu,
                TrangThai = "DaNop",
                QuaHan = false,
                Snapshot = meta,
                GhiChu = note,
                NgayNop = Now
            };
            db.TaiLieus.Add(doc);
            await db.SaveChangesAsync(ct);
            return doc;
        }
        catch
        {
            if (uploadedObjectKey is not null)
            {
                try { await storage.DeleteAsync(uploadedObjectKey, CancellationToken.None); }
                catch { /* best-effort cleanup */ }
            }
            throw;
        }
    }

    private async Task EnsureCanReadTopicResultAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin) return;

        if (role == VaiTroHeThong.SinhVien)
        {
            var ok = await db.NhomSinhViens.AnyAsync(g => !g.DaXoa && g.MaDeTai == topicId
                && (g.MaTruongNhom == actor || g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)), ct);
            Require(ok, "Bạn không có quyền xem kết quả của đề tài này.", 403);
            return;
        }

        var lecturerOk = await db.VaiTroGiangViens.AnyAsync(v => v.MaDeTai == topicId && v.MaGiangVien == actor, ct)
            || await db.LichBaoVes.AnyAsync(l => l.MaDeTai == topicId && l.HoiDong.ThanhVienHoiDongs.Any(m => m.MaGiangVien == actor), ct);
        Require(lecturerOk, "Bạn không có quyền xem kết quả của đề tài này.", 403);
    }

    private async Task<List<DefenseDocumentDto>> LoadDefenseDocumentsAsync(int topicId, CancellationToken ct)
    {
        var rows = await db.TaiLieus.AsNoTracking()
            .Where(t => t.MaDeTai == topicId
                && (t.LoaiTaiLieu == DefenseScoringPolicy.DocDefenseMinutes || t.LoaiTaiLieu == DefenseScoringPolicy.DocPostDefenseEdit))
            .OrderByDescending(t => t.PhienBan)
            .ThenByDescending(t => t.NgayNop)
            .Select(t => new
            {
                t.MaTaiLieu,
                t.LoaiTaiLieu,
                t.KieuNguon,
                t.PhienBan,
                t.TrangThai,
                t.GhiChu,
                t.Snapshot,
                NguoiNop = t.NguoiNop.HoTen,
                t.NgayNop
            })
            .ToListAsync(ct);

        return rows.Select(t => new DefenseDocumentDto(
            t.MaTaiLieu,
            t.LoaiTaiLieu,
            t.KieuNguon.ToString(),
            t.PhienBan,
            t.TrangThai,
            t.GhiChu,
            t.Snapshot,
            t.NguoiNop,
            t.NgayNop)).ToList();
    }

    private async Task<Dictionary<int, List<string>>> LoadTopicMembersMapAsync(int[] topicIds, CancellationToken ct)
    {
        var rows = await db.ThanhVienNhoms.AsNoTracking()
            .Where(m => m.NhomSinhVien.MaDeTai != null && topicIds.Contains(m.NhomSinhVien.MaDeTai.Value)
                && !m.NhomSinhVien.DaXoa && m.TrangThai == TrangThaiThanhVienNhom.DaVao)
            .Select(m => new { MaDeTai = m.NhomSinhVien.MaDeTai!.Value, Text = m.SinhVien.HoTen + " (" + m.SinhVien.MaSo + ")" })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.MaDeTai).ToDictionary(g => g.Key, g => g.Select(x => x.Text).ToList());
    }

    private async Task<Dictionary<int, string>> LoadTopicSupervisorMapAsync(int[] topicIds, CancellationToken ct)
    {
        var rows = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => topicIds.Contains(v.MaDeTai) && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => new { v.MaDeTai, v.GiangVien.HoTen })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.MaDeTai).ToDictionary(g => g.Key, g => g.First().HoTen);
    }

    private static List<CouncilScoreDetailDto> BuildScoreDetails(
        IEnumerable<(int MaTieuChi, decimal Diem, string? NhanXet)> items,
        IReadOnlyDictionary<int, RubricCriterionDto> rubricMap)
    {
        return items
            .Where(i => rubricMap.ContainsKey(i.MaTieuChi))
            .Select(i =>
            {
                var r = rubricMap[i.MaTieuChi];
                var failed = r.NguongDiemLiet.HasValue && i.Diem < r.NguongDiemLiet.Value;
                return new CouncilScoreDetailDto(r.MaTieuChi, r.ThuTu, r.TenTieuChi, r.TrongSo, r.NguongDiemLiet, i.Diem, i.NhanXet, failed);
            })
            .OrderBy(x => x.ThuTu)
            .ToList();
    }

    private Task<int[]> TopicStudentIdsAsync(int topicId, CancellationToken ct) =>
        db.ThanhVienNhoms.AsNoTracking()
            .Where(m => m.NhomSinhVien.MaDeTai == topicId && !m.NhomSinhVien.DaXoa && m.TrangThai == TrangThaiThanhVienNhom.DaVao)
            .Select(m => m.MaSinhVien).Distinct().ToArrayAsync(ct);

    private Task<int[]> TopicSupervisorIdsAsync(int topicId, CancellationToken ct) =>
        db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).Distinct().ToArrayAsync(ct);

    private Task<int[]> FacultyUsersAsync(CancellationToken ct) =>
        db.NguoiDungs.AsNoTracking()
            .Where(u => u.VaiTroHeThong == VaiTroHeThong.Khoa && !u.DaXoa && !u.DaKhoa)
            .Select(u => u.MaNguoiDung).ToArrayAsync(ct);

    private async Task NotifyAsync(IEnumerable<int> userIds, int topicId, string title, string body, CancellationToken ct)
    {
        var now = Now;
        foreach (var uid in userIds.Distinct())
        {
            db.ThongBaos.Add(new ThongBao
            {
                MaNguoiDung = uid,
                LoaiThongBao = "BaoVeVaKetQua",
                KenhGui = KenhGuiThongBao.TrongHeThong,
                TieuDe = title,
                NoiDung = body,
                LoaiDoiTuong = "DeTai",
                MaDoiTuong = topicId,
                TrangThaiGui = TrangThaiGuiThongBao.DaGui,
                NgayGui = now,
                NgayTao = now
            });
        }
        await Task.CompletedTask;
    }

    private void AddAudit(int actor, int? topicId, string action, string entityType, long entityId, object? before, object? after, string reason)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = action,
            LoaiThucThe = entityType,
            MaThucThe = entityId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after, Json),
            LyDo = reason,
            ThoiGian = Now
        });
    }

    private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string BuildPdfHtml(string title, string body) =>
        "<!doctype html><html lang='vi'><head><meta charset='utf-8'/>" +
        $"<title>{Enc(title)}</title>" +
        "<style>" +
        "body{font-family:Arial,Helvetica,sans-serif;font-size:13px;color:#1f2937;margin:28px;line-height:1.5;}" +
        "h1{font-size:18px;text-align:center;margin:8px 0 4px;color:#1e3a8a;}" +
        "h2{font-size:13px;text-align:center;margin:0;color:#4b5563;text-transform:uppercase;}" +
        "h3{font-size:14px;margin:18px 0 8px;color:#111827;}" +
        ".sub{text-align:center;color:#4b5563;margin:4px 0 12px;}" +
        "table{width:100%;border-collapse:collapse;margin-top:10px;}" +
        "th,td{border:1px solid #cbd5e1;padding:6px 8px;vertical-align:top;}" +
        "th{background:#f1f5f9;font-weight:700;text-align:center;}" +
        ".c{text-align:center;}.n{text-align:right;font-variant-numeric:tabular-nums;}.b{font-weight:700;}" +
        "@media print{body{margin:14mm;}}" +
        "</style></head><body>" +
        "<h2>TRƯỜNG ĐẠI HỌC CÔNG NGHỆ THÔNG TIN · HỆ THỐNG QUẢN LÝ NCKH SINH VIÊN</h2>" +
        $"<h1>{Enc(title)}</h1>{body}</body></html>";
}
