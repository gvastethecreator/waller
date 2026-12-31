using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Waller.Native.App.Platform;
using Waller.Native.App.ViewModels;
using Waller.Native.Core.Settings;
using Waller.Native.Workflows.Settings;
using Waller.Native.Workflows.Windowing;
using Windows.Graphics;
using Windows.UI;

namespace Waller.Native.App;

/// <summary>The application window: title bar, placement, tray and the main page.</summary>
public sealed partial class MainWindow : Window
{
    private const int MinimumWidth = 640;
    private const int MinimumHeight = 480;

    private static readonly string IconPath = Path.Combine(AppContext.BaseDirectory, @"Assets\AppIcon.ico");

    private readonly WindowPlacementWorkflow windowPlacement;
    private Task? closeTask;
    private bool destroyRequested;
    private bool quitRequested;
    private MainPage? page;
    private TrayIcon? trayIcon;

    internal MainWindow(WindowPlacementWorkflow windowPlacement)
    {
        ArgumentNullException.ThrowIfNull(windowPlacement);
        this.windowPlacement = windowPlacement;
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.SetIcon(IconPath);

        AppWindow.Closing += OnAppWindowClosing;
        RootLayout.ActualThemeChanged += (_, _) => ColorCaptionButtons();
        RootLayout.Loaded += (_, _) =>
        {
            LimitSize();
            RootLayout.XamlRoot.Changed += (_, _) => LimitSize();
        };
    }

    internal void Attach(MainPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (PageHost.Content is not null)
        {
            throw new InvalidOperationException("MainWindow content is already attached.");
        }

        PageHost.Content = page;
        this.page = page;
        page.RequestedThemeChanged += OnRequestedThemeChanged;
        ApplyWindowTheme(page.ViewModel.RequestedTheme);
        trayIcon = new TrayIcon(
            WinRT.Interop.WindowNative.GetWindowHandle(this),
            IconPath,
            "Waller",
            ShowFromTray,
            Quit,
            () => (page.ViewModel.Text.OpenWaller, page.ViewModel.Text.Quit));
    }

    internal void ShowFromTray()
    {
        AppWindow.Show();
        Activate();
    }

    private void Quit()
    {
        quitRequested = true;
        Close();
    }

    private void OnRequestedThemeChanged(ElementTheme theme) =>
        ApplyWindowTheme(theme);

    private void ApplyWindowTheme(ElementTheme theme)
    {
        RootLayout.RequestedTheme = theme;
        ColorCaptionButtons();
    }

    /// <summary>The caption buttons are drawn by Windows, so they need the colors of the theme in use.</summary>
    private void ColorCaptionButtons()
    {
        var isDark = RootLayout.ActualTheme == ElementTheme.Dark;
        var foreground = isDark ? Color.FromArgb(255, 240, 240, 240) : Color.FromArgb(255, 26, 26, 26);
        var inactive = isDark ? Color.FromArgb(255, 163, 163, 163) : Color.FromArgb(255, 95, 95, 95);
        var hover = isDark ? Color.FromArgb(255, 38, 38, 38) : Color.FromArgb(255, 230, 230, 230);
        var pressed = isDark ? Color.FromArgb(255, 49, 49, 49) : Color.FromArgb(255, 217, 217, 217);

        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonBackgroundColor = titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonForegroundColor = titleBar.ButtonHoverForegroundColor = titleBar.ButtonPressedForegroundColor = foreground;
        titleBar.ButtonInactiveForegroundColor = inactive;
        titleBar.ButtonHoverBackgroundColor = hover;
        titleBar.ButtonPressedBackgroundColor = pressed;
    }

    /// <summary>Below this size the options of a monitor would not fit.</summary>
    private void LimitSize()
    {
        if (AppWindow.Presenter is OverlappedPresenter presenter && RootLayout.XamlRoot is { } root)
        {
            presenter.PreferredMinimumWidth = (int)(MinimumWidth * root.RasterizationScale);
            presenter.PreferredMinimumHeight = (int)(MinimumHeight * root.RasterizationScale);
        }
    }

    internal async Task RestorePlacementAsync(CancellationToken cancellationToken = default)
    {
        var workArea = DisplayArea
            .GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary)
            .WorkArea;
        var placement = await windowPlacement.RestoreAsync(
            new WindowWorkArea(workArea.X, workArea.Y, workArea.Width, workArea.Height),
            cancellationToken);

        // The saved position may sit on another monitor; size the window for that monitor's work area.
        var savedArea = DisplayArea
            .GetFromPoint(new PointInt32(placement.X, placement.Y), DisplayAreaFallback.Nearest)
            .WorkArea;
        if (savedArea != workArea)
        {
            placement = await windowPlacement.RestoreAsync(
                new WindowWorkArea(savedArea.X, savedArea.Y, savedArea.Width, savedArea.Height),
                cancellationToken);
        }

        AppWindow.Resize(new SizeInt32(placement.Width, placement.Height));
        AppWindow.Move(new PointInt32(placement.X, placement.Y));
    }

    private async void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (destroyRequested)
        {
            return;
        }

        if (!quitRequested && page?.ViewModel.Apply.IsSlideshowRunning == true)
        {
            // Rotation needs a running process: closing hides Waller to the tray instead.
            args.Cancel = true;
            page.ViewModel.Report(page.ViewModel.Text.SlideshowRunningInTray, NoticeTone.Info);
            sender.Hide();
            return;
        }

        args.Cancel = true;
        if (closeTask is not null || page?.ViewModel.Apply.IsApplying == true)
        {
            quitRequested = false;
            return;
        }

        closeTask ??= SavePlacementAndDestroyAsync();
        await closeTask;
        closeTask = null;
        quitRequested = false;
    }

    private async Task SavePlacementAndDestroyAsync()
    {
        if (page?.ViewModel.HasUnprotectedChanges == true)
        {
            if (!AppWindow.IsVisible)
            {
                ShowFromTray();
            }

            if (!await page.ViewModel.MayDiscardChangesAsync())
            {
                return;
            }
        }

        var position = AppWindow.Position;
        var size = AppWindow.Size;
        var result = await windowPlacement.SaveAsync(
            new WindowPlacement(size.Width, size.Height, position.X, position.Y));

        if (result.Succeeded || result.Error == UserSettingsUpdateError.LocalStorageUnavailable)
        {
            trayIcon?.Dispose();
            destroyRequested = true;
            AppWindow.Destroy();
            Application.Current.Exit();
        }
    }
}
