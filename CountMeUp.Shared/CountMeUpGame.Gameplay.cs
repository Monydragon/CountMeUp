using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace CountMeUp;

public partial class CountMeUpGame
{
    protected override void Update(GameTime gameTime)
    {
        UpdateLayoutIfViewportChanged();
        if (_captureScreenshots)
        {
            UpdateQueuedScreenshotCapture();
        }

        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var pointer = ReadPointer(mouse);
        var deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var pointerPressed = pointer.IsDown && !_previousPointer.IsDown;
        var pointerReleased = !pointer.IsDown && _previousPointer.IsDown;
        var confirmPressed = WasPressed(Keys.Space, keyboard) || WasPressed(Keys.Enter, keyboard);
        var themePressed = WasPressed(Keys.T, keyboard);
        var settingsPressed = WasPressed(Keys.O, keyboard);
        var hintPressed = WasPressed(Keys.H, keyboard);
        var autoHintTogglePressed = WasPressed(Keys.A, keyboard);

        _sceneTime += deltaTime;
        UpdateFeedback(deltaTime);

        if (themePressed)
        {
            ToggleTheme();
        }

        if (!_hintDialogVisible && settingsPressed)
        {
            ToggleSettingsDialog();
        }

        if (WasPressed(Keys.M, keyboard))
        {
            _lowMotion = !_lowMotion;
            _statusMessage = _lowMotion ? "LOW MOTION IS ON" : "LOW MOTION IS OFF";
            _detailMessage = "YOU CAN CHANGE THIS ANY TIME";
        }

        if (_settingsDialogVisible)
        {
            HandleSettingsDialog(keyboard, pointer, pointerPressed, pointerReleased);
            CommitInputState(keyboard, pointer);
            base.Update(gameTime);
            return;
        }

        if (_hintDialogVisible)
        {
            HandleHintDialog(keyboard, pointer, pointerPressed, confirmPressed);
            CommitInputState(keyboard, pointer);
            base.Update(gameTime);
            return;
        }

        if (_screenState == ScreenState.MainMenu)
        {
            UpdateMainMenu(keyboard, pointer, pointerPressed, confirmPressed);
            CommitInputState(keyboard, pointer);
            base.Update(gameTime);
            return;
        }

        if (_puzzleComplete || _sessionEnded)
        {
            HandleCompletionOverlay(keyboard, pointer, pointerPressed, confirmPressed);
            CommitInputState(keyboard, pointer);
            base.Update(gameTime);
            return;
        }

        UpdateGameplay(keyboard, pointer, pointerPressed, hintPressed, autoHintTogglePressed, confirmPressed, deltaTime);
        CommitInputState(keyboard, pointer);
        base.Update(gameTime);
    }

    private void UpdateMainMenu(KeyboardState keyboard, PointerSnapshot pointer, bool pointerPressed, bool confirmPressed)
    {
        if (WasPressed(Keys.N, keyboard) && HasMenuSelection)
        {
            StartSelectedMode();
            return;
        }

        if (WasPressed(Keys.C, keyboard) && _hasSavedProgress)
        {
            ContinueSavedGame();
            return;
        }

        if (WasPressed(Keys.Left, keyboard) || WasPressed(Keys.Up, keyboard))
        {
            MoveMenuSelection(-1);
        }

        if (WasPressed(Keys.Right, keyboard) || WasPressed(Keys.Down, keyboard))
        {
            MoveMenuSelection(1);
        }

        if (pointerPressed)
        {
            if (GetSettingsButtonHitBounds().Contains(pointer.Position))
            {
                ToggleSettingsDialog();
                return;
            }

            if (GetMenuContinueButtonBounds().Contains(pointer.Position) && _hasSavedProgress)
            {
                ContinueSavedGame();
                return;
            }

            if (GetMenuNewGameButtonBounds().Contains(pointer.Position) && HasMenuSelection)
            {
                StartSelectedMode();
                return;
            }

            for (var i = 0; i < GameModes.Length; i++)
            {
                if (GetMenuCardBounds(i).Contains(pointer.Position))
                {
                    SetMenuSelection(i);
                    break;
                }
            }
        }

        if (confirmPressed)
        {
            if (HasMenuSelection)
            {
                StartSelectedMode();
            }
            else
            {
                SetMenuSelection(_activeGameModeIndex);
            }
        }
    }

    private void UpdateGameplay(KeyboardState keyboard, PointerSnapshot pointer, bool pointerPressed, bool hintPressed, bool autoHintTogglePressed, bool confirmPressed, float deltaTime)
    {
        if (WasPressed(Keys.Escape, keyboard))
        {
            OpenMainMenu();
            return;
        }

        if (ActiveGameMode.UsesTimer)
        {
            _modeTimerSeconds = MathF.Max(0f, _modeTimerSeconds - deltaTime);
            if (_modeTimerSeconds <= 0f)
            {
                EndTimedSession();
                return;
            }
        }

        UpdateChoiceHoverSelection(pointer);
        UpdateGentleHelp(deltaTime);

        if (WasPressed(Keys.Left, keyboard) || WasPressed(Keys.Up, keyboard))
        {
            MoveChoiceSelection(-1);
        }

        if (WasPressed(Keys.Right, keyboard) || WasPressed(Keys.Down, keyboard))
        {
            MoveChoiceSelection(1);
        }

        if (pointerPressed)
        {
            if (GetSettingsButtonHitBounds().Contains(pointer.Position))
            {
                ToggleSettingsDialog();
                return;
            }

            if (_layout.MenuButton.Contains(pointer.Position))
            {
                OpenMainMenu();
                return;
            }

            if (_layout.AutoHintToggleButton.Contains(pointer.Position))
            {
                ToggleAutoHints();
                return;
            }

            if (_layout.HintButton.Contains(pointer.Position))
            {
                RequestManualHint();
                return;
            }

            for (var i = 0; i < _choices.Count; i++)
            {
                if (_choices[i].Bounds.Contains(pointer.Position))
                {
                    _selectedChoiceIndex = i;
                    EvaluateChoice(i);
                    return;
                }
            }
        }

        if (hintPressed)
        {
            RequestManualHint();
        }

        if (autoHintTogglePressed)
        {
            ToggleAutoHints();
        }

        if (confirmPressed && _choices.Count > 0)
        {
            EvaluateChoice(Math.Clamp(_selectedChoiceIndex, 0, _choices.Count - 1));
        }
    }

