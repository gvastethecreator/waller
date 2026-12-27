using Waller.Native.Core.Models;
using Waller.Native.Core.Serialization;
using Waller.Native.Core.Storage;

namespace Waller.Native.Core.Presets;

/// <summary>
/// Keeps the wallpapers that were on screen before the last user Apply, so
/// Restore previous can put them back. Stored outside the presets folder so it
/// never shows up as a preset.
/// </summary>
public sealed class RestorePointStore(string rootDirectory)
{
    private const string RestorePointName = "Previous wallpapers";

    private readonly string path = Path.Combine(
        LocalDataRootDirectory.RequireFullyQualified(rootDirectory),
        "restore-point.json");

    public async Task SaveAsync(ActiveSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        var onScreen = session with
        {
            Monitors = session.Monitors
                .Select(monitor => monitor with
                {
                    DesiredAssignment = monitor.LastAppliedAssignment ?? monitor.DesiredAssignment,
                })
                .ToList(),
            MissingAssignments = [],
        };
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await LocalJsonFile.WriteAsync(
            path,
            PresetFactory.CreateFromSession(onScreen, RestorePointName),
            WallerJsonContext.Default.Preset,
            cancellationToken);
    }

    public async Task<Preset?> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var preset = await LocalJsonFile.ReadRecoverableAsync(path, WallerJsonContext.Default.Preset, cancellationToken);
            return preset is null || PresetAssignments.TryNormalize(preset.Assignments) is null ? null : preset;
        }
        catch (ArgumentException)
        {
            // Valid JSON with values the models reject: treat as no restore point.
            return null;
        }
    }
}
