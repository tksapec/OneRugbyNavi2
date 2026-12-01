namespace OneRugbyNavi2;

public static class ImageBoundsValidator
{
    public const int MaximumDimension = 4096;
    public const long MaximumPixelCount = 4_000_000;

    public static bool IsWithinLimits(ReadOnlySpan<byte> data)
        => TryGetDimensions(data, out var width, out var height) && width <= MaximumDimension && height <= MaximumDimension &&
           (long)width * height <= MaximumPixelCount;

    public static bool TryGetDimensions(ReadOnlySpan<byte> data, out int width, out int height)
    {
        width = height = 0;
        if (ImageSignatureValidator.GetExtension(data) == ".png" && data.Length >= 24)
        {
            width = ReadInt32BigEndian(data.Slice(16, 4));
            height = ReadInt32BigEndian(data.Slice(20, 4));
        }
        else if (ImageSignatureValidator.GetExtension(data) == ".gif" && data.Length >= 10)
        {
            width = data[6] | data[7] << 8;
            height = data[8] | data[9] << 8;
        }
        else if (ImageSignatureValidator.GetExtension(data) == ".jpg")
        {
            return TryGetJpegDimensions(data, out width, out height);
        }
        else if (ImageSignatureValidator.GetExtension(data) == ".webp")
        {
            return TryGetWebpDimensions(data, out width, out height);
        }
        return width > 0 && height > 0;
    }

    private static bool TryGetJpegDimensions(ReadOnlySpan<byte> data, out int width, out int height)
    {
        width = height = 0;
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8) return false;
        var index = 2;
        var scanLimit = Math.Min(data.Length, 64 * 1024);
        while (index + 4 <= scanLimit)
        {
            while (index < scanLimit && data[index] != 0xFF) index++;
            while (index < scanLimit && data[index] == 0xFF) index++;
            if (index >= scanLimit) return false;
            var marker = data[index++];
            if (marker is 0xD8 or 0xD9 or 0x01 || marker is >= 0xD0 and <= 0xD7) continue;
            if (index + 2 > scanLimit) return false;
            var segmentLength = data[index] << 8 | data[index + 1];
            if (segmentLength < 2 || index + segmentLength > scanLimit) return false;
            if (marker is 0xC0 or 0xC1 or 0xC2 or 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF)
            {
                if (segmentLength < 7) return false;
                height = data[index + 3] << 8 | data[index + 4];
                width = data[index + 5] << 8 | data[index + 6];
                return width > 0 && height > 0;
            }
            index += segmentLength;
        }
        return false;
    }

    private static bool TryGetWebpDimensions(ReadOnlySpan<byte> data, out int width, out int height)
    {
        width = height = 0;
        if (data.Length >= 30 && data.Slice(12, 4).SequenceEqual("VP8X"u8))
        {
            width = 1 + ReadUInt24LittleEndian(data.Slice(24, 3));
            height = 1 + ReadUInt24LittleEndian(data.Slice(27, 3));
        }
        else if (data.Length >= 30 && data.Slice(12, 4).SequenceEqual("VP8 "u8) &&
                 data[23] == 0x9D && data[24] == 0x01 && data[25] == 0x2A)
        {
            width = (data[26] | data[27] << 8) & 0x3FFF;
            height = (data[28] | data[29] << 8) & 0x3FFF;
        }
        else if (data.Length >= 25 && data.Slice(12, 4).SequenceEqual("VP8L"u8) && data[20] == 0x2F)
        {
            width = 1 + data[21] + ((data[22] & 0x3F) << 8);
            height = 1 + (data[22] >> 6) + (data[23] << 2) + ((data[24] & 0x0F) << 10);
        }
        return width > 0 && height > 0;
    }

    private static int ReadInt32BigEndian(ReadOnlySpan<byte> bytes)
        => bytes[0] << 24 | bytes[1] << 16 | bytes[2] << 8 | bytes[3];

    private static int ReadUInt24LittleEndian(ReadOnlySpan<byte> bytes)
        => bytes[0] | bytes[1] << 8 | bytes[2] << 16;
}