    private void HandleCompletionOverlay(KeyboardState keyboard, PointerSnapshot pointer, bool pointerPressed, bool confirmPressed)
    {
        if (WasPressed(Keys.Escape, keyboard))
        {
            OpenMainMenu();
            return;
        }

        if (pointerPressed && GetSettingsButtonHitBounds().Contains(pointer.Position))
        {
            ToggleSettingsDialog();
            return;
        }

        var activate = confirmPressed || (pointerPressed && _layout.NextButton.Contains(pointer.Position));
        if (!activate)
        {
            return;
        }

        if (_sessionEnded)
        {
            RestartActiveMode();
            return;
        }

        BuildPuzzle(_puzzleNumber + 1);
    }

    private void HandleHintDialog(KeyboardState keyboard, PointerSnapshot pointer, bool pointerPressed, bool confirmPressed)
    {
        if (WasPressed(Keys.Escape, keyboard) || confirmPressed)
        {
            CloseHintDialog();
            return;
        }

        if (pointerPressed &&
            (_layout.HintDialogButton.Contains(pointer.Position) || !_layout.HintDialogBounds.Contains(pointer.Position)))
        {
            CloseHintDialog();
        }
    }

    private void HandleSettingsDialog(KeyboardState keyboard, PointerSnapshot pointer, bool pointerPressed, bool pointerReleased)
    {
        var entries = BuildSettingsEntries();
        if (entries.Count == 0)
        {
            CloseSettingsDialog();
            return;
        }

        _selectedSettingsEntryIndex = Math.Clamp(_selectedSettingsEntryIndex, 0, entries.Count - 1);

        if (WasPressed(Keys.Escape, keyboard) || WasPressed(Keys.O, keyboard))
        {
            CloseSettingsDialog();
            return;
        }

        if (WasPressed(Keys.Up, keyboard))
        {
            _selectedSettingsEntryIndex = (_selectedSettingsEntryIndex + entries.Count - 1) % entries.Count;
        }

        if (WasPressed(Keys.Down, keyboard))
        {
            _selectedSettingsEntryIndex = (_selectedSettingsEntryIndex + 1) % entries.Count;
        }

        if (WasPressed(Keys.Left, keyboard))
        {
            ApplySettingsRowAction(entries[_selectedSettingsEntryIndex].Kind, -1);
        }

        if (WasPressed(Keys.Right, keyboard) || WasPressed(Keys.Enter, keyboard) || WasPressed(Keys.Space, keyboard))
        {
            ApplySettingsRowAction(entries[_selectedSettingsEntryIndex].Kind, 1);
        }

        if (pointerPressed && !_layout.SettingsDialogBounds.Contains(pointer.Position))
        {
            CloseSettingsDialog();
            return;
        }

        if (pointerPressed && GetSettingsCloseButtonHitBounds().Contains(pointer.Position))
        {
            CloseSettingsDialog();
            return;
        }

        if (pointerPressed && TryGetSettingsRow(pointer.Position, out var row))
        {
            if (row is SettingsRowKind.MasterVolume or SettingsRowKind.EffectsVolume or SettingsRowKind.TextSize or SettingsRowKind.VisualIntensity)
            {
                _activeSlider = row;
                UpdateSliderValueFromPointer(row, pointer.Position);
            }
            else
            {
                ApplySettingsRowAction(row, 1);
            }
        }

        if (_activeSlider is SettingsRowKind.MasterVolume or SettingsRowKind.EffectsVolume or SettingsRowKind.TextSize or SettingsRowKind.VisualIntensity && pointer.IsDown)
        {
            UpdateSliderValueFromPointer(_activeSlider, pointer.Position);
        }

        if (pointerReleased)
        {
            _activeSlider = SettingsRowKind.None;
        }
    }

    private void OpenMainMenu()
    {
        if (_captureScreenshots)
        {
            _loadedSave = null;
            _hasSavedProgress = false;
            ApplyCaptureThemePreference();
        }
        else
        {
            TryLoadSave();
        }

        _screenState = ScreenState.MainMenu;
        _sessionEnded = false;
        _puzzleComplete = false;
        _hintChoiceIndex = -1;
        _hintTimer = 0f;
        _idleHelpTimer = 0f;
        _choices.Clear();
        _targetPieces.Clear();
        CloseHintDialog();
        CloseSettingsDialog();
        ClearMenuSelection();
    }

    private void StartSelectedMode()
    {
        if (!HasMenuSelection)
        {
            return;
        }

        ClearSavedProgress();
        _activeGameModeIndex = _selectedMenuModeIndex;
        _screenState = ScreenState.Gameplay;
        _sessionEnded = false;
        _levelsCompletedThisRun = 0;
        _modeTimerSeconds = ActiveGameMode.UsesTimer ? ActiveGameMode.StartTimeSeconds : 0f;
        StartNewSession();
    }

    private void RestartActiveMode()
    {
        _screenState = ScreenState.Gameplay;
        _sessionEnded = false;
        _levelsCompletedThisRun = 0;
        _modeTimerSeconds = ActiveGameMode.UsesTimer ? ActiveGameMode.StartTimeSeconds : 0f;
        StartNewSession();
    }

    private void StartNewSession()
    {
        _sessionSeed = Guid.NewGuid().GetHashCode() ^ Environment.TickCount;
        _random = new Random(_sessionSeed);
        _sessionPuzzles.Clear();

        for (var i = 1; i <= InitialSessionPuzzleCount; i++)
        {
            _sessionPuzzles.Add(GeneratePuzzlePlan(i));
        }

        BuildPuzzle(1);
        AutoSaveProgress();
    }

    private void BuildPuzzle(int puzzleNumber)
    {
        _currentPuzzle = GetSessionPlan(puzzleNumber);
        _puzzleNumber = _currentPuzzle.Number;
        _targetPieces.Clear();
        _choices.Clear();
        _selectedChoiceIndex = 0;
        _hintChoiceIndex = -1;
        _hintTimer = 0f;
        _idleHelpTimer = 0f;
        _puzzleComplete = false;
        _statusMessage = $"LEVEL {_puzzleNumber}";
        _detailMessage = _currentPuzzle.LessonBody;

        foreach (var stack in _currentPuzzle.Stacks)
        {
            _targetPieces.Add(new MoneyPieceSprite(stack.Kind, stack.Count));
        }

        foreach (var choice in _currentPuzzle.Choices)
        {
            _choices.Add(new ChoiceCard(choice));
        }

        LayoutBoard();
        AutoSaveProgress();
    }

