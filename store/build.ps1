# Builds dist\store\WorldClock.msix for upload to Partner Center. Microsoft signs it after certification.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$dotnet = "$env:ProgramFiles\dotnet\dotnet.exe"
$project = Join-Path $root 'src\WorldClock\WorldClock.csproj'
$out = Join-Path $root 'dist\store'
$layout = Join-Path $out 'layout'
$package = Join-Path $out 'WorldClock.msix'

& $dotnet restore (Join-Path $PSScriptRoot 'tools\Tools.csproj') -v q
if ($LASTEXITCODE) { throw 'The packaging tools could not be fetched.' }
$packages = (& $dotnet nuget locals global-packages --list) -replace '^global-packages:\s*', ''
$tools = Get-ChildItem (Join-Path $packages 'microsoft.windows.sdk.buildtools\10.0.28000.3231\bin\*\x64') | Select-Object -Last 1

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
& $dotnet publish $project -c Release -r win-x64 --self-contained -o $layout --nologo -v q -p:DebugType=none
if ($LASTEXITCODE) { throw 'The build failed.' }
Copy-Item (Join-Path $PSScriptRoot 'Assets') $layout -Recurse

$identity = Get-Content (Join-Path $PSScriptRoot 'identity.json') -Raw | ConvertFrom-Json
$version = "$(([xml](Get-Content $project)).Project.PropertyGroup.Version)".Trim()
$values = @{ Version = "$version.0" } # The Store reserves the fourth part.
foreach ($field in 'Name', 'Publisher', 'PublisherDisplayName', 'DisplayName') { $values[$field] = $identity.$field }
$manifest = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'AppxManifest.xml'))
foreach ($key in $values.Keys) { $manifest = $manifest.Replace("{$key}", [Security.SecurityElement]::Escape($values[$key])) }
[IO.File]::WriteAllText((Join-Path $layout 'AppxManifest.xml'), $manifest)

# The index lets Windows pick the icon size that fits.
$icons = Join-Path $out 'icons'
New-Item -ItemType Directory $icons | Out-Null
Copy-Item (Join-Path $layout 'Assets'), (Join-Path $layout 'AppxManifest.xml') $icons -Recurse
$config = Join-Path $out 'priconfig.xml'
& "$($tools.FullName)\makepri.exe" createconfig /cf $config /dq en-US /o | Out-Null
if ($LASTEXITCODE) { throw 'makepri could not create its configuration.' }
& "$($tools.FullName)\makepri.exe" new /pr $icons /cf $config /of (Join-Path $layout 'resources.pri') /o | Out-Null
if ($LASTEXITCODE) { throw 'makepri could not index the icons.' }
& "$($tools.FullName)\makeappx.exe" pack /d $layout /p $package /o | Select-Object -Last 2
if ($LASTEXITCODE) { throw 'The package could not be built.' }

if ("$($identity.Name)$($identity.PublisherDisplayName)" -like '*REPLACE*') {
    Write-Warning 'identity.json still has placeholders, so Partner Center would refuse this package.'
}
Get-Item $package
