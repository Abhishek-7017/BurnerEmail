using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Application.Common.Options;
using BurnerEmail.Domain.Entities;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using Microsoft.Extensions.Options;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Auth.Commands.Register;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record RegisterCommand(
    string Email,
    string Password,
    string? FullName
) : IRequest<RegisterResult>;

public sealed record RegisterResult(Guid UserId, string Email);

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email address is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(320).WithMessage("Email address must not exceed 320 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(128).WithMessage("Password must not exceed 128 characters.")
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one number.")
            .Matches(@"[^a-zA-Z\d]").WithMessage("Password must contain at least one special character.");

        RuleFor(x => x.FullName)
            .MaximumLength(200).WithMessage("Full name must not exceed 200 characters.")
            .When(x => x.FullName is not null);
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class RegisterCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IEmailSender emailSender,
    IAuditLogger auditLogger,
    ICurrentUser currentUser,
    IOptions<ApplicationOptions> options)
    : IRequestHandler<RegisterCommand, RegisterResult>
{
    public async Task<RegisterResult> Handle(RegisterCommand cmd, CancellationToken token)
    {
        // 1. Ensure email isn't already in use
        var exists = await userRepository.ExistsByEmailAsync(cmd.Email, token);
        if (exists)
            throw new ConflictException("An account with this email address already exists.");

        // 2. Hash password (BCrypt, cost 12)
        var passwordHash = passwordHasher.Hash(cmd.Password);

        // 3. Create user via domain factory (raises UserRegisteredEvent)
        User? user = User.Create(cmd.Email, passwordHash, cmd.FullName);

        // 4. Generate email verification token (valid 24 hours)
        var verificationToken = Guid.NewGuid().ToString("N");
        user.SetEmailVerificationToken(verificationToken, TimeSpan.FromHours(24));

        // 5. Persist
        await userRepository.AddAsync(user, token);
        await unitOfWork.SaveChangesAsync(token);

        // 6. Send verification email (fire-and-forget is acceptable here)
        var verificationLink = $"http://{options.Value.BaseUrl}/api/auth/verify-email?token={verificationToken}";
        await emailSender.SendEmailVerificationAsync(user.Email, verificationLink, token);

        // 7. Audit log
        // await auditLogger.LogAsync(new AuditEntry(
        //     Action: "user.registered",
        //     UserId: user.Id,
        //     IpAddress: currentUser.IpAddress,
        //     UserAgent: currentUser.UserAgent,
        //     Details: new { user.Email }
        // ), token);

        return new RegisterResult(user.Id, user.Email);
    }
}