    private PuzzlePlan GetSessionPlan(int puzzleNumber)
    {
        while (_sessionPuzzles.Count < puzzleNumber)
        {
            _sessionPuzzles.Add(GeneratePuzzlePlan(_sessionPuzzles.Count + 1));
        }

        return _sessionPuzzles[puzzleNumber - 1];
    }

    private PuzzlePlan GeneratePuzzlePlan(int puzzleNumber)
    {
        PuzzlePlan candidate = default;
        for (var attempt = 0; attempt < 24; attempt++)
        {
            candidate = ActiveGameMode.Operation switch
            {
                PuzzleOperation.Subtract => GenerateChangePuzzlePlan(puzzleNumber),
                _ => GenerateAdditionPuzzlePlan(puzzleNumber),
            };

            var previous = _sessionPuzzles.Count > 0 ? _sessionPuzzles[^1] : null;
            if (!IsPuzzleTooSimilar(candidate, previous))
            {
                return candidate;
            }
        }

        return candidate;
    }

    private PuzzlePlan GenerateAdditionPuzzlePlan(int puzzleNumber)
    {
        var stacks = ActiveGameMode.Kind switch
        {
            GameModeKind.PennySteps => GeneratePennyStepsPieces(puzzleNumber),
            GameModeKind.QuickCount => GenerateMixedPieces(puzzleNumber, true, PuzzleOperation.Add),
            _ => GenerateMixedPieces(puzzleNumber, false, PuzzleOperation.Add),
        };

        var total = CalculateTotalCents(stacks);
        return new PuzzlePlan(
            puzzleNumber,
            PuzzleOperation.Add,
            stacks,
            BuildChoices(total, stacks, PuzzleOperation.Add),
            total,
            0,
            0,
            BuildLessonTitle(PuzzleOperation.Add, stacks, puzzleNumber, 0, 0),
            BuildLessonBody(PuzzleOperation.Add, stacks, puzzleNumber, 0, 0),
            BuildHintMessage(PuzzleOperation.Add, stacks, total, 0, 0),
            "WHICH TOTAL?");
    }

    private PuzzlePlan GenerateChangePuzzlePlan(int puzzleNumber)
    {
        var timed = ActiveGameMode.Kind == GameModeKind.QuickCount;
        var stacks = ActiveGameMode.Kind switch
        {
            GameModeKind.PennySteps => GeneratePennyChangePieces(puzzleNumber),
            GameModeKind.QuickCount => GenerateMixedPieces(puzzleNumber, true, PuzzleOperation.Subtract),
            _ => GenerateMixedPieces(puzzleNumber, false, PuzzleOperation.Subtract),
        };

        var changeAmount = CalculateTotalCents(stacks);
        var givenAmount = DetermineTenderAmount(changeAmount, puzzleNumber, timed);
        var priceAmount = Math.Max(1L, givenAmount - changeAmount);

        return new PuzzlePlan(
            puzzleNumber,
            PuzzleOperation.Subtract,
            stacks,
            BuildChoices(changeAmount, stacks, PuzzleOperation.Subtract),
            changeAmount,
            givenAmount,
            priceAmount,
            BuildLessonTitle(PuzzleOperation.Subtract, stacks, puzzleNumber, givenAmount, priceAmount),
            BuildLessonBody(PuzzleOperation.Subtract, stacks, puzzleNumber, givenAmount, priceAmount),
            BuildHintMessage(PuzzleOperation.Subtract, stacks, changeAmount, givenAmount, priceAmount),
            "WHICH CHANGE?");
    }

    private MoneyStackPlan[] GeneratePennyStepsPieces(int puzzleNumber)
    {
        var allowedKinds = GetUnlockedPennyStepsKinds(puzzleNumber);
        var stackTarget = Math.Clamp(1 + ((puzzleNumber - 1) / 3), 1, Math.Min(allowedKinds.Length, ActiveGameMode.MaxPieces));
        var selectedKinds = new List<MoneyPieceKind>(stackTarget)
        {
            allowedKinds[^1]
        };

        while (selectedKinds.Count < stackTarget)
        {
            var nextKind = allowedKinds[_random.Next(allowedKinds.Length)];
            if (!selectedKinds.Contains(nextKind))
            {
                selectedKinds.Add(nextKind);
            }
        }

        selectedKinds = selectedKinds
            .OrderBy(kind => GetPennyStepsUnlockIndex(kind))
            .ToList();

        var stacks = new List<MoneyStackPlan>(selectedKinds.Count);
        foreach (var kind in selectedKinds)
        {
            stacks.Add(new MoneyStackPlan(kind, DeterminePennyStepsCount(kind, puzzleNumber)));
        }

        return stacks.ToArray();
    }

    private MoneyStackPlan[] GeneratePennyChangePieces(int puzzleNumber)
    {
        var allowedKinds = GetUnlockedPennyStepsKinds(puzzleNumber)
            .Where(kind => GetDefinition(kind).ValueCents <= 2000)
            .ToArray();
        var stackTarget = Math.Clamp(1 + ((puzzleNumber - 1) / 3), 1, Math.Min(allowedKinds.Length, ActiveGameMode.MaxPieces));
        var selectedKinds = allowedKinds
            .OrderBy(_ => _random.Next())
            .Take(stackTarget)
            .OrderByDescending(kind => GetDefinition(kind).ValueCents)
            .ToArray();

        var stacks = new List<MoneyStackPlan>(selectedKinds.Length);
        foreach (var kind in selectedKinds)
        {
            stacks.Add(new MoneyStackPlan(kind, DetermineStackCount(kind, puzzleNumber, false, PuzzleOperation.Subtract)));
        }

        return stacks.ToArray();
    }

