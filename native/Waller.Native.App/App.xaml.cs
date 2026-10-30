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
}
