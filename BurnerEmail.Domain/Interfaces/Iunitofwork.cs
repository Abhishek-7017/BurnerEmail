namespace BurnerEmail.Domain.Interfaces;

public interface IUnitOfWork
{
    /// <summary>
    /// Persists all pending changes and dispatches any collected domain events.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken token = default);
}