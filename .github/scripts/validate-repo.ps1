param(
    [string]$RepositoryRoot = '.'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path.TrimEnd('\')
$issues = New-Object 'System.Collections.Generic.List[string]'

$allowlistKinds = @('class', 'control-code', 'native', 'privilege', 'process', 'registry', 'start-site', 'url')
$allowlistName = '.agents/security-allowlist.md'
$allowlistStates = @('Allowed', 'Approved', 'Remove in 6D', 'Remove in Track 1', 'Staged for Track 1')
$csharpTokens = [regex]'(?<comment>//[^\r\n]*|/\*[\s\S]*?\*/)|(?<verbatim>(?:\$@|@\$?)"(?:[^"]|"")*")|(?<string>\$?"(?:\\.|[^"\\\r\n])*")|(?<char>''(?:\\.|[^''\\\r\n])+'')'

# Programs to look for inside command lines. The program that a call names directly is checked even if it is missing here
$knownPrograms = @(
    'bcdedit', 'bitsadmin', 'certutil', 'cmd', 'cscript', 'curl', 'forfiles', 'icacls', 'installutil', 'mmc', 'mshta', 'msiexec', 'net1', 'netsh',
    'powershell', 'powershell_ise', 'procexp', 'procexp64', 'pskill', 'pwsh', 'reg', 'regedit', 'regsvr32', 'robocopy', 'rundll32', 'sc', 'schtasks',
    'takeown', 'taskkill', 'tasklist', 'taskmgr', 'vssadmin', 'wevtutil', 'wmic', 'wscript', 'xcopy'
) -join '|'

# Log texts use these words too, so they count only alone, after /c, /k, & or |, or before an option
$wordPrograms = 'net|ping|shutdown|timeout'

# A name after a slash is an option, such as /SC of schtasks
$programPattern = [regex](@(
    "(?i)(?<![\w/.-])(?<name>$knownPrograms)(?![\w-])",
    '(?<name>[\w.-]+)\.exe\b',
    "^\s*(?<name>$wordPrograms)\s*$",
    "(?<=(?:/[ck]\s|[&|])[\s(`"]*)(?<name>$wordPrograms)(?![\w-])",
    "(?<![\w/.-])(?<name>$wordPrograms)(?=\s+[/-]\w)"
) -join '|')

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

function ConvertTo-AllowlistKey {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Kind,
        [Parameter(Mandatory = $true)]
        [AllowEmptyString()]
        [string]$Value
    )

    switch ($Kind) {
        'native' { $Value = ($Value -replace '\.dll!', '!').ToLowerInvariant() }
        'process' { $Value = ($Value -replace '\.exe$', '').ToLowerInvariant() }
        'registry' { $Value = ($Value -replace '^(?:HKEY_[A-Z_]+|HK[A-Z]{1,2})\\', '').TrimEnd('\').ToLowerInvariant() }
        'start-site' { $Value = $Value.ToLowerInvariant() }
    }

    return "$Kind|$Value"
}

function Get-Allowlist {
    param(
        [Parameter(Mandatory = $true)]
        [string]$FullPath
    )

    $entries = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([System.StringComparer]::Ordinal)
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    $inTable = $false
    $lineNo = 0

    foreach ($line in [System.IO.File]::ReadAllLines($FullPath, [System.Text.Encoding]::UTF8)) {
        $lineNo++

        if (-not $inTable) {
            $inTable = $line -match '^\|\s*Kind\s*\|\s*Value\s*\|\s*State\s*\|\s*Allowed only for\s*\|\s*$'
            continue
        }

        if (-not $line.StartsWith('|')) {
            break
        }

        if ($line -match '^[|:\s-]+$') {
            continue
        }

        $cells = @($line.Trim().Trim('|').Split('|') | ForEach-Object { $_.Trim() })
        if ($cells.Count -ne 4 -or $allowlistKinds -cnotcontains $cells[0] -or $cells[1] -notmatch '^`[^`]+`$' -or $allowlistStates -cnotcontains $cells[2] -or -not $cells[3]) {
            $issues.Add("${allowlistName}:${lineNo}: invalid row, expected a known kind, a value in backticks, a known state, and a purpose")
            continue
        }

        $value = $cells[1].Trim('`')
        if (-not $seen.Add("$($cells[0])|$value")) {
            $issues.Add("${allowlistName}:${lineNo}: duplicate entry '$value'")
            continue
        }

        $key = ConvertTo-AllowlistKey -Kind $cells[0] -Value $value
        if (-not $entries.ContainsKey($key)) {
            $entries[$key] = New-Object 'System.Collections.Generic.List[object]'
        }

        $entries[$key].Add([PSCustomObject]@{
            Files = @([regex]::Matches($cells[3], '`(src/[^`]+)`') | ForEach-Object { $_.Groups[1].Value })
            State = $cells[2]
        })
    }

    return $entries
}

function Get-LineNumber {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Text,
        [Parameter(Mandatory = $true)]
        [int]$Index
    )

    return $Text.Substring(0, $Index).Split("`n").Length
}

