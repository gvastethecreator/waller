namespace Waller.Native.Core.Presets;

public static class PresetNames
{
    public static string DefaultName(DateTimeOffset createdAt) =>
        $"Preset {createdAt:yyyy-MM-dd HH.mm}";

    public static string Validate(string name) => Validate(name, nameof(name));

    public static string Validate(string name, string parameterName)
    {
        if (name is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var trimmed = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new ArgumentException("Preset name is required.", parameterName);
        }

        return trimmed;
    }

    /// <summary>The name for a copy: the one asked for, or the source name marked as a copy.</summary>
    public static string DuplicateName(string sourceName, string? requestedName) =>
        string.IsNullOrWhiteSpace(requestedName)
            ? $"{Validate(sourceName)} copy"
            : Validate(requestedName);
}
