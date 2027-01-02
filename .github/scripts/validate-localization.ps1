param(
    [string]$RepositoryRoot = '.',
    [switch]$Fix
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$localizationDir = Join-Path $root 'src\Resources\Localization'
$englishPath = Join-Path $localizationDir 'English.json'
$findings = New-Object 'System.Collections.Generic.List[object]'
$utf8Strict = New-Object System.Text.UTF8Encoding($false, $true)

if (-not (Test-Path -LiteralPath $englishPath -PathType Leaf)) {
    throw "Baseline localization file not found: $englishPath"
}

function Add-Finding {
    param([string]$Rule, [string]$File, [int]$Line, [string]$Message, [string]$Level = 'error')

    $findings.Add([PSCustomObject]@{ Rule = $Rule; File = $File; Line = $Line; Message = $Message; Level = $Level })
}

# Keys and values come from fork pull requests, so they are escaped before reaching a workflow command.
function ConvertTo-CommandText {
    param([string]$Text)

    return $Text.Replace('%', '%25').Replace("`r", '%0D').Replace("`n", '%0A')
}

function ConvertTo-CanonicalJson {
    param([System.Collections.Specialized.OrderedDictionary]$Data)

    $lines = foreach ($key in $Data.Keys) {
        $value = ([string]$Data[$key]).Replace('\', '\\').Replace('"', '\"').Replace("`r", '\r').Replace("`n", '\n').Replace("`t", '\t')
        '  "{0}": "{1}"' -f $key, $value
    }

    return "{`r`n" + ($lines -join ",`r`n") + "`r`n}`r`n"
}

function Read-RepositoryText {
    param([string]$RelativePath)

    return [System.IO.File]::ReadAllText((Join-Path $root $RelativePath), [System.Text.Encoding]::UTF8)
}

function Read-FlatJson {
    param([string]$FullPath, [string]$RelativePath)

    $bytes = [System.IO.File]::ReadAllBytes($FullPath)
    if ($bytes.Length -gt 65536) {
        Add-Finding 'L01' $RelativePath 1 "file is larger than 64 KB ($($bytes.Length) bytes)"
        return $null
    }

    try {
        $text = $utf8Strict.GetString($bytes)
    } catch {
        Add-Finding 'L01' $RelativePath 1 'invalid UTF-8 byte sequence'
        return $null
    }

    try {
        $parsed = $text.TrimStart([char]0xFEFF) | ConvertFrom-Json
    } catch {
        Add-Finding 'L02' $RelativePath 1 "invalid JSON: $($_.Exception.Message)"
        return $null
    }

    if (-not ($parsed -is [System.Management.Automation.PSCustomObject])) {
        Add-Finding 'L02' $RelativePath 1 'root JSON value must be an object'
        return $null
    }

    $data = New-Object System.Collections.Specialized.OrderedDictionary ([System.StringComparer]::Ordinal)
    foreach ($property in $parsed.PSObject.Properties) {
        if (-not ($property.Value -is [string])) {
            Add-Finding 'L02' $RelativePath 1 "key '$($property.Name)' must have a string value"
            return $null
        }
        $data.Add($property.Name, $property.Value)
    }

    $sortedKeys = [string[]]@($data.Keys)
    [Array]::Sort($sortedKeys, [System.StringComparer]::OrdinalIgnoreCase)
    $sorted = New-Object System.Collections.Specialized.OrderedDictionary ([System.StringComparer]::Ordinal)
    foreach ($key in $sortedKeys) {
        $sorted.Add($key, $data[$key])
    }

    # -ceq ignores zero-width characters such as a BOM, so exact checks use ordinal comparison.
    $canonical = ConvertTo-CanonicalJson $sorted
    if (-not [string]::Equals($text, $canonical, [System.StringComparison]::Ordinal)) {
        if ($Fix) {
            [System.IO.File]::WriteAllText($FullPath, $canonical, $utf8Strict)
            Write-Host "Normalized $RelativePath"
        } else {
            $actualLines = $text -split "`n"
            $expectedLines = $canonical -split "`n"
            $line = 0
            while ($line -lt $actualLines.Length -and $line -lt $expectedLines.Length -and [string]::Equals($actualLines[$line], $expectedLines[$line], [System.StringComparison]::Ordinal)) {
                $line++
            }
            Add-Finding 'L02' $RelativePath ($line + 1) 'not in canonical form (sorted keys, 2 spaces, CRLF, UTF-8 without BOM, no duplicate keys or \u escapes); run validate-localization.ps1 -Fix'
        }
    }

    return $sorted
}

function Compare-NameSet {
    param([string]$Rule, [string]$File, [string[]]$Expected, [string[]]$Actual, [string]$Subject)

    foreach ($name in $Expected) {
        if ([Array]::IndexOf($Actual, $name) -lt 0) { Add-Finding $Rule $File 1 "missing $Subject '$name'" }
    }
    foreach ($name in $Actual) {
        if ([Array]::IndexOf($Expected, $name) -lt 0) { Add-Finding $Rule $File 1 "unexpected $Subject '$name'" }
    }
}

$tokenPattern = '\{[0-9]+(?::[^{}]*)?\}'
$hiddenPattern = '[\u0000-\u0009\u000B-\u001F\u007F-\u009F\u00AD\u200B\u2028-\u202E\u2060-\u206F\uFE00-\uFE0F\uFEFF\uFFF0-\uFFFF]|\p{Co}|\p{Cs}'

# UTF-8 bytes shown as Windows-1252, or Cyrillic UTF-8 bytes shown as Windows-1251. Single letters such as A-diaeresis or O-slash are valid text.
$strong = '\u0080-\u009F\u00A1-\u00AA\u00AC-\u00B6\u00B8-\u00BA\u00BC-\u00BF\u0192\u02C6\u02DC\u2020\u2021\u2030\u20AC\u2122'
$weak = '\u00A0\u00AB\u00B7\u0152\u0153\u0160\u0161\u0178\u017D\u017E\u2013\u2014\u2018\u201A\u201C\u201E\u2022\u2026\u2039\u203A'
$mojibakePattern = @(
    "[\u00C2-\u00C5][$strong$weak]",
    "[\u00CE-\u00D1\u00D7-\u00DB][$strong]",
    "[\u00E0-\u00EF](?:[$strong][$strong$weak\u00BB\u2019\u201D]|[\u00AB\u00B7\u00BB\u0152\u0153\u0160\u0161\u0178\u017D\u017E][$strong])",
    '\u00F0\u0178',
    '(?:[\u0420\u0421][\u0080-\u00BF\u0401-\u040F\u0451-\u045F\u0490\u0491\u2010-\u2122]){3,}',
    '\u951F\u65A4\u62F7',
    '\uFFFD',
    '\?{2,}'
) -join '|'

$contentRules = @(
    @{ Rule = 'L10'; Name = 'URL, domain, or e-mail'; Pattern = '[a-z][a-z0-9+.-]*://|\bwww\.|\bmailto:|\b(?:t\.me|wa\.me|bit\.ly|goo\.gl|discord\.gg)\b|[a-z0-9-]{2,}\.(?:com|net|org|io|dev|gg|xyz|shop)\b' },
    @{ Rule = 'L11'; Name = 'HTML or script markup'; Pattern = '<\s*[/!?]?\s*[a-z]|&(?:#x?[0-9a-f]+|[a-z][a-z0-9]{1,31});|javascript\s*:' },
    @{ Rule = 'L12'; Name = 'at sign or handle'; Pattern = '@' },
    @{ Rule = 'L12'; Name = 'translation credit'; Raw = $true; Pattern = '(?:translat(?:ed|ion|or)|\b(?:made|created|powered|sponsored|localized|localised)\s+by\b|p\u00EBrkth|\u062A\u0631\u062C\u0645|\u043F\u0440\u0435\u0432\u043E\u0434(?:\u0430\u0447|\u0438\u043B\u0430\u0446|\s*:)|\u043F\u0435\u0440\u0435\u0432\u043E\u0434(?:\u0447\u0438\u043A|\s*:)|\u043F\u0435\u0440\u0435\u043A\u043B\u0430\u0434|\u7FFB[\u8BD1\u8B6F\u8A33]|[\u6C49\u6F22]\u5316|[\u8BD1\u8B6F\u8A33]\u8005|\u65E5\u672C\u8A9E\u5316|vertal(?:er|ing)|vertaald|tradu|[u\u00FC]bersetz|\u03BC\u03B5\u03C4[\u03B1\u03AC]\u03C6\u03C1\u03B1\u03C3|\u05EA\u05E8\u05D2\u05D5\u05DD|\u05EA\u05D5\u05E8\u05D2\u05DD|\u05DE\u05EA\u05E8\u05D2\u05DD|ford\u00EDt(?:\u00E1s|\u00F3|ott)|terjemah|aistritheoir|aistri\u00FAch\u00E1n|\uBC88\uC5ED|\uD55C\uAE00\uD654|\uD55C\uAD6D\uC5B4\uD654|overs(?:ett|att)|t\u0142umacz|prevod(?:ilac|\s*:)|prevajal|prevedel|preveo|prevela|\u0BAE\u0BCA\u0BB4\u0BBF\u0BAA\u0BC6\u0BAF\u0BB0\u0BCD|\u0E41\u0E1B\u0E25\u0E42\u0E14\u0E22|\u0E1C\u0E39\u0E49\u0E41\u0E1B\u0E25|\u0E04\u0E33\u0E41\u0E1B\u0E25|\b\u00E7eviri\b|\u00E7eviren|\u00E7evirmen)' },
    @{ Rule = 'L15'; Name = 'profanity'; Pattern = '\b(?:fuck\w*|motherfuck\w*|shit(?:s|ty)?|bitch(?:es)?|assholes?|cunts?|dickheads?)\b'; Except = @('Albanian') },
    @{ Rule = 'L15'; Name = 'spam or contact channel'; Pattern = '\b(?:telegram|whatsapp|wechat|discord|patreon|buymeacoffee|bitcoin|usdt|airdrop|giveaway|casino|viagra|cialis|porn\w*)\b' }
)

$impactGroups = @{
    High = @('ModifiedFileCacheDescription', 'ModifiedPageListDescription', 'StandbyListDescription')
    Low = @('CombinedPageListDescription', 'RegistryCacheDescription', 'StandbyListLowPriorityDescription')
    Medium = @('SystemFileCacheDescription', 'WorkingSetDescription')
}

# The only words that may have capital letters in a label. Keep the list short, and keep it equal to the one in LocalizationTests.cs.
$labelProperNouns = @('CPU', 'GitHub', 'RAM', 'SignPath', 'Windows')
$labelProperNounPattern = '(?<![\p{L}\p{N}])(?:' + (($labelProperNouns | ForEach-Object { [regex]::Escape($_) }) -join '|') + ')(?![\p{L}\p{N}])'

$traditionalOnly = '[\u5167\u61B6\u6A94\u6AD4\u555F\u95DC\u9589\u8A2D\u9805\u932F\u8AA4\u7121\u70BA\u6642\u9593\u8B80\u5BEB\u9801\u8655\u9032\u986F\u5716\u6A19\u5E6B\u64DA\u5340\u61C9\u57F7\u74B0\u97FF\u985E\u5F9E\u5C07\u6703\u64C7\u9375\u5132\u8A18\u9AD4\u512A\u52D5\u9078]'
$simplifiedOnly = '[\u5185\u5FC6\u542F\u5173\u95ED\u8BBE\u9879\u9519\u8BEF\u65E0\u4E3A\u65F6\u95F4\u8BFB\u5199\u9875\u5904\u8FDB\u663E\u56FE\u6807\u5E2E\u636E\u533A\u5E94\u6267\u73AF\u54CD\u7C7B\u4ECE\u5C06\u4F1A\u62E9\u952E\u50A8\u8BB0\u4F18\u52A8\u9009]'

$files = @(Get-ChildItem -LiteralPath $localizationDir -Filter '*.json' -File | Sort-Object Name)
$languages = [string[]]@($files | ForEach-Object { $_.BaseName })
$english = Read-FlatJson -FullPath $englishPath -RelativePath 'src/Resources/Localization/English.json'
if ($null -eq $english) {
    foreach ($finding in $findings) { Write-Host "::error::$(ConvertTo-CommandText $finding.Message)" }
    throw 'Cannot continue validation because English.json failed to parse.'
}
$englishKeys = [string[]]@($english.Keys)
$descriptionKeys = @($impactGroups.Values | ForEach-Object { $_ })

$readme = Read-RepositoryText 'README.md'
$translationSection = [regex]::Match($readme, '(?ms)^## [^\r\n]*Translation\s*$.*?(?=^## )').Value
$creditNames = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
foreach ($match in [regex]::Matches($translationSection, '\[([^\]]+)\]\(https://github\.com/([A-Za-z0-9-]+)\)')) {
    if ($match.Groups[2].Value.Length -ge 5) { [void]$creditNames.Add($match.Groups[2].Value.ToLowerInvariant()) }
    if ($match.Groups[1].Value -match '\S\s+\S') { [void]$creditNames.Add($match.Groups[1].Value.ToLowerInvariant()) }
}
$creditNamePattern = '(?<![\p{L}\p{N}])(?:' + ((@($creditNames) | Sort-Object | ForEach-Object { [regex]::Escape($_) }) -join '|') + ')(?![\p{L}\p{N}])'

$cultures = [System.Globalization.CultureInfo]::GetCultures([System.Globalization.CultureTypes]::AllCultures)

foreach ($file in $files) {
    $rel = "src/Resources/Localization/$($file.Name)"
    $language = $file.BaseName

    if (@($cultures | Where-Object { $_.EnglishName -eq $language }).Count -ne 1) {
        Add-Finding 'L03' $rel 1 "file name must equal exactly one CultureInfo.EnglishName"
    }

    $data = Read-FlatJson -FullPath $file.FullName -RelativePath $rel
    if ($null -eq $data) { continue }
    $keys = [string[]]@($data.Keys)
    Compare-NameSet 'L04' $rel $englishKeys $keys 'key'

    $lineOf = @{}
    $lineNumber = 0
    foreach ($line in [System.IO.File]::ReadAllLines($file.FullName, $utf8Strict)) {
        $lineNumber++
        if ($line -match '^\s*"([A-Za-z]+)"\s*:') { $lineOf[$Matches[1]] = $lineNumber }
    }

    foreach ($key in $keys) {
        if (-not $english.Contains($key)) { continue }
        $value = [string]$data[$key]
        $baseline = [string]$english[$key]
        $line = if ($lineOf.ContainsKey($key)) { $lineOf[$key] } else { 1 }
        $withoutTokens = [regex]::Replace($value, $tokenPattern, '')
        $isDescription = $descriptionKeys -ccontains $key

        if ([string]::IsNullOrWhiteSpace($value)) {
            Add-Finding 'L04' $rel $line "$key is empty"
            continue
        }

        $expectedTokens = @([regex]::Matches($baseline, $tokenPattern) | ForEach-Object { $_.Value } | Sort-Object) -join ' '
        $actualTokens = @([regex]::Matches($value, $tokenPattern) | ForEach-Object { $_.Value } | Sort-Object) -join ' '
        if ($expectedTokens -cne $actualTokens -or $withoutTokens -match '[{}]') {
            Add-Finding 'L06' $rel $line "$key placeholders must be exactly '$expectedTokens' (found '$actualTokens')"
        }

        if ($value -match $hiddenPattern) { Add-Finding 'L13' $rel $line "$key contains a control, bidirectional, or invisible character" }
        if ($value -match $mojibakePattern) { Add-Finding 'L14' $rel $line "$key contains text decoded with the wrong encoding" }
        if ($value -match '[A-Za-z][\u0370-\u04FF]|[\u0370-\u04FF][A-Za-z]') { Add-Finding 'L16' $rel $line "$key mixes Latin and Cyrillic or Greek letters in one word" 'warning' }
        if ($value -cne $value.Trim() -or $value.Contains('  ')) { Add-Finding 'L07' $rel $line "$key has leading, trailing, or double spaces" }

        if ($isDescription) {
            $paragraphs = @($value -split "`n`n")
            if ($paragraphs.Count -ne 2 -or $value.Replace("`n`n", '').Contains("`n") -or @($paragraphs | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -gt 0) {
                Add-Finding 'L08' $rel $line "$key must be exactly two paragraphs separated by \n\n"
            } elseif (@($paragraphs | Where-Object { [regex]::Match($_, '\p{L}').Value -cmatch '\p{Ll}' }).Count -gt 0) {
                Add-Finding 'L08' $rel $line "$key paragraphs must start with a capital letter (tooltips are shown as written)"
            }
            if ($value -match '(?i)(?:windows|server)\s*:' -or $value -match ';|\uFF1B|\u061B|\u2014|\u2013| - ') {
                Add-Finding 'L08' $rel $line "$key contains an OS label, semicolon, dash, or spaced hyphen"
            }
        } else {
            if ($value.Contains("`n")) { Add-Finding 'L07' $rel $line "$key must be a single line" }
            if ([regex]::Replace($withoutTokens, $labelProperNounPattern, '') -cmatch '[\p{Lu}\p{Lt}]') { Add-Finding 'L07' $rel $line "$key must be lowercase, except $($labelProperNouns -join ', ') (the app capitalizes labels)" }
            if ($expectedTokens -eq '' -and $value -match '[:\uFF1A|\u00B7\u2022\u2013\u2014~=\u00A9]| [-/] ' -and $baseline -notmatch '[:|]') {
                Add-Finding 'L12' $rel $line "$key contains a separator that English does not have (typical of an appended credit)"
            }
        }

        $folded = [regex]::Replace($value.Normalize([System.Text.NormalizationForm]::FormKC), '\p{Cf}', '').ToLowerInvariant()
        foreach ($rule in $contentRules) {
            if ($rule.ContainsKey('Except') -and $rule.Except -ccontains $language) { continue }
            $text = if ($rule.ContainsKey('Raw')) { [regex]::Replace($value, '\p{Cf}', '') } else { $folded }
            if ($text -match $rule.Pattern -and $baseline -notmatch $rule.Pattern) { Add-Finding $rule.Rule $rel $line "$key contains a disallowed $($rule.Name)" }
        }
        if ($creditNames.Count -gt 0 -and $folded -match $creditNamePattern) { Add-Finding 'L12' $rel $line "$key contains a contributor name from README.md" }
        if ($language -ceq 'Chinese (Simplified)' -and $value -match $traditionalOnly) { Add-Finding 'L17' $rel $line "$key contains the Traditional character $('U+{0:X4}' -f [int][char]$Matches[0])" 'warning' }
        if ($language -ceq 'Chinese (Traditional)' -and $value -match $simplifiedOnly) { Add-Finding 'L17' $rel $line "$key contains the Simplified character $('U+{0:X4}' -f [int][char]$Matches[0])" 'warning' }
    }

    $leads = @{}
    foreach ($group in $impactGroups.Keys) {
        $groupLeads = @($impactGroups[$group] | Where-Object { $data.Contains($_) } | ForEach-Object { [regex]::Match([string]$data[$_], '\n\n([^\.\u3002\u0964\u0965]+)').Groups[1].Value.Trim() } | Select-Object -Unique)
        if ($groupLeads.Count -ne 1) {
            Add-Finding 'L09' $rel 1 "$group impact tooltips must start their second paragraph with the same sentence (found: $($groupLeads -join ' / '))"
        } else {
            $leads[$group] = $groupLeads[0]
        }
    }
    if ($leads.Count -eq 3 -and @($leads.Values | Select-Object -Unique).Count -ne 3) {
        Add-Finding 'L09' $rel 1 'low, medium, and high impact sentences must differ'
    }
}

$project = Read-RepositoryText 'src\WinMemoryCleaner.csproj'
$embedded = [string[]]@([regex]::Matches($project, '<EmbeddedResource Include="Resources\\Localization\\([^"]+)\.json"') | ForEach-Object { [Uri]::UnescapeDataString($_.Groups[1].Value) })
Compare-NameSet 'L05' 'src/WinMemoryCleaner.csproj' $languages $embedded 'embedded localization resource'

$model = Read-RepositoryText 'src\Model\Localization.cs'
$members = [string[]]@([regex]::Matches($model, '\[DataMember\]\s+public string (\w+)') | ForEach-Object { $_.Groups[1].Value })
Compare-NameSet 'L05' 'src/Model/Localization.cs' $englishKeys $members '[DataMember] string property'

$template = Read-RepositoryText '.github\ISSUE_TEMPLATE\translation_request.yml'
$options = [string[]]@([regex]::Matches($template, '(?m)^\s*- "\S+ ([^"\r\n]+)"') | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -cne 'New Language' })
Compare-NameSet 'L05' '.github/ISSUE_TEMPLATE/translation_request.yml' $languages $options 'language option'

$readmeText = $translationSection.Replace('&nbsp;', ' ')
foreach ($language in $languages) {
    if ($language -cne 'English' -and -not $readmeText.Contains(($language -split ' \(')[0])) {
        Add-Finding 'L05' 'README.md' 1 "translation table has no row for '$language'"
    }
}

foreach ($finding in @($findings | Sort-Object File, Line, Rule, Message)) {
    Write-Host "::$($finding.Level) file=$($finding.File),line=$($finding.Line),title=$($finding.Rule)::$(ConvertTo-CommandText $finding.Message)"
}

$errorCount = @($findings | Where-Object { $_.Level -eq 'error' }).Count
if ($errorCount -gt 0) {
    throw "Localization validation failed with $errorCount error(s)."
}

Write-Host "Localization validation passed: $($files.Count) file(s), $($englishKeys.Count) key(s) each, $($findings.Count) warning(s)."
