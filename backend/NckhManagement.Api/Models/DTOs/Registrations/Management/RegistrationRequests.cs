using System.ComponentModel.DataAnnotations;

namespace NckhManagement.Api.Models.DTOs.Registrations.Management;

public sealed record CreateRegistrationRequest(
    [param: Required, MaxLength(150)] string TenDot,
    DateTimeOffset NgayBatDau,
    DateTimeOffset NgayKetThuc);

public sealed record UpdateRegistrationRequest(
    [param: Required, MaxLength(150)] string TenDot,
    DateTimeOffset NgayBatDau,
    DateTimeOffset NgayKetThuc);

public sealed record RegistrationListItem(
    int MaDot, string TenDot, DateTimeOffset NgayBatDau,
    DateTimeOffset NgayKetThuc, string TrangThai, bool DaKhoaCauHinh,
    int MaNguoiTao, string NguoiTao, DateTimeOffset NgayTao,
    DateTimeOffset? NgayKichHoat, int? ThuTuKichHoat);
