using Zytonaa.Api.Entities;
using Zytonaa.Api.Services;

namespace Zytonaa.Api.DTOs;

public static class Mappers
{
    public static CategoryPublicDto ToPublic(this Category item, string lang) =>
        new(item.Id, Localization.Pick(item.NameAr, item.NameEn, lang), item.ImageUrl, item.ImageUrl, item.Size);

    public static CategoryAdminDto ToAdmin(this Category item) =>
        new(item.Id, item.NameAr, item.NameEn, item.Size, item.ImageUrl, item.DisplayOrder, item.IsActive, item.CreatedAtUtc, item.UpdatedAtUtc);

    public static ProductPublicDto ToPublic(this Product item, string lang) =>
        new(item.Id, Localization.Pick(item.NameAr, item.NameEn, lang), Localization.Pick(item.DescriptionAr, item.DescriptionEn, lang), item.ImageUrl);

    public static ProductAdminDto ToAdmin(this Product item) =>
        new(item.Id, item.CategoryId, item.NameAr, item.NameEn, item.DescriptionAr, item.DescriptionEn, item.ImageUrl, item.DisplayOrder, item.IsActive, item.CreatedAtUtc, item.UpdatedAtUtc);

    public static NewsPublicDto ToPublic(this NewsArticle item, string lang) =>
        new(item.Id, Localization.Pick(item.TitleAr, item.TitleEn, lang), Localization.Pick(item.ContentAr, item.ContentEn, lang), item.ImageUrl, item.PublishDateUtc, item.Author);

    public static NewsAdminDto ToAdmin(this NewsArticle item) =>
        new(item.Id, item.TitleAr, item.TitleEn, item.ContentAr, item.ContentEn, item.ImageUrl, item.Author, item.PublishDateUtc, item.IsPublished, item.CreatedAtUtc, item.UpdatedAtUtc);

    public static PdfPublicDto ToPublic(this PdfFile item, string lang) =>
        new(item.Id, Localization.Pick(item.NameAr, item.NameEn, lang), item.FileUrl, item.UploadedAtUtc);

    public static PdfAdminDto ToAdmin(this PdfFile item) =>
        new(item.Id, item.NameAr, item.NameEn, item.FileUrl, item.OriginalFileName, item.MimeType, item.SizeBytes, item.DisplayOrder, item.IsActive, item.UploadedAtUtc);

    public static LiveEditDto ToDto(this LiveEdit item) =>
        new(item.Id, item.Route, item.Selector, item.Type, item.Label, item.Value, item.Language, item.IsActive, item.CreatedAtUtc, item.UpdatedAtUtc);

    public static TranslationDto ToDto(this SiteTranslation item) =>
        new(item.Id, item.Key, item.Section, item.Ar, item.En, item.UpdatedAtUtc);

    public static ContactMessageDto ToDto(this ContactMessage item) =>
        new(item.Id, item.Name, item.Email, item.Phone, item.Subject, item.Message, item.Source, item.Status, item.CreatedAtUtc, item.ReadAtUtc);

    public static AuditLogDto ToDto(this AuditLog item) =>
        new(item.Id, item.AdminUserId, item.Action, item.EntityName, item.EntityId, item.DetailsJson, item.CreatedAtUtc, item.IpAddress);

    public static MainInfoAdminDto ToAdmin(this MainInfo item) =>
        new(
            item.Id,
            item.CompanyNameAr,
            item.CompanyNameEn,
            item.WhoWeAreAr,
            item.WhoWeAreEn,
            item.PurposeAr,
            item.PurposeEn,
            item.LogoUrl,
            item.Email,
            item.WhatsAppPhone,
            item.FacebookUrl,
            item.InstagramUrl,
            item.LinkedInUrl,
            item.MapUrl,
            item.Addresses.OrderBy(x => x.DisplayOrder).Select(x => new MainInfoAddressDto(x.Id, x.Line1Ar, x.Line1En, x.Line2Ar, x.Line2En, x.CityAr, x.CityEn, x.StateAr, x.StateEn, x.IsPrimary, x.DisplayOrder)).ToList(),
            item.Phones.OrderBy(x => x.DisplayOrder).Select(x => new MainInfoPhoneDto(x.Id, x.Number, x.LabelAr, x.LabelEn, x.IsPrimary, x.DisplayOrder)).ToList());
}
