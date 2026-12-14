using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Zytonaa.Api.Data;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Middleware;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;

// Unit checks only: no database connection and no substitute database/provider.
var count = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAIL: {name}");
    Console.WriteLine($"PASS: {name}");
    count++;
}
var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:Issuer"] = "Step6.Unit", ["Jwt:Audience"] = "Step6.Unit.Admin", ["Jwt:AccessTokenMinutes"] = "15",
}).Build();
var key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
var tokens = new TokenService(config, key);
var user = new AdminUser { Email = "unit@example.invalid", DisplayName = "Unit", MustChangePassword = false };
var refresh = tokens.CreateRefreshToken();
var auth = tokens.CreateAuthResponse(user, refresh);
var jwt = new JwtSecurityTokenHandler().ReadJwtToken(auth.AccessToken);
Check(jwt.Claims.Single(x => x.Type == "session").Value == tokens.HashToken(refresh), "access token is bound to hashed refresh session");
Check(!jwt.Claims.Any(x => x.Value == refresh), "raw refresh token excluded from JWT");
Check(jwt.Claims.Any(x => x.Type == "auth_method" && x.Value == "password"), "password authentication method claim");
Check(jwt.ValidTo > DateTime.UtcNow.AddMinutes(14) && jwt.ValidTo <= DateTime.UtcNow.AddMinutes(15), "configured JWT expiration");
Check(auth.ExpiresInSeconds == 900, "expiry response matches token lifetime");
var handler = new JwtSecurityTokenHandler();
var validation = new TokenValidationParameters
{
    ValidateIssuer = true, ValidIssuer = "Step6.Unit", ValidateAudience = true, ValidAudience = "Step6.Unit.Admin",
    ValidateLifetime = true, ValidateIssuerSigningKey = true, IssuerSigningKey = key, ClockSkew = TimeSpan.FromMinutes(1),
};
handler.ValidateToken(auth.AccessToken, validation, out _);
Check(true, "fresh access JWT validates");
var expired = handler.WriteToken(new JwtSecurityToken("Step6.Unit", "Step6.Unit.Admin", expires: DateTime.UtcNow.AddMinutes(-2), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
try { handler.ValidateToken(expired, validation, out _); Check(false, "expired token rejected"); }
catch (SecurityTokenExpiredException) { Check(true, "expired token rejected beyond one-minute skew"); }
var policies = new AuthorizationOptions();
AdminAuthorizationOptions.AddAdminPolicies(policies);
var authorization = new DefaultAuthorizationService(new DefaultAuthorizationPolicyProvider(Options.Create(policies)),
    new DefaultAuthorizationHandlerProvider([new Microsoft.AspNetCore.Authorization.Infrastructure.PassThroughAuthorizationHandler()]),
    NullLogger<DefaultAuthorizationService>.Instance, new DefaultAuthorizationHandlerContextFactory(), new DefaultAuthorizationEvaluator(), Options.Create(policies));
var setup = new ClaimsPrincipal(new ClaimsIdentity([new Claim("scope", "change_password"), new Claim("auth_method", "password")], "Bearer"));
foreach (var policy in new[] { AuthPolicies.AdminOnly, AuthPolicies.DashboardRead, AuthPolicies.ManageContent, AuthPolicies.ManageUsers, AuthPolicies.ManageMessages, AuthPolicies.ManageTranslations, AuthPolicies.ReadAudit })
    Check(!(await authorization.AuthorizeAsync(setup, null, policy)).Succeeded, $"setup principal denied {policy}");

using var db = new ZytonaaDbContext(new DbContextOptionsBuilder<ZytonaaDbContext>()
    .UseSqlServer("Server=(localdb)\\ZytonaaStep6;Database=ZytonaaStep6_UnitNeverConnected;Integrated Security=true;TrustServerCertificate=true").Options);
Check(!db.Database.HasPendingModelChanges(), "SQL Server migration snapshot matches current EF model (offline)");
var expectedMigrations = new[]
{
    "20260516061639_InitialCreate",
    "20261205000000_AddAdminPasswords",
    "20261205010000_AddInstagramUrl",
    "20261212144122_Step8BProductOrdering",
    "20261214150347_AdminUserRowVersion",
};
Check(db.Database.GetMigrations().SequenceEqual(expectedMigrations, StringComparer.Ordinal), "exact ordered EF migrations discovered (offline)");
var sql = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
Check(sql.Contains("PasswordHash") && sql.Contains("MustChangePassword") && sql.Contains("InstagramUrl") && sql.Contains("IX_AdminUsers_Username"), "SQL Server migration script contains password and Instagram schema (not applied)");

var files = new FileStorageService(config, new UnitEnvironment(), db);
async Task Reject(byte[] bytes, string name, string mime, string kind, string reason)
{
    using var stream = new MemoryStream(bytes);
    var file = new FormFile(stream, 0, bytes.Length, "File", name) { Headers = new HeaderDictionary(), ContentType = mime };
    try { await files.SaveAsync(file, kind, null, default); Check(false, reason); }
    catch (InvalidOperationException) { Check(true, reason); }
}
await Reject([], "empty.png", "image/png", "Image", "empty upload rejected before storage");
await Reject([1, 2, 3], "script.svg", "image/svg+xml", "Image", "SVG upload rejected before storage");
await Reject([1, 2, 3], "fake.png", "image/png", "Image", "fake PNG signature rejected before storage");
await Reject([1, 2, 3], "fake.pdf", "application/pdf", "Pdf", "fake PDF signature rejected before storage");
await Reject([0x25, 0x50, 0x44, 0x46], "wrong.pdf", "text/html", "Pdf", "PDF MIME mismatch rejected before storage");
await Reject(new byte[5 * 1024 * 1024 + 1], "large.png", "image/png", "Image", "image size limit enforced before storage");
var oversizedPng = new byte[24];
new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }.CopyTo(oversizedPng, 0);
System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(oversizedPng.AsSpan(16, 4), 5000);
System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(oversizedPng.AsSpan(20, 4), 1);
await Reject(oversizedPng, "wide.png", "image/png", "Image", "PNG dimensions enforced before storage");
var context = new DefaultHttpContext();
context.Response.Body = new MemoryStream();
await new ExceptionHandlingMiddleware(_ => throw new DbUpdateException("sensitive-sql-detail"), NullLogger<ExceptionHandlingMiddleware>.Instance).InvokeAsync(context);
context.Response.Body.Position = 0;
var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
Check(context.Response.StatusCode == 400 && !body.Contains("sensitive-sql-detail"), "database exception details excluded from HTTP response");
Console.WriteLine($"{count} unit checks passed. SQL Server acceptance NOT executed by this runner.");

sealed class UnitEnvironment : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "SecurityChecks";
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string WebRootPath { get; set; } = Path.GetTempPath();
    public string EnvironmentName { get; set; } = "Development";
    public string ContentRootPath { get; set; } = Path.GetTempPath();
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
