using NckhManagement.Api.Services.Outlines;
using Xunit;

namespace NckhManagement.Api.Tests.Outlines;

public sealed class OutlineFilePolicyTests
{
    private static readonly byte[] Pdf = "%PDF-1.7 abc"u8.ToArray();
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04, 0, 0, 0, 0];

    [Fact]
    public void Pdf_with_pdf_content_is_accepted()
    {
        Assert.Equal(OutlineFileKind.Pdf, OutlineFilePolicy.Validate("decuong.pdf", 1000, Pdf, out var error));
        Assert.Null(error);
    }

    [Fact]
    public void Docx_with_zip_content_is_accepted_case_insensitive()
    {
        Assert.Equal(OutlineFileKind.Docx, OutlineFilePolicy.Validate("De Cuong.DOCX", 1000, Zip, out _));
    }

    [Theory]
    [InlineData("decuong.doc")]
    [InlineData("decuong.exe")]
    [InlineData("decuong")]
    [InlineData(null)]
    public void Other_extensions_are_rejected(string? name)
    {
        Assert.Null(OutlineFilePolicy.Validate(name, 1000, Pdf, out var error));
        Assert.NotNull(error);
    }

    [Fact]
    public void Pdf_extension_with_zip_content_is_rejected()
    {
        Assert.Null(OutlineFilePolicy.Validate("a.pdf", 1000, Zip, out var error));
        Assert.Contains("không khớp", error);
    }

    [Fact]
    public void Docx_extension_with_pdf_content_is_rejected()
    {
        Assert.Null(OutlineFilePolicy.Validate("a.docx", 1000, Pdf, out _));
    }

    [Fact]
    public void Empty_file_is_rejected()
    {
        Assert.Null(OutlineFilePolicy.Validate("a.pdf", 0, [], out _));
    }

    [Fact]
    public void Size_limit_is_20_mb()
    {
        Assert.NotNull(OutlineFilePolicy.Validate("a.pdf", OutlineFilePolicy.MaxBytes, Pdf, out _));
        Assert.Null(OutlineFilePolicy.Validate("a.pdf", OutlineFilePolicy.MaxBytes + 1, Pdf, out var error));
        Assert.Contains("20 MB", error);
    }

    [Fact]
    public void Safe_name_drops_path_and_limits_length()
    {
        Assert.Equal("de.pdf", OutlineFilePolicy.SafeName("C:\\x\\y\\de.pdf"));
        Assert.Equal("de.pdf", OutlineFilePolicy.SafeName("../../de.pdf"));
        Assert.Equal("decuong", OutlineFilePolicy.SafeName(null));
        Assert.True(OutlineFilePolicy.SafeName(new string('a', 400) + ".pdf").Length <= 150);
    }
}
