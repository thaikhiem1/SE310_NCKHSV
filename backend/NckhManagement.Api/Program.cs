using Microsoft.AspNetCore.Authentication;
using System.Net;
using NckhManagement.Api.Models.Enums;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Helpers;
using NckhManagement.Api.Services;
using NckhManagement.Api.Services.AuditLogs;
using NckhManagement.Api.Services.ConfigChangeRequests;
using NckhManagement.Api.Services.DuplicateChecks;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Security;
using NckhManagement.Api.Services.Notifications;
using NckhManagement.Api.Services.TopicRegistrations;
using NckhManagement.Api.Services.GroupResearch;
using NckhManagement.Api.Services.TopicApprovals;
using NckhManagement.Api.Services.TopicExceptions;
using NckhManagement.Api.Services.DefenseScheduling;

// Nạp backend/.env (nếu có) vào environment variables trước khi build configuration.
// Resolve .env regardless of whether `dotnet run --project ...` is invoked from
// the repository root or from the API project directory.
var envPaths = new[]
{
    Path.Combine(Directory.GetCurrentDirectory(), "backend", ".env"),
    Path.Combine(Directory.GetCurrentDirectory(), ".env"),
    Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", ".env")),
    Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", ".env"))
};
var localEnvFile = envPaths.FirstOrDefault(File.Exists);
if (localEnvFile is not null)
    DotNetEnv.Env.NoClobber().Load(localEnvFile);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddNotificationFeature();
builder.Services.AddOpenApi();
builder.Services.AddNckhAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Completion.CompletionService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Completion.CompletionArchiveExport>();
builder.Services.AddHostedService<NckhManagement.Api.Services.Completion.CompletionWorker>();
builder.Services.AddScoped<GroupResearchService>();
builder.Services.AddScoped<TopicApprovalService>();
builder.Services.AddScoped<TopicExceptionService>();
builder.Services.AddScoped<NckhManagement.Api.Services.DefenseResults.DefenseScoringService>();
builder.Services.AddScoped<NckhManagement.Api.Services.DefenseResults.AppealService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Budget.BudgetService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Outlines.IMilestoneProvider, NckhManagement.Api.Services.Outlines.MilestoneProvider>();
builder.Services.AddScoped<IAcademicEligibilityAdapter, AcademicEligibilityAdapter>();
builder.Services.Configure<NckhManagement.Api.Services.Files.FileStorageOptions>(
    builder.Configuration.GetSection(NckhManagement.Api.Services.Files.FileStorageOptions.SectionName));
builder.Services.AddSingleton<NckhManagement.Api.Services.Files.IFileStorage, NckhManagement.Api.Services.Files.S3FileStorage>();
builder.Services.Configure<NckhManagement.Api.Services.Files.DocumentConverterOptions>(
    builder.Configuration.GetSection(NckhManagement.Api.Services.Files.DocumentConverterOptions.SectionName));
builder.Services.AddHttpClient<NckhManagement.Api.Services.Files.IDocumentConverter, NckhManagement.Api.Services.Files.GotenbergDocumentConverter>((sp, http) =>
    http.BaseAddress = new Uri(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<NckhManagement.Api.Services.Files.DocumentConverterOptions>>().Value.Url))
    .ConfigureHttpClient(http => http.Timeout = TimeSpan.FromSeconds(120));
