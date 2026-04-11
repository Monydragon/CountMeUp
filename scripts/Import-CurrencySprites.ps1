param(
    [string]$OutputDir = (Join-Path $PSScriptRoot '..\CountMeUpContent\Textures\Currency'),
    [string]$RawDir = (Join-Path $PSScriptRoot '..\artifacts\currency-source')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$toolSource = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class CurrencySpriteTools
{
    private static bool IsNearWhite(Color color, int threshold)
    {
        return color.A > 0 && color.R >= threshold && color.G >= threshold && color.B >= threshold;
    }

    private static Bitmap Crop(Bitmap source, Rectangle sourceBounds)
    {
        var target = new Bitmap(sourceBounds.Width, sourceBounds.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(target))
        {
            graphics.Clear(Color.Transparent);
            graphics.DrawImage(
                source,
                new Rectangle(0, 0, sourceBounds.Width, sourceBounds.Height),
                sourceBounds,
                GraphicsUnit.Pixel);
        }

        return target;
    }

    private static void EnqueueIfBackground(Bitmap source, bool[,] background, Queue<Point> queue, int threshold, int x, int y)
    {
        if (x < 0 || y < 0 || x >= source.Width || y >= source.Height || background[x, y])
        {
            return;
        }

        if (!IsNearWhite(source.GetPixel(x, y), threshold))
        {
            return;
        }

        background[x, y] = true;
        queue.Enqueue(new Point(x, y));
    }

    public static Bitmap CropEdgeWhitespace(Bitmap source, int threshold, int padding)
    {
        var minX = source.Width;
        var minY = source.Height;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                var color = source.GetPixel(x, y);
                if (color.A <= 0 || IsNearWhite(color, threshold))
                {
                    continue;
                }

                if (x < minX) minX = x;
                if (y < minY) minY = y;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
            }
        }

        if (maxX < minX || maxY < minY)
        {
            return new Bitmap(source);
        }

        var cropBounds = Rectangle.FromLTRB(
            Math.Max(0, minX - padding),
            Math.Max(0, minY - padding),
            Math.Min(source.Width, maxX + padding + 1),
            Math.Min(source.Height, maxY + padding + 1));

        return Crop(source, cropBounds);
    }

    public static Bitmap RemoveEdgeBackground(Bitmap source, int threshold, int padding)
    {
        var width = source.Width;
        var height = source.Height;
        var background = new bool[width, height];
        var queue = new Queue<Point>();

        for (var x = 0; x < width; x++)
        {
            EnqueueIfBackground(source, background, queue, threshold, x, 0);
            EnqueueIfBackground(source, background, queue, threshold, x, height - 1);
        }

        for (var y = 0; y < height; y++)
        {
            EnqueueIfBackground(source, background, queue, threshold, 0, y);
            EnqueueIfBackground(source, background, queue, threshold, width - 1, y);
        }

        while (queue.Count > 0)
        {
            var point = queue.Dequeue();
            EnqueueIfBackground(source, background, queue, threshold, point.X + 1, point.Y);
            EnqueueIfBackground(source, background, queue, threshold, point.X - 1, point.Y);
            EnqueueIfBackground(source, background, queue, threshold, point.X, point.Y + 1);
            EnqueueIfBackground(source, background, queue, threshold, point.X, point.Y - 1);
        }

        var transparent = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var minX = width;
        var minY = height;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var color = background[x, y]
                    ? Color.FromArgb(0, 255, 255, 255)
                    : source.GetPixel(x, y);

                transparent.SetPixel(x, y, color);

                if (color.A <= 0)
                {
                    continue;
                }

                if (x < minX) minX = x;
                if (y < minY) minY = y;
                if (x > maxX) maxX = x;
                if (y > maxY) maxY = y;
            }
        }

        if (maxX < minX || maxY < minY)
        {
            return transparent;
        }

        var cropBounds = Rectangle.FromLTRB(
            Math.Max(0, minX - padding),
            Math.Max(0, minY - padding),
            Math.Min(width, maxX + padding + 1),
            Math.Min(height, maxY + padding + 1));

        return Crop(transparent, cropBounds);
    }

    public static Bitmap Resize(Bitmap source, int maxWidth, int maxHeight)
    {
        var scale = Math.Min(maxWidth / (double)source.Width, maxHeight / (double)source.Height);
        if (scale >= 1d)
        {
            return new Bitmap(source);
        }

        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));
        var target = new Bitmap(width, height, PixelFormat.Format32bppArgb);

        using (var graphics = Graphics.FromImage(target))
        {
            graphics.CompositingMode = CompositingMode.SourceOver;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.Clear(Color.Transparent);
            graphics.DrawImage(
                source,
                new Rectangle(0, 0, width, height),
                new Rectangle(0, 0, source.Width, source.Height),
                GraphicsUnit.Pixel);
        }

        return target;
    }

    public static void SavePng(Bitmap bitmap, string path)
    {
        bitmap.Save(path, ImageFormat.Png);
    }
}
"@

