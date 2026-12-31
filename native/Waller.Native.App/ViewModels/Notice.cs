namespace Waller.Native.App.ViewModels;

public enum NoticeTone
{
    /// <summary>Announced to screen readers only: the screen already shows it.</summary>
    Quiet,

    /// <summary>Shown for a moment.</summary>
    Info,

    /// <summary>Shown until it is closed or the next thing happens.</summary>
    Error,
}

public sealed record Notice(string Text, NoticeTone Tone);
