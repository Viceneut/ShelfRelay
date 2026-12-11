param(
    [string] $Zig = 'zig',
    [string] $Dotnet = 'dotnet',
    [ValidateSet('win-x64', 'win-arm64')][string] $Runtime = 'win-x64',
    [string] $Destination = (Join-Path $PSScriptRoot 'publish'),
    [string] $NuGetConfig,
    [switch] $SkipRestore
)

$ErrorActionPreference = 'Stop'
$Destination = [IO.Path]::GetFullPath($Destination)
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
& "$PSScriptRoot/Launcher/Build-Launcher.ps1" -Zig $Zig -Runtime $Runtime -Destination $Destination

$project = Join-Path $PSScriptRoot 'UWPHook/UWPHook.csproj'
if (-not $SkipRestore) {
    $restore = @('restore', $project, '-r', $Runtime, '-p:NuGetAuditMode=all')
    if ($NuGetConfig) { $restore += @('--configfile', $NuGetConfig) }
    & $Dotnet @restore
    if ($LASTEXITCODE -ne 0) { throw "Package restore failed ($LASTEXITCODE)." }
}

& $Dotnet publish $project -c Release -r $Runtime --self-contained true --no-restore -p:IncludeNativeLibrariesForSelfExtract=true -o $Destination
if ($LASTEXITCODE -ne 0) { throw "ShelfRelay publish failed ($LASTEXITCODE)." }

foreach ($file in @('README.md', 'License.md')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $Destination
}
if (-not (Test-Path -LiteralPath (Join-Path $Destination 'ThirdPartyNotices'))) {
    New-Item -ItemType Directory -Path (Join-Path $Destination 'ThirdPartyNotices') | Out-Null
}
Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'ThirdPartyNotices') -File |
    Copy-Item -Destination (Join-Path $Destination 'ThirdPartyNotices') -Force

