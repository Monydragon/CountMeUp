[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Version,
    [switch]$GenerateAndroidSigning
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Get-RepoRoot {
    return Split-Path -Parent $PSScriptRoot
}

function Get-AppVersion {
    param(
        [Parameter(Mandatory = $true)]
        [string]$PropsPath
    )

    [xml]$props = Get-Content -LiteralPath $PropsPath
    $version = $props.Project.PropertyGroup.Version
    if ([string]::IsNullOrWhiteSpace($version)) {
        throw "Could not resolve Version from $PropsPath."
    }

    return $version
}

function New-RandomSecret {
    param(
        [int]$Length = 24
    )

    $chars = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!@$%*_-+=".ToCharArray()
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $bytes = New-Object byte[] ($Length * 2)
    $rng.GetBytes($bytes)
    $builder = New-Object System.Text.StringBuilder

    for ($i = 0; $i -lt $Length; $i++) {
        [void]$builder.Append($chars[$bytes[$i] % $chars.Length])
    }

    return $builder.ToString()
}

function Get-AndroidSigningConfigPath {
    param(
        [Parameter(Mandatory = $true)]
        [string]$RepoRoot
    )

    return Join-Path $RepoRoot "artifacts\signing\android-release-signing.json"
}

function Initialize-AndroidSigning {
    param(
        [Parameter(Mandatory = $true)]
        [string]$RepoRoot,
        [switch]$Generate
    )

    $configPath = Get-AndroidSigningConfigPath -RepoRoot $RepoRoot
    $configDirectory = Split-Path -Parent $configPath
    New-Item -ItemType Directory -Force -Path $configDirectory | Out-Null

    if (Test-Path -LiteralPath $configPath) {
        $existing = Get-Content -LiteralPath $configPath | ConvertFrom-Json
        if ($existing.keyPassword -ne $existing.storePassword) {
            $existing.keyPassword = $existing.storePassword
            $existing | ConvertTo-Json | Set-Content -LiteralPath $configPath
        }

        return $existing
    }

    if (-not $Generate) {
        throw "Android signing is not configured. Run '.\scripts\publish-releases.ps1 -GenerateAndroidSigning' once to create a local upload keystore."
    }

    $keystorePath = Join-Path $configDirectory "CountMeUp.Release.keystore"
    $storePassword = New-RandomSecret
    $keyPassword = $storePassword
    $alias = "countmeup-upload"
    $dname = "CN=Count Me Up, OU=Release, O=Count Me Up, L=Chicago, S=Illinois, C=US"

    & keytool -genkeypair `
        -v `
        -keystore $keystorePath `
        -storetype PKCS12 `
        -storepass $storePassword `
        -keypass $keyPassword `
        -alias $alias `
        -keyalg RSA `
        -keysize 4096 `
        -validity 10000 `
        -dname $dname

    if ($LASTEXITCODE -ne 0) {
        throw "Failed to generate Android release keystore."
    }

    $config = [ordered]@{
        keystorePath   = $keystorePath
        storePassword  = $storePassword
        keyAlias       = $alias
        keyPassword    = $keyPassword
    }

    $config | ConvertTo-Json | Set-Content -LiteralPath $configPath
    return [pscustomobject]$config
}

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

function Clear-AndroidPackageArtifacts {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ProjectDirectory
    )

    Get-ChildItem -Path (Join-Path $ProjectDirectory "bin") -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -like "*.aab" -or $_.Name -like "*.apk" -or $_.Name -like "*.idsig" } |
        Remove-Item -Force -ErrorAction SilentlyContinue
}

function Clear-AndroidReleaseStagingArtifacts {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ReleaseDirectory
    )

    Get-ChildItem -Path $ReleaseDirectory -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object {
            $_.Name -like "*-Signed.aab" -or
            $_.Name -like "*-Signed.apk" -or
            $_.Name -like "*.idsig"
        } |
        Remove-Item -Force -ErrorAction SilentlyContinue
}

