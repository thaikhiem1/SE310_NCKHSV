using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Budget;

public sealed record BudgetItemRule(string LoaiChiPhi, string TenKhoanMuc, decimal SoTienDuKien);

public sealed record ExpenseLedgerRow(string LoaiGiaoDich, string TrangThai, decimal SoTienDeNghi, decimal? SoTienDuyet);

public sealed record BudgetLedgerSummary(
    decimal HanMucDuocCap,
    decimal TongTamUngDaGiaiNgan,
    decimal TongThanhToanDaGiaiNgan,
    decimal TongHoanUngDaGiaiNgan,
    decimal TongDangChoDuyet,
    decimal TongDaChiThucTe,
    decimal ConLaiKhaDung,
    decimal TamUngChuaQuyetToan,
    decimal TamUngDangCho,
    decimal HoanUngDangCho = 0m);

/// <summary>Luật nghiệp vụ thuần cho phân hệ Quản lý kinh phí (UC-50..UC-55).</summary>
public static class BudgetPolicy
{
    public const string EstimateDraft = "Nhap";
    public const string EstimatePendingSupervisor = "ChoGVHD";
    public const string EstimatePendingFaculty = "ChoKhoa";
    public const string EstimateApproved = "DaDuyet";
    public const string EstimateRejected = "TuChoi";
    public const string EstimateReplaced = "ThayThe";

    public const string TxAdvance = "TamUng";
    public const string TxPayment = "ThanhToan";
    public const string TxRefund = "HoanUng";

    public const string ExpensePendingSupervisor = "ChoGVHD";
    public const string ExpensePendingFaculty = "ChoKhoa";
    public const string ExpenseApproved = "DaDuyet";
    public const string ExpenseDisbursed = "DaGiaiNgan";
    public const string ExpenseRejected = "TuChoi";

    public const string ReceiptDocType = "ChungTuKinhPhi";

    public static readonly string[] ValidCostCategories =
        ["VatTuThietBi", "DuLieuCloud", "InAnKhaoSat", "CongBoKhoaHoc", "Khac"];

    public static readonly string[] ValidTransactionTypes =
        [TxAdvance, TxPayment, TxRefund];

    /// <summary>Kiểm tra đề tài đã mở không gian kinh phí chưa (từ DangThucHien trở đi).</summary>
    public static bool CanAccessBudget(string? topicStatus) =>
        TrangThaiDeTai.HasStartedExecution(topicStatus);

    /// <summary>Kiểm tra đề tài đã dừng/trượt nhưng chưa lưu trữ có được phép hoàn ứng thu hồi tạm ứng không.</summary>
    public static bool CanProcessRefundAfterStop(string? topicStatus, bool archived) =>
        !archived && topicStatus is
            TrangThaiDeTai.Rut or
            TrangThaiDeTai.KhongDuDieuKienBaoVe or
            TrangThaiDeTai.KhongDatNghiemThu;

    /// <summary>Kiểm tra đề tài có được phép thực hiện thao tác trên một loại giao dịch cụ thể không.</summary>
    public static bool CanMutateTransaction(string? topicStatus, bool cancelled, bool archived, string txType) =>
        CanMutateBudget(topicStatus, cancelled, archived)
        || (txType == TxRefund && CanProcessRefundAfterStop(topicStatus, archived));
    public static bool CanMutateBudget(string? topicStatus, bool cancelled, bool archived) =>
        !cancelled && !archived && topicStatus is
            TrangThaiDeTai.DangThucHien or
            TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy or
            TrangThaiDeTai.ChoChamBaoCaoCuoiKy or
            TrangThaiDeTai.DuDieuKienBaoVe or
            TrangThaiDeTai.DaXepLichBaoVe or
            TrangThaiDeTai.DaBaoVe or
            TrangThaiDeTai.DaCongBoKetQua or
            TrangThaiDeTai.ChoChinhSuaSauBaoVe;

