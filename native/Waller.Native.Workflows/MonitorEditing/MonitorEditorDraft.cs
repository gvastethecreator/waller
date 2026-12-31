using Waller.Native.Core.Models;

namespace Waller.Native.Workflows.MonitorEditing;

public sealed record MonitorEditorDraft
{
    public MonitorEditorDraft(
        WallpaperSourceKind SourceKind,
        string? ImagePath,
        string? ColorHex,
        WallpaperFitMode FitMode,
        WallpaperAnchor Anchor,
        double OffsetXPercent = 0,
        double OffsetYPercent = 0,
        string? FolderPath = null,
        int IntervalMinutes = WallpaperFolderRotation.DefaultIntervalMinutes)
    {
        this.SourceKind = SourceKind;
        this.ImagePath = ImagePath ?? string.Empty;
        this.ColorHex = ColorHex ?? "#000000";
        this.FitMode = FitMode;
        this.Anchor = Anchor;
        this.OffsetXPercent = OffsetXPercent;
        this.OffsetYPercent = OffsetYPercent;
        this.FolderPath = FolderPath ?? string.Empty;
        this.IntervalMinutes = WallpaperFolderRotation.ClampInterval(IntervalMinutes);
    }

    public WallpaperSourceKind SourceKind { get; init; }

    public string ImagePath { get; init; }

    public string ColorHex { get; init; }

    public WallpaperFitMode FitMode { get; init; }

    public WallpaperAnchor Anchor { get; init; }

    public double OffsetXPercent { get; init; }

    public double OffsetYPercent { get; init; }

    public string FolderPath { get; init; }

    public int IntervalMinutes { get; init; }

    public static MonitorEditorDraft FromAssignment(PresetAssignment assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        return new MonitorEditorDraft(
            assignment.Source.Kind,
            assignment.Source.ImagePath,
            assignment.Source.ColorHex,
            assignment.Placement.FitMode,
            assignment.Placement.Anchor,
            assignment.Placement.OffsetXPercent,
            assignment.Placement.OffsetYPercent,
            assignment.Source.FolderPath,
            assignment.Source.IntervalMinutes);
    }
}
