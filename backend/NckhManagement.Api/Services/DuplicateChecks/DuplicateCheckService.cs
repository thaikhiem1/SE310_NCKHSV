using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DuplicateChecks;

public interface IDuplicateCheckService
{
    /// <summary>Tính mức trùng của một đề tài với kho. Không ghi gì vào database.</summary>
    Task<DuplicateCheckResult> CheckAsync(DuplicateCheckInput input, CancellationToken ct);

    /// <summary>Đọc kết quả đã lưu của một phiên bản, có kiểm tra quyền xem.</summary>
    Task<StoredDuplicateResult> GetStoredAsync(int maPhienBan, int actorId, bool isReviewer, CancellationToken ct);

    /// <summary>Áp kết quả lúc gửi chính thức: ném 422 khi bị chặn hoặc thiếu giải trình.</summary>
    void Enforce(DuplicateCheckResult result, string? giaiTrinh);

    /// <summary>Giá trị gán vào các cột kết quả của dòng phienbandetai vừa tạo.</summary>
    VersionDuplicateColumns ToVersionColumns(DuplicateCheckResult result, string? giaiTrinh);
}

public sealed class DuplicateCheckService(AppDbContext db, IOptions<DuplicateCheckOptions> options) : IDuplicateCheckService
{
    private readonly DuplicateCheckOptions _options = options.Value;

    public async Task<DuplicateCheckResult> CheckAsync(DuplicateCheckInput input, CancellationToken ct)
    {
        ValidateInput(input);

        var periodExists = await db.DotDangKys.AsNoTracking().AnyAsync(p => p.MaDot == input.MaDot && !p.DaXoa, ct);
        if (!periodExists)
            throw new RegistrationProblem(422, "Đợt không tồn tại.", new() { ["maDot"] = ["Đợt không tồn tại."] });

        var thresholds = await db.CauHinhDots.AsNoTracking()
            .Where(c => c.MaDot == input.MaDot)
            .Select(c => new { c.NguongTrungLapCanhBao, c.NguongTrungLapChan })
            .FirstOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(422, "Đợt chưa có cấu hình ngưỡng trùng lặp.",
                new() { ["maDot"] = ["Đợt chưa có cấu hình ngưỡng trùng lặp."] });

        var warn = (double)thresholds.NguongTrungLapCanhBao;
        var block = (double)thresholds.NguongTrungLapChan;
        if (warn > block)
            throw new RegistrationProblem(409, "Ngưỡng cảnh báo lớn hơn ngưỡng chặn, hãy kiểm tra cấu hình đợt.");

        var kho = await LoadKhoAsync(input.MaDot, input.MaDeTai, ct);
        var ranked = DuplicateScorer.Rank(input, kho, _options);
        return DuplicateCheckPolicy.BuildResult(ranked, warn, block, input.NguonDeXuat, _options);
    }

