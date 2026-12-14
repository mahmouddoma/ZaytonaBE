using Microsoft.EntityFrameworkCore.Infrastructure;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Zytonaa.Api.Controllers;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;

namespace Zytonaa.Security.Tests;

// Each test owns a fresh LocalDB database. Never accepts an external connection string.
public class AdminLifecycleSqlTests
{
    private sealed class Database : IAsyncDisposable
    {
        private readonly string connection = $"Server=(localdb)\\ZytonaaStep6Fresh;Database=ZytonaaR1_{Guid.NewGuid():N};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=10";
        public ZytonaaDbContext Open() => new(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlServer(connection).Options);
        public async Task Initialize() { await using var db = Open(); await db.Database.EnsureCreatedAsync(); }
        public async ValueTask DisposeAsync() { await using var db = Open(); await db.Database.EnsureDeletedAsync(); }
    }

    private static AdminUser User() => new() { Email = $"{Guid.NewGuid():N}@example.invalid", Username = Guid.NewGuid().ToString("N"), DisplayName = "Synthetic", IsActive = true };
    private static AdminUsersController Controller(ZytonaaDbContext db, params AdminUser[] allowed)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(allowed.Select((u, i) => new KeyValuePair<string, string?>($"Admin:AllowedEmails:{i}", u.Email))).Build();
        var controller = new AdminUsersController(db, config, new PasswordHasher<AdminUser>());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) }, "test")) } };
        return controller;
    }
    private static AdminUserUpsertRequest Request(AdminUser u, bool active) => new(u.Email, u.DisplayName, active, Username: u.Username);
    private static async Task SetVersion(AdminUsersController c, ZytonaaDbContext db, Guid id)
    {
        var version = await db.AdminUsers.AsNoTracking().Where(x => x.Id == id).Select(x => x.Version).SingleAsync();
        c.Request.Headers["X-Account-Version"] = Convert.ToBase64String(version);
    }
    private static async Task Seed(Database d, params AdminUser[] users) { await using var db = d.Open(); db.AdminUsers.AddRange(users); await db.SaveChangesAsync(); }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LastActiveCannotBeDeactivated(bool self)
    {
        await using var d = new Database(); await d.Initialize(); var user = User(); await Seed(d, user);
        await using var db = d.Open(); var c = Controller(db, user);
        if (self) c.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()) }, "test"));
        await SetVersion(c, db, user.Id); var result = await c.Update(user.Id, Request(user, false), default);
        Assert.IsType<BadRequestObjectResult>(result.Result);
        await using var verify = d.Open(); Assert.True((await verify.AdminUsers.SingleAsync()).IsActive);
    }

    [Fact]
    public async Task LastActiveCannotBeDeleted()
    {
        await using var d = new Database(); await d.Initialize(); var user = User(); await Seed(d, user);
        await using var db = d.Open(); var c = Controller(db, user); await SetVersion(c, db, user.Id); Assert.IsType<BadRequestObjectResult>(await c.Delete(user.Id, default));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OneOfTwoMayBeRemoved(bool delete)
    {
        await using var d = new Database(); await d.Initialize(); var a = User(); var b = User(); await Seed(d, a, b);
        await using var db = d.Open(); var c = Controller(db, a, b);
        await SetVersion(c, db, a.Id);
        if (delete) Assert.IsType<NoContentResult>(await c.Delete(a.Id, default));
        else Assert.IsType<OkObjectResult>((await c.Update(a.Id, Request(a, false), default)).Result);
        await using var verify = d.Open(); Assert.Equal(1, await verify.AdminUsers.CountAsync(x => x.IsActive));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task ConcurrentRemovalLeavesAnActiveAdmin(bool deleteA, bool deleteB)
    {
        for (var iteration = 0; iteration < 5; iteration++)
        {
            await using var d = new Database(); await d.Initialize(); var a = User(); var b = User(); await Seed(d, a, b);
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task Run(AdminUser target, bool delete)
            {
                await using var db = d.Open(); var c = Controller(db, a, b); await SetVersion(c, db, target.Id); await start.Task;
                if (delete) await c.Delete(target.Id, default); else await c.Update(target.Id, Request(target, false), default);
            }
            var first = Run(a, deleteA); var second = Run(b, deleteB); start.SetResult();
            await Task.WhenAll(first, second);
            await using var verify = d.Open(); Assert.True(await verify.AdminUsers.AnyAsync(x => x.IsActive));
        }
    }

    [Fact]
    public async Task DeactivationRevokesSessionAndRejectionDoesNot()
    {
        await using var d = new Database(); await d.Initialize(); var a = User(); var b = User(); await Seed(d, a, b);
        await using (var setup = d.Open()) { setup.RefreshTokens.AddRange(new RefreshToken { AdminUserId = a.Id, TokenHash = Guid.NewGuid().ToString(), ExpiresAtUtc = DateTime.UtcNow.AddDays(1) }, new RefreshToken { AdminUserId = b.Id, TokenHash = Guid.NewGuid().ToString(), ExpiresAtUtc = DateTime.UtcNow.AddDays(1) }); await setup.SaveChangesAsync(); }
        await using (var db = d.Open()) { var c = Controller(db, a, b); await SetVersion(c, db, a.Id); Assert.IsType<OkObjectResult>((await c.Update(a.Id, Request(a, false), default)).Result); }
        await using (var db = d.Open()) { var c = Controller(db, a, b); await SetVersion(c, db, b.Id); Assert.IsType<BadRequestObjectResult>((await c.Update(b.Id, Request(b, false), default)).Result); }
        await using var verify = d.Open(); Assert.NotNull((await verify.RefreshTokens.SingleAsync(x => x.AdminUserId == a.Id)).RevokedAtUtc); Assert.Null((await verify.RefreshTokens.SingleAsync(x => x.AdminUserId == b.Id)).RevokedAtUtc);
    }

    [Fact]
    public async Task InactiveAccountCanBeEditedAndDeleted()
    {
        await using var d = new Database(); await d.Initialize(); var active = User(); var inactive = User(); inactive.IsActive = false; await Seed(d, active, inactive);
        await using (var db = d.Open()) { var c = Controller(db, active, inactive); await SetVersion(c, db, inactive.Id); Assert.IsType<OkObjectResult>((await c.Update(inactive.Id, Request(inactive, false), default)).Result); }
        await using (var db = d.Open()) { var c = Controller(db, active, inactive); await SetVersion(c, db, inactive.Id); Assert.IsType<NoContentResult>(await c.Delete(inactive.Id, default)); }
        await using var verify = d.Open(); Assert.True((await verify.AdminUsers.SingleAsync()).IsActive);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ContendedManagementLockCancelsOrTimesOutWithoutChanges(bool cancel)
    {
        await using var d = new Database(); await d.Initialize(); var a = User(); await Seed(d, a);
        await using var holder = d.Open();
        await using var tx = await holder.Database.BeginTransactionAsync();
        await holder.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource=N'Zytonaa.AdminManagement', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=0; IF @r < 0 THROW 51000, 'Fixture lock failed', 1;");
        await using var contender = d.Open();
        using var cts = new CancellationTokenSource();
        if (cancel) cts.CancelAfter(TimeSpan.FromSeconds(1));
        var started = System.Diagnostics.Stopwatch.StartNew();
        var error = await Assert.ThrowsAnyAsync<Exception>(() => AccountSessionLock.AcquireManagementAsync(contender, a.Id, cts.Token));
        if (cancel) Assert.True(cts.IsCancellationRequested);
        else Assert.Equal(51000, Assert.IsType<Microsoft.Data.SqlClient.SqlException>(error).Number);
        Assert.True(started.Elapsed >= TimeSpan.FromMilliseconds(500));
        if (!cancel) Assert.True(started.Elapsed >= TimeSpan.FromSeconds(14));
        await using var verify = d.Open();
        Assert.True((await verify.AdminUsers.SingleAsync()).IsActive);
        await tx.RollbackAsync();
        await using var retry = d.Open();
        await using var acquired = await AccountSessionLock.AcquireManagementAsync(retry, a.Id, CancellationToken.None);
        await acquired.RollbackAsync();
    }

    [Fact]
    public async Task StaleWritesAndDeleteAreRejectedWithoutSessionOrPasswordChanges()
    {
        await using var d = new Database(); await d.Initialize(); var a = User(); var b = User(); await Seed(d, a, b);
        await using (var setup = d.Open()) { setup.RefreshTokens.Add(new RefreshToken { AdminUserId = a.Id, TokenHash = Guid.NewGuid().ToString(), ExpiresAtUtc = DateTime.UtcNow.AddDays(1) }); await setup.SaveChangesAsync(); }
        await using var first = d.Open(); await using var second = d.Open();
        var c1 = Controller(first, a, b); var c2 = Controller(second, a, b);
        await SetVersion(c1, first, a.Id); await SetVersion(c2, second, a.Id);
        Assert.IsType<OkObjectResult>((await c1.Update(a.Id, Request(a, false), default)).Result);
        var stale = Request(a, true) with { TemporaryPassword = "SyntheticPassword123!" };
        Assert.IsType<ConflictObjectResult>((await c2.Update(a.Id, stale, default)).Result);
        Assert.IsType<ConflictObjectResult>(await c2.Delete(a.Id, default));
        await using var verify = d.Open(); var actual = await verify.AdminUsers.SingleAsync(x => x.Id == a.Id);
        Assert.False(actual.IsActive); Assert.Null(actual.PasswordHash); Assert.NotNull((await verify.RefreshTokens.SingleAsync()).RevokedAtUtc);
    }

    [Fact]
    public async Task SimultaneousWritesWithSameVersionHaveOneWinner()
    {
        await using var d = new Database(); await d.Initialize(); var a = User(); var b = User(); await Seed(d, a, b);
        await using var db1 = d.Open(); await using var db2 = d.Open(); var c1 = Controller(db1, a, b); var c2 = Controller(db2, a, b);
        await SetVersion(c1, db1, a.Id); await SetVersion(c2, db2, a.Id);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<IActionResult?> Run(AdminUsersController c, string name) { await gate.Task; return (await c.Update(a.Id, Request(a, true) with { DisplayName = name }, default)).Result; }
        var first = Run(c1, "first"); var second = Run(c2, "second"); gate.SetResult(); var results = await Task.WhenAll(first, second);
        Assert.Single(results.OfType<OkObjectResult>()); Assert.Single(results.OfType<ConflictObjectResult>());
    }

    [Fact]
    public async Task RowVersionMigrationUpgradesExistingDatabase()
    {
        await using var d = new Database();
        await using (var db = d.Open())
        {
            var migrator = db.Database.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>();
            await migrator.MigrateAsync("20261212144122_Step8BProductOrdering");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO AdminUsers (Id, Email, DisplayName, RoleName, IsActive, CreatedAtUtc, MustChangePassword) VALUES (NEWID(), 'migration@example.invalid', 'Migration', 'Admin', 1, SYSUTCDATETIME(), 1)");
            await migrator.MigrateAsync();
            Assert.Equal(8, (await db.AdminUsers.SingleAsync()).Version.Length);
        }
    }

    [Fact]
    public async Task MissingVersionFailsClosed()
    {
        await using var d = new Database(); await d.Initialize(); var a = User(); await Seed(d, a);
        await using var db = d.Open(); var c = Controller(db, a);
        Assert.Equal(428, Assert.IsType<ObjectResult>((await c.Update(a.Id, Request(a, false), default)).Result).StatusCode);
        Assert.Equal(428, Assert.IsType<ObjectResult>(await c.Delete(a.Id, default)).StatusCode);
    }

    [Fact]
    public async Task FailedSessionWriteRollsBackDeactivation()
    {
        await using var d = new Database(); await d.Initialize(); var a = User(); var b = User(); await Seed(d, a, b);
        await using (var setup = d.Open())
        {
            setup.RefreshTokens.Add(new RefreshToken { AdminUserId = a.Id, TokenHash = Guid.NewGuid().ToString(), ExpiresAtUtc = DateTime.UtcNow.AddDays(1) }); await setup.SaveChangesAsync();
            await setup.Database.ExecuteSqlRawAsync("CREATE TRIGGER R1FailSession ON RefreshTokens AFTER UPDATE AS THROW 51001, 'Synthetic failure', 1;");
        }
        await using (var db = d.Open()) { var c = Controller(db, a, b); await SetVersion(c, db, a.Id); await Assert.ThrowsAnyAsync<Exception>(() => c.Update(a.Id, Request(a, false), default)); }
        await using var verify = d.Open(); Assert.True((await verify.AdminUsers.SingleAsync(x => x.Id == a.Id)).IsActive); Assert.Null((await verify.RefreshTokens.SingleAsync()).RevokedAtUtc);
    }
}
