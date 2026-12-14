param(
    [string]$ReleaseDate = '',
    [switch]$IsBeta,
    [string]$NotesFile = '.github/RELEASE_NOTES.md',
    [string]$OutputPath = 'release-notes.md'
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ReleaseDate)) {
    $gitDate = (git show -s --format=%cd --date=short HEAD 2>$null)
    if ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace($gitDate)) {
        $ReleaseDate = $gitDate.Trim()
    } else {
        $ReleaseDate = [DateTime]::UtcNow.ToString('yyyy-MM-dd')
    }
}

$items = New-Object 'System.Collections.Generic.List[string]'

if (-not [string]::IsNullOrWhiteSpace($NotesFile) -and (Test-Path -LiteralPath $NotesFile)) {
    foreach ($rawLine in [System.IO.File]::ReadAllLines($NotesFile, [System.Text.Encoding]::UTF8)) {
        if ($rawLine -match '^\s*-\s+(.+?)\s*$') {
            $text = $Matches[1].Trim()
            if (-not [string]::IsNullOrEmpty($text)) {
                $items.Add("- $text")
            }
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
        $items.Add("- $clean")
    }
}

if ($items.Count -eq 0) {
    $items.Add('- UI & Code enhancements')
}

$uniqueSorted = $items |
    Sort-Object { $_.ToLowerInvariant() } -Unique

$bodyLines = New-Object 'System.Collections.Generic.List[string]'
$bodyLines.Add("**$ReleaseDate**")

if ($IsBeta) {
    $bodyLines.Add('')
    $bodyLines.Add('Beta pre-release signed via SignPath (`ci-signing`) for testing (stable users will not auto-update). Exit any running tray or background instance before launching.')
}

$bodyLines.Add('')
foreach ($line in $uniqueSorted) {
    $bodyLines.Add($line)
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$content = ($bodyLines -join "`n") + "`n"
[System.IO.File]::WriteAllText($OutputPath, $content, $utf8NoBom)

Write-Host "Generated standardized release notes at $OutputPath ($($uniqueSorted.Count) items)."
