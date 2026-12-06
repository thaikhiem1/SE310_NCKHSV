using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Budget;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Controllers;

[Route("api/budget")]
[Authorize]
public sealed class BudgetController(BudgetService service, IFileStorage storage) : GroupResearchControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ---- UC-50: Cấu hình định mức kinh phí theo Đợt ----

    /// <summary>Xem cấu hình định mức kinh phí của Đợt.</summary>
    [HttpGet("rounds/{roundId:int}/config")]
    public Task<IActionResult> GetRoundConfig(int roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.GetRoundConfigAsync(roundId, ct)));

    /// <summary>Admin tạo hoặc cập nhật định mức kinh phí của Đợt.</summary>
    [HttpPut("rounds/{roundId:int}/config")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> UpsertRoundConfig(int roundId, [FromBody] UpsertRoundBudgetConfigRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpsertRoundConfigAsync(roundId, Actor, request, ct)));

    // ---- Danh sách & Chi tiết sổ cái kinh phí ----

    /// <summary>Danh sách đề tài kèm tóm tắt kinh phí theo vai trò.</summary>
    [HttpGet("topics")]
    public Task<IActionResult> ListTopics([FromQuery] int? roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.ListTopicsBudgetAsync(Actor, Role, roundId, ct)));

    /// <summary>Chi tiết dự toán, sổ cái và khoản chi của một đề tài.</summary>
    [HttpGet("topics/{topicId:int}")]
    public Task<IActionResult> TopicDetail(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.GetTopicBudgetDetailAsync(topicId, Actor, Role, ct)));

    // ---- UC-51, UC-52, UC-53: Dự toán kinh phí ----

    /// <summary>CNĐT lưu nháp hoặc gửi duyệt dự toán kinh phí.</summary>
    [HttpPost("topics/{topicId:int}/estimates")]
    [Authorize(Roles = "SinhVien")]
    public Task<IActionResult> SaveEstimate(int topicId, [FromBody] SaveEstimateRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.SaveEstimateAsync(topicId, Actor, request, ct)));

    /// <summary>GVHD xác nhận hoặc trả lại dự toán kinh phí.</summary>
    [HttpPost("estimates/{estimateId:int}/supervisor-decide")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> SupervisorDecideEstimate(int estimateId, [FromBody] BudgetDecisionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.SupervisorDecideEstimateAsync(estimateId, Actor, request, ct)));

    /// <summary>Khoa phê duyệt hạn mức hoặc từ chối dự toán kinh phí.</summary>
    [HttpPost("estimates/{estimateId:int}/faculty-decide")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> FacultyDecideEstimate(int estimateId, [FromBody] BudgetDecisionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.FacultyDecideEstimateAsync(estimateId, Actor, request, ct)));

    // ---- UC-54: Tạm ứng, Thanh toán, Hoàn ứng & Giải ngân ----

    /// <summary>CNĐT tạo đề nghị tạm ứng, thanh toán hoặc hoàn ứng kèm tệp/link chứng từ.</summary>
    [HttpPost("topics/{topicId:int}/expenses")]
    [Authorize(Roles = "SinhVien")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 30 * 1024 * 1024)]
    public Task<IActionResult> CreateExpense(int topicId, [FromForm] string payload, IFormFile? file, CancellationToken ct) =>
        Run(async () =>
        {
            CreateExpenseRequest req;
            try { req = JsonSerializer.Deserialize<CreateExpenseRequest>(payload, Json) ?? throw new JsonException(); }
            catch (JsonException) { throw new RegistrationProblem(422, "Dữ liệu đề nghị kinh phí không hợp lệ."); }
            var created = await service.CreateExpenseAsync(topicId, Actor, req, file, ct);
            return StatusCode(201, created);
        });

    /// <summary>GVHD xác nhận hoặc từ chối khoản chi.</summary>
    [HttpPost("expenses/{expenseId:int}/supervisor-decide")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> SupervisorDecideExpense(int expenseId, [FromBody] BudgetDecisionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.SupervisorDecideExpenseAsync(expenseId, Actor, request, ct)));

    /// <summary>Khoa duyệt hoặc từ chối khoản chi.</summary>
    [HttpPost("expenses/{expenseId:int}/faculty-decide")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> FacultyDecideExpense(int expenseId, [FromBody] BudgetDecisionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.FacultyDecideExpenseAsync(expenseId, Actor, request, ct)));

    /// <summary>Khoa xác nhận đã giải ngân / thu hoàn ứng kèm mã chứng từ.</summary>
    [HttpPost("expenses/{expenseId:int}/disburse")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> DisburseExpense(int expenseId, [FromBody] DisburseExpenseRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.DisburseExpenseAsync(expenseId, Actor, request, ct)));

    /// <summary>Xuất báo cáo tổng hợp kinh phí toàn Đợt ra PDF (Khoa/Admin).</summary>
    [HttpGet("rounds/{roundId:int}/export-pdf")]
    [Authorize(Roles = "Khoa,Admin")]
    public Task<IActionResult> ExportRoundPdf(int roundId, CancellationToken ct) => Run(async () =>
    {
        var (bytes, fileName) = await service.ExportRoundBudgetPdfAsync(roundId, Actor, ct);
        return File(bytes, "application/pdf", fileName);
    });

    /// <summary>Xuất bảng quyết toán kinh phí đề tài ra PDF.</summary>
    [HttpGet("topics/{topicId:int}/export-pdf")]
    public Task<IActionResult> ExportTopicPdf(int topicId, CancellationToken ct) => Run(async () =>
    {
        var (bytes, fileName) = await service.ExportTopicSettlementPdfAsync(topicId, Actor, Role, ct);
        return File(bytes, "application/pdf", fileName);
    });

    /// <summary>Tải chứng từ kinh phí đã đính kèm.</summary>
    [HttpGet("receipts/{docId:int}")]
    public Task<IActionResult> DownloadReceipt(int docId, CancellationToken ct) =>
        Run(async () =>
        {
            var doc = await service.GetReceiptDocumentAsync(docId, Actor, Role, ct);
            if (doc.KieuNguon == KieuNguonTaiLieu.LienKet)
                return Ok(new { url = doc.DuongDan });
            var stored = await storage.GetAsync(doc.DuongDan, ct);
            return File(stored.Content, stored.ContentType, Path.GetFileName(doc.DuongDan));
        });
}
