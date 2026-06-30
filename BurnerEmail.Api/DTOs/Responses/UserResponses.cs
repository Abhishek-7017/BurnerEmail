namespace BurnerEmail.Api.DTOs.Responses.Users;

public sealed record UserProfileResponse(
    Guid Id,
    string Email,
    bool EmailVerified,
    string? FullName,
    string Timezone,
    string Locale,
    bool MfaEnabled,
    string PlanTier,
    DateTime? LastLoginAt,
    string? LastLoginIp,
    DateTime CreatedAt
);

public sealed record UpdateProfileResponse(
    string? FullName,
    string Timezone,
    string Locale
);

public sealed record ExportDataResponse(
    string DownloadUrl,
    DateTime ExpiresAt,
    string Message
);