function Find-ApkSigner {
    $candidates = @(
        "C:\Program Files (x86)\Android\android-sdk\build-tools",
        (Join-Path $env:LOCALAPPDATA "Android\Sdk\build-tools")
    ) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) -and (Test-Path -LiteralPath $_) }

    foreach ($root in $candidates) {
        $match = Get-ChildItem -LiteralPath $root -Directory |
            Sort-Object Name -Descending |
            ForEach-Object { Join-Path $_.FullName "apksigner.bat" } |
            Where-Object { Test-Path -LiteralPath $_ } |
            Select-Object -First 1

        if ($match) {
            return $match
        }
    }

    throw "Unable to find apksigner.bat in the local Android SDK build-tools folders."
}

function Find-AndroidPackageArtifact {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SearchRoot,
        [Parameter(Mandatory = $true)]
        [string]$Extension
    )

    $artifact = Get-ChildItem -Path $SearchRoot -Recurse -File -Filter "*$Extension" -ErrorAction SilentlyContinue |
        Where-Object { $_.BaseName -notlike "*-Signed" } |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -First 1

    if ($null -eq $artifact) {
        throw "Unable to find an unsigned Android package '$Extension' under $SearchRoot."
    }

    return $artifact.FullName
}

function Sign-Aab {
    param(
        [Parameter(Mandatory = $true)]
        [string]$UnsignedPath,
        [Parameter(Mandatory = $true)]
        [string]$SignedPath,
        [Parameter(Mandatory = $true)]
        [object]$Signing
    )

    if (Test-Path -LiteralPath $SignedPath) {
        Remove-Item -LiteralPath $SignedPath -Force
    }

    $args = @(
        "-sigalg", "SHA256withRSA",
        "-digestalg", "SHA-256",
        "-keystore", $Signing.keystorePath,
        "-storepass", $Signing.storePassword,
        "-keypass", $Signing.keyPassword,
        "-signedjar", $SignedPath,
        $UnsignedPath,
        $Signing.keyAlias
    )

    & jarsigner @args
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to sign Android App Bundle."
    }
}

function Sign-Apk {
    param(
        [Parameter(Mandatory = $true)]
        [string]$UnsignedPath,
        [Parameter(Mandatory = $true)]
        [string]$SignedPath,
        [Parameter(Mandatory = $true)]
        [object]$Signing
    )

    if (Test-Path -LiteralPath $SignedPath) {
        Remove-Item -LiteralPath $SignedPath -Force
    }

    $apksigner = Find-ApkSigner
    $passwordDirectory = Split-Path -Parent $Signing.keystorePath
    $storePasswordFile = Join-Path $passwordDirectory "android-storepass.txt"
    $keyPasswordFile = Join-Path $passwordDirectory "android-keypass.txt"

    try {
        Set-Content -LiteralPath $storePasswordFile -Value $Signing.storePassword
        Set-Content -LiteralPath $keyPasswordFile -Value $Signing.keyPassword

        $args = @(
            "sign",
            "--ks", $Signing.keystorePath,
            "--ks-key-alias", $Signing.keyAlias,
            "--ks-pass", "file:$storePasswordFile",
            "--key-pass", "file:$keyPasswordFile",
            "--in", $UnsignedPath,
            "--out", $SignedPath,
            "--v1-signing-enabled", "true",
            "--v2-signing-enabled", "true",
            "--v3-signing-enabled", "true"
        )

        & $apksigner @args
        if ($LASTEXITCODE -ne 0) {
            throw "Failed to sign Android APK."
        }
    }
    finally {
        Remove-Item -LiteralPath $storePasswordFile, $keyPasswordFile -Force -ErrorAction SilentlyContinue
    }
}

function New-ZipFromFolder {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SourceFolder,
        [Parameter(Mandatory = $true)]
        [string]$DestinationZip
    )

    if (Test-Path -LiteralPath $DestinationZip) {
        Remove-Item -LiteralPath $DestinationZip -Force
    }

    Compress-Archive -Path (Join-Path $SourceFolder "*") -DestinationPath $DestinationZip -CompressionLevel Optimal
}

