using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Services;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public sealed class ProfileController(IProfileService service) : ControllerBase
{
    /// <summary>Updates the email address of the authenticated user.</summary>
    [HttpPatch("email")]
    [ProducesResponseType(typeof(ProfileEmailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProfileEmailResponse>> UpdateEmail(
        [FromBody] UpdateProfileEmailRequest request, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 254 ||
            email.Any(char.IsWhiteSpace) || email.Any(char.IsControl) ||
            !new EmailAddressAttribute().IsValid(email))
            return BadRequest(new ErrorResponse { Message = "Email không hợp lệ hoặc dài quá 254 ký tự." });

        var result = await service.UpdateEmailAsync(userId, email, ct);
        return result switch
        {
            UpdateProfileEmailResult.Updated => Ok(new ProfileEmailResponse(email)),
            UpdateProfileEmailResult.UserNotFound => NotFound(new ErrorResponse { Message = "Không tìm thấy tài khoản." }),
            UpdateProfileEmailResult.EmailInUse => Conflict(new ErrorResponse { Message = "Email đã được sử dụng." }),
            _ => throw new InvalidOperationException("Unexpected profile email update result.")
        };
    }
}
