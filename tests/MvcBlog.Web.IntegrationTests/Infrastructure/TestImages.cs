namespace MvcBlog.Web.IntegrationTests.Infrastructure;

public static class TestImages
{
    /// <summary>A valid 1x1 transparent PNG.</summary>
    public static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    /// <summary>A PNG signature followed by padding: passes the type check, fails the size check.</summary>
    public static byte[] OversizedPng(int size)
    {
        var bytes = new byte[size];
        Png.AsSpan(0, 16).CopyTo(bytes);
        return bytes;
    }
}
