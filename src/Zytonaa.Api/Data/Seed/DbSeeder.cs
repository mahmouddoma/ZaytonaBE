using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;

namespace Zytonaa.Api.Data.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ZytonaaDbContext>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        if (db.Database.IsSqlite())
        {
            await db.Database.EnsureCreatedAsync(cancellationToken);
            await EnsureSqlitePasswordColumnsAsync(db, cancellationToken);
            await EnsureSqliteMainInfoColumnsAsync(db, cancellationToken);
        }
        else
            await db.Database.MigrateAsync(cancellationToken);

        var displayName = configuration["Admin:InitialDisplayName"] ?? "Zytonaa Admin";
        foreach (var adminEmail in AdminAccess.GetAllowedEmails(configuration))
        {
            if (await db.AdminUsers.AnyAsync(x => x.Email == adminEmail, cancellationToken))
            {
                continue;
            }

            db.AdminUsers.Add(new AdminUser
            {
                Email = adminEmail,
                DisplayName = displayName,
                RoleName = "Admin",
                IsActive = true
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        var initialEmail = configuration["Admin:InitialEmail"]?.Trim().ToLowerInvariant();
        var initialUsername = (configuration["Admin:InitialUsername"] ?? initialEmail)?.Trim().ToLowerInvariant();
        var initialPassword = configuration["Admin:InitialPassword"];
        if (!string.IsNullOrWhiteSpace(initialEmail) && !string.IsNullOrEmpty(initialPassword))
        {
            if (initialPassword.Length < 12 || initialPassword.Length > 128) throw new InvalidOperationException("Admin:InitialPassword must contain 12 to 128 characters.");
            var initialAdmin = await db.AdminUsers.FirstOrDefaultAsync(x => x.Email == initialEmail, cancellationToken);
            if (initialAdmin is not null && initialAdmin.PasswordHash is null)
            {
                if (string.IsNullOrWhiteSpace(initialUsername) || initialUsername.Length > 100 || initialUsername.Any(char.IsWhiteSpace)) throw new InvalidOperationException("Admin:InitialUsername is invalid.");
                initialAdmin.Username = initialUsername;
                initialAdmin.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminUser>>().HashPassword(initialAdmin, initialPassword);
                initialAdmin.MustChangePassword = true;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        if (!await db.SiteTranslations.AnyAsync(cancellationToken))
        {
            db.SiteTranslations.AddRange(
                Translation("home", "navbar", "الرئيسية", "Home"),
                Translation("about", "navbar", "من نحن", "About"),
                Translation("products", "navbar", "منتجاتنا", "Products"),
                Translation("news", "navbar", "الأخبار", "News"),
                Translation("contact", "navbar", "تواصل معنا", "Contact"));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureSqliteMainInfoColumnsAsync(ZytonaaDbContext db, CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info('MainInfos')";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                while (await reader.ReadAsync(cancellationToken)) columns.Add(reader.GetString(1));
            if (!columns.Contains("InstagramUrl")) await db.Database.ExecuteSqlRawAsync("ALTER TABLE MainInfos ADD COLUMN InstagramUrl TEXT NULL", cancellationToken);
        }
        finally { await connection.CloseAsync(); }
    }

    private static async Task EnsureSqlitePasswordColumnsAsync(ZytonaaDbContext db, CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info('AdminUsers')";
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
                while (await reader.ReadAsync(cancellationToken)) columns.Add(reader.GetString(1));
            if (!columns.Contains("PasswordHash")) await db.Database.ExecuteSqlRawAsync("ALTER TABLE AdminUsers ADD COLUMN PasswordHash TEXT NULL", cancellationToken);
            if (!columns.Contains("MustChangePassword")) await db.Database.ExecuteSqlRawAsync("ALTER TABLE AdminUsers ADD COLUMN MustChangePassword INTEGER NOT NULL DEFAULT 1", cancellationToken);
            if (!columns.Contains("Username")) await db.Database.ExecuteSqlRawAsync("ALTER TABLE AdminUsers ADD COLUMN Username TEXT NULL", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_AdminUsers_Username ON AdminUsers (Username) WHERE Username IS NOT NULL", cancellationToken);
        }
        finally { await connection.CloseAsync(); }
    }

    private static SiteTranslation Translation(string key, string section, string ar, string en) => new()
    {
        Key = key,
        Section = section,
        Ar = ar,
        En = en
    };
}
