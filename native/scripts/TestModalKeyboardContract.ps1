param(
    [string]$AppPath = ".\Waller.Native.App"
)

$ErrorActionPreference = "Stop"

$nativeRoot = Split-Path -Parent $PSScriptRoot
$appFullPath = if ([System.IO.Path]::IsPathRooted($AppPath)) { $AppPath } else { Join-Path $nativeRoot $AppPath }

function Read-RequiredFile {
    param([string]$RelativePath)

    $path = Join-Path $appFullPath $RelativePath
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Keyboard contract input not found: $path"
    }

    return Get-Content -LiteralPath $path -Raw
}

$mainPage = Read-RequiredFile "MainPage.xaml.cs"
$presetRow = Read-RequiredFile "Controls\PresetRow.xaml.cs"
$presetsPanel = Read-RequiredFile "Controls\PresetsPanel.xaml.cs"
$presetsViewModel = Read-RequiredFile "ViewModels\PresetsViewModel.cs"
$workspace = Read-RequiredFile "Controls\MonitorWorkspace.xaml.cs"
$tile = Read-RequiredFile "Controls\MonitorTile.xaml.cs"

$errors = @()

foreach ($check in @(
    @{ Text = $mainPage; Pattern = 'KeyDown\s*\+=\s*OnKeyDown'; Message = "MainPage must register a named KeyDown handler." },
    @{ Text = $mainPage; Pattern = 'args\.Key\s*==\s*VirtualKey\.Escape[\s\S]*?DismissNotice\(\)[\s\S]*?args\.Handled\s*=\s*true'; Message = "Escape must close the visible notice." },
    @{ Text = $mainPage; Pattern = 'DefaultButton\s*=\s*ContentDialogButton\.Close'; Message = "Discarding changes must default to Cancel." },
    @{ Text = $presetRow; Pattern = 'if\s*\(Item\.IsConfirmingDelete\)[\s\S]*?CancelDeleteButton\.Focus\('; Message = "The question before deleting a preset must start on Cancel, so a second Enter never deletes." },
    @{ Text = $presetRow; Pattern = 'VirtualKey\.Escape\s+when\s+Item\.IsConfirmingDelete[\s\S]*?CancelDelete\(\)'; Message = "Escape must cancel deleting a preset." },
    @{ Text = $presetRow; Pattern = 'VirtualKey\.Delete\s+when[\s\S]*?presets\.RequestDelete\(Item\)'; Message = "The Delete key must only ask." },
    @{ Text = $presetRow; Pattern = 'VirtualKey\.F2\s+when[\s\S]*?BeginRename\(Item\)'; Message = "F2 must rename the preset." },
    @{ Text = $presetsViewModel; Pattern = 'DeleteAsync\(PresetItemViewModel item\)[\s\S]*?IsConfirmingDelete:\s*true'; Message = "Only a confirmed preset can be deleted." },
    @{ Text = $presetsPanel; Pattern = 'IsNamingNew\)[\s\S]*?NewNameBox\.Focus\('; Message = "Saving a new preset must focus its name." },
    @{ Text = $workspace; Pattern = 'VirtualKey\.Escape[\s\S]*?slot\.Tile\.Focus\('; Message = "Escape in the monitor options must go back to the monitor." },
    @{ Text = $tile; Pattern = 'VirtualKey\.Enter[\s\S]*?RequestOptions\(\)'; Message = "Enter on a monitor must open its options." },
    @{ Text = $tile; Pattern = 'VirtualKey\.Left\s*=>[\s\S]*?Nudge\('; Message = "The arrow keys must move the picture." }
)) {
    if ($check.Text -notmatch $check.Pattern) {
        $errors += $check.Message
    }
}

if ($presetRow -match 'ConfirmDeleteButton\.Focus') {
    $errors += "The button that deletes a preset must never take the focus by itself."
}

if ($errors.Count -gt 0) {
    foreach ($contractError in $errors) {
        Write-Host "KEYBOARD CONTRACT ERROR: $contractError" -ForegroundColor Red
    }

    exit 1
}

Write-Host "Keyboard contract passed."
