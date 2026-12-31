using System.Globalization;
using Waller.Native.Core.Settings;

namespace Waller.Native.App.ViewModels;

/// <summary>Every word the app shows, in one language.</summary>
public sealed partial record LocalizedText(
    string CultureName,
    string CurrentSetup,
    string Presets,
    string Save,
    string SaveChanges,
    string SaveAsPreset,
    string PresetName,
    string PresetOptionsFormat,
    string CopyNameFormat,
    string Rename,
    string Duplicate,
    string Delete,
    string DeleteKey,
    string DeletePresetFormat,
    string Cancel,
    string Close,
    string More,
    string UnsavedPresetFormat,
    string RestorePrevious,
    string NothingToRestore,
    string AlreadyRestored,
    string Settings,
    string Apply,
    string ApplyOne,
    string ApplyManyFormat,
    string NoChanges,
    string ApplyOnlyThis,
    string Monitors,
    string Image,
    string Folder,
    string Color,
    string ChooseImage,
    string ChooseFolder,
    string ChooseColor,
    string HexColor,
    string ChangeEvery,
    string Fit,
    string Recenter,
    string FitCover,
    string FitContain,
    string FitStretch,
    string FitCenter,
    string FitTile,
    string FitSpan,
    string IntervalMinutesFormat,
    string IntervalHoursFormat,
    string IntervalDaysFormat,
    string FolderSummaryFormat,
    string UseAsWallpaper,
    string PanHint,
    string OptionsHint,
    string NotApplied,
    string MissingImage,
    string EmptyFolder,
    string UnreadableImage,
    string WallpaperApplyFailed,
    string ApplyFailed,
    string ApplyingFormat,
    string AppliedFormat,
    string MonitorProblemFormat,
    string ApplyCancelled,
    string ApplyUnexpectedFailure,
    string UnsupportedImage,
    string InvalidColor,
    string CheckValue,
    string UseOnMonitorFormat,
    string Forget,
    string MissingMonitorFormat,
    string NoMonitorsDetected,
    string DetectMonitors,
    string MonitorsDetectedOne,
    string MonitorsDetectedFormat,
    string Theme,
    string ThemeSystem,
    string ThemeLight,
    string ThemeDark,
    string Language,
    string LanguageAutomatic,
    string StartWithWindows,
    string StartWithWindowsFailed,
    string ClearCache,
    string CacheClearedFormat,
    string CachePartiallyClearedFormat,
    string LocalDataWriteFailed,
    string PresetNotFound,
    string PresetLoadFailed,
    string SavedPresetFormat,
    string DeletedPresetFormat,
    string LoadedPresetFormat,
    string StartupFailed,
    string SlideshowRunningInTray,
    string OpenWaller,
    string Quit,
    string DiscardChangesTitle,
    string DiscardChangesMessage,
    string Discard)
{
    /// <summary>The text for a language preference; automatic follows Windows.</summary>
    public static LocalizedText For(string languagePreference, CultureInfo systemCulture) =>
        AppLanguages.Resolve(languagePreference, systemCulture) == AppLanguages.Spanish
            ? Spanish
            : English;

    public CultureInfo Culture => CultureInfo.GetCultureInfo(CultureName);

    public string Format(string format, params object[] args)
    {
        ArgumentNullException.ThrowIfNull(format);
        ArgumentNullException.ThrowIfNull(args);

        return string.Format(Culture, format, args);
    }
}
