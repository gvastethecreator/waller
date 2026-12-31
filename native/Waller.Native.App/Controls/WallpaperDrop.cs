using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;

namespace Waller.Native.App.Controls;

/// <summary>Files and folders dragged from Explorer.</summary>
internal static class WallpaperDrop
{
    public static bool Accept(DragEventArgs args, string caption)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (!args.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return false;
        }

        args.AcceptedOperation = DataPackageOperation.Copy;
        args.DragUIOverride.Caption = caption;
        return true;
    }

    public static async Task<string?> PathAsync(DragEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (!args.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return null;
        }

        var deferral = args.GetDeferral();
        try
        {
            var items = await args.DataView.GetStorageItemsAsync();
            return items.FirstOrDefault()?.Path;
        }
        finally
        {
            deferral.Complete();
        }
    }
}
