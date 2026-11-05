using NckhManagement.Api.Models.DTOs.Registrations.Configuration;

namespace NckhManagement.Api.Services.ConfigChangeRequests;

/// <summary>
/// Nội dung lưu trong yeucau.noidungdexuat (jsonb): ảnh chụp cấu hình lúc gửi và bản đề xuất.
/// </summary>
public sealed record ConfigChangeEnvelope(
    int PhienBanCoSo, int SoTruongThayDoi,
    RegistrationWizardRequest CauHinhTruoc, RegistrationWizardRequest CauHinhDeXuat);
