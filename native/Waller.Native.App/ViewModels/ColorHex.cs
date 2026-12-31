using Microsoft.UI.Xaml.Media;
using Waller.Native.Core.Models;
using Windows.UI;

namespace Waller.Native.App.ViewModels;

public static class ColorHex
{
    /// <summary>What Waller paints when a monitor has no source.</summary>
    public const string Black = "#000000";

    public static string FromColor(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    public static bool TryToColor(string? colorHex, out Color color)
    {
        var parsed = ColorHexValue.TryParse(colorHex, out var value);
        color = parsed
            ? Color.FromArgb(255, value.Red, value.Green, value.Blue)
            : Color.FromArgb(255, 0, 0, 0);
        return parsed;
    }

    public static SolidColorBrush BrushFromHex(string? colorHex)
    {
        TryToColor(colorHex, out var color);
        return new SolidColorBrush(color);
    }
}
