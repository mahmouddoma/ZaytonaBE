namespace Zytonaa.Api.Entities;

public sealed class AdminUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string RoleName { get; set; } = "Admin";
    public string? PasswordHash { get; set; }
    public bool MustChangePassword { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
    public byte[] Version { get; set; } = [];
}

public sealed class OtpCode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public string Purpose { get; set; } = "AdminLogin";
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public int Attempts { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

public sealed class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AdminUserId { get; set; }
    public AdminUser? AdminUser { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedByIp { get; set; }
}

public sealed class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string Size { get; set; } = "small";
    public string? ImageUrl { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public List<Product> Products { get; set; } = [];
}

public sealed class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string DescriptionAr { get; set; } = string.Empty;
    public string? DescriptionEn { get; set; }
    public string? ImageUrl { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class NewsArticle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TitleAr { get; set; } = string.Empty;
    public string? TitleEn { get; set; }
    public string ContentAr { get; set; } = string.Empty;
    public string? ContentEn { get; set; }
    public string? ImageUrl { get; set; }
    public string? Author { get; set; }
    public DateTime PublishDateUtc { get; set; } = DateTime.UtcNow;
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class PdfFile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = "application/pdf";
    public long SizeBytes { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MainInfo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CompanyNameAr { get; set; } = string.Empty;
    public string? CompanyNameEn { get; set; }
    public string? WhoWeAreAr { get; set; }
    public string? WhoWeAreEn { get; set; }
    public string? PurposeAr { get; set; }
    public string? PurposeEn { get; set; }
    public string? LogoUrl { get; set; }
    public string? Email { get; set; }
    public string? WhatsAppPhone { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? MapUrl { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public List<MainInfoAddress> Addresses { get; set; } = [];
    public List<MainInfoPhone> Phones { get; set; } = [];
}

public sealed class MainInfoAddress
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MainInfoId { get; set; }
    public MainInfo? MainInfo { get; set; }
    public string Line1Ar { get; set; } = string.Empty;
    public string? Line1En { get; set; }
    public string? Line2Ar { get; set; }
    public string? Line2En { get; set; }
    public string? CityAr { get; set; }
    public string? CityEn { get; set; }
    public string? StateAr { get; set; }
    public string? StateEn { get; set; }
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class MainInfoPhone
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MainInfoId { get; set; }
    public MainInfo? MainInfo { get; set; }
    public string Number { get; set; } = string.Empty;
    public string? LabelAr { get; set; }
    public string? LabelEn { get; set; }
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class LiveEdit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Route { get; set; } = string.Empty;
    public string Selector { get; set; } = string.Empty;
    public string Type { get; set; } = "text";
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Language { get; set; } = "ar";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? UpdatedByAdminUserId { get; set; }
    public AdminUser? UpdatedByAdminUser { get; set; }
}

public sealed class SiteTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string Ar { get; set; } = string.Empty;
    public string? En { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class ContactMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Subject { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Source { get; set; } = "Website";
    public string Status { get; set; } = "New";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
}

public sealed class MediaFile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Kind { get; set; } = "Image";
    public string? OwnerEntity { get; set; }
    public string? OwnerEntityId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? CreatedByAdminUserId { get; set; }
}

public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? AdminUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? DetailsJson { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
}
