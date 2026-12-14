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
[Route("api/admin/categories")]
public sealed class AdminCategoriesController(ZytonaaDbContext db, IFileStorageService files) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<CategoryAdminDto>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var query = db.Categories.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.NameAr.Contains(search) || (x.NameEn != null && x.NameEn.Contains(search)));
        return Ok(await query.OrderBy(x => x.DisplayOrder).ToPagedAsync(page, pageSize, x => x.ToAdmin(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryAdminDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToAdmin());
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<CategoryAdminDto>> Create([FromForm] CategoryForm request, CancellationToken cancellationToken)
    {
        var image = request.Image is not null ? (await files.SaveAsync(request.Image, "Image", User, cancellationToken)).Url : request.ImageUrl;
        var item = new Category
        {
            NameAr = Required(request.NameAr ?? request.Name, "NameAr"),
            NameEn = request.NameEn,
            Size = request.Size ?? "small",
            ImageUrl = image,
            DisplayOrder = request.DisplayOrder ?? 0,
            IsActive = request.IsActive ?? true
        };
        db.Categories.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item.ToAdmin());
    }

    [HttpPut("{id:guid}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<CategoryAdminDto>> Update(Guid id, [FromForm] CategoryForm request, CancellationToken cancellationToken)
    {
        var item = await db.Categories.FirstOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new KeyNotFoundException("Category not found.");
        item.NameAr = Required(request.NameAr ?? request.Name ?? item.NameAr, "NameAr");
        item.NameEn = request.NameEn ?? item.NameEn;
        item.Size = request.Size ?? item.Size;
        item.DisplayOrder = request.DisplayOrder ?? item.DisplayOrder;
        item.IsActive = request.IsActive ?? item.IsActive;
        item.ImageUrl = request.Image is not null ? (await files.SaveAsync(request.Image, "Image", User, cancellationToken)).Url : request.ImageUrl ?? item.ImageUrl;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item.ToAdmin());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.Categories.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("Category not found.");
        db.Categories.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AuthPolicies.ManageContent)]
[Route("api/admin/products")]
public sealed class AdminProductsController(ZytonaaDbContext db, IFileStorageService files) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductAdminDto>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.NameAr.Contains(search) || x.DescriptionAr.Contains(search) || (x.NameEn != null && x.NameEn.Contains(search)));
        return Ok(await query.OrderBy(x => x.DisplayOrder).ToPagedAsync(page, pageSize, x => x.ToAdmin(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductAdminDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToAdmin());
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ProductAdminDto>> Create([FromForm] ProductForm request, CancellationToken cancellationToken)
    {
        var image = request.Image is not null ? (await files.SaveAsync(request.Image, "Image", User, cancellationToken)).Url : request.ImageUrl;
        var item = new Product
        {
            CategoryId = request.CategoryId,
            NameAr = Required(request.NameAr ?? request.Name, "NameAr"),
            NameEn = request.NameEn,
            DescriptionAr = Required(request.DescriptionAr ?? request.Description, "DescriptionAr"),
            DescriptionEn = request.DescriptionEn,
            ImageUrl = image,
            DisplayOrder = request.DisplayOrder ?? 0,
            IsActive = request.IsActive ?? true
        };
        db.Products.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item.ToAdmin());
    }

    [HttpPut("{id:guid}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ProductAdminDto>> Update(Guid id, [FromForm] ProductForm request, CancellationToken cancellationToken)
    {
        var item = await db.Products.FirstOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new KeyNotFoundException("Product not found.");
        item.CategoryId = request.ClearCategory ? null : request.CategoryId ?? item.CategoryId;
        item.NameAr = Required(request.NameAr ?? request.Name ?? item.NameAr, "NameAr");
        item.NameEn = request.NameEn ?? item.NameEn;
        item.DescriptionAr = Required(request.DescriptionAr ?? request.Description ?? item.DescriptionAr, "DescriptionAr");
        item.DescriptionEn = request.DescriptionEn ?? item.DescriptionEn;
        item.DisplayOrder = request.DisplayOrder ?? item.DisplayOrder;
        item.IsActive = request.IsActive ?? item.IsActive;
        item.ImageUrl = request.Image is not null ? (await files.SaveAsync(request.Image, "Image", User, cancellationToken)).Url : request.ImageUrl ?? item.ImageUrl;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item.ToAdmin());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.Products.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("Product not found.");
        db.Products.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AuthPolicies.ManageContent)]
[Route("api/admin/news")]
public sealed class AdminNewsController(ZytonaaDbContext db, IFileStorageService files) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<NewsAdminDto>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var query = db.NewsArticles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.TitleAr.Contains(search) || x.ContentAr.Contains(search));
        return Ok(await query.OrderByDescending(x => x.PublishDateUtc).ToPagedAsync(page, pageSize, x => x.ToAdmin(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<NewsAdminDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.NewsArticles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToAdmin());
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<NewsAdminDto>> Create([FromForm] NewsForm request, CancellationToken cancellationToken)
    {
        var image = request.Image is not null ? (await files.SaveAsync(request.Image, "Image", User, cancellationToken)).Url : request.ImageUrl;
        var item = new NewsArticle
        {
            TitleAr = Required(request.TitleAr ?? request.Title, "TitleAr"),
            TitleEn = request.TitleEn,
            ContentAr = Required(request.ContentAr ?? request.Content, "ContentAr"),
            ContentEn = request.ContentEn,
            Author = request.Author,
            ImageUrl = image,
            PublishDateUtc = request.PublishDateUtc ?? DateTime.UtcNow,
            IsPublished = request.IsPublished ?? true
        };
        db.NewsArticles.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item.ToAdmin());
    }

    [HttpPut("{id:guid}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<NewsAdminDto>> Update(Guid id, [FromForm] NewsForm request, CancellationToken cancellationToken)
    {
        var item = await db.NewsArticles.FirstOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new KeyNotFoundException("News article not found.");
        item.TitleAr = Required(request.TitleAr ?? request.Title ?? item.TitleAr, "TitleAr");
        item.TitleEn = request.TitleEn ?? item.TitleEn;
        item.ContentAr = Required(request.ContentAr ?? request.Content ?? item.ContentAr, "ContentAr");
        item.ContentEn = request.ContentEn ?? item.ContentEn;
        item.Author = request.Author ?? item.Author;
        item.PublishDateUtc = request.PublishDateUtc ?? item.PublishDateUtc;
        item.IsPublished = request.IsPublished ?? item.IsPublished;
        item.ImageUrl = request.Image is not null ? (await files.SaveAsync(request.Image, "Image", User, cancellationToken)).Url : request.ImageUrl ?? item.ImageUrl;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item.ToAdmin());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.NewsArticles.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("News article not found.");
        db.NewsArticles.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AuthPolicies.ManageContent)]
[Route("api/admin/pdfs")]
public sealed class AdminPdfsController(ZytonaaDbContext db, IFileStorageService files) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PdfAdminDto>>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var query = db.PdfFiles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.NameAr.Contains(search) || (x.NameEn != null && x.NameEn.Contains(search)));
        return Ok(await query.OrderBy(x => x.DisplayOrder).ToPagedAsync(page, pageSize, x => x.ToAdmin(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PdfAdminDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.PdfFiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : Ok(item.ToAdmin());
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<PdfAdminDto>> Create([FromForm] PdfForm request, CancellationToken cancellationToken)
    {
        if (request.File is null) return BadRequest("File is required.");
        var saved = await files.SaveAsync(request.File, "Pdf", User, cancellationToken);
        var item = new PdfFile
        {
            NameAr = Required(request.NameAr ?? request.Name, "NameAr"),
            NameEn = request.NameEn,
            FileUrl = saved.Url,
            OriginalFileName = saved.OriginalFileName,
            MimeType = saved.MimeType,
            SizeBytes = saved.SizeBytes,
            DisplayOrder = request.DisplayOrder ?? 0,
            IsActive = request.IsActive ?? true
        };
        db.PdfFiles.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item.ToAdmin());
    }

    [HttpPut("{id:guid}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<PdfAdminDto>> Update(Guid id, [FromForm] PdfForm request, CancellationToken cancellationToken)
    {
        var item = await db.PdfFiles.FirstOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new KeyNotFoundException("PDF not found.");
        item.NameAr = Required(request.NameAr ?? request.Name ?? item.NameAr, "NameAr");
        item.NameEn = request.NameEn ?? item.NameEn;
        item.DisplayOrder = request.DisplayOrder ?? item.DisplayOrder;
        item.IsActive = request.IsActive ?? item.IsActive;
        if (request.File is not null)
        {
            var saved = await files.SaveAsync(request.File, "Pdf", User, cancellationToken);
            item.FileUrl = saved.Url;
            item.OriginalFileName = saved.OriginalFileName;
            item.MimeType = saved.MimeType;
            item.SizeBytes = saved.SizeBytes;
            item.UploadedAtUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item.ToAdmin());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.PdfFiles.FindAsync([id], cancellationToken) ?? throw new KeyNotFoundException("PDF not found.");
        db.PdfFiles.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public sealed class CategoryForm
{
    public string? Name { get; set; }
    public string? NameAr { get; set; }
    public string? NameEn { get; set; }
    public string? Size { get; set; }
    public string? ImageUrl { get; set; }
    public int? DisplayOrder { get; set; }
    public bool? IsActive { get; set; }
    public IFormFile? Image { get; set; }
}

public sealed class ProductForm
{
    public bool ClearCategory { get; set; }
    public Guid? CategoryId { get; set; }
    public string? Name { get; set; }
    public string? NameAr { get; set; }
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public string? DescriptionAr { get; set; }
    public string? DescriptionEn { get; set; }
    public string? ImageUrl { get; set; }
    public int? DisplayOrder { get; set; }
    public bool? IsActive { get; set; }
    public IFormFile? Image { get; set; }
}

public sealed class NewsForm
{
    public string? Title { get; set; }
    public string? TitleAr { get; set; }
    public string? TitleEn { get; set; }
    public string? Content { get; set; }
    public string? ContentAr { get; set; }
    public string? ContentEn { get; set; }
    public string? Author { get; set; }
    public DateTime? PublishDateUtc { get; set; }
    public bool? IsPublished { get; set; }
    public string? ImageUrl { get; set; }
    public IFormFile? Image { get; set; }
}

public sealed class PdfForm
{
    public string? Name { get; set; }
    public string? NameAr { get; set; }
    public string? NameEn { get; set; }
    public int? DisplayOrder { get; set; }
    public bool? IsActive { get; set; }
    public IFormFile? File { get; set; }
}

internal static class ControllerHelpers
{
    public static string Required(string? value, string fieldName)
    {
        value = Localization.CleanText(value);
        return string.IsNullOrWhiteSpace(value) ? throw new RequestValidationException($"{fieldName} is required.") : value;
    }

    public static async Task<PagedResult<TResult>> ToPagedAsync<TSource, TResult>(this IQueryable<TSource> query, int page, int pageSize, Func<TSource, TResult> map, CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedResult<TResult> { Items = items.Select(map).ToList(), Page = page, PageSize = pageSize, TotalCount = total };
    }

    public static string Required(string? value, string fieldName, bool clean) => Required(value, fieldName);
}
