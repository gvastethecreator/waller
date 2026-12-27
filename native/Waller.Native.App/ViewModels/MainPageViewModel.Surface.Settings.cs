using Microsoft.UI.Xaml;

namespace Waller.Native.App.ViewModels;

public sealed partial class MainPageViewModel
{
    public string AppVersionText => Text.Format(
        Text.VersionFormat,
        typeof(MainPageViewModel).Assembly.GetName().Version?.ToString(3) ?? string.Empty);

    public ElementTheme RequestedTheme => ThemePreferenceMapper.ToElementTheme(SelectedThemePreference);
}
