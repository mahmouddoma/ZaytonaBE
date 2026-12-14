using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Zytonaa.Api.Data;

namespace Zytonaa.Api.Security;

// Every session issuer and revoker takes the same database row lock first.
// SQL Server owns the lock through commit, including across API processes.
public static class AccountSessionLock
{
    public static async Task<IDbContextTransaction> AcquireAsync(ZytonaaDbContext db, Guid id, CancellationToken ct)
        => await AcquireAsync(db, id, false, ct);

    // Management operations take the global lock before the per-account lock.
    // The lock is owned by the transaction and shared across application instances.
    public static async Task<IDbContextTransaction> AcquireManagementAsync(ZytonaaDbContext db, Guid id, CancellationToken ct)
        => await AcquireAsync(db, id, true, ct);

    private static async Task<IDbContextTransaction> AcquireAsync(ZytonaaDbContext db, Guid id, bool management, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            if (db.Database.IsSqlServer())
            {
                if (management)
                    await db.Database.ExecuteSqlRawAsync("DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource = N'Zytonaa.AdminManagement', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000; IF @result < 0 THROW 51000, 'Could not acquire administrator management lock.', 1;", ct);
                await db.Database.SqlQuery<Guid>($"SELECT Id AS Value FROM AdminUsers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}").ToListAsync(ct);
            }
            // Preserve the pre-existing Development SQLite option. Its provider
            // acquires a database write lock when opening this transaction.
            // All security acceptance and concurrency certification use SQL Server.
            else if (!db.Database.IsSqlite())
                throw new NotSupportedException("Unsupported session transaction provider.");
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
}
