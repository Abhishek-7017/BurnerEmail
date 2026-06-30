using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.RefreshToken;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record RefreshTokenCommand(
    string RefreshToken,
    string? IpAddress
) : IRequest<RefreshTokenResult>;

public sealed record RefreshTokenResult(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds
);

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required.");
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class RefreshTokenCommandHandler(
    ITokenService tokenService,
    IUserRepository userRepository)
    : IRequestHandler<RefreshTokenCommand, RefreshTokenResult>
{
    public async Task<RefreshTokenResult> Handle(
        RefreshTokenCommand cmd, CancellationToken token)
    {
        // 1. Validate the incoming refresh token
        var validation = await tokenService.ValidateRefreshTokenAsync(cmd.RefreshToken, token);

        if (!validation.IsValid)
            throw new UnauthorizedException("Invalid or expired refresh token.");

        // 2. Load the user to get current claims (plan may have changed since last login)
        var user = await userRepository.GetByIdAsync(validation.UserId, token)
                   ?? throw new UnauthorizedException("User not found.");

        // 3. Revoke the used refresh token (rotation — each token is single-use)
        await tokenService.RevokeRefreshTokenAsync(cmd.RefreshToken, token);

        // 4. Issue a fresh pair
        var jti = Guid.NewGuid().ToString();
        var claims = new TokenClaims(
            user.Id, user.Email, user.PlanTier,
            MfaVerified: false, // MFA not re-verified on refresh
            Jti: jti);

        var newAccessToken = tokenService.GenerateAccessToken(claims);
        var newRefreshToken = await tokenService.GenerateRefreshTokenAsync(
            user.Id, cmd.IpAddress ?? "unknown", token);

        return new RefreshTokenResult(
            AccessToken: newAccessToken,
            RefreshToken: newRefreshToken,
            ExpiresInSeconds: 900);
    }
}