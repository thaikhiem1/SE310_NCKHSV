using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using static NckhManagement.Api.Services.FinalReport.FinalReportSupport;

namespace NckhManagement.Api.Services.FinalReport;

/// <summary>
/// Bình luận trên file (UC-26): dạng luồng, mỗi bình luận gắn người viết và thời điểm, không ai xóa được. Chỉ GVHD ẩn được
/// bình luận (kèm lý do, có ghi nhật ký); người khác thấy "Bình luận đã bị ẩn", GVHD vẫn thấy nội dung và lý do.
/// </summary>
public sealed class DocumentCommentService(AppDbContext db, FinalReportAccessService accessService, TimeProvider clock)
{
    private sealed record DocInfo(int MaTaiLieu, int MaDeTai, string LoaiTaiLieu, int PhienBan, int MaNguoiNop);

    private static readonly string[] CommentableTypes =
        [FinalReportPolicy.ReportType, FinalReportPolicy.SourceType, FinalReportPolicy.ProjectDocType];

    private async Task<(DocInfo Doc, TopicAccess Access)> LoadAsync(int documentId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var doc = await db.TaiLieus.AsNoTracking()
            .Where(d => d.MaTaiLieu == documentId && CommentableTypes.Contains(d.LoaiTaiLieu))
            .Select(d => new DocInfo(d.MaTaiLieu, d.MaDeTai, d.LoaiTaiLieu, d.PhienBan, d.MaNguoiNop)).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy tài liệu.");
        var access = await accessService.LoadAsync(doc.MaDeTai, actor, role, ct);
        if (access.IsReviewer && !access.IsSupervisor && !access.ReviewerMayRead)
            throw Problem(403, "GVPB chỉ xem tài liệu sau khi giảng viên hướng dẫn duyệt báo cáo.");
        return (doc, access);
    }

    public async Task<DocumentCommentsView> ListAsync(int documentId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var (doc, access) = await LoadAsync(documentId, actor, role, ct);
        return await BuildAsync(doc, access, ct);
    }

    private async Task<DocumentCommentsView> BuildAsync(DocInfo doc, TopicAccess access, CancellationToken ct)
    {
        var seeHidden = FinalReportPolicy.CanHideComment(access.Role, access.IsSupervisor);
        var rows = await db.BinhLuans.AsNoTracking().Where(b => b.MaTaiLieu == doc.MaTaiLieu).OrderBy(b => b.NgayTao)
            .Select(b => new { b.MaBinhLuan, b.MaBinhLuanCha, b.MaNguoiViet, Name = b.NguoiViet.HoTen, b.NoiDung, b.NgayTao, b.DaAn, b.LyDoAn })
            .ToListAsync(ct);
        var canComment = FinalReportPolicy.CanComment(access.Role, access.IsMember, access.IsSupervisor, access.IsReviewer,
            access.TrangThai, access.Cancelled).Allowed;
        return new DocumentCommentsView(doc.MaTaiLieu, doc.LoaiTaiLieu, doc.PhienBan, canComment, seeHidden && !access.Cancelled,
            rows.Select(b => new DocumentCommentView(b.MaBinhLuan, b.MaBinhLuanCha, b.MaNguoiViet, b.Name,
                b.DaAn && !seeHidden ? "Bình luận đã bị ẩn." : b.NoiDung, b.NgayTao, b.DaAn, seeHidden ? b.LyDoAn : null)).ToArray());
    }

    public async Task<DocumentCommentsView> AddAsync(
        int documentId, string? content, int? parentId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var (doc, access) = await LoadAsync(documentId, actor, role, ct);
        Require(FinalReportPolicy.CanComment(access.Role, access.IsMember, access.IsSupervisor, access.IsReviewer,
            access.TrangThai, access.Cancelled));
        var text = Trim(content);
        if (text is null) throw Problem(422, "Nội dung bình luận là bắt buộc.");
        if (text.Length > FinalReportPolicy.MaxCommentLength) throw Problem(422, $"Bình luận không quá {FinalReportPolicy.MaxCommentLength} ký tự.");

        int? root = null;
        if (parentId is { } parent)
        {
            var parentRow = await db.BinhLuans.AsNoTracking().Where(b => b.MaBinhLuan == parent && b.MaTaiLieu == documentId)
                .Select(b => new { b.MaBinhLuan, b.MaBinhLuanCha, b.DaAn }).FirstOrDefaultAsync(ct)
                ?? throw Problem(422, "Bình luận được trả lời không thuộc tài liệu này.");
            if (parentRow.DaAn) throw Problem(409, "Không trả lời bình luận đã bị ẩn.");
            // Chỉ hai tầng: trả lời một câu trả lời thì gắn vào bình luận gốc của luồng.
            root = parentRow.MaBinhLuanCha ?? parentRow.MaBinhLuan;
        }

        var now = clock.GetUtcNow();
        db.BinhLuans.Add(new BinhLuan
        {
            MaDeTai = doc.MaDeTai, MaNguoiViet = actor, MaTaiLieu = doc.MaTaiLieu, MaBinhLuanCha = root, NoiDung = text, NgayTao = now
        });
        var recipients = new[] { doc.MaNguoiNop, access.LeaderId, access.SupervisorId, access.ReviewerMayRead ? access.ReviewerId : 0 }
            .Where(id => id != 0 && id != actor).Distinct();
        foreach (var userId in recipients)
            Notify(db, userId, "Bình luận mới trên tài liệu",
                $"Có bình luận mới trên tài liệu của đề tài \"{access.TenDeTai}\".", doc.MaDeTai, now);
        await db.SaveChangesAsync(ct);
        return await BuildAsync(doc, access, ct);
    }

    public async Task<DocumentCommentsView> HideAsync(
        int commentId, string? reason, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var comment = await db.BinhLuans.FirstOrDefaultAsync(b => b.MaBinhLuan == commentId && b.MaTaiLieu != null, ct)
            ?? throw Problem(404, "Không tìm thấy bình luận.");
        var (doc, access) = await LoadAsync(comment.MaTaiLieu!.Value, actor, role, ct);
        if (!FinalReportPolicy.CanHideComment(role, access.IsSupervisor)) throw Problem(403, "Chỉ giảng viên hướng dẫn ẩn bình luận.");
        if (access.Cancelled) throw Problem(409, "Đề tài đã bị hủy.");
        var why = Trim(reason);
        if (why is null) throw Problem(422, "Cần nhập lý do ẩn bình luận.");
        if (why.Length > FinalReportPolicy.MaxReasonLength) throw Problem(422, $"Lý do không quá {FinalReportPolicy.MaxReasonLength} ký tự.");
        if (comment.DaAn) throw Problem(409, "Bình luận đã bị ẩn.");
        var now = clock.GetUtcNow();
        comment.DaAn = true;
        comment.MaNguoiAn = actor;
        comment.LyDoAn = why;
        Audit(db, actor, doc.MaDeTai, HanhDongNhatKy.Update, "AnBinhLuanTaiLieu", new { maBinhLuan = commentId, maTaiLieu = doc.MaTaiLieu }, now, why);
        await db.SaveChangesAsync(ct);
        return await BuildAsync(doc, access, ct);
    }
}
