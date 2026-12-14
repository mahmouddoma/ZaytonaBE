using SkiaSharp;
using System.Buffers.Binary;

namespace Zytonaa.Api.Services;

public static class UploadValidation
{
    // Bound concurrent native allocations as well as per-file dimensions/work.
    private static readonly SemaphoreSlim DecodeSlots = new(2);

    public static async Task ValidateImageAsync(byte[] bytes, string extension, string mime, IConfiguration configuration, CancellationToken ct)
    {
        await DecodeSlots.WaitAsync(ct);
        try
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            if (codec is null) throw new RequestValidationException("Malformed image.");
            var expected = extension.ToLowerInvariant() switch
            {
                ".png" => SKEncodedImageFormat.Png,
                ".webp" => SKEncodedImageFormat.Webp,
                _ => SKEncodedImageFormat.Jpeg
            };
            var expectedMime = expected switch { SKEncodedImageFormat.Png => "image/png", SKEncodedImageFormat.Webp => "image/webp", _ => "image/jpeg" };
            if (codec.EncodedFormat != expected || !(mime.Equals(expectedMime, StringComparison.OrdinalIgnoreCase) || expected == SKEncodedImageFormat.Jpeg && mime.Equals("image/jpg", StringComparison.OrdinalIgnoreCase)))
                throw new RequestValidationException("Image extension, MIME and decoded format must match.");
            ValidateContainer(bytes, expected);
            var width = codec.Info.Width;
            var height = codec.Info.Height;
            var frames = Math.Max(1, codec.FrameCount);
            var pixels = (long)width * height;
            if (width <= 0 || height <= 0 || width > configuration.GetValue("FileStorage:MaxImageWidth", 4096) || height > configuration.GetValue("FileStorage:MaxImageHeight", 4096) ||
                pixels > Math.Min(configuration.GetValue("FileStorage:MaxDecodedPixels", 16_777_216L), 16_777_216L) || frames > 100 || pixels * frames * (frames + 1L) / 2 > 67_108_864L)
                throw new RequestValidationException("Image dimensions or decoded resource limits exceeded.");
            using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
            if (bitmap.GetPixels() == IntPtr.Zero) throw new RequestValidationException("Image allocation failed.");
            for (var frame = 0; frame < frames; frame++)
            {
                ct.ThrowIfCancellationRequested();
                if (codec.GetPixels(bitmap.Info, bitmap.GetPixels(), new SKCodecOptions(frame)) != SKCodecResult.Success)
                    throw new RequestValidationException("Malformed or incomplete image.");
            }
        }
        finally { DecodeSlots.Release(); }
    }

    private static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(value =>
    {
        var crc = (uint)value;
        for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0u);
        return crc;
    }).ToArray();

    private static void ValidateContainer(byte[] bytes, SKEncodedImageFormat format)
    {
        if (format == SKEncodedImageFormat.Jpeg && (bytes.Length < 2 || bytes[^2] != 0xff || bytes[^1] != 0xd9))
            throw new RequestValidationException("Incomplete JPEG container.");
        if (format == SKEncodedImageFormat.Webp && (bytes.Length < 12 || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(4, 4)) != bytes.Length - 8))
            throw new RequestValidationException("Invalid WebP container length.");
        if (format != SKEncodedImageFormat.Png) return;
        var offset = 8;
        while (offset <= bytes.Length - 12)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset, 4));
            if (length > bytes.Length - offset - 12) break;
            var count = (int)length;
            var crc = 0xffffffffu;
            for (var i = offset + 4; i < offset + 8 + count; i++) crc = CrcTable[(crc ^ bytes[i]) & 255] ^ (crc >> 8);
            if ((crc ^ 0xffffffffu) != BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset + 8 + count, 4))) break;
            var end = bytes.AsSpan(offset + 4, 4).SequenceEqual("IEND"u8);
            offset += count + 12;
            if (end)
            {
                if (count == 0 && offset == bytes.Length) return;
                break;
            }
        }
        throw new RequestValidationException("Invalid PNG chunks, checksum or end marker.");
    }

    public static void ValidatePdf(byte[] bytes)
    {
        // Structural envelope only. A PDF parser or antivirus is not implied.
        var header = System.Text.Encoding.ASCII.GetString(bytes, 0, Math.Min(8, bytes.Length));
        var tail = System.Text.Encoding.ASCII.GetString(bytes, Math.Max(0, bytes.Length - 1024), Math.Min(1024, bytes.Length));
        if (!(header.StartsWith("%PDF-1.") || header.StartsWith("%PDF-2.")) || !tail.Contains("%%EOF", StringComparison.Ordinal))
            throw new RequestValidationException("Malformed PDF envelope.");
    }
}
