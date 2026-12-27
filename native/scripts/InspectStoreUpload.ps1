#Requires -Version 5.1

# Opens a built .msixupload (or .msixbundle / .msix) and validates what Partner Center will
# actually receive, as opposed to the source manifest checked by TestStoreReadiness.ps1.
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $UploadPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

. "$PSScriptRoot\PackageManifest.ps1"

$errors = [System.Collections.Generic.List[string]]::new()
$fileNames = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$manifests = [System.Collections.Generic.List[xml]]::new()

function Read-ZipXml {
    param([Parameter(Mandatory)] $Entry)

    $reader = [System.IO.StreamReader]::new($Entry.Open())
    try {
        return [xml] $reader.ReadToEnd()
    }
    finally {
        $reader.Dispose()
    }
}

function Read-Container {
    param(
        [Parameter(Mandatory)] [System.IO.Compression.ZipArchive] $Archive
    )

    foreach ($entry in $Archive.Entries) {
        $name = [Uri]::UnescapeDataString($entry.FullName).Replace('\', '/')
        if ($name -match '\.(pfx|pvk|key)$') {
            $errors.Add("Private signing material inside the upload: $name")
        }

        if ($name -match '\.(msix|appx|msixbundle|appxbundle)$') {
            $buffer = [System.IO.MemoryStream]::new()
            $stream = $entry.Open()
            try {
                $stream.CopyTo($buffer)
            }
            finally {
                $stream.Dispose()
            }

            $buffer.Position = 0
            $inner = [System.IO.Compression.ZipArchive]::new($buffer, [System.IO.Compression.ZipArchiveMode]::Read)
            try {
                Read-Container -Archive $inner
            }
            finally {
                $inner.Dispose()
            }
            continue
        }

        [void] $fileNames.Add($name)
        if ($name -eq 'AppxManifest.xml') {
            $manifests.Add((Read-ZipXml -Entry $entry))
        }
    }
}

$resolvedUpload = (Resolve-Path -LiteralPath (Resolve-WallerNativePath $UploadPath)).Path
$archive = [System.IO.Compression.ZipFile]::OpenRead($resolvedUpload)
try {
    Read-Container -Archive $archive
}
finally {
    $archive.Dispose()
}

[xml] $source = Read-WallerPackageManifest -ManifestPath '.\Waller.Native.App\Package.appxmanifest'
$applicationManifests = @($manifests | Where-Object { $_.SelectSingleNode("//*[local-name()='Application']") })
if ($applicationManifests.Count -ne 1) {
    throw "Expected exactly one application package in the upload; found $($applicationManifests.Count)."
}
$built = $applicationManifests[0]

foreach ($attribute in 'Name', 'Publisher', 'Version') {
    $expected = $source.Package.Identity.GetAttribute($attribute)
    $actual = $built.Package.Identity.GetAttribute($attribute)
    if ($actual -cne $expected) {
        $errors.Add("Identity $attribute is '$actual'; the source manifest says '$expected'.")
    }
}

$families = @($built.SelectNodes("//*[local-name()='TargetDeviceFamily']"))
if ($families.Count -ne 1 -or $families[0].GetAttribute('Name') -ne 'Windows.Desktop' -or $families[0].GetAttribute('MinVersion') -ne '10.0.17763.0') {
    $errors.Add('Package must target only Windows.Desktop with MinVersion 10.0.17763.0.')
}

$capabilities = @($built.SelectNodes("/*[local-name()='Package']/*[local-name()='Capabilities']/*") | ForEach-Object { $_.GetAttribute('Name') })
if (($capabilities -join ',') -ne 'runFullTrust') {
    $errors.Add("Capabilities must be exactly runFullTrust; found '$($capabilities -join ', ')'.")
}

$languages = @($manifests | ForEach-Object { $_.SelectNodes("//*[local-name()='Resource']") } |
    ForEach-Object { $_.GetAttribute('Language') } | Where-Object { $_ } | Sort-Object -Unique)
if (($languages -join ',') -ne 'en-us') {
    $errors.Add("The app ships English only; declared languages are '$($languages -join ', ')'.")
}

if (-not $built.SelectSingleNode("//*[local-name()='StartupTask' and @TaskId='WallerStartup' and @Enabled='false']")) {
    $errors.Add('The WallerStartup task must be present and disabled by default.')
}

$application = $built.SelectSingleNode("//*[local-name()='Application']")
if (-not $fileNames.Contains($application.GetAttribute('Executable'))) {
    $errors.Add("Executable '$($application.GetAttribute('Executable'))' is missing from the package.")
}

$references = @($built.SelectSingleNode("//*[local-name()='Properties']/*[local-name()='Logo']").InnerText)
foreach ($node in $built.SelectNodes('//*')) {
    foreach ($attribute in 'Square150x150Logo', 'Square44x44Logo', 'Wide310x150Logo', 'Image') {
        $value = $node.GetAttribute($attribute)
        if ($value) {
            $references += $value
        }
    }
}

foreach ($reference in $references) {
    $normalized = $reference.Replace('\', '/')
    $stem = $normalized.Substring(0, $normalized.LastIndexOf('.'))
    $pattern = '^' + [regex]::Escape($stem) + '(\.[^/]+)?\.png$'
    if (-not ($fileNames | Where-Object { $_ -match $pattern })) {
        $errors.Add("Asset '$reference' is not in the package.")
    }
}

foreach ($size in 16, 24, 32, 48, 256) {
    $asset = "Assets/Square44x44Logo.targetsize-${size}_altform-unplated.png"
    if (-not $fileNames.Contains($asset)) {
        $errors.Add("Unplated icon missing: $asset")
    }
}

if (-not $fileNames.Contains('resources.pri')) {
    $errors.Add('resources.pri is missing.')
}

Write-Host "Upload: $resolvedUpload"
Write-Host "Identity: $($built.Package.Identity.Name) $($built.Package.Identity.Version) ($($built.Package.Identity.ProcessorArchitecture))"
Write-Host "Languages: $($languages -join ', ')"
Write-Host "Capabilities: $($capabilities -join ', ')"
$built.SelectNodes("//*[local-name()='PackageDependency']") | ForEach-Object {
    Write-Host "Framework dependency: $($_.GetAttribute('Name')) $($_.GetAttribute('MinVersion'))"
}

if ($errors.Count -gt 0) {
    foreach ($message in $errors) {
        Write-Host "STORE UPLOAD INSPECTION ERROR: $message" -ForegroundColor Red
    }
    exit 1
}

Write-Host 'STORE UPLOAD INSPECTION PASSED' -ForegroundColor Green
