using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Waller.Native.App.Platform;

namespace Waller.Native.App.ViewModels;

public sealed partial class MainPageViewModel
{
    [ObservableProperty]
    public partial bool StartsWithWindows { get; set; }

    private async Task LoadStartWithWindowsAsync()
    {
        try
        {
            StartsWithWindows = await StartupRegistration.IsEnabledAsync();
        }
        catch (Exception)
        {
            StartsWithWindows = false;
        }
    }

    [RelayCommand]
    private async Task RestorePrevious()
    {
        if (!CanStartApply)
        {
            return;
        }

        var restored = await restorePoints.RestoreSessionAsync(workspace.ActiveSession);
        if (restored is null)
        {
            StatusText = Text.NothingToRestore;
            return;
        }

        workspace.ReplaceActiveSession(restored);
        RefreshSessionSurface(selectFirst: false);
        await Presets.RefreshAsync(selectPresetId: null);
        await Apply.ApplyAllCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task ToggleStartWithWindows()
    {
        var requested = !StartsWithWindows;
        try
        {
            StartsWithWindows = await StartupRegistration.SetEnabledAsync(requested);
        }
        catch (Exception)
        {
            OnPropertyChanged(nameof(StartsWithWindows));
        }

        if (StartsWithWindows != requested)
        {
            StatusText = Text.StartWithWindowsFailed;
        }
    }
}
