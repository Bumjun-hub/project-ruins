#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Folder,
    [string]$Reference,
    [ValidateSet('EP01','EP02')][string]$Episode = 'EP01'
)

# Validate the two episode edits, not arbitrary user recordings. Times and sample offsets are zero-based.
$ErrorActionPreference = 'Stop'
function Read-Frames([string]$file) {
    $header = Get-Content -LiteralPath $file -TotalCount 1
    if ($header -notmatch ',seed=1707,heat=0[.]5,humidity=0[.]5,rain=0[.]5,wind=0[.]5,' -or
        $header -notmatch ',fps=30$') { throw "Unexpected capture settings in $file" }
    Get-Content -LiteralPath $file | Select-Object -Skip 1 | ConvertFrom-Csv
}
function Assert-Pose($a, $b, [string]$label) {
    foreach ($field in 'x','y','z','qx','qy','qz','qw','fov','year') {
        if (![double]::IsFinite([double]$a.$field) -or
            [Math]::Abs([double]$a.$field - [double]$b.$field) -gt .00001) {
            throw "$label has a different $field"
        }
    }
}

$wide = if ($Episode -eq 'EP01') { 'Portfolio' } else { 'Landscape' }
foreach ($name in $wide,'Vertical') {
    $dir = Join-Path $Folder $name
    $count = if ($name -eq $wide) { 900 } else { 450 }
    foreach ($file in 'timelapse.mp4','Year-0000.png','Year-1000.png') {
        if ((Get-Item -LiteralPath (Join-Path $dir $file)).Length -le 0) { throw "Empty $name/$file" }
    }
    if (Test-Path -LiteralPath "$dir/partial.mp4") { throw "Incomplete take in $dir" }
    $frames = @(Read-Frames "$dir/frames.csv")
    $cues = @(Import-Csv -LiteralPath "$dir/cues.csv")
    $regions = @(Import-Csv -LiteralPath "$dir/regions.csv")
    if ($frames.Count -ne $count -or $cues.Count -ne $count -or $regions.Count -ne $count) {
        throw "Invalid frame count in $dir"
    }
    if ([double]$frames[0].year -ne 0 -or [double]$frames[-1].year -ne 1000) { throw "$name endpoints" }
    $regionSeed = if ($Episode -eq 'EP01') { '1707' } else { '243072032' }
    $hits = 0
    for ($i = 0; $i -lt $count; $i++) {
        $f = $frames[$i]
        $c = $cues[$i]
        $r = $regions[$i]
        if ($f.frame -ne "$i" -or $c.frame -ne "$i" -or $r.frame -ne "$i" -or
            $c.sampleCount -ne '1600' -or [int]$c.firstSample -ne 1600*$i -or
            ![double]::IsFinite([double]$f.year) -or $r.year -ne $f.year -or $r.seed -ne $regionSeed -or $r.region -ne $Episode -or
            $f.rgbaHash -notmatch '^[a-f0-9]{32}$' -or ($i -gt 0 -and [double]$f.year -lt [double]$frames[$i-1].year)) {
            throw "Invalid $name frame $i"
        }
        if ($Episode -eq 'EP02' -and ($r.version -ne '3' -or $f.x -ne $r.localX -or $f.y -ne $r.localY -or
            $f.z -ne $r.localZ -or [double]$c.release -ne 0)) { throw "Unexpected garden cue or position at $i" }
        if ([double]$c.impact -gt 0) { $hits++ }
    }
    if (($Episode -eq 'EP01') -ne ($hits -gt 0) -or $frames[0].rgbaHash -eq $frames[-1].rgbaHash) { throw "$name has an invalid transition or contact" }
    $opening = $frames[0].PSObject.Copy()
    $opening.year = '1000'
    Assert-Pose $opening $frames[-1] "$name closing pose"
    if ($Reference) {
        $old = @(Read-Frames (Join-Path $Reference "$name/frames.csv"))
        if ($old.Count -ne $count) { throw "Invalid reference $name" }
        foreach ($i in 0,($count-1)) { Assert-Pose $frames[$i] $old[$i] "$name reference frame $i" }
    }
    [pscustomobject]@{
        Film = $name; Frames = $count; Unique = ($frames.rgbaHash | Sort-Object -Unique).Count
        Contacts = $hits; SamplesPerChannel = 1600*$count
    }
}
