param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Read', 'Assert', 'StampInformational', 'Restore')]
    [string]$Action,
    [string]$AssemblyInfoPath = 'src/Properties/AssemblyInfo.cs',
    [string]$ExpectedVersion = '',
    [string]$InformationalVersion = '',
    [string]$GitHubOutputKey = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-AssemblyMajorMinorPatch {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path
    )

    if (-not (Test-Path -LiteralPath $Path)) {
        throw "AssemblyInfo file not found: $Path"
    }

    $content = [System.IO.File]::ReadAllText($Path, [System.Text.Encoding]::UTF8)
    $match = [System.Text.RegularExpressions.Regex]::Match($content, '\[assembly:\s*AssemblyVersion\("([0-9\.]+)"\)\]')
    if (-not $match.Success) {
        throw "Could not find AssemblyVersion in $Path"
    }

    $fullVersion = $match.Groups[1].Value
    $semverMatch = [System.Text.RegularExpressions.Regex]::Match($fullVersion, '^(\d+\.\d+\.\d+)')
    if (-not $semverMatch.Success) {
        throw "Could not parse Major.Minor.Patch from version '$fullVersion'"
    }

    return $semverMatch.Groups[1].Value
}

function Write-GitHubOutputValue {
    param(
        [string]$Key,
        [string]$Value
    )

    if (-not [string]::IsNullOrWhiteSpace($Key) -and -not [string]::IsNullOrWhiteSpace($env:GITHUB_OUTPUT)) {
        "$Key=$Value" | Out-File -FilePath $env:GITHUB_OUTPUT -Encoding utf8 -Append
    }
}

switch ($Action) {
    'Read' {
        $version = Get-AssemblyMajorMinorPatch -Path $AssemblyInfoPath
        Write-GitHubOutputValue -Key $GitHubOutputKey -Value $version
        Write-Output $version
    }
    'Assert' {
        if ([string]::IsNullOrWhiteSpace($ExpectedVersion)) {
            throw 'ExpectedVersion is required for Action Assert.'
        }

        $actualVersion = Get-AssemblyMajorMinorPatch -Path $AssemblyInfoPath
        if ($actualVersion -cne $ExpectedVersion.Trim()) {
            throw "Version mismatch: expected '$ExpectedVersion' but found '$actualVersion' in $AssemblyInfoPath."
        }

        Write-Host "AssemblyVersion matches expected version: $actualVersion"
    }
    'StampInformational' {
        if ([string]::IsNullOrWhiteSpace($InformationalVersion)) {
            throw 'InformationalVersion is required for Action StampInformational.'
        }

        $trimmed = $InformationalVersion.Trim()
        if ($trimmed -notmatch '^[0-9A-Za-z\.\-\+]+$') {
            throw "Invalid InformationalVersion: '$trimmed'"
        }

        if (-not (Test-Path -LiteralPath $AssemblyInfoPath)) {
            throw "AssemblyInfo file not found: $AssemblyInfoPath"
        }

        $content = [System.IO.File]::ReadAllText($AssemblyInfoPath, [System.Text.Encoding]::UTF8)
        $attrLine = "[assembly: AssemblyInformationalVersion(`"$trimmed`")]"
        $pattern = '\[assembly:\s*AssemblyInformationalVersion\(".*?"\)\]'

        if ([System.Text.RegularExpressions.Regex]::IsMatch($content, $pattern)) {
            $updated = [System.Text.RegularExpressions.Regex]::Replace($content, $pattern, $attrLine)
        } else {
            $updated = $content.TrimEnd("`r", "`n") + "`r`n" + $attrLine + "`r`n"
        }

        $utf8Bom = New-Object System.Text.UTF8Encoding($true)
        [System.IO.File]::WriteAllText($AssemblyInfoPath, $updated, $utf8Bom)
        Write-Host "Stamped AssemblyInformationalVersion='$trimmed' in $AssemblyInfoPath"
    }
    'Restore' {
        & git checkout -- $AssemblyInfoPath
        if ($LASTEXITCODE -ne 0) {
            throw "Failed to restore $AssemblyInfoPath via git checkout."
        }
        Write-Host "Restored $AssemblyInfoPath"
    }
}
