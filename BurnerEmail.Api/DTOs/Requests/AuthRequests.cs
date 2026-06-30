using System.ComponentModel.DataAnnotations;

namespace BurnerEmail.Api.DTOs.Requests.Auth;

public sealed record RegisterRequest(
    [Required] string Email,
    [Required] string Password,
    string? FullName
);

public sealed record LoginRequest(
    [Required] string Email,
    [Required] string Password,
    string? TotpCode // Optional — required only when account has MFA enabled
);

public sealed record RefreshTokenRequest(
    [Required] string RefreshToken
);

public sealed record LogoutRequest(
    string? RefreshToken,
    bool AllDevices = false
);

public sealed record EnableMfaRequest(
    string? TotpCode // null = generate setup, non-null = confirm setup
);

public sealed record DisableMfaRequest(
    [Required] string Password,
    [Required] string TotpCode
);

public sealed record ResetPasswordRequest(
    [Required] string Email
);

public sealed record ConfirmPasswordResetRequest(
    [Required] Guid UserId,
    [Required] string Token,
    [Required] string NewPassword
);

public sealed record RevokeSessionRequest(
    [Required] string SessionId
);