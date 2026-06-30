using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.EnableMfa;

// ── Command ────────────────────────────────────────────────────────────────────

/// <summary>
/// Two-step process:
///   Step 1 — call with no TotpCode → returns QR code URI and backup codes.
///   Step 2 — call with TotpCode → confirms and activates MFA.
/// </summary>
public sealed record EnableMfaCommand(
    string? TotpCode // null = setup, non-null = confirm
) : IRequest<EnableMfaResult>;

public sealed record EnableMfaResult(
    bool IsSetupPhase,
    string? QrCodeUri, // Only in setup phase
    string[]? PlaintextBackupCodes, // Only in setup phase — shown once, then gone
    bool MfaActivated // True in confirm phase
);

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class EnableMfaCommandValidator : AbstractValidator<EnableMfaCommand>
{
    public EnableMfaCommandValidator()
    {
        RuleFor(x => x.TotpCode)
            .Matches(@"^\d{6}$").WithMessage("MFA confirmation code must be exactly 6 digits.")
            .When(x => x.TotpCode is not null);
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class EnableMfaCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IMfaService mfaService,
    ICacheService cache,
    IEncryptionService encryptionService,
    IEmailSender emailSender,
    IAuditLogger auditLogger,
    ICurrentUser currentUser)
    : IRequestHandler<EnableMfaCommand, EnableMfaResult>
{
    // Cache key for the temporary MFA secret during setup flow
    private string SetupCacheKey => $"mfa:setup:{currentUser.UserId}";

    public async Task<EnableMfaResult> Handle(EnableMfaCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, token)
                   ?? throw new NotFoundException("User", currentUser.UserId);

        if (user.MfaEnabled)
            throw new ConflictException("MFA is already enabled on this account.");

        // ── Phase 1: Setup (no TOTP code provided) ──────────────────────────
        if (cmd.TotpCode is null)
        {
            var setup = mfaService.GenerateSetup(user.Email);
            var backupCodes = mfaService.GenerateBackupCodes();

            // Cache the plaintext secret temporarily (5 minutes) for the confirmation step
            await cache.SetAsync(SetupCacheKey, new MfaSetupCache(
                setup.PlaintextSecret,
                setup.EncryptedSecret,
                backupCodes.HashedCodes
            ), ttl: TimeSpan.FromMinutes(5), token);

            return new EnableMfaResult(
                IsSetupPhase: true,
                QrCodeUri: setup.QrCodeUri,
                PlaintextBackupCodes: backupCodes.PlaintextCodes,
                MfaActivated: false);
        }

        // ── Phase 2: Confirm (TOTP code provided) ───────────────────────────
        var cached = await cache.GetAsync<MfaSetupCache>(SetupCacheKey, token)
                     ?? throw new BusinessRuleException(
                         "MFA setup session expired. Please restart the setup process.");

        var isValid = mfaService.ValidateTotp(cached.PlaintextSecret, cmd.TotpCode);
        if (!isValid)
            throw new UnauthorizedException("Invalid MFA code. Please try again.");

        // Activate MFA on the user entity
        user.EnableMfa(cached.EncryptedSecret, cached.HashedBackupCodes);
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(token);

        // Clean up the setup cache entry
        await cache.DeleteAsync(SetupCacheKey, token);

        // Notify user via email
        await emailSender.SendMfaEnabledNoticeAsync(user.Email, token);

        await auditLogger.LogAsync(new AuditEntry(
            Action: "user.mfa_enabled",
            UserId: user.Id,
            IpAddress: currentUser.IpAddress
        ), token);

        return new EnableMfaResult(
            IsSetupPhase: false,
            QrCodeUri: null,
            PlaintextBackupCodes: null,
            MfaActivated: true);
    }

    private sealed record MfaSetupCache(
        string PlaintextSecret,
        string EncryptedSecret,
        string[] HashedBackupCodes);
}