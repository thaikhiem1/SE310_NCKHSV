using NckhManagement.Api.Services.Outlines;
using Xunit;

namespace NckhManagement.Api.Tests.Outlines;

public sealed class OutlineLinkPolicyTests
{
    [Theory]
    [InlineData("https://drive.google.com/file/d/abc/view")]
    [InlineData("https://docs.google.com/document/d/abc/edit")]
    [InlineData("https://github.com/example/research")]
    [InlineData("https://gitlab.com/example/project")]
    [InlineData("https://bitbucket.org/example/project")]
    public void AcceptsAllowedHttpsDocumentOrRepositoryUrls(string url)
    {
        var result = OutlineLinkPolicy.Validate(url, out var error);
        Assert.Equal(url, result);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("http://drive.google.com/file/d/abc/view")]
    [InlineData("https://github.com.evil.test/anything")]
    [InlineData("https://evil.test/?next=https://drive.google.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///etc/passwd")]
    [InlineData("https://github.com:444/example/repo")]
    [InlineData("https://user:password@github.com/example/repo")]
    [InlineData(" ")]
    public void RejectsUntrustedOrInvalidUrls(string url)
    {
        Assert.Null(OutlineLinkPolicy.Validate(url, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void RejectsUrlsExceedingColumnLimit()
    {
        var url = "https://github.com/" + new string('a', 1050);
        Assert.Null(OutlineLinkPolicy.Validate(url, out _));
    }
}
