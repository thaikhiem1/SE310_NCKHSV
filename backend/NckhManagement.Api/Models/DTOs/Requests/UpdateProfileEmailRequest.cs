namespace NckhManagement.Api.Models.DTOs.Requests;

/// <summary>New email address for the authenticated user's profile.</summary>
public sealed record UpdateProfileEmailRequest(string? Email);
