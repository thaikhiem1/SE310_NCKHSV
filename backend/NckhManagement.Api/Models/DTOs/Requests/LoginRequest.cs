namespace NckhManagement.Api.Models.DTOs.Requests;

public class LoginRequest
{
    public string IdNumber { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
