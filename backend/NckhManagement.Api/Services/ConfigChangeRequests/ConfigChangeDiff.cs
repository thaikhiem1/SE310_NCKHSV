using NckhManagement.Api.Models.DTOs.Registrations.Configuration;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.ConfigChangeRequests;

public sealed record ConfigChange(string Key, object? Old, object? New);

/// <summary>
/// So sánh hai cấu hình wizard theo cùng mức chi tiết với bộ so sánh của frontend (diffWizard)
/// để "số trường sửa" ở danh sách khớp với bảng so sánh ở màn chi tiết. Không phụ thuộc EF.
/// Thời điểm so sánh ở mức phút (đồng nhất với định dạng hiển thị).
/// </summary>
public static class ConfigChangeDiff
{
    public static List<ConfigChange> Compare(RegistrationWizardRequest before, RegistrationWizardRequest after)
    {
        var changes = new List<ConfigChange>();
        void Add(string key, object? x, object? y)
        {
            if (!Equals(x, y)) changes.Add(new ConfigChange(key, x, y));
        }
        void AddSequence<T>(string key, IReadOnlyList<T>? x, IReadOnlyList<T>? y)
        {
            var left = x ?? [];
            var right = y ?? [];
            if (!left.SequenceEqual(right)) changes.Add(new ConfigChange(key, left, right));
        }

        foreach (var code in RegistrationWizardValidator.Milestones.Keys)
        {
            var x = before.MocThoiGian?.FirstOrDefault(m => m.LoaiMoc == code);
            var y = after.MocThoiGian?.FirstOrDefault(m => m.LoaiMoc == code);
            if (x is null && y is null) continue;
            var prefix = $"mocThoiGian.{code}";
            // Một bên chưa có mốc: cả ba thuộc tính đều tính là thay đổi.
            if (x is null || y is null)
            {
                changes.Add(new ConfigChange($"{prefix}.thoiGianBatDau", x is null ? null : Minute(x.ThoiGianBatDau), y is null ? null : Minute(y.ThoiGianBatDau)));
                changes.Add(new ConfigChange($"{prefix}.hanChot", x is null ? null : Minute(x.HanChot), y is null ? null : Minute(y.HanChot)));
                changes.Add(new ConfigChange($"{prefix}.batBuoc", x?.BatBuoc, y?.BatBuoc));
                continue;
            }
            Add($"{prefix}.thoiGianBatDau", Minute(x.ThoiGianBatDau), Minute(y.ThoiGianBatDau));
            Add($"{prefix}.hanChot", Minute(x.HanChot), Minute(y.HanChot));
            Add($"{prefix}.batBuoc", x.BatBuoc, y.BatBuoc);
        }

        var rx = before.QuyTac;
        var ry = after.QuyTac;
        Add("quyTac.soTVToiThieu", rx?.SoTVToiThieu, ry?.SoTVToiThieu);
        Add("quyTac.soTVToiDa", rx?.SoTVToiDa, ry?.SoTVToiDa);
        Add("quyTac.dieuKienTinChi", rx?.DieuKienTinChi, ry?.DieuKienTinChi);
        Add("quyTac.soDeTaiToiDaGVHD", rx?.SoDeTaiToiDaGVHD, ry?.SoDeTaiToiDaGVHD);
        Add("quyTac.nguongTrungLapCanhBao", rx?.NguongTrungLapCanhBao, ry?.NguongTrungLapCanhBao);
        Add("quyTac.nguongTrungLapChan", rx?.NguongTrungLapChan, ry?.NguongTrungLapChan);
        Add("quyTac.soLanNopLaiBaoCao", rx?.SoLanNopLaiBaoCao, ry?.SoLanNopLaiBaoCao);
        Add("quyTac.soVongSuaDeCuong", rx?.SoVongSuaDeCuong, ry?.SoVongSuaDeCuong);
        Add("quyTac.soTVHoiDongToiThieu", rx?.SoTVHoiDongToiThieu, ry?.SoTVHoiDongToiThieu);
        Add("quyTac.nguongChenhLechDiem", rx?.NguongChenhLechDiem, ry?.NguongChenhLechDiem);
        Add("quyTac.soLanBaoVeLaiToiDa", rx?.SoLanBaoVeLaiToiDa, ry?.SoLanBaoVeLaiToiDa);
        Add("quyTac.soLanGiaHanHoSo", rx?.SoLanGiaHanHoSo, ry?.SoLanGiaHanHoSo);
        Add("quyTac.soDotCamDangKy", rx?.SoDotCamDangKy, ry?.SoDotCamDangKy);

        var sx = before.ChamDiem;
        var sy = after.ChamDiem;
        Add("chamDiem.trongSoGVHD", sx?.TrongSoGVHD, sy?.TrongSoGVHD);
        Add("chamDiem.trongSoGVPB", sx?.TrongSoGVPB, sy?.TrongSoGVPB);
        Add("chamDiem.trongSoHoiDong", sx?.TrongSoHoiDong, sy?.TrongSoHoiDong);
        Add("chamDiem.diemDat", sx?.DiemDat, sy?.DiemDat);
        foreach (var x in sx?.Rubric ?? [])
        {
            var y = sy?.Rubric?.FirstOrDefault(r => r.ThuTu == x.ThuTu);
            if (y is null) continue;
            Add($"chamDiem.rubric.{x.ThuTu}.trongSo", x.TrongSo, y.TrongSo);
            Add($"chamDiem.rubric.{x.ThuTu}.nguongDiemLiet", x.NguongDiemLiet, y.NguongDiemLiet);
        }
        AddSequence("chamDiem.thangXepLoai", sx?.ThangXepLoai, sy?.ThangXepLoai);

        Add("module.batBaoCaoGiuaKy", before.Module?.BatBaoCaoGiuaKy, after.Module?.BatBaoCaoGiuaKy);
        AddSequence("module.danhMucHoSoBatBuoc", before.Module?.DanhMucHoSoBatBuoc, after.Module?.DanhMucHoSoBatBuoc);

        return changes;
    }

    /// <summary>Chuyển danh sách thay đổi thành bản đồ khóa → giá trị để ghi vào nhật ký (jsonb).</summary>
    public static Dictionary<string, object?> ToMap(IEnumerable<ConfigChange> changes, bool useNew) =>
        changes.ToDictionary(c => c.Key, c => useNew ? c.New : c.Old);

    private static DateTimeOffset? Minute(DateTimeOffset? value) =>
        value is null
            ? null
            : new DateTimeOffset(value.Value.UtcDateTime.Ticks - value.Value.UtcDateTime.Ticks % TimeSpan.TicksPerMinute, TimeSpan.Zero);
}
