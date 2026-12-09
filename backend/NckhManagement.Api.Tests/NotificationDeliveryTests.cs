using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.Notifications;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Notifications;
using Xunit;

namespace NckhManagement.Api.Tests;

// Chỉ chạy trên database kiểm thử riêng đã áp dụng migration; không dùng database nhóm.
public sealed class NotificationDatabaseFactAttribute : FactAttribute
{
    public NotificationDatabaseFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NOTIFICATION_TEST_CONNECTION_STRING")))
            Skip = "Đặt NOTIFICATION_TEST_CONNECTION_STRING để chạy kiểm thử database.";
    }
}

public sealed class NotificationDeliveryTests
{
    [NotificationDatabaseFact]
    public async Task CancelAfterInsert_DoesNotLeavePendingNotification_AndRetrySucceeds()
    {
        await using var scenario = await Scenario.CreateAsync();
        using var cancellation = new CancellationTokenSource();
        await using (var db = scenario.OpenDb(new CancelAfterFirstNotificationSave(cancellation)))
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                CreateService(db).SendAsync(scenario.Request(), cancellation.Token));
        }
        await using var check = scenario.OpenDb();
        Assert.Equal(0, await check.ThongBaos.CountAsync(x => x.MaSuKien == scenario.EventKey));
        var retried = await CreateService(check).SendAsync(scenario.Request(), CancellationToken.None);
        Assert.Single(retried);
        Assert.Equal("DaGui", retried[0].TrangThaiGui);
        Assert.Equal(1, await check.ThongBaos.CountAsync(x => x.MaSuKien == scenario.EventKey));
    }

    [NotificationDatabaseFact]
    public async Task ExistingPendingNotification_ResumesStoredContentWithoutRenderingNewTemplate()
    {
        await using var scenario = await Scenario.CreateAsync();
        var id = await scenario.AddPendingAsync();
        await using var db = scenario.OpenDb();
        var template = await db.MauThongBaos.SingleAsync(x => x.MaMau == scenario.TemplateId);
        template.NoiDungMau = "Mẫu đã sửa {BienMoi}";
        template.Bat = false;
        await db.SaveChangesAsync();
        var result = await CreateService(db).SendAsync(scenario.Request(), CancellationToken.None);
        Assert.Equal(id, result[0].MaThongBao);
        Assert.True(result[0].DaTonTai);
        Assert.Equal("DaGui", result[0].TrangThaiGui);
        var saved = await db.ThongBaos.AsNoTracking().SingleAsync(x => x.MaThongBao == id);
        Assert.Equal("Nội dung đã lưu trước đó", saved.NoiDung);
    }

    [NotificationDatabaseFact]
    public async Task ConcurrentRetries_ResumePendingNotificationOnlyOnce()
    {
        await using var scenario = await Scenario.CreateAsync();
        var id = await scenario.AddPendingAsync();
        var logger = new CountingLogger();
        var tasks = Enumerable.Range(0, 4).Select(async _ =>
        {
            await using var db = scenario.OpenDb();
            return await CreateService(db, logger).SendAsync(scenario.Request(), CancellationToken.None);
        });
        var results = await Task.WhenAll(tasks);
        Assert.All(results, x => Assert.Equal(id, x[0].MaThongBao));
        Assert.All(results, x => Assert.Equal("DaGui", x[0].TrangThaiGui));
        Assert.Equal(1, logger.Count);
        await using var check = scenario.OpenDb();
        Assert.Equal(1, await check.ThongBaos.CountAsync(x => x.MaSuKien == scenario.EventKey));
    }

    [NotificationDatabaseFact]
    public async Task FiftyCustomVariables_CanBeSavedPreviewedAndSentWithoutExtraRecipientVariable()
    {
        await using var scenario = await Scenario.CreateAsync();
        await using var db = scenario.OpenDb();
        var service = CreateService(db);
        var values = Enumerable.Range(1, 50).ToDictionary(x => $"Bien{x}", x => x.ToString());
        var body = string.Join(" ", values.Keys.Select(x => $"{{{x}}}"));
        await service.SaveTemplateAsync(scenario.TemplateId, new NotificationTemplateRequest
        {
            LoaiThongBao = scenario.TemplateType, KenhGui = KenhGuiThongBao.TrongHeThong,
            TieuDeMau = "Thông báo", NoiDungMau = body, Bat = true,
        }, scenario.UserId, CancellationToken.None);
        var preview = await service.PreviewAsync(scenario.TemplateId,
            new RenderNotificationRequest { Bien = values }, CancellationToken.None);
        var request = scenario.Request();
        request.Bien = values;
        var result = await service.SendAsync(request, CancellationToken.None);
        var saved = await db.ThongBaos.AsNoTracking().SingleAsync(x => x.MaThongBao == result[0].MaThongBao);
        Assert.Equal(preview.NoiDung, saved.NoiDung);
        Assert.Equal("DaGui", result[0].TrangThaiGui);
    }

    private static NotificationService CreateService(AppDbContext db, ILogger<NotificationSender>? logger = null) =>
        new(db, new NotificationTemplateRenderer(), new NotificationSender(logger ?? NullLogger<NotificationSender>.Instance));

    private sealed class CancelAfterFirstNotificationSave(CancellationTokenSource cancellation) : SaveChangesInterceptor
    {
        private bool _cancelled;
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
            CancellationToken cancellationToken = default)
        {
            if (!_cancelled && eventData.Context!.ChangeTracker.Entries<ThongBao>().Any())
            {
                _cancelled = true;
                cancellation.Cancel();
            }
            return ValueTask.FromResult(result);
        }
    }

    private sealed class CountingLogger : ILogger<NotificationSender>
    {
        private int _count;
        public int Count => _count;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Interlocked.Increment(ref _count);
    }

    private sealed class Scenario : IAsyncDisposable
    {
        public int UserId { get; private set; }
        public int TemplateId { get; private set; }
        public string EventKey { get; } = "regression:" + Guid.NewGuid().ToString("N");
        public string TemplateType { get; } = "TEST_" + Guid.NewGuid().ToString("N")[..16];

        public AppDbContext OpenDb(IInterceptor? interceptor = null)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(Environment.GetEnvironmentVariable("NOTIFICATION_TEST_CONNECTION_STRING"));
            if (interceptor is not null) options.AddInterceptors(interceptor);
            return new AppDbContext(options.Options);
        }

        public static async Task<Scenario> CreateAsync()
        {
            var scenario = new Scenario();
            await using var db = scenario.OpenDb();
            var user = new NguoiDung
            {
                MaSo = scenario.TemplateType, HoTen = "Người nhận kiểm thử", Email = scenario.TemplateType + "@example.invalid",
                PasswordHash = "TEST_ONLY", VaiTroHeThong = VaiTroHeThong.Admin, NgayTao = DateTimeOffset.UtcNow,
            };
            db.NguoiDungs.Add(user);
            await db.SaveChangesAsync();
            scenario.UserId = user.MaNguoiDung;
            var template = new MauThongBao
            {
                LoaiThongBao = scenario.TemplateType, KenhGui = KenhGuiThongBao.TrongHeThong,
                TieuDeMau = "Thông báo", NoiDungMau = "Nội dung mới", Bat = true,
                MaNguoiCapNhat = scenario.UserId, NgayCapNhat = DateTimeOffset.UtcNow,
            };
            db.MauThongBaos.Add(template);
            await db.SaveChangesAsync();
            scenario.TemplateId = template.MaMau;
            return scenario;
        }

        public SendNotificationRequest Request() => new()
        {
            MaMau = TemplateId, MaNguoiNhan = new() { UserId }, MaSuKien = EventKey,
        };

        public async Task<long> AddPendingAsync()
        {
            await using var db = OpenDb();
            var item = new ThongBao
            {
                MaNguoiDung = UserId, MaMau = TemplateId, MaSuKien = EventKey, LoaiThongBao = TemplateType,
                KenhGui = KenhGuiThongBao.TrongHeThong, TieuDe = "Đã lưu", NoiDung = "Nội dung đã lưu trước đó",
                NgayTao = DateTimeOffset.UtcNow, TrangThaiGui = TrangThaiGuiThongBao.ChoGui,
            };
            db.ThongBaos.Add(item);
            await db.SaveChangesAsync();
            return item.MaThongBao;
        }

        public async ValueTask DisposeAsync()
        {
            await using var db = OpenDb();
            await db.ThongBaos.Where(x => x.MaNguoiDung == UserId).ExecuteDeleteAsync();
            await db.MauThongBaos.Where(x => x.MaMau == TemplateId).ExecuteDeleteAsync();
            await db.NguoiDungs.Where(x => x.MaNguoiDung == UserId).ExecuteDeleteAsync();
        }
    }
}
