using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Waller.Native.App.ViewModels;

namespace Waller.Native.App.Controls;

/// <summary>What is open, what just happened, and Apply.</summary>
public sealed partial class ShellHeader : UserControl
{
    /// <summary>Most runs end before anyone could cancel them.</summary>
    private static readonly TimeSpan CancelDelay = TimeSpan.FromMilliseconds(500);

    private readonly DispatcherTimer cancelTimer = new() { Interval = CancelDelay };

    public ShellHeader()
    {
        InitializeComponent();
        FlyoutMotion.Attach(PresetsFlyout);
        FlyoutMotion.Attach(SettingsFlyout);
        ApplyShortcut.Attach(PresetsList, () => Apply);
        ApplyShortcut.Attach(SettingsList, () => Apply);
        PresetsFlyout.Opening += OnPresetsOpening;
        PresetsFlyout.Opened += (_, _) => PresetsList.FocusStart();
        PresetsFlyout.Closed += (_, _) => PresetsList.Close();
        PresetsList.Done += PresetsFlyout.Hide;
        cancelTimer.Tick += (_, _) =>
        {
            cancelTimer.Stop();
            CancelRoom.IsOpen = Apply?.IsApplying == true;
        };
    }

    public MainPageViewModel? ViewModel
    {
        get;
        set
        {
            if (field is not null)
            {
                field.Apply.PropertyChanged -= OnApplyPropertyChanged;
                field.Presets.NameNeeded -= OpenPresets;
            }

            field = value;
            PresetsList.ViewModel = value?.Presets;
            SettingsList.ViewModel = value;
            Notices.ViewModel = value;
            Bindings.Update();
            if (value is not null)
            {
                value.Apply.PropertyChanged += OnApplyPropertyChanged;
                value.Presets.NameNeeded += OpenPresets;
            }
        }
    }

    public ApplyViewModel? Apply => ViewModel?.Apply;

    public PresetsViewModel? Presets => ViewModel?.Presets;

    internal void OpenPresets()
    {
        if (PresetsFlyout.IsOpen)
        {
            PresetsList.FocusStart();
        }
        else if (PresetsButton.IsEnabled)
        {
            PresetsFlyout.ShowAt(PresetsButton);
        }
    }

    internal void OpenSettings() => SettingsFlyout.ShowAt(SettingsButton);

    private string Shortcut(string text, string keys) => $"{text} ({keys})";

    private async void OnPresetsOpening(object? sender, object args)
    {
        if (ViewModel is { } viewModel)
        {
            await viewModel.Presets.RefreshAsync();
            if (PresetsFlyout.IsOpen)
            {
                PresetsList.FocusStart();
            }
        }
    }

    private void OnApplyPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (Apply?.IsApplying == true)
        {
            if (!CancelRoom.IsOpen && !cancelTimer.IsEnabled)
            {
                cancelTimer.Start();
            }

            return;
        }

        cancelTimer.Stop();
        if (CancelRoom.IsOpen && CancelApplyButton.FocusState != FocusState.Unfocused)
        {
            ApplyButton.Focus(FocusState.Programmatic);
        }

        CancelRoom.IsOpen = false;
    }
}
