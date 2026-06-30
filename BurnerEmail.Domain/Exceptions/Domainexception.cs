namespace BurnerEmail.Domain.Exceptions;

/// <summary>Base for all domain-layer exceptions.</summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}

public sealed class UserSuspendedException(Guid userId)
    : DomainException($"User {userId} is suspended.");

public sealed class UserDeletedException(Guid userId)
    : DomainException($"User {userId} has been deleted.");

public sealed class UserNotFoundException(Guid userId)
    : DomainException($"User {userId} was not found.");

public sealed class InvalidEmailAddressException(string email)
    : DomainException($"'{email}' is not a valid email address.");

public sealed class PlanLimitExceededException(string message)
    : DomainException(message);