using System.Security.Claims;
using System.Net;

namespace NckhManagement.Api.Services.Notifications;

public static class NotificationFeatureExtensions
{
    public static IServiceCollection AddNotificationFeature(this IServiceCollection services)
    {
        services.AddSingleton<NotificationTemplateRenderer>();
        services.AddScoped<NotificationSender>();
        services.AddScoped<NotificationService>();
        return services;
    }

    public static IApplicationBuilder UseNotificationFeature(this IApplicationBuilder app)
    {
        return app.Use(async (http, next) =>
        {
            try
            {
                var env = http.RequestServices.GetRequiredService<IHostEnvironment>();
                var config = http.RequestServices.GetRequiredService<IConfiguration>();
                // Chỉ thử trên localhost. Kế thừa principal thật từ UC01–03; có thể
                // chọn tài khoản demo khi đang dùng adapter RegistrationLocal của nhánh đợt.
                var address = http.Connection.RemoteIpAddress;
                var local = address is not null && (IPAddress.IsLoopback(address) ||
                    address.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(address.MapToIPv4()));
                var allowedOrigins = (config["CORS_ALLOWED_ORIGINS"] ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var origin = http.Request.Headers.Origin.ToString();
                if (env.IsDevelopment() && config.GetValue<bool>("Notifications:EnableDevelopmentIdentity") &&
                    local && (string.IsNullOrEmpty(origin) || allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)) &&
                    http.Request.Path.StartsWithSegments("/api/v1/notifications") &&
                    (http.User.Identity?.IsAuthenticated != true || http.User.Identity.AuthenticationType == "RegistrationLocal") &&
                    int.TryParse(http.Request.Headers["X-Dev-User-Id"].ToString(), out var userId))
                {
                    http.User = new ClaimsPrincipal(new ClaimsIdentity(
                        new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "NotificationDevelopment"));
                }
                await next();
            }
            catch (NotificationException ex) when (!http.Response.HasStarted)
            {
                http.Response.StatusCode = ex.StatusCode;
                await http.Response.WriteAsJsonAsync(new { message = ex.Message });
            }
        });
    }
}