    private MoneyStackPlan[] GenerateMixedPieces(int puzzleNumber, bool timed, PuzzleOperation operation)
    {
        var allowed = GetMixedModeKinds(puzzleNumber, timed, operation);

        var minimumStacks = operation == PuzzleOperation.Subtract ? 2 : timed ? 3 : 2;
        var stackCount = Math.Clamp(minimumStacks + (puzzleNumber / 10), 2, Math.Min(allowed.Count, ActiveGameMode.MaxPieces));
        var selectedKinds = allowed
            .OrderBy(_ => _random.Next())
            .Take(stackCount)
            .OrderByDescending(kind => GetDefinition(kind).ValueCents)
            .ToArray();

        var stacks = new List<MoneyStackPlan>(selectedKinds.Length);
        foreach (var kind in selectedKinds)
        {
            var count = DetermineStackCount(kind, puzzleNumber, timed, operation);
            stacks.Add(new MoneyStackPlan(kind, count));
        }

        return stacks.ToArray();
    }

    private long[] BuildChoices(long correctAmount, IReadOnlyList<MoneyStackPlan> stacks, PuzzleOperation operation)
    {
        var results = new HashSet<long> { correctAmount };
        var smallestValue = stacks.Min(stack => GetDefinition(stack.Kind).ValueCents);
        var primaryStep = DetermineHintStep(stacks);
        var offsets = new[]
        {
            smallestValue,
            primaryStep,
            primaryStep * 2,
            primaryStep * 3,
            5L,
            10L,
            25L,
            50L,
            100L,
            200L,
            500L,
            Math.Max(1L, correctAmount / (operation == PuzzleOperation.Subtract ? 6L : 8L))
        };

        foreach (var offset in offsets.Distinct())
        {
            if (correctAmount - offset > 0) results.Add(correctAmount - offset);
            results.Add(correctAmount + offset);
            if (results.Count >= 8) break;
        }

        while (results.Count < 6)
        {
            var direction = _random.Next(2) == 0 ? -1L : 1L;
            var swing = primaryStep + (_random.Next(1, 4) * smallestValue);
            results.Add(Math.Max(1L, correctAmount + (direction * swing)));
        }

        var options = results.Where(value => value != correctAmount).ToList();
        Shuffle(options);
        var picks = options.Take(2).Append(correctAmount).ToList();
        Shuffle(picks);
        return picks.ToArray();
    }

    private string BuildLessonTitle(PuzzleOperation operation, IReadOnlyList<MoneyStackPlan> stacks, int puzzleNumber, long givenAmount, long priceAmount)
    {
        if (operation == PuzzleOperation.Subtract)
        {
            return ActiveGameMode.Kind switch
            {
                GameModeKind.PennySteps => "GIVE THE CHANGE",
                GameModeKind.QuickCount => "FAST CHANGE",
                _ => "COUNT BACK CHANGE",
            };
        }

        if (stacks.Count == 1)
        {
            return GetDefinition(stacks[0].Kind).ValueCents switch
            {
                1 => "COUNT BY ONES",
                5 => "COUNT BY FIVES",
                10 => "COUNT BY TENS",
                25 => "COUNT BY TWENTY FIVES",
                50 => "COUNT BY FIFTIES",
                100 => GetDefinition(stacks[0].Kind).IsBill ? "COUNT DOLLAR BILLS" : "COUNT DOLLAR COINS",
                _ => "COUNT BIG MONEY STEPS",
            };
        }

        return puzzleNumber < 4 ? "ADD THE COINS" : puzzleNumber < 8 ? "BUILD THE TOTAL" : "START BIG THEN ADD MORE";
    }

    private string BuildLessonBody(PuzzleOperation operation, IReadOnlyList<MoneyStackPlan> stacks, int puzzleNumber, long givenAmount, long priceAmount)
    {
        if (operation == PuzzleOperation.Subtract)
        {
            return $"PAID WITH {FormatMoney(givenAmount)}. ITEM COSTS {FormatMoney(priceAmount)}. PICK THE CHANGE TO GIVE BACK.";
        }

        if (stacks.Count == 1)
        {
            return $"{GetDefinition(stacks[0].Kind).Name} PRACTICE WITH ONE TOTAL CARD THAT MATCHES";
        }

        return puzzleNumber < 4
            ? "LOOK AT EACH COIN AND ADD THE TOTAL TOGETHER"
            : puzzleNumber < 8
                ? "EVERY LEVEL CAN MIX IN NEW MONEY TYPES SO COUNT EACH GROUP CAREFULLY"
                : "COUNT THE BIGGER MONEY FIRST THEN ADD THE SMALLER PARTS";
    }

    private string BuildHintMessage(PuzzleOperation operation, IReadOnlyList<MoneyStackPlan> stacks, long total, long givenAmount, long priceAmount)
    {
        if (operation == PuzzleOperation.Subtract)
        {
            var grouped = stacks
                .OrderByDescending(stack => GetDefinition(stack.Kind).ValueCents)
                .Select(stack => $"{stack.Count} {GetPieceLabel(stack.Kind, stack.Count)}");
            return $"START WITH {FormatMoney(givenAmount)}. TAKE AWAY {FormatMoney(priceAmount)}. THE CHANGE IS {FormatMoney(total)} USING {string.Join(", ", grouped)}.";
        }

        if (stacks.Count == 1)
        {
            var def = GetDefinition(stacks[0].Kind);
            var count = Math.Max(1L, stacks[0].Count);
            var pieceLabel = GetPieceLabel(stacks[0].Kind, count);
            if (def.ValueCents == 1)
            {
                return $"{count} {pieceLabel}. COUNT THEM ONE BY ONE TO GET {FormatMoney(total)}.";
            }

            var stepPreview = Enumerable.Range(1, (int)Math.Min(5L, count))
                .Select(index => FormatMoney(def.ValueCents * index))
                .ToList();
            if (count > 5)
            {
                stepPreview.Add("...");
                stepPreview.Add(FormatMoney(def.ValueCents * count));
            }

            return $"{count} {pieceLabel}. COUNT BY {FormatStepName(def.ValueCents)}: {string.Join(", ", stepPreview)}.";
        }

        var groupedStacks = stacks
            .OrderByDescending(stack => GetDefinition(stack.Kind).ValueCents)
            .Select(stack => $"{stack.Count} {GetPieceLabel(stack.Kind, stack.Count)}");
        var mathTrail = stacks
            .OrderByDescending(stack => GetDefinition(stack.Kind).ValueCents)
            .Select(stack => $"{stack.Count} OF {FormatMoney(GetDefinition(stack.Kind).ValueCents)}");
        return $"{string.Join(", ", groupedStacks)}. ADD THEM LIKE THIS: {string.Join(" + ", mathTrail)} = {FormatMoney(total)}.";
    }

