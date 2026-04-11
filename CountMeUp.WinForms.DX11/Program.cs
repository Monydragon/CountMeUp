using System;
using System.IO;

namespace CountMeUp;

public static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var captureScreenshots = false;
        var screenshotDirectory = string.Empty;
        var captureDarkMode = false;
        var width = 1280;
        var height = 820;

        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--capture-screens", StringComparison.OrdinalIgnoreCase))
            {
                captureScreenshots = true;
                continue;
            }

            if (string.Equals(args[i], "--screenshot-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                screenshotDirectory = args[++i];
                continue;
            }

            if (string.Equals(args[i], "--dark-mode", StringComparison.OrdinalIgnoreCase))
            {
                captureDarkMode = true;
                continue;
            }

            if (string.Equals(args[i], "--width", StringComparison.OrdinalIgnoreCase) &&
                i + 1 < args.Length &&
                int.TryParse(args[i + 1], out var parsedWidth))
            {
                width = Math.Max(320, parsedWidth);
                i++;
                continue;
            }

            if (string.Equals(args[i], "--height", StringComparison.OrdinalIgnoreCase) &&
                i + 1 < args.Length &&
                int.TryParse(args[i + 1], out var parsedHeight))
            {
                height = Math.Max(320, parsedHeight);
                i++;
            }
        }

        if (captureScreenshots && string.IsNullOrWhiteSpace(screenshotDirectory))
        {
            screenshotDirectory = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "..",
                "docs",
                "screenshots"));
        }

        using var game = new CountMeUpGame(captureScreenshots, screenshotDirectory, captureDarkMode, width, height);
        game.Run();
    }
}
