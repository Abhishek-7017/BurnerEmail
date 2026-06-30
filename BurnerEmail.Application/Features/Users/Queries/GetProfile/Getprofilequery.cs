using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Enums;
using BurnerEmail.Domain.Interfaces.Repositories;
using MediatR;

namespace BurnerEmail.Application.Features.Users.Queries.GetProfile;

// ── Query ──────────────────────────────────────────────────────────────────────

public sealed record GetProfileQuery : IRequest<UserProfileDto>;

public sealed record UserProfileDto(
    Guid Id,
    string Email,
    bool EmailVerified,
    string? FullName,
    string Timezone,
    string Locale,
    bool MfaEnabled,
    PlanTier PlanTier,
    DateTime? LastLoginAt,
    string? LastLoginIp,
    DateTime CreatedAt
);

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class GetProfileQueryHandler(
    IUserRepository userRepository,
    ICurrentUser currentUser)
    : IRequestHandler<GetProfileQuery, UserProfileDto>
{
    public async Task<UserProfileDto> Handle(GetProfileQuery query, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, token)
                   ?? throw new NotFoundException("User", currentUser.UserId);

        return new UserProfileDto(
            Id: user.Id,
            Email: user.Email,
            EmailVerified: user.EmailVerified,
            FullName: user.FullName,
            Timezone: user.Timezone,
            Locale: user.Locale,
            MfaEnabled: user.MfaEnabled,
            PlanTier: user.PlanTier,
            LastLoginAt: user.LastLoginAt,
            LastLoginIp: user.LastLoginIp,
            CreatedAt: user.CreatedAt);
    }
}