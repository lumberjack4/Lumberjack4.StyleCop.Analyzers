<#
.SYNOPSIS
Packs an unreleased build of Lumberjack4.StyleCop.Analyzers into a local folder, to try it in another repository
without publishing a release.

.DESCRIPTION
Builds the package in Release with a pre-release version such as 0.1.0-dev.3, and writes it to your local packages
folder: the one named by -Output, or else by the LOCAL_PACKAGES_PATH environment variable. The folder isn't written in
this repository, so no machine's paths are committed. Nothing is published, and no tag or version in the
repository changes.

The version is the next patch after <Version> in Directory.Build.props (or <Version> itself, without its label, when
it's a pre-release such as 0.1.0-beta.1), plus "-dev.N", where N is one more than the highest dev build of that version
already in the folder. Every pack gets a new version on purpose: NuGet caches a
package by its version forever, so a rebuilt package with an old version would never be picked up.

Once per machine, set LOCAL_PACKAGES_PATH to the folder as a user environment variable, then open a new terminal.

To use the package in another repository:
  1. Add the folder as a package source, once per machine (a user-level setting, so no repository changes):
       dotnet nuget add source $env:LOCAL_PACKAGES_PATH --name local-packages
  2. Reference the version this script prints, or float to the newest dev build of it:
       <PackageReference Include="Lumberjack4.StyleCop.Analyzers" Version="0.1.0-dev.*" PrivateAssets="all" />
  3. Restart Visual Studio, which keeps analyzers loaded until it closes.

.PARAMETER BaseVersion
The version the dev builds lead up to, e.g. 0.2.0 for a release that adds rules. Defaults to the next patch after
<Version> in Directory.Build.props, or to <Version> without its label when it's a pre-release.

.PARAMETER Output
The local packages folder, created if it doesn't exist. Defaults to the LOCAL_PACKAGES_PATH environment variable.

.EXAMPLE
./scripts/pack-local.ps1

.EXAMPLE
./scripts/pack-local.ps1 -BaseVersion 0.2.0
#>
[CmdletBinding()]
param(
    [string] $BaseVersion,
    [string] $Output = $env:LOCAL_PACKAGES_PATH
)

$ErrorActionPreference = 'Stop'
$repositoryRoot        = Split-Path -Parent $PSScriptRoot
$packageId             = 'Lumberjack4.StyleCop.Analyzers'

# The folder comes from the machine, never from the repository, so no one's paths are committed.
if (-not $Output)
{
    throw 'No local packages folder: set the LOCAL_PACKAGES_PATH user environment variable to one (then open a new terminal), or pass -Output.'
}

# The released version comes from Directory.Build.props, the one place the repository sets it.
if (-not $BaseVersion)
{
    [xml] $properties = Get-Content -Raw (Join-Path $repositoryRoot 'Directory.Build.props')
    $current          = [string] (@($properties.Project.PropertyGroup.Version) | Where-Object { $_ } | Select-Object -First 1)
    $core, $label     = $current -split '-', 2
    $released         = [version] $core

    # Dev builds sort after the release they follow and before the next one. After a pre-release, they lead up to the
    # same version, since "dev" sorts after "alpha" and "beta": 0.1.0-beta.1 < 0.1.0-dev.1 < 0.1.0. After a full
    # release, they lead up to the next patch: 0.2.0 < 0.2.1-dev.1 < 0.2.1.
    $BaseVersion = if ($label) { $core } else { '{0}.{1}.{2}' -f $released.Major, $released.Minor, ($released.Build + 1) }
}

# Number this build one past the highest dev build of the same version already in the folder.
New-Item -ItemType Directory -Force -Path $Output | Out-Null
$pattern = '^' + [regex]::Escape("$packageId.$BaseVersion-dev.") + '(\d+)\.nupkg$'
$highest = Get-ChildItem -Path $Output -Filter "$packageId.$BaseVersion-dev.*.nupkg" |
               ForEach-Object { if ($_.Name -match $pattern) { [int] $Matches[1] } } |
               Measure-Object -Maximum
$number  = if ($highest.Count -gt 0) { $highest.Maximum + 1 } else { 1 }
$version = "$BaseVersion-dev.$number"

Write-Host "Packing $packageId $version into $Output"
dotnet pack (Join-Path $repositoryRoot 'src\Lumberjack4.StyleCop.Analyzers.Package') --configuration Release --output $Output "-p:Version=$version" --nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet pack failed with exit code $LASTEXITCODE." }

# Remind the user of the one-time source setup if this folder isn't a NuGet source yet.
$sources = dotnet nuget list source --format short
if (-not ($sources | Where-Object { $_.TrimEnd('\') -like "*$($Output.TrimEnd('\'))" }))
{
    Write-Host ''
    Write-Host 'The folder is not a NuGet source yet. Add it once with:'
    Write-Host "  dotnet nuget add source $Output --name local-packages"
}

Write-Host ''
Write-Host 'Reference it with:'
Write-Host "  <PackageReference Include=""$packageId"" Version=""$version"" PrivateAssets=""all"" />"
Write-Host "or follow the newest dev build of $BaseVersion with Version=""$BaseVersion-dev.*"". Restart Visual Studio afterwards."