    public async Task<StoredDuplicateResult> GetStoredAsync(
        int maPhienBan, int actorId, bool isReviewer, CancellationToken ct)
    {
        var row = await db.PhienBanDeTais.AsNoTracking()
            .Where(v => v.MaPhienBan == maPhienBan)
            .Select(v => new
            {
                v.MaPhienBan, v.MaDeTai, v.SoPhienBan, v.MaNguoiSua,
                v.TyLeTrungLapCaoNhat, v.GiaiTrinhTrungLap, v.LyDoGVChapNhan, v.ChiTietTrungLap,
                MaNguoiTao = v.DeTai.MaNguoiTao,
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy phiên bản đề tài.");

        // Khoa và Admin được đọc; người khác chỉ đọc khi là người tạo đề tài hoặc người tạo phiên bản.
        // Quyền theo vai trò nghiệp vụ (GVHD, GVPB, thành viên nhóm) sẽ bổ sung khi có TopicAccessService.
        if (!isReviewer && actorId != row.MaNguoiTao && actorId != row.MaNguoiSua)
            throw new RegistrationProblem(403, "Bạn không có quyền xem kết quả kiểm tra trùng của đề tài này.");

        return new StoredDuplicateResult(
            row.MaPhienBan, row.MaDeTai, row.SoPhienBan,
            row.TyLeTrungLapCaoNhat is { } rate ? (double)rate : null,
            row.GiaiTrinhTrungLap, row.LyDoGVChapNhan,
            DuplicateCheckPolicy.ReadEnvelope(row.ChiTietTrungLap));
    }

    public void Enforce(DuplicateCheckResult result, string? giaiTrinh) =>
        DuplicateCheckPolicy.Enforce(result, giaiTrinh);

    public VersionDuplicateColumns ToVersionColumns(DuplicateCheckResult result, string? giaiTrinh) =>
        DuplicateCheckPolicy.ToVersionColumns(result, giaiTrinh, _options.AlgorithmVersion);

    /// <summary>
    /// Kho so khớp chỉ gồm các đề tài đang chạy song song: cùng đợt, chưa hủy (cờ dahuy), chưa kết thúc
    /// (trạng thái không nằm trong danh sách loại, gồm cả HoanTat), chưa lưu trữ, và không phải chính đề tài
    /// đang xét. Mỗi đề tài lấy phiên bản mới nhất; chưa có phiên bản nào thì dùng nội dung trên detai.
    /// UC-46: bổ sung đề tài nghiệm thu đạt đã hoàn tất/lưu trữ từ đợt trước.
    /// </summary>
    private async Task<List<KhoCandidate>> LoadKhoAsync(int maDot, int? excludeTopicId, CancellationToken ct)
    {
        var excluded = _options.EffectiveExcludedStatuses.ToArray();

        // Hủy là cờ dahuy chứ không phải trạng thái nên phải lọc riêng. Mọi bộ lọc đặt trước phép chiếu
        // vì EF không dịch được Where đặt sau khi chiếu sang record. Điều kiện madot và trangthai dùng được chỉ mục ix_detai_madot_trangthai.
        var topics = db.DeTais.AsNoTracking()
            .Where(d => !d.DaHuy && d.TrangThai != "KhongDatNghiemThu" && ((d.MaDot == maDot && !d.DaLuuTru && !excluded.Contains(d.TrangThai)) ||
                (d.MaDot != maDot && d.DotDangKy.NgayBatDau < db.DotDangKys.Where(r => r.MaDot == maDot).Select(r => r.NgayBatDau).First() && d.DaLuuTru && (d.TrangThai == "HoanTat" || d.TrangThai == "LuuTru") &&
                 d.NghiemThus.Any(n => n.KetQua == NckhManagement.Api.Models.Enums.KetQuaNghiemThu.Dat && n.NgayChot != null))));
        if (excludeTopicId is { } id) topics = topics.Where(d => d.MaDeTai != id);

        var query =
            from d in topics
            from p in db.PhienBanDeTais
                .Where(x => x.MaDeTai == d.MaDeTai
                    && x.SoPhienBan == db.PhienBanDeTais.Where(y => y.MaDeTai == d.MaDeTai).Max(y => y.SoPhienBan))
                .DefaultIfEmpty()
            select new KhoCandidate(
                d.MaDeTai, d.MaDot,
                p == null ? d.TenDeTai : p.TenDeTai,
                p == null ? d.MoTa : p.MoTa,
                p == null ? d.MucTieu : p.MucTieu);

        return await query.ToListAsync(ct);
    }

    private static void ValidateInput(DuplicateCheckInput input)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(input.TenDeTai)) errors["tenDeTai"] = ["Tên đề tài là bắt buộc."];
        else if (input.TenDeTai.Trim().Length > 300) errors["tenDeTai"] = ["Tên đề tài tối đa 300 ký tự."];

        if (input.NguonDeXuat is not null
            && input.NguonDeXuat is not (nameof(NguonDeXuat.GV_DeXuat) or nameof(NguonDeXuat.SV_DeXuat)))
            errors["nguonDeXuat"] = ["nguonDeXuat phải là GV_DeXuat hoặc SV_DeXuat."];

        if (errors.Count > 0) throw new RegistrationProblem(422, "Dữ liệu kiểm tra trùng không hợp lệ.", errors);
    }
}
