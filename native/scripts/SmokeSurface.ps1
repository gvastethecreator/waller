param(
    [string]$ProjectPath = ".\Waller.Native.App\Waller.Native.App.csproj",
    [int]$LaunchTimeoutSeconds = 10,
    [switch]$DisableNuGetAudit,
    [switch]$SettingsRoundTrip
)

$ErrorActionPreference = "Stop"

$nativeRoot = Split-Path -Parent $PSScriptRoot
$buildScript = Join-Path $nativeRoot "BuildAndRun.ps1"
$appProcessId = $null
$localDataRoot = $null
$settingsPath = $null
$settingsBackupPath = Join-Path ([System.IO.Path]::GetTempPath()) "waller-settings-smoke-$([guid]::NewGuid().ToString("N")).json"
$hadSettingsFile = $false

function Assert-LastExitCode {
    param([string]$Step)

    if ($null -ne $LASTEXITCODE -and $LASTEXITCODE -ne 0) {
        throw "$Step failed with exit code $LASTEXITCODE."
    }
}

function Stop-LaunchedApp {
    param([int]$ProcessId)

    $process = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if (-not $process) {
        return
    }

    $null = $process.CloseMainWindow()
    Start-Sleep -Seconds 1
    $process = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if ($process) {
        Stop-Process -Id $ProcessId -Force
    }
}

function Find-WallerElementByAutomationId {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId
    )

    $condition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty,
        $AutomationId)

    $element = $Root.FindFirst(
        [System.Windows.Automation.TreeScope]::Descendants,
        $condition)
    if ($element) {
        return $element
    }

    $processCondition = [System.Windows.Automation.AndCondition]::new(
        $condition,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ProcessIdProperty,
            $Root.Current.ProcessId))

    return [System.Windows.Automation.AutomationElement]::RootElement.FindFirst(
        [System.Windows.Automation.TreeScope]::Descendants,
        $processCondition)
}

function Wait-WallerElementByAutomationId {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId,
        [int]$TimeoutSeconds = 5
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $element = Find-WallerElementByAutomationId -Root $Root -AutomationId $AutomationId
        if ($element) {
            return $element
        }

        Start-Sleep -Milliseconds 150
    }

    $automationIds = $Root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition) |
        ForEach-Object { $_.Current.AutomationId } |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
        Sort-Object -Unique
    Write-Host "Visible AutomationIds: $($automationIds -join ', ')" -ForegroundColor Yellow

    throw "UI Automation element not found: $AutomationId."
}

function Assert-WallerElementsPresent {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string[]]$AutomationIds,
        [string]$ScopeName
    )

    $missing = @()
    foreach ($automationId in $AutomationIds) {
        if (-not (Find-WallerElementByAutomationId -Root $Root -AutomationId $automationId)) {
            $missing += $automationId
        }
    }

    [pscustomobject]@{
        Scope = $ScopeName
        RequiredControls = $AutomationIds.Count
        MissingControls = $missing.Count
        Missing = $missing -join ", "
    } | Format-List | Out-String | Write-Host

    if ($missing.Count -gt 0) {
        throw "Missing UI Automation controls in ${ScopeName}: $($missing -join ', ')"
    }
}

function Invoke-WallerElementByAutomationId {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId
    )

    $element = Wait-WallerElementByAutomationId -Root $Root -AutomationId $AutomationId
    if (-not $element.Current.IsEnabled) {
        throw "UI Automation element is disabled: $AutomationId."
    }

    $pattern = $null
    if (-not $element.TryGetCurrentPattern(
        [System.Windows.Automation.InvokePattern]::Pattern,
        [ref]$pattern)) {
        throw "UI Automation element does not support InvokePattern: $AutomationId."
    }

    $pattern.Invoke()
}

function Set-WallerSettingsPathFromLaunch {
    param([string]$Aumid)

    $localApplicationData = [Environment]::GetEnvironmentVariable("LOCALAPPDATA")
    if ([string]::IsNullOrWhiteSpace($localApplicationData)) {
        $localApplicationData = [Environment]::GetFolderPath("LocalApplicationData")
    }

    if ($Aumid -match "^(.+)!App$") {
        $script:localDataRoot = Join-Path $localApplicationData "Packages\$($Matches[1])\LocalCache\Local\Waller"
    }
    else {
        $script:localDataRoot = Join-Path $localApplicationData "Waller"
    }

    $script:settingsPath = Join-Path $script:localDataRoot "settings.json"
}

function Backup-WallerSettings {
    if (-not $SettingsRoundTrip) {
        return
    }

    if (Test-Path -LiteralPath $settingsPath) {
        Copy-Item -LiteralPath $settingsPath -Destination $settingsBackupPath -Force
        $script:hadSettingsFile = $true
        return
    }

    $script:hadSettingsFile = $false
}

function Restore-WallerSettings {
    if (-not $SettingsRoundTrip) {
        return
    }

    if ($script:hadSettingsFile) {
        New-Item -ItemType Directory -Path $localDataRoot -Force | Out-Null
        Copy-Item -LiteralPath $settingsBackupPath -Destination $settingsPath -Force
    }
    elseif (Test-Path -LiteralPath $settingsPath) {
        Remove-Item -LiteralPath $settingsPath -Force
    }

    if (Test-Path -LiteralPath $settingsBackupPath) {
        Remove-Item -LiteralPath $settingsBackupPath -Force
    }
}

function Select-WallerElementByAutomationId {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId
    )

    $element = Wait-WallerElementByAutomationId -Root $Root -AutomationId $AutomationId
    $element.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
}

