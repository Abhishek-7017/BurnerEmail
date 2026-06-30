namespace BurnerEmail.Application.Common.Interfaces;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken token = default);
    Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken token = default);
    Task DeleteAsync(string key, CancellationToken token = default);
    Task<bool> ExistsAsync(string key, CancellationToken token = default);
}
