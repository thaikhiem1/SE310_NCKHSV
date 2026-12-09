using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NckhManagement.Api.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace NckhManagement.Api.Security;

public static class AuthenticationExtensions
{
    public const string SchemeName = "NckhAuth";
    private const int MinimumSigningKeyBytes = 32;

    public static IServiceCollection AddNckhAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Issuer) &&
                                  !string.IsNullOrWhiteSpace(settings.Audience) &&
                                  settings.AccessTokenMinutes > 0,
                "Jwt:Issuer, Jwt:Audience và Jwt:AccessTokenMinutes là bắt buộc.")
            .Validate(settings => string.IsNullOrEmpty(settings.SigningKey)
                    ? environment.IsDevelopment()
                    : Encoding.UTF8.GetByteCount(settings.SigningKey) >= MinimumSigningKeyBytes,
                "Jwt:SigningKey (biến môi trường Jwt__SigningKey) là bắt buộc ngoài Development và phải có ít nhất 32 byte.")
            .ValidateOnStart();

        // Development without a configured key gets a random per-process key, so tokens
        // are invalidated on restart. Other environments must configure the key explicitly.
        services.PostConfigure<JwtSettings>(settings =>
        {
            if (string.IsNullOrWhiteSpace(settings.SigningKey) && environment.IsDevelopment())
                settings.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        });

        services.AddSingleton<JwtTokenService>();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtTokenService>((options, tokens) =>
            {
                options.TokenValidationParameters = tokens.CreateValidationParameters();
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = JwtSessionValidator.ValidateAsync
                };
            });

        services.AddAuthentication(options => options.DefaultScheme = SchemeName)
            .AddPolicyScheme(SchemeName, SchemeName, options =>
                options.ForwardDefaultSelector = context =>
                {
                    // Never treat missing Bearer credentials as Admin for unrelated modules.
                    // The local adapter exists solely for the UC04 Registration test workflow.
                    if (context.Request.Headers.Authorization.ToString()
                        .StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                        return JwtBearerDefaults.AuthenticationScheme;

                    return context.Request.Path.StartsWithSegments("/api/registrations")
                        ? LocalAdminAuthenticationHandler.AuthenticationSchemeName
                        : JwtBearerDefaults.AuthenticationScheme;
                })
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, _ => { })
            // Local-only development adapter; it returns NoResult outside Development.
            .AddScheme<AuthenticationSchemeOptions, LocalAdminAuthenticationHandler>(
                LocalAdminAuthenticationHandler.AuthenticationSchemeName, _ => { });

        services.AddAuthorization(options =>
        {
            // Secure by default: endpoints must opt out with [AllowAnonymous].
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }
}

internal static class JwtSessionValidator
{
    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var ct = context.HttpContext.RequestAborted;

        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(principal.FindFirstValue(JwtTokenService.SessionClaimName), out var sessionId))
        {
            context.Fail("Token thiếu thông tin người dùng hoặc phiên.");
            return;
        }

        var tokenRole = principal.FindFirstValue(ClaimTypes.Role);
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

        // Read the current account state on every request so that locking/deleting
        // an account or changing its role takes effect without waiting for token expiry.
        var session = await db.PhienDangNhaps.AsNoTracking()
            .Where(s => s.MaPhien == sessionId && s.MaNguoiDung == userId)
            .Select(s => new
            {
                s.ThoiGianHetHan,
                s.ThoiGianThuHoi,
                s.NguoiDung.DaKhoa,
                s.NguoiDung.DaXoa,
                s.NguoiDung.VaiTroHeThong
            })
            .FirstOrDefaultAsync(ct);

        if (session is null ||
            session.ThoiGianThuHoi is not null ||
            session.ThoiGianHetHan <= DateTimeOffset.UtcNow ||
            session.DaKhoa ||
            session.DaXoa ||
            !string.Equals(session.VaiTroHeThong.ToString(), tokenRole, StringComparison.Ordinal))
        {
            context.Fail("Phiên đăng nhập không còn hiệu lực.");
        }
    }
}
