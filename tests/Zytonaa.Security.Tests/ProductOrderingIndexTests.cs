using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Controllers;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;

namespace Zytonaa.Security.Tests;

public class ProductOrderingIndexTests
{
    private const string Connection = "Server=(localdb)\\ZytonaaStep6Fresh;Database=ZytonaaStep6Fresh_Acceptance_20261210;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=10";

    [Fact]
    public async Task OrderingIndexPreservesPagingLocalizationAndFreshPublicationChanges()
    {
        await using var db = new ZytonaaDbContext(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlServer(Connection).Options);
        await using var transaction = await db.Database.BeginTransactionAsync();
        // Establish the pre-migration index inside the rollback-only fixture,
        // so this regression also runs when the test database is already upgraded.
        await db.Database.ExecuteSqlRawAsync("""
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('Products') AND name='IX_Products_IsActive_DisplayOrder_NameAr')
                DROP INDEX IX_Products_IsActive_DisplayOrder_NameAr ON Products;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('Products') AND name='IX_Products_IsActive_DisplayOrder')
                CREATE INDEX IX_Products_IsActive_DisplayOrder ON Products(IsActive,DisplayOrder);
            """);
        var prefix = $"step8b-{Guid.NewGuid():N}-";
        var products = Enumerable.Range(0, 24).Select(i => new Product
        {
            NameAr = prefix + i.ToString("D3"), NameEn = i % 2 == 0 ? " " : prefix + "English " + i,
            DescriptionAr = "وصف عربي " + i, DescriptionEn = i % 2 == 0 ? null : "English description " + i,
            DisplayOrder = i % 3, IsActive = i % 5 != 0, ImageUrl = "/uploads/images/synthetic.png",
        }).ToArray();
        db.Products.AddRange(products);
        await db.SaveChangesAsync();
        var controller = new ProductsController(db) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        async Task<ProductPublicDto[]> Page(string lang, int page)
        {
            var response = await controller.Get(lang: lang, activeOnly: false, search: prefix, paged: true, page: page, pageSize: 5);
            var result = Assert.IsType<PagedResult<ProductPublicDto>>(Assert.IsType<OkObjectResult>(response.Result).Value);
            Assert.Equal(products.Count(p => p.IsActive), result.TotalCount);
            Assert.Equal(page, result.Page);
            return result.Items.ToArray();
        }
        var beforeAr = await Page("ar", 1);
        var beforeEn = await Page("en", 2);
        Assert.DoesNotContain(beforeAr, dto => products.Any(p => p.Id == dto.Id && !p.IsActive));
        await db.Database.ExecuteSqlRawAsync("DROP INDEX IX_Products_IsActive_DisplayOrder ON Products; CREATE INDEX IX_Products_IsActive_DisplayOrder_NameAr ON Products(IsActive,DisplayOrder,NameAr)");
        Assert.Equal(beforeAr, await Page("ar", 1));
        Assert.Equal(beforeEn, await Page("en", 2));
        var hidden = products.First(p => p.IsActive);
        hidden.IsActive = false;
        var changed = products.Last(p => p.IsActive);
        changed.NameEn = " "; changed.DescriptionEn = " ";
        changed.NameAr = prefix + "updated"; changed.DescriptionAr = "وصف جديد";
        await db.SaveChangesAsync();
        var response = await controller.Get(lang: "en", activeOnly: false, search: prefix);
        var visible = Assert.IsType<List<ProductPublicDto>>(Assert.IsType<OkObjectResult>(response.Result).Value);
        Assert.DoesNotContain(visible, dto => dto.Id == hidden.Id);
        var updated = Assert.Single(visible, dto => dto.Id == changed.Id);
        Assert.Equal(changed.NameAr, updated.Name);
        Assert.Equal(changed.DescriptionAr, updated.Desc);
        Assert.Equal(changed.ImageUrl, updated.Img);
        await transaction.RollbackAsync();
    }
}
