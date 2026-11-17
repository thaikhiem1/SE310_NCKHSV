using NckhManagement.Api.Services.Midterm;
using Xunit;

namespace NckhManagement.Api.Tests.Midterm;

public sealed class MidtermPolicyTests
{
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04, 0, 0];

    [Theory]
    [InlineData(false, false, null, "ChuaNop")]
    [InlineData(true, false, null, "ChoDuyet")]
    [InlineData(true, true, "YeuCauSua", "CanSua")]
    [InlineData(true, true, "Duyet", "DaDuyet")]
    public void StatusFollowsSubmissionsAndLatestReview(bool has, bool reviewed, string? result, string expected) =>
        Assert.Equal(expected, MidtermPolicy.Status(has, reviewed, result));

    [Theory]
    [InlineData("Duyet", true)]
    [InlineData("YeuCauSua", true)]
    [InlineData("KhongDat", false)]
    [InlineData(null, false)]
    public void OnlyApproveOrReviseAreValidResults(string? result, bool expected) =>
        Assert.Equal(expected, MidtermPolicy.IsValidResult(result));

    [Fact]
    public void OnlyRevisionNeedsAComment()
    {
        Assert.True(MidtermPolicy.ReviewNeedsComment("YeuCauSua"));
        Assert.False(MidtermPolicy.ReviewNeedsComment("Duyet"));
    }

    [Theory]
    [InlineData("DangThucHien", false, true, "ChuaNop", 0, 1, true)]
    [InlineData("DangThucHien", false, true, "CanSua", 1, 1, true)]
    [InlineData("DangThucHien", false, true, "CanSua", 2, 1, false)] // hết lượt: 1 lần đầu + 1 lần nộp lại
    [InlineData("DangThucHien", false, true, "ChoDuyet", 1, 3, false)]
    [InlineData("DangThucHien", false, true, "DaDuyet", 1, 3, false)]
    [InlineData("DangThucHien", false, false, "ChuaNop", 0, 1, false)] // đợt không bật giữa kỳ
    [InlineData("ChoXacNhanThucHien", false, true, "ChuaNop", 0, 1, false)]
    [InlineData("DangThucHien", true, true, "ChuaNop", 0, 1, false)]
    public void SubmissionRules(string topic, bool cancelled, bool enabled, string status, int count, int max, bool expected) =>
        Assert.Equal(expected, MidtermPolicy.CanSubmit(topic, cancelled, enabled, status, count, max).Allowed);

    [Fact]
    public void ZeroResubmissionsMeansExactlyOneSubmission()
    {
        Assert.True(MidtermPolicy.CanSubmit("DangThucHien", false, true, "ChuaNop", 0, 0).Allowed);
        Assert.False(MidtermPolicy.CanSubmit("DangThucHien", false, true, "CanSua", 1, 0).Allowed);
    }

    [Theory]
    [InlineData("ChoDuyet", true)]
    [InlineData("CanSua", false)]
    [InlineData("DaDuyet", false)]
    [InlineData("ChuaNop", false)]
    public void ReviewOnlyWhilePending(string status, bool expected) =>
        Assert.Equal(expected, MidtermPolicy.CanReview(status).Allowed);

    // ----- Zip -----

    [Fact]
    public void ZipWithinLimitAndRealContentIsAccepted() =>
        Assert.True(MidtermPolicy.ValidateZip("source.zip", 10 * 1024 * 1024, Zip, out _));

    [Fact]
    public void ZipUpperCaseExtensionAndExactLimitAreAccepted() =>
        Assert.True(MidtermPolicy.ValidateZip("CODE.ZIP", MidtermPolicy.MaxZipBytes, Zip, out _));

    [Theory]
    [InlineData("source.rar", 100, "Source code chỉ nhận file .zip.")]
    [InlineData("source.zip", 0, "File source code rỗng.")]
    [InlineData("source", 100, "Source code chỉ nhận file .zip.")]
    public void ZipRejectsBadNameOrEmpty(string name, long length, string message)
    {
        Assert.False(MidtermPolicy.ValidateZip(name, length, Zip, out var error));
        Assert.Equal(message, error);
    }

    [Fact]
    public void ZipOver50MbIsRejected()
    {
        Assert.False(MidtermPolicy.ValidateZip("a.zip", MidtermPolicy.MaxZipBytes + 1, Zip, out var error));
        Assert.Contains("50 MB", error);
    }

    [Fact]
    public void ZipWithWrongContentIsRejected()
    {
        Assert.False(MidtermPolicy.ValidateZip("a.zip", 100, "%PDF-1.7"u8, out var error));
        Assert.Contains("không phải file zip", error);
    }

    // ----- Liên kết -----

    [Theory]
    [InlineData("https://github.com/nhom1/de-tai", "https://github.com/nhom1/de-tai")]
    [InlineData("  https://drive.google.com/drive/folders/abc123?usp=sharing  ", "https://drive.google.com/drive/folders/abc123?usp=sharing")]
    [InlineData("https://gitlab.com/a/b.git", "https://gitlab.com/a/b.git")]
    public void PublicHttpsLinksAreAccepted(string input, string expected)
    {
        Assert.True(MidtermPolicy.ValidateLink(input, out var normalized, out var error), error);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("http://github.com/a/b")]
    [InlineData("ftp://github.com/a")]
    [InlineData("javascript:alert(1)")]
    [InlineData("//github.com/a")]
    [InlineData("github.com/a/b")]
    [InlineData("https://user:pass@github.com/a")]
    [InlineData("https://github.com:8443/a")]
    [InlineData("https://127.0.0.1/a")]
    [InlineData("https://192.168.1.10/a")]
    [InlineData("https://[::1]/a")]
    [InlineData("https://localhost/a")]
    [InlineData("https://intranet/a")]
    [InlineData("https://server.local/a")]
    [InlineData("https://db.internal/a")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void UnsafeOrMalformedLinksAreRejected(string? input) =>
        Assert.False(MidtermPolicy.ValidateLink(input, out _, out _));

    [Fact]
    public void OverlongLinkIsRejected() =>
        Assert.False(MidtermPolicy.ValidateLink("https://github.com/" + new string('a', 600), out _, out _));

    [Fact]
    public void SafeNameDropsPathAndTrimsLength()
    {
        Assert.Equal("bao-cao.docx", MidtermPolicy.SafeName(@"C:\tmp\..\bao-cao.docx", "x"));
        Assert.Equal("fallback", MidtermPolicy.SafeName("   ", "fallback"));
        Assert.Equal(150, MidtermPolicy.SafeName(new string('a', 400) + ".zip", "x").Length);
    }
}
