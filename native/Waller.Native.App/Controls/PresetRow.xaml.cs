using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Waller.Native.App.ViewModels;
using Windows.System;

namespace Waller.Native.App.Controls;

/// <summary>
/// A preset in the list. Renaming and the question before deleting happen in the row itself,
/// and that question always starts on Cancel.
/// </summary>
public sealed partial class PresetRow : UserControl
{
    private readonly PresetsViewModel presets;
    private readonly MotionValue question;

    internal PresetRow(PresetItemViewModel item, PresetsViewModel presets)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(presets);
        Item = item;
        this.presets = presets;
        InitializeComponent();
        question = new MotionValue(0, ShowQuestion, seconds: 0.2, precision: 0.005) { Settled = HideQuestionWhenGone };
        Desktop.Show(item.Assignments);
        item.PropertyChanged += OnItemPropertyChanged;
        ActualThemeChanged += (_, _) => Bindings.Update();
    }

    /// <summary>The preset was opened, so the list has done its work.</summary>
    internal event Action? Opened;

    /// <summary>The rows were rebuilt; focus goes to this preset, or to the nearest row when it is gone.</summary>
    internal event Action<Guid?>? FocusMoved;

    public PresetItemViewModel Item { get; }

    internal void FocusRow() => LoadButton.Focus(FocusState.Keyboard);

    private Brush CurrentBackground(bool isCurrent, ElementTheme theme) =>
        isCurrent ? ThemeBrushes.Get("WallerHoverBrush", theme) : ThemeBrushes.Transparent;

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(PresetItemViewModel.IsRenaming):
                NameText.Opacity = Item.IsRenaming ? 0 : 1;
                OptionsButton.Visibility = Item.IsRenaming ? Visibility.Collapsed : Visibility.Visible;
                if (Item.IsRenaming)
                {
                    FocusName();
                }

                break;
            case nameof(PresetItemViewModel.IsConfirmingDelete):
                Preset.IsHitTestVisible = LoadButton.IsTabStop = OptionsButton.IsTabStop = !Item.IsConfirmingDelete;
                if (Item.IsConfirmingDelete)
                {
                    Confirmation.Visibility = Visibility.Visible;
                    Confirmation.UpdateLayout();
                    CancelDeleteButton.Focus(FocusState.Keyboard);
                }

                question.To(Item.IsConfirmingDelete ? 1 : 0);
                break;
        }
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (Item.IsRenaming || !Item.IsPreset)
        {
            return;
        }

        switch (args.Key)
        {
            case VirtualKey.F2 when !Item.IsConfirmingDelete:
                PresetsViewModel.BeginRename(Item);
                break;
            case VirtualKey.Delete when !Item.IsConfirmingDelete:
                presets.RequestDelete(Item);
                break;
            case VirtualKey.Escape when Item.IsConfirmingDelete:
                CancelDelete();
                break;
            default:
                return;
        }

        args.Handled = true;
    }

    private void OnLoadClick(object sender, RoutedEventArgs args)
    {
        Opened?.Invoke();
        presets.LoadCommand.Execute(Item);
    }

    private void OnRenameClick(object sender, RoutedEventArgs args) => PresetsViewModel.BeginRename(Item);

    private async void OnDuplicateClick(object sender, RoutedEventArgs args) =>
        FocusMoved?.Invoke(await presets.DuplicateAsync(Item));

    private void OnDeleteClick(object sender, RoutedEventArgs args) => presets.RequestDelete(Item);

    private void OnCancelDeleteClick(object sender, RoutedEventArgs args) => CancelDelete();

    private async void OnConfirmDeleteClick(object sender, RoutedEventArgs args)
    {
        await presets.DeleteAsync(Item);
        FocusMoved?.Invoke(null);
    }

    private async void OnNameKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Enter)
        {
            args.Handled = true;
            await RenameAsync();
        }
        else if (args.Key == VirtualKey.Escape)
        {
            args.Handled = true;
            Item.IsRenaming = false;
            FocusRow();
        }
    }

    private async void OnNameLostFocus(object sender, RoutedEventArgs args)
    {
        if (Item.IsRenaming)
        {
            await RenameAsync();
        }
    }

    private async Task RenameAsync()
    {
        Item.IsRenaming = false;
        if (string.IsNullOrWhiteSpace(Item.NameDraft) || Item.NameDraft.Trim() == Item.Name)
        {
            FocusRow();
            return;
        }

        FocusMoved?.Invoke(await presets.RenameAsync(Item));
    }

    private void CancelDelete()
    {
        Item.IsConfirmingDelete = false;
        FocusRow();
    }

    // The menu that asked for this is still closing and would take the focus back.
    private void FocusName() => DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
    {
        NameBox.Focus(FocusState.Keyboard);
        NameBox.SelectAll();
    });

    private void ShowQuestion(double value)
    {
        Confirmation.Opacity = Math.Clamp(value, 0, 1);
        Preset.Opacity = 1 - Confirmation.Opacity;
    }

    private void HideQuestionWhenGone()
    {
        if (question.Target == 0)
        {
            Confirmation.Visibility = Visibility.Collapsed;
        }
    }
}
