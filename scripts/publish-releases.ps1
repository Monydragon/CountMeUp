[CmdletBinding()]
param(
    [string]$Configuration = "Release"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
[xml]$props = Get-Content -Path (Join-Path $repoRoot "Directory.Build.props")
$version = $props.Project.PropertyGroup.Version
if ([string]::IsNullOrWhiteSpace($version)) {
    throw "Could not resolve Version from Directory.Build.props."
}

$releaseRoot = Join-Path $repoRoot "artifacts\releases\v$version"
$publishRoot = Join-Path $releaseRoot "publish"
$zipRoot = Join-Path $releaseRoot "zips"

if (Test-Path $releaseRoot) {
    Remove-Item -LiteralPath $releaseRoot -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $publishRoot | Out-Null
New-Item -ItemType Directory -Force -Path $zipRoot | Out-Null

function Invoke-DotNet {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    Write-Host ""
    Write-Host ("> dotnet " + ($Arguments -join " ")) -ForegroundColor Cyan
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet command failed: dotnet $($Arguments -join ' ')"
    }
}

function New-ZipFromFolder {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SourceFolder,
        [Parameter(Mandatory = $true)]
        [string]$DestinationZip
    )

    if (Test-Path $DestinationZip) {
        Remove-Item -LiteralPath $DestinationZip -Force
    }

    Compress-Archive -Path (Join-Path $SourceFolder "*") -DestinationPath $DestinationZip -CompressionLevel Optimal
}

function Write-ReleaseNotes {
    $notes = @(
        "Count Me Up v$version",
        "",
        "Publish layout:",
        "publish\web",
        "publish\windows",
        "publish\linux",
        "publish\android",
        "",
        "Zip packages:",
        (Get-ChildItem -Path $zipRoot -File | Sort-Object Name | ForEach-Object { $_.Name })
    )

    Set-Content -Path (Join-Path $releaseRoot "RELEASES.txt") -Value $notes
}

$webOut = Join-Path $publishRoot "web"
$windowsOut = Join-Path $publishRoot "windows"
$linuxOut = Join-Path $publishRoot "linux"
$androidOut = Join-Path $publishRoot "android"

New-Item -ItemType Directory -Force -Path $webOut, $windowsOut, $linuxOut, $androidOut | Out-Null

Invoke-DotNet @(
    "publish",
    (Join-Path $repoRoot "CountMeUp.Blazor.GL\CountMeUp.Blazor.GL.csproj"),
    "-c", $Configuration,
    "-o", $webOut
)

Invoke-DotNet @(
    "publish",
    (Join-Path $repoRoot "CountMeUp.WinForms.DX11\CountMeUp.WinForms.DX11.csproj"),
    "-c", $Configuration,
    "-r", "win-x64",
    "--self-contained", "true",
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-o", $windowsOut
)

Invoke-DotNet @(
    "publish",
    (Join-Path $repoRoot "CountMeUp.SDL2.GL\CountMeUp.SDL2.GL.csproj"),
    "-c", $Configuration,
    "-r", "linux-x64",
    "--self-contained", "false",
    "-p:PublishAot=false",
    "-p:PublishTrimmed=false",
    "-o", $linuxOut
)

Invoke-DotNet @(
    "publish",
    (Join-Path $repoRoot "CountMeUp.Android.GL\CountMeUp.Android.GL.csproj"),
    "-c", $Configuration
)

$androidSourceRoot = Join-Path $repoRoot "CountMeUp.Android.GL\bin\$Configuration\net10.0-android"
Get-ChildItem -Path $androidSourceRoot -File -Include *.apk, *.aab | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $androidOut $_.Name) -Force
}

$androidPublishDir = Join-Path $androidSourceRoot "publish"
if (Test-Path $androidPublishDir) {
    New-Item -ItemType Directory -Force -Path (Join-Path $androidOut "publish") | Out-Null
    Copy-Item -Path (Join-Path $androidPublishDir "*") -Destination (Join-Path $androidOut "publish") -Recurse -Force
}

New-ZipFromFolder -SourceFolder $webOut -DestinationZip (Join-Path $zipRoot "CountMeUp-web-v$version.zip")
New-ZipFromFolder -SourceFolder $windowsOut -DestinationZip (Join-Path $zipRoot "CountMeUp-windows-win-x64-v$version.zip")
New-ZipFromFolder -SourceFolder $linuxOut -DestinationZip (Join-Path $zipRoot "CountMeUp-linux-linux-x64-v$version.zip")
New-ZipFromFolder -SourceFolder $androidOut -DestinationZip (Join-Path $zipRoot "CountMeUp-android-v$version.zip")

Write-ReleaseNotes

Write-Host ""
Write-Host "Release packages are ready in $releaseRoot" -ForegroundColor Green
