# Currency Sources

The in-game money sprites are sourced from official U.S. government image libraries and regenerated with:

```powershell
pwsh ./scripts/Import-CurrencySprites.ps1
```

## Coins

- Penny sprite mirror: `https://upload.wikimedia.org/wikipedia/commons/8/84/2005-Penny-Uncirculated-Obverse.png`
- Nickel sprite mirror: `https://upload.wikimedia.org/wikipedia/commons/7/72/Jefferson-Nickel-Unc-Obv.jpg`
- Dime sprite mirror: `https://upload.wikimedia.org/wikipedia/commons/3/3c/Dime_Obverse_13.png`
- Quarter sprite mirror: `https://upload.wikimedia.org/wikipedia/commons/a/a3/United_States_quarter%2C_obverse%2C_2004.png`
- Coin image library: `https://www.usmint.gov/news/image-library/circulating`
- U.S. Mint design use policies: `https://www.usmint.gov/learn/coin-and-medal-programs/coin-design-use-policy`
- Wikimedia Commons pages used for accessible mirrors of Mint-origin imagery:
  `https://commons.wikimedia.org/wiki/File:2005-Penny-Uncirculated-Obverse.png`
  `https://commons.wikimedia.org/wiki/File:Jefferson-Nickel-Unc-Obv.jpg`
  `https://commons.wikimedia.org/wiki/File:Dime_Obverse_13.png`
  `https://commons.wikimedia.org/wiki/File:United_States_quarter,_obverse,_2004.png`

## Notes

- $1 front: `https://www.uscurrency.gov/sites/default/files/denominations/1_1963-present-front-1_0.jpg`
- $5 front: `https://www.uscurrency.gov/sites/default/files/denominations/%245-FRN-2021-face.png`
- Denominations pages: `https://www.uscurrency.gov/denominations/1` and `https://www.uscurrency.gov/denominations/5`
- Currency image use guidance: `https://www.uscurrency.gov/currency-image-use`

## Notes On Processing

- Coins are edge-masked to transparent PNG sprites so they can sit cleanly on top of the game background.
- Bills are cropped to the note edge and kept as one-sided reference sprites.
- Raw downloads are written under `artifacts/currency-source/` and can be regenerated at any time.
