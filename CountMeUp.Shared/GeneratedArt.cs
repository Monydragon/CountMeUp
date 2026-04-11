using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CountMeUp;

public static class GeneratedArt
{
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
}
