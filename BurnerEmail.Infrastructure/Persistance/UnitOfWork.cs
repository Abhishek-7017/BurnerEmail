using BurnerEmail.Domain.Interfaces;

namespace BurnerEmail.Infrastructure.Persistance;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    public UnitOfWork(AppDbContext context)
    {
        this._context = context;
    }


    public Task<int> SaveChangesAsync(CancellationToken token = default)
    {

        return _context.SaveChangesAsync(token);
    }
}
