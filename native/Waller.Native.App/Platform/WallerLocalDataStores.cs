using Waller.Native.Core.Presets;
using Waller.Native.Core.Rendering;
using Waller.Native.Core.Settings;
using Waller.Native.Core.Windows;
using Waller.Native.Workflows.Storage;

namespace Waller.Native.App.Platform;

internal sealed record WallerLocalDataStores
{
    public WallerLocalDataStores(
        PresetStore Presets,
        UserSettingsStore Settings,
        RenderedWallpaperStore RenderedWallpapers,
        RestorePointStore RestorePoint)
    {
        ArgumentNullException.ThrowIfNull(Presets);
        ArgumentNullException.ThrowIfNull(Settings);
        ArgumentNullException.ThrowIfNull(RenderedWallpapers);
        ArgumentNullException.ThrowIfNull(RestorePoint);

        this.Presets = Presets;
        this.Settings = Settings;
        this.RenderedWallpapers = RenderedWallpapers;
        this.RestorePoint = RestorePoint;
    }

    public RestorePointStore RestorePoint { get; }

    public PresetStore Presets { get; }

    public UserSettingsStore Settings { get; }

    public RenderedWallpaperStore RenderedWallpapers { get; }

    public static WallerLocalDataStores CreateDefault() =>
        Create(WallerAppDataPaths.Current);

    public static WallerLocalDataStores Create(string rootDirectory) =>
        Create(new LocalDataLayout(rootDirectory, rootDirectory));

    public static WallerLocalDataStores Create(LocalDataLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return new(
            new PresetStore(layout.AppDataRoot),
            new UserSettingsStore(layout.AppDataRoot),
            new RenderedWallpaperStore(layout.RenderedCacheRoot, DesktopWallpaperFiles.TryReadInUse),
            new RestorePointStore(layout.AppDataRoot));
    }
}
