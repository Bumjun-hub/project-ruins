#requires -Version 7.2
[CmdletBinding()]
param([string]$Project = (Split-Path -Parent $PSScriptRoot))

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $Project).Path
$archive = Join-Path $root 'Builds/ProjectRuins-EP01-Windows-x64.zip'
$expected = (Get-Content -LiteralPath "$archive.sha256" -TotalCount 1).Split(' ')[0]
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) { throw 'ZIP hash mismatch' }

$run = [guid]::NewGuid().ToString('N')
$clean = Join-Path $root 'Builds/EP01 Play'
if (Test-Path -LiteralPath $clean) { $clean = Join-Path $root "Builds/Check $run" }
if (Test-Path -LiteralPath $clean) { throw 'Expected an empty destination' }
[IO.Compression.ZipFile]::ExtractToDirectory($archive, $clean)
$folder = Join-Path $clean 'ProjectRuins-EP01-Windows-x64'
$exe = Join-Path $folder 'ProjectRuins.exe'
$logs = New-Item -ItemType Directory -Path (Join-Path $root 'Logs') -Force
Write-Output "Extracted to $folder"
foreach ($attempt in 1,2) {
    $log = Join-Path $logs.FullName "EP01-$run-$attempt.log"
    $player = Start-Process -FilePath $exe -WorkingDirectory $folder -WindowStyle Hidden -PassThru `
        -ArgumentList "-batchmode -ruinsCheck -logFile `"$log`""
    if (!$player.WaitForExit(120000)) { throw "Timeout. Check PID $($player.Id) and $log" }
    $lines = Get-Content -LiteralPath $log
    $result = $lines -match '^\[EP01\] '
    $result
    if ($player.ExitCode -ne 0 -or !($result -match '^\[EP01\] PASS ') -or
        ($lines -match 'Exception:|Shader error|MissingReference|Missing or invalid EP01/')) {
        throw "Player check $attempt failed. See $log"
    }
    $signature = $result -match '^\[EP01\] seed='
    if ($signature.Count -ne 1) { throw "Missing scene signature. See $log" }
    if ($attempt -eq 1) { $first = $signature[0] }
    elseif ($first -ne $signature[0]) { throw "Scene signature changed on relaunch. See $log" }
}
