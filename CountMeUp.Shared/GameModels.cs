using Microsoft.Xna.Framework;

namespace CountMeUp;

public enum MoneyPieceKind
{
    Penny,
    Nickel,
    Dime,
    Quarter,
    DollarBill,
    FiveDollarBill,
}

public readonly record struct MoneyPieceDefinition(
    MoneyPieceKind Kind,
    string Name,
    string PluralName,
    string ShortLabel,
    int ValueCents,
    bool IsBill,
    int PaletteIndex,
    string AssetName);

public sealed record PuzzlePlan(
    int Number,
    MoneyPieceKind[] Pieces,
    int[] Choices,
    int CorrectAmountCents,
    string LessonTitle,
    string LessonBody,
    string HintMessage);

public sealed class MoneyPieceSprite
{
    public MoneyPieceSprite(MoneyPieceKind kind)
    {
        Kind = kind;
    }

    public MoneyPieceKind Kind { get; }

    public Rectangle Bounds { get; set; }
}

public sealed class ChoiceCard
{
    public ChoiceCard(int amountCents)
    {
        AmountCents = amountCents;
    }

    public int AmountCents { get; }

    public Rectangle Bounds { get; set; }

    public float Feedback { get; set; }

    public bool WrongPulse { get; set; }
}

public readonly record struct PaletteColor(string Name, Color Fill, Color Accent, Color Outline);

public readonly record struct AmbientBlob(Vector2 Anchor, float Radius, float Drift, float Speed, Color Tint);
