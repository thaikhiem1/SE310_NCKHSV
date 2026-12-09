using NckhManagement.Api.Models.DTOs.Registrations.Configuration;

namespace NckhManagement.Api.Services.Registrations;

/// <summary>Registration configuration validation independent of EF; testable without database.</summary>
public static class RegistrationWizardValidator
{
    // Stable internal codes; admins edit the dates, not the codes themselves.
    public static readonly IReadOnlyDictionary<string, string> Milestones = new Dictionary<string, string>
    {
        ["DangKyDeTai"] = "Đăng ký đề tài",
        ["NopDeCuong"] = "Nộp đề cương",
        ["PhanBienDeCuong"] = "Phản biện đề cương",
        ["XacNhanThucHien"] = "Xác nhận thực hiện",
        ["BaoCaoGiuaKy"] = "Báo cáo giữa kỳ",
        ["BaoCaoCuoiKy"] = "Báo cáo cuối kỳ",
        ["ChamGVHD"] = "Chấm GVHD",
        ["ChamGVPB"] = "Chấm GVPB",
        ["BaoVe"] = "Bảo vệ",
        ["SuaSauBaoVe"] = "Sửa sau bảo vệ",
        ["PhucKhao"] = "Phúc khảo",
        ["HoSoLuuTru"] = "Hồ sơ lưu trữ",
        ["NghiemThu"] = "Nghiệm thu"
    };

    public static readonly IReadOnlyDictionary<int, string> RubricNames = new Dictionary<int, string>
    {
        [1] = "Báo cáo",
        [2] = "Source code",
        [3] = "Thuyết trình"
    };

