using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Entities;

namespace Zytonaa.Api.Data;

public sealed class ZytonaaDbContext(DbContextOptions<ZytonaaDbContext> options) : DbContext(options)
{
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<NewsArticle> NewsArticles => Set<NewsArticle>();
    public DbSet<PdfFile> PdfFiles => Set<PdfFile>();
    public DbSet<MainInfo> MainInfos => Set<MainInfo>();
    public DbSet<MainInfoAddress> MainInfoAddresses => Set<MainInfoAddress>();
    public DbSet<MainInfoPhone> MainInfoPhones => Set<MainInfoPhone>();
    public DbSet<LiveEdit> LiveEdits => Set<LiveEdit>();
    public DbSet<SiteTranslation> SiteTranslations => Set<SiteTranslation>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // SQLite is used for local development only; SQL Server generates rowversion itself.
    private void AdvanceSqliteVersions()
    {
        if (!Database.IsSqlite()) return;
        ChangeTracker.DetectChanges();
        foreach (var entry in ChangeTracker.Entries<AdminUser>().Where(x => x.State is EntityState.Added or EntityState.Modified))
            entry.Entity.Version = System.Security.Cryptography.RandomNumberGenerator.GetBytes(8);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AdvanceSqliteVersions();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AdvanceSqliteVersions();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminUser>(entity =>
        {
            if (Database.IsSqlite()) entity.Property(x => x.Version).IsConcurrencyToken().ValueGeneratedNever();
            else entity.Property(x => x.Version).IsRowVersion();
            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasIndex(x => x.Username).IsUnique().HasFilter("[Username] IS NOT NULL");
            entity.Property(x => x.Username).HasMaxLength(100);
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.RoleName).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<OtpCode>(entity =>
        {
            entity.HasIndex(x => new { x.Email, x.Purpose, x.ExpiresAtUtc });
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.CodeHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(50).IsRequired();
            entity.Property(x => x.IpAddress).HasMaxLength(80);
            entity.Property(x => x.UserAgent).HasMaxLength(500);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.Property(x => x.TokenHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CreatedByIp).HasMaxLength(80);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            entity.Property(x => x.NameEn).HasMaxLength(200);
            entity.Property(x => x.Size).HasMaxLength(30).IsRequired();
            entity.Property(x => x.ImageUrl).HasMaxLength(1000);
            entity.HasIndex(x => new { x.IsActive, x.DisplayOrder });
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(x => x.NameAr).HasMaxLength(250).IsRequired();
            entity.Property(x => x.NameEn).HasMaxLength(250);
            entity.Property(x => x.DescriptionAr).IsRequired();
            entity.Property(x => x.ImageUrl).HasMaxLength(1000);
            entity.HasIndex(x => x.CategoryId);
            entity.HasIndex(x => new { x.IsActive, x.DisplayOrder, x.NameAr });
        });

        modelBuilder.Entity<NewsArticle>(entity =>
        {
            entity.Property(x => x.TitleAr).HasMaxLength(300).IsRequired();
            entity.Property(x => x.TitleEn).HasMaxLength(300);
            entity.Property(x => x.ContentAr).IsRequired();
            entity.Property(x => x.ImageUrl).HasMaxLength(1000);
            entity.Property(x => x.Author).HasMaxLength(150);
            entity.HasIndex(x => new { x.IsPublished, x.PublishDateUtc });
        });

        modelBuilder.Entity<PdfFile>(entity =>
        {
            entity.Property(x => x.NameAr).HasMaxLength(250).IsRequired();
            entity.Property(x => x.FileUrl).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.OriginalFileName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.MimeType).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<MainInfo>(entity =>
        {
            entity.Property(x => x.CompanyNameAr).HasMaxLength(250).IsRequired();
            entity.Property(x => x.CompanyNameEn).HasMaxLength(250);
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.Property(x => x.LogoUrl).HasMaxLength(1000);
            entity.HasMany(x => x.Addresses).WithOne(x => x.MainInfo).HasForeignKey(x => x.MainInfoId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Phones).WithOne(x => x.MainInfo).HasForeignKey(x => x.MainInfoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MainInfoAddress>(entity =>
        {
            entity.Property(x => x.Line1Ar).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Line1En).HasMaxLength(300);
            entity.Property(x => x.Line2Ar).HasMaxLength(300);
            entity.Property(x => x.Line2En).HasMaxLength(300);
            entity.Property(x => x.CityAr).HasMaxLength(120);
            entity.Property(x => x.CityEn).HasMaxLength(120);
            entity.Property(x => x.StateAr).HasMaxLength(120);
            entity.Property(x => x.StateEn).HasMaxLength(120);
        });

        modelBuilder.Entity<MainInfoPhone>(entity =>
        {
            entity.Property(x => x.Number).HasMaxLength(50).IsRequired();
            entity.Property(x => x.LabelAr).HasMaxLength(100);
            entity.Property(x => x.LabelEn).HasMaxLength(100);
        });

        modelBuilder.Entity<LiveEdit>(entity =>
        {
            entity.HasIndex(x => new { x.Route, x.Selector, x.Language }).IsUnique();
            entity.Property(x => x.Route).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Selector).HasMaxLength(1500).IsRequired();
            entity.Property(x => x.Type).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Label).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Language).HasMaxLength(10).IsRequired();
        });

        modelBuilder.Entity<SiteTranslation>(entity =>
        {
            entity.HasIndex(x => x.Key).IsUnique();
            entity.Property(x => x.Key).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Section).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Ar).IsRequired();
        });

        modelBuilder.Entity<ContactMessage>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.Property(x => x.Phone).HasMaxLength(50);
            entity.Property(x => x.Subject).HasMaxLength(250);
            entity.Property(x => x.Source).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        });

        modelBuilder.Entity<MediaFile>(entity =>
        {
            entity.Property(x => x.OriginalFileName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.StoredFileName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Url).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.MimeType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Kind).HasMaxLength(50).IsRequired();
            entity.Property(x => x.OwnerEntity).HasMaxLength(100);
            entity.Property(x => x.OwnerEntityId).HasMaxLength(100);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(x => x.Action).HasMaxLength(100).IsRequired();
            entity.Property(x => x.EntityName).HasMaxLength(100);
            entity.Property(x => x.EntityId).HasMaxLength(100);
            entity.Property(x => x.IpAddress).HasMaxLength(80);
        });
    }
}
