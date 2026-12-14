using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;
using static Zytonaa.Api.Controllers.ControllerHelpers;

namespace Zytonaa.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.ManageContent)]
[Route("api/admin/live-edits")]
public sealed class AdminLiveEditsController(ZytonaaDbContext db) : ControllerBase
{
    private static readonly HashSet<string> AllowedRoutes = new(StringComparer.OrdinalIgnoreCase) { "/", "/about", "/products", "/news", "/contact" };
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase) { "text", "image" };

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LiveEditDto>>> Get([FromQuery] string? route = null, CancellationToken cancellationToken = default)
    {
        var query = db.LiveEdits.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(route)) query = query.Where(x => x.Route == route);
        var items = await query.OrderBy(x => x.Route).ThenBy(x => x.Selector).ToListAsync(cancellationToken);
        return Ok(items.Select(x => x.ToDto()).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LiveEditDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.LiveEdits.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<LiveEditDto>> Create(LiveEditRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        var item = new LiveEdit
        {
            Route = request.Route,
            Selector = request.Selector.Trim(),
            Type = request.Type.Trim().ToLowerInvariant(),
            Label = request.Label.Trim(),
            Value = Required(request.Value, "Value"),
            Language = string.IsNullOrWhiteSpace(request.Language) ? "ar" : request.Language.Trim().ToLowerInvariant(),
            IsActive = request.IsActive ?? true
        };
        db.LiveEdits.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item.ToDto());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<LiveEditDto>> Update(Guid id, LiveEditRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        var item = await db.LiveEdits.FirstOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new KeyNotFoundException("Live edit not found.");
        item.Route = request.Route;
        item.Selector = request.Selector.Trim();
        item.Type = request.Type.Trim().ToLowerInvariant();
        item.Label = request.Label.Trim();
        item.Value = Required(request.Value, "Value");
        item.Language = string.IsNullOrWhiteSpace(request.Language) ? item.Language : request.Language.Trim().ToLowerInvariant();
        item.IsActive = request.IsActive ?? item.IsActive;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item.ToDto());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.LiveEdits.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("Live edit not found.");
        db.LiveEdits.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("by-route")]
    public async Task<IActionResult> DeleteByRoute([FromQuery] string route, CancellationToken cancellationToken)
    {
        var items = await db.LiveEdits.Where(x => x.Route == route).ToListAsync(cancellationToken);
        db.LiveEdits.RemoveRange(items);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static void Validate(LiveEditRequest request)
    {
        if (!AllowedRoutes.Contains(request.Route)) throw new RequestValidationException("Route is not allowed.");
        if (!AllowedTypes.Contains(request.Type)) throw new RequestValidationException("Type must be text or image.");
        if (request.Selector.Length > 1500) throw new RequestValidationException("Selector is too long.");
    }
}

[ApiController]
[Authorize(Policy = AuthPolicies.ManageTranslations)]
[Route("api/admin/translations")]
public sealed class AdminTranslationsController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<TranslationDto>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 100, [FromQuery] string? section = null, CancellationToken cancellationToken = default)
    {
        var query = db.SiteTranslations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(section)) query = query.Where(x => x.Section == section);
        return Ok(await query.OrderBy(x => x.Section).ThenBy(x => x.Key).ToPagedAsync(page, pageSize, x => x.ToDto(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TranslationDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.SiteTranslations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<TranslationDto>> Create(TranslationRequest request, CancellationToken cancellationToken)
    {
        var item = new SiteTranslation
        {
            Key = Required(request.Key, "Key"),
            Section = Required(request.Section, "Section"),
            Ar = Required(request.Ar, "Ar"),
            En = request.En,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.SiteTranslations.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item.ToDto());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TranslationDto>> Update(Guid id, TranslationRequest request, CancellationToken cancellationToken)
    {
        var item = await db.SiteTranslations.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("Translation not found.");
        item.Key = Required(request.Key, "Key");
        item.Section = Required(request.Section, "Section");
        item.Ar = Required(request.Ar, "Ar");
        item.En = request.En;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item.ToDto());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.SiteTranslations.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("Translation not found.");
        db.SiteTranslations.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AuthPolicies.ManageMessages)]
[Route("api/admin/contact-messages")]
public sealed class AdminContactMessagesController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ContactMessageDto>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? status = null, CancellationToken cancellationToken = default)
    {
        var query = db.ContactMessages.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).ToPagedAsync(page, pageSize, x => x.ToDto(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ContactMessageDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.ContactMessages.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToDto());
    }

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<ContactMessageDto>> SetStatus(Guid id, ContactStatusRequest request, CancellationToken cancellationToken)
    {
        var allowed = new[] { "New", "Read", "Replied", "Archived" };
        if (!allowed.Contains(request.Status)) return BadRequest("Invalid status.");
        var item = await db.ContactMessages.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("Message not found.");
        item.Status = request.Status;
        if (request.Status == "Read" && item.ReadAtUtc is null) item.ReadAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item.ToDto());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.ContactMessages.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("Message not found.");
        db.ContactMessages.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AuthPolicies.ManageContent)]
[Route("api/admin/media")]
public sealed class AdminMediaController(IFileStorageService files) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<MediaFileDto>> Upload([FromForm] MediaUploadForm request, CancellationToken cancellationToken)
    {
        if (request.File is null) return BadRequest("File is required.");
        var saved = await files.SaveAsync(request.File, request.Kind ?? "Image", User, cancellationToken);
        return Created(saved.Url, saved);
    }
}

