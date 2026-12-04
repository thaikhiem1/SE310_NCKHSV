using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DefenseScheduling;

public sealed class DefenseResourceService(AppDbContext db)
{
    public Task<List<RoomDto>> RoomsAsync(CancellationToken ct) =>
        db.PhongBaoVes.AsNoTracking().OrderBy(x => x.TenPhong)
            .Select(x => new RoomDto(x.MaPhong, x.TenPhong, x.SucChua, x.HoatDong, x.GhiChu))
            .ToListAsync(ct);

    public async Task<PagedResultDto<RoomDto>> RoomPageAsync(int page, CancellationToken ct)
    {
        if (page < 1) throw new RegistrationProblem(400, "Trang danh mục phòng phải bắt đầu từ 1.");
        var query = db.PhongBaoVes.AsNoTracking();
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (total - 1) / DefenseSchedulingPolicies.DefenseRoomsPageSize + 1);
        var currentPage = Math.Min(page, totalPages);
        var items = await DefenseSchedulingPolicies.Paginate(query.OrderBy(x => x.TenPhong)
                .ThenBy(x => x.MaPhong), currentPage, DefenseSchedulingPolicies.DefenseRoomsPageSize)
            .Select(x => new RoomDto(x.MaPhong, x.TenPhong, x.SucChua, x.HoatDong, x.GhiChu))
            .ToListAsync(ct);
        return new PagedResultDto<RoomDto>(items, total, currentPage,
            DefenseSchedulingPolicies.DefenseRoomsPageSize);
    }

    public async Task<RoomDto> CreateRoomAsync(CreateRoomRequest request, CancellationToken ct)
    {
        var room = new PhongBaoVe
        {
            TenPhong = ValidateRoomName(request.TenPhong),
            SucChua = ValidateCapacity(request.SucChua), GhiChu = ValidateNote(request.GhiChu)
        };
        if (await db.PhongBaoVes.AnyAsync(x => x.TenPhong.ToLower() == room.TenPhong.ToLower(), ct))
            throw new RegistrationProblem(409, "Tên phòng đã tồn tại.");
        db.PhongBaoVes.Add(room);
        await db.SaveChangesAsync(ct);
        return new(room.MaPhong, room.TenPhong, room.SucChua, room.HoatDong, room.GhiChu);
    }

    public async Task<RoomDto> UpdateRoomAsync(int id, UpdateRoomRequest request, CancellationToken ct)
    {
        var room = await db.PhongBaoVes.SingleOrDefaultAsync(x => x.MaPhong == id, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy phòng.");
        var name = ValidateRoomName(request.TenPhong);
        if (await db.PhongBaoVes.AnyAsync(x => x.MaPhong != id &&
            x.TenPhong.ToLower() == name.ToLower(), ct))
            throw new RegistrationProblem(409, "Tên phòng đã tồn tại.");
        room.TenPhong = name;
        room.SucChua = ValidateCapacity(request.SucChua);
        room.HoatDong = request.HoatDong;
        room.GhiChu = ValidateNote(request.GhiChu);
        await db.SaveChangesAsync(ct);
        return new(room.MaPhong, room.TenPhong, room.SucChua, room.HoatDong, room.GhiChu);
    }

    public async Task<List<RoomSlotDto>> SlotsAsync(int roundId, CancellationToken ct)
    {
        await EnsureRoundAsync(roundId, ct);
        return await db.KhungPhongBaoVes.AsNoTracking().Where(x => x.MaDot == roundId)
            .OrderBy(x => x.BatDau).Select(x => new RoomSlotDto(x.MaKhung, x.MaDot,
                x.MaPhong, x.PhongBaoVe.TenPhong, x.BatDau, x.KetThuc)).ToListAsync(ct);
    }

    public async Task<PagedResultDto<RoomSlotDto>> SlotPageAsync(int roundId, int page,
        CancellationToken ct)
    {
        if (page < 1) throw new RegistrationProblem(400, "Trang khung giờ phải bắt đầu từ 1.");
        await EnsureRoundAsync(roundId, ct);
        var query = db.KhungPhongBaoVes.AsNoTracking().Where(x => x.MaDot == roundId);
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (total - 1) / DefenseSchedulingPolicies.RoomSlotsPageSize + 1);
        var currentPage = Math.Min(page, totalPages);
        var items = await DefenseSchedulingPolicies.Paginate(query.OrderBy(x => x.BatDau)
                .ThenBy(x => x.MaKhung), currentPage, DefenseSchedulingPolicies.RoomSlotsPageSize)
            .Select(x => new RoomSlotDto(x.MaKhung, x.MaDot, x.MaPhong,
                x.PhongBaoVe.TenPhong, x.BatDau, x.KetThuc)).ToListAsync(ct);
        return new PagedResultDto<RoomSlotDto>(items, total, currentPage,
            DefenseSchedulingPolicies.RoomSlotsPageSize);
    }

    public async Task<RoomSlotDto> CreateSlotAsync(CreateRoomSlotRequest request, CancellationToken ct)
    {
        await EnsureRoundAsync(request.MaDot, ct);
        ValidateSlot(request.BatDau, request.KetThuc);
        var room = await db.PhongBaoVes.SingleOrDefaultAsync(x => x.MaPhong == request.MaPhong, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy phòng.");
        if (!room.HoatDong) throw new RegistrationProblem(409, "Phòng đã ngừng hoạt động.");
        if (await db.KhungPhongBaoVes.AnyAsync(x => x.MaDot == request.MaDot &&
            x.MaPhong == request.MaPhong && x.BatDau == request.BatDau.ToUniversalTime(), ct))
            throw new RegistrationProblem(409, "Đã có khung giờ phòng bắt đầu cùng thời điểm.");
        var slot = new KhungPhongBaoVe
        {
            MaDot = request.MaDot, MaPhong = request.MaPhong,
            BatDau = request.BatDau.ToUniversalTime(), KetThuc = request.KetThuc.ToUniversalTime()
        };
        db.KhungPhongBaoVes.Add(slot);
        await db.SaveChangesAsync(ct);
        return new(slot.MaKhung, slot.MaDot, slot.MaPhong, room.TenPhong, slot.BatDau, slot.KetThuc);
    }

    public async Task DeleteSlotAsync(int id, CancellationToken ct)
    {
        var slot = await db.KhungPhongBaoVes.SingleOrDefaultAsync(x => x.MaKhung == id, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy khung giờ phòng.");
        var used = await db.LichBaoVes.AnyAsync(x => x.TrangThai != "DaHuy" && x.MaPhong == slot.MaPhong &&
            x.HoiDong.MaDot == slot.MaDot && x.ThoiGianBatDau < slot.KetThuc &&
            slot.BatDau < x.ThoiGianKetThuc, ct);
        if (used)
            throw new RegistrationProblem(409, "Khung giờ đã được dùng cho lịch bảo vệ.");
        db.KhungPhongBaoVes.Remove(slot);
        await db.SaveChangesAsync(ct);
    }

    public async Task<List<AvailabilityDto>> MyAvailabilityAsync(int lecturerId, int roundId,
        CancellationToken ct)
    {
        await EnsureRoundAsync(roundId, ct);
        return await AvailabilityQuery(db.LichRanhGiangViens.Where(x =>
            x.MaGiangVien == lecturerId && x.MaDot == roundId), ct);
    }

    public async Task<List<AvailabilityDto>> FacultyAvailabilityAsync(int roundId, CancellationToken ct)
    {
        await EnsureRoundAsync(roundId, ct);
        return await AvailabilityQuery(db.LichRanhGiangViens.Where(x => x.MaDot == roundId), ct);
    }

    public async Task<AvailabilityDto> CreateAvailabilityAsync(int lecturerId,
        CreateAvailabilityRequest request, CancellationToken ct)
    {
        await EnsureRoundAsync(request.MaDot, ct);
        ValidateSlot(request.BatDau, request.KetThuc);
        var note = request.GhiChu?.Trim();
        if (note?.Length > 250) throw new RegistrationProblem(422, "Ghi chú tối đa 250 ký tự.");
        var item = new LichRanhGiangVien
        {
            MaGiangVien = lecturerId, MaDot = request.MaDot,
            BatDau = request.BatDau.ToUniversalTime(), KetThuc = request.KetThuc.ToUniversalTime(),
            GhiChu = note
        };
        db.LichRanhGiangViens.Add(item);
        await db.SaveChangesAsync(ct);
        var lecturer = await db.NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNguoiDung == lecturerId, ct);
        return new(item.MaLichRanh, lecturerId, lecturer.MaSo, lecturer.HoTen, item.MaDot,
            item.BatDau, item.KetThuc, item.GhiChu);
    }

    public async Task DeleteAvailabilityAsync(int lecturerId, int id, CancellationToken ct)
    {
        var item = await db.LichRanhGiangViens.SingleOrDefaultAsync(
            x => x.MaLichRanh == id && x.MaGiangVien == lecturerId, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy lịch rảnh của bạn.");
        db.LichRanhGiangViens.Remove(item);
        await db.SaveChangesAsync(ct);
    }

    private static Task<List<AvailabilityDto>> AvailabilityQuery(
        IQueryable<LichRanhGiangVien> query, CancellationToken ct) =>
        query.AsNoTracking().OrderBy(x => x.BatDau).Select(x => new AvailabilityDto(
            x.MaLichRanh, x.MaGiangVien, x.GiangVien.MaSo, x.GiangVien.HoTen, x.MaDot,
            x.BatDau, x.KetThuc, x.GhiChu)).ToListAsync(ct);

    private async Task EnsureRoundAsync(int roundId, CancellationToken ct)
    {
        if (!await db.DotDangKys.AnyAsync(x => x.MaDot == roundId && !x.DaXoa, ct))
            throw new RegistrationProblem(404, "Không tìm thấy đợt đăng ký.");
    }

    private static string ValidateRoomName(string? value)
    {
        var name = value?.Trim() ?? "";
        if (name.Length is < 1 or > 100) throw new RegistrationProblem(422, "Tên phòng từ 1–100 ký tự.");
        return name;
    }
    private static int? ValidateCapacity(int? value)
    {
        if (value <= 0) throw new RegistrationProblem(422, "Sức chứa phải lớn hơn 0.");
        return value;
    }
    private static string? ValidateNote(string? value)
    {
        var note = value?.Trim();
        if (note?.Length > 500) throw new RegistrationProblem(422, "Ghi chú tối đa 500 ký tự.");
        return note;
    }
    private static void ValidateSlot(DateTimeOffset start, DateTimeOffset end)
    {
        if (start == default || end == default || end <= start)
            throw new RegistrationProblem(422, "Khung giờ phải có bắt đầu trước kết thúc.");
    }
}