function Test-AllowlistEntry {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Kind,
        [Parameter(Mandatory = $true)]
        [AllowEmptyString()]
        [string]$Value,
        [Parameter(Mandatory = $true)]
        [string]$RelativePath,
        [Parameter(Mandatory = $true)]
        [string]$Text,
        [Parameter(Mandatory = $true)]
        [int]$Index
    )

    $key = ConvertTo-AllowlistKey -Kind $Kind -Value $Value
    $problem = "is not in $allowlistName"

    if ($allowlist.ContainsKey($key)) {
        foreach ($entry in $allowlist[$key]) {
            if ($entry.State -like 'Staged*') {
                $problem = "is '$($entry.State)' in $allowlistName"
            } elseif ($entry.Files.Count -gt 0 -and $entry.Files -notcontains $RelativePath) {
                $problem = "is limited to $($entry.Files -join ', ') in $allowlistName"
            } else {
                return
            }
        }
    }

    # The value can come from a pull request, so a line break in it must not start a workflow command
    $printable = $Value -replace '[^\x20-\x7E]', '?'
    $issues.Add("${RelativePath}:$(Get-LineNumber -Text $Text -Index $Index): $Kind '$printable' $problem")
}

function Test-SourceUrl {
    param(
        [Parameter(Mandatory = $true)]
        [string]$RelativePath,
        [Parameter(Mandatory = $true)]
        [AllowEmptyString()]
        [string]$Text,
        [Parameter(Mandatory = $true)]
        [AllowEmptyString()]
        [string]$Fragment,
        [Parameter(Mandatory = $true)]
        [int]$Offset
    )

    foreach ($match in [regex]::Matches($Fragment, '(?i)\b(?:https?|ftps?|wss?)://[^\s"''<>]+')) {
        Test-AllowlistEntry -Kind 'url' -Value $match.Value.TrimEnd('.', ',', ';', ':', ')') -RelativePath $RelativePath -Text $Text -Index ($Offset + $match.Index)
    }
}

