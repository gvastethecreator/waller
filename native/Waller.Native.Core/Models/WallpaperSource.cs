namespace Waller.Native.Core.Models;

public enum WallpaperSourceKind
{
    Image,
    SolidColor,
    Empty,
    Folder,
}

public sealed record WallpaperSource
{
    private WallpaperSourceKind kind;

    public WallpaperSource(
        WallpaperSourceKind Kind,
        string? ImagePath = null,
        string? ColorHex = null,
        string? FolderPath = null,
        int IntervalMinutes = 0)
    {
        this.Kind = Kind;
        this.ImagePath = ImagePath;
        this.ColorHex = ColorHex;
        this.FolderPath = FolderPath;
        this.IntervalMinutes = IntervalMinutes;
    }

    public WallpaperSourceKind Kind
    {
        get => kind;
        init
        {
            kind = DefinedEnumValue.Require(
                value,
                nameof(value),
                "Wallpaper source kind is not supported.");
        }
    }

    public string? ImagePath { get; init; }

    public string? ColorHex { get; init; }

    /// <summary>Folder whose images rotate on this monitor every <see cref="IntervalMinutes"/>.</summary>
    public string? FolderPath { get; init; }

    public int IntervalMinutes { get; init; }

    public static WallpaperSource Empty { get; } = new(WallpaperSourceKind.Empty);

    public static WallpaperSource FromImage(string imagePath)
    {
        return new WallpaperSource(WallpaperSourceKind.Image, WallpaperSourcePath.NormalizeImagePath(imagePath));
    }

    public static WallpaperSource FromSolidColor(string colorHex)
    {
        var normalized = ColorHexValue.Normalize(colorHex);
        return new WallpaperSource(WallpaperSourceKind.SolidColor, ColorHex: normalized);
    }

    public static WallpaperSource FromFolder(string folderPath, int intervalMinutes)
    {
        return TryNormalizeFolder(folderPath, intervalMinutes)
            ?? throw new ArgumentException("Folder source path must be fully qualified.", nameof(folderPath));
    }

    public static WallpaperSource? TryNormalize(WallpaperSource? source)
    {
        if (source is null || !DefinedEnumValue.IsDefined(source.Kind))
        {
            return null;
        }

        return source.Kind switch
        {
            WallpaperSourceKind.Empty => Empty,
            WallpaperSourceKind.Image => WallpaperSourcePath.TryNormalizeImagePath(source.ImagePath, out var imagePath)
                ? new WallpaperSource(WallpaperSourceKind.Image, imagePath)
                : null,
            WallpaperSourceKind.SolidColor => ColorHexValue.TryParse(source.ColorHex, out var color)
                ? new WallpaperSource(WallpaperSourceKind.SolidColor, ColorHex: color.ToHex())
                : null,
            WallpaperSourceKind.Folder => TryNormalizeFolder(source.FolderPath, source.IntervalMinutes),
            _ => null,
        };
    }

    private static WallpaperSource? TryNormalizeFolder(string? folderPath, int intervalMinutes)
    {
        var trimmed = folderPath?.Trim();
        return string.IsNullOrEmpty(trimmed) || !Path.IsPathFullyQualified(trimmed)
            ? null
            : new WallpaperSource(
                WallpaperSourceKind.Folder,
                FolderPath: trimmed,
                IntervalMinutes: WallpaperFolderRotation.ClampInterval(intervalMinutes));
    }

    public static string NormalizeColorHex(string colorHex) => ColorHexValue.Normalize(colorHex);
}
