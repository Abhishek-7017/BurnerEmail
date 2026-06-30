using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Users.Commands.ChangePassword;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record ChangePasswordCommand(
    string CurrentPassword,
    string NewPassword
) : IRequest;

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(128)
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one number.")
            .Matches(@"[^a-zA-Z\d]").WithMessage("Password must contain at least one special character.")
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("New password must be different from your current password.");
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class ChangePasswordCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IAuditLogger auditLogger,
    ICurrentUser currentUser)
    : IRequestHandler<ChangePasswordCommand>
{
    public async Task Handle(ChangePasswordCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, token)
                   ?? throw new NotFoundException("User", currentUser.UserId);

        // Verify current password first
        if (!passwordHasher.Verify(cmd.CurrentPassword, user.PasswordHash))
        {
            throw new UnauthorizedException("Current password is incorrect.");
        }

        var newHash = passwordHasher.Hash(cmd.NewPassword);

        user.ChangePassword(newHash);
        userRepository.Update(user);

        await tokenService.RevokeAllUserRefreshTokensAsync(user.Id, token);
        await unitOfWork.SaveChangesAsync(token);

        await auditLogger.LogAsync(
            new AuditEntry(
                Action: "user.password_changed",
                UserId: user.Id,
                IpAddress: currentUser.IpAddress),
            token);
    }
}