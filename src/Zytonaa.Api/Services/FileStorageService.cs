using System.Security.Claims;
using System.Text.RegularExpressions;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;

namespace Zytonaa.Api.Services;

public interface IFileStorageService
{
    Task<MediaFileDto> SaveAsync(IFormFile file, string kind, ClaimsPrincipal? user, CancellationToken cancellationToken);
}

public sealed class FileStorageService(IConfiguration configuration, IWebHostEnvironment environment, ZytonaaDbContext db) : IFileStorageService
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly HashSet<string> ImageMimeTypes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp" };

    public async Task<MediaFileDto> SaveAsync(IFormFile file, string kind, ClaimsPrincipal? user, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            throw new InvalidOperationException("Empty files are not allowed.");
        }

        var normalizedKind = string.IsNullOrWhiteSpace(kind) ? "Image" : kind.Trim();
        var extension = Path.GetExtension(file.FileName);
        var isPdf = normalizedKind.Equals("Pdf", StringComparison.OrdinalIgnoreCase) || extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        var maxMb = isPdf ? configuration.GetValue("FileStorage:MaxPdfMb", 20) : configuration.GetValue("FileStorage:MaxImageMb", 5);

        if (file.Length > maxMb * 1024L * 1024L)
        {
            throw new InvalidOperationException($"File exceeds {maxMb}MB.");
        }

        if (isPdf)
        {
            if (!extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || !file.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only PDF files are allowed for this upload.");
            }
        }
        else if (!ImageExtensions.Contains(extension) || !ImageMimeTypes.Contains(file.ContentType))
        {
            throw new InvalidOperationException("Only JPG, PNG, and WebP images are allowed.");
        }

        var folderName = isPdf ? "pdfs" : "images";
        var now = DateTime.UtcNow;
        var relativeFolder = Path.Combine("uploads", folderName, now.ToString("yyyy"), now.ToString("MM"));
        var root = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), relativeFolder);
        Directory.CreateDirectory(root);

        var safeOriginal = Regex.Replace(Path.GetFileName(file.FileName), "[^a-zA-Z0-9_.-]", "-");
        var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var physicalPath = Path.Combine(root, storedFileName);

        await using (var stream = File.Create(physicalPath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var url = "/" + Path.Combine(relativeFolder, storedFileName).Replace('\\', '/');
        var adminId = TryGetAdminId(user);
        var media = new MediaFile
        {
            OriginalFileName = safeOriginal,
            StoredFileName = storedFileName,
            Url = url,
            MimeType = file.ContentType,
            SizeBytes = file.Length,
            Kind = normalizedKind,
            CreatedByAdminUserId = adminId
        };

        db.MediaFiles.Add(media);
        await db.SaveChangesAsync(cancellationToken);

        return new MediaFileDto(media.Id, media.Url, media.OriginalFileName, media.MimeType, media.SizeBytes, media.Kind);
    }

    private static Guid? TryGetAdminId(ClaimsPrincipal? user)
    {
        var id = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(id, out var value) ? value : null;
    }
}
