using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class ImageBoundsValidatorTests
{
    [Fact]
    public void Accepts_bounded_png_dimensions()
    {
        var png = PngHeader(1200, 800);
        Assert.True(ImageBoundsValidator.IsWithinLimits(png));
        Assert.True(ImageBoundsValidator.TryGetDimensions(png, out var width, out var height));
        Assert.Equal((1200, 800), (width, height));
    }

    [Theory]
    [InlineData(4097, 1)]
    [InlineData(2048, 2048)]
    [InlineData(0, 100)]
    public void Rejects_oversized_or_invalid_png_dimensions(int width, int height)
        => Assert.False(ImageBoundsValidator.IsWithinLimits(PngHeader(width, height)));

    [Fact]
    public void Rejects_truncated_or_unrecognized_image_headers()
    {
        Assert.False(ImageBoundsValidator.IsWithinLimits([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));
        Assert.False(ImageBoundsValidator.IsWithinLimits("<html>"u8));
    }

    [Fact]
    public void Reads_jpeg_gif_and_webp_dimensions()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x11, 0x08, 0x03, 0xE8, 0x04, 0xB0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        Assert.True(ImageBoundsValidator.TryGetDimensions(jpeg, out var jpegWidth, out var jpegHeight));
        Assert.Equal((1200, 1000), (jpegWidth, jpegHeight));

        byte[] gif = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0xB0, 0x04, 0xE8, 0x03];
        Assert.True(ImageBoundsValidator.TryGetDimensions(gif, out var gifWidth, out var gifHeight));
        Assert.Equal((1200, 1000), (gifWidth, gifHeight));

        var webp = new byte[30];
        "RIFF"u8.CopyTo(webp);
        "WEBP"u8.CopyTo(webp.AsSpan(8));
        "VP8X"u8.CopyTo(webp.AsSpan(12));
        webp[24] = 0xAF; webp[25] = 0x04;
        webp[27] = 0xE7; webp[28] = 0x03;
        Assert.True(ImageBoundsValidator.TryGetDimensions(webp, out var webpWidth, out var webpHeight));
        Assert.Equal((1200, 1000), (webpWidth, webpHeight));
    }

    private static byte[] PngHeader(int width, int height)
    {
        var bytes = new byte[24];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
        WriteBigEndian(bytes, 16, width);
        WriteBigEndian(bytes, 20, height);
        return bytes;
    }

    private static void WriteBigEndian(byte[] bytes, int offset, int value)
    {
        bytes[offset] = (byte)(value >> 24);
        bytes[offset + 1] = (byte)(value >> 16);
        bytes[offset + 2] = (byte)(value >> 8);
        bytes[offset + 3] = (byte)value;
    }
}
