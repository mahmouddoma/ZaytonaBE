using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Zytonaa.Api.Data;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Services;

namespace Zytonaa.Security.Tests;

public class AdminLifecycleHttpTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        readonly string connection = $"Server=(localdb)\\ZytonaaStep6Fresh;Database=ZytonaaR1Http_{Guid.NewGuid():N};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=10";
        readonly string key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        readonly List<Process> hosts = [];
        public AdminUser A = NewUser("r1a"), B = NewUser("r1b");
        public string TokenA = "", TokenB = "", NoPermission = "";
        public HttpClient First = null!, Second = null!;
        static AdminUser NewUser(string name) => new() { Email = name + "@example.invalid", Username = name, DisplayName = name, PasswordHash = "synthetic", MustChangePassword = false };
        public ZytonaaDbContext Open() => new(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlServer(connection).Options);
        public async Task Start()
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Jwt:Issuer"]="R1Test", ["Jwt:Audience"]="R1Test" }).Build();
            var signing = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var tokens = new TokenService(config, signing);
            await using (var db = Open())
            {
                await db.Database.EnsureCreatedAsync(); db.AdminUsers.AddRange(A, B);
                foreach (var user in new[] { A, B })
                {
                    var refresh = tokens.CreateRefreshToken();
                    db.RefreshTokens.Add(new RefreshToken { AdminUserId = user.Id, TokenHash = tokens.HashToken(refresh), ExpiresAtUtc = DateTime.UtcNow.AddHours(1) });
                    var token = tokens.CreateAuthResponse(user, refresh).AccessToken;
                    if (user == A) TokenA = token; else TokenB = token;
                }
                await db.SaveChangesAsync();
            }
            var source = new JwtSecurityTokenHandler().ReadJwtToken(TokenA);
            var claims = source.Claims.Where(c => c.Type != "permission").ToArray();
            NoPermission = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("R1Test", "R1Test", claims, expires: DateTime.UtcNow.AddMinutes(10), signingCredentials: new SigningCredentials(signing, SecurityAlgorithms.HmacSha256)));
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName, "Zytonaa.Backend.slnx"))) root = root.Parent;
            if (root == null) throw new InvalidOperationException("Backend root not found");
            var api = Path.Combine(root.FullName, "src", "Zytonaa.Api");
            async Task<HttpClient> Launch()
            {
                var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(); var port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
                var start = new ProcessStartInfo("dotnet") { WorkingDirectory = api, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add(Path.Combine(api, "bin", "Release", "net10.0", "Zytonaa.Api.dll"));
                start.Environment["ASPNETCORE_ENVIRONMENT"]="Development"; start.Environment["ASPNETCORE_URLS"]=$"http://127.0.0.1:{port}";
                start.Environment["Database__UseSqlite"]="false"; start.Environment["Database__RunMigrationsOnStartup"]="false";
                start.Environment["ConnectionStrings__DefaultConnection"]=connection; start.Environment["Jwt__SigningKey"]=key;
                start.Environment["Jwt__Issuer"]="R1Test"; start.Environment["Jwt__Audience"]="R1Test";
                start.Environment["Admin__AllowedEmails__0"]=A.Email; start.Environment["Admin__AllowedEmails__1"]=B.Email;
                var p = Process.Start(start)!; hosts.Add(p); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(30) };
                for (int i=0;i<100;i++) { if(p.HasExited) throw new Exception("API host exited"); try { if ((await client.GetAsync("/health/live")).IsSuccessStatusCode) return client; } catch (HttpRequestException) { } await Task.Delay(100); }
                throw new Exception("API host did not become ready");
            }
            First = await Launch(); Second = await Launch();
        }
        public async ValueTask DisposeAsync()
        {
            First?.Dispose(); Second?.Dispose(); foreach (var p in hosts) { if (!p.HasExited) { p.Kill(true); await p.WaitForExitAsync(); } p.Dispose(); }
            await using var db = Open(); await db.Database.EnsureDeletedAsync();
        }
        public static async Task<HttpResponseMessage> Send(HttpClient client, string token, AdminUser target, bool delete)
        {
            using var req = new HttpRequestMessage(delete ? HttpMethod.Delete : HttpMethod.Put, "/api/admin/users/" + target.Id);
            req.Headers.Add("X-Account-Version", Convert.ToBase64String(target.Version));
            if (token.Length > 0) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (!delete) req.Content = JsonContent.Create(new { target.Email, target.Username, target.DisplayName, IsActive = false });
            return await client.SendAsync(req);
        }
    }

    [Fact]
    public async Task HttpAuthorizationSessionsAuditAndRejection()
    {
        await using var f = new Fixture(); await f.Start();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Fixture.Send(f.First, "", f.A, false)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Fixture.Send(f.First, f.NoPermission, f.A, false)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Fixture.Send(f.First, f.TokenA, f.B, false)).StatusCode);
        var rejected = await Fixture.Send(f.First, f.TokenA, f.A, false);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Contains("At least one active admin must remain.", await rejected.Content.ReadAsStringAsync());
        using var me = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me"); me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.TokenA);
        Assert.Equal(HttpStatusCode.OK, (await f.First.SendAsync(me)).StatusCode);
        using var revoked = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me"); revoked.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.TokenB);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.First.SendAsync(revoked)).StatusCode);
        await using var db = f.Open();
        Assert.Null((await db.RefreshTokens.SingleAsync(x => x.AdminUserId == f.A.Id)).RevokedAtUtc);
        Assert.NotNull((await db.RefreshTokens.SingleAsync(x => x.AdminUserId == f.B.Id)).RevokedAtUtc);
        Assert.Single(await db.AuditLogs.Where(x => x.Action.StartsWith("PUT /api/admin/users/")).ToListAsync());
    }

    [Fact]
    public async Task HttpRejectsMissingAndStaleVersionsAcrossHosts()
    {
        await using var f = new Fixture(); await f.Start();
        using var missing = new HttpRequestMessage(HttpMethod.Delete, "/api/admin/users/" + f.B.Id);
        missing.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.TokenA);
        Assert.Equal((HttpStatusCode)428, (await f.First.SendAsync(missing)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Fixture.Send(f.First, f.TokenA, f.B, false)).StatusCode);
        var conflict = await Fixture.Send(f.Second, f.TokenA, f.B, false);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Contains("account_version_conflict", await conflict.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await Fixture.Send(f.Second, f.TokenA, f.B, true)).StatusCode);
    }

    [Fact]
    public async Task HttpSessionWriteFailureRollsBackAccountAndSession()
    {
        await using var f = new Fixture(); await f.Start();
        await using (var setup = f.Open()) await setup.Database.ExecuteSqlRawAsync("CREATE TRIGGER R1HttpFailSession ON RefreshTokens AFTER UPDATE AS THROW 51001, 'Synthetic failure', 1;");
        var response = await Fixture.Send(f.First, f.TokenA, f.B, false);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("The change could not be saved", await response.Content.ReadAsStringAsync());
        await using var verify = f.Open();
        Assert.True((await verify.AdminUsers.SingleAsync(x => x.Id == f.B.Id)).IsActive);
        Assert.Null((await verify.RefreshTokens.SingleAsync(x => x.AdminUserId == f.B.Id)).RevokedAtUtc);
        Assert.Empty(await verify.AuditLogs.Where(x => x.Action.StartsWith("PUT /api/admin/users/")).ToListAsync());
    }

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)] [InlineData(true, true)]
    public async Task TwoHostsConcurrentRemovalsLeaveOneAdmin(bool deleteA, bool deleteB)
    {
        await using var f = new Fixture(); await f.Start();
        await using var holder = f.Open(); await using var tx = await holder.Database.BeginTransactionAsync();
        await holder.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource=N'Zytonaa.AdminManagement', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=0; IF @r < 0 THROW 51000, 'Fixture lock failed', 1;");
        var first = Fixture.Send(f.First, f.TokenB, f.A, deleteA); var second = Fixture.Send(f.Second, f.TokenA, f.B, deleteB);
        await Task.Delay(2000); Assert.False(first.IsCompleted); Assert.False(second.IsCompleted); await tx.CommitAsync();
        var responses = await Task.WhenAll(first, second);
        Assert.Single(responses, x => x.IsSuccessStatusCode); var denied = Assert.Single(responses, x => x.StatusCode == HttpStatusCode.BadRequest);
        Assert.Contains("At least one active admin must remain.", await denied.Content.ReadAsStringAsync());
        await using var verify = f.Open(); var remaining = await verify.AdminUsers.SingleAsync(x => x.IsActive);
        Assert.Null((await verify.RefreshTokens.SingleAsync(x => x.AdminUserId == remaining.Id)).RevokedAtUtc);
    }
}
