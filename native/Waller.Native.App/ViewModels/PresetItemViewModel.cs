using CommunityToolkit.Mvvm.ComponentModel;
using Waller.Native.Core.Models;

namespace Waller.Native.App.ViewModels;

/// <summary>One row of the presets list. The first row, without an id, is the desktop as it is now.</summary>
public sealed partial class PresetItemViewModel : ObservableObject
{
    internal PresetItemViewModel(Guid? id, string name, IReadOnlyList<PresetAssignment> assignments, bool isCurrent, LocalizedText text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(text);
        Id = id is { } presetId ? PresetIds.RequireValid(presetId, nameof(id)) : null;
        Name = name;
        Assignments = assignments;
        IsCurrent = isCurrent;
        Text = text;
    }

    public Guid? Id { get; }

    public string Name { get; }

    public IReadOnlyList<PresetAssignment> Assignments { get; }

    public bool IsCurrent { get; }

    public LocalizedText Text { get; }

    public bool IsPreset => Id is not null;

    public string OptionsLabel => Text.Format(Text.PresetOptionsFormat, Name);

    public string DeleteQuestion => Text.Format(Text.DeletePresetFormat, Name);

    [ObservableProperty]
    public partial bool IsRenaming { get; internal set; }

    /// <summary>Deleting asks first, in the row itself.</summary>
    [ObservableProperty]
    public partial bool IsConfirmingDelete { get; internal set; }

    [ObservableProperty]
    public partial string NameDraft { get; set; } = string.Empty;
}