Add-Type -ReferencedAssemblies @('System.Drawing') -TypeDefinition $toolSource

$assets = @(
    @{
        Name = 'penny'
        Url = 'https://upload.wikimedia.org/wikipedia/commons/8/84/2005-Penny-Uncirculated-Obverse.png'
        Kind = 'Coin'
        RawFile = 'penny.png'
        Width = 1024
        Height = 1024
    },
    @{
        Name = 'nickel'
        Url = 'https://upload.wikimedia.org/wikipedia/commons/7/72/Jefferson-Nickel-Unc-Obv.jpg'
        Kind = 'Coin'
        RawFile = 'nickel.jpg'
        Width = 1024
        Height = 1024
    },
    @{
        Name = 'dime'
        Url = 'https://upload.wikimedia.org/wikipedia/commons/3/3c/Dime_Obverse_13.png'
        Kind = 'Coin'
        RawFile = 'dime.png'
        Width = 1024
        Height = 1024
    },
    @{
        Name = 'quarter'
        Url = 'https://upload.wikimedia.org/wikipedia/commons/a/a3/United_States_quarter%2C_obverse%2C_2004.png'
        Kind = 'Coin'
        RawFile = 'quarter.png'
        Width = 1024
        Height = 1024
    },
    @{
        Name = 'half-dollar'
        Url = 'https://www.usmint.gov/learn/coins-and-medals/circulating-coins/half-dollar/_jcr_content/root/container_1426747781/imagegallerypdp/image.coreimg.jpeg/1765643623510/2025-kennedy-half-dollar-uncirculated-obverse-philadelphia.jpeg'
        Kind = 'Coin'
        RawFile = 'half-dollar.jpg'
        Width = 1024
        Height = 1024
    },
    @{
        Name = 'dollar-coin'
        Url = 'https://www.usmint.gov/learn/coins-and-medals/circulating-coins/sacagawea-golden-dollar/_jcr_content/root/container_1426747781/imagegallerypdp/image.coreimg.jpeg/1758295262905/2000-sacagawea-golden-dollar-obverse-2.jpeg'
        Kind = 'Coin'
        RawFile = 'dollar-coin.jpg'
        Width = 1024
        Height = 1024
    },
    @{
        Name = 'one-dollar'
        Url = 'https://www.uscurrency.gov/sites/default/files/denominations/1_1963-present-front-1_0.jpg'
        Kind = 'Bill'
        RawFile = 'one-dollar.jpg'
        Width = 1600
        Height = 800
    },
    @{
        Name = 'two-dollar'
        Url = 'https://www.uscurrency.gov/sites/default/files/denominations/2_1976-present-front%20%281%29.jpg'
        Kind = 'Bill'
        RawFile = 'two-dollar.jpg'
        Width = 1600
        Height = 800
    },
    @{
        Name = 'five-dollar'
        Url = 'https://www.uscurrency.gov/sites/default/files/denominations/%245-FRN-2021-face.png'
        Kind = 'Bill'
        RawFile = 'five-dollar.png'
        Width = 1600
        Height = 800
    },
    @{
        Name = 'ten-dollar'
        Url = 'https://www.uscurrency.gov/sites/default/files/denominations/10_2006-present-front-v2.1-jpg.jpg'
        Kind = 'Bill'
        RawFile = 'ten-dollar.jpg'
        Width = 1600
        Height = 800
    },
    @{
        Name = 'twenty-dollar'
        Url = 'https://www.uscurrency.gov/sites/default/files/denominations/20_2003-present-front.jpg'
        Kind = 'Bill'
        RawFile = 'twenty-dollar.jpg'
        Width = 1600
        Height = 800
    },
    @{
        Name = 'fifty-dollar'
        Url = 'https://www.uscurrency.gov/sites/default/files/denominations/50-front-2004-present.jpg'
        Kind = 'Bill'
        RawFile = 'fifty-dollar.jpg'
        Width = 1600
        Height = 800
    },
    @{
        Name = 'hundred-dollar'
        Url = 'https://www.uscurrency.gov/sites/default/files/denominations/100-front-2013-present.jpg'
        Kind = 'Bill'
        RawFile = 'hundred-dollar.jpg'
        Width = 1600
        Height = 800
    }
)

