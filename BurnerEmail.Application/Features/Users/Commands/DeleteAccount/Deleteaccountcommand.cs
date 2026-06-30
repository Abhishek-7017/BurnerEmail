using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Users.Commands.DeleteAccount;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record DeleteAccountCommand(
    string Password, // Require password to confirm intent
    string ConfirmPhrase // Must type "DELETE MY ACCOUNT"
) : IRequest;

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class DeleteAccountCommandValidator : AbstractValidator<DeleteAccountCommand>
{
    private const string RequiredPhrase = "DELETE MY ACCOUNT";

    public DeleteAccountCommandValidator()
    {
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required to delete your account.");

        RuleFor(x => x.ConfirmPhrase)
            .NotEmpty()
            .Equal(RequiredPhrase)
            .WithMessage($"You must type '{RequiredPhrase}' exactly to confirm deletion.");
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class DeleteAccountCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IEmailSender emailSender,
    IAuditLogger auditLogger,
    ICurrentUser currentUser)
    : IRequestHandler<DeleteAccountCommand>
{
    public async Task Handle(DeleteAccountCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, token)
                   ?? throw new NotFoundException("User", currentUser.UserId);

        // Re-verify password — this is an irreversible action
        if (!passwordHasher.Verify(cmd.Password, user.PasswordHash))
            throw new UnauthorizedException("Incorrect password.");

        // Store email before anonymisation (for the confirmation email)
        var originalEmail = user.Email;

        // Domain entity handles anonymisation + soft delete
        // Raises UserDeletedEvent which triggers cascade cleanup of burner
        // addresses, forwarding rules, etc. via event handlers
        user.Delete();
        userRepository.Update(user);

        // Immediately revoke all sessions
        await tokenService.RevokeAllUserRefreshTokensAsync(user.Id, token);
        await unitOfWork.SaveChangesAsync(token);

        // Confirmation email (fire-and-forget — user is deleted, this is best-effort)
        await emailSender.SendAccountDeletionConfirmationAsync(originalEmail, token);

        // Audit log — retained even after deletion for legal/compliance purposes
        await auditLogger.LogAsync(new AuditEntry(
            Action: "user.account_deleted",
            UserId: user.Id,
            IpAddress: currentUser.IpAddress,
            Details: new { RequestedAt = DateTime.UtcNow }
        ), token);
    }
}