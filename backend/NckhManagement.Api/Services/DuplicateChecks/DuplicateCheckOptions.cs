using System.Text;

namespace NckhManagement.Api.Services.DuplicateChecks;

/// <summary>
/// Cấu hình kiểm tra trùng lặp, bind từ mục "DuplicateCheck" trong appsettings.
/// Mọi thuộc tính mảng để null nghĩa là dùng giá trị mặc định trong code (tránh lỗi trộn mảng mặc định với mảng cấu hình).
/// </summary>
public sealed class DuplicateCheckOptions
{
    public const string SectionName = "DuplicateCheck";

    /// <summary>Tăng khi đổi công thức để biết một kết quả đã lưu được tính bằng phiên bản thuật toán nào.</summary>
    public int AlgorithmVersion { get; set; } = 1;

    public double TitleWeight { get; set; } = 0.4;
    public double ContentWeight { get; set; } = 0.6;

    /// <summary>Tên giống hơn mức này (theo %) thì tỷ lệ chung không thấp hơn tỷ lệ tên.</summary>
    public double ExactTitlePercent { get; set; } = 95;

    /// <summary>Số đề tài trùng tối đa trả về và lưu (chỉ những đề tài từ ngưỡng cảnh báo trở lên).</summary>
    public int MaxMatches { get; set; } = 10;

    /// <summary>
    /// Trạng thái đề tài bị loại khỏi kho song song (đã kết thúc: hoàn tất, từ chối, hủy, không đạt).
    /// Gom một chỗ vì bộ trạng thái của nhóm chưa chốt.
    /// </summary>
    public string[]? ExcludedStatuses { get; set; }

    /// <summary>Nguồn đề xuất bị chặn ở mức Chan. Bỏ một nguồn khỏi danh sách thì nguồn đó chỉ bị cảnh báo.</summary>
    public string[]? BlockOnChanFor { get; set; }

    /// <summary>Từ dừng (viết có dấu, chữ thường), không tính vào độ giống.</summary>
    public string[]? StopWords { get; set; }

    public static readonly string[] DefaultExcludedStatuses =
    [
        "HoanTat", "BiTuChoi", "DaHuy", "Rut", "HuyDeCuong",
        "DeCuongKhongDat", "KhongDuDieuKien", "KhongDatNghiemThu",
    ];

    public static readonly string[] DefaultBlockOnChanFor = ["GV_DeXuat", "SV_DeXuat"];

    public static readonly string[] DefaultStopWords =
    [
        "nghiên", "cứu", "xây", "dựng", "ứng", "dụng", "hệ", "thống", "phát", "triển",
        "của", "và", "cho", "trên", "dựa", "về", "với", "trong", "một", "các",
        "những", "để", "là", "được", "bằng", "tại", "nhằm",
    ];

    public IReadOnlyCollection<string> EffectiveExcludedStatuses => ExcludedStatuses ?? DefaultExcludedStatuses;

    /// <summary>Nguồn không rõ (null) được xử lý như bị chặn, để không vô tình cho qua mức Chan.</summary>
    public bool IsBlockedOnChan(string? nguonDeXuat) =>
        nguonDeXuat is null || (BlockOnChanFor ?? DefaultBlockOnChanFor).Contains(nguonDeXuat);

    /// <summary>Tập từ dừng đã chuẩn hóa NFC, chữ thường để so khớp với văn bản đã chuẩn hóa.</summary>
    public IReadOnlySet<string> EffectiveStopWords() =>
        (StopWords ?? DefaultStopWords)
            .Select(word => word.Normalize(NormalizationForm.FormC).ToLowerInvariant())
            .ToHashSet();
}
