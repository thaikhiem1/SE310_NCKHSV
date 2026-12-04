using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Completion;
using NckhManagement.Api.Services.Midterm;
using NckhManagement.Api.Services.Outlines;

namespace NckhManagement.Api.Services.FinalReport;

/// <summary>
/// Kết quả kiểm tra một thao tác: <c>Status</c> là mã HTTP khi bị từ chối (409 sai trạng thái, 403 không có quyền, 422 dữ liệu sai).
/// </summary>
public sealed record FinalReportCheck(bool Allowed, string? Error = null, int Status = 409)
{
    public static readonly FinalReportCheck Ok = new(true);
    public static FinalReportCheck Deny(string error) => new(false, error);
    public static FinalReportCheck Forbid(string error) => new(false, error, 403);
    public static FinalReportCheck Invalid(string error) => new(false, error, 422);
}

/// <summary>
/// Luật nghiệp vụ của tài liệu dự án, báo cáo cuối kỳ và chấm điểm trước bảo vệ (UC-25 đến UC-30). Thuần logic, không dùng
/// cơ sở dữ liệu, để kiểm thử độc lập.
/// <code>
/// DangThucHien -- CNĐT nộp bản chốt --> ChoGVHDDuyetBaoCaoCuoiKy
/// ChoGVHDDuyetBaoCaoCuoiKy -- GVHD duyệt --> ChoChamBaoCaoCuoiKy
/// ChoGVHDDuyetBaoCaoCuoiKy -- GVHD yêu cầu nộp lại --> DangThucHien (còn lượt nộp lại)
/// ChoChamBaoCaoCuoiKy -- GVHD và GVPB đã chốt điểm: đề tài vẫn ở đây, chờ Khoa duyệt (không tự chuyển)
/// ChoChamBaoCaoCuoiKy -- Khoa duyệt cho bảo vệ --> DuDieuKienBaoVe (bất đồng kết luận hoặc lệch lớn: bắt buộc lý do; cùng không đạt: không duyệt)
/// ChoChamBaoCaoCuoiKy -- Khoa mở khóa điểm của một người --> người đó chấm lại
/// DangThucHien | ChoGVHDDuyetBaoCaoCuoiKy | ChoChamBaoCaoCuoiKy -- Khoa quyết định --> KhongDuDieuKienBaoVe (kết thúc)
/// </code>
/// </summary>
public static class FinalReportPolicy
{
    public const string ReportType = "BaoCaoCuoiKy";
    public const string SourceType = "SourceCode";
    public const string ProjectDocType = "TaiLieuDuAn";

    public const string ScoreSupervisor = "DiemGVHD";
    public const string ScoreReviewer = "DiemGVPB";

    public const string NotSubmitted = "ChuaNop";
    public const string PendingReview = "ChoGVHDDuyet";
    public const string NeedsRevision = "CanSua";
    public const string Approved = "DaDuyet";

    public const string ResultApprove = "Duyet";
    public const string ResultRevise = "YeuCauSua";

    public const long MaxProjectFileBytes = 25L * 1024 * 1024;
    public const int MaxCommentLength = 2000;
    public const int MaxReviewCommentLength = 4000;
    public const int MaxScoreCommentLength = 4000;
    public const int MaxNoteLength = 1000;
    public const int MaxReasonLength = 2000;

    private static readonly string[] ProjectExtensions = [".pdf", ".docx", ".xlsx", ".zip", ".txt", ".png", ".jpg", ".jpeg"];

    // ----- Trạng thái báo cáo (suy ra từ bản nộp và kết quả duyệt của GVHD) -----

    public static string ReportStatus(bool hasSubmission, bool latestReviewed, string? latestResult)
    {
        if (!hasSubmission) return NotSubmitted;
        if (!latestReviewed) return PendingReview;
        return latestResult == ResultApprove ? Approved : NeedsRevision;
    }

    public static bool IsValidResult(string? result) => result is ResultApprove or ResultRevise;
    public static bool ReviewNeedsComment(string result) => result == ResultRevise;

    /// <summary>Tổng số lần nộp được phép: một lần đầu cộng số lần nộp lại cấu hình trong đợt.</summary>
    public static int MaxSubmissions(int maxResubmissions) => 1 + Math.Max(0, maxResubmissions);

