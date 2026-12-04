using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DefenseScheduling;

public sealed class DefenseSchedulingService(AppDbContext db, ScheduleConstraintChecker checker,
    DefenseCommitteeService committees, ScheduleNotificationService notifications)
    : IDefenseSchedulingService
{
    private const string Draft = "DuKien";
    private const string Official = "ChinhThuc";

    public async Task<IReadOnlyList<ScheduleDto>> ListAsync(int roundId, CancellationToken ct)
    {
        await EnsureRoundAsync(roundId, ct);
        return await db.LichBaoVes.AsNoTracking().Where(x => x.HoiDong.MaDot == roundId)
            .OrderBy(x => x.ThoiGianBatDau).Take(200).Select(x => new ScheduleDto(
                x.MaLich, x.MaHoiDong, x.HoiDong.TenHoiDong, x.MaDeTai, x.DeTai.TenDeTai,
                x.DeTai.TrangThai, x.MaPhong, x.PhongBaoVe, x.ThoiGianBatDau,
                x.ThoiGianKetThuc, x.LanBaoVe, x.PhienBan, x.TrangThai)).ToListAsync(ct);
    }

    public async Task<SchedulePreviewResult> CreateDraftAsync(CreateDraftScheduleRequest request,
        int actorId, CancellationToken ct)
    {
        ValidateSlot(request.ThoiGianBatDau, request.ThoiGianKetThuc, request.PhongBaoVe,
            request.MaPhong);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var council = await db.HoiDongs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaHoiDong == request.MaHoiDong, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy Hội đồng.");
        var topic = await db.DeTais.SingleOrDefaultAsync(x => x.MaDeTai == request.MaDeTai &&
            x.MaDot == council.MaDot, ct)
            ?? throw new RegistrationProblem(422, "Đề tài không thuộc cùng đợt với Hội đồng.");
        if (!DefenseSchedulingPolicies.CanScheduleTopic(topic.TrangThai, topic.DaHuy))
            throw new RegistrationProblem(409,
                "Đề tài chưa được xác nhận đủ điều kiện bảo vệ; không thể xếp lịch.");
        if (await db.LichBaoVes.AnyAsync(x => x.MaDeTai == topic.MaDeTai &&
            x.TrangThai != "DaHuy" && x.NgayChotDiem == null, ct))
            throw new RegistrationProblem(409,
                "Đề tài đã có lịch bảo vệ; không thể tạo thêm lịch cho cùng lượt bảo vệ.");
        await committees.EnsureCouncilReadyForTopicAsync(council.MaHoiDong, topic.MaDeTai,
            council.MaDot, ct);
        var room = await ResolveRoomAsync(request.MaPhong, request.PhongBaoVe, ct);
        var conflicts = await checker.CheckAsync(council.MaHoiDong, topic.MaDeTai, room.MaPhong,
            room.TenPhong, request.ThoiGianBatDau.ToUniversalTime(),
            request.ThoiGianKetThuc.ToUniversalTime(), council.MaDot, null, ct);
        if (conflicts.Count > 0)
        {
            Audit(actorId, topic.MaDeTai, "XepLich.XemTruoc", 0, null,
                new { request.MaHoiDong, request.MaDeTai, request.ThoiGianBatDau,
                    request.ThoiGianKetThuc, room.MaPhong, conflicts });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(null, false, conflicts);
        }

        var attempt = await db.LichBaoVes.Where(x => x.MaDeTai == request.MaDeTai)
            .Select(x => (int?)x.LanBaoVe).MaxAsync(ct) ?? 0;
        var draft = new LichBaoVe
        {
            MaHoiDong = council.MaHoiDong, MaDeTai = topic.MaDeTai, MaPhong = room.MaPhong,
            LanBaoVe = attempt + 1, PhongBaoVe = room.TenPhong,
            ThoiGianBatDau = request.ThoiGianBatDau.ToUniversalTime(),
            ThoiGianKetThuc = request.ThoiGianKetThuc.ToUniversalTime(), TrangThai = Draft,
            PhienBan = 1
        };
        db.LichBaoVes.Add(draft);
        await db.SaveChangesAsync(ct);
        Audit(actorId, topic.MaDeTai, "XepLich.XemTruoc", draft.MaLich, null,
            new { draft.MaHoiDong, draft.MaDeTai, draft.MaPhong, draft.PhongBaoVe,
                draft.ThoiGianBatDau, draft.ThoiGianKetThuc, draft.PhienBan });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(draft.MaLich, true, []);
    }

    public async Task<AutoDraftSchedulesResult> CreateAutoDraftsAsync(int roundId, int actorId,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await EnsureRoundAsync(roundId, ct);
        var topics = await db.DeTais.Where(x => x.MaDot == roundId && !x.DaHuy &&
                x.TrangThai == TrangThaiDeTai.DuDieuKienBaoVe &&
                !db.LichBaoVes.Any(l => l.MaDeTai == x.MaDeTai && l.TrangThai != "DaHuy" &&
                    l.NgayChotDiem == null))
            .OrderBy(x => x.MaDeTai).Take(200).ToListAsync(ct);
        var minimum = await db.CauHinhDots.Where(x => x.MaDot == roundId)
            .Select(x => (int?)x.SoTVHoiDongToiThieu).SingleOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(409, "Đợt chưa có cấu hình số Ủy viên tối thiểu.");
        var councils = await db.HoiDongs.Where(x => x.MaDot == roundId)
            .Include(x => x.ThanhVienHoiDongs).OrderBy(x => x.MaHoiDong).ToListAsync(ct);
        var readyCouncils = councils.Where(x =>
            DefenseSchedulingPolicies.MissingCommitteePositions(minimum,
                x.ThanhVienHoiDongs.Select(m => (m.MaGiangVien, m.LoaiVaiTro))).Count == 0).ToArray();
        var slots = await db.KhungPhongBaoVes.Where(x => x.MaDot == roundId &&
                x.PhongBaoVe.HoatDong).Include(x => x.PhongBaoVe)
            .OrderBy(x => x.BatDau).ThenBy(x => x.MaPhong).ThenBy(x => x.KetThuc).ToListAsync(ct);
        var candidates = DefenseSchedulingPolicies.EnumerateOneHourSlots(
            slots.Select(x => new DefenseSchedulingPolicies.RoomSlotCandidate(
                x.MaPhong, x.PhongBaoVe.TenPhong,
                x.BatDau, x.KetThuc))).ToArray();
        var created = new List<LichBaoVe>();
        var unresolved = new List<ScheduleConflictDto>();

        foreach (var topic in topics)
        {
            var allocated = false;
            var bestConflicts = (IReadOnlyList<ScheduleConflictDto>?)null;
            if (readyCouncils.Length == 0)
                bestConflicts =
                [
                    new("THIEU_GV_RANH", null, null, null,
                        "Đợt chưa có Hội đồng đủ vị trí để xếp lịch.", topic.MaDeTai)
                ];
            else if (candidates.Length == 0)
                bestConflicts =
                [
                    new("THIEU_VI_TRI", null, null, null,
                        "Đợt chưa có khung giờ phòng đang hoạt động.", topic.MaDeTai)
                ];

            foreach (var council in readyCouncils)
            {
                foreach (var candidate in candidates)
                {
                    var conflicts = await checker.CheckAsync(council.MaHoiDong, topic.MaDeTai,
                        candidate.MaPhong, candidate.TenPhong, candidate.BatDau, candidate.KetThuc,
                        roundId, null, ct);
                    if (conflicts.Count == 0)
                    {
                        var attempt = await db.LichBaoVes.Where(x => x.MaDeTai == topic.MaDeTai)
                            .Select(x => (int?)x.LanBaoVe).MaxAsync(ct) ?? 0;
                        var draft = new LichBaoVe
                        {
                            MaHoiDong = council.MaHoiDong, HoiDong = council,
                            MaDeTai = topic.MaDeTai, DeTai = topic, MaPhong = candidate.MaPhong,
                            PhongBaoVe = candidate.TenPhong, ThoiGianBatDau = candidate.BatDau,
                            ThoiGianKetThuc = candidate.KetThuc, LanBaoVe = attempt + 1,
                            TrangThai = Draft, PhienBan = 1
                        };
                        db.LichBaoVes.Add(draft);
                        await db.SaveChangesAsync(ct);
                        created.Add(draft);
                        Audit(actorId, topic.MaDeTai, "XepLich.XemTruoc", draft.MaLich, null,
                            new
                            {
                                Kieu = "TuDong", draft.MaHoiDong, draft.MaDeTai, draft.MaPhong,
                                draft.PhongBaoVe, draft.ThoiGianBatDau,
                                draft.ThoiGianKetThuc, draft.PhienBan
                            });
                        allocated = true;
                        break;
                    }
                    if (bestConflicts is null || conflicts.Count < bestConflicts.Count)
                        bestConflicts = conflicts;
                }
                if (allocated) break;
            }

            if (!allocated && bestConflicts is not null)
            {
                unresolved.AddRange(bestConflicts);
                Audit(actorId, topic.MaDeTai, "XepLich.XemTruoc", 0, null,
                    new { Kieu = "TuDong", topic.MaDeTai, conflicts = bestConflicts });
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(created.Select(ToDto).ToArray(), unresolved);
    }

    public async Task<ScheduleDto> UpdateAsync(int scheduleId, UpdateScheduleRequest request,
        int actorId, CancellationToken ct)
    {
        ValidateSlot(request.ThoiGianBatDau, request.ThoiGianKetThuc, request.PhongBaoVe,
            request.MaPhong);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var schedule = await db.LichBaoVes.Include(x => x.HoiDong).Include(x => x.DeTai)
            .SingleOrDefaultAsync(x => x.MaLich == scheduleId, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy lịch bảo vệ.");
        if (schedule.TrangThai != Draft)
            throw new RegistrationProblem(409, "Chỉ có thể chỉnh tay lịch dự kiến.");
        if (!DefenseSchedulingPolicies.HasExpectedVersion(schedule.PhienBan, request.PhienBan))
            throw new RegistrationProblem(409, "Lịch đã được người khác thay đổi. Vui lòng tải lại.");
        await committees.EnsureCouncilReadyForTopicAsync(schedule.MaHoiDong, schedule.MaDeTai,
            schedule.HoiDong.MaDot, ct);
        var room = await ResolveRoomAsync(request.MaPhong, request.PhongBaoVe, ct);
        var conflicts = await checker.CheckAsync(schedule.MaHoiDong, schedule.MaDeTai, room.MaPhong,
            room.TenPhong, request.ThoiGianBatDau.ToUniversalTime(),
            request.ThoiGianKetThuc.ToUniversalTime(), schedule.HoiDong.MaDot, schedule.MaLich, ct);
        if (conflicts.Count > 0) throw new ScheduleConflictException(conflicts);
        var before = new { schedule.MaPhong, schedule.PhongBaoVe, schedule.ThoiGianBatDau,
            schedule.ThoiGianKetThuc, schedule.PhienBan };
        schedule.MaPhong = room.MaPhong;
        schedule.PhongBaoVe = room.TenPhong;
        schedule.ThoiGianBatDau = request.ThoiGianBatDau.ToUniversalTime();
        schedule.ThoiGianKetThuc = request.ThoiGianKetThuc.ToUniversalTime();
        schedule.PhienBan++;
        Audit(actorId, schedule.MaDeTai, "XepLich.ChinhTay", schedule.MaLich, before,
            new { schedule.MaPhong, schedule.PhongBaoVe, schedule.ThoiGianBatDau,
                schedule.ThoiGianKetThuc, schedule.PhienBan });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        { throw new RegistrationProblem(409, "Lịch đã được người khác thay đổi. Vui lòng tải lại."); }
        await tx.CommitAsync(ct);
        return ToDto(schedule);
    }

    public async Task DeleteDraftAsync(int scheduleId, int actorId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var schedule = await db.LichBaoVes.SingleOrDefaultAsync(x => x.MaLich == scheduleId, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy lịch bảo vệ.");
        if (!DefenseSchedulingPolicies.CanDeleteSchedule(schedule.TrangThai))
            throw new RegistrationProblem(409, "Chỉ có thể xóa lịch dự kiến chưa được duyệt.");

        var before = new
        {
            schedule.MaLich, schedule.MaHoiDong, schedule.MaDeTai, schedule.MaPhong,
            schedule.PhongBaoVe, schedule.ThoiGianBatDau, schedule.ThoiGianKetThuc,
            TrangThaiLich = schedule.TrangThai, schedule.PhienBan
        };
        Audit(actorId, schedule.MaDeTai, HanhDongNhatKy.ScheduleDraftDelete, schedule.MaLich, before, null);
        db.LichBaoVes.Remove(schedule);
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        { throw new RegistrationProblem(409, "Lịch đã thay đổi hoặc được duyệt. Vui lòng tải lại."); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.SerializationFailure })
        { throw new RegistrationProblem(409, "Lịch đã thay đổi hoặc được duyệt. Vui lòng tải lại."); }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        { throw new RegistrationProblem(409, "Lịch đã thay đổi hoặc được duyệt. Vui lòng tải lại."); }
    }

    public async Task<ApproveSchedulesResult> ApproveAsync(int roundId, int actorId, CancellationToken ct)
    {
        await EnsureRoundAsync(roundId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var drafts = await db.LichBaoVes.Where(x => x.HoiDong.MaDot == roundId &&
            x.TrangThai == Draft).Include(x => x.HoiDong).Include(x => x.DeTai).ToListAsync(ct);
        if (drafts.Count == 0)
            throw new RegistrationProblem(409, "Không có lịch dự kiến để duyệt.");
        var now = DateTimeOffset.UtcNow;

        // Đề tài có thể đã rút, hủy hoặc đổi trạng thái từ lúc lập lịch nháp: không duyệt và không ghi đè trạng thái của chúng.
        var schedules = new List<LichBaoVe>();
        var skipped = new List<SkippedScheduleDto>();
        foreach (var draft in drafts)
        {
            if (DefenseSchedulingPolicies.CanScheduleTopic(draft.DeTai.TrangThai, draft.DeTai.DaHuy))
            {
                schedules.Add(draft);
                continue;
            }
            var reason = draft.DeTai.DaHuy
                ? "Đề tài đã bị hủy."
                : $"Đề tài đã chuyển sang trạng thái {draft.DeTai.TrangThai}, không còn đủ điều kiện xếp lịch.";
            skipped.Add(new(draft.MaLich, draft.MaDeTai, draft.DeTai.TrangThai, reason));
            draft.TrangThai = "DaHuy";
            Audit(actorId, draft.MaDeTai, HanhDongNhatKy.ScheduleDraftDelete, draft.MaLich,
                new { TrangThaiLich = Draft, TrangThaiDeTai = draft.DeTai.TrangThai, draft.PhienBan },
                new { TrangThaiLich = "DaHuy", LyDo = reason });
        }

        var allConflicts = new List<ScheduleConflictDto>();
        foreach (var schedule in schedules)
            allConflicts.AddRange(await checker.CheckAsync(schedule.MaHoiDong, schedule.MaDeTai,
                schedule.MaPhong, schedule.PhongBaoVe, schedule.ThoiGianBatDau,
                schedule.ThoiGianKetThuc, roundId, schedule.MaLich, ct));
        if (!DefenseSchedulingPolicies.CanApprove(allConflicts))
            throw new ScheduleConflictException(allConflicts);

        var councilIds = schedules.Select(x => x.MaHoiDong).Distinct().ToArray();
        foreach (var schedule in schedules)
        {
            var before = new { TrangThaiLich = schedule.TrangThai,
                TrangThaiDeTai = schedule.DeTai.TrangThai, schedule.PhienBan };
            schedule.TrangThai = Official;
            schedule.PhienBan++;
            schedule.DeTai.TrangThai = TrangThaiDeTai.DaXepLichBaoVe;
            schedule.DeTai.NgayCapNhat = now;
            Audit(actorId, schedule.MaDeTai, "XepLich.DuyetLich", schedule.MaLich, before,
                new { TrangThaiLich = schedule.TrangThai,
                    TrangThaiDeTai = schedule.DeTai.TrangThai, schedule.PhienBan });
        }
        foreach (var council in await db.HoiDongs.Where(x => councilIds.Contains(x.MaHoiDong)).ToListAsync(ct))
            council.TrangThai = "DaXepLich";
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        { throw new RegistrationProblem(409, "Lịch đã thay đổi. Vui lòng tải lại và kiểm tra lại."); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.SerializationFailure })
        { throw new RegistrationProblem(409, "Lịch đã thay đổi. Vui lòng tải lại và kiểm tra lại."); }
        await tx.CommitAsync(ct);
        foreach (var schedule in schedules)
            await notifications.SendScheduleAsync(schedule.MaLich, "Lịch bảo vệ chính thức", null, ct);
        return new(schedules.Count, skipped);
    }

    public async Task<ScheduleHistoryPageDto> HistoryAsync(int roundId, int page,
        CancellationToken ct)
    {
        if (page < 1) throw new RegistrationProblem(400, "Trang lịch sử phải bắt đầu từ 1.");
        return await HistoryQueryAsync(roundId, page, ct);
    }

    private async Task<ScheduleHistoryPageDto> HistoryQueryAsync(int roundId, int page,
        CancellationToken ct)
    {
        await EnsureRoundAsync(roundId, ct);
        var topicIds = await db.DeTais.AsNoTracking().Where(x => x.MaDot == roundId)
            .Select(x => x.MaDeTai).ToArrayAsync(ct);
        var query = db.NhatKyHeThongs.AsNoTracking()
            .Where(x => x.HanhDong.StartsWith("XepLich.") &&
                x.MaDeTai.HasValue && topicIds.Contains(x.MaDeTai.Value));
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, total / DefenseSchedulingPolicies.ScheduleHistoryPageSize +
            (total % DefenseSchedulingPolicies.ScheduleHistoryPageSize == 0 ? 0 : 1));
        var currentPage = Math.Min(page, totalPages);
        var items = await DefenseSchedulingPolicies.ScheduleHistoryPage(query
            .OrderByDescending(x => x.ThoiGian).ThenByDescending(x => x.MaNhatKy), currentPage)
            .Select(x => new ScheduleHistoryDto(
                x.MaNhatKy, x.MaNguoiDung, x.HanhDong, x.MaThucThe, x.GiaTriCu, x.GiaTriMoi,
                x.ThoiGian)).ToListAsync(ct);
        return new ScheduleHistoryPageDto(items, total, currentPage,
            DefenseSchedulingPolicies.ScheduleHistoryPageSize);
    }

    private async Task<PhongBaoVe> ResolveRoomAsync(int? roomId, string? roomName,
        CancellationToken ct)
    {
        var room = roomId.HasValue
            ? await db.PhongBaoVes.SingleOrDefaultAsync(x => x.MaPhong == roomId, ct)
            : await db.PhongBaoVes.SingleOrDefaultAsync(x =>
                x.TenPhong.ToLower() == (roomName ?? "").Trim().ToLower(), ct);
        if (room is null) throw new RegistrationProblem(422, "Không tìm thấy phòng bảo vệ đã chọn.");
        if (!room.HoatDong) throw new RegistrationProblem(409, "Phòng đã ngừng hoạt động.");
        return room;
    }

    private async Task EnsureRoundAsync(int roundId, CancellationToken ct)
    {
        if (roundId <= 0 || !await db.DotDangKys.AnyAsync(x => x.MaDot == roundId && !x.DaXoa, ct))
            throw new RegistrationProblem(404, "Không tìm thấy đợt đăng ký.");
    }

    private static void ValidateSlot(DateTimeOffset start, DateTimeOffset end, string? roomName,
        int? roomId)
    {
        if (!roomId.HasValue && string.IsNullOrWhiteSpace(roomName))
            throw new RegistrationProblem(422, "Cần chọn phòng bảo vệ.");
        if (roomName?.Trim().Length > 100)
            throw new RegistrationProblem(422, "Tên phòng tối đa 100 ký tự.");
        if (start == default || end == default || end <= start)
            throw new RegistrationProblem(422, "Khung giờ phải có bắt đầu trước kết thúc.");
    }

    private void Audit(int actorId, int topicId, string action, long entityId, object? before,
        object? after)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actorId, MaDeTai = topicId, HanhDong = action,
            LoaiThucThe = "LichBaoVe", MaThucThe = entityId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after),
            ThoiGian = DateTimeOffset.UtcNow
        });
    }

    private static ScheduleDto ToDto(LichBaoVe x) => new(x.MaLich, x.MaHoiDong,
        x.HoiDong.TenHoiDong, x.MaDeTai, x.DeTai.TenDeTai, x.DeTai.TrangThai, x.MaPhong,
        x.PhongBaoVe, x.ThoiGianBatDau, x.ThoiGianKetThuc, x.LanBaoVe, x.PhienBan, x.TrangThai);
}
