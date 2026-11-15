using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Services.DuplicateChecks;
using Xunit;

namespace NckhManagement.Api.Tests.DuplicateChecks;

public sealed class DuplicateScorerTests
{
    private static readonly DuplicateCheckOptions Options = new();

    private static readonly KhoCandidate Library = new(
        1, 2, "Hệ thống quản lý thư viện số",
        "Xây dựng ứng dụng web quản lý mượn trả sách và tra cứu tài liệu điện tử.",
        "Giảm thời gian mượn trả sách và hỗ trợ tra cứu tài liệu nhanh.");

    private static DuplicateCheckInput Input(string title, string? description, string? objective) =>
        new(MaDot: 4, title, description, objective);

    [Fact]
    public void Rank_ReturnsEmptyWhenWarehouseIsEmpty()
    {
        var matches = DuplicateScorer.Rank(Input("Bất kỳ đề tài nào", "mô tả", "mục tiêu"), [], Options);

        Assert.Empty(matches);
    }

    [Fact]
    public void Rank_UnrelatedTopicScoresFarBelowWarningThreshold()
    {
        var input = Input(
            "Nhận dạng chữ viết tay tiếng Việt bằng học sâu",
            "Huấn luyện mô hình mạng nơ-ron nhận dạng chữ viết tay trên ảnh quét.",
            "Đạt độ chính xác nhận dạng trên 90 phần trăm.");

        var top = DuplicateScorer.Rank(input, [Library], Options)[0];

        Assert.True(top.TyLe < 20, $"Tỷ lệ {top.TyLe} lẽ ra phải rất thấp.");
    }

    [Fact]
    public void Rank_NearIdenticalTopicReachesBlockRange()
    {
        var input = Input(
            "Xây dựng hệ thống quản lý thư viện số",
            "Xây dựng ứng dụng web quản lý mượn trả sách và tra cứu tài liệu điện tử cho trường.",
            "Giảm thời gian mượn trả sách và hỗ trợ tra cứu tài liệu nhanh chóng.");

        var top = DuplicateScorer.Rank(input, [Library], Options)[0];

        Assert.True(top.TyLe >= 80, $"Tỷ lệ {top.TyLe} lẽ ra phải nằm trong vùng chặn.");
        Assert.Equal(100.0, top.TyLeTen);
    }

    [Fact]
    public void Rank_PartiallyOverlappingTopicLandsInWarningRange()
    {
        var input = Input(
            "Quản lý thư viện số cho trường đại học",
            "Phát triển ứng dụng web quản lý mượn trả sách trong thư viện trường đại học.",
            "Giảm thời gian mượn trả sách.");

        var top = DuplicateScorer.Rank(input, [Library], Options)[0];

        Assert.InRange(top.TyLe, 50, 80);
    }

    [Fact]
    public void Rank_SameDomainButDifferentFocusStaysBelowWarning()
    {
        var input = Input(
            "Ứng dụng di động tra cứu sách cho sinh viên thư viện trường",
            "Phát triển ứng dụng di động giúp sinh viên tra cứu sách và tài liệu trong thư viện trường.",
            "Hỗ trợ sinh viên tra cứu tài liệu nhanh và gợi ý sách liên quan.");

        var top = DuplicateScorer.Rank(input, [Library], Options)[0];

        Assert.True(top.TyLe < 50, $"Tỷ lệ {top.TyLe} không được vào vùng cảnh báo.");
    }

    [Fact]
    public void Rank_UsesTitleOnlyWhenCandidateHasNoContent()
    {
        var candidate = Library with { MoTa = null, MucTieu = null };
        var input = Input("Hệ thống quản lý thư viện số", "Mô tả bất kỳ", "Mục tiêu bất kỳ");

        var match = DuplicateScorer.Rank(input, [candidate], Options)[0];

        Assert.Null(match.TyLeNoiDung);
        Assert.Equal(match.TyLeTen, match.TyLe);
    }

    [Fact]
    public void Rank_UsesTitleOnlyWhenInputHasNoContent()
    {
        var input = Input("Hệ thống quản lý thư viện số", null, null);

        var match = DuplicateScorer.Rank(input, [Library], Options)[0];

        Assert.Null(match.TyLeNoiDung);
        Assert.Equal(100.0, match.TyLe);
    }

    [Fact]
    public void Rank_OrdersByScoreDescendingThenByTopicId()
    {
        var unrelated = new KhoCandidate(
            9, 2, "Nhận dạng chữ viết tay", "Mạng nơ-ron nhận dạng chữ viết tay.", "Độ chính xác cao.");
        var input = Input("Hệ thống quản lý thư viện số", "Quản lý mượn trả sách.", "Giảm thời gian mượn trả.");

        var matches = DuplicateScorer.Rank(input, [unrelated, Library], Options);

        Assert.Equal([1, 9], matches.Select(m => m.MaDeTai));
        Assert.True(matches[0].TyLe >= matches[1].TyLe);
    }

    [Fact]
    public void Rank_CopiesCandidateIdentityIntoMatch()
    {
        var input = Input("Hệ thống quản lý thư viện số", "Quản lý mượn trả sách.", "Giảm thời gian mượn trả.");

        var match = DuplicateScorer.Rank(input, [Library], Options)[0];

        Assert.Equal(Library.MaDeTai, match.MaDeTai);
        Assert.Equal(Library.TenDeTai, match.TenDeTai);
        Assert.Equal(Library.MaDot, match.MaDot);
    }

    [Fact]
    public void DefaultExcludedStatuses_RemoveFinishedTopicsFromTheParallelWarehouse()
    {
        // Kho chỉ gồm đề tài đang chạy song song: đề tài đã hoàn tất, bị từ chối, hủy hoặc không đạt thì bị loại.
        var excluded = new DuplicateCheckOptions().EffectiveExcludedStatuses;

        foreach (var finished in new[] { "HoanTat", "BiTuChoi", "DaHuy", "KhongDatNghiemThu", "DeCuongKhongDat" })
            Assert.Contains(finished, excluded);
        foreach (var running in new[] { "GVDang", "ChoGVHD", "ChoKhoa", "ChoNopDeCuong", "DangThucHien" })
            Assert.DoesNotContain(running, excluded);
    }
}
