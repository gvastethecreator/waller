param(
    [string]$AppPath = ".\Waller.Native.App"
)

$ErrorActionPreference = "Stop"

$nativeRoot = Split-Path -Parent $PSScriptRoot
$appFullPath = if ([System.IO.Path]::IsPathRooted($AppPath)) { $AppPath } else { Join-Path $nativeRoot $AppPath }
$errors = @()

function Read-Xaml {
    param([string]$RelativePath)

    $path = Join-Path $appFullPath $RelativePath
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Shell command contract input not found: $path"
    }

    return [xml](Get-Content -LiteralPath $path -Raw)
}

$documents = @{
    Header = Read-Xaml "Controls\ShellHeader.xaml"
    Presets = Read-Xaml "Controls\PresetsPanel.xaml"
    Settings = Read-Xaml "Controls\SettingsPanel.xaml"
    Page = Read-Xaml "MainPage.xaml"
}

# What each command button needs to stay wired to.
$expectedButtons = @(
    @{ Document = "Header"; Id = "PresetsButton"; Attribute = "IsEnabled"; Fragment = "Presets.CanUsePresets" },
    @{ Document = "Header"; Id = "PresetsButton"; Attribute = "AutomationProperties.Name"; Fragment = "Presets.AccessibleName" },
    @{ Document = "Header"; Id = "RestorePreviousButton"; Attribute = "Command"; Fragment = "RestorePreviousCommand" },
    @{ Document = "Header"; Id = "RestorePreviousButton"; Attribute = "IsEnabled"; Fragment = "CanEditSession" },
    @{ Document = "Header"; Id = "ApplyButton"; Attribute = "Command"; Fragment = "Apply.ApplyPendingCommand" },
    @{ Document = "Header"; Id = "ApplyButton"; Attribute = "IsEnabled"; Fragment = "Apply.CanApply" },
    @{ Document = "Header"; Id = "CancelApplyButton"; Attribute = "Command"; Fragment = "Apply.CancelApplyCommand" },
    @{ Document = "Presets"; Id = "SaveButton"; Attribute = "IsEnabled"; Fragment = "CanSave" },
    @{ Document = "Presets"; Id = "SaveAsButton"; Attribute = "Command"; Fragment = "SaveAsCommand" },
    @{ Document = "Presets"; Id = "SaveAsButton"; Attribute = "IsEnabled"; Fragment = "CanSave" },
    @{ Document = "Settings"; Id = "DetectMonitorsButton"; Attribute = "Command"; Fragment = "DetectMonitorsCommand" },
    @{ Document = "Settings"; Id = "DetectMonitorsButton"; Attribute = "IsEnabled"; Fragment = "CanEditSession" },
    @{ Document = "Settings"; Id = "ClearCacheButton"; Attribute = "Command"; Fragment = "ClearCacheCommand" }
)

foreach ($expected in $expectedButtons) {
    $button = $documents[$expected.Document].SelectSingleNode("//*[@AutomationProperties.AutomationId='$($expected.Id)']")
    if ($null -eq $button) {
        $errors += "$($expected.Document) missing $($expected.Id)."
    }
    elseif ($button.GetAttribute($expected.Attribute) -notlike "*$($expected.Fragment)*") {
        $errors += "$($expected.Id) $($expected.Attribute) must stay bound to $($expected.Fragment)."
    }
}

if ($null -eq $documents.Header.SelectSingleNode("//*[@AutomationProperties.AutomationId='SettingsButton']")) {
    $errors += "Header missing SettingsButton."
}

# Page-level, so they work wherever the focus is.
$expectedAccelerators = @(
    @{ Key = "S"; Modifiers = "Control"; Handler = "OnSaveInvoked" },
    @{ Key = "S"; Modifiers = "Control,Shift"; Handler = "OnSaveAsInvoked" },
    @{ Key = "M"; Modifiers = "Control"; Handler = "OnPresetsInvoked" },
    @{ Key = "I"; Modifiers = "Control"; Handler = "OnSettingsInvoked" },
    @{ Key = "R"; Modifiers = "Control"; Handler = "OnDetectInvoked" },
    @{ Key = "Enter"; Modifiers = "Control"; Handler = "OnApplyInvoked" }
)

foreach ($expected in $expectedAccelerators) {
    $accelerator = $documents.Page.SelectSingleNode(
        "//*[local-name()='KeyboardAccelerator' and @Key='$($expected.Key)' and @Modifiers='$($expected.Modifiers)']")
    if ($null -eq $accelerator) {
        $errors += "MainPage missing the $($expected.Modifiers)+$($expected.Key) accelerator."
    }
    elseif ($accelerator.GetAttribute("Invoked") -ne $expected.Handler) {
        $errors += "$($expected.Modifiers)+$($expected.Key) must stay handled by $($expected.Handler)."
    }
}

if ($errors.Count -gt 0) {
    foreach ($contractError in $errors) {
        Write-Host "SHELL COMMAND CONTRACT ERROR: $contractError" -ForegroundColor Red
    }

    exit 1
}

Write-Host "Shell command contract passed."
