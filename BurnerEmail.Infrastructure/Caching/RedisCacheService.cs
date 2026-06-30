using BurnerEmail.Application.Common.Interfaces;

namespace BurnerEmail.Infrastructure.Caching;

public class RedisCacheService : ICacheService
{
    public Task DeleteAsync(string key, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task<bool> ExistsAsync(string key, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken token = default)
    {
        throw new NotImplementedException();
    }
}
