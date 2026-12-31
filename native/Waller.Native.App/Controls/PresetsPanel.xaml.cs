using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Waller.Native.App.ViewModels;
using Windows.System;

namespace Waller.Native.App.Controls;

/// <summary>Every preset drawn as the desktop it gives, and the way to save a new one.</summary>
public sealed partial class PresetsPanel : UserControl
{
    private int focusedRow;

    public PresetsPanel()
    {
        InitializeComponent();
    }

    /// <summary>The list can close: something was opened or saved.</summary>
    internal event Action? Done;

    public PresetsViewModel? ViewModel
    {
        get;
        set
        {
            if (field is not null)
            {
                field.Items.CollectionChanged -= OnItemsChanged;
            }

            field = value;
            Bindings.Update();
            if (value is not null)
            {
                value.Items.CollectionChanged += OnItemsChanged;
            }
        }
    }

    /// <summary>Starts on the open preset, or on the name field while saving a new one.</summary>
    internal void FocusStart()
    {
        if (ViewModel is not { } presets)
        {
            return;
        }

        if (presets.IsNamingNew)
        {
            NewNameBox.Focus(FocusState.Keyboard);
            NewNameBox.SelectAll();
        }
        else
        {
            FocusRow(presets.Items.FirstOrDefault(item => item.IsCurrent)?.Id);
        }
    }

    internal void Close()
    {
        if (ViewModel is { } presets)
        {
            presets.IsNamingNew = false;
            foreach (var item in presets.Items)
            {
                item.IsConfirmingDelete = false;
            }
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Reset)
        {
            Rows.Children.Clear();
        }
        else if (args.Action == NotifyCollectionChangedAction.Add)
        {
            foreach (var item in args.NewItems!.Cast<PresetItemViewModel>())
            {
                var row = new PresetRow(item, ViewModel!);
                row.Opened += () => Done?.Invoke();
                row.FocusMoved += FocusRow;
                row.GotFocus += (_, _) => focusedRow = Rows.Children.IndexOf(row);
                Rows.Children.Add(row);
            }
        }
    }

    private void FocusRow(Guid? presetId)
    {
        var rows = Rows.Children.OfType<PresetRow>().ToList();
        var row = rows.FirstOrDefault(row => presetId is not null && row.Item.Id == presetId)
            ?? rows.ElementAtOrDefault(Math.Clamp(focusedRow, 0, Math.Max(0, rows.Count - 1)));
        if (row is not null)
        {
            row.UpdateLayout();
            row.FocusRow();
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs args)
    {
        Done?.Invoke();
        if (ViewModel is { } presets)
        {
            await presets.SaveCommand.ExecuteAsync(null);
        }
    }

    private async void OnConfirmSaveAsClick(object sender, RoutedEventArgs args) => await SaveNewAsync();

    private async void OnNewNameKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Enter)
        {
            args.Handled = true;
            await SaveNewAsync();
        }
        else if (args.Key == VirtualKey.Escape && ViewModel is { } presets)
        {
            args.Handled = true;
            presets.IsNamingNew = false;
            SaveAsButton.Focus(FocusState.Keyboard);
        }
    }

    private async Task SaveNewAsync()
    {
        if (ViewModel is { } presets && await presets.SaveNewAsync())
        {
            Done?.Invoke();
        }
    }
}
