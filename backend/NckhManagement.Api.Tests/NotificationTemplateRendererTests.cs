using NckhManagement.Api.Services.Notifications;
using Xunit;

namespace NckhManagement.Api.Tests;

public sealed class NotificationTemplateRendererTests
{
    private readonly NotificationTemplateRenderer _renderer = new();

    [Fact]
    public void Render_ReplacesRepeatedVariablesAndPreservesVietnamese()
    {
        var result = _renderer.Render("Đề tài {TenDeTai}", "{TenDeTai}: chào {TenNguoiNhan}",
            new Dictionary<string, string> { ["TenDeTai"] = "NCKH", ["TenNguoiNhan"] = "Lê Thịnh" });
        Assert.Equal("Đề tài NCKH", result.TieuDe);
        Assert.Equal("NCKH: chào Lê Thịnh", result.NoiDung);
    }

    [Fact]
    public void Render_ReportsMissingVariables()
    {
        var ex = Assert.Throws<NotificationException>(() => _renderer.Render("{TenDeTai}", "Nội dung", new Dictionary<string, string>()));
        Assert.Equal(400, ex.StatusCode);
        Assert.Contains("TenDeTai", ex.Message);
    }

    [Fact]
    public void Render_DoesNotInterpretVariableValuesAsAnotherTemplate()
    {
        var result = _renderer.Render("{A}", "{B}", new Dictionary<string, string> { ["A"] = "{B}", ["B"] = "<script>alert(1)</script>" });
        Assert.Equal("{B}", result.TieuDe);
        Assert.Equal("<script>alert(1)</script>", result.NoiDung);
    }

    [Theory]
    [InlineData("{Khong dong")]
    [InlineData("TenBien}")]
    [InlineData("{{TenDeTai}}")]
    [InlineData("{Ten De Tai}")]
    [InlineData("{1TenBien}")]
    public void Validate_RejectsMalformedPlaceholders(string title) =>
        Assert.Throws<NotificationException>(() => _renderer.Validate(title, "Nội dung"));

    [Fact]
    public void Render_RejectsExpandedTitleLongerThanDatabaseLimit() =>
        Assert.Throws<NotificationException>(() => _renderer.Render("{A}", "Nội dung",
            new Dictionary<string, string> { ["A"] = new string('a', 251) }));

    [Fact]
    public void GetVariables_ReturnsDistinctNamesAcrossTitleAndBody() =>
        Assert.Equal(new[] { "A", "B" }, _renderer.GetVariables("{B}", "{A} {B}"));

    [Fact]
    public void Validate_DoesNotJoinPlaceholderAcrossTitleAndBody() =>
        Assert.Throws<NotificationException>(() => _renderer.Validate("Thông báo {Ten", "DeTai}"));

    [Fact]
    public void Validate_RejectsMoreThanFiftyDistinctVariables()
    {
        var body = string.Join(" ", Enumerable.Range(1, 51).Select(x => $"{{Bien{x}}}"));
        var ex = Assert.Throws<NotificationException>(() => _renderer.Validate("Thông báo", body));
        Assert.Contains("50", ex.Message);
    }

    [Fact]
    public void Render_AcceptsFiftyCustomVariablesWithoutRecipientName()
    {
        var values = Enumerable.Range(1, 50).ToDictionary(x => $"Bien{x}", x => $"Giá trị {x}");
        var body = string.Join(" ", values.Keys.Select(x => $"{{{x}}}"));
        var result = _renderer.Render("Thông báo", body, values);
        Assert.Contains("Giá trị 50", result.NoiDung);
    }

    [Fact]
    public void Render_CountsRecipientNameWithinFiftyVariableLimit()
    {
        var values = Enumerable.Range(1, 49).ToDictionary(x => $"Bien{x}", x => x.ToString());
        values["TenNguoiNhan"] = "Lê Thịnh";
        var body = string.Join(" ", values.Keys.Select(x => $"{{{x}}}"));
        Assert.Contains("Lê Thịnh", _renderer.Render("Thông báo", body, values).NoiDung);
    }

    [Fact]
    public void Validate_CountsRepeatedVariablesOnlyOnce()
    {
        _renderer.Validate("{A}", string.Concat(Enumerable.Repeat("{A} ", 100)));
        Assert.Single(_renderer.GetVariables("{A}", "{A} {A}"));
    }
}
