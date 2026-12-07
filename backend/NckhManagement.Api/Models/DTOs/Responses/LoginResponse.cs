using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.DTOs.Responses;

public class LoginResponse
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Khoa { get; set; }
    public VaiTroHeThong Role { get; set; }
    public string RedirectUrl { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public bool PhaiDoiMatKhau { get; set; }
}
