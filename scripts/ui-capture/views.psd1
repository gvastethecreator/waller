# For an MP4, override -Scenario workspace -DurationSeconds 2 -Output .scratch/ui-capture/workspace.mp4
@{
    Project = 'native/Waller.Native.App/Waller.Native.App.csproj'
    Fixture = 'scripts/ui-capture/Waller.cs'
    Width = 1240
    Height = 790
    Theme = 'dark'
    Scenario = @(
        'workspace', 'settings', 'save-as', 'presets', 'presets-empty', 'delete', 'no-monitors'
    )
    Output = '.scratch/ui-capture/views'
}
