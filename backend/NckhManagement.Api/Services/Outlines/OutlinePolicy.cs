using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Outlines;

/// <summary>Ai đã trả đề cương về cho nhóm sửa. Quyết định nộp lại đi đâu và có tính vòng phản biện hay không.</summary>
public enum OutlineReturnSource
{
    GVHD,
    GVPB,
    Khoa
}

/// <summary>Kết quả của một chuyển trạng thái đề cương.</summary>
/// <param name="NextStatus">Trạng thái đề tài sau bước này.</param>
/// <param name="CountsRound">Bước này có tính vào số vòng phản biện hay không.</param>
/// <param name="ForcedFail">Kết quả bị đổi thành Không đạt vì vượt số vòng.</param>
/// <param name="ReturnSource">Nguồn trả về nếu đề tài sang <c>DeCuongCanSua</c>.</param>
public sealed record OutlineTransition(
    string NextStatus, bool CountsRound = false, bool ForcedFail = false, OutlineReturnSource? ReturnSource = null);

/// <summary>
/// Luật chuyển trạng thái của giai đoạn đề cương. Thuần logic, không dùng cơ sở dữ liệu, để kiểm thử độc lập.
/// <code>
/// ChoNopDeCuong -> ChoGVHDKiemTra -> (đạt) ChoPhanCongGVPB -> ChoPhanBien -> ChoKhoaXacNhanDeCuong -> ChoXacNhanThucHien -> DangThucHien
///                                  -> (chưa đạt, không tính vòng) DeCuongCanSua
/// ChoPhanBien -> (GVPB yêu cầu sửa, tính vòng) DeCuongCanSua -> (nộp lại) ChoPhanBien
/// ChoKhoaXacNhanDeCuong -> (Không đạt) DeCuongKhongDat (kết thúc)
/// </code>
/// </summary>
public static class OutlinePolicy
{
    // Kết quả GVPB gửi lên (khớp KetQuaPhanBienTaiLieu).
    public const string ResultPass = "Dat";
    public const string ResultRevise = "YeuCauSua";
    public const string ResultFail = "KhongDat";
    public const string ResultResubmitOnce = "NopLaiMotLan";

    public static bool IsValidFacultyResult(string? result) =>
        result is ResultPass or ResultRevise or ResultFail or ResultResubmitOnce;


    /// <summary>Đề tài đang ở trạng thái cho phép nhóm nộp (hoặc nộp lại) đề cương.</summary>
    public static bool CanSubmit(string? status) =>
        status is TrangThaiDeTai.ChoNopDeCuong or TrangThaiDeTai.DeCuongCanSua;

    /// <summary>Nộp đề cương lần đầu hoặc nộp lại sau khi bị trả về: đi tiếp đến GVHD hoặc về thẳng GVPB.</summary>
    public static OutlineTransition Submit(string? status, OutlineReturnSource? returnedBy)
    {
        if (status == TrangThaiDeTai.ChoNopDeCuong)
            return new OutlineTransition(TrangThaiDeTai.ChoGVHDKiemTra);
        if (status == TrangThaiDeTai.DeCuongCanSua)
            return new OutlineTransition(returnedBy == OutlineReturnSource.GVPB
                ? TrangThaiDeTai.ChoPhanBien
                : TrangThaiDeTai.ChoGVHDKiemTra);
        throw new InvalidOperationException($"Không thể nộp đề cương ở trạng thái {status}.");
    }

    /// <summary>GVHD kiểm tra: đạt thì chuyển Khoa phân công GVPB; chưa đạt thì trả về, không tính vào vòng phản biện.</summary>
    public static OutlineTransition SupervisorReview(string? status, bool pass, bool hasActiveReviewer = false)
    {
        if (status != TrangThaiDeTai.ChoGVHDKiemTra)
            throw new InvalidOperationException($"GVHD chỉ kiểm tra khi đề tài ở trạng thái chờ GVHD kiểm tra (hiện tại: {status}).");
        return pass
            ? new OutlineTransition(hasActiveReviewer ? TrangThaiDeTai.ChoPhanBien : TrangThaiDeTai.ChoPhanCongGVPB)
            : new OutlineTransition(TrangThaiDeTai.DeCuongCanSua, ReturnSource: OutlineReturnSource.GVHD);
    }

    /// <summary>Khoa phân công hoặc đổi GVPB khi đề tài chờ phân công hoặc đang chờ phản biện.</summary>
    public static bool CanAssignReviewer(string? status) =>
        status is TrangThaiDeTai.ChoPhanCongGVPB or TrangThaiDeTai.ChoPhanBien;

    /// <summary>GVPB không được đồng thời là GVHD của cùng đề tài.</summary>
    public static bool ReviewerIsValid(int supervisorId, int reviewerId) => reviewerId > 0 && reviewerId != supervisorId;

    /// <summary>Phân công lần đầu chuyển đề tài sang chờ phản biện; đổi GVPB giữ nguyên trạng thái.</summary>
    public static OutlineTransition AssignReviewer(string? status)
    {
        if (!CanAssignReviewer(status))
            throw new InvalidOperationException($"Không thể phân công GVPB ở trạng thái {status}.");
        return new OutlineTransition(TrangThaiDeTai.ChoPhanBien);
    }

