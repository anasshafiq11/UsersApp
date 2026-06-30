using Users.API.Data;
using Users.API.Models.Entities;
using Users.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace Users.API.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;

    private IGenericRepository<UserProfile>? _profiles;
    private IGenericRepository<Role>? _roles;
    private IGenericRepository<UserRole>? _userRoles;

    public UnitOfWork(ApplicationDbContext context) => _context = context;

    public IGenericRepository<UserProfile> Profiles
        => _profiles ??= new GenericRepository<UserProfile>(_context);

    public IGenericRepository<Role> Roles
        => _roles ??= new GenericRepository<Role>(_context);

    public IGenericRepository<UserRole> UserRoles
        => _userRoles ??= new GenericRepository<UserRole>(_context);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
        => _transaction = await _context.Database.BeginTransactionAsync(ct);

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("No active transaction to commit.");
        await _transaction.CommitAsync(ct);
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is not null)
            await _transaction.RollbackAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
            await _transaction.DisposeAsync();
        await _context.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
