using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Services;
using static Zytonaa.Api.Controllers.ControllerHelpers;

namespace Zytonaa.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(
        [FromQuery] string? lang = "ar",
        [FromQuery] bool activeOnly = true,
        [FromQuery] bool paged = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = db.Categories.AsNoTracking().Where(x => x.IsActive);
        var ordered = query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.NameAr);
        var resolvedLang = lang ?? Request.Headers.AcceptLanguage.ToString();

        if (paged)
        {
            return Ok(await ordered.ToPagedAsync(page, pageSize, x => x.ToPublic(resolvedLang), cancellationToken));
        }

        var items = await ordered.ToListAsync(cancellationToken);
        return Ok(items.Select(x => x.ToPublic(resolvedLang)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryPublicDto>> GetById(Guid id, [FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        var item = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToPublic(lang ?? "ar"));
    }
}

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(
        [FromQuery] string? lang = "ar",
        [FromQuery] bool activeOnly = true,
        [FromQuery] string? search = null,
        [FromQuery] bool paged = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = db.Products.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.NameAr.Contains(term) || (x.NameEn != null && x.NameEn.Contains(term)) || (x.DescriptionAr != null && x.DescriptionAr.Contains(term)) || (x.DescriptionEn != null && x.DescriptionEn.Contains(term)));
        }
        var ordered = query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.NameAr);
        var resolvedLang = lang ?? Request.Headers.AcceptLanguage.ToString();

        if (paged)
        {
            return Ok(await ordered.ToPagedAsync(page, pageSize, x => x.ToPublic(resolvedLang), cancellationToken));
        }

        var items = await ordered.ToListAsync(cancellationToken);
        return Ok(items.Select(x => x.ToPublic(resolvedLang)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductPublicDto>> GetById(Guid id, [FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        var item = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToPublic(lang ?? "ar"));
    }
}

[ApiController]
[Route("api/news")]
public sealed class NewsController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(
        [FromQuery] string? lang = "ar",
        [FromQuery] bool publishedOnly = true,
        [FromQuery] bool paged = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = db.NewsArticles.AsNoTracking().Where(x => x.IsPublished);
        var ordered = query.OrderByDescending(x => x.PublishDateUtc);
        var resolvedLang = lang ?? Request.Headers.AcceptLanguage.ToString();

        if (paged)
        {
            return Ok(await ordered.ToPagedAsync(page, pageSize, x => x.ToPublic(resolvedLang), cancellationToken));
        }

        var items = await ordered.ToListAsync(cancellationToken);
        return Ok(items.Select(x => x.ToPublic(resolvedLang)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<NewsPublicDto>> GetById(Guid id, [FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        var item = await db.NewsArticles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsPublished, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToPublic(lang ?? "ar"));
    }
}

[ApiController]
[Route("api/pdfs")]
public sealed class PdfsController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(
        [FromQuery] string? lang = "ar",
        [FromQuery] bool activeOnly = true,
        [FromQuery] bool paged = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = db.PdfFiles.AsNoTracking().Where(x => x.IsActive);
        var ordered = query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.NameAr);
        var resolvedLang = lang ?? Request.Headers.AcceptLanguage.ToString();

        if (paged)
        {
            return Ok(await ordered.ToPagedAsync(page, pageSize, x => x.ToPublic(resolvedLang), cancellationToken));
        }

        var items = await ordered.ToListAsync(cancellationToken);
        return Ok(items.Select(x => x.ToPublic(resolvedLang)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PdfPublicDto>> GetById(Guid id, [FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        var item = await db.PdfFiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToPublic(lang ?? "ar"));
    }
}

[ApiController]
[Route("api/main-info")]
public sealed class MainInfoController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MainInfoPublicDto>> Get([FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        var item = await db.MainInfos.Include(x => x.Addresses).Include(x => x.Phones).AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (item is null) return NotFound();

        var addresses = item.Addresses.OrderBy(x => x.DisplayOrder).Select(x => new
        {
            line1 = Localization.Pick(x.Line1Ar, x.Line1En, lang),
            line2 = Localization.Pick(x.Line2Ar, x.Line2En, lang),
            city = Localization.Pick(x.CityAr, x.CityEn, lang),
            state = Localization.Pick(x.StateAr, x.StateEn, lang),
            x.IsPrimary,
            x.DisplayOrder
        }).Cast<object>().ToList();

        var phones = item.Phones.OrderBy(x => x.DisplayOrder).Select(x => new
        {
            x.Number,
            label = Localization.Pick(x.LabelAr, x.LabelEn, lang),
            x.IsPrimary,
            x.DisplayOrder
        }).Cast<object>().ToList();

        return Ok(new MainInfoPublicDto(
            item.Id,
            Localization.Pick(item.CompanyNameAr, item.CompanyNameEn, lang),
            Localization.Pick(item.WhoWeAreAr, item.WhoWeAreEn, lang),
            Localization.Pick(item.PurposeAr, item.PurposeEn, lang),
            item.LogoUrl,
            item.Email,
            item.WhatsAppPhone,
            item.FacebookUrl,
            item.InstagramUrl,
            item.LinkedInUrl,
            item.MapUrl,
            addresses,
            phones));
    }
}

[ApiController]
[Route("api/Main")]
public sealed class LegacyMainController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        var item = await db.MainInfos.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }
}

[ApiController]
[Route("api/live-edits")]
public sealed class LiveEditsController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LiveEditDto>>> Get([FromQuery] string route, [FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(route)) return BadRequest("route is required.");
        var normalizedLang = Localization.Normalize(lang ?? Request.Headers.AcceptLanguage.ToString());
        var items = await db.LiveEdits.AsNoTracking()
            .Where(x => x.IsActive && x.Route == route && (x.Language == normalizedLang || x.Language == "all"))
            .OrderBy(x => x.Selector)
            .ToListAsync(cancellationToken);
        return Ok(items.Select(x => x.ToDto()).ToList());
    }
}

[ApiController]
[Route("api/translations")]
public sealed class TranslationsController(ZytonaaDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TranslationPublicDto>>> Get([FromQuery] string? section = null, [FromQuery] string? lang = "ar", CancellationToken cancellationToken = default)
    {
        var query = db.SiteTranslations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(section)) query = query.Where(x => x.Section == section);
        var items = await query.OrderBy(x => x.Section).ThenBy(x => x.Key).ToListAsync(cancellationToken);
        return Ok(items.Select(x => new TranslationPublicDto(x.Key, x.Section, Localization.Pick(x.Ar, x.En, lang))).ToList());
    }
}

[ApiController]
[Route("api/contact-messages")]
[EnableRateLimiting("contact")]
public sealed class ContactMessagesController(ZytonaaDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ContactMessageDto>> Create(ContactMessageRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest("Name and message are required.");
        }

        var item = new ContactMessage
        {
            Name = request.Name.Trim(),
            Email = request.Email?.Trim(),
            Phone = request.Phone?.Trim(),
            Subject = request.Subject?.Trim(),
            Message = Localization.CleanText(request.Message) ?? string.Empty
        };
        db.ContactMessages.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(Create), new { id = item.Id }, item.ToDto());
    }
}
