param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$ProjectPath = '.\CountMeUp.WinForms.DX11\CountMeUp.WinForms.DX11.csproj',

    [string]$ScreenshotsRoot = '.\docs\screenshots',

    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

function Resolve-ExecutablePath {
    param(
        [Parameter(Mandatory = $true)]
        [string]$BuildConfiguration
    )

    return Join-Path ".\CountMeUp.WinForms.DX11\bin\AnyCPU\$BuildConfiguration\net8.0-windows" 'CountMeUp.exe'
}

function Invoke-Capture {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ExePath,

        [Parameter(Mandatory = $true)]
        [string]$TargetDirectory,

        [Parameter(Mandatory = $true)]
        [int]$Width,

        [Parameter(Mandatory = $true)]
        [int]$Height,

        [switch]$DarkMode
    )

    $resolvedDirectory = Join-Path $ScreenshotsRoot $TargetDirectory
    New-Item -ItemType Directory -Path $resolvedDirectory -Force | Out-Null
    Get-ChildItem -Path $resolvedDirectory -Filter '*.png' -File -ErrorAction SilentlyContinue | Remove-Item -Force

    $modeLabel = if ($DarkMode) { 'dark' } else { 'light' }
    Write-Host "Capturing $modeLabel screenshots for $TargetDirectory at ${Width}x${Height}..."

    $arguments = @(
        '--capture-screens'
        '--screenshot-dir'
        $resolvedDirectory
        '--width'
        $Width
        '--height'
        $Height
    )

    if ($DarkMode) {
        $arguments += '--dark-mode'
    }

    & $ExePath @arguments

    if ($LASTEXITCODE -ne 0) {
        throw "Screenshot capture failed for $TargetDirectory with exit code $LASTEXITCODE."
    }
}

if (-not $SkipBuild) {
    Write-Host "Building CountMeUp.WinForms.DX11 ($Configuration)..."
    dotnet build $ProjectPath -c $Configuration

    if ($LASTEXITCODE -ne 0) {
        throw 'Build failed. Promotional screenshot capture aborted.'
    }
}

$exePath = Resolve-ExecutablePath -BuildConfiguration $Configuration

if (-not (Test-Path $exePath)) {
    throw "Count Me Up executable not found at '$exePath'. Build CountMeUp.WinForms.DX11 first or choose a different configuration."
}

$captures = @(
    @{ Name = 'desktop-landscape'; Width = 1366; Height = 768 },
    @{ Name = 'mobile-landscape'; Width = 1280; Height = 720 },
    @{ Name = 'mobile-portrait'; Width = 720; Height = 1280 }
)

foreach ($capture in $captures) {
    Invoke-Capture -ExePath $exePath -TargetDirectory $capture.Name -Width $capture.Width -Height $capture.Height
    Invoke-Capture -ExePath $exePath -TargetDirectory ($capture.Name + '-dark') -Width $capture.Width -Height $capture.Height -DarkMode
}

Write-Host 'Promotional screenshot capture completed for light and dark sets.'
