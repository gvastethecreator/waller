param(
    [string]$AppPath = ".\Waller.Native.App"
)

$ErrorActionPreference = "Stop"

$nativeRoot = Split-Path -Parent $PSScriptRoot
$resolvedPath = if ([System.IO.Path]::IsPathRooted($AppPath)) {
    $AppPath
}
else {
    Join-Path $nativeRoot $AppPath
}

if (-not (Test-Path -LiteralPath $resolvedPath)) {
    throw "App path not found: $resolvedPath"
}

function Get-NativeRelativePath {
    param([string]$Path)

    $root = (Resolve-Path -LiteralPath $nativeRoot).Path.TrimEnd("\", "/")
    $resolved = (Resolve-Path -LiteralPath $Path).Path
    if ($resolved.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $resolved.Substring($root.Length).TrimStart("\", "/")
    }

    return $resolved
}

function Test-TextContracts {
    param(
        [array]$Contracts,
        [string]$DefaultPositionalMessage = "positional contract"
    )

    $violations = @()
    foreach ($contract in $Contracts) {
        $contractPath = Join-Path $resolvedPath $contract.Path
        if (-not (Test-Path -LiteralPath $contractPath)) {
            $violations += "$($contract.Path): file missing"
            continue
        }

        $contractText = Get-Content -LiteralPath $contractPath -Raw
        if ($contract.PositionalPattern -and $contractText -match $contract.PositionalPattern) {
            $message = if ($contract.PositionalMessage) { $contract.PositionalMessage } else { $DefaultPositionalMessage }
            $violations += "$($contract.Path): $message"
        }

        foreach ($required in $contract.Required) {
            if (-not $contractText.Contains($required)) {
                $violations += "$($contract.Path): $required"
            }
        }
    }

    return $violations
}

$localWriteRecoveryAllowList = @(
    "Waller.Native.App\Platform\LocalDataWriteGuard.cs"
)
$localAppDataPathAllowList = @(
    "Waller.Native.App\Platform\WallerAppDataPaths.cs"
)

# Violations by rule, in the order they are found.
$violations = [ordered]@{}

function Add-Violation {
    param([string]$Rule, [string]$Detail)

    if (-not $violations.Contains($Rule)) {
        $violations[$Rule] = @()
    }

    $violations[$Rule] += $Detail
}

# The type that owns a rule keeps it: these are the promises other files rely on.
$ownerContracts = @(
    @{
        Path = "ViewModels\PresetsViewModel.cs"
        Required = @("private readonly PresetWorkflow workflow", "workflow.ListAsync()", "workflow.SelectAsync(workspace.ActiveSession, item.Id)", "workflow.SaveExistingAsync(workspace.ActiveSession, openPreset)", "workflow.SaveAsAsync(workspace.ActiveSession, NewName)", "workflow.RenameAsync(id, item.NameDraft)", "workflow.DeleteAsync(workspace.ActiveSession, id)", "userSettings.UpdateLastSelectedPresetAsync(presetId)", "await mayDiscardChanges()")
    },
    @{
        Path = "ViewModels\PresetItemViewModel.cs"
        Required = @("PresetIds.RequireValid(presetId, nameof(id))", "ArgumentException.ThrowIfNullOrWhiteSpace(name)")
    },
    @{
        Path = "ViewModels\MonitorEditorViewModel.cs"
        Required = @("WallpaperSourcePath.TryNormalizeImagePath(path, out var normalized)", "workspace.CanEditSession", "workflow.Select(workspace.ActiveSession", "workflow.Update(workspace.ActiveSession")
    },
    @{
        Path = "ViewModels\MonitorTileViewModel.cs"
        Required = @("ArgumentNullException.ThrowIfNull(session)", "ArgumentNullException.ThrowIfNull(text)", "WallpaperSourceFiles.CurrentImagePath(")
    },
    @{
        Path = "ViewModels\MainPageViewModel.Shell.cs"
        Required = @("CurrentSessionLoader.LoadAsync(primaryMonitorDetector, fallbackMonitorDetector)", "ActiveSession.HasUnsavedPresetChanges", "ActiveSession.HasPendingChanges")
    },
    @{
        Path = "ViewModels\LocalizedText.cs"
        Required = @("public string Format(string format, params object[] args)", "ArgumentNullException.ThrowIfNull(format)", "ArgumentNullException.ThrowIfNull(args)", "AppLanguages.Resolve(")
    },
    @{
        Path = "ViewModels\LocalizedText.Monitor.cs"
        Required = @("Unknown fit mode.", "Unknown source kind.", "_ => ApplyFailed")
    },
    @{
        Path = "ViewModels\ThemePreferenceMapper.cs"
        Required = @("DefinedEnumValue.Require(", "Unknown theme preference.", "AppThemePreference.System => ElementTheme.Default", "InvalidThemePreference(preference)")
    },
    @{
        Path = "ViewModels\ColorSwatchOption.cs"
        Required = @("ColorHexValue.Normalize(Hex)", "ArgumentNullException(nameof(Brush))")
    },
    @{
        Path = "Controls\Motion.cs"
        Required = @("Settings.AnimationsEnabled", "if (!Motion.IsEnabled)")
    }
)

foreach ($violation in Test-TextContracts $ownerContracts) {
    Add-Violation "Owner contracts missing; keep each rule in the type that owns it" $violation
}

$appCompositionContracts = @(
    @{
        Path = "Platform\WallerAppServices.cs"
        Parameters = @("PrimaryMonitorDetector", "FallbackMonitorDetector", "ImageFilePicker", "Apply", "LocalData", "MonitorEditor", "Presets", "UserSettings", "RestorePoints", "Slideshow", "Workspace")
    },
    @{
        Path = "Platform\WallerLocalDataStores.cs"
        Parameters = @("Presets", "Settings", "RenderedWallpapers", "RestorePoint")
    },
    @{
        Path = "ViewModels\MainPageViewModel.cs"
        Parameters = @("primaryMonitorDetector", "fallbackMonitorDetector", "imageFilePicker", "applyWorkflow", "localData", "monitorEditorWorkflow", "presetWorkflow", "userSettings", "restorePoints", "slideshow", "workspace")
    }
)

foreach ($contract in $appCompositionContracts) {
    $contractPath = Join-Path $resolvedPath $contract.Path
    if (-not (Test-Path -LiteralPath $contractPath)) {
        Add-Violation "App composition file missing" $contract.Path
        continue
    }

    $contractText = Get-Content -LiteralPath $contractPath -Raw
    foreach ($parameter in $contract.Parameters) {
        if ($contractText -notmatch "ArgumentNullException\.ThrowIfNull\s*\(\s*$parameter\s*\)") {
            Add-Violation "App composition constructors without null validation found; validate services/stores before MainPageViewModel startup" "$($contract.Path): $parameter"
        }
    }
}

foreach ($duplicate in @("ViewModels\DefinedEnumValue.cs", "ViewModels\CurrentSessionLoader.cs")) {
    if (Test-Path -LiteralPath (Join-Path $resolvedPath $duplicate)) {
        Add-Violation "App copies of Core rules found; use the ones in Waller.Native.Core" $duplicate
    }
}

foreach ($file in Get-ChildItem -LiteralPath $resolvedPath -Recurse -Filter *.cs) {
    if ($file.FullName -match "\\(bin|obj)\\") {
        continue
    }

    $relativePath = Get-NativeRelativePath $file.FullName
    $lineNumber = 0
    foreach ($line in Get-Content -LiteralPath $file.FullName) {
        $lineNumber++
        $place = "${relativePath}:$lineNumber`: $($line.Trim())"
        if ($line -match 'Loaded\s*\+=\s*async\b') {
            Add-Violation "Inline async Loaded handlers found; use a named async void handler with try/catch" $place
        }

        if ($relativePath -eq "Waller.Native.App\MainPage.xaml.cs" -and
            $line -match 'PropertyChanged\s*\+=\s*\([^)]*\)\s*=>') {
            Add-Violation "Inline MainPage PropertyChanged handlers found; use named handlers" $place
        }

        if ($line -match '\b[Rr]eport\(\s*\$?"|\bnew\s+Notice\(\s*\$?"') {
            Add-Violation "Hard-coded notices found; use LocalizedText" $place
        }

        if ($line -match '_\s*=>\s*.*\.ToString\(\)') {
            Add-Violation "Raw enum fallback text found; use localized fallback copy instead" $place
        }

        if ($line -match 'LocalDataWriteGuard\.IsRecoverable\s*\(' -and
            $localWriteRecoveryAllowList -notcontains $relativePath) {
            Add-Violation "Direct local write recovery catches found; use LocalDataWriteGuard.TryAsync or an approved local-state helper" $place
        }

        if ($relativePath -eq "Waller.Native.App\ViewModels\MainPageViewModel.cs" -and
            $line -match '\[ObservableProperty\]|ObservableCollection<|public\s+Visibility\s+') {
            Add-Violation "MainPageViewModel.cs only composes; keep state in its focused partial files" $place
        }

        if ($relativePath -like "Waller.Native.App\ViewModels\LocalizedText.Catalog.*.cs" -and
            $line -match '^\s*"[^"]*"') {
            Add-Violation "Unnamed LocalizedText catalog arguments found; use named arguments so constructor order changes stay reviewable" $place
        }

        if ($line -match 'SpecialFolder\.LocalApplicationData|LOCALAPPDATA|%LOCALAPPDATA%' -and
            $localAppDataPathAllowList -notcontains $relativePath) {
            Add-Violation "Direct local app-data path usage found; use WallerAppDataPaths/WallerLocalDataStores instead" $place
        }
    }
}

if ($violations.Count -gt 0) {
    foreach ($rule in $violations.Keys) {
        Write-Host "${rule}:" -ForegroundColor Red
        foreach ($detail in $violations[$rule]) {
            Write-Host " - $detail" -ForegroundColor Red
        }
    }

    exit 1
}

Write-Host "WinUI code guards passed."
