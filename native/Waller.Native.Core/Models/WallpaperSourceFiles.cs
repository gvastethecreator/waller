namespace Waller.Native.Core.Models;

public static class WallpaperSourceFiles
{
    public static bool IsMissingImageFile(WallpaperSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source.Kind switch
        {
            WallpaperSourceKind.Image => WallpaperSourcePath.IsMissingImagePath(source.ImagePath),
            WallpaperSourceKind.Folder => WallpaperFolderRotation.Images(source.FolderPath).Count == 0,
            _ => false,
        };
    }

    public static bool HasExistingImageFile(WallpaperSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source.Kind switch
        {
            WallpaperSourceKind.Image => WallpaperSourcePath.IsExistingImagePath(source.ImagePath),
            WallpaperSourceKind.Folder => WallpaperFolderRotation.Images(source.FolderPath).Count > 0,
            _ => false,
        };
    }

    /// <summary>The image file this source shows now on the monitor with <paramref name="displayIndex"/>.</summary>
    public static string? CurrentImagePath(WallpaperSource source, int displayIndex, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source.Kind switch
        {
            WallpaperSourceKind.Image when WallpaperSourcePath.IsExistingImagePath(source.ImagePath) => source.ImagePath,
            WallpaperSourceKind.Folder => WallpaperFolderRotation.CurrentImage(source, displayIndex, now),
            _ => null,
        };
    }

    public static string? ImageFileName(WallpaperSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source.Kind == WallpaperSourceKind.Image
            ? WallpaperSourcePath.FileName(source.ImagePath)
            : null;
    }
}
