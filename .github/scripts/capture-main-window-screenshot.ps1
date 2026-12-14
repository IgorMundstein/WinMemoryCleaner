param(
    [Parameter(Mandatory = $true)]
    [string]$ExecutablePath,
    [Parameter(Mandatory = $true)]
    [string]$OutputPath,
    [string]$RawOutputPath = 'main-window-raw.png',
    [string]$IndexHtmlPath = '',
    [string]$Version = '',
    [int]$MaxWaitMs = 30000,
    [switch]$SkipImageMagick
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $ExecutablePath -PathType Leaf)) {
    throw "Executable not found: $ExecutablePath"
}

if (-not [string]::IsNullOrWhiteSpace($Version) -and $Version.Trim() -notmatch '^\d+\.\d+\.\d+$') {
    throw "Invalid stable release version '$Version'. Expected Major.Minor.Patch (e.g., 3.0.9)."
}

$resolvedExe = (Resolve-Path -LiteralPath $ExecutablePath).Path
$versionInfo = (Get-Item -LiteralPath $resolvedExe).VersionInfo
$productVersion = if ([string]::IsNullOrWhiteSpace($versionInfo.ProductVersion)) { '' } else { $versionInfo.ProductVersion.Trim() }
if ($productVersion -match '(?i)beta|alpha|rc|preview|-') {
    throw "Refusing to capture documentation screenshot from pre-release binary (ProductVersion='$productVersion')."
}

Add-Type -AssemblyName System.Drawing
$win32Type = 'WinMemoryCleanerScreenshotNative'
if (-not ([System.Management.Automation.PSTypeName]$win32Type).Type) {
    $nativeCode = @'
using System;
using System.Runtime.InteropServices;

public static class WinMemoryCleanerScreenshotNative
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, ref RECT rect);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
}
'@
    Add-Type -TypeDefinition $nativeCode -Language CSharp
}

$process = $null
$bitmap = $null
$graphics = $null

try {
    $process = Start-Process -FilePath $resolvedExe -PassThru
    $elapsed = 0

    while ($process.MainWindowHandle -eq [IntPtr]::Zero -and $elapsed -lt $MaxWaitMs) {
        if ($process.HasExited) {
            throw "Process exited prematurely with exit code $($process.ExitCode)."
        }

        Start-Sleep -Milliseconds 200
        $process.Refresh()
        $elapsed += 200
    }

    if ($process.MainWindowHandle -eq [IntPtr]::Zero) {
        throw "Main window handle was not created within $MaxWaitMs ms."
    }

    [void][WinMemoryCleanerScreenshotNative]::SetForegroundWindow($process.MainWindowHandle)
    Start-Sleep -Milliseconds 300

    $rect = New-Object WinMemoryCleanerScreenshotNative+RECT
    if (-not [WinMemoryCleanerScreenshotNative]::GetWindowRect($process.MainWindowHandle, [ref]$rect)) {
        throw 'GetWindowRect failed for main window.'
    }

    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) {
        throw "Invalid captured window dimensions: ${width}x${height}."
    }

    $bitmap = New-Object System.Drawing.Bitmap($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, (New-Object System.Drawing.Size($width, $height)))
    $bitmap.Save($RawOutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
} finally {
    if ($null -ne $graphics) {
        $graphics.Dispose()
    }
    if ($null -ne $bitmap) {
        $bitmap.Dispose()
    }
    if ($null -ne $process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
    }
}

if (-not (Test-Path -LiteralPath $RawOutputPath -PathType Leaf) -or (Get-Item -LiteralPath $RawOutputPath).Length -le 0) {
    throw "Raw screenshot was not created: $RawOutputPath"
}

$outputDir = Split-Path -Parent $OutputPath
if (-not [string]::IsNullOrWhiteSpace($outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

if ($SkipImageMagick) {
    Copy-Item -LiteralPath $RawOutputPath -Destination $OutputPath -Force
} else {
    $magickCmd = Get-Command magick -ErrorAction SilentlyContinue
    if ($null -eq $magickCmd) {
        throw 'ImageMagick (magick) not found in PATH.'
    }

    $imageInfo = & $magickCmd.Source identify -format '%w %h' $RawOutputPath
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($imageInfo)) {
        throw "Failed to inspect image dimensions via magick identify for $RawOutputPath."
    }

    $parts = $imageInfo.Trim() -split '\s+'
    $imgWidth = [int]$parts[0]
    $imgHeight = [int]$parts[1]
    if ($imgWidth -le 0 -or $imgHeight -le 0) {
        throw "Invalid image dimensions returned by ImageMagick: $imageInfo"
    }

    $minDim = [Math]::Min($imgWidth, $imgHeight)
    $radius = [Math]::Max(10, [Math]::Min(24, [int]($minDim / 50)))
    $rightEdge = $imgWidth - 1
    $bottomEdge = $imgHeight - 1

    & $magickCmd.Source $RawOutputPath '(' -size "${imgWidth}x${imgHeight}" 'xc:none' -fill 'white' -draw "roundrectangle 0,0,$rightEdge,$bottomEdge,$radius,$radius" ')' -compose 'DstIn' -composite $OutputPath
    if ($LASTEXITCODE -ne 0) {
        throw "ImageMagick processing failed with exit code $LASTEXITCODE."
    }
}

if (-not (Test-Path -LiteralPath $OutputPath -PathType Leaf) -or (Get-Item -LiteralPath $OutputPath).Length -le 0) {
    throw "Processed screenshot was not created: $OutputPath"
}

if (-not [string]::IsNullOrWhiteSpace($IndexHtmlPath)) {
    if ([string]::IsNullOrWhiteSpace($Version)) {
        throw 'Version is required when updating IndexHtmlPath.'
    }
    if (-not (Test-Path -LiteralPath $IndexHtmlPath -PathType Leaf)) {
        throw "Index HTML file not found: $IndexHtmlPath"
    }

    $cleanVersion = $Version.Trim()
    $htmlContent = [System.IO.File]::ReadAllText($IndexHtmlPath, [System.Text.Encoding]::UTF8)
    $pattern = 'src="./assets/images/main-window\.png(\?v=[^"]*)?"'
    $replacement = "src=`"./assets/images/main-window.png?v=$cleanVersion`""

    if (-not [System.Text.RegularExpressions.Regex]::IsMatch($htmlContent, $pattern)) {
        throw "Could not find main-window.png reference in $IndexHtmlPath."
    }

    $updatedHtml = [System.Text.RegularExpressions.Regex]::Replace($htmlContent, $pattern, $replacement)
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($IndexHtmlPath, $updatedHtml, $utf8NoBom)
}

Write-Host "Captured and processed main window screenshot at $OutputPath."