    /// <summary>Kiểm tra tính hợp lệ cấu hình kinh phí theo Đợt (UC-50).</summary>
    public static (bool IsValid, string? Error) ValidateRoundConfig(decimal maxPerTopic, decimal maxAdvancePercent)
    {
        if (maxPerTopic < 0m)
            return (false, "Hạn mức kinh phí tối đa mỗi đề tài không được âm.");
        if (maxAdvancePercent is < 0m or > 100m)
            return (false, "Tỷ lệ tạm ứng tối đa phải nằm trong khoảng 0% đến 100%.");
        return (true, null);
    }

    /// <summary>Kiểm tra danh sách hạng mục dự toán và trần kinh phí của Đợt (UC-51).</summary>
    public static (bool IsValid, string? Error, decimal Total) ValidateEstimateItems(
        IReadOnlyList<BudgetItemRule>? items, decimal maxPerTopic)
    {
        if (items is null || items.Count == 0)
            return (false, "Dự toán phải có ít nhất 1 hạng mục chi phí.", 0m);

        decimal total = 0m;
        foreach (var item in items)
        {
            if (!ValidCostCategories.Contains(item.LoaiChiPhi))
                return (false, $"Loại chi phí '{item.LoaiChiPhi}' không hợp lệ.", 0m);
            if (string.IsNullOrWhiteSpace(item.TenKhoanMuc))
                return (false, "Tên khoản mục dự toán không được để trống.", 0m);
            if (item.SoTienDuKien <= 0m)
                return (false, "Số tiền dự kiến của mỗi hạng mục phải lớn hơn 0.", 0m);
            total += item.SoTienDuKien;
        }

        if (maxPerTopic > 0m && total > maxPerTopic)
            return (false, $"Tổng dự toán ({total:N0} đ) vượt quá trần quy định của Đợt ({maxPerTopic:N0} đ).", total);

        return (true, null, total);
    }

    /// <summary>Tính toán sổ cái kinh phí minh bạch từ hạn mức đã cấp và các khoản chi (UC-54).</summary>
    public static BudgetLedgerSummary ComputeLedger(decimal? approvedCap, IReadOnlyList<ExpenseLedgerRow> expenses)
    {
        var cap = approvedCap ?? 0m;

        var advanceDisbursed = expenses
            .Where(e => e.LoaiGiaoDich == TxAdvance && e.TrangThai == ExpenseDisbursed)
            .Sum(e => e.SoTienDuyet ?? e.SoTienDeNghi);

        var paymentDisbursed = expenses
            .Where(e => e.LoaiGiaoDich == TxPayment && e.TrangThai == ExpenseDisbursed)
            .Sum(e => e.SoTienDuyet ?? e.SoTienDeNghi);

        var refundDisbursed = expenses
            .Where(e => e.LoaiGiaoDich == TxRefund && e.TrangThai == ExpenseDisbursed)
            .Sum(e => e.SoTienDuyet ?? e.SoTienDeNghi);

        var pendingNonRefund = expenses
            .Where(e => e.LoaiGiaoDich != TxRefund && e.TrangThai is ExpensePendingSupervisor or ExpensePendingFaculty or ExpenseApproved)
            .Sum(e => e.SoTienDuyet ?? e.SoTienDeNghi);

        var pendingAdvance = expenses
            .Where(e => e.LoaiGiaoDich == TxAdvance && e.TrangThai is ExpensePendingSupervisor or ExpensePendingFaculty or ExpenseApproved)
            .Sum(e => e.SoTienDuyet ?? e.SoTienDeNghi);

        var pendingRefund = expenses
            .Where(e => e.LoaiGiaoDich == TxRefund && e.TrangThai is ExpensePendingSupervisor or ExpensePendingFaculty or ExpenseApproved)
            .Sum(e => e.SoTienDuyet ?? e.SoTienDeNghi);

        var actualSpent = Math.Max(0m, advanceDisbursed + paymentDisbursed - refundDisbursed);
        var remaining = Math.Max(0m, cap - actualSpent - pendingNonRefund);
        var unreturnedAdvance = Math.Max(0m, advanceDisbursed - refundDisbursed);

        return new BudgetLedgerSummary(
            HanMucDuocCap: cap,
            TongTamUngDaGiaiNgan: advanceDisbursed,
            TongThanhToanDaGiaiNgan: paymentDisbursed,
            TongHoanUngDaGiaiNgan: refundDisbursed,
            TongDangChoDuyet: pendingNonRefund,
            TongDaChiThucTe: actualSpent,
            ConLaiKhaDung: remaining,
            TamUngChuaQuyetToan: unreturnedAdvance,
            TamUngDangCho: pendingAdvance,
            HoanUngDangCho: pendingRefund);
    }

