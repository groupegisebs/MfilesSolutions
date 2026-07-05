param(
    [string]$VaultName,
    [string]$VaultGuid,

    [string]$BuildConfiguration = "Debug",
    [string]$ProjectPath = (Join-Path $PSScriptRoot "..\src\EmailCapturePro.VAF\EmailCapturePro.VAF.csproj"),
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

function Resolve-VaultNameFromGuid {
    param([string]$Guid)

    $normalized = $Guid.Trim().Trim("{}").ToUpperInvariant()
    if ([string]::IsNullOrWhiteSpace($normalized)) {
        return $null
    }

    $registryRoots = @(
        "HKCU:\Software\M-Files\Common\Connections",
        "HKCU:\Software\M-Files\Common\Vaults",
        "HKLM:\Software\M-Files\Common\Connections",
        "HKLM:\Software\WOW6432Node\M-Files\Common\Connections"
    )

    foreach ($root in $registryRoots) {
        if (-not (Test-Path $root)) { continue }

        Get-ChildItem $root -ErrorAction SilentlyContinue | ForEach-Object {
            $props = Get-ItemProperty $_.PSPath -ErrorAction SilentlyContinue
            if (-not $props) { return }

            foreach ($name in $props.PSObject.Properties.Name) {
                if ($name -in @("PSPath", "PSParentPath", "PSChildName", "PSDrive", "PSProvider")) { continue }
                $value = [string]$props.$name
                if ($value -and $value.ToUpperInvariant().Contains($normalized)) {
                    if ($props.VaultName) { return [string]$props.VaultName }
                    if ($props.Name) { return [string]$props.Name }
                    return $_.PSChildName
                }
            }

            $guidValue = [string]$props.VaultGUID
            if ($guidValue -and $guidValue.ToUpperInvariant().Trim("{}") -eq $normalized) {
                if ($props.VaultName) { return [string]$props.VaultName }
                if ($props.Name) { return [string]$props.Name }
                return $_.PSChildName
            }
        }
    }

    return $null
}

if (-not $VaultName -and $VaultGuid) {
    $VaultName = Resolve-VaultNameFromGuid -Guid $VaultGuid
    if ($VaultName) {
        Write-Host "Nom de coffre resolu depuis le GUID: $VaultName"
    }
}

if (-not $SkipBuild) {
    Write-Host "Build Email Capture Pro VAF ($BuildConfiguration)..."
    dotnet build $ProjectPath -c $BuildConfiguration

    $buildScript = Join-Path $PSScriptRoot "Build-UixMfAppx.ps1"
    & $buildScript -BuildConfiguration $BuildConfiguration
}

$outputDir = Join-Path (Split-Path $ProjectPath -Parent) "bin\$BuildConfiguration"
$packageName = "EmailCapturePro.VAF.mfappx"
$mfappxPath = Join-Path $outputDir $packageName
$tempMfappx = Join-Path $env:TEMP ("ecp-vaf-" + [Guid]::NewGuid().ToString("N") + ".mfappx")

if (-not (Test-Path $outputDir)) {
    throw "Dossier de build introuvable: $outputDir"
}

$files = Get-ChildItem $outputDir -File | Where-Object { $_.Name -ne $packageName }
if ($files.Count -eq 0) {
    throw "Aucun artefact a empaqueter dans: $outputDir"
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($tempMfappx, [System.IO.Compression.ZipArchiveMode]::Create)

try {
    foreach ($file in $files) {
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $file.Name) | Out-Null
    }
}
finally {
    $zip.Dispose()
}

if (Test-Path $mfappxPath) {
    Remove-Item $mfappxPath -Force
}

Move-Item $tempMfappx $mfappxPath -Force
Write-Host "Package serveur: $mfappxPath"
Write-Host ""
Write-Host "Application serveur (VAF) GUID: 7c85558a-05b3-45a2-84c4-6cacfec14971"
Write-Host "Application cliente (UIX) GUID: 66760f58-1257-45b6-a597-d1ff57b1efa0"
if ($VaultGuid) {
    Write-Host "Coffre cible GUID: $VaultGuid"
}
Write-Host ""

$installer = Get-ChildItem -Path "${env:ProgramFiles(x86)}\M-Files\","${env:ProgramFiles}\M-Files\" -Recurse -Filter "MFVaultApplicationInstaller.exe" -ErrorAction SilentlyContinue | Select-Object -First 1

if ($installer -and $VaultName) {
    Write-Host "Installation dans le coffre '$VaultName'..."
    Start-Process -FilePath $installer.FullName -ArgumentList "`"$VaultName`"" -WorkingDirectory $outputDir -Wait
}
else {
    if (-not $VaultName) {
        Write-Host "Nom de coffre introuvable. Utilisez M-Files Admin avec le GUID du coffre."
    }
    Write-Host ""
    Write-Host "Installation manuelle (M-Files Admin):"
    Write-Host "  1. Ouvrir M-Files Admin et se connecter au coffre"
    if ($VaultGuid) {
        Write-Host "     Vault unique ID: $VaultGuid"
    }
    Write-Host "  2. Applications -> Install (PAS Client Applications)"
    Write-Host "  3. Selectionner le DOSSIER (pas le .mfappx UIX seul):"
    Write-Host "     $outputDir"
    Write-Host "  4. Verifier que 'Email Capture Pro' (serveur) apparait"
    Write-Host "  5. L'UIX enfant s'installe automatiquement au demarrage"
    Write-Host ""
    Write-Host "IMPORTANT: n'installez pas uniquement EmailCapturePro.UIX.mfappx sans l'app serveur."
}
