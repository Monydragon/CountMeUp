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
            _moneyTextures[definition.Kind] = Content.Load<Texture2D>($"Textures/Currency/{definition.AssetName}");
        }
    }

    private Texture2D GetMoneyTexture(MoneyPieceKind kind)
    {
        return _moneyTextures.TryGetValue(kind, out var texture)
            ? texture
            : _pixel;
    }
}
