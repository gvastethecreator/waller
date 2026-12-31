using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace Waller.Native.App.Controls;

/// <summary>Theme brushes for values that code decides.</summary>
internal static class ThemeBrushes
{
    private static readonly AccessibilitySettings Accessibility = new();

    public static SolidColorBrush Transparent { get; } = new(Colors.Transparent);

    public static Brush Get(string key, ElementTheme theme)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var name = Accessibility.HighContrast ? "HighContrast" : theme == ElementTheme.Light ? "Light" : "Dark";
        foreach (var dictionary in Application.Current.Resources.MergedDictionaries)
        {
            if (dictionary.ThemeDictionaries.TryGetValue(name, out var themed)
                && ((ResourceDictionary)themed).TryGetValue(key, out var brush))
            {
                return (Brush)brush;
            }
        }

        throw new ArgumentException($"Unknown theme brush: {key}", nameof(key));
    }
}
