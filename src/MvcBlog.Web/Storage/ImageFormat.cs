namespace MvcBlog.Web.Storage;

/// <summary>An image type the blog accepts. SVG is deliberately absent because it can carry script.</summary>
public sealed record ImageFormat(string Extension, string ContentType)
{
    /// <summary>Bytes needed by <see cref="Detect"/>.</summary>
    public const int HeaderLength = 12;

    public static readonly ImageFormat Jpeg = new(".jpg", "image/jpeg");
    public static readonly ImageFormat Png = new(".png", "image/png");
    public static readonly ImageFormat Gif = new(".gif", "image/gif");
    public static readonly ImageFormat WebP = new(".webp", "image/webp");

    public static IReadOnlyList<ImageFormat> All { get; } = [Jpeg, Png, Gif, WebP];

    /// <summary>
    /// Identifies the format from the file signature (magic bytes). The client's file name and Content-Type
    /// header are not trusted.
    /// </summary>
    public static ImageFormat? Detect(ReadOnlySpan<byte> header)
    {
        ReadOnlySpan<byte> jpeg = [0xFF, 0xD8, 0xFF];
        ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        if (header.StartsWith(jpeg))
        {
            return Jpeg;
        }

        if (header.StartsWith(png))
        {
            return Png;
        }

        if (header.StartsWith("GIF87a"u8) || header.StartsWith("GIF89a"u8))
        {
            return Gif;
        }

        if (header.Length >= HeaderLength && header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
        {
            return WebP;
        }

        return null;
    }

    /// <summary>Maps a stored image name back to its format, using the extension the app gave it.</summary>
    public static ImageFormat? FromFileName(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return All.FirstOrDefault(f => string.Equals(f.Extension, extension, StringComparison.OrdinalIgnoreCase));
    }
}