builder.Services.AddScoped<NckhManagement.Api.Services.Outlines.OutlineSubmissionService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Outlines.OutlineSupervisorService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Outlines.OutlineReviewerService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Outlines.OutlineFacultyService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Outlines.OutlineExecutionService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Kanban.KanbanService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Kanban.KanbanProgressService>();
builder.Services.AddScoped<NckhManagement.Api.Services.Kanban.KanbanReminderService>();
builder.Services.AddHostedService<NckhManagement.Api.Services.Kanban.KanbanReminderWorker>();
builder.Services.AddScoped<NckhManagement.Api.Services.Midterm.MidtermService>();
builder.Services.AddScoped<NckhManagement.Api.Services.FinalReport.FinalReportAccessService>();
builder.Services.AddScoped<NckhManagement.Api.Services.FinalReport.FinalReportService>();
builder.Services.AddScoped<NckhManagement.Api.Services.FinalReport.DocumentCommentService>();
builder.Services.AddScoped<NckhManagement.Api.Services.FinalReport.FinalGradingService>();
builder.Services.AddScoped<NckhManagement.Api.Services.FinalReport.FinalEligibilityService>();
builder.Services.AddScoped<NckhManagement.Api.Services.FinalReport.FinalReportReminderService>();
builder.Services.AddHostedService<NckhManagement.Api.Services.FinalReport.FinalReportReminderWorker>();
builder.Services.AddScoped<RegistrationSchemaChecker>();
builder.Services.AddScoped<ConfigChangeRequestService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<NckhManagement.Api.Services.Topics.TopicService>();
builder.Services.AddScoped<StudentGroupEligibilityService>();
builder.Services.AddScoped<TopicRegistrationService>();
builder.Services.AddScoped<StudentTopicProposalService>();
builder.Services.AddScoped<DefenseCommitteeService>();
builder.Services.AddScoped<DefenseResourceService>();
builder.Services.AddScoped<ScheduleConstraintChecker>();
builder.Services.AddScoped<ScheduleNotificationService>();
builder.Services.AddScoped<ScheduleChangeService>();
builder.Services.AddScoped<IDefenseSchedulingService, DefenseSchedulingService>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(ConnectionStringBuilder.Resolve(builder.Configuration)));

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();

const string FrontendCorsPolicy = "Frontend";
var allowedOrigins = (builder.Configuration["CORS_ALLOWED_ORIGINS"] ?? string.Empty)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .WithExposedHeaders("Content-Disposition")
            .AllowAnyMethod()));

builder.Services.AddScoped<AuditLogService>();

builder.Services.Configure<DuplicateCheckOptions>(
    builder.Configuration.GetSection(DuplicateCheckOptions.SectionName));
builder.Services.AddScoped<IDuplicateCheckService, DuplicateCheckService>();

var app = builder.Build();

// A local Development Admin is provisioned lazily by the authentication handler
// only when the first eligible Registration request arrives. This avoids a
// permanent 401 if the API was started before EF migrations completed.

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseCors(FrontendCorsPolicy);

// A readable 503 is more accurate than an authentication failure when a local
// development database has not had its migrations applied. Never modify the DB here.
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        if (!context.Request.Path.StartsWithSegments("/api/registrations"))
        {
            await next();
            return;
        }

        try
        {
            var checker = context.RequestServices.GetRequiredService<RegistrationSchemaChecker>();
            var missing = await checker.MissingTablesAsync(context.RequestAborted);
            if (missing.Count > 0)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await context.Response.WriteAsJsonAsync(new
                {
                    code = "REGISTRATION_SCHEMA_NOT_READY",
                    message = "Dữ liệu hệ thống chưa sẵn sàng. Vui lòng liên hệ người quản trị để kiểm tra cơ sở dữ liệu."
                }, context.RequestAborted);
                return;
            }
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            app.Logger.LogWarning(ex, "Registration database readiness check failed");
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "REGISTRATION_DATABASE_UNAVAILABLE",
                message = "Không thể kết nối dữ liệu đợt nghiên cứu. Vui lòng thử lại sau."
            }, context.RequestAborted);
            return;
        }

        await next();
    });
}

app.UseAuthentication();
// Resolve notification test identity after the local authentication adapter.
app.UseNotificationFeature();
app.UseAuthorization();

