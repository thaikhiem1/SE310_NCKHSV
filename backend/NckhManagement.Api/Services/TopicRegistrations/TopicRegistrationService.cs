using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.TopicRegistrations;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;
using Npgsql;

namespace NckhManagement.Api.Services.TopicRegistrations;

public sealed class TopicRegistrationService(
    AppDbContext db,
    StudentGroupEligibilityService eligibility,
    GroupResearch.GroupResearchService groupResearch,
    TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<TopicSubmission> RegisterAsync(
        int groupId, int topicId, int actor, string? ipAddress, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var group = await eligibility.EnsureEligibleAsync(groupId, actor, ct);
        // Mọi thành viên phải còn đủ tín chỉ và không bị cấm đăng ký tại thời điểm đăng ký.
        await groupResearch.EnsureMembersEligibleAsync(groupId, ct);
        var topic = await db.DeTais.AsNoTracking()
            .Where(item => item.MaDeTai == topicId)
            .Select(item => new
            {
                item.MaDeTai,
                item.MaDot,
                item.TenDeTai,
                item.MoTa,
                item.MucTieu,
                item.NguonDeXuat,
                item.TrangThai,
                item.DaHuy,
                // GV đăng chưa có dòng GVHD: người hướng dẫn là người đăng (manguoitao) nếu còn hoạt động.
                Supervisor = db.NguoiDungs
                    .Where(user => user.MaNguoiDung == item.MaNguoiTao && !user.DaKhoa && !user.DaXoa)
                    .Select(user => new TopicSupervisorSummary(user.MaNguoiDung, user.HoTen))
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy đề tài.");

        if (topic.NguonDeXuat != NguonDeXuat.GV_DeXuat || topic.DaHuy
            || topic.TrangThai != TrangThaiDeTai.GVDang || topic.Supervisor is null)
            throw new RegistrationProblem(409, "Đề tài không còn nhận đăng ký.");
        if (topic.MaDot != group.MaDot)
            throw new RegistrationProblem(409, "Đề tài không thuộc đợt đăng ký của nhóm.");
        if (await db.NhomSinhViens.AnyAsync(item => item.MaDeTai == topicId && !item.DaXoa, ct))
            throw new RegistrationProblem(409, "Đề tài đã được một nhóm khác đăng ký.");

        // Giữ chỗ GVHD trước khi gắn nhóm: kiểm tra hạn mức dưới khóa tư vấn dùng chung.
        await groupResearch.EnsureSupervisorCapacityAsync(topic.Supervisor.Ma, topic.MaDot, ct);

        var now = clock.GetUtcNow();
        int linked;
        try
        {
            linked = await db.NhomSinhViens
                .Where(item => item.MaNhom == groupId && item.MaTruongNhom == actor
                    && !item.DaXoa && item.MaDeTai == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.MaDeTai, topicId), ct);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation
            && ex.ConstraintName == "IX_nhomsinhvien_madetai")
        {
            throw new RegistrationProblem(409, "Đề tài đã được một nhóm khác đăng ký.");
        }
        if (linked == 0)
            throw new RegistrationProblem(409, "Nhóm đã được liên kết với một đề tài.");

        var moved = await db.DeTais
            .Where(item => item.MaDeTai == topicId && item.NguonDeXuat == NguonDeXuat.GV_DeXuat
                && !item.DaHuy && item.TrangThai == TrangThaiDeTai.GVDang
                && item.MaDot == group.MaDot)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.TrangThai, TrangThaiDeTai.ChoGVHD)
                .SetProperty(item => item.NgayCapNhat, now), ct);
        if (moved == 0)
            throw new RegistrationProblem(409, "Đề tài vừa được đăng ký hoặc không còn khả dụng.");

        // Có nhóm đăng ký thì mới tạo dòng GVHD (giữ chỗ). GV đăng đề tài chưa có dòng này.
        db.VaiTroGiangViens.Add(new VaiTroGiangVien
        {
            MaDeTai = topicId,
            MaGiangVien = topic.Supervisor.Ma,
            LoaiVaiTro = LoaiVaiTroGiangVien.GVHD,
            GiaiDoanPhanCong = GiaiDoanPhanCong.HuongDan,
            MaNguoiPhanCong = actor,
            NgayPhanCong = now
        });
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = HanhDongNhatKy.Add,
            LoaiThucThe = "DETAI",
            MaThucThe = topicId,
            GiaTriMoi = JsonSerializer.Serialize(new { groupId, topicId, trangThai = TrangThaiDeTai.ChoGVHD }, Json),
            DiaChiIP = ipAddress,
            ThoiGian = now
        });
        AddNotification(topic.Supervisor.Ma, topicId, groupId, topic.TenDeTai, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new TopicSubmission(groupId, topicId, topic.NguonDeXuat.ToString(),
            topic.TenDeTai, topic.MoTa, topic.MucTieu, TrangThaiDeTai.ChoGVHD,
            topic.Supervisor, now);
    }

    internal void AddNotification(int supervisorId, int topicId, int groupId, string title, DateTimeOffset now)
    {
        db.ThongBaos.Add(new ThongBao
        {
            MaNguoiDung = supervisorId,
            LoaiThongBao = "DeTaiChoDuyet",
            KenhGui = KenhGuiThongBao.TrongHeThong,
            TieuDe = "Nhóm đăng ký đề tài",
            NoiDung = $"Nhóm {groupId} đã gửi yêu cầu đăng ký đề tài “{title}”.",
            LoaiDoiTuong = "DETAI",
            MaDoiTuong = topicId,
            // Mã sự kiện là khóa duy nhất theo người nhận: thêm thời điểm để nhóm đăng ký lại đúng đề tài sau khi
            // bị GVHD từ chối vẫn tạo được thông báo mới.
            MaSuKien = $"TOPIC_SUBMITTED:{topicId}:{groupId}:{now.ToUnixTimeMilliseconds()}",
            TrangThaiGui = TrangThaiGuiThongBao.ChoGui,
            NgayTao = now
        });
    }
}
