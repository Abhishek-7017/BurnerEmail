using System.Security.Cryptography;
using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.ResetPassword;

// ── Initiate Reset ─────────────────────────────────────────────────────────────

public sealed record ResetPasswordCommand(string Email) : IRequest;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().EmailAddress()
            .WithMessage("A valid email address is required.");
    }
}

public sealed class ResetPasswordCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IEmailSender emailSender,
    ICacheService cache)
    : IRequestHandler<ResetPasswordCommand>
{
    public async Task Handle(ResetPasswordCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByEmailAsync(cmd.Email, token);

        // Always return 204 regardless — never confirm whether an email exists
        if (user is null || !user.EmailVerified)
            return ;

        // Generate a cryptographically-secure token
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var tokenHash = Convert.ToHexString(SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(rawToken)));

        user.SetPasswordResetToken(tokenHash, TimeSpan.FromHours(1));
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(token);

        var resetLink = $"https://myburner.com/auth/reset-password?token={rawToken}&userId={user.Id}";
        await emailSender.SendPasswordResetAsync(user.Email, resetLink, token);
    }
}

// ── Confirm Reset ─────────────────────────────────────────────────────────────

public sealed record ConfirmPasswordResetCommand(
    Guid UserId,
    string Token,
    string NewPassword
) : IRequest;

public sealed class ConfirmPasswordResetCommandValidator
    : AbstractValidator<ConfirmPasswordResetCommand>
{
    public ConfirmPasswordResetCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");

        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Reset token is required.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(128)
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one number.")
            .Matches(@"[^a-zA-Z\d]").WithMessage("Password must contain at least one special character.");
    }
}

public sealed class ConfirmPasswordResetCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IAuditLogger auditLogger)
    : IRequestHandler<ConfirmPasswordResetCommand>
{
    public async Task Handle(ConfirmPasswordResetCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(cmd.UserId, token)
                   ?? throw new NotFoundException("Invalid or expired password reset link.");

        // Hash the incoming raw token and compare to stored hash
        var tokenHash = Convert.ToHexString(SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(cmd.Token)));

        if (!user.IsPasswordResetTokenValid(tokenHash))
            throw new BusinessRuleException("Invalid or expired password reset link.");

        var newHash = passwordHasher.Hash(cmd.NewPassword);
        user.ChangePassword(newHash);
        userRepository.Update(user);

        // Revoke ALL sessions — password change = clean slate
        await tokenService.RevokeAllUserRefreshTokensAsync(user.Id, token);
        await unitOfWork.SaveChangesAsync(token);

        await auditLogger.LogAsync(new AuditEntry(
            Action: "user.password_reset",
            UserId: user.Id
        ), token);
    }
}