    private long CalculateTotalCents(IEnumerable<MoneyStackPlan> stacks)
    {
        return stacks.Sum(stack => GetDefinition(stack.Kind).ValueCents * Math.Max(1L, stack.Count));
    }

    private long DetermineStackCount(MoneyPieceKind kind, int puzzleNumber, bool timed, PuzzleOperation operation)
    {
        var baseCount = (kind, operation) switch
        {
            (MoneyPieceKind.Penny, PuzzleOperation.Subtract) => 2L + (puzzleNumber / 4L),
            (MoneyPieceKind.Nickel, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 5L),
            (MoneyPieceKind.Dime, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 4L),
            (MoneyPieceKind.Quarter, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 4L),
            (MoneyPieceKind.HalfDollar, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 7L),
            (MoneyPieceKind.DollarCoin, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 7L),
            (MoneyPieceKind.DollarBill, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 8L),
            (MoneyPieceKind.TwoDollarBill, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 9L),
            (MoneyPieceKind.FiveDollarBill, PuzzleOperation.Subtract) => 1L + (puzzleNumber / 10L),
            (MoneyPieceKind.TenDollarBill, PuzzleOperation.Subtract) => 1L,
            (MoneyPieceKind.TwentyDollarBill, PuzzleOperation.Subtract) => 1L,
            (MoneyPieceKind.FiftyDollarBill, PuzzleOperation.Subtract) => 1L,
            (MoneyPieceKind.HundredDollarBill, PuzzleOperation.Subtract) => 1L,
            (MoneyPieceKind.Penny, _) => 2L + (puzzleNumber / 3L),
            (MoneyPieceKind.Nickel, _) => 1L + (puzzleNumber / 4L),
            (MoneyPieceKind.Dime, _) => 1L + (puzzleNumber / 4L),
            (MoneyPieceKind.Quarter, _) => 1L + (puzzleNumber / 5L),
            (MoneyPieceKind.HalfDollar, _) => 1L + (puzzleNumber / 6L),
            (MoneyPieceKind.DollarCoin, _) => 1L + (puzzleNumber / 6L),
            (MoneyPieceKind.DollarBill, _) => 1L + (puzzleNumber / 7L),
            (MoneyPieceKind.TwoDollarBill, _) => 1L + (puzzleNumber / 8L),
            (MoneyPieceKind.FiveDollarBill, _) => 1L + (puzzleNumber / 8L),
            (MoneyPieceKind.TenDollarBill, _) => 1L + (puzzleNumber / 9L),
            (MoneyPieceKind.TwentyDollarBill, _) => 1L + (puzzleNumber / 10L),
            (MoneyPieceKind.FiftyDollarBill, _) => 1L,
            _ => 1L,
        };

        if (timed)
        {
            baseCount = Math.Min(10L, baseCount + 1L);
        }

        var maxCount = kind switch
        {
            MoneyPieceKind.Penny => operation == PuzzleOperation.Subtract ? 4L : 6L,
            MoneyPieceKind.Nickel => 4L,
            MoneyPieceKind.Dime => 5L,
            MoneyPieceKind.Quarter => 4L,
            MoneyPieceKind.HalfDollar => 3L,
            MoneyPieceKind.DollarCoin => 3L,
            MoneyPieceKind.DollarBill => 3L,
            MoneyPieceKind.TwoDollarBill => 3L,
            MoneyPieceKind.FiveDollarBill => 2L,
            MoneyPieceKind.TenDollarBill => 2L,
            MoneyPieceKind.TwentyDollarBill => 2L,
            MoneyPieceKind.FiftyDollarBill => 1L,
            MoneyPieceKind.HundredDollarBill => 1L,
            _ => 2L,
        };

        maxCount = Math.Min(10L, Math.Max(1L, maxCount));
        var minCount = Math.Max(1L, baseCount - 1L);
        var high = Math.Min(maxCount, Math.Max(minCount, baseCount + 1L));
        return minCount + _random.NextInt64(Math.Max(1L, high - minCount + 1L));
    }

    private static MoneyPieceKind[] GetUnlockedPennyStepsKinds(int puzzleNumber)
    {
        var unlockCount = Math.Clamp(1 + ((puzzleNumber - 1) / 2), 1, PennyStepsUnlockOrder.Length);
        return PennyStepsUnlockOrder.Take(unlockCount).ToArray();
    }

    private List<MoneyPieceKind> GetMixedModeKinds(int puzzleNumber, bool timed, PuzzleOperation operation)
    {
        var allowed = new List<MoneyPieceKind>
        {
            MoneyPieceKind.Penny,
            MoneyPieceKind.Nickel,
            MoneyPieceKind.Dime,
        };

        if (puzzleNumber >= 2) allowed.Add(MoneyPieceKind.Quarter);
        if (puzzleNumber >= 3) allowed.Add(MoneyPieceKind.DollarBill);
        if (puzzleNumber >= 4) allowed.Add(MoneyPieceKind.HalfDollar);
        if (puzzleNumber >= 4) allowed.Add(MoneyPieceKind.DollarCoin);
        if (puzzleNumber >= 5) allowed.Add(MoneyPieceKind.TwoDollarBill);
        if (puzzleNumber >= 6) allowed.Add(MoneyPieceKind.FiveDollarBill);
        if (puzzleNumber >= 7) allowed.Add(MoneyPieceKind.TenDollarBill);
        if (puzzleNumber >= 8 || timed) allowed.Add(MoneyPieceKind.TwentyDollarBill);
        if (puzzleNumber >= 10 && operation == PuzzleOperation.Add) allowed.Add(MoneyPieceKind.FiftyDollarBill);
        if (puzzleNumber >= 12 && operation == PuzzleOperation.Add) allowed.Add(MoneyPieceKind.HundredDollarBill);
        if (timed && puzzleNumber >= 10) allowed.Add(MoneyPieceKind.FiftyDollarBill);
        if (timed && puzzleNumber >= 12) allowed.Add(MoneyPieceKind.HundredDollarBill);

        return allowed;
    }

