using System.Globalization;
using Windows.System.UserProfile;

namespace Waller.Native.App.Platform;

/// <summary>The language the person set first in Windows.</summary>
internal static class SystemLanguage
{
    public static CultureInfo Current { get; } = Read();

    private static CultureInfo Read()
    {
        try
        {
            return CultureInfo.GetCultureInfo(GlobalizationPreferences.Languages[0]);
        }
        catch (Exception error) when (error is CultureNotFoundException or ArgumentException or System.Runtime.InteropServices.COMException)
        {
            return CultureInfo.CurrentUICulture;
        }
    }
}
