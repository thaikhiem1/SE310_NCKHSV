using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.FinalReport;

namespace NckhManagement.Api.Controllers;

/// <summary>Bình luận trên file (UC-26): nhóm, GVHD, GVPB và Khoa bình luận; chỉ GVHD ẩn được (kèm lý do); không có chức năng xóa.</summary>
[Route("api/final-reports")]
public sealed class DocumentCommentsController(DocumentCommentService service) : GroupResearchControllerBase
{
    [HttpGet("documents/{documentId:int}/comments")]
    public Task<IActionResult> List(int documentId, CancellationToken ct) =>
        Run(async () => Ok(await service.ListAsync(documentId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien,Khoa")]
    [HttpPost("documents/{documentId:int}/comments")]
    public Task<IActionResult> Add(int documentId, [FromBody] DocumentCommentRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.AddAsync(documentId, request.NoiDung, request.MaBinhLuanCha, Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPost("comments/{commentId:int}/hide")]
    public Task<IActionResult> Hide(int commentId, [FromBody] HideDocumentCommentRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.HideAsync(commentId, request.LyDo, Actor, Role, ct)));
}