    private long DeterminePennyStepsCount(MoneyPieceKind kind, int puzzleNumber)
    {
        var growth = Math.Max(0, puzzleNumber - GetPennyStepsUnlockIndex(kind));
        var minCount = kind switch
        {
            MoneyPieceKind.Penny => 2L + (growth / 3L),
            MoneyPieceKind.Nickel => 1L + (growth / 4L),
            MoneyPieceKind.Dime => 1L + (growth / 4L),
            MoneyPieceKind.Quarter => 1L + (growth / 5L),
            MoneyPieceKind.HalfDollar => 1L + (growth / 6L),
            MoneyPieceKind.DollarCoin => 1L + (growth / 6L),
            MoneyPieceKind.DollarBill => 1L + (growth / 7L),
            MoneyPieceKind.TwoDollarBill => 1L + (growth / 7L),
            MoneyPieceKind.FiveDollarBill => 1L + (growth / 8L),
            MoneyPieceKind.TenDollarBill => 1L + (growth / 8L),
            MoneyPieceKind.TwentyDollarBill => 1L + (growth / 9L),
            MoneyPieceKind.FiftyDollarBill => 1L,
            _ => 1L,
        };
        var maxCount = kind switch
        {
            MoneyPieceKind.Penny => Math.Min(6L, 3L + (puzzleNumber / 3L)),
            MoneyPieceKind.Nickel => Math.Min(5L, 2L + (puzzleNumber / 4L)),
            MoneyPieceKind.Dime => Math.Min(5L, 2L + (puzzleNumber / 4L)),
            MoneyPieceKind.Quarter => Math.Min(4L, 2L + (puzzleNumber / 5L)),
            MoneyPieceKind.HalfDollar => Math.Min(3L, 1L + (puzzleNumber / 6L)),
            MoneyPieceKind.DollarCoin => Math.Min(3L, 1L + (puzzleNumber / 6L)),
            MoneyPieceKind.DollarBill => Math.Min(3L, 1L + (puzzleNumber / 7L)),
            MoneyPieceKind.TwoDollarBill => Math.Min(3L, 1L + (puzzleNumber / 7L)),
            MoneyPieceKind.FiveDollarBill => Math.Min(2L, 1L + (puzzleNumber / 8L)),
            MoneyPieceKind.TenDollarBill => Math.Min(2L, 1L + (puzzleNumber / 8L)),
            MoneyPieceKind.TwentyDollarBill => Math.Min(2L, 1L + (puzzleNumber / 10L)),
            MoneyPieceKind.FiftyDollarBill => 1L,
            _ => 1L,
        };

        if (maxCount < minCount)
        {
            maxCount = minCount;
        }

        var range = maxCount - minCount + 1L;
        return minCount + _random.NextInt64(range);
    }

    private static int GetPennyStepsUnlockIndex(MoneyPieceKind kind)
    {
        for (var i = 0; i < PennyStepsUnlockOrder.Length; i++)
        {
            if (PennyStepsUnlockOrder[i] == kind)
            {
                return i;
            }
        }

        return PennyStepsUnlockOrder.Length;
    }

    private bool IsPuzzleTooSimilar(PuzzlePlan current, PuzzlePlan previous)
    {
        if (previous == null)
        {
            return false;
        }

        var currentKinds = current.Stacks
            .OrderByDescending(stack => GetDefinition(stack.Kind).ValueCents)
            .Select(stack => stack.Kind)
            .ToArray();
        var previousKinds = previous.Stacks
            .OrderByDescending(stack => GetDefinition(stack.Kind).ValueCents)
            .Select(stack => stack.Kind)
            .ToArray();

        if (currentKinds.SequenceEqual(previousKinds))
        {
            return true;
        }

        return currentKinds.Length == 1 &&
            previousKinds.Length == 1 &&
            currentKinds[0] == previousKinds[0] &&
            current.CorrectAmountCents == previous.CorrectAmountCents;
    }

    private long DetermineTenderAmount(long changeAmount, int puzzleNumber, bool timed)
    {
        var availableBills = GetMixedModeKinds(puzzleNumber + (timed ? 2 : 0), timed, PuzzleOperation.Add)
            .Where(kind => GetDefinition(kind).IsBill)
            .Select(kind => GetDefinition(kind).ValueCents)
            .Distinct()
            .OrderBy(value => value)
            .ToArray();

        foreach (var bill in availableBills)
        {
            if (changeAmount < bill && changeAmount <= (bill * 7L / 10L))
            {
                return bill;
            }
        }

        return availableBills.LastOrDefault(2000L);
    }

    private static string GetPieceLabel(MoneyPieceKind kind, long count)
    {
        var definition = GetDefinition(kind);
        return count == 1 ? definition.Name : definition.PluralName;
    }

    private void EvaluateChoice(int choiceIndex)
    {
        if (choiceIndex < 0 || choiceIndex >= _choices.Count)
        {
            return;
        }

        var choice = _choices[choiceIndex];
        if (choice.AmountCents == _currentPuzzle.CorrectAmountCents)
        {
            _choices[choiceIndex].Feedback = 1f;
            _choices[choiceIndex].WrongPulse = false;
            _puzzleComplete = true;
            _levelsCompletedThisRun = Math.Max(_levelsCompletedThisRun, _puzzleNumber);
            _statusMessage = "LEVEL CLEAR";
            _detailMessage = _currentPuzzle.Operation == PuzzleOperation.Subtract
                ? $"CHANGE {FormatMoney(_currentPuzzle.CorrectAmountCents)}"
                : $"TOTAL {FormatMoney(_currentPuzzle.CorrectAmountCents)}";
            _hintChoiceIndex = choiceIndex;
            _hintTimer = 2.5f;

            if (ActiveGameMode.UsesTimer)
            {
                _modeTimerSeconds += ActiveGameMode.ClearTimeBonusSeconds;
                _detailMessage = _currentPuzzle.Operation == PuzzleOperation.Subtract
                    ? $"RIGHT CHANGE PLUS {ActiveGameMode.ClearTimeBonusSeconds:0} SEC"
                    : $"RIGHT TOTAL PLUS {ActiveGameMode.ClearTimeBonusSeconds:0} SEC";
            }

            TryPlaySound(_matchSound, 0.7f);
            TryPlaySound(_celebrateSound, 0.6f);
            AutoSaveProgress();
            return;
        }

        _choices[choiceIndex].Feedback = 1f;
        _choices[choiceIndex].WrongPulse = true;
        _statusMessage = "TRY AGAIN";
        _detailMessage = _currentPuzzle.Operation == PuzzleOperation.Subtract
            ? "CHECK THE BILL AND PRICE, THEN COUNT BACK THE CHANGE"
            : "LOOK AT THE MONEY AND COUNT ONE MORE TIME";
        TryPlaySound(_oopsSound, 0.55f);

        if (ActiveGameMode.Kind == GameModeKind.PennySteps)
        {
            ActivateHint(true);
        }

        AutoSaveProgress();
    }

