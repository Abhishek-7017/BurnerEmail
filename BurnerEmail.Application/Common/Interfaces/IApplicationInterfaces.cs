using BurnerEmail.Application.Features.Auth.Queries.GetSessions;
using BurnerEmail.Domain.Enums;

namespace BurnerEmail.Application.Common.Interfaces;

public sealed record TokenClaims(
    Guid UserId,
    string Email,
    PlanTier PlanTier,
    bool MfaVerified,
    string Jti
);

public sealed record RefreshTokenResult(
    bool IsValid,
    Guid UserId,
    string? FailureReason = null
);

public sealed record MfaSetupResult(string PlaintextSecret, string EncryptedSecret, string QrCodeUri);

public sealed record BackupCodeResult(string[] PlaintextCodes, string[] HashedCodes);

public sealed record AuditEntry(
    string Action,
    Guid? UserId = null,
    string? ResourceType = null,
    Guid? ResourceId = null,
    string? IpAddress = null,
    string? UserAgent = null,
    object? Details = null
);