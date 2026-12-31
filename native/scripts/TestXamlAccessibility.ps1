param(
    [string]$XamlPath = ".\Waller.Native.App"
)

$ErrorActionPreference = "Stop"

$nativeRoot = Split-Path -Parent $PSScriptRoot
$resolvedPath = if ([System.IO.Path]::IsPathRooted($XamlPath)) {
    $XamlPath
}
else {
    Join-Path $nativeRoot $XamlPath
}

if (-not (Test-Path -LiteralPath $resolvedPath)) {
    throw "XAML path not found: $resolvedPath"
}

$xamlFiles = if ((Get-Item -LiteralPath $resolvedPath).PSIsContainer) {
    Get-ChildItem -LiteralPath $resolvedPath -Recurse -Filter *.xaml |
        Where-Object { $_.FullName -notmatch "\\(bin|obj)\\" } |
        Sort-Object FullName
}
else {
    @(Get-Item -LiteralPath $resolvedPath)
}

if ($xamlFiles.Count -eq 0) {
    throw "No XAML files found: $resolvedPath"
}

$interactiveControls = @(
    "Button",
    "ChoiceBar",
    "ColorPicker",
    "ComboBox",
    "GridView",
    "ListView",
    "NumberBox",
    "TextBox",
    "ToggleSwitch"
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

function Get-NativeRelativePath {
    param([string]$Path)

    $root = (Resolve-Path -LiteralPath $nativeRoot).Path.TrimEnd("\", "/")
    $resolved = (Resolve-Path -LiteralPath $Path).Path
    if ($resolved.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $resolved.Substring($root.Length).TrimStart("\", "/")
    }

    return $resolved
}

function Get-NodeLabel {
    param($Node, [string]$RelativePath)

    $name = $Node.GetAttribute("x:Name")
    if ([string]::IsNullOrWhiteSpace($name)) {
        $name = $Node.GetAttribute("AutomationProperties.AutomationId")
    }

    $nodeLabel = if ([string]::IsNullOrWhiteSpace($name)) { $Node.LocalName } else { "$($Node.LocalName) '$name'" }
    return "${RelativePath}: $nodeLabel"
}

function Get-TemplateScope {
    param($Node, [string]$RelativePath)

    $cursor = $Node.ParentNode
    while ($null -ne $cursor) {
        if ($cursor.LocalName -eq "DataTemplate") {
            return "${RelativePath}::DataTemplate:$([Runtime.CompilerServices.RuntimeHelpers]::GetHashCode($cursor))"
        }

        $cursor = $cursor.ParentNode
    }

    return "${RelativePath}::Page"
}

function Test-HasText {
    param($Xaml, [string]$Text, [string]$Visibility)

    foreach ($node in $Xaml.SelectNodes("//*[local-name()='TextBlock']")) {
        if ($node.GetAttribute("Text") -like "*$Text*" -and
            ($node.GetAttribute("Visibility") -like "*$Visibility*" -or
                $node.ParentNode.GetAttribute("Visibility") -like "*$Visibility*")) {
            return $true
        }
    }

    return $false
}

foreach ($file in $xamlFiles) {
    $relativePath = Get-NativeRelativePath $file.FullName
    $xaml = [xml](Get-Content -LiteralPath $file.FullName -Raw)
    $idsByScope = @{}

    foreach ($node in $xaml.SelectNodes("//*")) {
        $label = Get-NodeLabel $node $relativePath
        $automationId = $node.GetAttribute("AutomationProperties.AutomationId")

        if ($interactiveControls -contains $node.LocalName) {
            if ([string]::IsNullOrWhiteSpace($automationId)) {
                Add-Violation "Missing AutomationProperties.AutomationId" $label
            }
            elseif ($automationId -notmatch "^[A-Za-z][A-Za-z0-9]*$") {
                Add-Violation "Invalid AutomationProperties.AutomationId tokens" "${label}: '$automationId'"
            }
            else {
                $key = "$(Get-TemplateScope $node $relativePath)::$automationId"
                if ($idsByScope.ContainsKey($key)) {
                    Add-Violation "Duplicate AutomationProperties.AutomationId values in the same XAML scope" "$automationId ($($idsByScope[$key]); $label)"
                }
                else {
                    $idsByScope[$key] = $label
                }
            }

            # ChoiceBar takes its name with its options, in code.
            if ($node.LocalName -ne "ChoiceBar" -and [string]::IsNullOrWhiteSpace($node.GetAttribute("AutomationProperties.Name"))) {
                Add-Violation "Interactive controls missing AutomationProperties.Name" $label
            }
        }

        if ($node.LocalName -eq "Button") {
            if (-not [string]::IsNullOrWhiteSpace($node.GetAttribute("Content"))) {
                Add-Violation "Button Content attributes found; use explicit icon/text child content plus AutomationProperties.Name" $label
            }

            # A disabled button shows no tooltip, so its parent may carry it.
            if ([string]::IsNullOrWhiteSpace($node.GetAttribute("ToolTipService.ToolTip")) -and
                [string]::IsNullOrWhiteSpace($node.ParentNode.GetAttribute("ToolTipService.ToolTip"))) {
                Add-Violation "Buttons missing ToolTipService.ToolTip found; keep command hints available for mouse users" $label
            }

            foreach ($stack in $node.SelectNodes("./*[local-name()='StackPanel']")) {
                $first = $stack.SelectSingleNode("./*[1]")
                if ($null -ne $first -and $first.LocalName -eq "FontIcon") {
                    Add-Violation "Inline button icon/text stacks found; use Controls/IconText.xaml" $label
                }
            }
        }

        if ($node.LocalName -eq "FontIcon" -and -not [string]::IsNullOrWhiteSpace($node.GetAttribute("FontSize"))) {
            Add-Violation "FontIcon hard-coded FontSize values found; use WallerIconStyle" $label
        }

        if ($node.LocalName -eq "TextBox") {
            $textBinding = $node.GetAttribute("Text")
            if ($textBinding -like "*Mode=TwoWay*" -and $textBinding -notlike "*UpdateSourceTrigger=PropertyChanged*") {
                Add-Violation "TextBox TwoWay binding missing UpdateSourceTrigger=PropertyChanged" $label
            }

            if ($automationId -eq "ColorHexTextBox" -and
                ($node.GetAttribute("MaxLength") -ne "7" -or $node.GetAttribute("PlaceholderText") -ne "#RRGGBB")) {
                Add-Violation "Color hex TextBox missing #RRGGBB format hint or MaxLength=7" $label
            }
        }

        foreach ($attribute in $node.Attributes) {
            if ($attribute.Name -eq "CornerRadius" -and $attribute.Value -match "^\d") {
                Add-Violation "Hard-coded CornerRadius values found; use theme resources" "${label}: $($attribute.Value)"
            }

            if ($attribute.Name -match "^(Background|Foreground|Fill|BorderBrush)$" -and $attribute.Value -match "^#") {
                Add-Violation "Hard-coded colors found; use ThemeResource brushes" "${label}: $($attribute.Value)"
            }

            if ($attribute.Name -eq "BorderThickness" -and $attribute.Value -match "^\d") {
                Add-Violation "Fixed borders found; Waller is borderless except in High Contrast, use WallerSurfaceBorderThickness" "${label}: $($attribute.Value)"
            }
        }
    }

    if ($relativePath -eq "Waller.Native.App\Controls\MonitorWorkspace.xaml" -and
        -not (Test-HasText $xaml "Text.NoMonitorsDetected" "HasNoMonitors")) {
        Add-Violation "Monitor workspace missing its empty state" $relativePath
    }

    if ($relativePath -eq "Waller.Native.App\Controls\MonitorTile.xaml") {
        foreach ($property in @("AutomationProperties.AutomationId", "AutomationProperties.Name", "ToolTipService.ToolTip")) {
            if ([string]::IsNullOrWhiteSpace($xaml.DocumentElement.GetAttribute($property))) {
                Add-Violation "Monitor tiles must be readable on their own" "${relativePath}: $property"
            }
        }

        if ($xaml.DocumentElement.GetAttribute("IsTabStop") -ne "True" -or
            $xaml.DocumentElement.GetAttribute("UseSystemFocusVisuals") -ne "True") {
            Add-Violation "Monitor tiles must take the keyboard focus and show it" $relativePath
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

Write-Host "XAML accessibility/theme lint passed for $($xamlFiles.Count) file(s)."
