using System.Linq.Expressions;
using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;

namespace Users.API.Repositories.Interfaces;


public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<IEnumerable<T>> GetAllAsync(CancellationToken ct = default);
    Task<PagedResult<T>> GetPagedAsync(
        QueryParameters parameters,
        IEnumerable<string> allowedColumns,
        Expression<Func<T, bool>>? additionalFilter = null,
        CancellationToken ct = default);

    Task<T> AddAsync(T entity, CancellationToken ct = default);

    void Update(T entity);

    void Delete(T entity);

    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);

    IQueryable<T> Query();
}
