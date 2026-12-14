param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Platform = 'Any CPU',
    [string]$SolutionPath = 'src\WinMemoryCleaner.sln',
    [string]$TestAdapterPath = 'src\packages\NUnitTestAdapter.2.1.1\tools',
    [string]$ResultsDirectory = 'TestResults',
    [string]$TrxFileName = 'TestResults.trx',
    [switch]$SkipRestore,
    [switch]$SkipTests,
    [switch]$DisableSharedCompilation
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Resolve-ToolPath {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ExecutableName,
        [Parameter(Mandatory = $true)]
        [string]$VsWherePattern
    )

    $cmd = Get-Command $ExecutableName -ErrorAction SilentlyContinue
    if ($null -ne $cmd -and -not [string]::IsNullOrWhiteSpace($cmd.Source) -and (Test-Path -LiteralPath $cmd.Source)) {
        return $cmd.Source
    }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere) {
        $found = @(& $vswhere -latest -products * -find $VsWherePattern | Select-Object -First 1)
        if ($found.Count -gt 0 -and -not [string]::IsNullOrWhiteSpace($found[0]) -and (Test-Path -LiteralPath $found[0])) {
            return $found[0]
        }
    }

    return $null
}

if (-not (Test-Path -LiteralPath $SolutionPath)) {
    throw "Solution file not found: $SolutionPath"
}

if (-not $SkipRestore) {
    $nugetCmd = Get-Command nuget -ErrorAction SilentlyContinue
    if ($null -eq $nugetCmd) {
        throw 'nuget.exe not found in PATH.'
    }

    Write-Host "Restoring NuGet packages for $SolutionPath..."
    & $nugetCmd.Source restore $SolutionPath
    if ($LASTEXITCODE -ne 0) {
        throw "NuGet restore failed with exit code $LASTEXITCODE."
    }
}

$msbuildPath = Resolve-ToolPath -ExecutableName 'msbuild.exe' -VsWherePattern 'MSBuild\**\Bin\MSBuild.exe'
if ([string]::IsNullOrWhiteSpace($msbuildPath)) {
    throw 'MSBuild.exe not found.'
}

$msbuildArgs = New-Object 'System.Collections.Generic.List[string]'
$msbuildArgs.Add($SolutionPath)
$msbuildArgs.Add('/m')
$msbuildArgs.Add("/p:Configuration=$Configuration")
$msbuildArgs.Add("/p:Platform=$Platform")
$msbuildArgs.Add('/p:CI=true')

if ($DisableSharedCompilation) {
    $msbuildArgs.Add('/p:UseSharedCompilation=false')
}

Write-Host "Building $SolutionPath ($Configuration|$Platform) with $msbuildPath..."
& $msbuildPath @msbuildArgs
if ($LASTEXITCODE -ne 0) {
    throw "MSBuild failed with exit code $LASTEXITCODE."
}

if ($SkipTests) {
    return
}

$testAssembly = Join-Path 'src\bin' (Join-Path $Configuration 'WinMemoryCleaner.exe')
if (-not (Test-Path -LiteralPath $testAssembly)) {
    throw "Test assembly not found: $testAssembly"
}

if (-not (Test-Path -LiteralPath $TestAdapterPath)) {
    throw "NUnitTestAdapter not found at $TestAdapterPath"
}

$vstestPath = Resolve-ToolPath -ExecutableName 'vstest.console.exe' -VsWherePattern '**\TestWindow\vstest.console.exe'
if ([string]::IsNullOrWhiteSpace($vstestPath)) {
    throw 'vstest.console.exe not found.'
}

Write-Host "Running unit tests on $testAssembly with $vstestPath..."
& $vstestPath $testAssembly "/TestAdapterPath:$TestAdapterPath" "/Logger:trx;LogFileName=$TrxFileName" "/ResultsDirectory:$ResultsDirectory"
if ($LASTEXITCODE -ne 0) {
    throw "Unit tests failed with exit code $LASTEXITCODE."
}
