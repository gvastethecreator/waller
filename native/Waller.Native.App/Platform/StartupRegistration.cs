using Microsoft.Win32;
using Microsoft.Windows.AppLifecycle;

namespace Waller.Native.App.Platform;

/// <summary>
/// Start with Windows. The MSIX (Store) build owns a manifest StartupTask; the
/// per-user installer build has no package identity and uses the HKCU Run key.
/// Either way Waller starts in the tray.
/// </summary>
internal static class StartupRegistration
{
    public const string BackgroundArgument = "--background";
    private const string TaskId = "WallerStartup";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "Waller";

    public static bool IsPackaged { get; } = HasPackageIdentity();

    public static bool LaunchedAtStartup => IsPackaged
        ? AppInstance.GetCurrent().GetActivatedEventArgs().Kind == ExtendedActivationKind.StartupTask
        : Environment.GetCommandLineArgs().Contains(BackgroundArgument, StringComparer.OrdinalIgnoreCase);

    public static async Task<bool> IsEnabledAsync()
    {
        if (IsPackaged)
        {
            var task = await Windows.ApplicationModel.StartupTask.GetAsync(TaskId);
            return task.State is Windows.ApplicationModel.StartupTaskState.Enabled or Windows.ApplicationModel.StartupTaskState.EnabledByPolicy;
        }

        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(RunValueName) is string;
    }

    /// <summary>Returns the resulting state; Windows or the user may refuse to enable it.</summary>
    public static async Task<bool> SetEnabledAsync(bool enabled)
    {
        if (IsPackaged)
        {
            var task = await Windows.ApplicationModel.StartupTask.GetAsync(TaskId);
            if (!enabled)
            {
                task.Disable();
                return false;
            }

            var state = await task.RequestEnableAsync();
            return state is Windows.ApplicationModel.StartupTaskState.Enabled or Windows.ApplicationModel.StartupTaskState.EnabledByPolicy;
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (enabled)
        {
            key.SetValue(RunValueName, $"\"{Environment.ProcessPath}\" {BackgroundArgument}");
        }
        else
        {
            key.DeleteValue(RunValueName, throwOnMissingValue: false);
        }

        return enabled;
    }

    private static bool HasPackageIdentity()
    {
        try
        {
            return Windows.ApplicationModel.Package.Current is not null;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
