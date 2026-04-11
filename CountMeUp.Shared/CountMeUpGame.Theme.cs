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
    private static readonly MoneyPieceKind[] PennyStepsUnlockOrder =
    [
        MoneyPieceKind.Penny,
        MoneyPieceKind.Nickel,
        MoneyPieceKind.Dime,
        MoneyPieceKind.Quarter,
        MoneyPieceKind.HalfDollar,
        MoneyPieceKind.DollarCoin,
        MoneyPieceKind.DollarBill,
        MoneyPieceKind.TwoDollarBill,
        MoneyPieceKind.FiveDollarBill,
        MoneyPieceKind.TenDollarBill,
        MoneyPieceKind.TwentyDollarBill,
        MoneyPieceKind.FiftyDollarBill,
        MoneyPieceKind.HundredDollarBill,
    ];
    private static readonly MoneyPieceKind[] CoinKinds =
    [
        MoneyPieceKind.Penny,
        MoneyPieceKind.Nickel,
        MoneyPieceKind.Dime,
        MoneyPieceKind.Quarter,
        MoneyPieceKind.HalfDollar,
        MoneyPieceKind.DollarCoin,
        MoneyPieceKind.DollarBill,
        MoneyPieceKind.TwoDollarBill,
        MoneyPieceKind.FiveDollarBill,
        MoneyPieceKind.TenDollarBill,
        MoneyPieceKind.TwentyDollarBill,
        MoneyPieceKind.FiftyDollarBill,
        MoneyPieceKind.HundredDollarBill,
    ];
    private static readonly GameModeDefinition[] GameModes =
    [
        new(GameModeKind.PennySteps, PuzzleOperation.Add, "PENNY STEPS ADD", "SOFT START", "LEARN NEW MONEY TYPES ONE CLEAR STEP AT A TIME", "ADD", MoneyPieceKind.Nickel, false, 0f, 0f, 5f, 4),
        new(GameModeKind.PennySteps, PuzzleOperation.Subtract, "PENNY STEPS CHANGE", "GIVE IT BACK", "MAKE CHANGE WITH JUST A FEW TENDER TYPES AT ONCE", "CHANGE", MoneyPieceKind.Dime, false, 0f, 0f, 5f, 4),
        new(GameModeKind.CoinCombo, PuzzleOperation.Add, "COIN COMBO ADD", "MIX AND MATCH", "ADD A FRIENDLY MIX OF COINS AND BILLS WITHOUT BIG STACKS", "ADD", MoneyPieceKind.Quarter, false, 0f, 0f, 6f, 5),
        new(GameModeKind.CoinCombo, PuzzleOperation.Subtract, "COIN COMBO CHANGE", "SHOP HELPER", "READ THE PRICE, SEE THE BILL, AND GIVE THE RIGHT CHANGE", "CHANGE", MoneyPieceKind.DollarBill, false, 0f, 0f, 6f, 5),
        new(GameModeKind.QuickCount, PuzzleOperation.Add, "QUICK COUNT ADD", "FAST BUT FAIR", "BEAT THE CLOCK WITH SMALLER PILES AND BRIGHT TOTALS", "FAST", MoneyPieceKind.FiveDollarBill, true, 75f, 9f, 7f, 5),
        new(GameModeKind.QuickCount, PuzzleOperation.Subtract, "QUICK COUNT CHANGE", "CHECKOUT RUSH", "MAKE CHANGE QUICKLY WITH REALISTIC BILLS AND COINS", "FAST", MoneyPieceKind.TwentyDollarBill, true, 80f, 9f, 7f, 5),
    ];
    private static readonly MoneyPieceDefinition[] PieceDefinitions =
    [
        new(MoneyPieceKind.Penny, "PENNY", "PENNIES", "1C", 1, false, 1, "penny"),
        new(MoneyPieceKind.Nickel, "NICKEL", "NICKELS", "5C", 5, false, 0, "nickel"),
        new(MoneyPieceKind.Dime, "DIME", "DIMES", "10C", 10, false, 3, "dime"),
        new(MoneyPieceKind.Quarter, "QUARTER", "QUARTERS", "25C", 25, false, 2, "quarter"),
        new(MoneyPieceKind.HalfDollar, "HALF DOLLAR", "HALF DOLLARS", "50C", 50, false, 5, "half-dollar"),
        new(MoneyPieceKind.DollarCoin, "DOLLAR COIN", "DOLLAR COINS", "$1C", 100, false, 4, "dollar-coin"),
        new(MoneyPieceKind.DollarBill, "ONE DOLLAR", "ONE DOLLAR BILLS", "$1", 100, true, 4, "one-dollar"),
        new(MoneyPieceKind.TwoDollarBill, "TWO DOLLARS", "TWO DOLLAR BILLS", "$2", 200, true, 0, "two-dollar"),
        new(MoneyPieceKind.FiveDollarBill, "FIVE DOLLARS", "FIVE DOLLAR BILLS", "$5", 500, true, 5, "five-dollar"),
        new(MoneyPieceKind.TenDollarBill, "TEN DOLLARS", "TEN DOLLAR BILLS", "$10", 1000, true, 2, "ten-dollar"),
        new(MoneyPieceKind.TwentyDollarBill, "TWENTY DOLLARS", "TWENTY DOLLAR BILLS", "$20", 2000, true, 1, "twenty-dollar"),
        new(MoneyPieceKind.FiftyDollarBill, "FIFTY DOLLARS", "FIFTY DOLLAR BILLS", "$50", 5000, true, 3, "fifty-dollar"),
        new(MoneyPieceKind.HundredDollarBill, "ONE HUNDRED DOLLARS", "ONE HUNDRED DOLLAR BILLS", "$100", 10000, true, 4, "hundred-dollar"),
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

    private static string FormatMoney(long cents)
    {
        return cents < 100 ? $"{cents}C" : $"${cents / 100m:0.00}";
    }

    private static string FormatStepName(long cents)
    {
        return cents switch
        {
            1 => "ONES",
            5 => "FIVES",
            10 => "TENS",
            25 => "TWENTY FIVES",
            50 => "FIFTIES",
            100 => "DOLLARS",
            _ => $"{cents}S",
        };
    }

    private static string VolumePercent(float value)
    {
        return $"{(int)MathF.Round(value * 100f)} PCT";
    }

    private static long DetermineHintStep(System.Collections.Generic.IReadOnlyList<MoneyStackPlan> stacks)
    {
        if (stacks.Count == 0)
        {
            return 1;
        }

        if (stacks.Count == 1)
        {
            return GetDefinition(stacks[0].Kind).ValueCents;
        }

        return stacks.Min(stack => GetDefinition(stack.Kind).ValueCents);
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
