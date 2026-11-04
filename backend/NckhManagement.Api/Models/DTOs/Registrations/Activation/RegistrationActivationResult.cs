namespace NckhManagement.Api.Models.DTOs.Registrations.Activation;

public sealed record RegistrationActivationResult(
    int MaDot, string TrangThai, bool DaKhoaCauHinh,
    int? ThuTuKichHoat, DateTimeOffset? NgayKichHoat,
    int SoLenhCamBatDauHieuLuc);
