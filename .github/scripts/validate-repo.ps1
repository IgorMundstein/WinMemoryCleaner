param(
    [string]$RepositoryRoot = '.'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$issues = New-Object 'System.Collections.Generic.List[string]'

function Test-EditorConfigFile {
    param(
        [Parameter(Mandatory = $true)]
        [string]$FullPath,
        [Parameter(Mandatory = $true)]
        [string]$RelativePath
    )

    $bytes = [System.IO.File]::ReadAllBytes($FullPath)
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        $issues.Add("${RelativePath}: unexpected UTF-8 BOM")
    }

    $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    if (-not $text.EndsWith("`r`n")) {
        $issues.Add("${RelativePath}: missing final CRLF newline")
    }

    $withoutCrlf = $text -replace "`r`n", ''
    if ($withoutCrlf.Contains("`n") -or $withoutCrlf.Contains("`r")) {
        $issues.Add("${RelativePath}: non-CRLF line endings")
    }

    $lineNumber = 0
    foreach ($line in ($text -split "`r`n")) {
        $lineNumber++
        if ($line -match '[ \t]+$') {
            $issues.Add("${RelativePath}:${lineNumber}: trailing whitespace")
        }
    }
}

function Test-WorkflowYaml {
    param(
        [Parameter(Mandatory = $true)]
        [string]$FullPath,
        [Parameter(Mandatory = $true)]
        [string]$RelativePath
    )

    $lines = [System.IO.File]::ReadAllLines($FullPath, [System.Text.Encoding]::UTF8)
    if ($lines.Length -eq 0) {
        $issues.Add("${RelativePath}: workflow file is empty")
        return
    }

    $topKeys = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    $inBlockScalar = $false
    $blockIndent = -1

    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        $lineNo = $i + 1

        if ([string]::IsNullOrWhiteSpace($line)) {
            continue
        }

        $stripped = $line.TrimStart(' ')
        $indent = $line.Length - $stripped.Length

        if ($inBlockScalar) {
            if ($indent -gt $blockIndent) {
                continue
            }
            $inBlockScalar = $false
            $blockIndent = -1
        }

        if ($stripped.StartsWith('#')) {
            continue
        }

        if ($line -match "^ *\t") {
            $issues.Add("${RelativePath}:${lineNo}: tab character used in indentation")
            continue
        }

        if ($indent -eq 0 -and $stripped -match '^([A-Za-z0-9_-]+)\s*:') {
            $key = $Matches[1]
            if (-not $topKeys.Add($key)) {
                $issues.Add("${RelativePath}:${lineNo}: duplicate top-level key '$key'")
            }
        }

        if ($stripped -match ':\s*[|>][-+]?\s*$') {
            $inBlockScalar = $true
            $blockIndent = $indent
        }
    }

    foreach ($requiredKey in @('jobs', 'name', 'on')) {
        if (-not $topKeys.Contains($requiredKey)) {
            $issues.Add("${RelativePath}: missing required top-level key '$requiredKey'")
        }
    }
}

function Test-PowerShellSyntax {
    param(
        [Parameter(Mandatory = $true)]
        [string]$FullPath,
        [Parameter(Mandatory = $true)]
        [string]$RelativePath
    )

    $tokens = $null
    $parseErrors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile($FullPath, [ref]$tokens, [ref]$parseErrors)

    if ($null -ne $parseErrors) {
        foreach ($err in $parseErrors) {
            $issues.Add("${RelativePath}:$($err.Extent.StartLineNumber): $($err.Message)")
        }
    }
}

$workflowDir = Join-Path $root '.github\workflows'
$scriptDir = Join-Path $root '.github\scripts'
$releaseNotesFile = Join-Path $root '.github\RELEASE_NOTES.md'

$workflowFiles = @(Get-ChildItem -LiteralPath $workflowDir -Filter '*.yml' -File | Sort-Object Name)
$scriptFiles = @(Get-ChildItem -LiteralPath $scriptDir -Filter '*.ps1' -File | Sort-Object Name)

foreach ($file in $workflowFiles) {
    $rel = ".github/workflows/$($file.Name)"
    Test-EditorConfigFile -FullPath $file.FullName -RelativePath $rel
    Test-WorkflowYaml -FullPath $file.FullName -RelativePath $rel
}

foreach ($file in $scriptFiles) {
    $rel = ".github/scripts/$($file.Name)"
    Test-EditorConfigFile -FullPath $file.FullName -RelativePath $rel
    Test-PowerShellSyntax -FullPath $file.FullName -RelativePath $rel
}

if (Test-Path -LiteralPath $releaseNotesFile) {
    Test-EditorConfigFile -FullPath $releaseNotesFile -RelativePath '.github/RELEASE_NOTES.md'
}

if ($issues.Count -gt 0) {
    $sortedIssues = @($issues | Sort-Object { $_.ToLowerInvariant() })
    foreach ($issue in $sortedIssues) {
        Write-Host "::error::$issue"
    }
    throw "Repository validation failed with $($sortedIssues.Count) issue(s)."
}

Write-Host "Validation passed: $($workflowFiles.Count) workflow(s), $($scriptFiles.Count) script(s), 0 issues."
