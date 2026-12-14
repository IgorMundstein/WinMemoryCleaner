param(
    [string]$RepositoryRoot = '.'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$localizationDir = Join-Path $root 'src\Resources\Localization'
$englishPath = Join-Path $localizationDir 'English.json'
$issues = New-Object 'System.Collections.Generic.List[string]'

if (-not (Test-Path -LiteralPath $localizationDir -PathType Container)) {
    throw "Localization directory not found: $localizationDir"
}

if (-not (Test-Path -LiteralPath $englishPath -PathType Leaf)) {
    throw "Baseline localization file not found: $englishPath"
}

function Get-FormatTokens {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Text
    )

    $tokens = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    foreach ($match in [regex]::Matches($Text, '\{[0-9]+(?:[^}]*)\}')) {
        [void]$tokens.Add($match.Value)
    }

    return @($tokens | Sort-Object)
}

function Parse-FlatJsonObject {
    param(
        [Parameter(Mandatory = $true)]
        [string]$RawText,
        [Parameter(Mandatory = $true)]
        [string]$RelativePath
    )

    $orderedKeys = New-Object 'System.Collections.Generic.List[string]'
    $seenKeys = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($match in [regex]::Matches($RawText, '(?m)^  "((?:[^"\\]|\\.)+)"\s*:')) {
        $key = $match.Groups[1].Value
        if (-not $seenKeys.Add($key)) {
            $issues.Add("${RelativePath}: duplicate JSON key '$key'")
        }
        $orderedKeys.Add($key)
    }

    $parsed = $null
    try {
        $parsed = $RawText | ConvertFrom-Json
    } catch {
        $issues.Add("${RelativePath}: invalid JSON ($($_.Exception.Message))")
        return $null
    }

    if ($null -eq $parsed -or -not ($parsed -is [System.Management.Automation.PSCustomObject])) {
        $issues.Add("${RelativePath}: root JSON value must be an object")
        return $null
    }

    $dict = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::Ordinal)
    foreach ($prop in $parsed.PSObject.Properties) {
        $dict[$prop.Name] = $prop.Value
    }

    if ($orderedKeys.Count -ne $dict.Count) {
        $issues.Add("${RelativePath}: JSON must be a flat 2-space-indented key-value object (found $($orderedKeys.Count) formatted keys vs $($dict.Count) parsed keys)")
    }

    return @{
        Data = $dict
        OrderedKeys = @($orderedKeys)
    }
}

$mojibakeMarkers = @(
    [char]0x00C3,
    [char]0x00C2,
    [char]0x00C4,
    [char]0x00C5,
    [char]0x00D0,
    [char]0x00D1,
    [char]0x00D8,
    [char]0xFFFD
)

$suspiciousPatterns = @(
    @{ Name = 'URL or link'; Pattern = '(?i)\b(?:https?://|www\.|github\.com|t\.me/|discord\.gg/)' },
    @{ Name = 'HTML or script tag'; Pattern = '(?i)<\s*/?\s*(?:script|iframe|img|a|style|object|embed|svg|div|span|br)\b|javascript\s*:' },
    @{ Name = 'translator attribution or credit'; Pattern = '(?i)(?:\btranslated\s+by\b|\btranslation\s*(?:by|:)|\btranslator\s*:|\btraducci[o\u00F3]n\s*(?:por|:)|\btraduction\s*(?:par|:)|\b[u\u00FC]bersetzt\s+von\b|\b\u043F\u0435\u0440\u0435\u0432\u043E\u0434\s*:|\bt\u0142umaczenie\s*:|\uD55C\uAD6D\uC5B4\s*\uBC88\uC5ED|\uBC88\uC5ED\s*:|\u7FFB\u8B6F\s*:|\u7FFB\u8BD1\s*:)' },
    @{ Name = 'social handle mention'; Pattern = '(?:^|[\s(])@[A-Za-z0-9_]{3,}\b' },
    @{ Name = 'profanity or spam'; Pattern = '(?i)\b(?:fuck|shit|bitch|asshole|cunt|dickhead|motherfucker|viagra|casino|crypto\s*giveaway)\b' }
)

$memoryAreaDescriptionKeys = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
foreach ($descKey in @(
    'CombinedPageListDescription',
    'ModifiedFileCacheDescription',
    'ModifiedPageListDescription',
    'RegistryCacheDescription',
    'StandbyListDescription',
    'StandbyListLowPriorityDescription',
    'SystemFileCacheDescription',
    'WorkingSetDescription'
)) {
    [void]$memoryAreaDescriptionKeys.Add($descKey)
}

$utf8Strict = New-Object System.Text.UTF8Encoding($false, $true)
$jsonFiles = @(Get-ChildItem -LiteralPath $localizationDir -Filter '*.json' -File | Sort-Object Name)

$englishBytes = [System.IO.File]::ReadAllBytes($englishPath)
$englishText = $utf8Strict.GetString($englishBytes)
$englishParsed = Parse-FlatJsonObject -RawText $englishText -RelativePath 'src/Resources/Localization/English.json'
if ($null -eq $englishParsed) {
    throw 'Cannot continue validation because English.json failed to parse.'
}

