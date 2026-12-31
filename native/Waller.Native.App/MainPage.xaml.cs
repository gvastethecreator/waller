using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Waller.Native.App.Controls;
using Waller.Native.App.ViewModels;
using Windows.System;

namespace Waller.Native.App;

/// <summary>The whole app: the header, and the desktop with its monitors.</summary>
public sealed partial class MainPage : Page
{
    public MainPageViewModel ViewModel { get; }

    internal event Action<ElementTheme>? RequestedThemeChanged;

    internal MainPage(MainPageViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ViewModel = viewModel;
        InitializeComponent();
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.ConfirmDiscardChanges = ConfirmDiscardChangesAsync;
        KeyDown += OnKeyDown;
        ApplyShortcut.Attach(this, () => ViewModel.Apply);
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        try
        {
            await ViewModel.InitializeAsync();
        }
        catch (Exception)
        {
            ViewModel.ReportInitializationFailure();
        }
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Escape && ViewModel.Notice is not null)
        {
            ViewModel.DismissNotice();
            args.Handled = true;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(ViewModel.RequestedTheme))
        {
            RequestedThemeChanged?.Invoke(ViewModel.RequestedTheme);
        }
    }

    private void OnSaveInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        ViewModel.Presets.SaveCommand.Execute(null);
    }

    private void OnSaveAsInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        ViewModel.Presets.SaveAsCommand.Execute(null);
    }

    private void OnPresetsInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        Header.OpenPresets();
    }

    private void OnSettingsInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        Header.OpenSettings();
    }

    private void OnDetectInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        ViewModel.DetectMonitorsCommand.Execute(null);
    }

    private void OnApplyInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        ViewModel.Apply.ApplyPendingCommand.Execute(null);
    }

    private bool confirmingDiscard;

    private async Task<bool> ConfirmDiscardChangesAsync()
    {
        if (confirmingDiscard)
        {
            return false;
        }

        var text = ViewModel.Text;
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            RequestedTheme = ActualTheme,
            Title = text.DiscardChangesTitle,
            Content = text.DiscardChangesMessage,
            PrimaryButtonText = text.Discard,
            CloseButtonText = text.Cancel,
            DefaultButton = ContentDialogButton.Close,
        };
        confirmingDiscard = true;
        try
        {
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        finally
        {
            confirmingDiscard = false;
        }
    }
}
