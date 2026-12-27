using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Waller.Native.App.ViewModels;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace Waller.Native.App.Controls;

/// <summary>Lets an image file or folder dropped on a monitor tile become that monitor's source.</summary>
internal static class MonitorDropTarget
{
    public static void DragOver(DragEventArgs args, MainPageViewModel? viewModel)
    {
        if (viewModel is null || !args.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }

        args.AcceptedOperation = DataPackageOperation.Copy;
        args.DragUIOverride.Caption = viewModel.Text.UseAsWallpaper;
    }

    public static async Task DropAsync(object sender, DragEventArgs args, MainPageViewModel? viewModel)
    {
        if (viewModel is null
            || (sender as FrameworkElement)?.DataContext is not MonitorRowViewModel monitor
            || !args.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return;
        }

        var deferral = args.GetDeferral();
        try
        {
            var items = await args.DataView.GetStorageItemsAsync();
            viewModel.Editor.DropPath(monitor, items.FirstOrDefault()?.Path);
        }
        catch (Exception)
        {
            // Drag sources can withdraw or deny the item (COMException, access denied).
            viewModel.ReportUnexpectedError();
        }
        finally
        {
            deferral.Complete();
        }
    }
}
