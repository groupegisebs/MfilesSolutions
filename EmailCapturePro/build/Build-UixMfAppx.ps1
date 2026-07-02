param(
    [string]$UixSourcePath = (Join-Path $PSScriptRoot "..\UIX"),
    [string]$OutputPath = (Join-Path $PSScriptRoot "..\UIX\EmailCapturePro.UIX.mfappx")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $UixSourcePath)) {
    throw "Dossier UIX introuvable: $UixSourcePath"
}

$tempZip = [System.IO.Path]::ChangeExtension($OutputPath, ".zip")
if (Test-Path $tempZip) { Remove-Item $tempZip -Force }
if (Test-Path $OutputPath) { Remove-Item $OutputPath -Force }

$files = @(
    "appdef.xml",
    "main.js",
    "dashboards\admin.html",
    "dashboards\admin.js",
    "dashboards\admin.css",
    "dashboards\icon.svg"
)

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($tempZip, [System.IO.Compression.ZipArchiveMode]::Create)

try {
    foreach ($relativePath in $files) {
        $fullPath = Join-Path $UixSourcePath $relativePath
        if (-not (Test-Path $fullPath)) {
            throw "Fichier UIX manquant: $fullPath"
        }

        $entryName = $relativePath.Replace("\", "/")
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $fullPath, $entryName) | Out-Null
    }
}
finally {
    $zip.Dispose()
}

Move-Item $tempZip $OutputPath -Force
Write-Host "MFAppX généré: $OutputPath"

# Copie vers le dossier de sortie VAF si présent
$vafOutput = Join-Path $PSScriptRoot "..\src\EmailCapturePro.VAF\bin\Debug\EmailCapturePro.UIX.mfappx"
$vafDir = Split-Path $vafOutput -Parent
if (Test-Path $vafDir) {
    Copy-Item $OutputPath $vafOutput -Force
    Write-Host "Copié vers: $vafOutput"
}
