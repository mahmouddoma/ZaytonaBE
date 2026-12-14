using System.Security.Claims;
using System.Buffers.Binary;
using System.Text.RegularExpressions;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;

namespace Zytonaa.Api.Services;

public interface IFileStorageService
{
    Task<MediaFileDto> SaveAsync(IFormFile file, string kind, ClaimsPrincipal? user, CancellationToken cancellationToken);
}

public sealed class FileStorageService(IConfiguration configuration, IWebHostEnvironment environment, ZytonaaDbContext db, UploadTracker? uploads = null) : IFileStorageService
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly HashSet<string> ImageMimeTypes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/jpg", "image/png", "image/webp" };

    public async Task<MediaFileDto> SaveAsync(IFormFile file, string kind, ClaimsPrincipal? user, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            throw new RequestValidationException("Empty files are not allowed.");
        }

        var normalizedKind = string.IsNullOrWhiteSpace(kind) ? "Image" : kind.Trim();
        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            throw new RequestValidationException("File extension is required.");
        }

        var isPdf = normalizedKind.Equals("Pdf", StringComparison.OrdinalIgnoreCase);
        var maxMb = isPdf ? configuration.GetValue("FileStorage:MaxPdfMb", 20) : configuration.GetValue("FileStorage:MaxImageMb", 5);

        if (file.Length > maxMb * 1024L * 1024L)
        {
            throw new RequestValidationException($"File exceeds {maxMb}MB.");
        }

        var contentType = file.ContentType.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        // Validate and persist the same bounded snapshot; never reopen attacker input.
        var signature = await ReadContentAsync(file, maxMb * 1024L * 1024L, cancellationToken);

        if (isPdf)
        {
            if (!extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || !contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) || !IsPdf(signature))
            {
                throw new RequestValidationException("Only PDF files are allowed for this upload.");
            }
            UploadValidation.ValidatePdf(signature);
        }
        else if (!ImageExtensions.Contains(extension) || !ImageMimeTypes.Contains(contentType) || !IsKnownImage(signature, extension))
        {
            throw new RequestValidationException("Only JPG, PNG, and WebP images are allowed.");
        }
        else
        {
            await UploadValidation.ValidateImageAsync(signature, extension, contentType, configuration, cancellationToken);
        }

        var folderName = isPdf ? "pdfs" : "images";
        var now = DateTime.UtcNow;
        var relativeFolder = Path.Combine("uploads", folderName, now.ToString("yyyy"), now.ToString("MM"));
        var root = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), relativeFolder);
        Directory.CreateDirectory(root);

        var safeOriginal = Regex.Replace(Path.GetFileName(file.FileName), "[^a-zA-Z0-9_.-]", "-");
        var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var physicalPath = Path.Combine(root, storedFileName);

        var url = "/" + Path.Combine(relativeFolder, storedFileName).Replace('\\', '/');
        var adminId = TryGetAdminId(user);
        var media = new MediaFile
        {
            OriginalFileName = safeOriginal,
            StoredFileName = storedFileName,
            Url = url,
            MimeType = contentType,
            SizeBytes = file.Length,
            Kind = normalizedKind,
            CreatedByAdminUserId = adminId
        };

        try
        {
            await using (var stream = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await stream.WriteAsync(signature, cancellationToken);
            db.MediaFiles.Add(media);
            await db.SaveChangesAsync(cancellationToken);
            uploads?.Paths.Add(physicalPath);
        }
        catch
        {
            db.Entry(media).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
            if (File.Exists(physicalPath)) File.Delete(physicalPath);
            throw;
        }

        return new MediaFileDto(media.Id, media.Url, media.OriginalFileName, media.MimeType, media.SizeBytes, media.Kind);
    }

    private static async Task<byte[]> ReadContentAsync(IFormFile file, long limit, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        var buffer = new byte[81920];
        await using var stream = file.OpenReadStream();
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (content.Length + read > limit) throw new RequestValidationException("File size limit exceeded.");
            await content.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
        if (content.Length != file.Length) throw new RequestValidationException("File length mismatch.");
        return content.ToArray();
    }

    private static bool IsPdf(ReadOnlySpan<byte> bytes)
    {
        return bytes.Length >= 4 &&
               bytes[0] == 0x25 &&
               bytes[1] == 0x50 &&
               bytes[2] == 0x44 &&
               bytes[3] == 0x46;
    }

    private static bool IsKnownImage(ReadOnlySpan<byte> bytes, string extension)
    {
        if (extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
        {
            return bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
        }

        if (extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            return bytes.Length >= 8 &&
                   bytes[0] == 0x89 &&
                   bytes[1] == 0x50 &&
                   bytes[2] == 0x4E &&
                   bytes[3] == 0x47 &&
                   bytes[4] == 0x0D &&
                   bytes[5] == 0x0A &&
                   bytes[6] == 0x1A &&
                   bytes[7] == 0x0A;
        }

        if (extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
        {
            return bytes.Length >= 12 &&
                   bytes[0] == 0x52 &&
                   bytes[1] == 0x49 &&
                   bytes[2] == 0x46 &&
                   bytes[3] == 0x46 &&
                   bytes[8] == 0x57 &&
                   bytes[9] == 0x45 &&
                   bytes[10] == 0x42 &&
                   bytes[11] == 0x50;
        }

        return false;
    }

    private static Guid? TryGetAdminId(ClaimsPrincipal? user)
    {
        var id = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(id, out var value) ? value : null;
    }
}
