namespace Waller.Native.App.ViewModels;

internal static class ColorSwatchCatalog
{
    public static IReadOnlyList<ColorSwatchOption> Defaults { get; } =
        new[] { "#1D1D1F", "#5B5A57", "#A8A29A", "#EFE8DC", "#C07F48", "#8F3F2E", "#85648E", "#4D3B52" }
            .Select(ColorSwatchOption.FromHex)
            .ToArray();
}
