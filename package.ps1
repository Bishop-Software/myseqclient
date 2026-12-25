<#
.SYNOPSIS
  Packages an already-built client into releases/myseq.client.<Version>.zip.
.EXAMPLE
  ./package.ps1 -Version 2.5.0 -BuildDir bin/Release
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $BuildDir
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# Managed dependencies are embedded in MySEQ.exe by Costura, so no DLLs ship.
# cfg/ and maps/ are loaded from the folder the exe runs in.
$files = [ordered]@{
    'MySEQ.exe'              = Join-Path $BuildDir 'MySEQ.exe'
    'MySEQ.exe.config'       = Join-Path $BuildDir 'MySEQ.exe.config'
    'ClientReleaseNotes.htm' = Join-Path $PSScriptRoot 'docs/ClientReleaseNotes.htm'
    'LICENSE.txt'            = Join-Path $PSScriptRoot 'LICENSE'
    'NOTICE.txt'             = Join-Path $PSScriptRoot 'NOTICE.txt'
    'licenses/WeifenLuo.WinFormsUI.Docking.txt' = Join-Path $PSScriptRoot 'licenses/WeifenLuo.WinFormsUI.Docking.txt'
    'mapconvert.vbs'         = Join-Path $PSScriptRoot 'tools/mapconvert.vbs'
    'maps/default.txt'       = Join-Path $PSScriptRoot 'maps/default.txt'
}
foreach ($name in 'BodyTypes.txt', 'Classes.txt', 'ConLevels.Ini', 'GroundItems.Ini', 'RGB.txt', 'Races.txt', 'Zones.ini') {
    $files["cfg/$name"] = Join-Path $PSScriptRoot "cfg/$name"
}

$missing = @($files.Values | Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) })
if ($missing) { throw "Missing release files: $($missing -join ', ')" }

$outDir = Join-Path $PSScriptRoot 'releases'
New-Item -ItemType Directory -Force $outDir | Out-Null
$zipPath = Join-Path $outDir "myseq.client.$Version.zip"

Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$stream = [IO.File]::Open($zipPath, [IO.FileMode]::Create)
$zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($entry in $files.GetEnumerator()) {
        $source = (Resolve-Path -LiteralPath $entry.Value).ProviderPath
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $source, $entry.Key)
    }
}
finally {
    $zip.Dispose()
    $stream.Dispose()
}

Write-Output $zipPath