# Reads the source as text. It finds what honest code adds, not what someone hides on purpose, so it does not replace a review
function Test-CSharpSource {
    param(
        [Parameter(Mandatory = $true)]
        [string]$FullPath,
        [Parameter(Mandatory = $true)]
        [string]$RelativePath
    )

    $text = [System.IO.File]::ReadAllText($FullPath, [System.Text.Encoding]::UTF8)
    $code = New-Object System.Text.StringBuilder $text
    $bare = New-Object System.Text.StringBuilder $text
    $literals = New-Object 'System.Collections.Generic.List[object]'

    # $code keeps strings but no comments, and $bare keeps neither. Both keep the length, so an index fits all three texts
    foreach ($token in $csharpTokens.Matches($text)) {
        $blank = $token.Value -replace '[^\r\n]', ' '
        [void]$bare.Remove($token.Index, $token.Length).Insert($token.Index, $blank)

        if ($token.Groups['comment'].Success) {
            [void]$code.Remove($token.Index, $token.Length).Insert($token.Index, $blank)
        } elseif (-not $token.Groups['char'].Success) {
            $value = $token.Value.Substring($token.Value.IndexOf('"') + 1)
            $value = $value.Substring(0, $value.Length - 1)
            if ($token.Groups['verbatim'].Success) {
                $value = $value.Replace('""', '"')
            } else {
                try {
                    $value = [regex]::Unescape($value)
                } catch {
                    Write-Verbose "Kept the escapes of a string in $RelativePath"
                }
            }
            $literals.Add([PSCustomObject]@{ Index = $token.Index; Value = $value })
        }
    }

    $code = $code.ToString()
    $bare = $bare.ToString()

    foreach ($match in [regex]::Matches($code, '\bDllImport(?:Attribute)?\s*\((?<arguments>[^)]*)\)[\s\S]*?\bextern\s+[^;(]*?(?<name>\w+)\s*\(')) {
        $library = [regex]::Match($match.Groups['arguments'].Value, '^\s*@?"(?<value>[^"]+)"')
        $entryPoint = [regex]::Match($match.Groups['arguments'].Value, '\bEntryPoint\s*=\s*(?:@?"(?<value>[^"]+)")?')

        if (-not $library.Success -or ($entryPoint.Success -and -not $entryPoint.Groups['value'].Success)) {
            $issues.Add("${RelativePath}:$(Get-LineNumber -Text $text -Index $match.Index): native import must name its library and entry point as text")
            continue
        }

        $name = if ($entryPoint.Success) { $entryPoint.Groups['value'].Value } else { $match.Groups['name'].Value }
        Test-AllowlistEntry -Kind 'native' -Value "$($library.Groups['value'].Value -replace '\.dll$', '')!$name" -RelativePath $RelativePath -Text $text -Index $match.Groups['name'].Index
    }

    $number = '(?<value>0[xX][0-9A-Fa-f]+|\d+)'
    foreach ($rule in @(
        @{ Kind = 'class'; Block = 'SystemInformationClass'; Call = '(?:Nt|Zw)?(?:Query|Set)SystemInformation\s*\(\s*' },
        @{ Kind = 'control-code'; Block = 'Drive'; Call = 'DeviceIoControl\s*\([^,()]*,\s*' }
    )) {
        $pattern = "\b$($rule.Call)$number|\b(?:class|enum)\s+$($rule.Block)\b[^{;]*\{(?:[^{}=]*=\s*(?:(?:\([\w\s]+\)\s*)?$number)?)*"
        foreach ($capture in @([regex]::Matches($bare, $pattern) | ForEach-Object { $_.Groups['value'].Captures })) {
            $value = if ($capture.Value -match '^0x') { [Convert]::ToInt64($capture.Value, 16) } else { [long]$capture.Value }
            Test-AllowlistEntry -Kind $rule.Kind -Value "$value" -RelativePath $RelativePath -Text $text -Index $capture.Index
        }
    }

    foreach ($match in [regex]::Matches($bare, '\bProcess\s*\.\s*Start\b|\bnew\s+(?:System\s*\.\s*Diagnostics\s*\.\s*)?Process\b')) {
        Test-AllowlistEntry -Kind 'start-site' -Value $RelativePath -RelativePath $RelativePath -Text $text -Index $match.Index
    }

    # Elsewhere, words such as "timeout" are normal text
    $usesPrograms = $bare -match '\b(?:ProcessStartInfo|GetProcessesByName)\b|\bProcess\s*\.\s*Start\b'

    foreach ($literal in $literals) {
        $before = $bare.Substring([Math]::Max(0, $literal.Index - 80), [Math]::Min(80, $literal.Index))

        Test-SourceUrl -RelativePath $RelativePath -Text $text -Fragment $literal.Value -Offset $literal.Index

        if ($literal.Value -cmatch '^Se[A-Z]\w*Privilege$') {
            Test-AllowlistEntry -Kind 'privilege' -Value $literal.Value -RelativePath $RelativePath -Text $text -Index $literal.Index
        }

        if ($literal.Value -match '^(?:(?:HKEY_[A-Z_]+|HK[A-Z]{1,2})\\)?(?:Control Panel|HARDWARE|Keyboard Layout|SAM|SECURITY|SOFTWARE|SYSTEM)\\' -or
            $before -match '\b(?:CreateSubKey|DeleteSubKey|DeleteSubKeyTree|OpenSubKey|Registry\s*\.\s*(?:GetValue|SetValue))\s*\(\s*$') {
            Test-AllowlistEntry -Kind 'registry' -Value $literal.Value -RelativePath $RelativePath -Text $text -Index $literal.Index
        }

        if (-not $usesPrograms) {
            continue
        }

        $names = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        if ($before -match '(?:\bnew\s+ProcessStartInfo|\bProcess\s*\.\s*Start|\bGetProcessesByName)\s*\(\s*$|\bFileName\s*=\s*$' -and $literal.Value -notmatch '://' -and $literal.Value.Trim()) {
            [void]$names.Add((($literal.Value.Trim() -split '[\\/]')[-1] -replace '\.exe$', ''))
        }

        foreach ($match in $programPattern.Matches($literal.Value)) {
            [void]$names.Add($match.Groups['name'].Value)
        }

        foreach ($name in $names) {
            Test-AllowlistEntry -Kind 'process' -Value $name -RelativePath $RelativePath -Text $text -Index $literal.Index
        }
    }
}

