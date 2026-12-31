# Builds MonitorSwitch.exe with the C# compiler that Windows includes (.NET Framework 4.x).
#   powershell -ExecutionPolicy Bypass -File build.ps1          the app, in dist/MonitorSwitch.exe
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Test    also runs the tests and saves a picture of every window in dist/shots
param([switch]$Test, [string]$Zoom = '1')
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe was not found in $csc" }

$root = $PSScriptRoot
$out = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $out | Out-Null

function Build([string]$name, [string[]]$more) {
    & $csc /nologo /optimize+ /r:System.Web.Extensions.dll "/win32manifest:$root\src\app.manifest" "/win32icon:$root\src\MonitorSwitch.ico" "/out:$out\$name" @more "$root\src\*.cs"
    if ($LASTEXITCODE -ne 0) { throw "csc failed (code $LASTEXITCODE)" }
    Write-Host "OK: $out\$name"
}

Build 'MonitorSwitch.exe' @('/target:winexe')
if ($Test) {
    Build 'Tests.exe' @('/target:exe', '/main:Tests', "$root\tests\Tests.cs")
    & "$out\Tests.exe"
    if ($LASTEXITCODE -ne 0) { throw 'The tests failed' }
    Build 'Shots.exe' @('/target:exe', '/main:Shots', "$root\tests\Shots.cs")
    & "$out\Shots.exe" "$out\shots" $Zoom
    if ($LASTEXITCODE -ne 0) { throw 'A window could not be opened' }
}
