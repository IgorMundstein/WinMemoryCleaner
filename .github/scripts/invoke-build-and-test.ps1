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

function Assert-ShippedExe {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path
    )

    Write-Host "Checking $Path for test code and unlisted native calls..."

    # PowerShell 7 cannot load an exe only to inspect it, so Windows PowerShell does it
    $report = @(& powershell.exe -NoProfile -Command {
        param([string]$FullPath)

        $ErrorActionPreference = 'Stop'
        [AppDomain]::CurrentDomain.add_ReflectionOnlyAssemblyResolve({
            param($source, $request)
            [Reflection.Assembly]::ReflectionOnlyLoad($request.Name)
        })

        $assembly = [Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($FullPath))

        foreach ($reference in $assembly.GetReferencedAssemblies()) {
            "reference $($reference.Name)"
        }

        foreach ($type in $assembly.GetTypes()) {
            "type $($type.FullName)"

            foreach ($method in $type.GetMethods([Reflection.BindingFlags]'DeclaredOnly, Instance, NonPublic, Public, Static')) {
                if ($method.Attributes -band [Reflection.MethodAttributes]::PinvokeImpl) {
                    $import = $method.GetCustomAttributesData() | Where-Object { $_.AttributeType.Name -eq 'DllImportAttribute' }
                    $entryPoint = $import.NamedArguments | Where-Object { $_.MemberName -eq 'EntryPoint' }
                    "native $($import.ConstructorArguments[0].Value -replace '\.dll$', '')!$($entryPoint.TypedValue.Value)"
                }
            }
        }
    } -args (Resolve-Path -LiteralPath $Path).Path)

    # WMC cannot work without native calls, so a report without them means that the inspection failed
    $nativeCalls = @($report -like 'native *')
    if ($LASTEXITCODE -ne 0 -or $nativeCalls.Count -eq 0) {
        throw "Could not inspect $Path."
    }

    $allowed = foreach ($line in Get-Content -LiteralPath '.agents\security-allowlist.md' -Encoding UTF8) {
        if ($line -cmatch '^\|\s*native\s*\|\s*`([^`]+)`\s*\|\s*(?:Allowed|Remove in Track 1)\b') {
            "native $($Matches[1])"
        }
    }

    $problems = @($report -match '^(?:reference nunit|type WinMemoryCleaner\.Test\.)') + @($nativeCalls | Where-Object { $allowed -notcontains $_ })
    if ($problems.Count -gt 0) {
        # The names can come from a pull request, so a line break in them must not start a workflow command
        $problems | ForEach-Object { Write-Host "  $($_ -replace '[^\x20-\x7E]', '?')" }
        throw "$Path must not ship: it has test code or a native call that .agents\security-allowlist.md does not allow ($($problems.Count) problem(s) above)."
    }

    Write-Host "$Path has no test code, and its $($nativeCalls.Count) native calls are listed."
}

function Invoke-Build {
    param(
        [Parameter(Mandatory = $true)]
        [string]$BuildConfiguration
    )

    $msbuildArgs = @($SolutionPath, '/m', "/p:Configuration=$BuildConfiguration", "/p:Platform=$Platform", '/p:CI=true')
    if ($DisableSharedCompilation) {
        $msbuildArgs += '/p:UseSharedCompilation=false'
    }

    Write-Host "Building $SolutionPath ($BuildConfiguration|$Platform) with $msbuildPath..."
    & $msbuildPath @msbuildArgs
    if ($LASTEXITCODE -ne 0) {
        throw "MSBuild failed with exit code $LASTEXITCODE."
    }
}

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

if (-not $SkipTests) {
    Invoke-Build -BuildConfiguration 'Test'

    $testAssembly = 'src\bin\Test\WinMemoryCleaner.exe'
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

    $trxPath = Join-Path $ResultsDirectory $TrxFileName
    if (Test-Path -LiteralPath $trxPath) {
        Remove-Item -LiteralPath $trxPath
    }

    Write-Host "Running unit tests on $testAssembly with $vstestPath..."
    & $vstestPath $testAssembly "/TestAdapterPath:$TestAdapterPath" "/Logger:trx;LogFileName=$TrxFileName" "/ResultsDirectory:$ResultsDirectory"
    if ($LASTEXITCODE -ne 0) {
        throw "Unit tests failed with exit code $LASTEXITCODE."
    }

    # The tests run inside vstest.console.exe, so its exit code is 0 if a test calls Environment.Exit(0). Only a complete run writes the results
    if (-not (Test-Path -LiteralPath $trxPath)) {
        throw 'The test run ended early, so there are no results.'
    }

    $summary = ([xml](Get-Content -LiteralPath $trxPath -Raw -Encoding UTF8)).TestRun.ResultSummary
    if ($summary.outcome -ne 'Completed' -or [int]$summary.Counters.passed -eq 0) {
        throw "The test run is not complete: outcome $($summary.outcome), $($summary.Counters.passed) test(s) passed."
    }
}

Invoke-Build -BuildConfiguration $Configuration
Assert-ShippedExe -Path (Join-Path 'src\bin' (Join-Path $Configuration 'WinMemoryCleaner.exe'))
