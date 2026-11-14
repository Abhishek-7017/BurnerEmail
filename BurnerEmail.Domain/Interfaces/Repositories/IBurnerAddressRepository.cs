using BurnerEmail.Domain.Entities;

namespace BurnerEmail.Domain.Interfaces.Repositories;

public interface IBurnerAddressRepository
{
    Task AddAsync(BurnerAddress burnerAddress, CancellationToken cancellationToken = default);

    Task<BurnerAddress?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string localPart, string domain, CancellationToken cancellationToken = default);

    Task<int> CountActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
