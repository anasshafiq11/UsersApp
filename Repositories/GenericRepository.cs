using System.Linq.Expressions;
using Users.API.Data;
using Users.API.Helpers;
using Users.API.Models.DTOs.Request;
using Users.API.Models.DTOs.Response;
using Users.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Users.API.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _dbSet.FindAsync([id], cancellationToken: ct);

    public async Task<IEnumerable<T>> GetAllAsync(CancellationToken ct = default)
        => await _dbSet.AsNoTracking().ToListAsync(ct);

    public async Task<PagedResult<T>> GetPagedAsync(
        QueryParameters parameters,
        IEnumerable<string> allowedColumns,
        Expression<Func<T, bool>>? additionalFilter = null,
        CancellationToken ct = default)
    {
        IQueryable<T> query = _dbSet.AsNoTracking();

        if (additionalFilter != null)
            query = query.Where(additionalFilter);

        query = QueryHelper.ApplyQuery(query, parameters, allowedColumns);

        var (totalCount, items) = await QueryHelper.ToPagedListAsync(
            query,
            parameters.PageNumber,
            parameters.PageSize,
            countAsync: (q, token) => q.CountAsync(token),
            toListAsync: (q, token) => q.ToListAsync(token),
            ct);

        return PagedResult<T>.Create(items, totalCount, parameters.PageNumber, parameters.PageSize);
    }

    public IQueryable<T> Query() => _dbSet.AsNoTracking();

    public async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => await _dbSet.AnyAsync(predicate, ct);

    public async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
        => predicate is null
            ? await _dbSet.CountAsync(ct)
            : await _dbSet.CountAsync(predicate, ct);


    public async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        await _dbSet.AddAsync(entity, ct);
        return entity;
    }

    public void Update(T entity) => _dbSet.Update(entity);

    public void Delete(T entity) => _dbSet.Remove(entity);
}
