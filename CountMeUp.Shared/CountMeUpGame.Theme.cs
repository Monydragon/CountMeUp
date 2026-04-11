using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;

namespace CountMeUp;

public partial class CountMeUpGame
{
    private const int InitialSessionPuzzleCount = 12;
    private const float ChoiceFeedbackFadeSpeed = 2.9f;
    private static readonly string AppVersion = ResolveAppVersion();
    private static readonly MoneyPieceKind[] CoinKinds =
    [
        MoneyPieceKind.Penny,
        MoneyPieceKind.Nickel,
        MoneyPieceKind.Dime,
        MoneyPieceKind.Quarter,
        MoneyPieceKind.DollarBill,
        MoneyPieceKind.FiveDollarBill,
    ];
    private static readonly GameModeDefinition[] GameModes =
    [
        new(GameModeKind.PennySteps, "PENNY STEPS", "SOFT AND STEADY", "COUNT ONE MONEY TYPE AT A TIME WITH BIG BABY STEPS", "GENTLE", MoneyPieceKind.Nickel, false, 0f, 0f, 5f, 5),
        new(GameModeKind.CoinCombo, "COIN COMBO", "CLEAR AND BRIGHT", "MIX COINS TOGETHER AND FIND THE MATCHING TOTAL", "BALANCED", MoneyPieceKind.Quarter, false, 0f, 0f, 6.5f, 6),
        new(GameModeKind.QuickCount, "QUICK COUNT", "FAST AND FOCUSED", "BEAT THE CLOCK AND STACK UP CORRECT TOTALS", "FAST", MoneyPieceKind.DollarBill, true, 70f, 10f, 7.2f, 7),
    ];
    private static readonly MoneyPieceDefinition[] PieceDefinitions =
    [
        new(MoneyPieceKind.Penny, "PENNY", "PENNIES", "1C", 1, false, 1, "penny"),
        new(MoneyPieceKind.Nickel, "NICKEL", "NICKELS", "5C", 5, false, 0, "nickel"),
        new(MoneyPieceKind.Dime, "DIME", "DIMES", "10C", 10, false, 3, "dime"),
        new(MoneyPieceKind.Quarter, "QUARTER", "QUARTERS", "25C", 25, false, 2, "quarter"),
        new(MoneyPieceKind.DollarBill, "ONE DOLLAR", "ONE DOLLAR BILLS", "$1", 100, true, 4, "one-dollar"),
        new(MoneyPieceKind.FiveDollarBill, "FIVE DOLLARS", "FIVE DOLLAR BILLS", "$5", 500, true, 5, "five-dollar"),
    ];
    private static readonly GameTheme LightTheme = new(
        "LIGHT",
        new Color(247, 242, 232),
        new Color(242, 241, 234),
        new Color(223, 234, 224),
        new Color(236, 231, 214),
        new Color(43, 60, 54),
        new Color(77, 93, 86),
        new Color(104, 118, 111),
        new Color(252, 250, 244),
        new Color(131, 149, 139),
        new Color(43, 67, 57),
        new Color(73, 90, 81),
        new Color(246, 248, 242),
        new Color(149, 165, 156),
        new Color(236, 245, 234),
        new Color(88, 129, 101),
        new Color(220, 191, 104),
        new Color(229, 215, 168, 140),
        new Color(210, 237, 206),
        new Color(210, 237, 206, 90),
        new Color(248, 228, 221),
        new Color(185, 98, 83),
        new Color(24, 31, 27, 105),
        new ButtonColors(new Color(227, 237, 230), new Color(96, 120, 107), new Color(214, 230, 219), new Color(76, 101, 89), new Color(39, 59, 48)),
        new ButtonColors(new Color(247, 231, 188), new Color(191, 148, 48), new Color(239, 220, 166), new Color(171, 130, 37), new Color(93, 65, 10)),
        new ButtonColors(new Color(212, 237, 206), new Color(90, 150, 90), new Color(196, 227, 188), new Color(73, 131, 75), new Color(31, 73, 33)),
        new ButtonColors(new Color(235, 242, 236), new Color(103, 128, 114), new Color(222, 232, 224), new Color(83, 109, 96), new Color(41, 61, 50)));
    private static readonly GameTheme DarkTheme = new(
        "DARK",
        new Color(21, 30, 27),
        new Color(24, 34, 31),
        new Color(32, 48, 42),
        new Color(30, 41, 37),
        new Color(246, 243, 233),
        new Color(197, 209, 199),
        new Color(156, 171, 161),
        new Color(35, 49, 44),
        new Color(120, 145, 132),
        new Color(249, 234, 187),
        new Color(217, 227, 219),
        new Color(39, 55, 49),
        new Color(100, 127, 114),
        new Color(48, 69, 60),
        new Color(144, 206, 158),
        new Color(243, 210, 112),
        new Color(243, 210, 112, 100),
        new Color(90, 132, 90),
        new Color(90, 132, 90, 80),
        new Color(104, 58, 54),
        new Color(247, 168, 153),
        new Color(5, 9, 7, 180),
        new ButtonColors(new Color(67, 90, 78), new Color(172, 201, 184), new Color(84, 107, 93), new Color(205, 225, 212), new Color(247, 248, 242)),
        new ButtonColors(new Color(145, 110, 34), new Color(255, 214, 110), new Color(170, 129, 36), new Color(255, 231, 148), new Color(255, 248, 230)),
        new ButtonColors(new Color(75, 118, 73), new Color(174, 236, 171), new Color(93, 139, 90), new Color(207, 255, 203), new Color(242, 255, 240)),
        new ButtonColors(new Color(71, 93, 83), new Color(185, 205, 193), new Color(90, 113, 101), new Color(215, 230, 221), new Color(248, 249, 245)));

    private static MoneyPieceDefinition GetDefinition(MoneyPieceKind kind)
    {
        foreach (var definition in PieceDefinitions)
        {
            if (definition.Kind == kind)
            {
                return definition;
            }
        }

        return PieceDefinitions[0];
    }

    private static string FormatMoney(int cents)
    {
        return cents < 100 ? $"{cents}C" : $"${cents / 100f:0.00}";
    }

    private static string FormatStepName(int cents)
    {
        return cents switch
        {
            1 => "ONES",
            5 => "FIVES",
            10 => "TENS",
            25 => "TWENTY FIVES",
            100 => "DOLLARS",
            _ => $"{cents}S",
        };
    }

    private static string VolumePercent(float value)
    {
        return $"{(int)MathF.Round(value * 100f)} PCT";
    }

    private static int DetermineHintStep(System.Collections.Generic.IReadOnlyList<MoneyPieceKind> pieces)
    {
        if (pieces.Count == 0)
        {
            return 1;
        }

        if (pieces.All(piece => piece == pieces[0]))
        {
            return GetDefinition(pieces[0]).ValueCents;
        }

        return pieces.Min(piece => GetDefinition(piece).ValueCents);
    }

    private static string ResolveAppVersion()
    {
        var assembly = typeof(CountMeUpGame).Assembly;
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            var plusIndex = informationalVersion.IndexOf('+');
            return plusIndex >= 0 ? informationalVersion[..plusIndex] : informationalVersion;
        }

        return assembly.GetName().Version is Version version
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : "0.0.0";
    }
}
