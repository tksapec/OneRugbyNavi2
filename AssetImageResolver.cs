namespace OneRugbyNavi2;

public static class AssetImageResolver
{
    public static ImageSource? CreateImageSource(string? localPath)
    {
        if (string.IsNullOrWhiteSpace(localPath))
        {
            return null;
        }

        if (Path.IsPathRooted(localPath))
        {
            return File.Exists(localPath) ? ImageSource.FromFile(localPath) : null;
        }

        var normalized = localPath.Replace('\\', '/').TrimStart('/');
        var appDataPath = Path.Combine(AppServices.Database.AppDataRoot, normalized.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(appDataPath))
        {
            return ImageSource.FromFile(appDataPath);
        }

        return new StreamImageSource
        {
            Stream = async cancellationToken =>
            {
                try
                {
                    return await FileSystem.OpenAppPackageFileAsync(normalized);
                }
                catch
                {
                    return Stream.Null;
                }
            }
        };
    }
}
