using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Waller.Native.App.Platform;
using Waller.Native.Core.Settings;

namespace Waller.Native.App.ViewModels;

/// <summary>Settings take effect and are saved as soon as they change.</summary>
public sealed partial class MainPageViewModel
{
    private bool isLoadingSettings;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RequestedTheme))]
    public partial AppThemePreference Theme { get; set; } = AppThemePreference.Dark;

    [ObservableProperty]
    public partial string Language { get; set; } = AppLanguages.Automatic;

    [ObservableProperty]
    public partial bool StartsWithWindows { get; private set; }

    public LocalizedText Text { get; private set; } =
        LocalizedText.For(AppLanguages.Automatic, SystemLanguage.Current);

    public ElementTheme RequestedTheme => ThemePreferenceMapper.ToElementTheme(Theme);

    partial void OnThemeChanged(AppThemePreference value) => _ = SaveSettingsAsync();

    partial void OnLanguageChanged(string value)
    {
        Text = LocalizedText.For(value, SystemLanguage.Current);
        OnPropertyChanged(nameof(Text));
        RefreshSession(followsPointer: false);
        _ = SaveSettingsAsync();
    }

    [RelayCommand]
    private void ClearCache()
    {
        var result = localData.RenderedWallpapers.Clear();
        Report(
            result.HasFailures
                ? Text.Format(Text.CachePartiallyClearedFormat, result.Deleted, result.Failed)
                : Text.Format(Text.CacheClearedFormat, result.Deleted),
            NoticeTone.Info);
    }

    internal async Task SetStartsWithWindowsAsync(bool requested)
    {
        if (requested == StartsWithWindows)
        {
            return;
        }

        try
        {
            StartsWithWindows = await StartupRegistration.SetEnabledAsync(requested);
        }
        catch (Exception)
        {
            StartsWithWindows = !requested;
        }

        if (StartsWithWindows != requested)
        {
            // The switch already moved; put it back where Windows left the setting.
            OnPropertyChanged(nameof(StartsWithWindows));
            Report(Text.StartWithWindowsFailed, NoticeTone.Error);
        }
    }

    private async Task LoadSettingsAsync()
    {
        var settings = await userSettings.LoadAsync();
        isLoadingSettings = true;
        try
        {
            Theme = settings.Theme;
            Language = settings.Language;
            Presets.LastSelectedPresetId = settings.LastSelectedPresetId;
        }
        finally
        {
            isLoadingSettings = false;
        }
    }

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

    private async Task SaveSettingsAsync()
    {
        if (isLoadingSettings)
        {
            return;
        }

        var result = await userSettings.UpdatePreferencesAsync(Theme, Language, Presets.LastSelectedPresetId);
        if (!result.Succeeded)
        {
            Report(Text.LocalDataWriteFailed, NoticeTone.Error);
        }
    }
}
