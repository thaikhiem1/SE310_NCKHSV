using Microsoft.Extensions.Logging.Abstractions;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Notifications;
using Xunit;

namespace NckhManagement.Api.Tests;

public sealed class NotificationSenderTests
{
    private readonly NotificationSender _sender = new(NullLogger<NotificationSender>.Instance);

    [Theory]
    [InlineData(KenhGuiThongBao.TrongHeThong)]
    [InlineData(KenhGuiThongBao.Email)]
    [InlineData(KenhGuiThongBao.ZaloZNS)]
    public async Task Sender_AcceptsRenderedContent(KenhGuiThongBao channel)
    {
        var result = await _sender.SendAsync(new ThongBao { KenhGui = channel,
            TieuDe = "Cập nhật", NoiDung = "Nội dung đã render" },
            new NguoiDung { Email = "user@example.invalid" }, CancellationToken.None);
        Assert.Equal("DaGui", result.TrangThaiGui);
        Assert.Null(result.LoiGui);
    }

    [Fact]
    public async Task EmailMock_ReportsMissingRecipientEmail()
    {
        var result = await _sender.SendAsync(new ThongBao { KenhGui = KenhGuiThongBao.Email },
            new NguoiDung { Email = "" }, CancellationToken.None);
        Assert.Equal("Loi", result.TrangThaiGui);
        Assert.NotEmpty(result.LoiGui!);
    }
}
