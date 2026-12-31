using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Waller.Native.App.ViewModels;
using Windows.System;
using Windows.UI.Core;

namespace Waller.Native.App.Controls;

/// <summary>Ctrl+Enter applies even while a button has the focus; the button would take the Enter otherwise.</summary>
internal static class ApplyShortcut
{
    public static void Attach(UIElement area, Func<ApplyViewModel?> apply)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(apply);
        area.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == VirtualKey.Enter
                && InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down))
            {
                args.Handled = true;
                apply()?.ApplyPendingCommand.Execute(null);
            }
        };
    }
}
