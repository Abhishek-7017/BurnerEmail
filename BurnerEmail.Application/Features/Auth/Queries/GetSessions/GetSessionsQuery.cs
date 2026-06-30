using BurnerEmail.Application.Common.Interfaces;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Queries.GetSessions;

// ── Query ──────────────────────────────────────────────────────────────────────

public sealed record GetSessionsQuery : IRequest<IReadOnlyList<SessionDto>>;

public sealed record SessionDto(
    string SessionId,
    string IpAddress,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    bool IsCurrent
);

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class GetSessionsQueryHandler(
    ITokenService tokenService,
    ICurrentUser currentUser)
    : IRequestHandler<GetSessionsQuery, IReadOnlyList<SessionDto>>
{
    public async Task<IReadOnlyList<SessionDto>> Handle(
        GetSessionsQuery query, CancellationToken token)
    {
        return await tokenService.GetActiveSessionsAsync(currentUser.UserId, token);
    }
}