    /// <summary>
    /// GVPB phản biện. Đạt hoặc Không đạt chuyển Khoa xác nhận. Yêu cầu chỉnh sửa tính vào số vòng: nếu vượt
    /// <paramref name="maxRevisionRounds"/> thì đổi thành Không đạt (chuyển Khoa), ngược lại trả về nhóm sửa.
    /// </summary>
    /// <param name="roundsUsed">Số lần GVPB đã yêu cầu sửa trước bước này.</param>
    public static OutlineTransition ReviewerReview(string? status, string result, int roundsUsed, int maxRevisionRounds)
    {
        if (status != TrangThaiDeTai.ChoPhanBien)
            throw new InvalidOperationException($"GVPB chỉ phản biện khi đề tài ở trạng thái chờ phản biện (hiện tại: {status}).");
        switch (result)
        {
            case ResultPass:
            case ResultFail:
                return new OutlineTransition(TrangThaiDeTai.ChoKhoaXacNhanDeCuong);
            case ResultRevise:
                if (roundsUsed + 1 > Math.Max(0, maxRevisionRounds))
                    return new OutlineTransition(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, CountsRound: true, ForcedFail: true);
                return new OutlineTransition(TrangThaiDeTai.DeCuongCanSua, CountsRound: true,
                    ReturnSource: OutlineReturnSource.GVPB);
            default:
                throw new ArgumentOutOfRangeException(nameof(result), result, "Kết quả phản biện không hợp lệ.");
        }
    }

    public static bool IsValidReviewerResult(string? result) => result is ResultPass or ResultRevise or ResultFail;

    /// <summary>Số lần GVPB đã yêu cầu sửa, tính từ lịch sử phản biện (chỉ bước GVPB, chỉ kết quả yêu cầu sửa).</summary>
    public static int CountRevisionRounds(IEnumerable<(string Step, string Result)> reviews) =>
        reviews.Count(r => r.Step == "GVPBPhanBien" && r.Result == ResultRevise);

    /// <summary>Khoa xác nhận Đạt, yêu cầu sửa, Không đạt hoặc cho nộp mới một lần sau Không đạt.</summary>
    public static OutlineTransition FacultyConfirm(string? status, string result)
    {
        if (status != TrangThaiDeTai.ChoKhoaXacNhanDeCuong)
            throw new InvalidOperationException($"Khoa chỉ xác nhận khi đề tài ở trạng thái chờ Khoa xác nhận đề cương (hiện tại: {status}).");
        return result switch
        {
            ResultPass => new OutlineTransition(TrangThaiDeTai.ChoXacNhanThucHien),
            ResultRevise or ResultResubmitOnce => new OutlineTransition(TrangThaiDeTai.DeCuongCanSua,
                ReturnSource: OutlineReturnSource.Khoa),
            ResultFail => new OutlineTransition(TrangThaiDeTai.DeCuongKhongDat),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Kết quả xác nhận đề cương không hợp lệ.")
        };
    }

    // Tương thích mã gọi cũ (Đạt/Không đạt) trong các use case đã tích hợp.
    public static OutlineTransition FacultyConfirm(string? status, bool pass) =>
        FacultyConfirm(status, pass ? ResultPass : ResultFail);

    /// <summary>Chỉ xác nhận thực hiện khi đề cương đã đạt và đề tài đang chờ xác nhận.</summary>
    public static bool CanConfirmExecution(string? status) => status == TrangThaiDeTai.ChoXacNhanThucHien;

    /// <summary>Đủ cả chủ nhiệm và GVHD xác nhận thì đề tài sang Đang thực hiện (mở Kanban), thiếu một bên thì vẫn chờ.</summary>
    public static string StatusAfterExecutionConfirm(bool leaderConfirmed, bool supervisorConfirmed) =>
        leaderConfirmed && supervisorConfirmed ? TrangThaiDeTai.DangThucHien : TrangThaiDeTai.ChoXacNhanThucHien;

    /// <summary>Không đạt là kết thúc: lưu trữ, kết thúc phân công GVHD và GVPB, không phát sinh lệnh cấm đăng ký.</summary>
    public static bool FailureEndsTopic(string nextStatus) => nextStatus == TrangThaiDeTai.DeCuongKhongDat;

    // ----- Quy tắc lý do bắt buộc -----

    /// <summary>GVHD trả về, GVPB yêu cầu sửa hoặc Không đạt, Khoa Không đạt: bắt buộc nhập lý do hoặc nhận xét.</summary>
    public static bool SupervisorNeedsReason(bool pass) => !pass;
    public static bool ReviewerNeedsReason(string result) => result is ResultRevise or ResultFail;
    public static bool FacultyNeedsReason(bool pass) => !pass;
    public static bool FacultyNeedsReason(string result) => result != ResultPass;

    // ----- Quyền xem (theo vai trò nghiệp vụ của đề tài) -----

    /// <summary>
    /// GVPB không được thấy nhận xét của GVHD (và của người khác) trước khi gửi kết quả của mình;
    /// SV, GVHD, Khoa, Admin thấy đầy đủ.
    /// </summary>
    public static bool CanViewSupervisorComments(bool isReviewer, bool reviewerAlreadySubmitted) =>
        !isReviewer || reviewerAlreadySubmitted;
}
