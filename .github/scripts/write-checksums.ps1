param(
    [string]$Directory = '.',
    [string[]]$Files = @(),
    [string]$OutputFile = 'checksums.txt',
    [switch]$Verify
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $Directory)) {
    throw "Directory not found: $Directory"
}

$resolvedDir = (Resolve-Path -LiteralPath $Directory).Path
$outputPath = if ([System.IO.Path]::IsPathRooted($OutputFile)) { $OutputFile } else { Join-Path $resolvedDir $OutputFile }

if ($Verify) {
    if (-not (Test-Path -LiteralPath $outputPath)) {
        throw "Checksum file not found: $outputPath"
    }

    $lines = [System.IO.File]::ReadAllLines($outputPath, [System.Text.Encoding]::UTF8) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    if (@($lines).Count -eq 0) {
        throw "Checksum file is empty: $outputPath"
    }

    $verifiedCount = 0
    foreach ($line in $lines) {
        if ($line -notmatch '^([0-9a-f]{64})  (.+)$') {
            throw "Malformed checksum entry: '$line'"
        }

        $expectedHash = $Matches[1]
        $fileName = $Matches[2]
        $targetPath = Join-Path $resolvedDir $fileName

        if (-not (Test-Path -LiteralPath $targetPath)) {
            throw "Referenced artifact missing: $targetPath"
        }

        $actualHash = (Get-FileHash -Algorithm SHA256 -Path $targetPath).Hash.ToLowerInvariant()
        if ($actualHash -cne $expectedHash) {
            throw "SHA-256 mismatch for ${fileName}: expected $expectedHash, got $actualHash"
        }

        $verifiedCount++
    }

    Write-Host "Verified $verifiedCount SHA-256 checksum(s) in $outputPath."
    return
}

if ($Files.Count -eq 0) {
    throw 'At least one file must be provided in -Files.'
}

$expandedFiles = New-Object 'System.Collections.Generic.List[string]'
foreach ($entry in $Files) {
    if ([string]::IsNullOrWhiteSpace($entry)) {
        continue
    }

    foreach ($part in ($entry -split '[,;]')) {
        $trimmed = $part.Trim()
        if (-not [string]::IsNullOrEmpty($trimmed)) {
            $expandedFiles.Add($trimmed)
        }
    }
}

$sortedFiles = @($expandedFiles | Sort-Object { $_.ToLowerInvariant() } -Unique)
if ($sortedFiles.Count -eq 0) {
    throw 'No valid filenames provided in -Files.'
}

$entries = New-Object 'System.Collections.Generic.List[string]'
foreach ($fileName in $sortedFiles) {
    $targetPath = if ([System.IO.Path]::IsPathRooted($fileName)) { $fileName } else { Join-Path $resolvedDir $fileName }
    if (-not (Test-Path -LiteralPath $targetPath -PathType Leaf)) {
        throw "Artifact file not found: $targetPath"
    }

    $item = Get-Item -LiteralPath $targetPath
    if ($item.Length -le 0) {
        throw "Artifact file is empty: $targetPath"
    }

    $hash = (Get-FileHash -Algorithm SHA256 -Path $targetPath).Hash.ToLowerInvariant()
    $leaf = [System.IO.Path]::GetFileName($targetPath)
    $entries.Add("$hash  $leaf")
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$content = ($entries -join "`n") + "`n"
[System.IO.File]::WriteAllText($outputPath, $content, $utf8NoBom)

Write-Host "Generated $outputPath ($($entries.Count) entries):"
foreach ($entry in $entries) {
    Write-Host $entry
}
