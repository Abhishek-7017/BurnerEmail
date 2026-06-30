namespace BurnerEmail.Application.Common.Exceptions;

/// <summary>Maps to HTTP 404.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string resource, object key)
        : base($"{resource} with key '{key}' was not found.")
    {
    }

    public NotFoundException(string message) : base(message)
    {
    }
}

/// <summary>Maps to HTTP 401.</summary>
public sealed class UnauthorizedException : Exception
{
    public UnauthorizedException(string message = "Authentication required.") : base(message)
    {
    }
}

/// <summary>Maps to HTTP 403.</summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base(message)
    {
    }
}

/// <summary>Maps to HTTP 409.</summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

/// <summary>Maps to HTTP 422 — business rule violation (not a validation error).</summary>
public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message)
    {
    }
}

/// <summary>Maps to HTTP 423 — account locked.</summary>
public sealed class AccountLockedException : Exception
{
    public DateTime? UnlocksAt { get; }

    public AccountLockedException(DateTime? unlocksAt)
        : base("This account is temporarily locked due to too many failed login attempts.")
    {
        UnlocksAt = unlocksAt;
    }
}