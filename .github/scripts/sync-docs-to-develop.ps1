param(
    [string]$SourceRef = 'origin/main',
    [string]$TargetBranch = 'develop',
    [string[]]$AuthoritativePaths = @('CHANGELOG.md', 'docs/assets/images'),
    [string[]]$MergeablePaths = @('docs/index.html', 'README.md'),
    [string]$BeforeSha = '',
    [string]$AfterSha = '',
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-GitProbe {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $null = & git @Arguments 2>&1
        return ($LASTEXITCODE -eq 0)
    } finally {
        $ErrorActionPreference = $prevEap
    }
}

function Invoke-GitChecked {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments,
        [Parameter(Mandatory = $true)]
        [string]$ErrorMessage
    )

    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = @(& git @Arguments 2>&1)
        if ($LASTEXITCODE -ne 0) {
            $detail = ($output | ForEach-Object { $_.ToString() }) -join "`n"
            throw "$ErrorMessage`n$detail"
        }
        return ,$output
    } finally {
        $ErrorActionPreference = $prevEap
    }
}

function Test-PathMatchesRule {
    param(
        [Parameter(Mandatory = $true)]
        [string]$CandidatePath,
        [Parameter(Mandatory = $true)]
        [string[]]$Rules
    )

    $normalized = $CandidatePath.Replace('\', '/').TrimStart('./')
    foreach ($rule in $Rules) {
        $normRule = $rule.Replace('\', '/').Trim('/')
        if ($normalized -ieq $normRule -or $normalized.StartsWith("$normRule/", [System.StringComparison]::OrdinalIgnoreCase)) {
            return $true
        }
    }

    return $false
}

$remoteDevelop = Invoke-GitChecked -Arguments @('ls-remote', '--heads', 'origin', $TargetBranch) -ErrorMessage "Failed to query remote branch '$TargetBranch'."
if ([string]::IsNullOrWhiteSpace((($remoteDevelop | ForEach-Object { $_.ToString() }) -join ''))) {
    Write-Host "Remote branch '$TargetBranch' does not exist. Skipping doc sync."
    return
}

[void](Invoke-GitChecked -Arguments @('fetch', 'origin', 'main', $TargetBranch) -ErrorMessage 'Failed to fetch origin branches.')
[void](Invoke-GitChecked -Arguments @('checkout', '-B', $TargetBranch, "origin/$TargetBranch") -ErrorMessage "Failed to checkout '$TargetBranch'.")

if (Invoke-GitProbe -Arguments @('merge-base', '--is-ancestor', 'HEAD', $SourceRef)) {
    $aheadOut = Invoke-GitChecked -Arguments @('rev-list', '--count', "HEAD..$SourceRef") -ErrorMessage 'Failed to count commits ahead.'
    $aheadCount = [int](($aheadOut | ForEach-Object { $_.ToString() }) -join '').Trim()
    if ($aheadCount -eq 0) {
        Write-Host "'$TargetBranch' is already up to date with '$SourceRef'."
        return
    }

    [void](Invoke-GitChecked -Arguments @('merge', '--ff-only', $SourceRef) -ErrorMessage "Fast-forward merge from '$SourceRef' into '$TargetBranch' failed.")

    if ($DryRun) {
        Write-Host "DryRun: fast-forwarded '$TargetBranch' to '$SourceRef' ($aheadCount commit(s))."
        return
    }

    [void](Invoke-GitChecked -Arguments @('push', 'origin', $TargetBranch) -ErrorMessage "Failed to push fast-forwarded '$TargetBranch' to origin.")
    Write-Host "Fast-forwarded '$TargetBranch' to '$SourceRef' ($aheadCount commit(s))."
    return
}

$candidateFiles = New-Object 'System.Collections.Generic.List[string]'
$useCommitRange = -not [string]::IsNullOrWhiteSpace($BeforeSha) -and -not [string]::IsNullOrWhiteSpace($AfterSha) -and $BeforeSha -notmatch '^0+$'

if ($useCommitRange) {
    $changed = Invoke-GitChecked -Arguments @('diff', '--name-only', $BeforeSha, $AfterSha) -ErrorMessage "Failed to list changed files between $BeforeSha and $AfterSha."
    foreach ($file in $changed) {
        $text = $file.ToString().Trim()
        if (-not [string]::IsNullOrWhiteSpace($text)) {
            $candidateFiles.Add($text)
        }
    }
} else {
    $diffArgs = New-Object 'System.Collections.Generic.List[string]'
    $diffArgs.Add('diff')
    $diffArgs.Add('--name-only')
    $diffArgs.Add('HEAD')
    $diffArgs.Add($SourceRef)
    $diffArgs.Add('--')
    foreach ($rule in @($AuthoritativePaths + $MergeablePaths)) {
        $diffArgs.Add($rule)
    }

    $changed = Invoke-GitChecked -Arguments ($diffArgs.ToArray()) -ErrorMessage "Failed to diff '$TargetBranch' against '$SourceRef'."
    foreach ($file in $changed) {
        $text = $file.ToString().Trim()
        if (-not [string]::IsNullOrWhiteSpace($text)) {
            $candidateFiles.Add($text)
        }
    }
}

$filteredFiles = @(
    $candidateFiles |
        Where-Object {
            (Test-PathMatchesRule -CandidatePath $_ -Rules $AuthoritativePaths) -or
            (Test-PathMatchesRule -CandidatePath $_ -Rules $MergeablePaths)
        } |
        Sort-Object { $_.ToLowerInvariant() } -Unique
)

if ($filteredFiles.Count -eq 0) {
    Write-Host 'No documentation or screenshot files changed to sync.'
    return
}

$mergeBaseOut = Invoke-GitChecked -Arguments @('merge-base', 'HEAD', $SourceRef) -ErrorMessage "Could not determine merge-base between '$TargetBranch' and '$SourceRef'."
$mergeBase = (($mergeBaseOut | ForEach-Object { $_.ToString() }) -join '').Trim()

$syncedFiles = New-Object 'System.Collections.Generic.List[string]'

foreach ($file in $filteredFiles) {
    $isAuthoritative = Test-PathMatchesRule -CandidatePath $file -Rules $AuthoritativePaths
    $existsInSource = Invoke-GitProbe -Arguments @('cat-file', '-e', "${SourceRef}:$file")

    if ($isAuthoritative) {
        if ($existsInSource) {
            [void](Invoke-GitChecked -Arguments @('checkout', $SourceRef, '--', $file) -ErrorMessage "Failed to checkout authoritative file '$file' from '$SourceRef'.")
        } else {
            [void](Invoke-GitChecked -Arguments @('rm', '-f', '--ignore-unmatch', '--', $file) -ErrorMessage "Failed to remove deleted authoritative file '$file'.")
        }
        $syncedFiles.Add($file)
        continue
    }

    $developUntouched = Invoke-GitProbe -Arguments @('diff', '--quiet', $mergeBase, 'HEAD', '--', $file)
    if ($developUntouched) {
        if ($existsInSource) {
            [void](Invoke-GitChecked -Arguments @('checkout', $SourceRef, '--', $file) -ErrorMessage "Failed to checkout '$file' from '$SourceRef'.")
            $syncedFiles.Add($file)
        }
        continue
    }

    $patchFile = [System.IO.Path]::GetTempFileName()
    try {
        $patchContent = Invoke-GitChecked -Arguments @('diff', $mergeBase, $SourceRef, '--', $file) -ErrorMessage "Failed to generate patch for '$file'."
        if ($patchContent.Count -eq 0) {
            continue
        }

        $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
        $patchText = (($patchContent | ForEach-Object { $_.ToString() }) -join "`n") + "`n"
        [System.IO.File]::WriteAllText($patchFile, $patchText, $utf8NoBom)

        if (Invoke-GitProbe -Arguments @('apply', '--check', $patchFile)) {
            [void](Invoke-GitChecked -Arguments @('apply', $patchFile) -ErrorMessage "Failed to apply clean patch for '$file'.")
            [void](Invoke-GitChecked -Arguments @('add', '--', $file) -ErrorMessage "Failed to stage '$file'.")
            $syncedFiles.Add($file)
        } else {
            Write-Host "::warning::Skipped syncing '$file' to '$TargetBranch' because both branches modified overlapping lines."
        }
    } finally {
        if (Test-Path -LiteralPath $patchFile) {
            Remove-Item -LiteralPath $patchFile -Force -ErrorAction SilentlyContinue
        }
    }
}

if (Invoke-GitProbe -Arguments @('diff', '--cached', '--quiet')) {
    Write-Host "No net documentation or asset changes to commit on '$TargetBranch'."
    return
}

if ($DryRun) {
    Write-Host "DryRun: staged $($syncedFiles.Count) file(s) for sync to '$TargetBranch': $($syncedFiles -join ', ')"
    return
}

[void](Invoke-GitChecked -Arguments @('commit', '-m', 'chore(docs): sync post-release assets from main [skip ci]') -ErrorMessage "Failed to commit synced documentation assets on '$TargetBranch'.")
[void](Invoke-GitChecked -Arguments @('push', 'origin', $TargetBranch) -ErrorMessage "Failed to push synced documentation assets to '$TargetBranch'.")

Write-Host "Synced $($syncedFiles.Count) file(s) from '$SourceRef' to '$TargetBranch': $($syncedFiles -join ', ')"
