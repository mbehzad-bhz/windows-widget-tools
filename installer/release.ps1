# Publishes the version in WorldClock.csproj as a GitHub release. Installed widgets then offer it as an update.
# Before running: raise <Version>, commit and push. Needs the GitHub CLI, signed in.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Set-Location $root

$version = "$(([xml](Get-Content 'src\WorldClock\WorldClock.csproj')).Project.PropertyGroup.Version)".Trim()
$tag = "v$version"

git fetch --quiet --tags origin
if (git status --porcelain) { throw 'There are uncommitted changes.' }
$commit = git rev-parse HEAD
if ($commit -ne (git rev-parse origin/main)) { throw 'This commit is not the one on origin/main. Push first.' }
if (git tag --list $tag) { throw "$tag is already released. Raise <Version> in WorldClock.csproj." }

& "$env:ProgramFiles\dotnet\dotnet.exe" test WorldClock.slnx --nologo -v q
if ($LASTEXITCODE) { throw 'The tests failed.' }
& (Join-Path $PSScriptRoot 'build.ps1')

gh release create $tag 'dist\WorldClockSetup.exe' --target $commit --title "Desk Tools Widgets $version" --generate-notes --latest
if ($LASTEXITCODE) { throw 'The release could not be created.' }
