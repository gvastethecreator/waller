using CommunityToolkit.Mvvm.ComponentModel;
using Waller.Native.Core.Models;

namespace Waller.Native.App.ViewModels;

/// <summary>A wallpaper the preset keeps for a monitor that is not connected.</summary>
public sealed partial class MissingMonitorRowViewModel(PresetAssignment assignment) : ObservableObject
{
    public PresetAssignment Assignment { get; } =
        assignment ?? throw new ArgumentNullException(nameof(assignment));

    public string DisplayName => Assignment.SavedMonitor.DeviceName ?? Assignment.SavedMonitor.MonitorKey;

    [ObservableProperty]
    public partial string AccessibleName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Details { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string UseLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ForgetLabel { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool CanUse { get; private set; }

    internal void Update(LocalizedText text, MonitorTileViewModel? target)
    {
        ArgumentNullException.ThrowIfNull(text);
        AccessibleName = text.Format(text.MissingMonitorFormat, DisplayName);
        Details = $"{AccessibleName}{Environment.NewLine}{text.Source(Assignment.Source)}";
        CanUse = target is not null;
        UseLabel = text.Format(text.UseOnMonitorFormat, target?.Number.ToString(text.Culture) ?? string.Empty);
        ForgetLabel = text.Forget;
    }
}
