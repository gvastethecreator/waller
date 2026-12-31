param(
    [string]$Version,
    [switch]$SkipInstaller,
    [switch]$DisableNuGetAudit
)

# Builds the direct-download release: an unpackaged, self-contained x64 build as a
# portable zip plus an unsigned per-user Inno Setup installer, with SHA256SUMS.txt.
# Output: native\artifacts\installer\. The Store keeps the MSIX path (BuildStoreUpload.ps1).

$ErrorActionPreference = "Stop"

$nativeRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "PackageManifest.ps1")

Push-Location $nativeRoot
try {
    if (-not $Version) {
        $Version = ([version](Get-WallerPackageIdentity).Version).ToString(3)
    }

    $outDir = Join-Path $nativeRoot "artifacts\installer"
    $stageDir = Join-Path $outDir "stage"
    if (Test-Path -LiteralPath $stageDir) {
        Remove-Item -LiteralPath $stageDir -Recurse -Force
    }

    $publishArgs = @(
        "publish", ".\Waller.Native.App\Waller.Native.App.csproj",
        "-c", "Release",
        "-r", "win-x64",
        "-p:Platform=x64",
        "-p:WallerUnpackaged=true",
        "-p:Version=$Version",
        # Keep local symbol paths out of the distributed assemblies.
        "-p:DebugType=None",
        "-p:PublishReadyToRun=false",
        "-o", $stageDir
    )
    if ($DisableNuGetAudit) { $publishArgs += "-p:NuGetAudit=false" }

    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) { throw "Unpackaged publish failed with exit code $LASTEXITCODE." }

    Get-ChildItem -LiteralPath $stageDir -Filter *.pdb -Recurse | Remove-Item -Force
    Copy-Item -LiteralPath (Join-Path $nativeRoot "..\LICENSE") -Destination (Join-Path $stageDir "LICENSE.txt")

    $zipPath = Join-Path $outDir "Waller-$Version-portable-x64.zip"
    if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
    Compress-Archive -Path (Join-Path $stageDir "*") -DestinationPath $zipPath -CompressionLevel Optimal
    $assets = @($zipPath)

    if (-not $SkipInstaller) {
        $iscc = @(
            (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
            (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
            (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
        ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
        if (-not $iscc) { throw "Inno Setup 6 (ISCC.exe) was not found. Install it or pass -SkipInstaller." }

        & $iscc "/DVersion=$Version" "/DStageDir=$stageDir" "/DOutDir=$outDir" (Join-Path $nativeRoot "installer\waller.iss")
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE." }
        $assets += Join-Path $outDir "Waller-$Version-Setup-x64.exe"
    }

    $sums = $assets | ForEach-Object {
        "{0}  {1}" -f (Get-FileHash -Algorithm SHA256 -LiteralPath $_).Hash.ToLowerInvariant(), (Split-Path -Leaf $_)
    }
    Set-Content -LiteralPath (Join-Path $outDir "SHA256SUMS.txt") -Value $sums

    Write-Host ""
    Write-Host "DIRECT-DOWNLOAD RELEASE BUILT: $outDir" -ForegroundColor Green
    $sums | ForEach-Object { Write-Host "  $_" }
}
finally {
    Pop-Location
}
