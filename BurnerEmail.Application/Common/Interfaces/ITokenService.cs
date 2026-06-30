using BurnerEmail.Application.Features.Auth.Queries.GetSessions;

namespace BurnerEmail.Application.Common.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(TokenClaims claims);
    Task<string> GenerateRefreshTokenAsync(Guid userId, string ipAddress, CancellationToken token = default);
    Task<RefreshTokenResult> ValidateRefreshTokenAsync(string refreshToken, CancellationToken token = default);
    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken token = default);
    Task RevokeAllUserRefreshTokensAsync(Guid userId, CancellationToken token = default);
    Task BlacklistAccessTokenAsync(string jti, TimeSpan remainingValidity, CancellationToken token = default);
    Task<IReadOnlyList<SessionDto>> GetActiveSessionsAsync(Guid currentUserUserId, CancellationToken token);
}