    private void EndTimedSession()
    {
        if (_sessionEnded) return;
        _sessionEnded = true;
        _modeTimerSeconds = 0f;
        _hintChoiceIndex = -1;
        _hintTimer = 0f;
        _statusMessage = "TIME UP";
        _detailMessage = _levelsCompletedThisRun > 0 ? $"YOU CLEARED {_levelsCompletedThisRun} LEVELS" : "PLAY AGAIN FOR ANOTHER BRIGHT RUN";
        TryPlaySound(_oopsSound, 0.55f);
        AutoSaveProgress();
    }

    private void RequestManualHint()
    {
        if (ActivateHint(false))
        {
            ShowHintDialog("HINT", _currentPuzzle.HintMessage);
            return;
        }

        ShowHintDialog("ALL SET", "THIS TOTAL IS ALREADY READY TO GO");
    }

    private bool ActivateHint(bool automatic)
    {
        if (automatic && !_autoHintsEnabled)
        {
            return false;
        }

        var index = _choices.FindIndex(choice => choice.AmountCents == _currentPuzzle.CorrectAmountCents);
        if (index < 0) return false;

        _hintChoiceIndex = index;
        _hintTimer = 2.8f;
        _selectedChoiceIndex = index;
        _statusMessage = automatic ? "TRY THIS ONE" : "HINT READY";
        _detailMessage = automatic ? "THE HIGHLIGHTED CARD MATCHES THIS MONEY" : "THE MATCHING TOTAL IS HIGHLIGHTED";
        _idleHelpTimer = 0f;

        if (!automatic)
        {
            TryPlaySound(_hintSound, 0.6f);
        }

        return true;
    }

    private void UpdateGentleHelp(float deltaTime)
    {
        if (_screenState != ScreenState.Gameplay || _puzzleComplete || _sessionEnded || _hintDialogVisible) return;
        if (!_autoHintsEnabled) return;

        _idleHelpTimer += deltaTime;
        if (_hintTimer <= 0f && _idleHelpTimer >= ActiveGameMode.HintDelaySeconds)
        {
            ActivateHint(true);
        }
    }

    private void UpdateFeedback(float deltaTime)
    {
        if (_hintTimer > 0f)
        {
            _hintTimer = MathF.Max(0f, _hintTimer - deltaTime);
            if (_hintTimer <= 0f)
            {
                _hintChoiceIndex = -1;
            }
        }

        foreach (var choice in _choices)
        {
            choice.Feedback = MathF.Max(0f, choice.Feedback - (deltaTime * ChoiceFeedbackFadeSpeed));
            if (choice.Feedback <= 0.01f)
            {
                choice.WrongPulse = false;
            }
        }
    }

    private void ToggleTheme()
    {
        _themeMode = _themeMode == ThemeMode.Light ? ThemeMode.Dark : ThemeMode.Light;
        _statusMessage = $"{CurrentTheme.Name} MODE";
        _detailMessage = "THE LOOK CAN CHANGE ANY TIME";
        AutoSaveProgress();
    }

    private void ToggleSettingsDialog()
    {
        if (_settingsDialogVisible)
        {
            CloseSettingsDialog();
            return;
        }

        _settingsDialogVisible = true;
        _activeSlider = SettingsRowKind.None;
        _selectedSettingsEntryIndex = Math.Clamp(_selectedSettingsEntryIndex, 0, Math.Max(0, BuildSettingsEntries().Count - 1));
    }

    private void CloseSettingsDialog()
    {
        _settingsDialogVisible = false;
        _activeSlider = SettingsRowKind.None;
        AutoSaveProgress();
    }

    private void ShowHintDialog(string title, string message)
    {
        _hintDialogTitle = title;
        _hintDialogMessage = message;
        _hintDialogVisible = true;
    }

    private void CloseHintDialog()
    {
        _hintDialogVisible = false;
        _hintDialogTitle = string.Empty;
        _hintDialogMessage = string.Empty;
    }

    private void UpdateMenuHoverSelection(PointerSnapshot pointer)
    {
        _ = pointer;
    }

    private void UpdateChoiceHoverSelection(PointerSnapshot pointer)
    {
        if (_puzzleComplete || pointer.IsDown && pointer.IsTouch) return;

        for (var i = 0; i < _choices.Count; i++)
        {
            if (_choices[i].Bounds.Contains(pointer.Position))
            {
                _selectedChoiceIndex = i;
                return;
            }
        }
    }

    private void MoveMenuSelection(int delta)
    {
        if (!HasMenuSelection)
        {
            SetMenuSelection(delta >= 0 ? 0 : GameModes.Length - 1);
            return;
        }

        SetMenuSelection((_selectedMenuModeIndex + GameModes.Length + delta) % GameModes.Length);
    }

    private void SetMenuSelection(int index)
    {
        _selectedMenuModeIndex = Math.Clamp(index, 0, GameModes.Length - 1);
        var mode = SelectedMenuMode;
        _statusMessage = mode.Name;
        _detailMessage = mode.Description;
    }

    private void ClearMenuSelection()
    {
        _selectedMenuModeIndex = -1;
        _statusMessage = "SELECT A MODE";
        _detailMessage = "PICK A CARD, THEN CHOOSE NEW GAME OR CONTINUE";
    }

    private void MoveChoiceSelection(int delta)
    {
        if (_choices.Count == 0) return;
        _selectedChoiceIndex = (_selectedChoiceIndex + _choices.Count + delta) % _choices.Count;
        _idleHelpTimer = 0f;
    }

    private PointerSnapshot ReadPointer(MouseState mouse)
    {
        var touches = TouchPanel.GetState();
        if (touches.Count > 0)
        {
            var touch = touches[0];
            return new PointerSnapshot(touch.State is TouchLocationState.Pressed or TouchLocationState.Moved, new Point((int)touch.Position.X, (int)touch.Position.Y), true);
        }

        return new PointerSnapshot(mouse.LeftButton == ButtonState.Pressed, new Point(mouse.X, mouse.Y), false);
    }

    private void CommitInputState(KeyboardState keyboard, PointerSnapshot pointer)
    {
        _previousKeyboard = keyboard;
        _previousPointer = pointer;
    }

