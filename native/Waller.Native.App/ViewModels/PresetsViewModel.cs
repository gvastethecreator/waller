using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Waller.Native.Core.Models;
using Waller.Native.Core.Presets;
using Waller.Native.Workflows.Presets;
using Waller.Native.Workflows.Settings;
using Waller.Native.Workflows.Shell;

namespace Waller.Native.App.ViewModels;

public sealed partial class PresetsViewModel : ObservableObject
{
    private readonly PresetWorkflow workflow;
    private readonly UserSettingsWorkflow userSettings;
    private readonly IShellWorkspace workspace;
    private readonly Func<LocalizedText> text;
    private readonly Action<string, NoticeTone> report;
    private readonly Action<bool> refreshSession;
    private readonly Func<Task<bool>> mayDiscardChanges;
    private Preset? openPreset;
    private int listVersion;

    internal PresetsViewModel(
        PresetWorkflow workflow,
        UserSettingsWorkflow userSettings,
        IShellWorkspace workspace,
        Func<LocalizedText> text,
        Action<string, NoticeTone> report,
        Action<bool> refreshSession,
        Func<Task<bool>> mayDiscardChanges)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(userSettings);
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(refreshSession);
        ArgumentNullException.ThrowIfNull(mayDiscardChanges);
        this.workflow = workflow;
        this.userSettings = userSettings;
        this.workspace = workspace;
        this.text = text;
        this.report = report;
        this.refreshSession = refreshSession;
        this.mayDiscardChanges = mayDiscardChanges;
    }

    /// <summary>The desktop as it is, then every saved preset.</summary>
    public ObservableCollection<PresetItemViewModel> Items { get; } = [];

    public LocalizedText Text => text();

    public string CurrentName => workspace.ActiveSession.BasedOnPreset?.Name ?? Text.CurrentSetup;

    public bool HasUnsavedChanges =>
        workspace.ActiveSession is { BasedOnPreset: not null, HasUnsavedPresetChanges: true };

    public string CurrentLabel => HasUnsavedChanges ? $"{CurrentName} •" : CurrentName;

    public string AccessibleName => HasUnsavedChanges ? Text.Format(Text.UnsavedPresetFormat, CurrentName) : CurrentName;

    public bool CanUsePresets => workspace.CanEditSession;

    public bool CanSave => CanUsePresets && workspace.ActiveSession.Monitors.Count > 0;

    /// <summary>The list ends with a name field while a new preset is being saved.</summary>
    [ObservableProperty]
    public partial bool IsNamingNew { get; set; }

    [ObservableProperty]
    public partial string NewName { get; set; } = string.Empty;

    /// <summary>Save has no preset to write to and needs a name.</summary>
    internal event Action? NameNeeded;

    internal Guid? LastSelectedPresetId { get; set; }

    /// <summary>Reads the saved presets again. A slower, older read never replaces a newer one.</summary>
    public async Task RefreshAsync()
    {
        var version = ++listVersion;
        var presets = await workflow.ListAsync();
        if (version != listVersion)
        {
            return;
        }

        var session = workspace.ActiveSession;
        Items.Clear();
        Items.Add(new PresetItemViewModel(
            id: null,
            Text.CurrentSetup,
            session.Monitors.Select(monitor => monitor.LastAppliedAssignment ?? monitor.DesiredAssignment).ToList(),
            session.BasedOnPreset is null,
            Text));
        foreach (var preset in presets)
        {
            Items.Add(new PresetItemViewModel(
                preset.Id,
                preset.Name,
                preset.Assignments,
                session.BasedOnPreset?.Id == preset.Id,
                Text));
        }
    }

    /// <summary>
    /// Opens the remembered preset at startup when it rotates a Folder, so its
    /// slideshow keeps running after sign-in. Other presets stay closed.
    /// </summary>
    internal async Task<bool> OpenRotatingPresetAsync()
    {
        if (LastSelectedPresetId is not { } presetId)
        {
            return false;
        }

        var result = await workflow.SelectAsync(workspace.ActiveSession, presetId);
        if (!result.TryGetValue(out var selection)
            || !selection.Session.Monitors.Any(monitor =>
                monitor.DesiredAssignment.Source.Kind == WallpaperSourceKind.Folder))
        {
            return false;
        }

        openPreset = selection.SelectedPreset;
        workspace.ReplaceActiveSession(selection.Session);
        refreshSession(false);
        return true;
    }

    [RelayCommand]
    private async Task Load(PresetItemViewModel? item)
    {
        if (item is null || !CanUsePresets || !await mayDiscardChanges())
        {
            return;
        }

        PresetOperationResult<PresetSelection> result;
        try
        {
            result = await workflow.SelectAsync(workspace.ActiveSession, item.Id);
        }
        catch (Exception)
        {
            report(Text.PresetLoadFailed, NoticeTone.Error);
            return;
        }

        if (!result.TryGetValue(out var selection))
        {
            await PresentFailureAsync(result.Status);
            return;
        }

        if (!CanUsePresets)
        {
            return;
        }

        openPreset = selection.SelectedPreset;
        workspace.ReplaceActiveSession(selection.Session);
        refreshSession(false);
        await RememberAsync(selection.SelectedPreset?.Id);
        report(
            selection.SelectedPreset is { } preset ? Text.Format(Text.LoadedPresetFormat, preset.Name) : Text.CurrentSetup,
            NoticeTone.Quiet);
    }

    /// <summary>Writes the open preset, or asks for a name when there is none.</summary>
    [RelayCommand]
    private async Task Save()
    {
        if (!CanSave)
        {
            return;
        }

        if (workspace.ActiveSession.BasedOnPreset is null || openPreset is null)
        {
            SaveAs();
            return;
        }

        await PresentSavedAsync(await workflow.SaveExistingAsync(workspace.ActiveSession, openPreset));
    }

    [RelayCommand]
    private void SaveAs()
    {
        if (CanSave)
        {
            NewName = PresetNames.DefaultName(DateTimeOffset.Now);
            IsNamingNew = true;
            NameNeeded?.Invoke();
        }
    }

    /// <summary>Saves the session as a new preset; false keeps the name field open.</summary>
    internal async Task<bool> SaveNewAsync()
    {
        if (!CanSave || string.IsNullOrWhiteSpace(NewName))
        {
            return false;
        }

        var saved = await PresentSavedAsync(await workflow.SaveAsAsync(workspace.ActiveSession, NewName));
        IsNamingNew = !saved;
        return saved;
    }

    internal static void BeginRename(PresetItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.NameDraft = item.Name;
        item.IsRenaming = item.IsPreset;
    }

    /// <summary>Renames and returns the id of the row to go back to, or null when it is gone.</summary>
    internal async Task<Guid?> RenameAsync(PresetItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Id is not { } id || !CanUsePresets || string.IsNullOrWhiteSpace(item.NameDraft))
        {
            return item.Id;
        }

        var result = await workflow.RenameAsync(id, item.NameDraft);
        if (!result.TryGetValue(out var renamed))
        {
            await PresentFailureAsync(result.Status);
            return result.Status == PresetOperationStatus.Missing ? null : id;
        }

        if (workspace.ActiveSession.BasedOnPreset?.Id == renamed.Id)
        {
            openPreset = renamed;
            workspace.ReplaceActiveSession(workspace.ActiveSession with { BasedOnPreset = renamed.Identity });
            Refresh();
        }

        await RefreshAsync();
        return id;
    }

    internal async Task<Guid?> DuplicateAsync(PresetItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Id is not { } id || !CanUsePresets)
        {
            return item.Id;
        }

        var result = await workflow.DuplicateAsync(id, Text.Format(Text.CopyNameFormat, item.Name));
        if (!result.TryGetValue(out var duplicate))
        {
            await PresentFailureAsync(result.Status);
            return id;
        }

        await RefreshAsync();
        return duplicate.Id;
    }

    /// <summary>Asks in the row; only <see cref="DeleteAsync"/> deletes.</summary>
    internal void RequestDelete(PresetItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        foreach (var other in Items)
        {
            other.IsConfirmingDelete = item.IsPreset && ReferenceEquals(other, item);
        }
    }

    internal async Task DeleteAsync(PresetItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item is not { IsConfirmingDelete: true, Id: { } id } || !CanUsePresets)
        {
            return;
        }

        var result = await workflow.DeleteAsync(workspace.ActiveSession, id);
        if (!result.TryGetValue(out var deletion))
        {
            item.IsConfirmingDelete = false;
            await PresentFailureAsync(result.Status);
            return;
        }

        if (deletion.DeletedActivePreset)
        {
            openPreset = null;
            workspace.ReplaceActiveSession(deletion.Session);
            refreshSession(false);
        }

        if (LastSelectedPresetId == id)
        {
            await RememberAsync(null);
        }

        await RefreshAsync();
        report(Text.Format(Text.DeletedPresetFormat, item.Name), NoticeTone.Quiet);
    }

    /// <summary>The session, the language or a running Apply changed.</summary>
    internal void Refresh() => OnPropertyChanged(string.Empty);

    internal void Forget() => openPreset = null;

    private async Task<bool> PresentSavedAsync(PresetOperationResult<Preset> result)
    {
        if (!result.TryGetValue(out var saved))
        {
            await PresentFailureAsync(result.Status);
            return false;
        }

        openPreset = saved;
        workspace.ReplaceActiveSession(workspace.ActiveSession.WithSavedPreset(saved.Identity));
        refreshSession(false);
        await RememberAsync(saved.Id);
        await RefreshAsync();
        report(Text.Format(Text.SavedPresetFormat, saved.Name), NoticeTone.Info);
        return true;
    }

    private async Task RememberAsync(Guid? presetId)
    {
        LastSelectedPresetId = presetId;
        var result = await userSettings.UpdateLastSelectedPresetAsync(presetId);
        if (!result.Succeeded)
        {
            report(Text.LocalDataWriteFailed, NoticeTone.Error);
        }
    }

    private async Task PresentFailureAsync(PresetOperationStatus status)
    {
        report(
            status == PresetOperationStatus.Missing ? Text.PresetNotFound : Text.LocalDataWriteFailed,
            NoticeTone.Error);
        await RefreshAsync();
    }
}
