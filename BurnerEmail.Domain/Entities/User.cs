using BurnerEmail.Domain.Common;
using BurnerEmail.Domain.DomainEvents;
using BurnerEmail.Domain.Enums;
using BurnerEmail.Domain.Exceptions;

namespace BurnerEmail.Domain.Entities;

public sealed class User : AggregateRoot
{
    // ── Core identity ──────────────────────────────────────────────────────────
    public string Email { get; private set; } = default!;
    public bool EmailVerified { get; private set; }
    public string PasswordHash { get; private set; } = default!;

    // ── Profile ────────────────────────────────────────────────────────────────
    public string? FullName { get; private set; }
    public string Timezone { get; private set; } = "UTC";
    public string Locale { get; private set; } = "en-US";

    // ── MFA ────────────────────────────────────────────────────────────────────
    public bool MfaEnabled { get; private set; }
    public string? MfaSecret { get; private set; } // TOTP secret (AES-256 encrypted at rest)
    public string[]? MfaBackupCodes { get; private set; } // Hashed

    // ── Account state ──────────────────────────────────────────────────────────
    public AccountStatus AccountStatus { get; private set; } = AccountStatus.PendingVerification;
    public PlanTier PlanTier { get; private set; } = PlanTier.Free;

    // ── Security tracking ──────────────────────────────────────────────────────
    public DateTime? LastLoginAt { get; private set; }
    public string? LastLoginIp { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockedUntil { get; private set; }

    // ── Email verification ─────────────────────────────────────────────────────
    public string? EmailVerificationToken { get; private set; }
    public DateTime? EmailVerificationTokenExpiresAt { get; private set; }

    // ── Password reset ─────────────────────────────────────────────────────────
    public string? PasswordResetToken { get; private set; }
    public DateTime? PasswordResetTokenExpiresAt { get; private set; }

    // Private constructor for EF Core
    private User()
    {
    }

    // ── Factory ────────────────────────────────────────────────────────────────
    public static User Create(string email, string passwordHash, string? fullName = null)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant().Trim(),
            PasswordHash = passwordHash,
            FullName = fullName,
            AccountStatus = AccountStatus.PendingVerification,
            PlanTier = PlanTier.Free,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        user.RaiseDomainEvent(new UserRegisteredEvent(user.Id, user.Email));
        return user;
    }

    // ── Behaviour ──────────────────────────────────────────────────────────────

    public void VerifyEmail()
    {
        EmailVerified = true;
        AccountStatus = AccountStatus.Active;
        EmailVerificationToken = null;
        EmailVerificationTokenExpiresAt = null;
        Touch();
    }

    public void SetEmailVerificationToken(string token, TimeSpan validity)
    {
        EmailVerificationToken = token;
        EmailVerificationTokenExpiresAt = DateTime.UtcNow.Add(validity);
        Touch();
    }

    public void RecordSuccessfulLogin(string ipAddress)
    {
        EnsureActive();
        LastLoginAt = DateTime.UtcNow;
        LastLoginIp = ipAddress;
        FailedLoginAttempts = 0;
        LockedUntil = null;
        Touch();
    }

    public void RecordFailedLogin()
    {
        FailedLoginAttempts++;

        // Lock for progressively longer periods after repeated failures
        LockedUntil = FailedLoginAttempts switch
        {
            >= 10 => DateTime.UtcNow.AddHours(24),
            >= 5 => DateTime.UtcNow.AddMinutes(30),
            >= 3 => DateTime.UtcNow.AddMinutes(5),
            _ => null,
        };

        Touch();
    }

    public bool IsLockedOut => LockedUntil.HasValue && LockedUntil > DateTime.UtcNow;

    public void ChangePassword(string newPasswordHash)
    {
        EnsureActive();
        PasswordHash = newPasswordHash;
        PasswordResetToken = null;
        PasswordResetTokenExpiresAt = null;
        RaiseDomainEvent(new UserPasswordChangedEvent(Id));
        Touch();
    }

    public void SetPasswordResetToken(string tokenHash, TimeSpan validity)
    {
        EnsureActive();
        PasswordResetToken = tokenHash;
        PasswordResetTokenExpiresAt = DateTime.UtcNow.Add(validity);
        Touch();
    }

    public bool IsPasswordResetTokenValid(string tokenHash)
        => PasswordResetToken == tokenHash
           && PasswordResetTokenExpiresAt > DateTime.UtcNow;

    public void EnableMfa(string encryptedSecret, string[] hashedBackupCodes)
    {
        EnsureActive();
        MfaSecret = encryptedSecret;
        MfaBackupCodes = hashedBackupCodes;
        MfaEnabled = true;
        Touch();
    }

    public void DisableMfa()
    {
        MfaSecret = null;
        MfaBackupCodes = null;
        MfaEnabled = false;
        Touch();
    }

    public void UpdateProfile(string? fullName, string? timezone, string? locale)
    {
        EnsureActive();

        if (fullName is not null) FullName = fullName.Trim();
        if (timezone is not null) Timezone = timezone;
        if (locale is not null) Locale = locale;

        Touch();
    }

    public void Suspend(string reason)
    {
        AccountStatus = AccountStatus.Suspended;
        RaiseDomainEvent(new UserSuspendedEvent(Id, reason));
        Touch();
    }

    public void Delete()
    {
        AccountStatus = AccountStatus.Deleted;
        // Anonymise PII immediately
        Email = $"deleted_{Id}@deleted.invalid";
        FullName = null;
        MfaSecret = null;
        MfaBackupCodes = null;
        SoftDelete();
        RaiseDomainEvent(new UserDeletedEvent(Id));
    }

    // ── Guards ─────────────────────────────────────────────────────────────────

    private void EnsureActive()
    {
        if (AccountStatus == AccountStatus.Suspended)
            throw new UserSuspendedException(Id);

        if (AccountStatus == AccountStatus.Deleted)
            throw new UserDeletedException(Id);
    }
}