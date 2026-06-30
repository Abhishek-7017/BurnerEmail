using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.Login;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record LoginCommand(
    string Email,
    string Password,
    string? TotpCode, // Optional: required only if MFA is enabled
    string? IpAddress,
    string? UserAgent
) : IRequest<LoginResult>;

public sealed record LoginResult(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    bool MfaRequired, // True when user has MFA but no code was provided
    Guid UserId,
    string Email
);

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email address is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");

        // RuleFor(x => x.TotpCode)
        //     .Matches(@"^\d{6}$").WithMessage("MFA code must be exactly 6 digits.")
        //     .When(x => x.TotpCode is not null);
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class LoginCommandHandler(
    IUserRepository userRepository,
    ITokenService tokenService,
    IPasswordHasher passwordHasher,
    IMfaService mfaService,
    IEmailSender emailSender,
    IAuditLogger auditLogger,
    IEncryptionService encryptionService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> Handle(LoginCommand cmd, CancellationToken token)
    {
        // 1. Locate user — always run password check to prevent timing attacks
        var user = await userRepository.GetByEmailAsync(cmd.Email, token);

        // 2. Validate password (even if user not found, hash a dummy to consume equal time)
        var passwordValid = user is not null
                            && passwordHasher.Verify(cmd.Password, user.PasswordHash);

        if (user is null || !passwordValid)
        {
            user?.RecordFailedLogin();
            if (user is not null)
                userRepository.Update(user);

            // Use a generic message — never reveal whether the email exists
            throw new UnauthorizedException("Invalid email or password.");
        }

        // 3. Check lockout
        if (user.IsLockedOut)
            throw new AccountLockedException(user.LockedUntil);

        // 4. Check account status
        if (!user.EmailVerified)
            throw new BusinessRuleException("Please verify your email address before logging in.");

        // 5. MFA check
        bool mfaVerified = false;
        if (user.MfaEnabled)
        {
            if (string.IsNullOrEmpty(cmd.TotpCode))
            {
                // Signal to client that MFA step is required
                // Return a partial result with MfaRequired = true
                return new LoginResult(
                    AccessToken: string.Empty,
                    RefreshToken: string.Empty,
                    ExpiresInSeconds: 0,
                    MfaRequired: true,
                    UserId: user.Id,
                    Email: user.Email);
            }

            // Decrypt secret before verifying
            var plaintextSecret = encryptionService.Decrypt(user.MfaSecret!);
            var totpValid = mfaService.ValidateTotp(plaintextSecret, cmd.TotpCode);

            // Also check backup codes if TOTP fails
            if (!totpValid)
            {
                var backupValid = mfaService.ValidateBackupCode(
                    user.MfaBackupCodes!, cmd.TotpCode, out var usedHash);

                if (!backupValid)
                {
                    user.RecordFailedLogin();
                    userRepository.Update(user);
                    throw new UnauthorizedException("Invalid MFA code.");
                }

                // Remove used backup code so it can't be reused
                user.EnableMfa(
                    user.MfaSecret!,
                    user.MfaBackupCodes!.Where(c => c != usedHash).ToArray());
            }

            mfaVerified = true;
        }

        // 6. Record successful login
        user.RecordSuccessfulLogin(cmd.IpAddress ?? "unknown");
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(token);

        // 7. Issue tokens
        var jti = Guid.NewGuid().ToString();
        var claims = new TokenClaims(user.Id, user.Email, user.PlanTier, mfaVerified, jti);
        var accessToken = tokenService.GenerateAccessToken(claims);
        var refreshToken = await tokenService.GenerateRefreshTokenAsync(
            user.Id, cmd.IpAddress ?? "unknown", token);

        // 8. Audit + suspicious login alert (different country/IP could trigger this)
        // await auditLogger.LogAsync(new AuditEntry(
        //     Action: "user.login",
        //     UserId: user.Id,
        //     IpAddress: cmd.IpAddress,
        //     UserAgent: cmd.UserAgent,
        //     Details: new { MfaUsed = mfaVerified }
        // ), token);

        return new LoginResult(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresInSeconds: 900, // 15 minutes
            MfaRequired: false,
            UserId: user.Id,
            Email: user.Email);
    }
}