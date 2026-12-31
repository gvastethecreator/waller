using Waller.Native.Core.Models;

namespace Waller.Native.Core.Settings;

public static class UserSettingsPolicy
{
    public const int DefaultWindowWidth = 1536;
    public const int DefaultWindowHeight = 1024;
    public const int MinWindowWidth = 640;
    public const int MinWindowHeight = 480;

    public static UserSettings Normalize(UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var theme = settings.ThemePreferenceWasSet && DefinedEnumValue.IsDefined(settings.Theme)
            ? settings.Theme
            : UserSettings.Default.Theme;
        var windowX = settings.WindowX is null || settings.WindowY is null
            ? null
            : settings.WindowX;
        var windowY = settings.WindowX is null || settings.WindowY is null
            ? null
            : settings.WindowY;

        return settings with
        {
            Theme = theme,
            Language = settings.LanguagePreferenceWasSet
                ? AppLanguages.NormalizeOrDefault(settings.Language)
                : AppLanguages.Automatic,
            WindowWidth = Math.Max(MinWindowWidth, settings.WindowWidth),
            WindowHeight = Math.Max(MinWindowHeight, settings.WindowHeight),
            WindowX = windowX,
            WindowY = windowY,
        };
    }
}