    // ----- Nộp và duyệt báo cáo (UC-27) -----

    public static FinalReportCheck CanSubmit(
        string? topicStatus, bool cancelled, string reportStatus, int submittedCount, int maxResubmissions)
    {
        if (cancelled) return FinalReportCheck.Deny("Đề tài đã bị hủy.");
        if (topicStatus == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy || reportStatus == PendingReview)
            return FinalReportCheck.Deny("Báo cáo cuối kỳ đang chờ giảng viên hướng dẫn duyệt.");
        if (reportStatus == Approved ||
            topicStatus is TrangThaiDeTai.ChoChamBaoCaoCuoiKy or TrangThaiDeTai.DuDieuKienBaoVe)
            return FinalReportCheck.Deny("Báo cáo cuối kỳ đã được duyệt, không nộp lại.");
        if (topicStatus != TrangThaiDeTai.DangThucHien)
            return FinalReportCheck.Deny("Đề tài chưa ở giai đoạn thực hiện nên chưa nộp báo cáo cuối kỳ.");
        if (submittedCount >= MaxSubmissions(maxResubmissions))
            return FinalReportCheck.Deny($"Nhóm đã dùng hết {MaxSubmissions(maxResubmissions)} lần nộp báo cáo cuối kỳ.");
        return FinalReportCheck.Ok;
    }

    public static FinalReportCheck CanReview(string? topicStatus, bool cancelled, string reportStatus)
    {
        if (cancelled || topicStatus != TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy || reportStatus != PendingReview)
            return FinalReportCheck.Deny("Không có báo cáo cuối kỳ nào đang chờ duyệt.");
        return FinalReportCheck.Ok;
    }

    /// <summary>GVHD chỉ yêu cầu nộp lại khi nhóm còn lượt; hết lượt thì chỉ còn duyệt hoặc để Khoa quyết định.</summary>
    public static FinalReportCheck CanRequestRevision(int submittedCount, int maxResubmissions) =>
        submittedCount < MaxSubmissions(maxResubmissions)
            ? FinalReportCheck.Ok
            : FinalReportCheck.Deny($"Nhóm đã dùng hết {MaxSubmissions(maxResubmissions)} lần nộp nên không thể yêu cầu nộp lại. " +
                "Hãy duyệt báo cáo, hoặc để Khoa xem xét.");

    public static string TopicStatusAfterSubmit() => TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy;

    public static string TopicStatusAfterReview(string result) =>
        result == ResultApprove ? TrangThaiDeTai.ChoChamBaoCaoCuoiKy : TrangThaiDeTai.DangThucHien;

    // ----- Gói nộp: báo cáo, source code (file zip hoặc liên kết) -----

    /// <summary>Source code là bắt buộc: đúng một trong hai, file .zip hoặc liên kết (kèm mô tả phiên bản).</summary>
    public static FinalReportCheck ValidateSourceChoice(bool hasZip, int linkCount, string? linkSnapshot)
    {
        if (hasZip && linkCount > 0) return FinalReportCheck.Invalid("Source code chỉ chọn một trong hai: file .zip hoặc liên kết.");
        if (!hasZip && linkCount == 0) return FinalReportCheck.Invalid("Bắt buộc nộp source code (file .zip hoặc liên kết Drive/Git).");
        if (linkCount > MidtermPolicy.MaxLinks) return FinalReportCheck.Invalid($"Chỉ nhận tối đa {MidtermPolicy.MaxLinks} liên kết.");
        if (linkCount > 0)
        {
            var note = linkSnapshot?.Trim();
            if (string.IsNullOrEmpty(note)) return FinalReportCheck.Invalid("Cần ghi mô tả phiên bản hoặc mã commit của liên kết source code.");
            if (note.Length > MaxNoteLength) return FinalReportCheck.Invalid($"Mô tả phiên bản không quá {MaxNoteLength} ký tự.");
        }
        return FinalReportCheck.Ok;
    }

    // ----- Tài liệu dự án trong quá trình thực hiện (UC-25) -----

