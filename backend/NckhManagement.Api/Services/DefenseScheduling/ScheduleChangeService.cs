using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DefenseScheduling;

public sealed class ScheduleChangeService(AppDbContext db, ScheduleConstraintChecker checker,
    DefenseCommitteeService committees, ScheduleNotificationService notifications,
    TimeProvider timeProvider)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<int> CreateAsync(RequestScheduleChangeRequest input, int actorId,
        CancellationToken ct)
    {
        ValidateRequestedSlot(input.ThoiGianBatDau, input.ThoiGianKetThuc, input.PhongBaoVe,
            input.MaPhong);
        if (string.IsNullOrWhiteSpace(input.LyDo) || input.LyDo.Trim().Length < 10 ||
            input.LyDo.Length > 2000)
            throw new RegistrationProblem(422, "Vui lòng nhập lý do đổi lịch từ 10–2000 ký tự.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var schedule = await db.LichBaoVes.AsNoTracking().Where(x => x.MaLich == input.MaLich)
            .Select(x => new
            {
                x.MaLich, x.MaDeTai, x.HoiDong.MaDot, x.TrangThai, x.ThoiGianBatDau,
                IsMember = x.HoiDong.ThanhVienHoiDongs.Any(m => m.MaGiangVien == actorId),
                IsSupervisor = db.VaiTroGiangViens.Any(v => v.MaDeTai == x.MaDeTai &&
                    v.MaGiangVien == actorId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
                    v.NgayKetThuc == null)
            }).SingleOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy lịch bảo vệ.");
        if (!schedule.IsMember && !schedule.IsSupervisor)
            throw new RegistrationProblem(403, "Bạn không tham gia lịch này.");
        if (schedule.TrangThai != "ChinhThuc")
            throw new RegistrationProblem(409, "Chỉ gửi yêu cầu đổi lịch đã công bố chính thức.");
        if (!DefenseSchedulingPolicies.CanRequestOrDecideScheduleChange(
                schedule.ThoiGianBatDau, timeProvider.GetUtcNow()))
            throw new RegistrationProblem(409, "Không thể yêu cầu đổi lịch đã bắt đầu.");
        if (await db.YeuCaus.AnyAsync(x => x.MaLichBaoVe == input.MaLich &&
                x.LoaiYeuCau == "DoiLichBaoVe" && x.TrangThai == TrangThaiYeuCau.ChoDuyet, ct))
            throw new RegistrationProblem(409, "Lịch này đã có yêu cầu đổi đang chờ Khoa xử lý.");
        var roomName = input.PhongBaoVe?.Trim();
        if (input.MaPhong.HasValue)
        {
            var room = await db.PhongBaoVes.AsNoTracking().SingleOrDefaultAsync(
                x => x.MaPhong == input.MaPhong && x.HoatDong, ct)
                ?? throw new RegistrationProblem(422, "Không tìm thấy phòng đang hoạt động.");
            roomName = room.TenPhong;
        }
        var request = new YeuCau
        {
            LoaiYeuCau = "DoiLichBaoVe", MaDot = schedule.MaDot, MaDeTai = schedule.MaDeTai,
            MaLichBaoVe = schedule.MaLich, MaNguoiGui = actorId, LyDo = input.LyDo.Trim(),
            TrangThai = TrangThaiYeuCau.ChoDuyet,
            NoiDungDeXuat = JsonSerializer.Serialize(new ScheduleChangeProposal(
                roomName!, input.MaPhong, input.ThoiGianBatDau.ToUniversalTime(),
                input.ThoiGianKetThuc.ToUniversalTime()), JsonOptions),
            NgayGui = DateTimeOffset.UtcNow
        };
        db.YeuCaus.Add(request);
        await db.SaveChangesAsync(ct);
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actorId, MaDeTai = schedule.MaDeTai, HanhDong = "ADD",
            LoaiThucThe = "YeuCau", MaThucThe = request.MaYeuCau,
            GiaTriMoi = JsonSerializer.Serialize(new { request.LoaiYeuCau,
                request.MaLichBaoVe, request.NoiDungDeXuat }),
            LyDo = request.LyDo, ThoiGian = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return request.MaYeuCau;
    }

    public async Task<object> DecideAsync(int requestId, DecideScheduleChangeRequest input,
        int actorId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var request = await db.YeuCaus.SingleOrDefaultAsync(x => x.MaYeuCau == requestId &&
            x.LoaiYeuCau == "DoiLichBaoVe", ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy yêu cầu đổi lịch.");
        if (request.TrangThai != TrangThaiYeuCau.ChoDuyet)
            throw new RegistrationProblem(409, "Yêu cầu đã được xử lý.");
        if (!input.ChapNhan && string.IsNullOrWhiteSpace(input.GhiChu))
            throw new RegistrationProblem(422, "Cần nhập lý do khi từ chối.");
        if (input.GhiChu?.Length > 2000)
            throw new RegistrationProblem(422, "Ghi chú tối đa 2000 ký tự.");
        var schedule = await db.LichBaoVes.Include(x => x.HoiDong)
            .SingleOrDefaultAsync(x => x.MaLich == request.MaLichBaoVe, ct)
            ?? throw new RegistrationProblem(404, "Lịch bảo vệ không còn tồn tại.");
        if (schedule.TrangThai != "ChinhThuc")
            throw new RegistrationProblem(409, "Lịch không còn ở trạng thái chính thức.");
        if (!DefenseSchedulingPolicies.CanRequestOrDecideScheduleChange(
                schedule.ThoiGianBatDau, timeProvider.GetUtcNow()))
            throw new RegistrationProblem(409, "Không thể xử lý yêu cầu đổi lịch đã bắt đầu.");
        var before = new { schedule.MaPhong, schedule.PhongBaoVe, schedule.ThoiGianBatDau,
            schedule.ThoiGianKetThuc, schedule.PhienBan };
        var errors = Array.Empty<ScheduleConflictDto>();
        if (input.ChapNhan)
        {
            var proposal = DeserializeProposal(request.NoiDungDeXuat);
            await committees.EnsureCouncilReadyForTopicAsync(schedule.MaHoiDong, schedule.MaDeTai,
                request.MaDot ?? schedule.HoiDong.MaDot, ct);
            var room = proposal.MaPhong.HasValue
                ? await db.PhongBaoVes.SingleOrDefaultAsync(x => x.MaPhong == proposal.MaPhong, ct)
                : await db.PhongBaoVes.SingleOrDefaultAsync(x =>
                    x.TenPhong.ToLower() == proposal.PhongBaoVe.Trim().ToLower(), ct);
            if (room is null || !room.HoatDong)
                throw new RegistrationProblem(422, "Không tìm thấy phòng đang hoạt động trong đề xuất.");
            ValidateSlot(proposal);
            errors = (await checker.CheckAsync(schedule.MaHoiDong, schedule.MaDeTai, room.MaPhong,
                room.TenPhong, proposal.ThoiGianBatDau.ToUniversalTime(),
                proposal.ThoiGianKetThuc.ToUniversalTime(), schedule.HoiDong.MaDot,
                schedule.MaLich, ct)).ToArray();
            if (!DefenseSchedulingPolicies.CanApplyScheduleChange(errors))
            {
                request.TrangThai = TrangThaiYeuCau.TuChoi;
                request.GhiChuDuyet = string.Join("; ", errors.Select(x => x.ThongDiep));
            }
            else
            {
                schedule.MaPhong = room.MaPhong;
                schedule.PhongBaoVe = room.TenPhong;
                schedule.ThoiGianBatDau = proposal.ThoiGianBatDau.ToUniversalTime();
                schedule.ThoiGianKetThuc = proposal.ThoiGianKetThuc.ToUniversalTime();
                schedule.PhienBan++;
                request.TrangThai = TrangThaiYeuCau.DaDuyet;
                request.GhiChuDuyet = string.IsNullOrWhiteSpace(input.GhiChu) ? null : input.GhiChu.Trim();
            }
        }
        else
        {
            request.TrangThai = TrangThaiYeuCau.TuChoi;
            request.GhiChuDuyet = input.GhiChu!.Trim();
        }
        request.MaNguoiDuyet = actorId;
        request.NgayDuyet = DateTimeOffset.UtcNow;
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actorId, MaDeTai = schedule.MaDeTai, HanhDong = "XepLich.DoiLich",
            LoaiThucThe = "LichBaoVe", MaThucThe = schedule.MaLich,
            GiaTriCu = JsonSerializer.Serialize(before),
            GiaTriMoi = JsonSerializer.Serialize(new
            {
                schedule.MaPhong, schedule.PhongBaoVe, schedule.ThoiGianBatDau,
                schedule.ThoiGianKetThuc, schedule.PhienBan, request.TrangThai, errors
            }),
            LyDo = request.GhiChuDuyet ?? request.LyDo, ThoiGian = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        var notifyOnlyRequester = request.TrangThai == TrangThaiYeuCau.DaDuyet
            ? (int?)null
            : request.MaNguoiGui;
        await notifications.SendScheduleAsync(schedule.MaLich,
            request.TrangThai == TrangThaiYeuCau.DaDuyet
                ? "Lịch bảo vệ đã được đổi"
                : "Yêu cầu đổi lịch không được chấp nhận",
            notifyOnlyRequester, ct);
        return new
        {
            message = request.TrangThai == TrangThaiYeuCau.DaDuyet
                ? "Đã duyệt và cập nhật lịch."
                : "Đã từ chối yêu cầu; lịch cũ được giữ nguyên.",
            trangThai = request.TrangThai.ToString(),
            errors
        };
    }

    private static ScheduleChangeProposal DeserializeProposal(string? value)
    {
        try
        {
            return JsonSerializer.Deserialize<ScheduleChangeProposal>(value ?? "", JsonOptions)
                ?? throw new RegistrationProblem(422, "Dữ liệu đề xuất đổi lịch trống.");
        }
        catch (JsonException)
        { throw new RegistrationProblem(422, "Dữ liệu đề xuất đổi lịch không hợp lệ."); }
    }

    private static void ValidateSlot(ScheduleChangeProposal proposal)
    {
        if (string.IsNullOrWhiteSpace(proposal.PhongBaoVe) && !proposal.MaPhong.HasValue)
            throw new RegistrationProblem(422, "Cần chọn phòng trong yêu cầu đổi lịch.");
        if (proposal.ThoiGianBatDau == default || proposal.ThoiGianKetThuc <= proposal.ThoiGianBatDau)
            throw new RegistrationProblem(422, "Khung giờ phải có bắt đầu trước kết thúc.");
    }

    private static void ValidateRequestedSlot(DateTimeOffset start, DateTimeOffset end,
        string? roomName, int? roomId)
    {
        if (string.IsNullOrWhiteSpace(roomName) && !roomId.HasValue)
            throw new RegistrationProblem(422, "Cần chọn phòng bảo vệ.");
        if (start == default || end == default || end <= start)
            throw new RegistrationProblem(422, "Khung giờ phải có bắt đầu trước kết thúc.");
    }
}
