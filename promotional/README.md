# Promotional

Store art, screenshots, logos, and promo assets can live here.

Useful screenshot capture commands:

```powershell
pwsh .\scripts\Capture-PromotionalScreenshots.ps1
```

This builds the WinForms desktop runner in Release mode, then captures light and dark screenshot sets into:

- `docs/screenshots/desktop-landscape`
- `docs/screenshots/desktop-landscape-dark`
- `docs/screenshots/mobile-landscape`
- `docs/screenshots/mobile-landscape-dark`
- `docs/screenshots/mobile-portrait`
- `docs/screenshots/mobile-portrait-dark`

To capture only the dark sets with an existing build:

```powershell
pwsh .\scripts\Capture-DarkScreenshots.ps1
```

To build the feature-shot promo art from the captured screenshots:

```powershell
python .\scripts\Generate-PromoShots.py
```

This writes the current promotional feature set to `promotional/feature-shots-v1`.