$baselineKeys = @($englishParsed.Data.Keys | Sort-Object { $_.ToLowerInvariant() })
$baselineTokens = @{}
foreach ($key in $baselineKeys) {
    $val = $englishParsed.Data[$key]
    if ($val -is [string]) {
        $baselineTokens[$key] = Get-FormatTokens -Text $val
    }
}

foreach ($file in $jsonFiles) {
    $rel = "src/Resources/Localization/$($file.Name)"
    $bytes = [System.IO.File]::ReadAllBytes($file.FullName)

    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        $issues.Add("${rel}: unexpected UTF-8 BOM")
    }

    $text = $null
    try {
        $text = $utf8Strict.GetString($bytes)
    } catch {
        $issues.Add("${rel}: invalid UTF-8 byte sequence")
        continue
    }

    if (-not $text.EndsWith("`r`n")) {
        $issues.Add("${rel}: missing final CRLF newline")
    }

    $withoutCrlf = $text -replace "`r`n", ''
    if ($withoutCrlf.Contains("`n") -or $withoutCrlf.Contains("`r")) {
        $issues.Add("${rel}: non-CRLF line endings")
    }

    $lineNumber = 0
    foreach ($line in ($text -split "`r`n")) {
        $lineNumber++
        if ($line -match '[ \t]+$') {
            $issues.Add("${rel}:${lineNumber}: trailing whitespace")
        }
    }

    foreach ($marker in $mojibakeMarkers) {
        if ($text.IndexOf($marker) -ge 0) {
            $hex = ('U+{0:X4}' -f [int]$marker)
            $issues.Add("${rel}: suspicious mojibake marker $hex")
        }
    }

    $parsed = Parse-FlatJsonObject -RawText $text -RelativePath $rel
    if ($null -eq $parsed) {
        continue
    }

    $orderedKeys = $parsed.OrderedKeys
    $expectedOrder = [string[]]$orderedKeys.Clone()
    [Array]::Sort($expectedOrder, [System.StringComparer]::OrdinalIgnoreCase)

    for ($i = 0; $i -lt $orderedKeys.Count; $i++) {
        if ($orderedKeys[$i] -ne $expectedOrder[$i]) {
            $issues.Add("${rel}: keys are not alphabetically ordered (found '$($orderedKeys[$i])', expected '$($expectedOrder[$i])')")
            break
        }
    }

    $data = $parsed.Data
    $fileKeySet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    foreach ($k in $data.Keys) {
        [void]$fileKeySet.Add($k)
    }

    foreach ($expectedKey in $baselineKeys) {
        if (-not $fileKeySet.Contains($expectedKey)) {
            $issues.Add("${rel}: missing required key '$expectedKey'")
        }
    }

    foreach ($actualKey in $data.Keys) {
        if (-not $englishParsed.Data.ContainsKey($actualKey)) {
            $issues.Add("${rel}: unexpected extra key '$actualKey'")
        }

        $value = $data[$actualKey]
        if ($null -eq $value -or -not ($value -is [string])) {
            $issues.Add("${rel}: key '$actualKey' must have a string value")
            continue
        }

        if ([string]::IsNullOrWhiteSpace($value)) {
            $issues.Add("${rel}: key '$actualKey' has an empty or whitespace value")
            continue
        }

        if ($baselineTokens.ContainsKey($actualKey)) {
            $expectedTokens = $baselineTokens[$actualKey]
            $actualTokens = Get-FormatTokens -Text $value
            if (($expectedTokens -join ',') -ne ($actualTokens -join ',')) {
                $issues.Add("${rel}: key '$actualKey' format tokens mismatch (expected '$($expectedTokens -join ', ')', found '$($actualTokens -join ', ')')")
            }
        }

        foreach ($rule in $suspiciousPatterns) {
            if ($value -match $rule.Pattern) {
                $issues.Add("${rel}: key '$actualKey' contains disallowed $($rule.Name)")
            }
        }

        if ($memoryAreaDescriptionKeys.Contains($actualKey)) {
            $paragraphs = $value -split "`n`n"
            if ($paragraphs.Length -ne 2 -or [string]::IsNullOrWhiteSpace($paragraphs[0]) -or [string]::IsNullOrWhiteSpace($paragraphs[1])) {
                $issues.Add("${rel}: key '$actualKey' must contain exactly two non-empty paragraphs separated by \n\n")
            }

            if ($value -match '(?i)(?:windows\s*:|server\s*:)') {
                $issues.Add("${rel}: key '$actualKey' must not contain OS version labels (Windows:/Server:)")
            }

            if ($value -match '(?:;|\uFF1B|\u061B|\u2014|\u2013| - )') {
                $issues.Add("${rel}: key '$actualKey' contains disallowed punctuation (semicolon, em/en dash, or spaced hyphen)")
            }
        }
    }
}

if ($issues.Count -gt 0) {
    $sortedIssues = @($issues | Sort-Object { $_.ToLowerInvariant() })
    foreach ($issue in $sortedIssues) {
        Write-Host "::error::$issue"
    }
    throw "Localization validation failed with $($sortedIssues.Count) issue(s)."
}

Write-Host "Localization validation passed: $($jsonFiles.Count) file(s), $($baselineKeys.Count) key(s) each, 0 issues."
