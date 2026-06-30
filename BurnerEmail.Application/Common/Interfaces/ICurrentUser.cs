using BurnerEmail.Domain.Enums;

namespace BurnerEmail.Application.Common.Interfaces;

public interface ICurrentUser
{
    Guid UserId { get; }
    string Email { get; }
    PlanTier PlanTier { get; }
    bool IsMfaVerified { get; }
    bool IsAuthenticated { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}
