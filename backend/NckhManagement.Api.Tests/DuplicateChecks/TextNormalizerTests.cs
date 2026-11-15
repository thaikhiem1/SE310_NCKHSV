using NckhManagement.Api.Services.DuplicateChecks;
using Xunit;

namespace NckhManagement.Api.Tests.DuplicateChecks;

public sealed class TextNormalizerTests
{
    private static readonly IReadOnlySet<string> Stop = new DuplicateCheckOptions().EffectiveStopWords();

    [Fact]
    public void Tokenize_LowercasesRemovesDiacriticsAndStopWords()
    {
        var tokens = TextNormalizer.Tokenize("Hệ thống Quản lý Thư viện Số", Stop);

        Assert.Equal(["quan", "ly", "thu", "vien", "so"], tokens);
    }

    [Fact]
    public void Tokenize_MatchesStopWordsBeforeStrippingDiacritics()
    {
        // "tại" là từ dừng nhưng "tài" thì không; bỏ dấu trước khi lọc sẽ làm mất "tài liệu".
        var tokens = TextNormalizer.Tokenize("tài liệu tại thư viện", Stop);

        Assert.Equal(["tai", "lieu", "thu", "vien"], tokens);
    }

    [Fact]
    public void Tokenize_DropsPunctuationAndKeepsDigits()
    {
        var tokens = TextNormalizer.Tokenize("Mô hình 3D, v2! (thử nghiệm)", Stop);

        Assert.Equal(["mo", "hinh", "3d", "v2", "thu", "nghiem"], tokens);
    }

    [Fact]
    public void Tokenize_HandlesLetterDWithStroke()
    {
        var tokens = TextNormalizer.Tokenize("Đề tài Đại học", Stop);

        Assert.Equal(["de", "tai", "dai", "hoc"], tokens);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("... !!!")]
    public void Tokenize_ReturnsEmptyForBlankOrPunctuationOnly(string? text)
    {
        Assert.Empty(TextNormalizer.Tokenize(text, Stop));
    }

    [Fact]
    public void Tokenize_StopWordsAreConfigurable()
    {
        var options = new DuplicateCheckOptions { StopWords = ["thư"] };

        var tokens = TextNormalizer.Tokenize("thư viện hệ thống", options.EffectiveStopWords());

        Assert.Equal(["vien", "he", "thong"], tokens);
    }

    [Theory]
    [InlineData("Đường", "Duong")]
    [InlineData("ứng dụng", "ung dung")]
    [InlineData("abc", "abc")]
    public void RemoveDiacritics_ConvertsVietnameseToAscii(string input, string expected)
    {
        Assert.Equal(expected, TextNormalizer.RemoveDiacritics(input));
    }
}