# Covers the pattern forms in CODEOWNERS: a slash at the start ties a path to the root folder, and one at the end marks a folder
function ConvertTo-PathRegex {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Pattern
    )

    $start = if ($Pattern.TrimEnd('/').Contains('/')) { '^' } else { '(?:^|/)' }
    $end = if ($Pattern.EndsWith('/')) { '/' } else { '(?:/|$)' }
    return $start + [regex]::Escape($Pattern.Trim('/')).Replace('\*', '[^/]*') + $end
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

# Tools load these files even if nothing refers to them. Adding one could run code in the build, hide warnings, or give instructions to an agent
$loadedFiles = [ordered]@{
    'MSBuild or NuGet' = '\.(?:props|rsp|targets|user)$|(?:^|/)nuget\.config$'
    'the compiler' = '\.ruleset$|(?:^|/)\.globalconfig$|/\.editorconfig$'
    'an AI agent' = '(?:^|/)CLAUDE\.local\.md$|/(?:AGENTS|CLAUDE)\.md$|/\.(?:agents|claude|cursor)(?:/|$)'
}

$allowedPaths = '^\.git/|^src/nuget\.config$'
if ($env:CI -ne 'true') {
    # Local files of Visual Studio, Claude Code, the build, and package restores. A clean CI checkout has none, so there they are committed files
    $allowedPaths += '|^src/WinMemoryCleaner\.csproj\.user$|^src/packages/|^\.claude/|(?:^|/)(?:bin|node_modules|obj)/'
}

foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File -Force) {
    $rel = $file.FullName.Substring($root.Length + 1).Replace('\', '/')
    if ($rel -match $allowedPaths) {
        continue
    }

    foreach ($tool in $loadedFiles.Keys) {
        if ($rel -match $loadedFiles[$tool]) {
            $issues.Add("${rel}: not allowed here, because $tool loads it automatically")
        }
    }
}

# Read these paths from the Git index, because a checkout on Windows turns paths that differ only in case into one file
$trackedPaths = @()
$consoleEncoding = [Console]::OutputEncoding
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
    $trackedPaths = @((& git -C $root ls-files -z) -split "`0" | Where-Object { $_ })
} finally {
    [Console]::OutputEncoding = $consoleEncoding
}