    public static FinalReportCheck CanUploadProjectDocument(string? topicStatus, bool cancelled)
    {
        if (cancelled) return FinalReportCheck.Deny("Đề tài đã bị hủy.");
        return topicStatus == TrangThaiDeTai.DangThucHien
            ? FinalReportCheck.Ok
            : FinalReportCheck.Deny("Chỉ nộp tài liệu dự án khi đề tài đang thực hiện.");
    }

    public static bool ValidateProjectFile(string? fileName, long length, ReadOnlySpan<byte> header, out string? error)
    {
        error = null;
        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!ProjectExtensions.Contains(extension))
            error = "Chỉ nhận file PDF, DOCX, XLSX, ZIP, TXT, PNG hoặc JPG.";
        else if (length <= 0) error = "File rỗng.";
        else if (length > MaxProjectFileBytes) error = $"File vượt quá {MaxProjectFileBytes / (1024 * 1024)} MB.";
        else if (!CompletionPolicy.MatchesFileSignature(extension, header)) error = "Nội dung file không khớp với đuôi file.";
        return error is null;
    }

    public static string SafeName(string? fileName, string fallback) => MidtermPolicy.SafeName(fileName, fallback);

    // ----- Bình luận trên file (UC-26) -----

    /// <summary>Nhóm, GVHD, GVPB chấm báo cáo và Khoa bình luận; Admin chỉ xem. Không bình luận khi đề tài đã kết thúc.</summary>
    public static FinalReportCheck CanComment(
        VaiTroHeThong role, bool isMember, bool isSupervisor, bool isReviewer, string? topicStatus, bool cancelled)
    {
        if (cancelled || TrangThaiDeTai.IsTerminal(topicStatus))
            return FinalReportCheck.Deny("Đề tài đã kết thúc, không bình luận thêm.");
        var allowed = role switch
        {
            VaiTroHeThong.SinhVien => isMember,
            VaiTroHeThong.GiangVien => isSupervisor || isReviewer,
            VaiTroHeThong.Khoa => true,
            _ => false
        };
        return allowed ? FinalReportCheck.Ok : FinalReportCheck.Forbid("Bạn không có quyền bình luận trên tài liệu này.");
    }

    /// <summary>Chỉ GVHD ẩn được bình luận (kèm lý do); không ai xóa bình luận.</summary>
    public static bool CanHideComment(VaiTroHeThong role, bool isSupervisor) => role == VaiTroHeThong.GiangVien && isSupervisor;

    // ----- Chấm điểm (UC-28, UC-29) -----

    public static bool IsValidScoreType(string? type) => type is ScoreSupervisor or ScoreReviewer;

    public static string MilestoneForScore(string scoreType) =>
        scoreType == ScoreSupervisor ? MilestoneCodes.GradeSupervisor : MilestoneCodes.GradeReviewer;

    public static string ScoreStepName(string scoreType) =>
        scoreType == ScoreSupervisor ? "chấm điểm quá trình" : "chấm báo cáo cuối kỳ";

    public static bool GradingOpen(string? topicStatus, bool cancelled) =>
        !cancelled && topicStatus == TrangThaiDeTai.ChoChamBaoCaoCuoiKy;

    public static FinalReportCheck CanGrade(
        string scoreType, string? topicStatus, bool cancelled, bool alreadyLocked, MilestoneWindowState window)
    {
        if (!IsValidScoreType(scoreType)) return FinalReportCheck.Invalid("Loại điểm không hợp lệ.");
        if (!GradingOpen(topicStatus, cancelled))
            return FinalReportCheck.Deny("Chỉ chấm điểm khi giảng viên hướng dẫn đã duyệt báo cáo cuối kỳ và đề tài chưa đủ điểm.");
        if (alreadyLocked) return FinalReportCheck.Deny("Điểm đã chốt, không sửa được nữa.");
        if (!MilestoneWindowPolicy.IsAllowed(window))
            return FinalReportCheck.Deny(MilestoneWindowPolicy.BlockedMessage(window, ScoreStepName(scoreType)) ?? "Chưa thể chấm điểm lúc này.");
        return FinalReportCheck.Ok;
    }

    /// <summary>Điểm một điểm tổng 0–10 làm tròn 2 chữ số; nhận xét bắt buộc.</summary>
    public static FinalReportCheck ValidateScore(decimal? score, string? comment, out decimal rounded)
    {
        rounded = 0;
        if (score is null) return FinalReportCheck.Invalid("Cần nhập điểm.");
        if (score < 0 || score > 10) return FinalReportCheck.Invalid("Điểm phải từ 0 đến 10.");
        rounded = Math.Round(score.Value, 2, MidpointRounding.AwayFromZero);
        var note = comment?.Trim();
        if (string.IsNullOrEmpty(note)) return FinalReportCheck.Invalid("Cần nhập nhận xét.");
        if (note.Length > MaxScoreCommentLength) return FinalReportCheck.Invalid($"Nhận xét không quá {MaxScoreCommentLength} ký tự.");
        return FinalReportCheck.Ok;
    }

    /// <summary>Hai điểm độc lập: người chấm chỉ thấy điểm của mình; Khoa thấy cả hai; Admin chỉ thấy trạng thái; SV thấy sau công bố.</summary>
    public static bool CanSeeScore(VaiTroHeThong role, bool isOwner, bool published) => role switch
    {
        VaiTroHeThong.Khoa => true,
        VaiTroHeThong.GiangVien => isOwner,
        VaiTroHeThong.SinhVien => published,
        _ => false
    };

    /// <summary>
    /// Đủ cơ sở để Khoa duyệt cho bảo vệ: GVHD đã duyệt báo cáo và cả hai điểm đã chốt. Đề tài không tự chuyển trạng thái,
    /// luôn chờ Khoa duyệt.
    /// </summary>
    public static bool IsReadyForFacultyApproval(bool reportApproved, bool supervisorLocked, bool reviewerLocked) =>
        reportApproved && supervisorLocked && reviewerLocked;

    /// <summary>Độ lệch tuyệt đối giữa điểm GVHD và điểm GVPB.</summary>
    public static decimal ScoreGap(decimal supervisorScore, decimal reviewerScore) => Math.Abs(supervisorScore - reviewerScore);

    /// <summary>Lệch điểm vượt ngưỡng của đợt (lệch đúng bằng ngưỡng thì chưa vượt). Chỉ để cảnh báo, không chặn.</summary>
    public static bool GapExceedsThreshold(decimal gap, decimal threshold) => gap > threshold;

    /// <summary>Một điểm đạt khi bằng hoặc cao hơn điểm đạt của đợt (<c>DiemDat</c>).</summary>
    public static bool PassesScore(decimal score, decimal passScore) => score >= passScore;

    public const string VerdictConsensus = "DongThuan";
    public const string VerdictLargeGap = "LechLon";
    public const string VerdictSplit = "BatDongKetLuan";
    public const string VerdictBothFail = "CungKhongDat";

    /// <summary>Kết quả đối chiếu hai điểm đã chốt (độ lệch, đạt hay không từng điểm, kết luận chung).</summary>
    public sealed record ScoreAssessment(decimal Gap, bool SupervisorPasses, bool ReviewerPasses, bool GapExceeded, string Verdict);

    /// <summary>
    /// Đối chiếu điểm GVHD và GVPB đã chốt với điểm đạt (<paramref name="passScore"/>) và ngưỡng lệch (<paramref name="gapThreshold"/>) của đợt:
    /// <list type="bullet">
    /// <item>Cùng không đạt: cả hai dưới điểm đạt (Khoa không duyệt được).</item>
    /// <item>Bất đồng kết luận: một người đạt, một người không (dù lệch ít), duyệt phải có lý do.</item>
    /// <item>Lệch lớn: cả hai đạt nhưng lệch hơn ngưỡng, duyệt phải có lý do.</item>
    /// <item>Đồng thuận: cả hai đạt và lệch trong ngưỡng, duyệt không cần lý do.</item>
    /// </list>
    /// Không dùng điểm trung bình vì nó che mất bất đồng (9 và 3 cho trung bình 6).
    /// </summary>
    public static ScoreAssessment Assess(decimal supervisorScore, decimal reviewerScore, decimal passScore, decimal gapThreshold)
    {
        var gap = ScoreGap(supervisorScore, reviewerScore);
        var supervisorPasses = PassesScore(supervisorScore, passScore);
        var reviewerPasses = PassesScore(reviewerScore, passScore);
        var exceeded = GapExceedsThreshold(gap, gapThreshold);
        var verdict = !supervisorPasses && !reviewerPasses ? VerdictBothFail
            : supervisorPasses != reviewerPasses ? VerdictSplit
            : exceeded ? VerdictLargeGap
            : VerdictConsensus;
        return new ScoreAssessment(gap, supervisorPasses, reviewerPasses, exceeded, verdict);
    }

    /// <summary>Kết luận cần Khoa ghi lý do khi duyệt.</summary>
    public static bool ApprovalNeedsReason(string verdict) => verdict is VerdictSplit or VerdictLargeGap;

    public static string VerdictMessage(string verdict) => verdict switch
    {
        VerdictBothFail => "Cả hai điểm đều dưới điểm đạt của đợt.",
        VerdictSplit => "Một người chấm đạt, một người không đạt.",
        VerdictLargeGap => "Hai điểm lệch nhau vượt ngưỡng của đợt.",
        _ => "Hai điểm đồng thuận."
    };

    /// <summary>
    /// Khoa duyệt cho bảo vệ: đề tài đang chờ chấm, cả hai điểm đã chốt (GVHD đã duyệt báo cáo vì đã qua bước chờ chấm).
    /// Cùng không đạt thì không duyệt được (chỉ còn mở khóa chấm lại hoặc xác định không đủ điều kiện); bất đồng kết luận hoặc
    /// lệch lớn thì bắt buộc ghi lý do.
    /// </summary>
    public static FinalReportCheck CanApproveDefense(
        string? topicStatus, bool cancelled, bool supervisorLocked, bool reviewerLocked, ScoreAssessment? assessment, string? reason)
    {
        if (cancelled) return FinalReportCheck.Deny("Đề tài đã bị hủy.");
        if (topicStatus != TrangThaiDeTai.ChoChamBaoCaoCuoiKy)
            return FinalReportCheck.Deny("Chỉ duyệt cho bảo vệ khi đề tài đang chờ chấm báo cáo cuối kỳ.");
        if (!IsReadyForFacultyApproval(true, supervisorLocked, reviewerLocked) || assessment is null)
            return FinalReportCheck.Deny("Cần cả GVHD và GVPB chốt điểm trước khi duyệt cho bảo vệ.");
        if (assessment.Verdict == VerdictBothFail)
            return FinalReportCheck.Deny("Cả hai điểm đều dưới điểm đạt của đợt nên không duyệt cho bảo vệ được. Hãy mở khóa điểm để chấm lại hoặc xác định không đủ điều kiện.");
        var note = reason?.Trim();
        if (ApprovalNeedsReason(assessment.Verdict) && string.IsNullOrEmpty(note))
            return FinalReportCheck.Invalid($"{VerdictMessage(assessment.Verdict)} Cần nhập lý do khi duyệt.");
        if (note is { Length: > MaxReasonLength }) return FinalReportCheck.Invalid($"Lý do không quá {MaxReasonLength} ký tự.");
        return FinalReportCheck.Ok;
    }

    /// <summary>Khoa mở khóa điểm đã chốt của một người để chấm lại: chỉ khi đề tài còn chờ chấm và bắt buộc có lý do.</summary>
    public static FinalReportCheck CanReopenScore(string scoreType, string? topicStatus, bool cancelled, bool scoreLocked, string? reason)
    {
        if (!IsValidScoreType(scoreType)) return FinalReportCheck.Invalid("Loại điểm không hợp lệ.");
        if (cancelled) return FinalReportCheck.Deny("Đề tài đã bị hủy.");
        if (topicStatus != TrangThaiDeTai.ChoChamBaoCaoCuoiKy)
            return FinalReportCheck.Deny("Chỉ mở khóa điểm khi đề tài đang chờ chấm báo cáo cuối kỳ, chưa duyệt cho bảo vệ.");
        if (!scoreLocked) return FinalReportCheck.Deny("Điểm này chưa được chốt.");
        var note = reason?.Trim();
        if (string.IsNullOrEmpty(note)) return FinalReportCheck.Invalid("Cần nhập lý do mở khóa điểm.");
        if (note.Length > MaxReasonLength) return FinalReportCheck.Invalid($"Lý do không quá {MaxReasonLength} ký tự.");
        return FinalReportCheck.Ok;
    }

    // ----- Quá hạn, gia hạn, không đủ điều kiện (UC-30) -----

    public static FinalReportCheck CanDeclareIneligible(string? topicStatus, bool cancelled)
    {
        if (cancelled) return FinalReportCheck.Deny("Đề tài đã bị hủy.");
        return topicStatus is TrangThaiDeTai.DangThucHien or TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy or TrangThaiDeTai.ChoChamBaoCaoCuoiKy
            ? FinalReportCheck.Ok
            : FinalReportCheck.Deny("Chỉ xác định không đủ điều kiện khi đề tài chưa đủ điểm và chưa xếp lịch bảo vệ.");
    }

    /// <summary>Gia hạn nộp báo cáo khi nhóm còn đang nộp hoặc chờ duyệt; gia hạn duyệt và chấm của GVHD, chấm của GVPB khi đề tài ở bước tương ứng.</summary>
    public static FinalReportCheck CanExtend(string milestoneCode, string? topicStatus, bool cancelled)
    {
        if (cancelled) return FinalReportCheck.Deny("Đề tài đã bị hủy.");
        if (MilestoneExtensions.RequestTypeFor(milestoneCode) is null) return FinalReportCheck.Invalid("Mốc này không gia hạn theo đề tài.");
        // Hạn ChamGVHD cũng là hạn GVHD duyệt báo cáo, nên gia hạn được cả khi đề tài đang chờ GVHD duyệt.
        var ok = milestoneCode switch
        {
            MilestoneCodes.FinalReport => topicStatus is TrangThaiDeTai.DangThucHien or TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy,
            MilestoneCodes.GradeSupervisor => topicStatus is TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy or TrangThaiDeTai.ChoChamBaoCaoCuoiKy,
            _ => topicStatus == TrangThaiDeTai.ChoChamBaoCaoCuoiKy
        };
        return ok ? FinalReportCheck.Ok : FinalReportCheck.Deny("Trạng thái đề tài hiện tại không cần gia hạn mốc này.");
    }

    /// <summary>Phân công GVPB chấm báo cáo: khác GVHD; làm được khi đề tài đã bắt đầu thực hiện và chưa chốt điểm GVPB.</summary>
    public static FinalReportCheck CanAssignReviewer(string? topicStatus, bool cancelled, int supervisorId, int reviewerId, bool reviewerScoreLocked)
    {
        if (cancelled) return FinalReportCheck.Deny("Đề tài đã bị hủy.");
        if (reviewerId <= 0) return FinalReportCheck.Invalid("Vui lòng chọn giảng viên chấm báo cáo.");
        if (reviewerId == supervisorId) return FinalReportCheck.Invalid("GVPB không được đồng thời là GVHD của đề tài.");
        if (reviewerScoreLocked) return FinalReportCheck.Deny("GVPB hiện tại đã chốt điểm, không đổi người chấm.");
        return topicStatus is TrangThaiDeTai.DangThucHien or TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy or TrangThaiDeTai.ChoChamBaoCaoCuoiKy
            ? FinalReportCheck.Ok
            : FinalReportCheck.Deny("Chỉ phân công GVPB chấm báo cáo khi đề tài đang thực hiện hoặc đang chờ chấm.");
    }

    // ----- Nhắc hạn -----

    public static readonly int[] ReminderDays = [7, 3, 1];

    /// <summary>Số ngày còn lại (làm tròn lên) nếu rơi đúng mốc nhắc T-7, T-3, T-1; ngược lại <c>null</c>.</summary>
    public static int? ReminderDay(DateTimeOffset now, DateTimeOffset deadline)
    {
        if (now > deadline) return null;
        var days = (int)Math.Ceiling((deadline - now).TotalDays);
        return ReminderDays.Contains(days) ? days : null;
    }

    public static string ReminderKey(string prefix, int topicId, string milestone, DateTimeOffset deadline, string suffix) =>
        $"{prefix}:{topicId}:{milestone}:{deadline.UtcTicks}:{suffix}";
}
