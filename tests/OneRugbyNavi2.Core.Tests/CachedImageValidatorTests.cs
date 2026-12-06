using System.Security.Cryptography;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class CachedImageValidatorTests
{
    [Fact]
    public void Content_addressed_image_cache_rejects_corruption_and_valid_bytes_under_wrong_hash()
    {
        var root = Path.Combine(Path.GetTempPath(), "cached-image-validator-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var expected = PngHeader(32, 24, 1);
            var expectedHash = Convert.ToHexString(SHA256.HashData(expected)).ToLowerInvariant();
            var cachePath = Path.Combine(root, expectedHash + ".png");
            File.WriteAllBytes(cachePath, expected);
            Assert.True(CachedImageValidator.IsVerified(cachePath, 1024));

            var corrupted = PngHeader(32, 24, 2);
            File.WriteAllBytes(cachePath, corrupted);
            Assert.False(CachedImageValidator.IsVerified(cachePath, 1024));

            var validDifferentImage = PngHeader(33, 24, 1);
            File.WriteAllBytes(cachePath, validDifferentImage);
            Assert.True(ImageBoundsValidator.IsWithinLimits(validDifferentImage));
            Assert.False(CachedImageValidator.IsVerified(cachePath, 1024));
            Assert.False(CachedImageValidator.IsVerified(cachePath, 10));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }

    private static byte[] PngHeader(int width, int height, byte discriminator)
    {
        var bytes = new byte[24];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
        bytes[16] = (byte)(width >> 24); bytes[17] = (byte)(width >> 16); bytes[18] = (byte)(width >> 8); bytes[19] = (byte)width;
        bytes[20] = (byte)(height >> 24); bytes[21] = (byte)(height >> 16); bytes[22] = (byte)(height >> 8); bytes[23] = (byte)height;
        bytes[8] = discriminator;
        return bytes;
    }
}
