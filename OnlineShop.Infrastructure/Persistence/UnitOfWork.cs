using OnlineShop.Application.Abstractions;

namespace OnlineShop.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly OnlineShopDbContext _context;

    public UnitOfWork(OnlineShopDbContext context)
    {
        _context = context;
    }

    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}