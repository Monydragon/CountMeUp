using System;

namespace CountMeUp;

public static class Program
{
    [STAThread]
    private static void Main()
    {
        using var game = new CountMeUpGame();
        game.Run();
    }
}
