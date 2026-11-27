using LibraryHub.Application.Abstractions.Persistence;
using LibraryHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryHub.Infrastructure.Persistence.Repositories;

// DAY 3 - generic repository: Add/Remove only change the tracked state; nothing hits the database until IUnitOfWork.SaveChangesAsync.
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly LibraryDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(LibraryDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FindAsync([id], cancellationToken);
    }

    public virtual async Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().ToListAsync(cancellationToken);
    }

    public virtual void Add(T entity)
    {
        DbSet.Add(entity);
    }

    public virtual void Remove(T entity)
    {
        DbSet.Remove(entity);
    }
}