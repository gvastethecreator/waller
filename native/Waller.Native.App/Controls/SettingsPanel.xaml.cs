using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Waller.Native.App.ViewModels;
using Waller.Native.Core.Settings;

namespace Waller.Native.App.Controls;

/// <summary>Settings take effect as soon as they change; there is nothing to save.</summary>
public sealed partial class SettingsPanel : UserControl
{
    private static readonly AppThemePreference[] Themes =
        [AppThemePreference.System, AppThemePreference.Light, AppThemePreference.Dark];

    private static readonly string[] Languages =
        [AppLanguages.Automatic, AppLanguages.English, AppLanguages.Spanish];

    public SettingsPanel()
    {
        InitializeComponent();
        ThemeChoice.Chosen += index => ViewModel!.Theme = Themes[index];
        LanguageChoice.Chosen += index => ViewModel!.Language = Languages[index];
    }

    public MainPageViewModel? ViewModel
    {
        get;
        set
        {
            if (field is not null)
            {
                field.PropertyChanged -= OnViewModelPropertyChanged;
            }

            field = value;
            Bindings.Update();
            if (value is not null)
            {
                value.PropertyChanged += OnViewModelPropertyChanged;
                ShowChoices();
                ShowStartup();
            }
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(MainPageViewModel.Text) or nameof(MainPageViewModel.Theme) or nameof(MainPageViewModel.Language):
                ShowChoices();
                break;
            case nameof(MainPageViewModel.StartsWithWindows):
                ShowStartup();
                break;
        }
    }

    private void ShowChoices()
    {
        var text = ViewModel!.Text;
        ThemeChoice.Show(
            text.Theme,
            new[] { text.ThemeSystem, text.ThemeLight, text.ThemeDark },
            Array.IndexOf(Themes, ViewModel.Theme));

        // Each language in its own words, so it can be found from the other one.
        LanguageChoice.Show(
            text.Language,
            new[] { text.LanguageAutomatic, "English", "Español" },
            Math.Max(0, Array.IndexOf(Languages, ViewModel.Language)));
    }

    private void ShowStartup() => StartupSwitch.IsOn = ViewModel!.StartsWithWindows;

    private async void OnStartupToggled(object sender, RoutedEventArgs args)
    {
        if (ViewModel is { } viewModel)
        {
            await viewModel.SetStartsWithWindowsAsync(StartupSwitch.IsOn);
        }
    }
}
