using CommunityToolkit.Mvvm.ComponentModel;
using Waller.Native.App.Platform;
using Waller.Native.Core.Models;

namespace Waller.Native.App.ViewModels;

/// <summary>One connected monitor on the stage: its wallpaper now and what is going on with it.</summary>
public sealed partial class MonitorTileViewModel : ObservableObject
{
    private LocalizedText text;
    private string? unreadableImage;

    internal MonitorTileViewModel(MonitorSession session, LocalizedText text)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(text);
        Session = session;
        this.text = text;
        ImagePath = CurrentImagePath(session);
    }

    public MonitorSession Session { get; private set; }

    /// <summary>The rectangle a Span picture covers, shared by every monitor that uses it.</summary>
    public MonitorBounds? SpanArea { get; private set; }

    /// <summary>The file on screen now; a folder changes it over time.</summary>
    public string? ImagePath { get; private set; }

    /// <summary>True while a drag moves the picture, so the view follows the pointer instead of easing.</summary>
    public bool FollowsPointer { get; private set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details), nameof(AccessibleName))]
    public partial bool IsPending { get; private set; }

    /// <summary>Where a running Apply is with this monitor; null when it is not taking part.</summary>
    [ObservableProperty]
    public partial MonitorApplyStatus? Progress { get; internal set; }

    public string MonitorKey => Session.Monitor.Identity.MonitorKey;

    public int Number => Session.Monitor.Identity.DisplayIndex;

    public string DisplayName => Session.Monitor.DisplayName;

    public MonitorBounds Bounds => Session.Monitor.Bounds;

    public PresetAssignment Assignment => Session.DesiredAssignment;

    public string? Problem
    {
        get
        {
            var source = Assignment.Source;
            if (WallpaperSourceFiles.IsMissingImageFile(source))
            {
                return source.Kind == WallpaperSourceKind.Folder ? text.EmptyFolder : text.MissingImage;
            }

            if (ImagePath is not null && ImagePath == unreadableImage)
            {
                return text.UnreadableImage;
            }

            return Session.ApplyStatus == MonitorApplyStatus.Error ? text.ApplyError(Session.ApplyError) : null;
        }
    }

    public bool HasProblem => Problem is not null;

    /// <summary>Everything about the monitor, one fact per line, for the tooltip.</summary>
    public string Details => string.Join(Environment.NewLine, Facts());

    public string AccessibleName => string.Join(", ", Facts());

    internal void Update(
        MonitorSession session,
        MonitorBounds? spanArea,
        bool isPending,
        LocalizedText text,
        bool followsPointer = false)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(text);
        Session = session;
        SpanArea = spanArea;
        ImagePath = CurrentImagePath(session);
        FollowsPointer = followsPointer;
        this.text = text;
        IsPending = isPending;
        OnPropertyChanged(nameof(Assignment));
        NotifyFactsChanged();
        FollowsPointer = false;
    }

    /// <summary>The view could not open the picture, so Apply will not be able to either.</summary>
    internal void ReportUnreadableImage(string imagePath)
    {
        unreadableImage = imagePath;
        NotifyFactsChanged();
    }

    private static string? CurrentImagePath(MonitorSession session) => WallpaperSourceFiles.CurrentImagePath(
        session.DesiredAssignment,
        session.Monitor.Identity,
        DateTimeOffset.UtcNow);

    private void NotifyFactsChanged()
    {
        OnPropertyChanged(nameof(Problem));
        OnPropertyChanged(nameof(HasProblem));
        OnPropertyChanged(nameof(Details));
        OnPropertyChanged(nameof(AccessibleName));
    }

    private IEnumerable<string> Facts()
    {
        var scale = MonitorScale.Percent(Bounds);
        yield return $"{DisplayName} · {Bounds.Width} × {Bounds.Height}" + (scale is 0 or 100 ? string.Empty : $" · {scale}%");
        yield return text.Source(Assignment.Source);
        if (Assignment.Source.Kind is WallpaperSourceKind.Image or WallpaperSourceKind.Folder)
        {
            yield return text.FitMode(Assignment.Placement.FitMode);
        }

        if (Problem is { } problem)
        {
            yield return problem;
        }
        else if (IsPending)
        {
            yield return text.NotApplied;
        }
    }
}
