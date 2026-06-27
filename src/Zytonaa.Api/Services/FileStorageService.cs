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

public sealed class FileStorageService(IConfiguration configuration, IWebHostEnvironment environment, ZytonaaDbContext db) : IFileStorageService
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly HashSet<string> ImageMimeTypes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/jpg", "image/png", "image/webp" };

    public async Task<MediaFileDto> SaveAsync(IFormFile file, string kind, ClaimsPrincipal? user, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            throw new InvalidOperationException("Empty files are not allowed.");
        }

        var normalizedKind = string.IsNullOrWhiteSpace(kind) ? "Image" : kind.Trim();
        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            throw new InvalidOperationException("File extension is required.");
        }

        var isPdf = normalizedKind.Equals("Pdf", StringComparison.OrdinalIgnoreCase) || extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        var maxMb = isPdf ? configuration.GetValue("FileStorage:MaxPdfMb", 20) : configuration.GetValue("FileStorage:MaxImageMb", 5);

        if (file.Length > maxMb * 1024L * 1024L)
        {
            throw new InvalidOperationException($"File exceeds {maxMb}MB.");
        }

        var contentType = file.ContentType.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        var signature = await ReadSignatureAsync(file, cancellationToken);

        if (isPdf)
        {
            if (!extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || !contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) || !IsPdf(signature))
            {
                throw new InvalidOperationException("Only PDF files are allowed for this upload.");
            }
        }
        else if (!ImageExtensions.Contains(extension) || !ImageMimeTypes.Contains(contentType) || !IsKnownImage(signature, extension))
        {
            throw new InvalidOperationException("Only JPG, PNG, and WebP images are allowed.");
        }
        else
        {
            ValidateImageDimensions(signature);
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
            MimeType = contentType,
            SizeBytes = file.Length,
            Kind = normalizedKind,
            CreatedByAdminUserId = adminId
        };

        db.MediaFiles.Add(media);
        await db.SaveChangesAsync(cancellationToken);

        return new MediaFileDto(media.Id, media.Url, media.OriginalFileName, media.MimeType, media.SizeBytes, media.Kind);
    }

    private static async Task<byte[]> ReadSignatureAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var buffer = new byte[Math.Min(4096, (int)Math.Min(file.Length, 4096))];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
        return buffer[..read];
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

    private void ValidateImageDimensions(ReadOnlySpan<byte> bytes)
    {
        var maxWidth = configuration.GetValue("FileStorage:MaxImageWidth", 4096);
        var maxHeight = configuration.GetValue("FileStorage:MaxImageHeight", 4096);
        var dimensions = TryGetImageDimensions(bytes);

        if (dimensions is null)
        {
            return;
        }

        var (width, height) = dimensions.Value;
        if (width > maxWidth || height > maxHeight)
        {
            throw new InvalidOperationException($"Image dimensions exceed {maxWidth}x{maxHeight}px.");
        }
    }

    private static (int Width, int Height)? TryGetImageDimensions(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 24 &&
            bytes[0] == 0x89 &&
            bytes[1] == 0x50 &&
            bytes[2] == 0x4E &&
            bytes[3] == 0x47)
        {
            return (
                BinaryPrimitives.ReadInt32BigEndian(bytes[16..20]),
                BinaryPrimitives.ReadInt32BigEndian(bytes[20..24]));
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xD8)
        {
            var index = 2;
            while (index + 9 < bytes.Length)
            {
                if (bytes[index] != 0xFF)
                {
                    index++;
                    continue;
                }

                var marker = bytes[index + 1];
                if (marker == 0xC0 || marker == 0xC1 || marker == 0xC2 || marker == 0xC3 || marker == 0xC5 || marker == 0xC6 || marker == 0xC7 || marker == 0xC9 || marker == 0xCA || marker == 0xCB || marker == 0xCD || marker == 0xCE || marker == 0xCF)
                {
                    return (
                        BinaryPrimitives.ReadUInt16BigEndian(bytes[(index + 7)..(index + 9)]),
                        BinaryPrimitives.ReadUInt16BigEndian(bytes[(index + 5)..(index + 7)]));
                }

                if (marker == 0xD8 || marker == 0xD9)
                {
                    index += 2;
                    continue;
                }

                if (index + 4 >= bytes.Length)
                {
                    break;
                }

                var segmentLength = BinaryPrimitives.ReadUInt16BigEndian(bytes[(index + 2)..(index + 4)]);
                if (segmentLength < 2)
                {
                    break;
                }

                index += 2 + segmentLength;
            }
        }

        return null;
    }

    private static Guid? TryGetAdminId(ClaimsPrincipal? user)
    {
        var id = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(id, out var value) ? value : null;
    }
}
