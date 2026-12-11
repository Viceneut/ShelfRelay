param(
    [string] $Zig = 'zig',
    [ValidateSet('win-x64', 'win-arm64')][string] $Runtime = 'win-x64',
    [Parameter(Mandatory)][string] $Destination,
    [switch] $Test
)

$ErrorActionPreference = 'Stop'
$Destination = [IO.Path]::GetFullPath($Destination)
$cache = Join-Path $PSScriptRoot 'obj'
New-Item -ItemType Directory -Path $Destination, $cache -Force | Out-Null
if (-not $env:ZIG_LOCAL_CACHE_DIR) { $env:ZIG_LOCAL_CACHE_DIR = Join-Path $cache 'zig-local' }
if (-not $env:ZIG_GLOBAL_CACHE_DIR) { $env:ZIG_GLOBAL_CACHE_DIR = Join-Path $cache 'zig-global' }

function Invoke-Zig([string[]] $Arguments) {
    & $Zig @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Zig failed ($LASTEXITCODE)." }
}

$target = if ($Runtime -eq 'win-x64') { 'x86_64-windows-gnu' } else { 'aarch64-windows-gnu' }
$res = Join-Path $cache 'launcher.res'
Push-Location $PSScriptRoot
try {
    Invoke-Zig @('rc', '/fo', $res, 'launcher.rc')
    $base = @('cc', '-target', $target, '-Oz', '-s', '-Wall', '-Wextra', '-Werror')
    $libs = @('-lole32', '-lshell32', '-luser32', '-ldwmapi')
    Invoke-Zig ($base + @('-municode', '-Wl,--subsystem,windows', 'launcher.c', $res) +
        $libs + @('-o', (Join-Path $Destination 'ShelfRelay.Launch.exe')))
    if ($Test) {
        $testExe = Join-Path $cache 'launcher-tests.exe'
        Invoke-Zig ($base + @('-Wno-unused-function', '-Wno-unused-variable', 'launcher_tests.c') + $libs + @('-o', $testExe))
        & $testExe
        if ($LASTEXITCODE -ne 0) { throw "Native launcher tests failed ($LASTEXITCODE)." }
    }
} finally {
    Pop-Location
}

