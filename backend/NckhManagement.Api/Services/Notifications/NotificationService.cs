using NckhManagement.Api.Models.DTOs.Responses;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.Notifications;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Notifications;

public sealed class NotificationService(AppDbContext db, NotificationTemplateRenderer renderer,
    NotificationSender sender)
{
    public async Task<PagedResult<NotificationItem>> GetInboxAsync(int userId, NotificationQuery q,
        CancellationToken ct)
    {
        var query = db.ThongBaos.AsNoTracking().Where(x => x.MaNguoiDung == userId);
        if (q.DaDoc.HasValue) query = query.Where(x => x.DaDoc == q.DaDoc.Value);
        if (q.KenhGui.HasValue) query = query.Where(x => x.KenhGui == q.KenhGui.Value);
        if (!string.IsNullOrWhiteSpace(q.LoaiThongBao))
        {
            var type = q.LoaiThongBao.Trim().ToUpperInvariant();
            query = query.Where(x => x.LoaiThongBao == type);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var search = q.Search.Trim().ToLower();
            query = query.Where(x => x.TieuDe.ToLower().Contains(search) || x.NoiDung.ToLower().Contains(search));
        }
        var count = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.NgayTao).ThenByDescending(x => x.MaThongBao)
            .Skip(Offset(q)).Take(q.PageSize).ToListAsync(ct);
        return new(items.Select(NotificationItem.From).ToArray(), q.Page, q.PageSize, count);
    }

    public async Task<NotificationItem?> GetAsync(int userId, long id, CancellationToken ct)
    {
        var item = await db.ThongBaos.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaThongBao == id && x.MaNguoiDung == userId, ct);
        return item is null ? null : NotificationItem.From(item);
    }

    public Task<int> CountUnreadAsync(int userId, CancellationToken ct) =>
        db.ThongBaos.CountAsync(x => x.MaNguoiDung == userId && !x.DaDoc, ct);

    public async Task<bool> MarkReadAsync(int userId, long id, CancellationToken ct)
    {
        // Update chỉ bản ghi của chính người dùng. Gọi lặp lại vẫn thành công.
        return await db.ThongBaos.Where(x => x.MaThongBao == id && x.MaNguoiDung == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DaDoc, true), ct) > 0;
    }

    public Task<int> MarkAllReadAsync(int userId, CancellationToken ct) =>
        db.ThongBaos.Where(x => x.MaNguoiDung == userId && !x.DaDoc)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DaDoc, true), ct);

    public async Task<PagedResult<NotificationTemplateItem>> GetTemplatesAsync(NotificationQuery q,
        CancellationToken ct)
    {
        var query = db.MauThongBaos.AsNoTracking().AsQueryable();
        if (q.Bat.HasValue) query = query.Where(x => x.Bat == q.Bat.Value);
        if (q.KenhGui.HasValue) query = query.Where(x => x.KenhGui == q.KenhGui.Value);
        if (!string.IsNullOrWhiteSpace(q.LoaiThongBao))
        {
            var type = q.LoaiThongBao.Trim().ToUpperInvariant();
            query = query.Where(x => x.LoaiThongBao == type);
        }
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var search = q.Search.Trim().ToLower();
            query = query.Where(x => x.LoaiThongBao.ToLower().Contains(search) ||
                x.TieuDeMau.ToLower().Contains(search) || x.NoiDungMau.ToLower().Contains(search));
        }
        var count = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.NgayCapNhat).ThenByDescending(x => x.MaMau)
            .Skip(Offset(q)).Take(q.PageSize).ToListAsync(ct);
        return new(items.Select(ToTemplate).ToArray(), q.Page, q.PageSize, count);
    }

    public async Task<NotificationTemplateItem> GetTemplateAsync(int id, CancellationToken ct) =>
        ToTemplate(await RequireTemplateAsync(id, ct));

    public async Task<NotificationTemplateItem> SaveTemplateAsync(int? id,
        NotificationTemplateRequest request, int actorId, CancellationToken ct)
    {
        renderer.Validate(request.TieuDeMau, request.NoiDungMau);
        var type = request.LoaiThongBao.Trim().ToUpperInvariant();
        if (await db.MauThongBaos.AnyAsync(x => x.LoaiThongBao == type &&
            x.KenhGui == request.KenhGui && (!id.HasValue || x.MaMau != id.Value), ct))
            throw new NotificationException(409, "Đã có mẫu cho loại thông báo và kênh này.");
        var item = id.HasValue ? await RequireTemplateAsync(id.Value, ct) : new MauThongBao();
        item.LoaiThongBao = type;
        item.KenhGui = request.KenhGui;
        item.TieuDeMau = request.TieuDeMau.Trim();
        item.NoiDungMau = request.NoiDungMau.Trim();
        item.Bat = request.Bat;
        item.MaNguoiCapNhat = actorId;
        item.NgayCapNhat = DateTimeOffset.UtcNow;
        if (!id.HasValue) db.MauThongBaos.Add(item);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        { throw new NotificationException(409, "Đã có mẫu cho loại thông báo và kênh này."); }
        return ToTemplate(item);
    }

    public async Task DeleteTemplateAsync(int id, CancellationToken ct)
    {
        var item = await RequireTemplateAsync(id, ct);
        if (await db.ThongBaos.AnyAsync(x => x.MaMau == id, ct))
            throw new NotificationException(409, "Mẫu đã được sử dụng. Hãy ngừng hoạt động để giữ lịch sử thông báo.");
        db.MauThongBaos.Remove(item);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23503" })
        { throw new NotificationException(409, "Mẫu đã được sử dụng. Hãy ngừng hoạt động để giữ lịch sử thông báo."); }
    }

    public async Task<RenderedNotification> PreviewAsync(int id, RenderNotificationRequest request,
        CancellationToken ct)
    {
        var item = await RequireTemplateAsync(id, ct);
        return renderer.Render(item.TieuDeMau, item.NoiDungMau, request.Bien);
    }

    public async Task<IReadOnlyList<NotificationSendItem>> SendAsync(SendNotificationRequest request,
        CancellationToken ct)
    {
        var template = await RequireTemplateAsync(request.MaMau, ct);
        var ids = request.MaNguoiNhan.Distinct().ToArray();
        var users = await db.NguoiDungs.AsNoTracking().Where(x => ids.Contains(x.MaNguoiDung) &&
            !x.DaXoa && !x.DaKhoa).ToListAsync(ct);
        if (users.Count != ids.Length)
            throw new NotificationException(400, "Có người nhận không tồn tại hoặc đã bị khóa/xóa.");
        if (request.Bien is null) throw new NotificationException(400, "Dữ liệu biến không hợp lệ.");
        var existingIds = await db.ThongBaos.AsNoTracking().Where(x =>
            x.MaSuKien == request.MaSuKien && ids.Contains(x.MaNguoiDung) && x.KenhGui == template.KenhGui)
            .Select(x => x.MaNguoiDung).ToListAsync(ct);
        var newUsers = users.Where(x => !existingIds.Contains(x.MaNguoiDung)).ToArray();
        if (newUsers.Length > 0 && !template.Bat)
            throw new NotificationException(409, "Mẫu đã ngừng hoạt động, không thể tạo thông báo mới.");

        // Render hết người nhận mới trước khi lưu; bản ghi đang chờ dùng nội dung đã lưu.
        var needsRecipientName = renderer.GetVariables(template.TieuDeMau, template.NoiDungMau)
            .Contains("TenNguoiNhan");
        var rendered = newUsers.ToDictionary(x => x.MaNguoiDung, x =>
        {
            var values = new Dictionary<string, string>(request.Bien);
            if (needsRecipientName) values["TenNguoiNhan"] = x.HoTen;
            return renderer.Render(template.TieuDeMau, template.NoiDungMau, values);
        });
        var results = new List<NotificationSendItem>();
        foreach (var user in users)
        {
            rendered.TryGetValue(user.MaNguoiDung, out var content);
            results.Add(await CreateOrResumeAsync(request, template, user, content, ct));
        }
        return results;
    }

    private async Task<NotificationSendItem> CreateOrResumeAsync(SendNotificationRequest request,
        MauThongBao template, NguoiDung user, RenderedNotification? content, CancellationToken ct)
    {
        while (true)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            // Khóa bản ghi trong transaction để hai request không cùng gửi lại một thông báo đang chờ.
            var notification = await db.ThongBaos.FromSqlInterpolated($"""
                SELECT * FROM thongbao
                WHERE masukien = {request.MaSuKien} AND manguoidung = {user.MaNguoiDung}
                  AND kenhgui = {template.KenhGui.ToString()}
                FOR UPDATE
                """).SingleOrDefaultAsync(ct);
            var existed = notification is not null;
            if (notification is null)
            {
                if (content is null)
                    throw new NotificationException(409, "Thông báo đã thay đổi trong lúc gửi. Vui lòng thử lại.");
                notification = new ThongBao
                {
                    MaNguoiDung = user.MaNguoiDung, MaMau = template.MaMau,
                    MaSuKien = request.MaSuKien, LoaiThongBao = template.LoaiThongBao,
                    KenhGui = template.KenhGui, TieuDe = content.TieuDe, NoiDung = content.NoiDung,
                    LoaiDoiTuong = request.LoaiDoiTuong, MaDoiTuong = request.MaDoiTuong,
                    NgayTao = DateTimeOffset.UtcNow, TrangThaiGui = TrangThaiGuiThongBao.ChoGui,
                };
                db.ThongBaos.Add(notification);
                try { await db.SaveChangesAsync(ct); }
                catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                    { SqlState: "23505", ConstraintName: "uq_thongbao_sukien_nguoinhan_kenh" })
                {
                    // Request khác vừa tạo cùng sự kiện: rollback rồi đọc lại trong transaction mới.
                    await transaction.RollbackAsync(CancellationToken.None);
                    db.Entry(notification).State = EntityState.Detached;
                    continue;
                }
                catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23503" })
                { throw new NotificationException(409, "Mẫu hoặc người nhận đã thay đổi trong lúc gửi. Vui lòng tải lại dữ liệu."); }
            }

            if (notification.TrangThaiGui == TrangThaiGuiThongBao.ChoGui)
            {
                var delivery = await sender.SendAsync(notification, user, ct);
                notification.TrangThaiGui = Enum.Parse<TrangThaiGuiThongBao>(delivery.TrangThaiGui);
                notification.LoiGui = delivery.LoiGui;
                notification.NgayGui = delivery.TrangThaiGui == "DaGui" ? DateTimeOffset.UtcNow : null;
                await db.SaveChangesAsync(ct);
            }
            // Bộ gửi hiện tại là local/mock. Hủy request sẽ rollback cả bản ghi mới và trạng thái gửi.
            await transaction.CommitAsync(ct);
            return ToSendItem(notification, existed);
        }
    }

    public async Task<IReadOnlyList<NotificationRecipient>> GetRecipientsAsync(string? search, CancellationToken ct)
    {
        var query = db.NguoiDungs.AsNoTracking().Where(x => !x.DaXoa && !x.DaKhoa);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.HoTen.ToLower().Contains(term) || x.MaSo.ToLower().Contains(term));
        }
        return await query.OrderBy(x => x.HoTen).ThenBy(x => x.MaNguoiDung).Take(30)
            .Select(x => new NotificationRecipient(x.MaNguoiDung, x.MaSo, x.HoTen)).ToListAsync(ct);
    }

    private async Task<MauThongBao> RequireTemplateAsync(int id, CancellationToken ct) =>
        await db.MauThongBaos.SingleOrDefaultAsync(x => x.MaMau == id, ct)
        ?? throw new NotificationException(404, "Không tìm thấy mẫu thông báo.");
    private NotificationTemplateItem ToTemplate(MauThongBao x) => NotificationTemplateItem.From(x,
        renderer.GetVariables(x.TieuDeMau, x.NoiDungMau));
    private static NotificationSendItem ToSendItem(ThongBao x, bool duplicate) =>
        new(x.MaThongBao, x.MaNguoiDung, duplicate, x.TrangThaiGui.ToString(), x.LoiGui);
    private static int Offset(NotificationQuery q) => (int)Math.Min((long)(q.Page - 1) * q.PageSize, int.MaxValue);
}
