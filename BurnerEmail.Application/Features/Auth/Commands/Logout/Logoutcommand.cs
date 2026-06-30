using BurnerEmail.Application.Common.Interfaces;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.Logout;

// ── Command ────────────────────────────────────────────────────────────────────

/// <param name="AccessTokenJti">JTI claim from the current access token — blacklisted immediately.</param>
/// <param name="RefreshToken">Current refresh token — revoked so it cannot be rotated.</param>
/// <param name="AllDevices">When true, revokes ALL refresh tokens for this user (sign out everywhere).</param>
public sealed record LogoutCommand(
    string AccessTokenJti,
    string? RefreshToken,
    bool AllDevices,
    TimeSpan AccessTokenRemainingValidity
) : IRequest;

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class LogoutCommandHandler(
    ITokenService tokenService,
    ICurrentUser currentUser,
    IAuditLogger auditLogger)
    : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand cmd, CancellationToken token)
    {
        // 1. Blacklist the current access token for its remaining validity
        //    (so it can't be used even if stolen after logout)
        await tokenService.BlacklistAccessTokenAsync(
            cmd.AccessTokenJti,
            cmd.AccessTokenRemainingValidity,
            token);

        // 2. Revoke refresh token(s)
        if (cmd.AllDevices)
        {
            await tokenService.RevokeAllUserRefreshTokensAsync(currentUser.UserId, token);
        }
        else if (cmd.RefreshToken is not null)
        {
            await tokenService.RevokeRefreshTokenAsync(cmd.RefreshToken, token);
        }

        await auditLogger.LogAsync(new AuditEntry(
            Action: cmd.AllDevices ? "user.logout_all_devices" : "user.logout",
            UserId: currentUser.UserId,
            IpAddress: currentUser.IpAddress
        ), token);
    }
}