function Wait-WallerSettingsJson {
    param(
        [string]$ExpectedTheme,
        [string]$ExpectedLanguage,
        [int]$TimeoutSeconds = 5
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $lastSettingsText = "<missing>"
    while ((Get-Date) -lt $deadline) {
        if (Test-Path -LiteralPath $settingsPath) {
            try {
                $lastSettingsText = Get-Content -LiteralPath $settingsPath -Raw
                $settings = $lastSettingsText | ConvertFrom-Json
                if ($settings.Theme -eq $ExpectedTheme -and $settings.Language -eq $ExpectedLanguage) {
                    return $settings
                }
            }
            catch {
                $lastSettingsText = "<unreadable: $($_.Exception.Message)>"
            }
        }

        Start-Sleep -Milliseconds 150
    }

    throw "Settings JSON did not persist expected Theme=$ExpectedTheme and Language=$ExpectedLanguage. Last settings: $lastSettingsText"
}

Push-Location $nativeRoot
try {
    Add-Type -AssemblyName UIAutomationClient
    Add-Type -AssemblyName UIAutomationTypes

    $buildArgs = @($ProjectPath, "-Detach")
    if ($DisableNuGetAudit) {
        $buildArgs += "-DisableNuGetAudit"
    }

    $output = powershell -ExecutionPolicy Bypass -File $buildScript @buildArgs 2>&1
    Assert-LastExitCode "Packaged launch"
    $text = $output | Out-String
    Write-Host $text

    $jsonMatch = [regex]::Match($text, "(?s)\{.*\}\s*$")
    if (-not $jsonMatch.Success) {
        throw "Launch output did not include trailing winapp JSON."
    }

    $launch = $jsonMatch.Value | ConvertFrom-Json
    if ($launch.Error) {
        throw "winapp launch failed: $($launch.Error)"
    }

    Set-WallerSettingsPathFromLaunch -Aumid $launch.AUMID
    Backup-WallerSettings

    if (-not $launch.ProcessId) {
        throw "Launch JSON did not include ProcessId."
    }

    $appProcessId = [int]$launch.ProcessId
    $deadline = (Get-Date).AddSeconds($LaunchTimeoutSeconds)
    $process = $null
    $window = $null

    while ((Get-Date) -lt $deadline) {
        $process = Get-Process -Id $appProcessId -ErrorAction SilentlyContinue
        if ($process -and $process.MainWindowTitle) {
            $processCondition = [System.Windows.Automation.PropertyCondition]::new(
                [System.Windows.Automation.AutomationElement]::ProcessIdProperty,
                $appProcessId)
            $window = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst(
                [System.Windows.Automation.TreeScope]::Children,
                $processCondition)
            if ($window) {
                break
            }
        }

        Start-Sleep -Milliseconds 250
    }

    if (-not $process) {
        throw "Launched process $appProcessId was not found."
    }

    if ($process.ProcessName -ne "Waller.Native.App") {
        throw "Unexpected process name: $($process.ProcessName)."
    }

    if ($process.MainWindowTitle -ne "Waller") {
        throw "Unexpected main window title: $($process.MainWindowTitle)."
    }

    if (-not $process.Responding) {
        throw "Launched app is not responding."
    }

    if (-not $window) {
        throw "UI Automation window not found for launched process $appProcessId."
    }

    $requiredAutomationIds = @(
        "PresetsButton",
        "RestorePreviousButton",
        "SettingsButton",
        "ApplyButton",
        "MonitorList"
    )

    [pscustomobject]@{
        ProcessId = $appProcessId
        Title = $process.MainWindowTitle
    } | Format-List | Out-String | Write-Host

    Assert-WallerElementsPresent `
        -Root $window `
        -AutomationIds $requiredAutomationIds `
        -ScopeName "Shell"

    $monitorList = Wait-WallerElementByAutomationId -Root $window -AutomationId "MonitorList"
    $monitorItems = $monitorList.FindAll(
        [System.Windows.Automation.TreeScope]::Children,
        [System.Windows.Automation.Condition]::TrueCondition)
    if ($monitorItems.Count -gt 0) {
        Assert-WallerElementsPresent `
            -Root $window `
            -AutomationIds @(
                "ImageButton",
                "FolderButton",
                "ColorButton") `
            -ScopeName "Monitor options"
    }
    else {
        Write-Host "Monitor options smoke skipped: no monitors detected."
    }

    Invoke-WallerElementByAutomationId -Root $window -AutomationId "SettingsButton"
    Assert-WallerElementsPresent `
        -Root $window `
        -AutomationIds @(
            "ThemeChoice1",
            "LanguageChoice1",
            "StartWithWindowsToggle",
            "DetectMonitorsButton",
            "ClearCacheButton") `
        -ScopeName "Settings"

    if ($SettingsRoundTrip) {
        # Settings are saved as they change.
        Select-WallerElementByAutomationId -Root $window -AutomationId "ThemeChoice1"
        Select-WallerElementByAutomationId -Root $window -AutomationId "LanguageChoice1"
        $settings = Wait-WallerSettingsJson -ExpectedTheme "1" -ExpectedLanguage "en"
        [pscustomobject]@{
            SettingsRoundTrip = "Passed"
            Theme = $settings.Theme
            Language = $settings.Language
        } | Format-List | Out-String | Write-Host
    }

    Invoke-WallerElementByAutomationId -Root $window -AutomationId "PresetsButton"
    Assert-WallerElementsPresent `
        -Root $window `
        -AutomationIds @(
            "LoadPresetButton",
            "SaveAsButton") `
        -ScopeName "Presets"

    Stop-LaunchedApp -ProcessId $appProcessId

    Write-Host "SMOKE SURFACE PASSED: $appProcessId"
}
finally {
    if ($appProcessId) {
        Stop-LaunchedApp -ProcessId $appProcessId
    }

    Restore-WallerSettings
    Pop-Location
}