// Chặn toàn bộ API nghiệp vụ nếu tài khoản đang dùng mật khẩu tạm chưa đổi.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true &&
        string.Equals(context.User.FindFirst(JwtTokenService.MustChangePasswordClaimName)?.Value, "true", StringComparison.OrdinalIgnoreCase))
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/api/auth/change-password") && !path.StartsWithSegments("/api/auth/logout"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                message = "Tài khoản đang sử dụng mật khẩu tạm. Vui lòng đổi mật khẩu trước khi tiếp tục.",
                requirePasswordChange = true
            });
            return;
        }
    }
    await next();
});

app.MapControllers();

app.MapGet("/api/health/db", async (AppDbContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct)
        ? Results.Ok(new { status = "Healthy" })
        : Results.Json(new { status = "Unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable))
    .AllowAnonymous();

// Read-only diagnostics for local setup. Do not expose schema details publicly.
if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/health/schema", async (RegistrationSchemaChecker checker, CancellationToken ct) =>
    {
        try
        {
            var missing = await checker.MissingTablesAsync(ct);
            return missing.Count == 0
                ? Results.Ok(new { status = "Ready" })
                : Results.Json(new
                {
                    status = "SchemaMissing",
                    missingTables = missing,
                    message = "Check the configured database and its EF Core migrations."
                },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            app.Logger.LogWarning(ex, "Schema diagnostics could not reach PostgreSQL");
            return Results.Json(new { status = "DatabaseUnavailable" },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }).AllowAnonymous();
}

// Read-only local diagnostics for persistent 401s. Never expose to remote clients.
if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/health/registration-auth", async (HttpContext context, AppDbContext db, CancellationToken ct) =>
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote is null || !(IPAddress.IsLoopback(remote) ||
            (remote.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(remote.MapToIPv4()))))
            return Results.NotFound();

        try
        {
            var activeAdminExists = await db.NguoiDungs.AsNoTracking().AnyAsync(user =>
                user.VaiTroHeThong == VaiTroHeThong.Admin && !user.DaKhoa && !user.DaXoa, ct);
            var connectionHost = new Npgsql.NpgsqlConnectionStringBuilder(
                ConnectionStringBuilder.Resolve(app.Configuration)).Host;
            var localDatabase = connectionHost.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                (IPAddress.TryParse(connectionHost, out var ip) && IPAddress.IsLoopback(ip));
            var reservedAdminExists = await db.NguoiDungs.AsNoTracking().AnyAsync(user =>
                user.MaSo == "LOCAL-REGISTRATION-ADMIN" || user.Email == "registration-admin@localhost.invalid", ct);
            var bootstrapBlockReason = !activeAdminExists && reservedAdminExists
                ? "RESERVED_ADMIN_INACTIVE"
                : LocalAdminAuthenticationHandler.GetBootstrapBlockReason(app.Configuration, app.Environment);
            var apiBinding = app.Configuration["urls"] ?? app.Configuration["ASPNETCORE_URLS"] ?? "NotConfigured";
            return Results.Ok(new
            {
                status = activeAdminExists ? "Ready" : "AdminMissing",
                development = true,
                autoAdminEnabled = !string.Equals(app.Configuration["REGISTRATION_DEV_AUTO_ADMIN"], "false", StringComparison.OrdinalIgnoreCase),
                seedAdminEnabled = string.Equals(app.Configuration["REGISTRATION_DEV_SEED_ADMIN"], "true", StringComparison.OrdinalIgnoreCase),
                localDatabase,
                activeAdminExists,
                reservedAdminExists,
                bootstrapAvailable = bootstrapBlockReason is null,
                bootstrapBlockReason,
                apiBinding,
                message = activeAdminExists
                    ? "Active Admin found; check the API response code and Origin if requests still fail."
                    : bootstrapBlockReason is null
                        ? "Local auto-provisioning is enabled. Request /api/registrations once, then check this endpoint again."
                        : "Local Admin cannot be created with the current settings; see bootstrapBlockReason."
            });
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            app.Logger.LogWarning(ex, "Registration authentication diagnostic could not read local DB");
            return Results.Json(new { status = "DatabaseUnavailable" },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }).AllowAnonymous();
}

app.Run();
