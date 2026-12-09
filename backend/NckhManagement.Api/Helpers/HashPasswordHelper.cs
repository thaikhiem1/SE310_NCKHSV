namespace NckhManagement.Api.Helpers;

public static class PasswordHashHelper
{
    /// <summary>
    /// Generate BCrypt hash từ password plaintext.
    /// Sử dụng workFactor 10 (mặc định an toàn)
    /// </summary>
    public static string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 10);
    }

    /// <summary>
    /// Verify password plaintext với BCrypt hash
    /// </summary>
    public static bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }
}