New-Item -ItemType Directory -Force -Path $RawDir | Out-Null
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

function Invoke-DownloadWithRetry
{
    param(
        [Parameter(Mandatory = $true)][string]$Url,
        [Parameter(Mandatory = $true)][string]$OutputPath
    )

    $attempts = 0
    while ($true)
    {
        $attempts++
        $pythonScript = @"
from pathlib import Path
import sys
try:
    import curl_cffi.requests as requests
except Exception:
    sys.exit(9)
try:
    from PIL import Image
except Exception:
    Image = None

url = sys.argv[1]
output_path = Path(sys.argv[2])
response = requests.get(
    url,
    impersonate='chrome124',
    timeout=60,
    headers={'Referer': 'https://www.uscurrency.gov/'}
)
if not response.ok:
    sys.exit(response.status_code if response.status_code else 1)
content_type = (response.headers.get('content-type') or '').lower()
if 'image/webp' in content_type:
    if Image is None:
        sys.exit(8)
    from io import BytesIO
    image = Image.open(BytesIO(response.content))
    image.save(output_path)
else:
    output_path.write_bytes(response.content)
"@

        $pythonFile = Join-Path $env:TEMP 'countmeup-download.py'
        Set-Content -Path $pythonFile -Value $pythonScript
        & python $pythonFile $Url $OutputPath
        if ($LASTEXITCODE -eq 9)
        {
            & python -m pip install curl_cffi
            if ($LASTEXITCODE -ne 0)
            {
                throw "Failed to install curl_cffi for asset download."
            }

            & python $pythonFile $Url $OutputPath
        }
        if ($LASTEXITCODE -eq 8)
        {
            & python -m pip install pillow
            if ($LASTEXITCODE -ne 0)
            {
                throw "Failed to install pillow for asset conversion."
            }

            & python $pythonFile $Url $OutputPath
        }

        if ($LASTEXITCODE -eq 0)
        {
            return
        }

        if ($attempts -ge 4)
        {
            throw "Failed to download $Url"
        }

        Start-Sleep -Seconds (2 * $attempts)
    }
}

foreach ($asset in $assets)
{
    $rawPath = Join-Path $RawDir $asset.RawFile
    $outputPath = Join-Path $OutputDir ($asset.Name + '.png')

    Write-Host "Downloading $($asset.Name) from $($asset.Url)"
    Invoke-DownloadWithRetry -Url $asset.Url -OutputPath $rawPath

    $sourceBitmap = $null
    $processedBitmap = $null
    $resizedBitmap = $null

    try
    {
        $sourceBitmap = [System.Drawing.Bitmap]::new($rawPath)

        if ($asset.Kind -eq 'Coin')
        {
            $processedBitmap = [CurrencySpriteTools]::RemoveEdgeBackground($sourceBitmap, 244, 10)
        }
        else
        {
            $processedBitmap = [CurrencySpriteTools]::CropEdgeWhitespace($sourceBitmap, 246, 8)
        }

        $resizedBitmap = [CurrencySpriteTools]::Resize($processedBitmap, $asset.Width, $asset.Height)
        [CurrencySpriteTools]::SavePng($resizedBitmap, $outputPath)
        Write-Host "Saved $outputPath"
    }
    finally
    {
        if ($resizedBitmap) { $resizedBitmap.Dispose() }
        if ($processedBitmap) { $processedBitmap.Dispose() }
        if ($sourceBitmap) { $sourceBitmap.Dispose() }
    }
}
