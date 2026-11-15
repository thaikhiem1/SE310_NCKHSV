using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Models.DTOs.TopicRegistrations;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.DuplicateChecks;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.Topics;

namespace NckhManagement.Api.Services.TopicRegistrations;

public sealed class StudentTopicProposalService(
    AppDbContext db,
    StudentGroupEligibilityService eligibility,
    TopicRegistrationService registrations,
    GroupResearch.GroupResearchService groupResearch,
    IDuplicateCheckService duplicates,
    TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<TopicSubmission> CreateAsync(
        int groupId, CreateStudentTopicProposalRequest request, int actor, string? ipAddress, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var group = await eligibility.EnsureEligibleAsync(groupId, actor, ct);
        await groupResearch.EnsureMembersEligibleAsync(groupId, ct);
        ValidateContent(request.TenDeTai, request.MoTa, request.MucTieu);
        if (!await IsActiveLecturerAsync(request.MaGiangVienBaoTro, ct))
            throw new RegistrationProblem(422, "Giảng viên bảo trợ không tồn tại hoặc không còn hoạt động.",
                new() { ["maGiangVienBaoTro"] = ["Hãy chọn một giảng viên đang hoạt động."] });

        // Giữ chỗ GVHD: kiểm tra hạn mức dưới khóa tư vấn dùng chung trước khi tạo đề xuất.
        await groupResearch.EnsureSupervisorCapacityAsync(request.MaGiangVienBaoTro, group.MaDot, ct);

        var now = clock.GetUtcNow();
        var title = request.TenDeTai!.Trim();
        var description = request.MoTa!.Trim();
        var objective = request.MucTieu!.Trim();

        // Kiểm tra trùng lặp trước khi ghi: bị chặn hoặc thiếu giải trình thì 422, giao dịch chưa ghi gì nên tự hoàn tác.
        var duplicate = await duplicates.CheckAsync(new DuplicateCheckInput(
            group.MaDot, title, description, objective, null, nameof(NguonDeXuat.SV_DeXuat)), ct);
        duplicates.Enforce(duplicate, request.GiaiTrinh);
        var columns = duplicates.ToVersionColumns(duplicate, request.GiaiTrinh);

        var topic = new DeTai
        {
            MaDot = group.MaDot,
            TenDeTai = title,
            MoTa = description,
            MucTieu = objective,
            NguonDeXuat = NguonDeXuat.SV_DeXuat,
            MaNguoiTao = actor,
            TrangThai = TrangThaiDeTai.ChoGVHD,
            NgayTao = now,
            NgayCapNhat = now
        };
        db.DeTais.Add(topic);
        await db.SaveChangesAsync(ct);

        var linked = await db.NhomSinhViens
            .Where(item => item.MaNhom == groupId && item.MaTruongNhom == actor
                && !item.DaXoa && item.MaDeTai == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.MaDeTai, topic.MaDeTai), ct);
        if (linked == 0)
            throw new RegistrationProblem(409, "Nhóm đã được liên kết với một đề tài.");

        db.VaiTroGiangViens.Add(new VaiTroGiangVien
        {
            MaDeTai = topic.MaDeTai,
            MaGiangVien = request.MaGiangVienBaoTro,
            LoaiVaiTro = LoaiVaiTroGiangVien.GVHD,
            GiaiDoanPhanCong = GiaiDoanPhanCong.HuongDan,
            MaNguoiPhanCong = actor,
            NgayPhanCong = now
        });
        db.PhienBanDeTais.Add(new PhienBanDeTai
        {
            MaDeTai = topic.MaDeTai,
            SoPhienBan = 1,
            TenDeTai = title,
            MoTa = description,
            MucTieu = objective,
            MaNguoiSua = actor,
            NgaySua = now,
            TyLeTrungLapCaoNhat = columns.TyLeTrungLapCaoNhat,
            GiaiTrinhTrungLap = columns.GiaiTrinhTrungLap,
            ChiTietTrungLap = columns.ChiTietTrungLap
        });
        AddAudit(actor, topic.MaDeTai, HanhDongNhatKy.Add, null,
            new { groupId, topic.MaDeTai, topic.NguonDeXuat, topic.TrangThai }, ipAddress, now);
        registrations.AddNotification(request.MaGiangVienBaoTro, topic.MaDeTai, groupId, title, now);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetSubmissionAsync(groupId, topic.MaDeTai, ct);
    }

    public async Task<TopicSubmission> UpdateAsync(
        int groupId, int topicId, UpdateStudentTopicProposalRequest request,
        int actor, string? ipAddress, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var ownsGroup = await db.NhomSinhViens.AsNoTracking()
            .AnyAsync(group => group.MaNhom == groupId && group.MaDeTai == topicId
                && group.MaTruongNhom == actor && !group.DaXoa, ct);
        if (!ownsGroup)
        {
            var groupExists = await db.NhomSinhViens.AnyAsync(group => group.MaNhom == groupId && !group.DaXoa, ct);
            if (!groupExists) throw new RegistrationProblem(404, "Không tìm thấy nhóm sinh viên.");
            var isLeader = await db.NhomSinhViens.AnyAsync(group => group.MaNhom == groupId
                && group.MaTruongNhom == actor && !group.DaXoa, ct);
            if (!isLeader) throw new RegistrationProblem(403, "Chỉ Chủ nhiệm nhóm mới được sửa đề xuất.");
            throw new RegistrationProblem(404, "Đề xuất không thuộc nhóm này.");
        }
        ValidateContent(request.TenDeTai, request.MoTa, request.MucTieu);
        var reason = request.LyDoSua?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new RegistrationProblem(422, "Lý do sửa là bắt buộc.",
                new() { ["lyDoSua"] = ["Hãy nhập lý do cho phiên bản mới."] });

        var topic = await db.DeTais.AsNoTracking()
            .FirstOrDefaultAsync(item => item.MaDeTai == topicId, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy đề xuất.");
        if (topic.NguonDeXuat != NguonDeXuat.SV_DeXuat)
            throw new RegistrationProblem(409, "Chỉ có thể sửa đề xuất do sinh viên tạo.");
        if (topic.TrangThai != TrangThaiDeTai.ChoGVHD)
            throw new RegistrationProblem(409, "Chỉ có thể sửa đề xuất khi đang chờ giảng viên duyệt.");

        var title = request.TenDeTai!.Trim();
        var description = request.MoTa!.Trim();
        var objective = request.MucTieu!.Trim();
        var now = clock.GetUtcNow();

        // Mỗi lần sửa là một phiên bản mới nên luôn kiểm tra trùng (loại chính đề xuất này khỏi kho).
        var duplicate = await duplicates.CheckAsync(new DuplicateCheckInput(
            topic.MaDot, title, description, objective, topicId, nameof(NguonDeXuat.SV_DeXuat)), ct);
        duplicates.Enforce(duplicate, request.GiaiTrinh);
        var columns = duplicates.ToVersionColumns(duplicate, request.GiaiTrinh);

        var nextVersion = (await db.PhienBanDeTais.Where(version => version.MaDeTai == topicId)
            .Select(version => (int?)version.SoPhienBan).MaxAsync(ct) ?? 0) + 1;
        var updated = await db.DeTais
            .Where(item => item.MaDeTai == topicId && item.NguonDeXuat == NguonDeXuat.SV_DeXuat
                && item.TrangThai == TrangThaiDeTai.ChoGVHD
                && db.NhomSinhViens.Any(group => group.MaNhom == groupId && group.MaDeTai == topicId
                    && group.MaTruongNhom == actor && !group.DaXoa))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.TenDeTai, title)
                .SetProperty(item => item.MoTa, description)
                .SetProperty(item => item.MucTieu, objective)
                .SetProperty(item => item.NgayCapNhat, now), ct);
        if (updated == 0)
            throw new RegistrationProblem(409, "Đề xuất đã thay đổi trạng thái. Vui lòng tải lại.");

        db.PhienBanDeTais.Add(new PhienBanDeTai
        {
            MaDeTai = topicId,
            SoPhienBan = nextVersion,
            TenDeTai = title,
            MoTa = description,
            MucTieu = objective,
            MaNguoiSua = actor,
            LyDoSua = reason,
            NgaySua = now,
            TyLeTrungLapCaoNhat = columns.TyLeTrungLapCaoNhat,
            GiaiTrinhTrungLap = columns.GiaiTrinhTrungLap,
            ChiTietTrungLap = columns.ChiTietTrungLap
        });
        AddAudit(actor, topicId, HanhDongNhatKy.Update,
            new { topic.TenDeTai, topic.MoTa, topic.MucTieu, topic.TrangThai },
            new { tenDeTai = title, moTa = description, mucTieu = objective, topic.TrangThai, soPhienBan = nextVersion },
            ipAddress, now);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetSubmissionAsync(groupId, topicId, ct);
    }

    public async Task<TopicSubmission> GetCurrentAsync(int groupId, int actor, CancellationToken ct)
    {
        var topicId = await db.NhomSinhViens.AsNoTracking()
            .Where(group => group.MaNhom == groupId && !group.DaXoa)
            .Select(group => group.MaDeTai)
            .FirstOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(404, "Nhóm chưa có đề tài.");
        await EnsureCanViewAsync(groupId, topicId, actor, ct);
        return await GetSubmissionAsync(groupId, topicId, ct);
    }

    public async Task<IReadOnlyList<TopicVersion>> GetVersionsAsync(
        int groupId, int topicId, int actor, CancellationToken ct)
    {
        await EnsureCanViewAsync(groupId, topicId, actor, ct);
        return await db.PhienBanDeTais.AsNoTracking()
            .Where(version => version.MaDeTai == topicId)
            .OrderBy(version => version.SoPhienBan)
            .Select(version => new TopicVersion(
                version.SoPhienBan, version.TenDeTai, version.MoTa, version.MucTieu,
                version.LyDoSua,
                new TopicVersionEditor(version.MaNguoiSua, version.NguoiSua.HoTen),
                version.NgaySua))
            .ToListAsync(ct);
    }

    public async Task<TopicVersionComparison> CompareVersionsAsync(
        int groupId, int topicId, int from, int to, int actor, CancellationToken ct)
    {
        if (from < 1 || to < 1 || from == to)
            throw new RegistrationProblem(422, "Chọn hai số phiên bản hợp lệ và khác nhau.");
        await EnsureCanViewAsync(groupId, topicId, actor, ct);
        var versions = await db.PhienBanDeTais.AsNoTracking()
            .Where(version => version.MaDeTai == topicId && (version.SoPhienBan == from || version.SoPhienBan == to))
            .Select(version => new TopicVersion(
                version.SoPhienBan, version.TenDeTai, version.MoTa, version.MucTieu,
                version.LyDoSua,
                new TopicVersionEditor(version.MaNguoiSua, version.NguoiSua.HoTen),
                version.NgaySua))
            .ToListAsync(ct);
        var fromVersion = versions.SingleOrDefault(version => version.SoPhienBan == from);
        var toVersion = versions.SingleOrDefault(version => version.SoPhienBan == to);
        if (fromVersion is null || toVersion is null)
            throw new RegistrationProblem(404, "Không tìm thấy một trong hai phiên bản.");

        var changed = new List<string>();
        if (fromVersion.TenDeTai != toVersion.TenDeTai) changed.Add("tenDeTai");
        if (fromVersion.MoTa != toVersion.MoTa) changed.Add("moTa");
        if (fromVersion.MucTieu != toVersion.MucTieu) changed.Add("mucTieu");
        return new TopicVersionComparison(fromVersion, toVersion, changed);
    }

    private async Task EnsureCanViewAsync(int groupId, int topicId, int actor, CancellationToken ct)
    {
        var group = await db.NhomSinhViens.AsNoTracking()
            .FirstOrDefaultAsync(item => item.MaNhom == groupId && item.MaDeTai == topicId && !item.DaXoa, ct);
        if (group is null) throw new RegistrationProblem(404, "Không tìm thấy đề xuất.");

        var user = await db.NguoiDungs.AsNoTracking()
            .Where(item => item.MaNguoiDung == actor && !item.DaKhoa && !item.DaXoa)
            .Select(item => new { item.VaiTroHeThong })
            .FirstOrDefaultAsync(ct);
        if (user is null) throw new RegistrationProblem(404, "Không tìm thấy đề xuất.");
        var canView = user.VaiTroHeThong switch
        {
            VaiTroHeThong.Admin or VaiTroHeThong.Khoa => true,
            VaiTroHeThong.GiangVien => await db.VaiTroGiangViens.AnyAsync(role => role.MaDeTai == topicId
                && role.MaGiangVien == actor && role.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD
                && role.NgayKetThuc == null, ct),
            VaiTroHeThong.SinhVien => group.MaTruongNhom == actor
                || await db.ThanhVienNhoms.AnyAsync(member => member.MaNhom == groupId
                    && member.MaSinhVien == actor && member.TrangThai == TrangThaiThanhVienNhom.DaVao, ct),
            _ => false
        };
        if (!canView) throw new RegistrationProblem(404, "Không tìm thấy đề xuất.");
    }

    private async Task<TopicSubmission> GetSubmissionAsync(int groupId, int topicId, CancellationToken ct) =>
        await db.NhomSinhViens.AsNoTracking()
            .Where(group => group.MaNhom == groupId && group.MaDeTai == topicId && !group.DaXoa)
            .Select(group => new TopicSubmission(
                group.MaNhom,
                topicId,
                group.DeTai!.NguonDeXuat.ToString(),
                group.DeTai.TenDeTai,
                group.DeTai.MoTa,
                group.DeTai.MucTieu,
                group.DeTai.TrangThai,
                db.VaiTroGiangViens
                    .Where(role => role.MaDeTai == topicId && role.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD
                        && role.NgayKetThuc == null)
                    .Select(role => new TopicSupervisorSummary(role.MaGiangVien, role.GiangVien.HoTen))
                    .FirstOrDefault(),
                group.DeTai.NgayCapNhat))
            .FirstOrDefaultAsync(ct)
        ?? throw new RegistrationProblem(404, "Không tìm thấy đề xuất.");

    private Task<bool> IsActiveLecturerAsync(int lecturerId, CancellationToken ct) =>
        db.NguoiDungs.AnyAsync(user => user.MaNguoiDung == lecturerId
            && user.VaiTroHeThong == VaiTroHeThong.GiangVien && !user.DaKhoa && !user.DaXoa, ct);

    private static void ValidateContent(string? title, string? description, string? objective)
    {
        var errors = TopicValidator.Validate(title, description, objective);
        if (errors.Count > 0) throw new RegistrationProblem(422, "Dữ liệu đề tài không hợp lệ.", errors);
    }

    private void AddAudit(int actor, int topicId, string action, object? before,
        object after, string? ipAddress, DateTimeOffset now) =>
        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = actor,
            MaDeTai = topicId,
            HanhDong = action,
            LoaiThucThe = "DETAI",
            MaThucThe = topicId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before, Json),
            GiaTriMoi = JsonSerializer.Serialize(after, Json),
            DiaChiIP = ipAddress,
            ThoiGian = now
        });
}
