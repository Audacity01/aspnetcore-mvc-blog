using System.Globalization;

namespace MvcBlog.Web.Storage;

/// <summary>The result of checking an upload: the detected format, or the reason it was rejected.</summary>
public readonly record struct ImageUploadCheck(ImageFormat? Format, string? Error)
{
    public bool IsValid => Format is not null;
}

/// <summary>Size and type rules for image uploads, kept free of HTTP types so they are easy to unit test.</summary>
public static class ImageUploadValidator
{
    public static ImageUploadCheck Check(long length, ReadOnlySpan<byte> header, long maxBytes)
    {
        if (length <= 0)
        {
            return new(null, "Choose an image to upload.");
        }

        if (length > maxBytes)
        {
            return new(null, $"Images can be at most {FormatSize(maxBytes)}.");
        }

        var format = ImageFormat.Detect(header);
        return format is null
            ? new(null, "Only JPEG, PNG, GIF and WebP images are accepted.")
            : new(format, null);
    }

    /// <summary>A size as the upload form and its errors show it: "64 KB", "2 MB", "1.5 MB".</summary>
    public static string FormatSize(long bytes) => bytes switch
    {
        >= 1024 * 1024 => string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024d * 1024):0.#} MB"),
        >= 1024 => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1024d:0.#} KB"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{bytes} bytes"),
    };

    /// <summary>Reads the first bytes of the upload, then rewinds the stream so it can be stored.</summary>
    public static async Task<ImageUploadCheck> CheckAsync(Stream content, long length, long maxBytes, CancellationToken cancellationToken = default)
    {
        var header = new byte[ImageFormat.HeaderLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        content.Position = 0;
        return Check(length, header.AsSpan(0, read), maxBytes);
    }
}
