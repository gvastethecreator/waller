using System.Globalization;

namespace Waller.Native.Core.Settings;

public static class AppLanguages
{
    /// <summary>Follow the Windows display language.</summary>
    public const string Automatic = "auto";
    public const string English = "en";
    public const string Spanish = "es";

    /// <summary>Values the language setting accepts.</summary>
    public static IReadOnlyList<string> Preferences { get; } = [Automatic, English, Spanish];

    public static string NormalizeOrDefault(string? language) => Normalize(language) ?? Automatic;

    public static string? Normalize(string? language)
    {
        return Preferences.FirstOrDefault(preference =>
            string.Equals(language, preference, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The language to show: the chosen one, or the closest to the system language.</summary>
    public static string Resolve(string? preference, CultureInfo systemCulture)
    {
        ArgumentNullException.ThrowIfNull(systemCulture);

        return NormalizeOrDefault(preference) switch
        {
            Automatic => systemCulture.TwoLetterISOLanguageName == Spanish ? Spanish : English,
            var chosen => chosen,
        };
    }
}
