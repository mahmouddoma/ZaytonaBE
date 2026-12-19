namespace Zytonaa.Api.DTOs;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
}

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }
}

public sealed record RequestOtpRequest(string Email);
public sealed record RequestOtpResponse(bool Sent, int ExpiresInSeconds);
public sealed record VerifyOtpRequest(string Email, string Code);
public sealed record RecoverPasswordRequest(string Email, string Code, string NewPassword);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);
public sealed record AuthUserDto(Guid Id, string Email, string DisplayName, string RoleName, string[] Permissions);
public sealed record AuthResponse(string AccessToken, string RefreshToken, int ExpiresInSeconds, AuthUserDto User);

public sealed record CategoryPublicDto(Guid Id, string Name, string? Img, string? ImageUrl, string Size);
public sealed record CategoryAdminDto(Guid Id, string NameAr, string? NameEn, string Size, string? ImageUrl, int DisplayOrder, bool IsActive, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);

public sealed record ProductPublicDto(Guid Id, string Name, string Desc, string? Img);
public sealed record ProductAdminDto(Guid Id, Guid? CategoryId, string NameAr, string? NameEn, string DescriptionAr, string? DescriptionEn, string? ImageUrl, int DisplayOrder, bool IsActive, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);

public sealed record NewsPublicDto(Guid Id, string Title, string Content, string? Image, DateTime PublishDate, string? Author);
public sealed record NewsAdminDto(Guid Id, string TitleAr, string? TitleEn, string ContentAr, string? ContentEn, string? ImageUrl, string? Author, DateTime PublishDateUtc, bool IsPublished, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);

public sealed record PdfPublicDto(Guid Id, string Name, string Path, DateTime UploadDate);
public sealed record PdfAdminDto(Guid Id, string NameAr, string? NameEn, string FileUrl, string OriginalFileName, string MimeType, long SizeBytes, int DisplayOrder, bool IsActive, DateTime UploadedAtUtc);

public sealed record MainInfoAddressDto(Guid? Id, string Line1Ar, string? Line1En, string? Line2Ar, string? Line2En, string? CityAr, string? CityEn, string? StateAr, string? StateEn, bool IsPrimary, int DisplayOrder);
public sealed record MainInfoPhoneDto(Guid? Id, string Number, string? LabelAr, string? LabelEn, bool IsPrimary, int DisplayOrder);
public sealed record MainInfoPublicDto(Guid Id, string CompanyName, string? WhoWeAre, string? Purpose, string? LogoUrl, string? Email, string? WhatsAppPhone, string? FacebookUrl, string? InstagramUrl, string? LinkedInUrl, string? MapUrl, IReadOnlyList<object> Addresses, IReadOnlyList<object> Phones);
public sealed record MainInfoAdminDto(Guid Id, string CompanyNameAr, string? CompanyNameEn, string? WhoWeAreAr, string? WhoWeAreEn, string? PurposeAr, string? PurposeEn, string? LogoUrl, string? Email, string? WhatsAppPhone, string? FacebookUrl, string? InstagramUrl, string? LinkedInUrl, string? MapUrl, IReadOnlyList<MainInfoAddressDto> Addresses, IReadOnlyList<MainInfoPhoneDto> Phones);

public sealed record LiveEditDto(Guid Id, string Route, string Selector, string Type, string Label, string Value, string Language, bool IsActive, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);
public sealed record LiveEditRequest(string Route, string Selector, string Type, string Label, string Value, string? Language, bool? IsActive);

public sealed record TranslationDto(Guid Id, string Key, string Section, string Ar, string? En, DateTime? UpdatedAtUtc);
public sealed record TranslationPublicDto(string Key, string Section, string Value);
public sealed record TranslationRequest(string Key, string Section, string Ar, string? En);

public sealed record ContactMessageRequest(string Name, string? Email, string? Phone, string? Subject, string Message);
public sealed record ContactMessageDto(Guid Id, string Name, string? Email, string? Phone, string? Subject, string Message, string Source, string Status, DateTime CreatedAtUtc, DateTime? ReadAtUtc);
public sealed record ContactStatusRequest(string Status);

public sealed record MediaFileDto(Guid Id, string Url, string OriginalFileName, string MimeType, long SizeBytes, string Kind);
public sealed record DashboardOverviewDto(int CategoriesCount, int ProductsCount, int NewsCount, int PdfsCount, int ContactMessagesCount, int NewContactMessagesCount, int LiveEditsCount, int TranslationsCount, DateTime GeneratedAtUtc);

public sealed record AdminUserManagementDto(Guid Id, string Email, string DisplayName, string RoleName, bool IsActive, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc, DateTime? LastLoginAtUtc, string? Username, byte[] Version, bool IsPrimary);
public sealed record AdminUserUpsertRequest(string Email, string DisplayName, bool IsActive, string? TemporaryPassword = null, string? Username = null);
public sealed record PasswordLoginRequest(string Username, string Password);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record AuditLogDto(Guid Id, Guid? AdminUserId, string Action, string? EntityName, string? EntityId, string? DetailsJson, DateTime CreatedAtUtc, string? IpAddress);

