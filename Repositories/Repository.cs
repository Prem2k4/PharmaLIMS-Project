using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Data;

namespace PharmaLIMS.Repositories;

/// <inheritdoc />
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly ApplicationDbContext Context;

    public Repository(ApplicationDbContext context) => Context = context;

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await Context.Set<T>().FindAsync(new object[] { id }, ct);

    public virtual async Task<T?> GetByIdUntrackedAsync(int id, CancellationToken ct = default)
        => await Context.Set<T>().AsNoTracking().FirstOrDefaultAsync(e => EF.Property<int>(e, "Id") == id, ct);

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
        => await Context.Set<T>().ToListAsync(ct);

    public virtual async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => await Context.Set<T>().Where(predicate).ToListAsync(ct);

    public virtual async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        await Context.Set<T>().AddAsync(entity, ct);
        return entity;
    }

    public virtual async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken ct = default)
        => await Context.Set<T>().AddRangeAsync(entities, ct);

    public virtual void Update(T entity) => Context.Set<T>().Update(entity);

    /// <summary>Marks for deletion; the DbContext converts this to a soft delete.</summary>
    public virtual void Remove(T entity) => Context.Set<T>().Remove(entity);

    public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
    {
        var query = Context.Set<T>().AsQueryable();
        if (predicate is not null)
            query = query.Where(predicate);
        return await query.CountAsync(ct);
    }

    public virtual async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => await Context.Set<T>().AnyAsync(predicate, ct);

    public IQueryable<T> Query() => Context.Set<T>();
}
