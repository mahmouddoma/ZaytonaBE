using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Zytonaa.Api.Data;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;

namespace Zytonaa.Security.Tests;

public class SessionQueryTests
{
    private const string Connection = "Server=(localdb)\\ZytonaaStep6Fresh;Database=ZytonaaStep6Fresh_Acceptance_20261210;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=10";

    [Fact]
    public async Task ValidationUsesOneFreshQueryAndRetainsEveryAccountBoundary()
    {
        var counter = new QueryCounter();
        await using var db = new ZytonaaDbContext(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlServer(Connection).AddInterceptors(counter).Options);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = new AdminUser { Email = $"step8-{Guid.NewGuid():N}@example.invalid", Username = $"step8-{Guid.NewGuid():N}", DisplayName = "Synthetic", PasswordHash = "not-a-login-password-hash", MustChangePassword = false };
        var token = new RefreshToken { AdminUserId = user.Id, TokenHash = Guid.NewGuid().ToString("N"), ExpiresAtUtc = DateTime.UtcNow.AddDays(1) };
        db.AddRange(user, token);await db.SaveChangesAsync();
        async Task Check(bool expected, string? email = null, string? session = null)
        {
            counter.Count = 0;
            Assert.Equal(expected, await AdminSessionValidation.IsCurrentAsync(db, user.Id, email ?? user.Email, session ?? token.TokenHash, default));
            Assert.Equal(1, counter.Count);
        }
        await Check(true);
        await Check(false, user.Email.ToUpperInvariant());
        await Check(false, session: "wrong-session");
        user.RoleName = "admin";await db.SaveChangesAsync();await Check(false);
        user.RoleName = "Admin ";await db.SaveChangesAsync();await Check(false);
        user.RoleName = "Admin";user.IsActive = false;await db.SaveChangesAsync();await Check(false);
        user.IsActive = true;user.MustChangePassword = true;await db.SaveChangesAsync();await Check(false);
        user.MustChangePassword = false;user.PasswordHash = null;await db.SaveChangesAsync();await Check(false);
        user.PasswordHash = "synthetic";token.RevokedAtUtc = DateTime.UtcNow;await db.SaveChangesAsync();await Check(false);
        token.RevokedAtUtc = null;token.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-5);await db.SaveChangesAsync();await Check(false);
        await transaction.RollbackAsync();
    }

    private sealed class QueryCounter : DbCommandInterceptor
    {
        public int Count { get; set; }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Count++;return ValueTask.FromResult(result);
        }
    }
}
