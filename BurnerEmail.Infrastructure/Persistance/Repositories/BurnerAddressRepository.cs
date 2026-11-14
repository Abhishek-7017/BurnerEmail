using BurnerEmail.Domain.Entities;
using BurnerEmail.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BurnerEmail.Infrastructure.Persistance.Repositories;

public sealed class BurnerAddressRepository(AppDbContext context, ILogger<BurnerAddressRepository> logger) : IBurnerAddressRepository
{
    private readonly AppDbContext _context = context;
    private readonly ILogger<BurnerAddressRepository> _logger = logger;
    public async Task AddAsync(
        BurnerAddress burnerAddress,
        CancellationToken cancellationToken = default)
    {
        await _context.BurnerAddress.AddAsync(burnerAddress, cancellationToken);
    }

    public Task<BurnerAddress?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.BurnerAddress.FirstOrDefaultAsync(
                x => x.Id == id &&
                     x.DeletedAtUtc == null,
                cancellationToken);
    }

    public Task<bool> ExistsAsync(string localPart, string domain, CancellationToken cancellationToken = default)
    {
        return _context.BurnerAddress.AnyAsync(
                x =>
                    x.LocalPart == localPart &&
                    x.Domain == domain &&
                    x.DeletedAtUtc == null,
                cancellationToken);
    }

    public Task<int> CountActiveByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.BurnerAddress.CountAsync(
                x =>
                    x.UserId == userId &&
                    x.Status == Domain.Enums.BurnerAddressStatus.Active &&
                    x.DeletedAtUtc == null,
                cancellationToken);
    }

}
