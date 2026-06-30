using BurnerEmail.Domain.Entities;
using BurnerEmail.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BurnerEmail.Infrastructure.Persistance.Repositories;

public class UserRepository(AppDbContext context, ILogger<UserRepository> logger) : IUserRepository
{
    private readonly AppDbContext _context = context;
    private readonly ILogger<UserRepository> _logger = logger;

    public async Task AddAsync(User user, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        try
        {
            await _context.Users.AddAsync(user, token);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add user with email {Email}", user.Email);
            throw;
        }
    }

    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        try
        {
            email = email.Trim().ToLowerInvariant();

            return await _context.Users.AnyAsync(x => x.Email == email, token);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed checking existence of user {Email}",
                email);

            throw ;
        }
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        try
        {
            email = email.Trim().ToLowerInvariant();
            return await _context.Users.FirstOrDefaultAsync(x => x.Email == email, token);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,"Failed retrieving user with email {Email}",email);
            throw ;
        }
    }

    public async Task<User?> GetByVerificationTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Users.FirstOrDefaultAsync(x => x.EmailVerificationToken == token, cancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to verify the user");
            throw ;
        }
    }
    public async Task<User?> GetByIdAsync(Guid id, CancellationToken token = default)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("User Id cannot be empty.",nameof(id));

        try
        {
            return await _context.Users.FirstOrDefaultAsync(x => x.Id == id, token);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,"Failed retrieving user {UserId}",id);

            throw ;
        }
    }

    public void Remove(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        try
        {
            _context.Users.Update(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,"Failed updating user {UserId}",user.Id);

            throw ;
        }
    }

    public void Update(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        try
        {
            _context.Users.Update(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,"Failed updating user {UserId}", user.Id);

            throw;
            //throw new RepositoryException("Unable to update user.",ex);
        }
    }
}
