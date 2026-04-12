# Count Me Up

Count Me Up is a bright counting game for early money practice with real U.S. currency sprite references.

This first pass mirrors the overall feel of `Shape Me Up`:

- chunky pixel-style presentation
- light and dark themes
- big touch-friendly cards and dialogs
- web, desktop, and Android targets with shared game logic
- baby-step U.S. money lessons that start with coins and grow toward simple bills
- a `CountMeUpContent` content pipeline for shared sprite assets
- automated WinForms screenshot capture for desktop and mobile layout review

The current gameplay focuses on counting a shown set of money pieces and choosing the matching total.

Useful commands:

```powershell
pwsh ./scripts/Import-CurrencySprites.ps1
```

```powershell
.\CountMeUp.WinForms.DX11\bin\AnyCPU\Debug\net8.0-windows\CountMeUp.exe --capture-screens --screenshot-dir .\docs\screenshots\desktop-landscape --width 1366 --height 768
```

Android release build:

```powershell
.\scripts\publish-releases.ps1 -GenerateAndroidSigning
```

After the first run, the same command without `-GenerateAndroidSigning` will reuse the local upload keystore in `artifacts/signing/` and produce a signed Google Play bundle at `artifacts/releases/v<version>/publish/android/CountMeUp-v<version>-release.aab`.
