using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Waller.Native.App.ViewModels;

namespace Waller.Native.App.Controls;

/// <summary>What the selected monitor shows and how. It sits under that monitor and travels with the selection.</summary>
public sealed partial class MonitorDock : UserControl
{
    public MonitorDock()
    {
        InitializeComponent();
        Surface.Shadow = new ThemeShadow();
        Surface.Translation = new System.Numerics.Vector3(0, 0, 32);
        FlyoutMotion.Attach(ColorFlyout);
        ApplyShortcut.Attach(Colors, () => Apply);
        ColorFlyout.Opening += (_, _) => Colors.Load();
        ActualThemeChanged += (_, _) => Bindings.Update();
    }

    public MonitorEditorViewModel? ViewModel
    {
        get;
        set
        {
            field = value;
            Colors.ViewModel = value;
            Bindings.Update();
        }
    }

    internal ApplyViewModel? Apply { get; set; }

    /// <summary>Buttons show their names when there is room; the icons and tooltips always stay.</summary>
    public bool ShowsLabels
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Bindings.Update();
            }
        }
    } = true;

    internal void FocusFirst() => (ViewModel switch
    {
        { IsFolder: true } => FolderButton,
        { IsColor: true } => ColorButton,
        _ => ImageButton,
    }).Focus(FocusState.Keyboard);

    private Brush SelectedBackground(bool isSelected, ElementTheme theme) =>
        isSelected ? ThemeBrushes.Get("WallerHoverBrush", theme) : ThemeBrushes.Transparent;

    private void OnFitMenuOpening(object? sender, object args)
    {
        if (ViewModel is { } editor)
        {
            Fill(FitMenu, editor.FitOptions, editor.Fit, editor.UseFit);
        }
    }

    private void OnIntervalMenuOpening(object? sender, object args)
    {
        if (ViewModel is { } editor)
        {
            Fill(IntervalMenu, editor.IntervalOptions, editor.Interval, editor.UseInterval);
        }
    }

    private static void Fill<T>(MenuFlyout menu, IReadOnlyList<OptionItem<T>> options, T current, Action<T> choose)
    {
        menu.Items.Clear();
        foreach (var option in options)
        {
            var item = new RadioMenuFlyoutItem
            {
                Text = option.DisplayName,
                IsChecked = EqualityComparer<T>.Default.Equals(option.Value, current),
            };
            item.Click += (_, _) => choose(option.Value);
            menu.Items.Add(item);
        }
    }

    // Both buttons disappear once used, so the focus moves on first.
    private void OnRecenterClick(object sender, RoutedEventArgs args)
    {
        FitButton.Focus(FocusState.Programmatic);
        ViewModel?.RecenterCommand.Execute(null);
    }

    private void OnApplyMonitorClick(object sender, RoutedEventArgs args)
    {
        FocusFirst();
        Apply?.ApplyMonitorCommand.Execute(ViewModel?.SelectedMonitor);
    }
}
