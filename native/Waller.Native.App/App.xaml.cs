using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Waller.Native.App.Platform;

namespace Waller.Native.App;

public partial class App : Application
{
    private Task<WallerAppComposition>? compositionTask;

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        // One Waller per user: a second launch (Start menu while it sits in the tray) opens the first one.
        var mainInstance = AppInstance.FindOrRegisterForKey("Waller");
        if (!mainInstance.IsCurrent)
        {
            await mainInstance.RedirectActivationToAsync(AppInstance.GetCurrent().GetActivatedEventArgs());
            Exit();
            return;
        }

        compositionTask ??= WallerAppComposition.CreateAsync();
        var composition = await compositionTask;
        mainInstance.Activated += (_, _) => composition.Window.DispatcherQueue.TryEnqueue(composition.Window.ShowFromTray);
        if (!composition.StartsInTray)
        {
            composition.Window.Activate();
        }
    }

    // Async commands rethrow on the UI thread. Once the window exists, report and keep running
    // (the tray rotation must not die with one failed action). Startup failures still crash.
    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs args)
    {
        if (compositionTask is not { IsCompletedSuccessfully: true } started
            || args.Exception is OutOfMemoryException)
        {
            return;
        }

        args.Handled = true;
        started.Result.Window.ReportUnexpectedError();
    }
}
