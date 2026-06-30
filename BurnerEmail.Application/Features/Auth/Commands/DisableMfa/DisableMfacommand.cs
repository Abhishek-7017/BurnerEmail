using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.DisableMfa;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record DisableMfaCommand(
    string Password, // Require current password to confirm intent
    string TotpCode // Require valid MFA code to disable MFA (prevents lockout attacks)
) : IRequest;

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class DisableMfaCommandValidator : AbstractValidator<DisableMfaCommand>
{
    public DisableMfaCommandValidator()
    {
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Current password is required to disable MFA.");

        RuleFor(x => x.TotpCode)
            .NotEmpty().WithMessage("MFA code is required to disable MFA.")
            .Matches(@"^\d{6}$").WithMessage("MFA code must be exactly 6 digits.");
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class DisableMfaCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IMfaService mfaService,
    IEncryptionService encryptionService,
    IAuditLogger auditLogger,
    ICurrentUser currentUser)
    : IRequestHandler<DisableMfaCommand>
{
    public async Task Handle(DisableMfaCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, token)
                   ?? throw new NotFoundException("User", currentUser.UserId);

        if (!user.MfaEnabled)
            throw new BusinessRuleException("MFA is not enabled on this account.");

        // Re-verify password
        if (!passwordHasher.Verify(cmd.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid password.");

        // Re-verify TOTP
        var plaintextSecret = encryptionService.Decrypt(user.MfaSecret!);
        if (!mfaService.ValidateTotp(plaintextSecret, cmd.TotpCode))
            throw new UnauthorizedException("Invalid MFA code.");

        user.DisableMfa();
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(token);

        await auditLogger.LogAsync(new AuditEntry(
            Action: "user.mfa_disabled",
            UserId: user.Id,
            IpAddress: currentUser.IpAddress
        ), token);
    }
}