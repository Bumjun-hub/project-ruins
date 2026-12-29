#requires -Version 7.2
[CmdletBinding()]
param([string]$Project = (Split-Path -Parent $PSScriptRoot),
    [ValidateSet('EP01','EP02')][string]$Episode = 'EP01')

$ErrorActionPreference = 'Stop'
$builds = (Resolve-Path -LiteralPath (Join-Path $Project 'Builds')).Path
$player = Join-Path $builds "$Episode-Windows"
$guide = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "../docs/$Episode-Windows.txt")).Path
$name = "ProjectRuins-$Episode-Windows-x64"
$archive = Join-Path $builds "$name.zip"
$partial = "$archive.partial"
foreach ($path in @($archive, $partial, "$archive.sha256")) {
    if (Test-Path -LiteralPath $path) { throw "Output already exists: $path" }
}
foreach ($file in 'ProjectRuins.exe','UnityPlayer.dll','ProjectRuins_Data/data.unity3d',
    'ProjectRuins_Data/Managed/ProjectRuins.Runtime.dll',
    'ProjectRuins_Data/Managed/ProjectRuins.Simulation.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $player $file) -PathType Leaf)) { throw "Missing $file" }
}

# Only take player files from the fresh standalone build. Exclude Unity's backup directory.
$zip = [IO.Compression.ZipFile]::Open($partial, [IO.Compression.ZipArchiveMode]::Create)
try {
    function Add-PlayerFile([string]$Path, [string]$Entry) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $Path, "$name/$Entry",
            [IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
    Add-PlayerFile $guide 'README.txt'
    foreach ($item in Get-ChildItem -LiteralPath $player -Force) {
        if ($item.Name -like '*BackUpThisFolder_ButDontShipItWithYourGame*') { continue }
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Linked path: $item" }
        if ($item.PSIsContainer) {
            if ($item.Name -notin 'D3D12','MonoBleedingEdge','ProjectRuins_Data') { throw "Check directory: $item" }
            foreach ($file in Get-ChildItem -LiteralPath $item.FullName -Recurse -File -Force) {
                if ($file.Extension -in '.pdb','.mdb','.log') { continue }
                $relative = [IO.Path]::GetRelativePath($player, $file.FullName).Replace('\','/')
                Add-PlayerFile $file.FullName $relative
            }
        } elseif ($item.Name -in 'ProjectRuins.exe','UnityCrashHandler64.exe' -or $item.Extension -eq '.dll') {
            Add-PlayerFile $item.FullName $item.Name
        }
    }
} finally {
    $zip.Dispose()
}
[IO.File]::Move($partial, $archive)
$digest = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
Set-Content -LiteralPath "$archive.sha256" -Encoding ascii -Value "$digest  $name.zip"
Get-Item -LiteralPath $archive | Select-Object FullName,Length
