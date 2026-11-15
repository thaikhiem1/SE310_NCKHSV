using NckhManagement.Api.Services.DuplicateChecks;
using Xunit;

namespace NckhManagement.Api.Tests.DuplicateChecks;

public sealed class SimilarityCalculatorTests
{
    private static readonly DuplicateCheckOptions Options = new();

    [Fact]
    public void TitleSimilarity_IsOneForIdenticalTitles()
    {
        string[] title = ["quan", "ly", "thu", "vien", "so"];

        Assert.Equal(1.0, SimilarityCalculator.TitleSimilarity(title, title));
    }

    [Fact]
    public void TitleSimilarity_IsZeroForDisjointTitles()
    {
        string[] a = ["quan", "ly", "thu", "vien"];
        string[] b = ["nhan", "dang", "chu", "viet"];

        Assert.Equal(0.0, SimilarityCalculator.TitleSimilarity(a, b));
    }

    [Fact]
    public void TitleSimilarity_IsZeroWhenBothEmpty()
    {
        Assert.Equal(0.0, SimilarityCalculator.TitleSimilarity([], []));
    }

    [Fact]
    public void TitleSimilarity_UsesSingleWordsWhenATitleHasUnderThreeWords()
    {
        // Nếu một bên có dưới 3 từ thì cả hai dùng từ đơn, nên "thu vien" so với "quan ly thu vien" có giao.
        var score = SimilarityCalculator.TitleSimilarity(["thu", "vien"], ["quan", "ly", "thu", "vien"]);

        Assert.Equal(0.5, score);
    }

    [Fact]
    public void TitleSimilarity_IsSensitiveToWordOrder()
    {
        string[] a = ["he", "quan", "ly", "sach"];
        string[] b = ["sach", "ly", "quan", "he"];

        var score = SimilarityCalculator.TitleSimilarity(a, b);

        Assert.True(score < 1.0);
    }

    [Fact]
    public void ContentSimilarities_IsHighForNearIdenticalAndZeroForDisjoint()
    {
        string[] query = ["quan", "ly", "muon", "tra", "sach", "tai", "lieu"];
        string[] same = ["quan", "ly", "muon", "tra", "sach", "tai", "lieu"];
        string[] different = ["nhan", "dang", "chu", "viet", "mang", "no", "ron"];

        var scores = SimilarityCalculator.ContentSimilarities(query, [same, different]);

        Assert.True(scores[0] > 0.99);
        Assert.Equal(0.0, scores[1]);
    }

    [Fact]
    public void ContentSimilarities_IsZeroForEmptyCandidate()
    {
        var scores = SimilarityCalculator.ContentSimilarities(["quan", "ly"], [[]]);

        Assert.Equal(0.0, scores[0]);
    }

    [Fact]
    public void Combine_UsesOnlyTitleWhenContentIsMissing()
    {
        Assert.Equal(40.0, SimilarityCalculator.Combine(0.4, null, Options));
    }

    [Fact]
    public void Combine_AppliesWeights()
    {
        // 0,4 × 50 + 0,6 × 100 = 80
        Assert.Equal(80.0, SimilarityCalculator.Combine(0.5, 1.0, Options));
    }

    [Fact]
    public void Combine_RaisesToTitleWhenTitleIsAlmostIdentical()
    {
        // Tên giống 100% thì tỷ lệ chung không thấp hơn 100 dù nội dung khác hẳn.
        Assert.Equal(100.0, SimilarityCalculator.Combine(1.0, 0.0, Options));
    }

    [Fact]
    public void Combine_DoesNotRaiseWhenTitleIsBelowExactThreshold()
    {
        // Tên 90% không đủ để kích hoạt quy tắc nâng: 0,4 × 90 = 36.
        Assert.Equal(36.0, SimilarityCalculator.Combine(0.9, 0.0, Options));
    }

    [Fact]
    public void Combine_RoundsToTwoDecimals()
    {
        var score = SimilarityCalculator.Combine(1.0 / 3, 1.0 / 3, Options);

        Assert.Equal(33.33, score);
    }
}
