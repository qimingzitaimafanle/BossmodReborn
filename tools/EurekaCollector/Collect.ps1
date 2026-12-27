[CmdletBinding()]
param(
    [ValidateSet('Anemos','Pagos','Pyros','Hydatos','all')]
    [string]$Island = 'Pyros',
    [string]$DataRoot,
    [string]$ReplayFolder,
    [string]$Sqpack = $env:FFXIV_SQPACK,
    [string]$BmrDir = (Join-Path $env:APPDATA 'XIVLauncher\installedPlugins\BossModReborn\7.5.8.21'),
    [string]$DalamudDir = (Join-Path $env:APPDATA 'XIVLauncher\addon\Hooks\dev'),
    [ValidateRange(0, 1000000)][int]$Latest = 0,
    [uint32]$Fate = 0,
    [switch]$VerifyOnly
)
$ErrorActionPreference = 'Stop'
if (-not $DataRoot) { $DataRoot = Join-Path $PSScriptRoot '..\..\..\EurekaNM-Data' }
$DataRoot = (Resolve-Path -LiteralPath $DataRoot).Path
$root = git -C $DataRoot rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0 -or (Resolve-Path -LiteralPath $root).Path -ne $DataRoot) {
    throw 'DataRoot must be the root of the separate private checkout.'
}
foreach ($mode in @('fetch','push')) {
    $remote = if ($mode -eq 'fetch') { git -C $DataRoot remote get-url origin } else { git -C $DataRoot remote get-url --push --all origin }
    if ($LASTEXITCODE -ne 0 -or @($remote).Count -ne 1 -or
        $remote -notmatch '^(https://github\.com/|git@github\.com:|ssh://git@github\.com/)qimingzitaimafanle/EurekaNM-Data(\.git)?/?$') {
        throw 'Expected origin to be qimingzitaimafanle/EurekaNM-Data. Check repository and visibility.'
    }
}
if (-not $Sqpack) {
    $candidates = @(Get-Process -Name ffxiv_dx11 -ErrorAction SilentlyContinue |
        Where-Object { $_.Path } |
        ForEach-Object { Join-Path (Split-Path -Parent $_.Path) 'sqpack' } |
        Sort-Object -Unique)
    if ($candidates.Count -ne 1) { throw 'Specify -Sqpack with the path to game\sqpack.' }
    $Sqpack = $candidates[0]
}
foreach ($file in @((Join-Path $BmrDir 'BossModReborn.dll'),(Join-Path $DalamudDir 'Lumina.Excel.dll'),(Join-Path $Sqpack 'ffxiv'))) {
    if (-not (Test-Path -LiteralPath $file)) { throw "Missing required file or directory $file" }
}
$project = Join-Path $PSScriptRoot 'EurekaCollector.csproj'
$exe = Join-Path $PSScriptRoot 'bin\Release\net10.0-windows10.0.26100.0\EurekaCollector.dll'
$oldHome = $env:DALAMUD_HOME
try {
    $env:DALAMUD_HOME = (Resolve-Path -LiteralPath $DalamudDir).Path
    $bmr = (Resolve-Path -LiteralPath $BmrDir).Path
    dotnet build $project -c Release --nologo -v:q -p:NuGetAudit=false "-p:BmrDir=$bmr" "-p:DalamudDir=$env:DALAMUD_HOME"
    if ($LASTEXITCODE -ne 0) { throw 'Collector build failed.' }
    $common = @('--island',$Island,'--sqpack',(Resolve-Path -LiteralPath $Sqpack).Path)
    if ($Fate) { $common += @('--fate',$Fate) }
    if (-not $VerifyOnly) {
        $scan = @('--out',$DataRoot)
        if ($ReplayFolder) { $scan += @('--input',(Resolve-Path -LiteralPath $ReplayFolder).Path) }
        if ($Latest) { $scan += @('--latest',$Latest) }
        dotnet $exe @common @scan
        if ($LASTEXITCODE -ne 0) { throw 'Collection failed. Inspect errors before publishing.' }
    }
    dotnet $exe @common --verify $DataRoot
    if ($LASTEXITCODE -ne 0) { throw 'No verified samples or verification failed.' }
    git -C $DataRoot status --short -- samples
}
finally {
    $env:DALAMUD_HOME = $oldHome
}
