using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using Npgsql;

namespace NckhManagement.Api.Services;

public enum UpdateProfileEmailResult
{
    Updated,
    UserNotFound,
    EmailInUse
}

public interface IProfileService
{
    Task<UpdateProfileEmailResult> UpdateEmailAsync(int userId, string email, CancellationToken ct);
}

public sealed class ProfileService(AppDbContext db) : IProfileService
{
    public async Task<UpdateProfileEmailResult> UpdateEmailAsync(int userId, string email, CancellationToken ct)
    {
        var user = await db.NguoiDungs.FirstOrDefaultAsync(
            user => user.MaNguoiDung == userId && !user.DaXoa && !user.DaKhoa, ct);
        if (user is null)
            return UpdateProfileEmailResult.UserNotFound;

        user.Email = email;
        user.NgayCapNhat = DateTimeOffset.UtcNow;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_nguoidung_email" })
        {
            return UpdateProfileEmailResult.EmailInUse;
        }

        return UpdateProfileEmailResult.Updated;
    }
}
