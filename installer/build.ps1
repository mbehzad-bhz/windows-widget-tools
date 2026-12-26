# Builds dist\WorldClockSetup.exe. Needs the .NET 10 SDK and Inno Setup 6.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'src\WorldClock\WorldClock.csproj'
$app = Join-Path $root 'dist\app'

$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 was not found. Install it with: winget install JRSoftware.InnoSetup' }

if (Test-Path $app) { Remove-Item $app -Recurse -Force }
# Self-contained, so the widget also runs on computers without .NET.
& "$env:ProgramFiles\dotnet\dotnet.exe" publish $project -c Release -r win-x64 --self-contained -o $app --nologo -v q -p:DebugType=none
if ($LASTEXITCODE) { throw 'The build failed.' }

$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version
& $iscc /Qp "/DSourceDir=$app" "/DOutputDir=$root\dist" "/DAppVersion=$version" (Join-Path $PSScriptRoot 'WorldClock.iss')
if ($LASTEXITCODE) { throw 'The installer could not be built.' }
Get-Item (Join-Path $root 'dist\WorldClockSetup.exe')
