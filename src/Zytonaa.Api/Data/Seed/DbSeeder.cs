using Microsoft.EntityFrameworkCore;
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

        if (!await db.MainInfos.AnyAsync(cancellationToken))
        {
            var mainInfo = new MainInfo
            {
                CompanyNameAr = "Zytonaa",
                CompanyNameEn = "Zytonaa",
                WhoWeAreAr = "Agricultural fertilizers and crop nutrition solutions.",
                WhoWeAreEn = "Agricultural fertilizers and crop nutrition solutions.",
                PurposeAr = "Helping growers improve crop quality with reliable nutrition programs.",
                PurposeEn = "Helping growers improve crop quality with reliable nutrition programs.",
                LogoUrl = "/uploads/seed/logo.jpg",
                Email = "info@zytonaa.com",
                WhatsAppPhone = "+201000000000"
            };
            mainInfo.Addresses.Add(new MainInfoAddress { Line1Ar = "Cairo, Egypt", Line1En = "Cairo, Egypt", IsPrimary = true });
            mainInfo.Phones.Add(new MainInfoPhone { Number = "+201000000000", LabelAr = "Sales", LabelEn = "Sales", IsPrimary = true });
            db.MainInfos.Add(mainInfo);
        }

        if (!await db.Categories.AnyAsync(cancellationToken))
        {
            db.Categories.AddRange(
                new Category { NameAr = "Plant Nutrition", NameEn = "Plant Nutrition", Size = "large", ImageUrl = "assets/images/1765821612465.jpg", DisplayOrder = 1 },
                new Category { NameAr = "Liquid Fertilizers", NameEn = "Liquid Fertilizers", Size = "small", ImageUrl = "assets/images/1765891184328.jpg", DisplayOrder = 2 },
                new Category { NameAr = "Growth Stimulants", NameEn = "Growth Stimulants", Size = "small", ImageUrl = "assets/images/1765891268333.jpg", DisplayOrder = 3 },
                new Category { NameAr = "Soil Solutions", NameEn = "Soil Solutions", Size = "large", ImageUrl = "assets/images/1765891276258.jpg", DisplayOrder = 4 });
        }

        if (!await db.Products.AnyAsync(cancellationToken))
        {
            db.Products.AddRange(
                Product("Omega K", "High potassium formula for fruit sizing, color, and crop quality.", "assets/images/OmegaK.png", 1),
                Product("True P-K", "Liquid phosphorus and potassium for flowering, setting, and sizing stages.", "assets/images/truep-k.png", 2),
                Product("Zayto Zinc", "Fast absorbed zinc support for healthy growth and balanced plant hormones.", "assets/images/zayto-zinc.png", 3),
                Product("Zayto Cal", "Calcium with boron to strengthen cell walls and improve fruit firmness.", "assets/images/zayto-cal.png", 4),
                Product("Vita Max", "Seaweed and amino support for stress tolerance and active vegetative growth.", "assets/images/vita-max.png", 5),
                Product("White Roots", "Root activation product that supports absorption and early establishment.", "assets/images/white-roots.png", 6));
        }

        if (!await db.NewsArticles.AnyAsync(cancellationToken))
        {
            db.NewsArticles.Add(new NewsArticle
            {
                TitleAr = "Seasonal nutrition programs are ready",
                TitleEn = "Seasonal nutrition programs are ready",
                ContentAr = "Prepare your crop plan with balanced fertilization programs and follow-up recommendations for each growth stage.",
                ContentEn = "Prepare your crop plan with balanced fertilization programs and follow-up recommendations for each growth stage.",
                ImageUrl = "assets/images/1765891283736.jpg",
                Author = "Admin"
            });
        }

        if (!await db.PdfFiles.AnyAsync(cancellationToken))
        {
            db.PdfFiles.AddRange(
                Pdf("Omega K", "assets/PDF/OmegaK.pdf", 1),
                Pdf("True P-K", "assets/PDF/TruePK.pdf", 2),
                Pdf("Zayto Cal", "assets/PDF/ZaytoCal.pdf", 3),
                Pdf("Vita Max", "assets/PDF/VitaMax.pdf", 4));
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

    private static Product Product(string name, string desc, string img, int order) => new()
    {
        NameAr = name,
        NameEn = name,
        DescriptionAr = desc,
        DescriptionEn = desc,
        ImageUrl = img,
        DisplayOrder = order
    };

    private static PdfFile Pdf(string name, string path, int order) => new()
    {
        NameAr = name,
        NameEn = name,
        FileUrl = path,
        OriginalFileName = Path.GetFileName(path),
        SizeBytes = 0,
        DisplayOrder = order
    };

    private static SiteTranslation Translation(string key, string section, string ar, string en) => new()
    {
        Key = key,
        Section = section,
        Ar = ar,
        En = en
    };
}
