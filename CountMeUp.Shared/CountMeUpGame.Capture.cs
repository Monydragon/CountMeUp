using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CountMeUp;

public partial class CountMeUpGame
{
    private void BeginAutomaticScreenshotCapture()
    {
        if (string.IsNullOrWhiteSpace(_screenshotDirectory))
        {
            return;
        }

        Directory.CreateDirectory(_screenshotDirectory);

        if (_captureDarkMode)
        {
            _themeMode = ThemeMode.Dark;
        }

        _automaticScreenshotStage = -1;
        AdvanceAutomaticScreenshotStage();
    }

    private void AdvanceAutomaticScreenshotStage()
    {
        if (!_captureScreenshots)
        {
            return;
        }

        _automaticScreenshotStage++;

        switch (_automaticScreenshotStage)
        {
            case 0:
                OpenMainMenu();
                SetMenuSelection(1);
                QueueScreenshotCapture(Path.Combine(_screenshotDirectory, "01-main-menu.png"));
                break;
            case 1:
                OpenMainMenu();
                SetMenuSelection(1);
                ToggleSettingsDialog();
                QueueScreenshotCapture(Path.Combine(_screenshotDirectory, "02-settings.png"));
                break;
            case 2:
                OpenMainMenu();
                SetMenuSelection(1);
                StartSelectedMode();
                SetPuzzleForPreview(2, MoneyPieceKind.Penny, MoneyPieceKind.Nickel, MoneyPieceKind.Dime, MoneyPieceKind.Quarter);
                QueueScreenshotCapture(Path.Combine(_screenshotDirectory, "03-gameplay-coins.png"));
                break;
            case 3:
                SetPuzzleForPreview(7, MoneyPieceKind.DollarBill, MoneyPieceKind.DollarBill, MoneyPieceKind.Quarter, MoneyPieceKind.Nickel);
                QueueScreenshotCapture(Path.Combine(_screenshotDirectory, "04-gameplay-bills.png"));
                break;
            case 4:
                SetPuzzleForPreview(4, MoneyPieceKind.Quarter, MoneyPieceKind.Dime, MoneyPieceKind.Nickel);
                RequestManualHint();
                QueueScreenshotCapture(Path.Combine(_screenshotDirectory, "05-hint-dialog.png"));
                break;
            case 5:
                SetPuzzleForPreview(8, MoneyPieceKind.DollarBill, MoneyPieceKind.Quarter, MoneyPieceKind.Dime);
                CompletePuzzleForScreenshot();
                QueueScreenshotCapture(Path.Combine(_screenshotDirectory, "06-level-clear.png"));
                break;
            case 6:
                OpenMainMenu();
                SetMenuSelection(2);
                StartSelectedMode();
                EndTimedSession();
                QueueScreenshotCapture(Path.Combine(_screenshotDirectory, "07-time-up.png"));
                break;
            default:
                Exit();
                break;
        }
    }

    private void SetPuzzleForPreview(int puzzleNumber, params MoneyPieceKind[] pieces)
    {
        var correctAmount = pieces.Sum(piece => GetDefinition(piece).ValueCents);
        var choices = BuildChoices(correctAmount, pieces);

        _currentPuzzle = new PuzzlePlan(
            puzzleNumber,
            pieces,
            choices,
            correctAmount,
            BuildLessonTitle(pieces, puzzleNumber),
            BuildLessonBody(pieces, puzzleNumber),
            BuildHintMessage(pieces, correctAmount));

        _puzzleNumber = puzzleNumber;
        _screenState = ScreenState.Gameplay;
        _sessionEnded = false;
        _puzzleComplete = false;
        _targetPieces.Clear();
        _choices.Clear();
        _selectedChoiceIndex = 0;
        _hintChoiceIndex = -1;
        _hintTimer = 0f;
        _idleHelpTimer = 0f;
        _statusMessage = $"LEVEL {_puzzleNumber}";
        _detailMessage = _currentPuzzle.LessonBody;
        CloseHintDialog();
        CloseSettingsDialog();

        foreach (var piece in pieces)
        {
            _targetPieces.Add(new MoneyPieceSprite(piece));
        }

        foreach (var choice in choices)
        {
            _choices.Add(new ChoiceCard(choice));
        }

        LayoutBoard();
    }

    private void CompletePuzzleForScreenshot()
    {
        var correctIndex = _choices.FindIndex(choice => choice.AmountCents == _currentPuzzle.CorrectAmountCents);
        if (correctIndex >= 0)
        {
            EvaluateChoice(correctIndex);
        }
    }

    private void QueueScreenshotCapture(string filePath, int settleFrames = ScreenshotCaptureSettlingFrames)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        _queuedScreenshotPath = filePath;
        _queuedScreenshotFrames = Math.Max(1, settleFrames);
        _queuedScreenshotReady = false;
    }

    private void UpdateQueuedScreenshotCapture()
    {
        if (string.IsNullOrWhiteSpace(_queuedScreenshotPath))
        {
            return;
        }

        if (_queuedScreenshotFrames > 0)
        {
            _queuedScreenshotFrames--;
            return;
        }

        _queuedScreenshotReady = true;
    }

    private void SaveQueuedScreenshotIfNeeded()
    {
        if (!_queuedScreenshotReady || string.IsNullOrWhiteSpace(_queuedScreenshotPath))
        {
            return;
        }

        try
        {
            CaptureCurrentFrame(_queuedScreenshotPath);
        }
        catch
        {
            _statusMessage = "SCREENSHOT FAILED";
            _detailMessage = "THE FRAME COULD NOT BE WRITTEN TO DISK";
        }

        _queuedScreenshotReady = false;
        _queuedScreenshotFrames = 0;
        _queuedScreenshotPath = string.Empty;

        if (_captureScreenshots)
        {
            AdvanceAutomaticScreenshotStage();
        }
    }

    private void CaptureCurrentFrame(string filePath)
    {
        var viewport = GraphicsDevice.Viewport;
        var width = Math.Max(1, viewport.Width);
        var height = Math.Max(1, viewport.Height);
        var pixels = new Color[width * height];
        GraphicsDevice.GetBackBufferData(pixels);

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var texture = new Texture2D(GraphicsDevice, width, height, false, SurfaceFormat.Color);
        texture.SetData(pixels);
        using var stream = File.Create(filePath);
        texture.SaveAsPng(stream, width, height);
    }
}