    private bool WasPressed(Keys key, KeyboardState current)
    {
        return current.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);
    }

    private List<SettingsEntry> BuildSettingsEntries()
    {
        return
        [
            new(SettingsRowKind.Theme, "THEME", CurrentTheme.Name),
            new(SettingsRowKind.TextSize, "TEXT", TextSizeLabel()),
            new(SettingsRowKind.VisualIntensity, "VISUALS", VisualIntensityLabel()),
            new(SettingsRowKind.Motion, "MOTION", _lowMotion ? "LOW" : "FULL"),
            new(SettingsRowKind.AutoHints, "AUTO HINTS", _autoHintsEnabled ? "ON" : "OFF"),
            new(SettingsRowKind.AudioEnabled, "AUDIO", _audioEnabled ? "ON" : "OFF"),
            new(SettingsRowKind.MasterVolume, "MASTER", VolumePercent(_masterVolume)),
            new(SettingsRowKind.EffectsVolume, "EFFECTS", VolumePercent(_effectsVolume)),
        ];
    }

    private void ApplySettingsRowAction(SettingsRowKind kind, int delta)
    {
        switch (kind)
        {
            case SettingsRowKind.Theme:
                ToggleTheme();
                break;
            case SettingsRowKind.TextSize:
                _textScaleBias = Math.Clamp(_textScaleBias + delta, -1, 2);
                LayoutBoard();
                break;
            case SettingsRowKind.VisualIntensity:
                _visualIntensity = Math.Clamp(_visualIntensity + (delta * 0.2f), 0.2f, 1.8f);
                break;
            case SettingsRowKind.Motion:
                _lowMotion = !_lowMotion;
                break;
            case SettingsRowKind.AutoHints:
                ToggleAutoHints();
                return;
            case SettingsRowKind.AudioEnabled:
                _audioEnabled = !_audioEnabled;
                break;
            case SettingsRowKind.MasterVolume:
                _masterVolume = Math.Clamp(_masterVolume + (delta * 0.1f), 0f, 1f);
                break;
            case SettingsRowKind.EffectsVolume:
                _effectsVolume = Math.Clamp(_effectsVolume + (delta * 0.1f), 0f, 1f);
                break;
        }

        AutoSaveProgress();
    }

    private string TextSizeLabel()
    {
        return _textScaleBias switch
        {
            <= -1 => "SMALL",
            0 => "NORMAL",
            1 => "LARGE",
            _ => "HUGE",
        };
    }

    private string VisualIntensityLabel()
    {
        return _visualIntensity switch
        {
            < 0.45f => "CALM",
            < 0.85f => "SOFT",
            < 1.2f => "NORMAL",
            < 1.55f => "BOLD",
            _ => "LOUD",
        };
    }

    private void UpdateSliderValueFromPointer(SettingsRowKind row, Point position)
    {
        var bounds = GetVolumeSliderBounds(row);
        if (bounds == Rectangle.Empty) return;

        var normalized = Math.Clamp((position.X - bounds.X) / (float)Math.Max(1, bounds.Width), 0f, 1f);
        if (row == SettingsRowKind.MasterVolume)
        {
            _masterVolume = normalized;
        }
        else if (row == SettingsRowKind.EffectsVolume)
        {
            _effectsVolume = normalized;
        }
        else if (row == SettingsRowKind.TextSize)
        {
            _textScaleBias = normalized switch
            {
                < 0.25f => -1,
                < 0.5f => 0,
                < 0.75f => 1,
                _ => 2,
            };
            LayoutBoard();
        }
        else if (row == SettingsRowKind.VisualIntensity)
        {
            _visualIntensity = Math.Clamp(0.2f + (normalized * 1.6f), 0.2f, 1.8f);
        }

        AutoSaveProgress();
    }

    private void ToggleAutoHints()
    {
        _autoHintsEnabled = !_autoHintsEnabled;
        if (!_autoHintsEnabled)
        {
            _hintChoiceIndex = -1;
            _hintTimer = 0f;
            _idleHelpTimer = 0f;
        }

        _statusMessage = _autoHintsEnabled ? "AUTO HINTS ON" : "AUTO HINTS OFF";
        _detailMessage = _autoHintsEnabled
            ? "HELP WILL APPEAR AFTER A SHORT PAUSE"
            : "MANUAL HINTS STILL WORK WITH THE HINT BUTTON";
        AutoSaveProgress();
    }

    private bool TryGetSettingsRow(Point position, out SettingsRowKind row)
    {
        var entries = BuildSettingsEntries();
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var (rowBounds, _, valueBounds) = GetSettingsEntryBounds(i);
            if (rowBounds.Contains(position) || valueBounds.Contains(position))
            {
                row = entry.Kind;
                return true;
            }
        }

        row = SettingsRowKind.None;
        return false;
    }

    private void LoadAudio()
    {
        try
        {
            _pickUpSound = GeneratedAudio.CreatePickUpSound();
            _hintSound = GeneratedAudio.CreateHintSound();
            _matchSound = GeneratedAudio.CreateMatchSound();
            _oopsSound = GeneratedAudio.CreateOopsSound();
            _celebrateSound = GeneratedAudio.CreateCelebrateSound();
        }
        catch
        {
            _pickUpSound = null;
            _hintSound = null;
            _matchSound = null;
            _oopsSound = null;
            _celebrateSound = null;
        }
    }

    private void TryPlaySound(SoundEffect sound, float volume)
    {
        if (sound == null || !_audioEnabled) return;

        try
        {
            sound.Play(Math.Clamp(volume * _masterVolume * _effectsVolume, 0f, 1f), 0f, 0f);
        }
        catch
        {
        }
    }

    private void UpdateLayoutIfViewportChanged()
    {
        if (GraphicsDevice == null) return;

        var viewport = GraphicsDevice.Viewport.Bounds;
        if (viewport.Size == _lastViewportSize && _layout.ViewportBounds != Rectangle.Empty) return;

        _lastViewportSize = viewport.Size;
        LayoutBoard();
    }

    private void Shuffle<T>(IList<T> values)
    {
        for (var i = values.Count - 1; i > 0; i--)
        {
            var swapIndex = _random.Next(i + 1);
            (values[i], values[swapIndex]) = (values[swapIndex], values[i]);
        }
    }
}