[ApiController]
[Authorize(Policy = AuthPolicies.ManageContent)]
[Route("api/admin/main-info")]
public sealed class AdminMainInfoController(ZytonaaDbContext db, IFileStorageService files) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MainInfoAdminDto>> Get(CancellationToken cancellationToken)
    {
        var item = await db.MainInfos.Include(x => x.Addresses).Include(x => x.Phones).AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return item is null ? NotFound() : Ok(item.ToAdmin());
    }

    [HttpPut]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<MainInfoAdminDto>> Update([FromForm] MainInfoForm request, CancellationToken cancellationToken)
    {
        var item = await db.MainInfos.Include(x => x.Addresses).Include(x => x.Phones).FirstOrDefaultAsync(cancellationToken);
        if (item is null)
        {
            item = new MainInfo { CompanyNameAr = "Zytonaa" };
            db.MainInfos.Add(item);
        }

        item.CompanyNameAr = Required(request.CompanyNameAr ?? item.CompanyNameAr, "CompanyNameAr");
        item.CompanyNameEn = request.CompanyNameEn ?? item.CompanyNameEn;
        item.WhoWeAreAr = request.WhoWeAreAr ?? item.WhoWeAreAr;
        item.WhoWeAreEn = request.WhoWeAreEn ?? item.WhoWeAreEn;
        item.PurposeAr = request.PurposeAr ?? item.PurposeAr;
        item.PurposeEn = request.PurposeEn ?? item.PurposeEn;
        item.Email = request.Email ?? item.Email;
        item.WhatsAppPhone = request.WhatsAppPhone ?? item.WhatsAppPhone;
        item.FacebookUrl = request.FacebookUrl ?? item.FacebookUrl;
        item.InstagramUrl = request.InstagramUrl ?? item.InstagramUrl;
        item.LinkedInUrl = request.LinkedInUrl ?? item.LinkedInUrl;
        item.MapUrl = request.MapUrl ?? item.MapUrl;
        item.LogoUrl = request.Logo is not null ? (await files.SaveAsync(request.Logo, "Logo", User, cancellationToken)).Url : request.LogoUrl ?? item.LogoUrl;
        item.UpdatedAtUtc = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.AddressesJson))
        {
            var addresses = JsonSerializer.Deserialize<List<MainInfoAddressDto>>(request.AddressesJson, JsonOptions()) ?? [];
            var nextAddresses = addresses
                .Where(x => !string.IsNullOrWhiteSpace(Localization.CleanText(x.Line1Ar)))
                .Select(x => new MainInfoAddress
                {
                    Line1Ar = Required(x.Line1Ar, "Address.Line1Ar"),
                    Line1En = Localization.CleanText(x.Line1En),
                    Line2Ar = Localization.CleanText(x.Line2Ar),
                    Line2En = Localization.CleanText(x.Line2En),
                    CityAr = Localization.CleanText(x.CityAr),
                    CityEn = Localization.CleanText(x.CityEn),
                    StateAr = Localization.CleanText(x.StateAr),
                    StateEn = Localization.CleanText(x.StateEn),
                    IsPrimary = x.IsPrimary,
                    DisplayOrder = x.DisplayOrder
                })
                .ToList();

            db.MainInfoAddresses.RemoveRange(item.Addresses.ToList());
            foreach (var address in nextAddresses)
            {
                address.MainInfoId = item.Id;
            }
            db.MainInfoAddresses.AddRange(nextAddresses);
        }

        if (!string.IsNullOrWhiteSpace(request.PhonesJson))
        {
            var phones = JsonSerializer.Deserialize<List<MainInfoPhoneDto>>(request.PhonesJson, JsonOptions()) ?? [];
            var nextPhones = phones
                .Where(x => !string.IsNullOrWhiteSpace(Localization.CleanText(x.Number)))
                .Select(x => new MainInfoPhone
                {
                    Number = Required(x.Number, "Phone.Number"),
                    LabelAr = Localization.CleanText(x.LabelAr),
                    LabelEn = Localization.CleanText(x.LabelEn),
                    IsPrimary = x.IsPrimary,
                    DisplayOrder = x.DisplayOrder
                })
                .ToList();

            db.MainInfoPhones.RemoveRange(item.Phones.ToList());
            foreach (var phone in nextPhones)
            {
                phone.MainInfoId = item.Id;
            }
            db.MainInfoPhones.AddRange(nextPhones);
        }

        await db.SaveChangesAsync(cancellationToken);
        var saved = await db.MainInfos
            .Include(x => x.Addresses)
            .Include(x => x.Phones)
            .AsNoTracking()
            .FirstAsync(x => x.Id == item.Id, cancellationToken);

        return Ok(saved.ToAdmin());
    }

    private static JsonSerializerOptions JsonOptions() => new(JsonSerializerDefaults.Web);
}

[ApiController]
[Authorize(Policy = AuthPolicies.DashboardRead)]
[Route("api/dashboard")]
[Route("api/admin/dashboard")]
public sealed class DashboardController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<ActionResult<DashboardOverviewDto>> Overview(CancellationToken cancellationToken)
    {
        return Ok(new DashboardOverviewDto(
            await db.Categories.CountAsync(cancellationToken),
            await db.Products.CountAsync(cancellationToken),
            await db.NewsArticles.CountAsync(cancellationToken),
            await db.PdfFiles.CountAsync(cancellationToken),
            await db.ContactMessages.CountAsync(cancellationToken),
            await db.ContactMessages.CountAsync(x => x.Status == "New", cancellationToken),
            await db.LiveEdits.CountAsync(cancellationToken),
            await db.SiteTranslations.CountAsync(cancellationToken),
            DateTime.UtcNow));
    }
}

public sealed class MediaUploadForm
{
    public IFormFile? File { get; set; }
    public string? Kind { get; set; }
}

public sealed class MainInfoForm
{
    public string? CompanyNameAr { get; set; }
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
    public string? AddressesJson { get; set; }
    public string? PhonesJson { get; set; }
    public IFormFile? Logo { get; set; }
}
