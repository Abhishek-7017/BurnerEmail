using BurnerEmail.Application.Common.Exceptions;
using BurnerEmail.Application.Common.Interfaces;
using BurnerEmail.Domain.Interfaces;
using BurnerEmail.Domain.Interfaces.Repositories;
using FluentValidation;
using MediatR;

namespace BurnerEmail.Application.Features.Users.Commands.UpdateProfile;

// ── Command ────────────────────────────────────────────────────────────────────

public sealed record UpdateProfileCommand(
    string? FullName,
    string? Timezone,
    string? Locale
) : IRequest<UpdateProfileResult>;

public sealed record UpdateProfileResult(
    string? FullName,
    string Timezone,
    string Locale
);

// ── Validator ──────────────────────────────────────────────────────────────────

public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    // IANA timezone database identifiers
    private static readonly HashSet<string> ValidTimezones =
        TimeZoneInfo.GetSystemTimeZones().Select(tz => tz.Id).ToHashSet();

    private static readonly HashSet<string> ValidLocales =
        ["en-US", "en-GB", "fr-FR", "de-DE", "es-ES", "it-IT", "pt-BR", "ja-JP", "zh-CN", "ko-KR"];

    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.FullName)
            .MaximumLength(200).WithMessage("Full name must not exceed 200 characters.")
            .Matches(@"^[\p{L}\p{M}'\-\s]+$")
            .WithMessage("Full name contains invalid characters.")
            .When(x => x.FullName is not null);

        RuleFor(x => x.Timezone)
            .Must(tz => ValidTimezones.Contains(tz!))
            .WithMessage("Invalid timezone identifier.")
            .When(x => x.Timezone is not null);

        RuleFor(x => x.Locale)
            .Must(l => ValidLocales.Contains(l!))
            .WithMessage($"Locale must be one of: {string.Join(", ", ValidLocales)}.")
            .When(x => x.Locale is not null);
    }
}

// ── Handler ────────────────────────────────────────────────────────────────────

public sealed class UpdateProfileCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IAuditLogger auditLogger,
    ICurrentUser currentUser)
    : IRequestHandler<UpdateProfileCommand, UpdateProfileResult>
{
    public async Task<UpdateProfileResult> Handle(
        UpdateProfileCommand cmd, CancellationToken token)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, token)
                   ?? throw new NotFoundException("User", currentUser.UserId);

        user.UpdateProfile(cmd.FullName, cmd.Timezone, cmd.Locale);
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(token);

        await auditLogger.LogAsync(new AuditEntry(
            Action: "user.profile_updated",
            UserId: user.Id,
            IpAddress: currentUser.IpAddress,
            Details: new { cmd.FullName, cmd.Timezone, cmd.Locale }
        ), token);

        return new UpdateProfileResult(user.FullName, user.Timezone, user.Locale);
    }
}