    /// <summary>Kiểm tra điều kiện tạo đề nghị tạm ứng, thanh toán hoặc hoàn ứng (UC-54).</summary>
    public static (bool IsValid, string? Error) ValidateExpenseRequest(
        string txType,
        decimal amount,
        bool hasReceipt,
        BudgetLedgerSummary ledger,
        decimal maxAdvancePercent)
    {
        if (!ValidTransactionTypes.Contains(txType))
            return (false, "Loại giao dịch kinh phí phải là TamUng, ThanhToan hoặc HoanUng.");
        if (amount <= 0m)
            return (false, "Số tiền đề nghị phải lớn hơn 0.");

        if (txType is TxPayment or TxRefund && !hasReceipt)
            return (false, "Khoản thanh toán hoặc hoàn ứng bắt buộc phải đính kèm chứng từ/hóa đơn.");

        if (txType == TxRefund)
        {
            var remainingRefundable = Math.Max(0m, ledger.TamUngChuaQuyetToan - ledger.HoanUngDangCho);
            if (remainingRefundable <= 0m)
                return (false, "Đề tài hiện không còn khoản tạm ứng nào cần hoàn ứng (hoặc đã gửi đủ hoàn ứng chờ duyệt).");
            if (amount > remainingRefundable)
                return (false, $"Số tiền hoàn ứng ({amount:N0} đ) vượt quá số tạm ứng còn phải hoàn ({remainingRefundable:N0} đ).");
            return (true, null);
        }

        if (ledger.HanMucDuocCap <= 0m)
            return (false, "Đề tài chưa được Khoa phê duyệt hạn mức kinh phí.");

        if (amount > ledger.ConLaiKhaDung)
            return (false, $"Số tiền đề nghị ({amount:N0} đ) vượt quá hạn mức còn lại khả dụng ({ledger.ConLaiKhaDung:N0} đ).");

        if (txType == TxAdvance)
        {
            var maxAdvance = Math.Round(ledger.HanMucDuocCap * maxAdvancePercent / 100m, 0, MidpointRounding.AwayFromZero);
            var projectedAdvance = ledger.TamUngChuaQuyetToan + ledger.TamUngDangCho + amount;
            if (projectedAdvance > maxAdvance)
                return (false, $"Tổng tạm ứng ({projectedAdvance:N0} đ) vượt quá tỷ lệ tạm ứng tối đa {maxAdvancePercent:0.##}% ({maxAdvance:N0} đ).");
        }

        return (true, null);
    }

    /// <summary>Kiểm tra điều kiện quyết toán kinh phí trước khi Khoa nghiệm thu đạt (UC-55).</summary>
    public static IReadOnlyList<string> GetSettlementBlockingReasons(
        bool requireSettlement,
        bool hasPendingEstimate,
        IReadOnlyList<ExpenseLedgerRow> expenses)
    {
        if (!requireSettlement)
            return Array.Empty<string>();

        var reasons = new List<string>();
        if (hasPendingEstimate)
            reasons.Add("Đề tài đang có dự toán kinh phí chờ GVHD/Khoa duyệt.");

        if (expenses.Any(e => e.TrangThai is ExpensePendingSupervisor or ExpensePendingFaculty or ExpenseApproved))
            reasons.Add("Đề tài còn khoản chi/tạm ứng chưa hoàn tất giải ngân hoặc từ chối.");

        var ledger = ComputeLedger(null, expenses);
        if (ledger.TamUngChuaQuyetToan > 0m)
            reasons.Add($"Đề tài còn {ledger.TamUngChuaQuyetToan:N0} đ tiền tạm ứng chưa hoàn ứng/quyết toán.");

        return reasons;
    }
}
