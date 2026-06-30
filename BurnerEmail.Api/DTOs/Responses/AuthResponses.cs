namespace BurnerEmail.Api.DTOs.Responses.Auth;

public sealed record LoginResponse(
    string AccessToken,
    string? RefreshToken,
    int ExpiresInSeconds,
    bool MfaRequired,
    UserSummary User
);

public sealed record RefreshTokenResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds
);

public sealed record RegisterResponse(
    Guid UserId,
    string Email,
    string Message
);

public sealed record MfaSetupResponse(
    string QrCodeUri,
    string[] BackupCodes,
    string Message
);

public sealed record MfaConfirmResponse(
    bool MfaActivated,
    string Message
);

public sealed record SessionResponse(
    string SessionId,
    string IpAddress,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    bool IsCurrent
);

public sealed record UserSummary(
    Guid Id,
    string Email,
    string? FullName,
    string PlanTier,
    bool MfaEnabled
);