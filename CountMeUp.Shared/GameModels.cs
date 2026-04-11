using System;
using Microsoft.Xna.Framework;

namespace CountMeUp;

public enum MoneyPieceKind
{
    Penny,
    Nickel,
    Dime,
    Quarter,
    HalfDollar,
    DollarCoin,
    DollarBill,
    TwoDollarBill,
    FiveDollarBill,
    TenDollarBill,
    TwentyDollarBill,
    FiftyDollarBill,
    HundredDollarBill,
}

public readonly record struct MoneyPieceDefinition(
    MoneyPieceKind Kind,
    string Name,
    string PluralName,
    string ShortLabel,
    long ValueCents,
    bool IsBill,
    int PaletteIndex,
    string AssetName);

public readonly record struct MoneyStackPlan(MoneyPieceKind Kind, long Count);

public enum PuzzleOperation
{
    Add,
    Subtract,
}

public sealed record PuzzlePlan(
    int Number,
    PuzzleOperation Operation,
    MoneyStackPlan[] Stacks,
    long[] Choices,
    long CorrectAmountCents,
    long GivenAmountCents,
    long PriceAmountCents,
    string LessonTitle,
    string LessonBody,
    string HintMessage,
    string ChoiceTitle);

public sealed class MoneyPieceSprite
{
    public MoneyPieceSprite(MoneyPieceKind kind, long count = 1)
    {
        Kind = kind;
        Count = Math.Max(1, count);
    }

    public MoneyPieceKind Kind { get; }

    public long Count { get; }

    public Rectangle Bounds { get; set; }
}

public sealed class ChoiceCard
{
    public ChoiceCard(long amountCents)
    {
        AmountCents = amountCents;
    }

    public long AmountCents { get; }

    public Rectangle Bounds { get; set; }

    public float Feedback { get; set; }

    public bool WrongPulse { get; set; }
}

public readonly record struct PaletteColor(string Name, Color Fill, Color Accent, Color Outline);

public readonly record struct AmbientBlob(Vector2 Anchor, float Radius, float Drift, float Speed, Color Tint);
