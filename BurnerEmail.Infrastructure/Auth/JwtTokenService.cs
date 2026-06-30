using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Application.Common.Options;
using BurnerEmail.Application.Features.Auth.Queries.GetSessions;
using BurnerEmail.Domain.Entities;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BurnerEmail.Infrastructure.Auth;

public class JwtTokenService(IOptions<JwtOptions> options, AppDbContext appContext, IUnitOfWork unitOfWork) : ITokenService
{
    public Task BlacklistAccessTokenAsync(string jti, TimeSpan remainingValidity, CancellationToken token = default)
    {
        //Implement ITokenBlacklist using a distributed cache such as Redis for JWT revocation.
        throw new NotImplementedException();
    }

    public string GenerateAccessToken(TokenClaims claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Value.Key));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwtClaims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, claims.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, claims.Email),
            new Claim(JwtRegisteredClaimNames.Jti, claims.Jti),

            new Claim(ClaimTypes.Role,claims.PlanTier.ToString()),

            new Claim("mfa_verified",claims.MfaVerified.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: options.Value.Issuer,
            audience: options.Value.Audience,
            claims: jwtClaims,
            expires: DateTime.UtcNow.AddMinutes(
                options.Value.AccessTokenExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<string> GenerateRefreshTokenAsync(Guid userId, string ipAddress, CancellationToken token = default)
    {
        var refreshToken =
        Convert.ToHexString(RandomNumberGenerator.GetBytes(64));

        appContext.RefreshTokens.Add(
            new RefreshToken
            {
                Id = Guid.NewGuid(),
                Token = refreshToken,
                UserId = userId,
                IpAddress = ipAddress,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(options.Value.RefreshTokenExpiryDays)
            });

        await unitOfWork.SaveChangesAsync(token);

        return refreshToken;
    }

    public async Task<IReadOnlyList<SessionDto>> GetActiveSessionsAsync(Guid currentUserUserId, CancellationToken token)
    {
        return await appContext.RefreshTokens.Where(x =>
            x.UserId == currentUserUserId &&
            !x.Revoked &&
            x.ExpiresAt > DateTime.UtcNow).Select(x => new SessionDto(
            x.Id.ToString(),
            x.IpAddress,
            x.CreatedAt,
            x.ExpiresAt,
            false)).ToListAsync(token);
    }

    public async Task RevokeAllUserRefreshTokensAsync(Guid userId, CancellationToken token = default)
    {
        var tokens =
        await appContext.RefreshTokens.Where(x =>
                x.UserId == userId &&
                !x.Revoked).ToListAsync(token);

        foreach (var refreshToken in tokens)
        {
            refreshToken.Revoked = true;
        }

        await unitOfWork.SaveChangesAsync(token);
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken token = default)
    {
        var dbToken =
        await appContext.RefreshTokens.FirstOrDefaultAsync(x => x.Token == refreshToken, token);

        if (dbToken is null)
            return;

        dbToken.Revoked = true;

        await unitOfWork.SaveChangesAsync(token);
    }

    public async Task<RefreshTokenResult> ValidateRefreshTokenAsync(string refreshToken, CancellationToken token = default)
    {
        var dbToken = await appContext.RefreshTokens.FirstOrDefaultAsync(x => x.Token == refreshToken, token);

        if (dbToken is null)
        {
            return new RefreshTokenResult(false, Guid.Empty, "Invalid refresh token.");
        }

        if (dbToken.Revoked)
        {
            return new RefreshTokenResult(false, Guid.Empty, "Refresh token revoked.");
        }

        if (dbToken.ExpiresAt < DateTime.UtcNow)
        {
            return new RefreshTokenResult(false, Guid.Empty, "Refresh token expired.");
        }

        return new RefreshTokenResult(true, dbToken.UserId);
    }
}