function Write-ReleaseNotes {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ReleaseRoot,
        [Parameter(Mandatory = $true)]
        [string]$ZipRoot,
        [Parameter(Mandatory = $true)]
        [string]$Version
    )

    $notes = @(
        "Count Me Up v$Version",
        "",
        "Publish layout:",
        "publish\web",
        "publish\windows",
        "publish\linux",
        "publish\android",
        "",
        "Zip packages:",
        (Get-ChildItem -Path $ZipRoot -File | Sort-Object Name | ForEach-Object { $_.Name })
    )

    Set-Content -Path (Join-Path $ReleaseRoot "RELEASES.txt") -Value $notes
}

$repoRoot = Get-RepoRoot
if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = Get-AppVersion -PropsPath (Join-Path $repoRoot "Directory.Build.props")
}

$releaseRoot = Join-Path $repoRoot "artifacts\releases\v$Version"
$publishRoot = Join-Path $releaseRoot "publish"
$zipRoot = Join-Path $releaseRoot "zips"

if (Test-Path -LiteralPath $releaseRoot) {
    Remove-Item -LiteralPath $releaseRoot -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $publishRoot, $zipRoot | Out-Null

$webOut = Join-Path $publishRoot "web"
$windowsOut = Join-Path $publishRoot "windows"
$linuxOut = Join-Path $publishRoot "linux"
$androidOut = Join-Path $publishRoot "android"
$androidApkOut = Join-Path $androidOut "apk"
$androidAabOut = Join-Path $androidOut "aab"
$androidProjectDir = Join-Path $repoRoot "CountMeUp.Android.GL"

New-Item -ItemType Directory -Force -Path $webOut, $windowsOut, $linuxOut, $androidOut, $androidApkOut, $androidAabOut | Out-Null

$androidSigning = Initialize-AndroidSigning -RepoRoot $repoRoot -Generate:$GenerateAndroidSigning
Clear-AndroidPackageArtifacts -ProjectDirectory $androidProjectDir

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
    (Join-Path $androidProjectDir "CountMeUp.Android.GL.csproj"),
    "-c", $Configuration,
    "-f", "net10.0-android",
    "-p:AndroidPackageFormat=apk",
    "-p:AndroidKeyStore=false",
    "-o", $androidApkOut
)

Clear-AndroidPackageArtifacts -ProjectDirectory $androidProjectDir

Invoke-DotNet @(
    "publish",
    (Join-Path $androidProjectDir "CountMeUp.Android.GL.csproj"),
    "-c", $Configuration,
    "-f", "net10.0-android",
    "-p:AndroidPackageFormat=aab",
    "-p:AndroidKeyStore=false",
    "-o", $androidAabOut
)

$unsignedApk = Find-AndroidPackageArtifact -SearchRoot $androidApkOut -Extension ".apk"
$unsignedAab = Find-AndroidPackageArtifact -SearchRoot $androidAabOut -Extension ".aab"
$signedAab = Join-Path $androidOut "CountMeUp-v$Version-release.aab"
$signedApk = Join-Path $androidOut "CountMeUp-v$Version-release.apk"

Sign-Aab -UnsignedPath $unsignedAab -SignedPath $signedAab -Signing $androidSigning
Sign-Apk -UnsignedPath $unsignedApk -SignedPath $signedApk -Signing $androidSigning
Clear-AndroidReleaseStagingArtifacts -ReleaseDirectory $androidOut

if (-not (Test-Path -LiteralPath $signedAab)) {
    throw "Signed Android App Bundle was not created."
}

New-ZipFromFolder -SourceFolder $webOut -DestinationZip (Join-Path $zipRoot "CountMeUp-web-v$Version.zip")
New-ZipFromFolder -SourceFolder $windowsOut -DestinationZip (Join-Path $zipRoot "CountMeUp-windows-win-x64-v$Version.zip")
New-ZipFromFolder -SourceFolder $linuxOut -DestinationZip (Join-Path $zipRoot "CountMeUp-linux-linux-x64-v$Version.zip")
New-ZipFromFolder -SourceFolder $androidOut -DestinationZip (Join-Path $zipRoot "CountMeUp-android-v$Version.zip")

Write-ReleaseNotes -ReleaseRoot $releaseRoot -ZipRoot $zipRoot -Version $Version

Write-Host ""
Write-Host "Release packages are ready in $releaseRoot" -ForegroundColor Green
Write-Host "Google Play bundle: $signedAab" -ForegroundColor Green
