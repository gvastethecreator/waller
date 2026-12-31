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

    /// <summary>The image file this assignment shows now on <paramref name="monitor"/>.</summary>
    public static string? CurrentImagePath(PresetAssignment assignment, MonitorIdentity monitor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(monitor);

        var source = assignment.Source;
        // Monitors that share a Span image must all be on the same file of the folder.
        var displayIndex = assignment.Placement.FitMode == WallpaperFitMode.Span ? 0 : monitor.DisplayIndex;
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
