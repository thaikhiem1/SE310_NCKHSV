using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Budget;
using Xunit;

namespace NckhManagement.Api.Tests.Budget;

public class BudgetPolicyTests
{
    [Fact]
    public void AccessAndMutationRules_AllowOnlyExecutionUntilArchiveLock()
    {
        Assert.False(BudgetPolicy.CanAccessBudget(TrangThaiDeTai.ChoNopDeCuong));
        Assert.True(BudgetPolicy.CanAccessBudget(TrangThaiDeTai.DangThucHien));
        Assert.True(BudgetPolicy.CanAccessBudget(TrangThaiDeTai.LuuTru));

        Assert.True(BudgetPolicy.CanMutateBudget(TrangThaiDeTai.DangThucHien, false, false));
        Assert.True(BudgetPolicy.CanMutateBudget(TrangThaiDeTai.DaCongBoKetQua, false, false));
        Assert.False(BudgetPolicy.CanMutateBudget(TrangThaiDeTai.ChoNopHoSoLuuTru, false, false));
        Assert.False(BudgetPolicy.CanMutateBudget(TrangThaiDeTai.LuuTru, false, true));
        Assert.False(BudgetPolicy.CanMutateBudget(TrangThaiDeTai.DangThucHien, true, false));
    }

    [Fact]
    public void ValidateEstimateItems_EnforcesCategoriesPositiveAmountsAndRoundCap()
    {
        var validItems = new[]
        {
            new BudgetItemRule("VatTuThietBi", "Cảm biến", 2_000_000m),
            new BudgetItemRule("DuLieuCloud", "GPU Cloud", 1_500_000m),
        };

        var ok = BudgetPolicy.ValidateEstimateItems(validItems, 5_000_000m);
        Assert.True(ok.IsValid);
        Assert.Equal(3_500_000m, ok.Total);

        var overCap = BudgetPolicy.ValidateEstimateItems(validItems, 3_000_000m);
        Assert.False(overCap.IsValid);

        var badCategory = BudgetPolicy.ValidateEstimateItems(
            [new BudgetItemRule("SaiLoai", "ABC", 100_000m)], 5_000_000m);
        Assert.False(badCategory.IsValid);
    }

    [Fact]
    public void ComputeLedgerAndValidateExpense_EnforcesCapAdvanceRatioAndReceipts()
    {
        var expenses = new[]
        {
            new ExpenseLedgerRow(BudgetPolicy.TxAdvance, BudgetPolicy.ExpenseDisbursed, 2_000_000m, 2_000_000m),
            new ExpenseLedgerRow(BudgetPolicy.TxPayment, BudgetPolicy.ExpensePendingFaculty, 1_000_000m, null),
            new ExpenseLedgerRow(BudgetPolicy.TxRefund, BudgetPolicy.ExpenseDisbursed, 500_000m, 500_000m),
        };

        var ledger = BudgetPolicy.ComputeLedger(5_000_000m, expenses);
        Assert.Equal(1_500_000m, ledger.TongDaChiThucTe);
        Assert.Equal(1_000_000m, ledger.TongDangChoDuyet);
        Assert.Equal(2_500_000m, ledger.ConLaiKhaDung);
        Assert.Equal(1_500_000m, ledger.TamUngChuaQuyetToan);

        // Thanh toán bắt buộc có chứng từ
        Assert.False(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxPayment, 500_000m, false, ledger, 50m).IsValid);
        Assert.True(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxPayment, 500_000m, true, ledger, 50m).IsValid);

        // Tạm ứng tối đa 50% của 5tr = 2.5tr; hiện đang tạm ứng 1.5tr -> chỉ được tạm ứng thêm tối đa 1tr
        Assert.False(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxAdvance, 1_200_000m, false, ledger, 50m).IsValid);
        Assert.True(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxAdvance, 1_000_000m, false, ledger, 50m).IsValid);

        // Hoàn ứng không được vượt quá số tạm ứng chưa quyết toán (1.5tr)
        Assert.False(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxRefund, 1_800_000m, true, ledger, 50m).IsValid);
        Assert.True(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxRefund, 1_500_000m, true, ledger, 50m).IsValid);

        // Chặn gửi trùng nhiều đề nghị hoàn ứng khi đã có hoàn ứng đang chờ duyệt
        var ledgerWithPendingRefund = ledger with { HoanUngDangCho = 1_000_000m };
        Assert.False(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxRefund, 600_000m, true, ledgerWithPendingRefund, 50m).IsValid);
        Assert.True(BudgetPolicy.ValidateExpenseRequest(BudgetPolicy.TxRefund, 500_000m, true, ledgerWithPendingRefund, 50m).IsValid);

        // Cho phép hoàn ứng thu hồi khi đề tài dừng/trượt nhưng chưa lưu trữ
        Assert.True(BudgetPolicy.CanMutateTransaction(TrangThaiDeTai.Rut, false, false, BudgetPolicy.TxRefund));
        Assert.False(BudgetPolicy.CanMutateTransaction(TrangThaiDeTai.Rut, false, false, BudgetPolicy.TxAdvance));
        Assert.False(BudgetPolicy.CanMutateTransaction(TrangThaiDeTai.LuuTru, false, true, BudgetPolicy.TxRefund));
    }

    [Fact]
    public void SettlementBlocking_BlocksAcceptanceWhenUnreturnedAdvancesOrPendingItemsExist()
    {
        var unsettled = new[]
        {
            new ExpenseLedgerRow(BudgetPolicy.TxAdvance, BudgetPolicy.ExpenseDisbursed, 1_000_000m, 1_000_000m),
        };
        Assert.NotEmpty(BudgetPolicy.GetSettlementBlockingReasons(true, false, unsettled));
        Assert.Empty(BudgetPolicy.GetSettlementBlockingReasons(false, false, unsettled));

        var settled = new[]
        {
            new ExpenseLedgerRow(BudgetPolicy.TxAdvance, BudgetPolicy.ExpenseDisbursed, 1_000_000m, 1_000_000m),
            new ExpenseLedgerRow(BudgetPolicy.TxRefund, BudgetPolicy.ExpenseDisbursed, 1_000_000m, 1_000_000m),
        };
        Assert.Empty(BudgetPolicy.GetSettlementBlockingReasons(true, false, settled));
        Assert.NotEmpty(BudgetPolicy.GetSettlementBlockingReasons(true, true, settled));
    }
}
