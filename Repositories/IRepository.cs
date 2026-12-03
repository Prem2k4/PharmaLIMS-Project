using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PharmaLIMS.Data;

namespace PharmaLIMS.Repositories;

/// <summary>
/// Generic repository contract. All queries are async and tracked unless
/// noted. Soft-deleted rows are excluded by the DbContext global filters.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<T?> GetByIdUntrackedAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    /// <summary>Composable queryable for advanced filtering/projection.</summary>
    IQueryable<T> Query();
}
