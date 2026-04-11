param(
    [string]$ExePath = ".\CountMeUp.WinForms.DX11\bin\AnyCPU\Debug\net8.0-windows\CountMeUp.exe",
    [string]$ScreenshotsRoot = ".\docs\screenshots"
)

$ErrorActionPreference = 'Stop'

function Invoke-Capture {
    param(
        [Parameter(Mandatory = $true)]
        [string]$TargetDirectory,

        [Parameter(Mandatory = $true)]
        [int]$Width,

        [Parameter(Mandatory = $true)]
        [int]$Height
    )

    $resolvedDirectory = Join-Path $ScreenshotsRoot $TargetDirectory
    New-Item -ItemType Directory -Path $resolvedDirectory -Force | Out-Null
    Get-ChildItem -Path $resolvedDirectory -Filter '*.png' -File -ErrorAction SilentlyContinue | Remove-Item -Force

    Write-Host "Capturing $TargetDirectory at ${Width}x${Height}..."

    $arguments = @(
        '--capture-screens'
        '--dark-mode'
        '--screenshot-dir'
        $resolvedDirectory
        '--width'
        $Width
        '--height'
        $Height
    )

    & $ExePath @arguments

    if ($LASTEXITCODE -ne 0) {
        throw "Screenshot capture failed for $TargetDirectory with exit code $LASTEXITCODE."
    }
}

if (-not (Test-Path $ExePath)) {
    throw "Count Me Up executable not found at '$ExePath'. Build CountMeUp.WinForms.DX11 first or pass -ExePath explicitly."
}

Invoke-Capture -TargetDirectory 'desktop-landscape-dark' -Width 1366 -Height 768
Invoke-Capture -TargetDirectory 'mobile-landscape-dark' -Width 1280 -Height 720
Invoke-Capture -TargetDirectory 'mobile-portrait-dark' -Width 720 -Height 1280

Write-Host 'Dark-mode screenshot capture completed.'
