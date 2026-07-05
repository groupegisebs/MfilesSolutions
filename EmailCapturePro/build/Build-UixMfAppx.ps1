param(
    [string]$UixSourcePath = (Join-Path $PSScriptRoot "..\UIX"),
    [string]$OutputPath = (Join-Path $PSScriptRoot "..\UIX\EmailCapturePro.UIX.mfappx"),
    [string]$BuildConfiguration = "Debug"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $UixSourcePath)) {
    throw "Dossier UIX introuvable: $UixSourcePath"
}

$staging = Join-Path $env:TEMP ("ecp-uix-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $staging -Force | Out-Null

try {
    Copy-Item (Join-Path $UixSourcePath "appdef.xml") $staging
    Copy-Item (Join-Path $UixSourcePath "main.js") $staging
    New-Item -ItemType Directory -Path (Join-Path $staging "dashboards") -Force | Out-Null
    Copy-Item (Join-Path $UixSourcePath "dashboards\*") (Join-Path $staging "dashboards") -Recurse

    $tempZip = [System.IO.Path]::ChangeExtension($OutputPath, ".zip")
    if (Test-Path $tempZip) { Remove-Item $tempZip -Force }
    if (Test-Path $OutputPath) { Remove-Item $OutputPath -Force }

    Compress-Archive -Path (Join-Path $staging "*") -DestinationPath $tempZip -Force
    Move-Item $tempZip $OutputPath -Force
    Write-Host "MFAppX genere: $OutputPath"

    $vafOutput = Join-Path $PSScriptRoot "..\src\EmailCapturePro.VAF\bin\$BuildConfiguration\EmailCapturePro.UIX.mfappx"
    $vafDir = Split-Path $vafOutput -Parent
    if (Test-Path $vafDir) {
        Copy-Item $OutputPath $vafOutput -Force
        Write-Host "Copie vers: $vafOutput"
    }
    else {
        Write-Host "Dossier VAF absent (build requis): $vafDir"
    }
}
finally {
    if (Test-Path $staging) {
        Remove-Item $staging -Recurse -Force
    }
}
