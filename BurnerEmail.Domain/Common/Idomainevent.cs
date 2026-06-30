using MediatR;

namespace BurnerEmail.Domain.Common;

/// <summary>
/// Marker interface for domain events.
/// Domain events are dispatched via EF Core SaveChanges interceptor
/// so handlers run inside the same transaction.
/// </summary>
public interface IDomainEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
}