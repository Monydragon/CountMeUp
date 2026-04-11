using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CountMeUp;

public static class GeneratedArt
{
    private static readonly Color[] CurrencyBaseColors =
    [
        new Color(214, 110, 87),
        new Color(89, 177, 210),
        new Color(235, 181, 76),
        new Color(104, 144, 224),
        new Color(132, 187, 94),
        new Color(215, 117, 164),
    ];

    public static Texture2D CreateSolidPixel(GraphicsDevice graphicsDevice)
    {
        var texture = new Texture2D(graphicsDevice, 1, 1);
        texture.SetData([Color.White]);
        return texture;
    }

    public static Texture2D CreateSoftCircle(GraphicsDevice graphicsDevice, int size)
    {
        var data = new Color[size * size];
        var center = new Vector2((size - 1) / 2f, (size - 1) / 2f);
        var maxDistance = size / 2f;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x, y), center);
                var normalized = MathHelper.Clamp(distance / maxDistance, 0f, 1f);
                var alpha = 1f - (normalized * normalized);
                alpha *= alpha;
                data[(y * size) + x] = Color.White * alpha;
            }
        }

        var texture = new Texture2D(graphicsDevice, size, size);
        texture.SetData(data);
        return texture;
    }

    public static Texture2D CreateFallbackMoneyTexture(GraphicsDevice graphicsDevice, MoneyPieceDefinition definition)
    {
        return definition.IsBill
            ? CreateBillTexture(graphicsDevice, 420, 240, definition)
            : CreateCoinTexture(graphicsDevice, 260, definition);
    }

    private static Texture2D CreateCoinTexture(GraphicsDevice graphicsDevice, int size, MoneyPieceDefinition definition)
    {
        var data = new Color[size * size];
        var center = new Vector2((size - 1) / 2f, (size - 1) / 2f);
        var radius = size * 0.46f;
        var innerRadius = size * 0.31f;
        var accentRadius = size * 0.17f;
        var baseColor = CurrencyBaseColors[definition.PaletteIndex % CurrencyBaseColors.Length];
        var rimColor = Color.Lerp(baseColor, Color.White, 0.70f);
        var coreColor = Color.Lerp(baseColor, Color.White, 0.28f);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x, y), center);
                var index = (y * size) + x;
                if (distance > radius)
                {
                    data[index] = Color.Transparent;
                    continue;
                }

                var edge = MathHelper.Clamp((radius - distance) / Math.Max(1f, size * 0.04f), 0f, 1f);
                var normalized = MathHelper.Clamp(distance / radius, 0f, 1f);
                var ringBlend = normalized < 0.70f ? 0.25f : 0.72f;
                var fill = Color.Lerp(coreColor, rimColor, ringBlend);

                if (distance <= accentRadius)
                {
                    fill = Color.Lerp(fill, Color.White, 0.34f);
                }
                else if (distance > innerRadius && distance < innerRadius + (size * 0.05f))
                {
                    fill = Color.Lerp(fill, Color.White, 0.16f);
                }

                var sparkle = ((x + y + definition.PaletteIndex) % 17) == 0 ? 0.05f : 0f;
                data[index] = Color.Lerp(fill, Color.White, sparkle) * edge;
            }
        }

        var texture = new Texture2D(graphicsDevice, size, size);
        texture.SetData(data);
        return texture;
    }

    private static Texture2D CreateBillTexture(GraphicsDevice graphicsDevice, int width, int height, MoneyPieceDefinition definition)
    {
        var data = new Color[width * height];
        var border = Math.Max(6, width / 32);
        var ovalCenter = new Vector2(width * 0.5f, height * 0.5f);
        var ovalRadius = new Vector2(width * 0.18f, height * 0.28f);
        var baseColor = CurrencyBaseColors[definition.PaletteIndex % CurrencyBaseColors.Length];
        var paperColor = Color.Lerp(baseColor, Color.White, 0.82f);
        var stripeColor = Color.Lerp(baseColor, Color.White, 0.18f);
        var accentColor = Color.Lerp(baseColor, Color.Black, 0.12f);
        var frameColor = Color.Lerp(baseColor, Color.White, 0.56f);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var index = (y * width) + x;
                var inBorder = x < border || y < border || x >= width - border || y >= height - border;
                var inBand = y >= height * 0.20f && y <= height * 0.30f;
                var inSideStripe = x >= width * 0.12f && x <= width * 0.20f;
                var inCornerBadge =
                    (x > width * 0.06f && x < width * 0.18f && y > height * 0.10f && y < height * 0.26f) ||
                    (x > width * 0.82f && x < width * 0.94f && y > height * 0.10f && y < height * 0.26f) ||
                    (x > width * 0.06f && x < width * 0.18f && y > height * 0.74f && y < height * 0.90f) ||
                    (x > width * 0.82f && x < width * 0.94f && y > height * 0.74f && y < height * 0.90f);
                var normalizedX = (x - ovalCenter.X) / Math.Max(1f, ovalRadius.X);
                var normalizedY = (y - ovalCenter.Y) / Math.Max(1f, ovalRadius.Y);
                var inOval = (normalizedX * normalizedX) + (normalizedY * normalizedY) <= 1f;
                var inInnerFrame =
                    x > width * 0.04f && x < width * 0.96f &&
                    y > height * 0.08f && y < height * 0.92f &&
                    (x < width * 0.06f || x > width * 0.94f || y < height * 0.11f || y > height * 0.89f);

                var fill = paperColor;
                if (inBand)
                {
                    fill = stripeColor;
                }
                else if (inSideStripe)
                {
                    fill = Color.Lerp(stripeColor, paperColor, 0.24f);
                }
                else if (inOval)
                {
                    fill = Color.Lerp(frameColor, Color.White, 0.20f);
                }
                else if (inCornerBadge)
                {
                    fill = accentColor;
                }
                else if (inInnerFrame)
                {
                    fill = frameColor;
                }

                if (((x / 12) + (y / 10) + definition.PaletteIndex) % 9 == 0 && !inBorder)
                {
                    fill = Color.Lerp(fill, Color.White, 0.05f);
                }

                if (inBorder)
                {
                    fill = accentColor;
                }

                data[index] = fill;
            }
        }

        var texture = new Texture2D(graphicsDevice, width, height);
        texture.SetData(data);
        return texture;
    }
}
