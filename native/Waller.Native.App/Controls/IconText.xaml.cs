using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Waller.Native.App.Controls;

/// <summary>The content of a button with an icon and its name.</summary>
public sealed partial class IconText : UserControl
{
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph),
        typeof(string),
        typeof(IconText),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(IconText),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ShowsTextProperty = DependencyProperty.Register(
        nameof(ShowsText),
        typeof(bool),
        typeof(IconText),
        new PropertyMetadata(true));

    public IconText()
    {
        InitializeComponent();
    }

    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>False where only the icon fits.</summary>
    public bool ShowsText
    {
        get => (bool)GetValue(ShowsTextProperty);
        set => SetValue(ShowsTextProperty, value);
    }
}
