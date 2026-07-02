param(
    [Parameter(Mandatory = $true)]
    [string]$VaultName,

    [string]$BuildConfiguration = "Debug",
    [string]$ProjectPath = (Join-Path $PSScriptRoot "..\src\EmailCapturePro.VAF\EmailCapturePro.VAF.csproj")
)

$ErrorActionPreference = "Stop"

Write-Host "Build Email Capture Pro VAF ($BuildConfiguration)..."
dotnet build $ProjectPath -c $BuildConfiguration

$buildScript = Join-Path $PSScriptRoot "Build-UixMfAppx.ps1"
& $buildScript

$outputDir = Join-Path (Split-Path $ProjectPath -Parent) "bin\$BuildConfiguration"
$mfappxPath = Join-Path $outputDir "EmailCapturePro.VAF.mfappx"

if (Test-Path $mfappxPath) { Remove-Item $mfappxPath -Force }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($mfappxPath, [System.IO.Compression.ZipArchiveMode]::Create)

try {
    Get-ChildItem $outputDir -File | ForEach-Object {
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $_.Name) | Out-Null
    }
}
finally {
    $zip.Dispose()
}

Write-Host "Package serveur: $mfappxPath"

$installer = Get-ChildItem -Path "${env:ProgramFiles(x86)}\M-Files\","${env:ProgramFiles}\M-Files\" -Recurse -Filter "MFVaultApplicationInstaller.exe" -ErrorAction SilentlyContinue | Select-Object -First 1

if ($installer) {
    Write-Host "Installation dans le coffre '$VaultName'..."
    Start-Process -FilePath $installer.FullName -ArgumentList "`"$VaultName`"" -WorkingDirectory $outputDir -Wait
}
else {
    Write-Host "MFVaultApplicationInstaller.exe introuvable. Installez manuellement le contenu de:"
    Write-Host $outputDir
}
