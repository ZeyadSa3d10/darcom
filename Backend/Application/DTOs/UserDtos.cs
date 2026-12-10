namespace Application.DTOs;

public sealed record UpdateProfileRequest(
    string FullName,
    string? PhoneNumber,
    string? WhatsAppNumber = null);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);
