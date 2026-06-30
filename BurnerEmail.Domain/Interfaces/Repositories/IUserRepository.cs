using BurnerEmail.Domain.Entities;

namespace BurnerEmail.Domain.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken token = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken token = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken token = default);
    Task<User?> GetByVerificationTokenAsync(string token, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken token = default);
    void Update(User user);
    void Remove(User user);
}