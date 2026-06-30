using Users.API.Models.Entities;
using Users.API.Repositories.Interfaces;

namespace Users.API.Repositories.Interfaces;


public interface IUnitOfWork : IAsyncDisposable
{
    IGenericRepository<UserProfile> Profiles { get; }
    IGenericRepository<Role> Roles { get; }
    IGenericRepository<UserRole> UserRoles { get; }

    // Commits all pending changes to the database.
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    // Begins a database transaction.
    Task BeginTransactionAsync(CancellationToken ct = default);

    // Commits the current transaction.
    Task CommitTransactionAsync(CancellationToken ct = default);

    // Rolls back the current transaction.
    Task RollbackTransactionAsync(CancellationToken ct = default);
}
