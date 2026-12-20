# Compila MonitorSwitch.exe con el compilador de C# que trae Windows (.NET Framework 4.x).
# Uso: powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "No encuentro csc.exe en $csc" }

$root = $PSScriptRoot
$out = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $out | Out-Null

& $csc /nologo /target:winexe /optimize+ `
    "/win32icon:$root\src\MonitorSwitch.ico" `
    "/win32manifest:$root\src\app.manifest" `
    /r:System.Web.Extensions.dll `
    "/out:$out\MonitorSwitch.exe" `
    "$root\src\MonitorSwitch.cs"
if ($LASTEXITCODE -ne 0) { throw "csc ha fallado (código $LASTEXITCODE)" }
Write-Host "OK: $out\MonitorSwitch.exe"