    public static RegistrationValidationResult Validate(
        RegistrationWizardRequest? draft, DateTimeOffset starts, DateTimeOffset ends)
    {
        var errors = new Dictionary<string, List<string>>();
        void Add(string field, string msg)
        {
            if (!errors.TryGetValue(field, out var items)) errors[field] = items = new();
            items.Add(msg);
        }
        static bool TwoDecimals(decimal? value) => value is null || decimal.Round(value.Value, 2) == value.Value;
        if (draft is null)
        {
            Add("wizard", "Chưa lưu cấu hình Wizard.");
            return Result();
        }

        if (draft.Module?.BatBaoCaoGiuaKy is null)
            Add("module.batBaoCaoGiuaKy", "Cần chọn bật hoặc tắt báo cáo giữa kỳ.");
        var requiredCodes = Milestones.Keys.Where(code => code != "BaoCaoGiuaKy" || draft.Module?.BatBaoCaoGiuaKy == true);
        var milestones = (draft.MocThoiGian ?? new List<RegistrationMilestone>())
            .Where(m => m is not null).ToList();
        if (draft.MocThoiGian is not null && milestones.Count != draft.MocThoiGian.Count)
            Add("mocThoiGian", "Mốc thời gian không được là null.");
        foreach (var code in requiredCodes.Where(code => milestones.All(m => m.LoaiMoc != code)))
            Add("mocThoiGian", $"Thiếu mốc {Milestones[code]}.");
        foreach (var group in milestones.GroupBy(m => m.LoaiMoc))
            if (group.Count() > 1) Add("mocThoiGian", $"Mã mốc {group.Key} bị lặp.");
        foreach (var m in milestones)
        {
            if (string.IsNullOrWhiteSpace(m.LoaiMoc) || !Milestones.ContainsKey(m.LoaiMoc))
            {
                Add("mocThoiGian", $"Mã mốc không hợp lệ: {m.LoaiMoc}.");
                continue;
            }
            if (m.LoaiMoc == "BaoCaoGiuaKy" && draft.Module?.BatBaoCaoGiuaKy == false)
                Add("mocThoiGian", "Đang tắt module giữa kỳ nên không được cấu hình mốc giữa kỳ.");
            if (m.LoaiMoc == "BaoCaoGiuaKy" && draft.Module?.BatBaoCaoGiuaKy == true && !m.BatBuoc)
                Add("mocThoiGian.BaoCaoGiuaKy.batBuoc", "Báo cáo giữa kỳ phải bắt buộc khi module được bật.");
            // Unchecked milestones can be left unscheduled. Only the registration period
            // always requires a deadline. Optional deadlines, when present, must still be valid.
            if (m.HanChot is null && m.BatBuoc)
                Add($"mocThoiGian.{m.LoaiMoc}.hanChot", "Mốc bắt buộc phải có hạn chót.");
            else if (m.HanChot is { } deadline && (deadline < starts || deadline > ends))
                Add($"mocThoiGian.{m.LoaiMoc}.hanChot", "Hạn chót phải nằm trong vòng đời đợt.");
            if (m.ThoiGianBatDau is { } open && (open < starts || m.HanChot is null || open >= m.HanChot.Value))
                Add($"mocThoiGian.{m.LoaiMoc}.thoiGianBatDau", "Ngày mở cần có hạn chót và phải nằm trong đợt, trước hạn chót.");
            if (m.LoaiMoc == "DangKyDeTai" && m.ThoiGianBatDau is null)
                Add("mocThoiGian.DangKyDeTai.thoiGianBatDau", "Mốc đăng ký phải có thời điểm mở.");
            if (!m.BatBuoc && m.LoaiMoc == "DangKyDeTai")
                Add("mocThoiGian.DangKyDeTai.batBuoc", "Mốc đăng ký là bắt buộc.");
        }
        DateTimeOffset? Deadline(string code) => milestones.FirstOrDefault(m => m.LoaiMoc == code)?.HanChot;
        foreach (var (before, after) in new[] { ("PhucKhao", "HoSoLuuTru"), ("HoSoLuuTru", "NghiemThu") })
            if (Deadline(before) is { } a && Deadline(after) is { } b && a >= b)
                Add("mocThoiGian", $"{Milestones[after]} phải sau {Milestones[before]}.");

        var r = draft.QuyTac;
        if (r is null) Add("quyTac", "Thiếu bước Quy tắc.");
        else
        {
            if (r.SoTVToiThieu is null or < 1 || r.SoTVToiDa is null || r.SoTVToiDa < r.SoTVToiThieu)
                Add("quyTac.soTVToiThieu", "Phải có 1 ≤ số thành viên tối thiểu ≤ tối đa.");
            if (r.DieuKienTinChi is null or < 0) Add("quyTac.dieuKienTinChi", "Tín chỉ không được âm.");
            if (r.SoDeTaiToiDaGVHD is null or < 1) Add("quyTac.soDeTaiToiDaGVHD", "Giới hạn GVHD phải ≥ 1.");
            if (r.NguongTrungLapCanhBao is null or < 0 || r.NguongTrungLapChan is null or > 100 || r.NguongTrungLapCanhBao >= r.NguongTrungLapChan)
                Add("quyTac.nguongTrungLapCanhBao", "Phải có 0 ≤ cảnh báo < chặn ≤ 100.");
            if (r.SoLanNopLaiBaoCao is null or < 0 || r.SoVongSuaDeCuong is null or < 0 ||
                r.SoLanBaoVeLaiToiDa is null or < 0 || r.SoLanGiaHanHoSo is null or < 0)
                Add("quyTac", "Giới hạn số lần/số vòng không được âm hoặc bỏ trống.");
            if (r.SoTVHoiDongToiThieu is null or < 1) Add("quyTac.soTVHoiDongToiThieu", "Hội đồng phải có tối thiểu một thành viên.");
            if (r.NguongChenhLechDiem is null or < 0 or > 10)
                Add("quyTac.nguongChenhLechDiem", "Ngưỡng chênh lệch phải nằm trong 0–10.");
            if (r.SoDotCamDangKy is null or < 1) Add("quyTac.soDotCamDangKy", "Phải cấm ít nhất một đợt.");
            if (!TwoDecimals(r.NguongTrungLapCanhBao) || !TwoDecimals(r.NguongTrungLapChan) || !TwoDecimals(r.NguongChenhLechDiem))
                Add("quyTac", "Các ngưỡng chỉ được có tối đa 2 chữ số thập phân.");
        }

        var s = draft.ChamDiem;
        if (s is null) Add("chamDiem", "Thiếu bước Rubric và trọng số.");
        else
        {
            if (s.TrongSoGVHD is null or < 0 or > 100 || s.TrongSoGVPB is null or < 0 or > 100 ||
                s.TrongSoHoiDong is null or < 0 or > 100 ||
                s.TrongSoGVHD + s.TrongSoGVPB + s.TrongSoHoiDong != 100m)
                Add("chamDiem", "Tổng trọng số GVHD/GVPB/Hội đồng phải bằng 100%.");
            if (s.DiemDat is null or < 0 or > 10) Add("chamDiem.diemDat", "Điểm đạt phải nằm trong 0–10.");
            if (!TwoDecimals(s.TrongSoGVHD) || !TwoDecimals(s.TrongSoGVPB) ||
                !TwoDecimals(s.TrongSoHoiDong) || !TwoDecimals(s.DiemDat))
                Add("chamDiem", "Trọng số và điểm đạt chỉ được có tối đa 2 chữ số thập phân.");
            if (s.Rubric is null || s.Rubric.Count != 3 || s.Rubric.Any(x => x is null) ||
                s.Rubric.Select(x => x.ThuTu).Distinct().Order().SequenceEqual(new[] { 1, 2, 3 }) == false)
                Add("chamDiem.rubric", "Rubric phải có đúng ba tiêu chí cố định (1, 2, 3).");
            else
            {
                if (s.Rubric.Any(x => x.TrongSo is null or < 0 or > 100) || s.Rubric.Sum(x => x.TrongSo) != 100m)
                    Add("chamDiem.rubric", "Tổng trọng số ba tiêu chí phải bằng 100%.");
                if (s.Rubric.Any(x => x.NguongDiemLiet is < 0 or > 10))
                    Add("chamDiem.rubric", "Điểm liệt phải nằm trong 0–10.");
                if (s.Rubric.Any(x => !TwoDecimals(x.TrongSo) || !TwoDecimals(x.NguongDiemLiet)))
                    Add("chamDiem.rubric", "Trọng số và điểm liệt chỉ được có tối đa 2 chữ số thập phân.");
            }
            var grades = s.ThangXepLoai;
            if (grades is null || grades.Count == 0 || grades.Any(g => g is null))
                Add("chamDiem.thangXepLoai", "Phải cấu hình thang xếp loại.");
            else
            {
                var sorted = grades.OrderBy(x => x.Tu).ToArray();
                if (grades.Any(g => string.IsNullOrWhiteSpace(g.Ten) || g.Tu < 0 || g.Den > 10 || g.Tu >= g.Den) ||
                    sorted[0].Tu != 0 || sorted[^1].Den != 10 ||
                    sorted.Zip(sorted.Skip(1)).Any(pair => pair.First.Den != pair.Second.Tu) ||
                    grades.Select(g => g.Ten.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != grades.Count)
                    Add("chamDiem.thangXepLoai", "Các khoảng xếp loại phải phủ liên tục thang 0–10, không trùng tên/chồng lấn.");
            }
        }
        var docs = draft.Module?.DanhMucHoSoBatBuoc;
        if (docs is null || docs.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 30 ||
                x.Any(ch => !char.IsLetterOrDigit(ch) && ch != '_')) ||
            docs.Distinct(StringComparer.OrdinalIgnoreCase).Count() != docs.Count)
            Add("module.danhMucHoSoBatBuoc", "Danh mục có thể rỗng, nhưng nếu khai báo mã thì phải hợp lệ và không trùng.");

        return Result();
        RegistrationValidationResult Result() => new(errors.Count == 0, errors.ToDictionary(x => x.Key, x => x.Value.ToArray()));
    }
}
