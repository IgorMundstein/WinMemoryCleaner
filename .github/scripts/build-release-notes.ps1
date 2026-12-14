param(
    [string]$ReleaseDate = '',
    [switch]$IsBeta,
    [switch]$ChangelogMode,
    [string]$NotesFile = '.github/RELEASE_NOTES.md',
    [string]$InputPath = '',
    [string]$OutputPath = 'release-notes.md'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Format-CleanBullet {
    param(
        [string]$RawLine
    )

    if ([string]::IsNullOrWhiteSpace($RawLine)) {
        return $null
    }

    if ($RawLine -notmatch '^\s*[-*]\s+(.+?)\s*$') {
        return $null
    }

    $text = $Matches[1]
    $text = [System.Text.RegularExpressions.Regex]::Replace($text, '<img\b[^>]*>', '', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    $text = [System.Text.RegularExpressions.Regex]::Replace($text, '!\[[^\]]*?\]\([^\)\s]+(?:\s+"[^"]*")?\)', '')
    $text = [System.Text.RegularExpressions.Regex]::Replace($text, '!\[[^\]]*?\]\[[^\]]*?\]', '')
    $text = $text.Trim()

    if ([string]::IsNullOrWhiteSpace($text)) {
        return $null
    }

    if ($text -match '(?i)\b(beta\s+pre-?release|pre-?release\s+signed|ci-signing|stable\s+users\s+will\s+not\s+auto-update|exit\s+any\s+running\s+tray\s+or\s+background\s+instance)\b') {
        return $null
    }

    return "- $text"
}

$outputLeaf = if (-not [string]::IsNullOrWhiteSpace($OutputPath)) { [System.IO.Path]::GetFileName($OutputPath) } else { '' }
if ($IsBeta -and ($ChangelogMode -or ($outputLeaf -ieq 'CHANGELOG.md'))) {
    Write-Error 'Pre-releases (-IsBeta) must never generate changelog entries or write to CHANGELOG.md.'
    exit 1
}

$resolvedDate = ''
$items = New-Object 'System.Collections.Generic.List[string]'
$preserveOrder = $false

if (-not [string]::IsNullOrWhiteSpace($InputPath)) {
    if (-not (Test-Path -LiteralPath $InputPath)) {
        Write-Error "InputPath not found: $InputPath"
        exit 1
    }

    $preserveOrder = $true
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($rawLine in [System.IO.File]::ReadAllLines($InputPath, [System.Text.Encoding]::UTF8)) {
        if ([string]::IsNullOrEmpty($resolvedDate) -and $rawLine -match '^\s*(?:\*\*)?(\d{4}-\d{2}-\d{2})(?:\*\*)?\s*$') {
            $resolvedDate = $Matches[1]
            continue
        }

        $bullet = Format-CleanBullet -RawLine $rawLine
        if ($null -ne $bullet -and $seen.Add($bullet)) {
            $items.Add($bullet)
        }
    }
}

if ([string]::IsNullOrEmpty($resolvedDate)) {
    if (-not [string]::IsNullOrWhiteSpace($ReleaseDate)) {
        if ($ReleaseDate -match '^\s*(?:\*\*)?(\d{4}-\d{2}-\d{2})(?:\*\*)?\s*$') {
            $resolvedDate = $Matches[1]
        } else {
            Write-Error "Invalid ReleaseDate '$ReleaseDate'. Expected YYYY-MM-DD."
            exit 1
        }
    } else {
        $gitDate = (git show -s --format=%cd --date=short HEAD 2>$null)
        if ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace($gitDate)) {
            $resolvedDate = $gitDate.Trim()
        } else {
            $resolvedDate = [DateTime]::UtcNow.ToString('yyyy-MM-dd')
        }
    }
}

if ([string]::IsNullOrWhiteSpace($InputPath)) {
    if (-not [string]::IsNullOrWhiteSpace($NotesFile) -and (Test-Path -LiteralPath $NotesFile)) {
        foreach ($rawLine in [System.IO.File]::ReadAllLines($NotesFile, [System.Text.Encoding]::UTF8)) {
            $bullet = Format-CleanBullet -RawLine $rawLine
            if ($null -ne $bullet) {
                $items.Add($bullet)
            }
        }
    }

    if ($items.Count -eq 0) {
        $prevTag = git tag --sort=-creatordate | Where-Object { $_ -match '^\d+\.\d+\.\d+$' } | Select-Object -First 1
        $range = if ($prevTag) { "$prevTag..HEAD" } else { 'HEAD' }
        $subjects = @(git log $range --no-merges --pretty=format:%s 2>$null)

        foreach ($subject in $subjects) {
            if ([string]::IsNullOrWhiteSpace($subject)) {
                continue
            }

            $clean = $subject.Trim()
            if ($clean -match '^(chore|ci)(\([^)]*\))?:\s*') {
                continue
            }

            $clean = $clean -replace '^(feat|fix|docs|perf|refactor|style|test)(\([^)]*\))?:\s*', ''
            if ([string]::IsNullOrWhiteSpace($clean)) {
                continue
            }

            $clean = $clean.Substring(0, 1).ToUpperInvariant() + $clean.Substring(1)
            $bullet = Format-CleanBullet -RawLine "- $clean"
            if ($null -ne $bullet) {
                $items.Add($bullet)
            }
        }
    }

    if ($items.Count -eq 0) {
        $items.Add('- UI & Code enhancements')
    }
}

$finalBullets = if ($preserveOrder) {
    @($items)
} else {
    @($items | Sort-Object { $_.ToLowerInvariant() } -Unique)
}

$bodyLines = New-Object 'System.Collections.Generic.List[string]'
$bodyLines.Add("**$resolvedDate**")

if ($finalBullets.Count -gt 0) {
    $bodyLines.Add('')
    foreach ($line in $finalBullets) {
        $bodyLines.Add($line)
    }
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$content = ($bodyLines -join "`n") + "`n"
[System.IO.File]::WriteAllText($OutputPath, $content, $utf8NoBom)

$modeLabel = if ($ChangelogMode) { 'changelog' } elseif ($IsBeta) { 'beta' } else { 'release' }
Write-Host "Generated standardized $modeLabel notes at $OutputPath ($($finalBullets.Count) items)."