if ($LASTEXITCODE -ne 0 -or $trackedPaths.Count -eq 0) {
    $issues.Add('git ls-files failed, so upper and lower case in paths was not checked')
}

$ownersFile = Join-Path $root '.github\CODEOWNERS'
$owners = @()
if (Test-Path -LiteralPath $ownersFile -PathType Leaf) {
    $owners = @([System.IO.File]::ReadAllLines($ownersFile) | Where-Object { $_ -match '^[^\s#]' } | ForEach-Object { ConvertTo-PathRegex -Pattern ($_ -split '\s+')[0] })
}

if ($owners.Count -eq 0) {
    $issues.Add('.github/CODEOWNERS: file is missing or has no entries, so protected paths were not checked')
}

$protectedPaths = $owners -join '|'
$spellings = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([System.StringComparer]::OrdinalIgnoreCase)
foreach ($path in $trackedPaths) {
    if ($path -match $protectedPaths -and $path -cnotmatch $protectedPaths) {
        $issues.Add("${path}: a protected path with different upper or lower case, so .github/CODEOWNERS does not cover it")
    }

    # Windows also merges folders, so compare every folder of the path
    $names = $path.Split('/')
    for ($i = 0; $i -lt $names.Length; $i++) {
        $part = $names[0..$i] -join '/'
        if (-not $spellings.ContainsKey($part)) {
            $spellings[$part] = New-Object 'System.Collections.Generic.HashSet[string]'
        }
        [void]$spellings[$part].Add($part)
    }
}

foreach ($spelling in $spellings.Values) {
    if ($spelling.Count -gt 1) {
        $issues.Add("$(@($spelling) -join ' and '): differ only in upper and lower case, so Windows treats them as one path")
    }
}

$allowlistFile = Join-Path $root '.agents\security-allowlist.md'
$allowlistCount = 0
$sourceFiles = @()

if (Test-Path -LiteralPath $allowlistFile -PathType Leaf) {
    $allowlist = Get-Allowlist -FullPath $allowlistFile
    foreach ($entries in $allowlist.Values) {
        $allowlistCount += $entries.Count
    }
}

if ($allowlistCount -eq 0) {
    $issues.Add("${allowlistName}: file is missing or has no entries, so src/ was not checked")
} else {
    # A clean CI checkout has no build output, so there a folder with such a name holds committed files
    $skippedFolders = if ($env:CI -eq 'true') { 'Test' } else { '\.vs|bin|obj|packages|Test' }
    $sourceRoot = Join-Path $root 'src'
    $sourceFiles = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -File | Where-Object {
        $_.Extension -in '.config', '.cs', '.csproj', '.json', '.manifest', '.xaml' -and
        $_.FullName.Substring($sourceRoot.Length) -notmatch "^\\(?:$skippedFolders)\\"
    } | Sort-Object FullName)

    foreach ($file in $sourceFiles) {
        $rel = 'src' + $file.FullName.Substring($sourceRoot.Length).Replace('\', '/')

        if ($file.Extension -eq '.cs') {
            Test-CSharpSource -FullPath $file.FullName -RelativePath $rel
        } else {
            $text = [System.IO.File]::ReadAllText($file.FullName, [System.Text.Encoding]::UTF8)
            $visible = [regex]::Replace($text, '<!--[\s\S]*?-->', { param($comment) $comment.Value -replace '[^\r\n]', ' ' })
            Test-SourceUrl -RelativePath $rel -Text $text -Fragment $visible -Offset 0
        }
    }
}

if ($issues.Count -gt 0) {
    $sortedIssues = @($issues | Sort-Object { $_.ToLowerInvariant() })
    foreach ($issue in $sortedIssues) {
        Write-Host "::error::$issue"
    }
    throw "Repository validation failed with $($sortedIssues.Count) issue(s)."
}

Write-Host "Validation passed: $($workflowFiles.Count) workflow(s), $($scriptFiles.Count) script(s), $($sourceFiles.Count) source file(s), $allowlistCount allowlist entries, 0 issues."
