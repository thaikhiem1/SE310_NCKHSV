using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using NckhManagement.Api.Data;
using NckhManagement.Api.Helpers;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Security;

/// <summary>
/// Local-only development adapter until the team's SSO is implemented.
/// Never accepts a role from the browser; every authenticated principal has a
/// corresponding active Admin row so creator and audit foreign keys remain valid.
/// </summary>
public sealed class LocalAdminAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string AuthenticationSchemeName = "RegistrationLocal";
    private const string BootstrapCode = "LOCAL-REGISTRATION-ADMIN";
    private const string BootstrapEmail = "registration-admin@localhost.invalid";
    private const string FailureCodeKey = "RegistrationLocalAuthFailureCode";

    // Prevent duplicate inserts from parallel local requests. PostgreSQL unique
    // constraints provide a second layer of protection across API processes.
    private static readonly SemaphoreSlim BootstrapLock = new(1, 1);

    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public LocalAdminAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        AppDbContext db,
        IConfiguration configuration,
        IHostEnvironment environment) : base(options, logger, encoder)
    {
        _db = db;
        _configuration = configuration;
        _environment = environment;
    }

    private static bool IsLoopback(IPAddress? address) => address is not null &&
        (IPAddress.IsLoopback(address) ||
         (address.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(address.MapToIPv4())));

    public static string? GetBootstrapBlockReason(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment()) return "NOT_DEVELOPMENT";
        if (!string.Equals(configuration["REGISTRATION_DEV_SEED_ADMIN"], "true", StringComparison.OrdinalIgnoreCase))
            return "SEED_DISABLED";
        if (string.Equals(configuration["REGISTRATION_DEV_AUTO_ADMIN"], "false", StringComparison.OrdinalIgnoreCase))
            return "AUTO_ADMIN_DISABLED";

        // Do not provision an Admin for a publicly bound API or nonlocal database.
        var bind = configuration["urls"] ?? configuration["ASPNETCORE_URLS"];
        if (string.IsNullOrWhiteSpace(bind) || !bind.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .All(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                    (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                     (IPAddress.TryParse(uri.Host, out var ip) && IPAddress.IsLoopback(ip)))))
            return "API_BINDING_NOT_LOOPBACK";

        try
        {
            var dbHost = new NpgsqlConnectionStringBuilder(ConnectionStringBuilder.Resolve(configuration)).Host;
            if (dbHost.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                (IPAddress.TryParse(dbHost, out var dbIp) && IPAddress.IsLoopback(dbIp)))
                return null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException)
        {
            return "DATABASE_CONFIGURATION_INVALID";
        }
        return "DATABASE_NOT_LOOPBACK";
    }

    private AuthenticateResult Reject(string code, string message)
    {
        Context.Items[FailureCodeKey] = code;
        Logger.LogWarning("Registration local authentication rejected: {Code}", code);
        return AuthenticateResult.Fail(message);
    }

    private Task<AdminIdentity?> FindActiveAdminAsync(int? specificId = null)
    {
        var users = _db.NguoiDungs.AsNoTracking()
            .Where(user => user.VaiTroHeThong == VaiTroHeThong.Admin && !user.DaKhoa && !user.DaXoa);
        if (specificId is int id) users = users.Where(user => user.MaNguoiDung == id);
        return users.OrderBy(user => user.MaNguoiDung)
            .Select(user => new AdminIdentity(user.MaNguoiDung, user.HoTen))
            .FirstOrDefaultAsync(Context.RequestAborted);
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!_environment.IsDevelopment()) return AuthenticateResult.NoResult();
        if (!IsLoopback(Context.Connection.RemoteIpAddress))
            return Reject("REQUEST_NOT_LOOPBACK", "Development authentication is only available on localhost.");

        // Reject an untrusted browser origin. Requests without Origin (e.g. local
        // PowerShell diagnostics) are still required to originate from loopback.
        if (Request.Headers.TryGetValue("Origin", out var origin) && !string.IsNullOrEmpty(origin.ToString()))
        {
            var allowed = (_configuration["CORS_ALLOWED_ORIGINS"] ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (!allowed.Contains(origin.ToString(), StringComparer.OrdinalIgnoreCase))
                return Reject("ORIGIN_NOT_ALLOWED", "Browser origin is not allowed for local Admin authentication.");
        }

        var autoAdmin = !string.Equals(_configuration["REGISTRATION_DEV_AUTO_ADMIN"], "false", StringComparison.OrdinalIgnoreCase);
        var hasId = int.TryParse(_configuration["REGISTRATION_LOCAL_ADMIN_ID"], NumberStyles.None,
            CultureInfo.InvariantCulture, out var configuredId) && configuredId > 0;

        if (!autoAdmin && !hasId)
            return Reject("AUTO_ADMIN_DISABLED", "Development Admin authentication is disabled.");

        if (!autoAdmin && (!Request.Headers.TryGetValue("X-Local-Admin-Id", out var header) ||
            !int.TryParse(header.ToString(), out var headerId) || headerId != configuredId))
            return Reject("ADMIN_HEADER_INVALID", "Local Admin header is missing or invalid.");

        try
        {
            var admin = await FindActiveAdminAsync(autoAdmin ? null : configuredId);
            if (admin is null && autoAdmin && Request.Path.StartsWithSegments("/api/registrations"))
            {
                // Unlike one-time startup bootstrapping, this works when the API
                // started before migrations finished: retry only on an eligible local
                // Registration request, not as a background job.
                var blockReason = GetBootstrapBlockReason(_configuration, _environment);
                if (blockReason is null)
                    admin = await EnsureLocalAdminAsync();
                else
                    Logger.LogWarning("Registration Admin auto-provisioning unavailable: {Reason}", blockReason);
            }

            if (admin is null)
            {
                var reason = Context.Items.TryGetValue(FailureCodeKey, out var savedReason)
                    ? savedReason?.ToString()
                    : GetBootstrapBlockReason(_configuration, _environment);
                return Reject(reason ?? "ADMIN_NOT_AVAILABLE",
                    "No active Admin account is available in the configured database.");
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Name, admin.Name),
                new Claim(ClaimTypes.Role, "Admin")
            };
            return AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationSchemeName)), AuthenticationSchemeName));
        }
        catch (PostgresException ex) when (ex.SqlState == "42P01")
        {
            return Reject("SCHEMA_NOT_READY", "The user table is missing; apply EF migrations to the local database.");
        }
        catch (Exception ex) when (ex is DbUpdateException or PostgresException)
        {
            Logger.LogError(ex, "Local Admin provisioning failed");
            return Reject("ADMIN_PROVISION_FAILED", "The local test Admin account could not be created. Check backend logs.");
        }
    }

    private async Task<AdminIdentity?> EnsureLocalAdminAsync()
    {
        await BootstrapLock.WaitAsync(Context.RequestAborted);
        try
        {
            // Another request may have created it while this request waited.
            var active = await FindActiveAdminAsync();
            if (active is not null) return active;

            var reservedExists = await _db.NguoiDungs.AsNoTracking().AnyAsync(user =>
                user.MaSo == BootstrapCode || user.Email == BootstrapEmail, Context.RequestAborted);
            if (reservedExists)
            {
                Logger.LogWarning("Reserved development Admin account exists but is inactive; no existing account will be modified.");
                Context.Items[FailureCodeKey] = "RESERVED_ADMIN_INACTIVE";
                return null;
            }

            _db.NguoiDungs.Add(new NguoiDung
            {
                MaSo = BootstrapCode,
                HoTen = "Quản trị hệ thống",
                Email = BootstrapEmail,
                PasswordHash = "LOCAL-DEVELOPMENT-NO-PASSWORD-LOGIN",
                VaiTroHeThong = VaiTroHeThong.Admin,
                DaKhoa = false,
                DaXoa = false,
                NgayTao = DateTimeOffset.UtcNow
            });
            try
            {
                await _db.SaveChangesAsync(Context.RequestAborted);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
            {
                // A second local API process may have provisioned the same Admin.
                // Re-read it instead of interpreting that race as a login failure.
                _db.ChangeTracker.Clear();
                Logger.LogInformation("Local Admin was provisioned concurrently; resolving the existing account.");
                return await FindActiveAdminAsync();
            }
            Logger.LogInformation("Development Registration Admin created after local request; production authentication is unchanged.");
            return await FindActiveAdminAsync();
        }
        finally
        {
            BootstrapLock.Release();
        }
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        // Do not reveal local diagnostic internals to remote clients or production.
        if (!_environment.IsDevelopment() || !IsLoopback(Context.Connection.RemoteIpAddress))
            return base.HandleChallengeAsync(properties);

        var code = Context.Items.TryGetValue(FailureCodeKey, out var value) ? value?.ToString() : "UNAUTHENTICATED";
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Response.WriteAsJsonAsync(new
        {
            code = "REGISTRATION_ADMIN_AUTH_FAILED",
            reason = code,
            message = "Không xác thực được quyền quản trị trên môi trường local. Kiểm tra /api/health/registration-auth và log backend."
        });
    }

    private sealed record AdminIdentity(int Id, string Name);
}
