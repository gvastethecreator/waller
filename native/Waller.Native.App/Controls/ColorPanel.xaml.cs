using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Waller.Native.App.ViewModels;
using Windows.System;

namespace Waller.Native.App.Controls;

/// <summary>Ready colors, any color, and its hex value. The monitor changes while choosing.</summary>
public sealed partial class ColorPanel : UserControl
{
    private bool isLoading;

    public ColorPanel()
    {
        InitializeComponent();
    }

    public MonitorEditorViewModel? ViewModel
    {
        get;
        set
        {
            field = value;
            Bindings.Update();
        }
    }

    internal IReadOnlyList<ColorSwatchOption> Options => ColorSwatchCatalog.Defaults;

    /// <summary>Starts from the color the monitor has. A picture keeps its place until a color is chosen.</summary>
    internal void Load() => Show(ViewModel?.ColorHexValue ?? ColorHex.Black);

    private void Show(string hex)
    {
        isLoading = true;
        try
        {
            ColorHex.TryToColor(hex, out var color);
            Picker.Color = color;
            HexBox.Text = hex;
        }
        finally
        {
            isLoading = false;
        }
    }

    private void OnSwatchClick(object sender, RoutedEventArgs args)
    {
        if ((sender as FrameworkElement)?.Tag is string hex)
        {
            Use(hex);
        }
    }

    private void OnPickerColorChanged(ColorPicker sender, ColorChangedEventArgs args)
    {
        if (!isLoading)
        {
            var hex = ColorHex.FromColor(args.NewColor);
            HexBox.Text = hex;
            ViewModel?.UseColor(hex);
        }
    }

    private void OnHexKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Enter)
        {
            args.Handled = true;
            UseHex(submitted: true);
        }
    }

    private void OnHexLostFocus(object sender, RoutedEventArgs args) => UseHex();

    private void UseHex(bool submitted = false)
    {
        var text = HexBox.Text.Trim();
        var hex = text.StartsWith('#') ? text : $"#{text}";
        if (ViewModel?.IsColor == true && string.Equals(hex, ViewModel.ColorHexValue, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (ColorHex.TryToColor(hex, out var color))
        {
            // Only a value that was typed counts; leaving the untouched field changes nothing.
            if (submitted || color != Picker.Color)
            {
                Use(ColorHex.FromColor(color));
            }
        }
        else
        {
            ViewModel?.ReportInvalidColor();
        }
    }

    private void Use(string hex)
    {
        Show(hex);
        ViewModel?.UseColor(hex);
    }
}
