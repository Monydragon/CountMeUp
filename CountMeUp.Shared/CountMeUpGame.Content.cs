using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace CountMeUp;

public partial class CountMeUpGame
{
    private void LoadMoneyTextures()
    {
        foreach (var texture in _moneyTextures.Values)
        {
            texture.Dispose();
        }

        _moneyTextures.Clear();

        foreach (var definition in PieceDefinitions)
        {
            _moneyTextures[definition.Kind] = LoadMoneyTexture(definition);
        }

        _logoTexture?.Dispose();
        _logoTexture = null;

        try
        {
            _logoTexture = Content.Load<Texture2D>("Textures/Brand/countmeup-logo");
        }
        catch
        {
            _logoTexture = null;
        }
    }

    private Texture2D GetMoneyTexture(MoneyPieceKind kind)
    {
        return _moneyTextures.TryGetValue(kind, out var texture)
            ? texture
            : _pixel;
    }

    private Texture2D LoadMoneyTexture(MoneyPieceDefinition definition)
    {
        try
        {
            return Content.Load<Texture2D>($"Textures/Currency/{definition.AssetName}");
        }
        catch
        {
            return GeneratedArt.CreateFallbackMoneyTexture(GraphicsDevice, definition);
        }
    }
}
