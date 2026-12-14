using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Data;
using Zytonaa.Api.Entities;
namespace Zytonaa.Security.Tests;
public class Fr01SqliteProbe
{
 [Fact] public async Task TrackedAccountChangesAdvanceVersionAndRejectStaleWrite()
 {
  await using var c = new SqliteConnection("Data Source=:memory:"); await c.OpenAsync();
  var options = new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlite(c).Options;
  await using (var setup = new ZytonaaDbContext(options)) { await setup.Database.EnsureCreatedAsync(); setup.AdminUsers.Add(new AdminUser { Email="synthetic@example.invalid", DisplayName="Test" }); await setup.SaveChangesAsync(); }
  await using var first = new ZytonaaDbContext(options); await using var second = new ZytonaaDbContext(options);
  var a = await first.AdminUsers.SingleAsync(); var b = await second.AdminUsers.SingleAsync(); var before = a.Version.ToArray();
  a.DisplayName = "First"; await first.SaveChangesAsync(); Assert.False(before.SequenceEqual(a.Version));
  b.DisplayName = "Stale"; await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
 }
}
