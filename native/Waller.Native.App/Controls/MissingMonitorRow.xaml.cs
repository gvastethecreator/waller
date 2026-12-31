using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Waller.Native.App.ViewModels;
using Waller.Native.Core.Models;

namespace Waller.Native.App.Controls;

/// <summary>A wallpaper saved for a monitor that is not connected: use it on another one, or forget it.</summary>
public sealed partial class MissingMonitorRow : UserControl
{
    private const double ScreenHeight = 32;

    public MissingMonitorRow()
    {
        InitializeComponent();
    }

    public event Action<MissingMonitorRowViewModel>? UseRequested;

    public event Action<MissingMonitorRowViewModel>? ForgetRequested;

    public MissingMonitorRowViewModel? Row
    {
        get;
        set
        {
            field = value;
            Bindings.Update();
            if (value is null)
            {
                return;
            }

            var bounds = value.Assignment.SavedMonitor.Bounds;
            Wallpaper.Width = Math.Min(60, ScreenHeight * bounds.Width / bounds.Height);
            Wallpaper.Show(
                value.Assignment,
                bounds,
                spanArea: null,
                WallpaperSourceFiles.CurrentImagePath(value.Assignment, value.Assignment.SavedMonitor, DateTimeOffset.UtcNow));
        }
    }

    private void OnUseClick(object sender, RoutedEventArgs args)
    {
        if (Row is { } row)
        {
            UseRequested?.Invoke(row);
        }
    }

    private void OnForgetClick(object sender, RoutedEventArgs args)
    {
        if (Row is { } row)
        {
            ForgetRequested?.Invoke(row);
        }
    }
}
