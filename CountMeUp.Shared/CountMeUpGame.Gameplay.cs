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

        UpdateGameplay(keyboard, pointer, pointerPressed, hintPressed, confirmPressed, deltaTime);
        CommitInputState(keyboard, pointer);
        base.Update(gameTime);
    }

    private void UpdateMainMenu(KeyboardState keyboard, PointerSnapshot pointer, bool pointerPressed, bool confirmPressed)
    {
        UpdateMenuHoverSelection(pointer);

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

            for (var i = 0; i < GameModes.Length; i++)
            {
                if (GetMenuCardBounds(i).Contains(pointer.Position))
                {
                    SetMenuSelection(i);
                    StartSelectedMode();
                    return;
                }
            }
        }

        if (confirmPressed)
        {
            StartSelectedMode();
        }
    }

    private void UpdateGameplay(KeyboardState keyboard, PointerSnapshot pointer, bool pointerPressed, bool hintPressed, bool confirmPressed, float deltaTime)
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
            if (row is SettingsRowKind.MasterVolume or SettingsRowKind.EffectsVolume)
            {
                _activeSlider = row;
                UpdateSliderValueFromPointer(row, pointer.Position);
            }
            else
            {
                ApplySettingsRowAction(row, 1);
            }
        }

        if (_activeSlider is SettingsRowKind.MasterVolume or SettingsRowKind.EffectsVolume && pointer.IsDown)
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
        SetMenuSelection(_activeGameModeIndex);
    }

    private void StartSelectedMode()
    {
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

        foreach (var piece in _currentPuzzle.Pieces)
        {
            _targetPieces.Add(new MoneyPieceSprite(piece));
        }

        foreach (var choice in _currentPuzzle.Choices)
        {
            _choices.Add(new ChoiceCard(choice));
        }

        LayoutBoard();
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
        var pieces = ActiveGameMode.Kind switch
        {
            GameModeKind.PennySteps => GeneratePennyStepsPieces(puzzleNumber),
            GameModeKind.QuickCount => GenerateMixedPieces(puzzleNumber, true),
            _ => GenerateMixedPieces(puzzleNumber, false),
        };

        var total = pieces.Sum(kind => GetDefinition(kind).ValueCents);
        var choices = BuildChoices(total, pieces);
        return new PuzzlePlan(
            puzzleNumber,
            pieces,
            choices,
            total,
            BuildLessonTitle(pieces, puzzleNumber),
            BuildLessonBody(pieces, puzzleNumber),
            BuildHintMessage(pieces, total));
    }

    private MoneyPieceKind[] GeneratePennyStepsPieces(int puzzleNumber)
    {
        var tier = (puzzleNumber - 1) / 3;
        var kind = tier switch
        {
            0 => MoneyPieceKind.Penny,
            1 => MoneyPieceKind.Nickel,
            2 => MoneyPieceKind.Dime,
            3 => MoneyPieceKind.Quarter,
            _ => MoneyPieceKind.DollarBill,
        };

        var count = kind switch
        {
            MoneyPieceKind.Penny => Math.Clamp(2 + puzzleNumber, 2, 8),
            MoneyPieceKind.Nickel => Math.Clamp(1 + (puzzleNumber - 3), 2, 6),
            MoneyPieceKind.Dime => Math.Clamp(1 + (puzzleNumber - 6), 2, 6),
            MoneyPieceKind.Quarter => Math.Clamp(1 + (puzzleNumber - 9), 2, 5),
            _ => Math.Clamp(1 + (puzzleNumber - 12), 2, 5),
        };

        return Enumerable.Repeat(kind, count).ToArray();
    }

    private MoneyPieceKind[] GenerateMixedPieces(int puzzleNumber, bool timed)
    {
        var allowed = new List<MoneyPieceKind>
        {
            MoneyPieceKind.Penny,
            MoneyPieceKind.Nickel,
        };

        if (puzzleNumber >= 2) allowed.Add(MoneyPieceKind.Dime);
        if (puzzleNumber >= 4) allowed.Add(MoneyPieceKind.Quarter);
        if (puzzleNumber >= 7) allowed.Add(MoneyPieceKind.DollarBill);
        if (timed && puzzleNumber >= 10) allowed.Add(MoneyPieceKind.FiveDollarBill);

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var pieceCount = Math.Clamp((timed ? 3 : 2) + (puzzleNumber / 2), 2, ActiveGameMode.MaxPieces);
            var pieces = new List<MoneyPieceKind>(pieceCount);

            for (var i = 0; i < pieceCount; i++)
            {
                var index = Math.Clamp(_random.Next(allowed.Count + 2), 0, allowed.Count - 1);
                var kind = allowed[index];
                if (kind == MoneyPieceKind.FiveDollarBill && pieces.Count(piece => piece == kind) > 0)
                {
                    kind = MoneyPieceKind.DollarBill;
                }

                pieces.Add(kind);
            }

            if (allowed.Count > 1 && pieces.Distinct().Count() == 1)
            {
                pieces[_random.Next(pieces.Count)] = allowed[Math.Min(allowed.Count - 1, 1)];
            }

            var total = pieces.Sum(piece => GetDefinition(piece).ValueCents);
            if ((!timed && total <= 600) || total <= 1200)
            {
                return pieces.ToArray();
            }
        }

        return [MoneyPieceKind.Quarter, MoneyPieceKind.Dime, MoneyPieceKind.Nickel];
    }

    private int[] BuildChoices(int correctAmount, IReadOnlyList<MoneyPieceKind> pieces)
    {
        var results = new HashSet<int> { correctAmount };
        var smallestValue = pieces.Min(piece => GetDefinition(piece).ValueCents);
        var primaryStep = DetermineHintStep(pieces);
        var offsets = new[] { smallestValue, primaryStep, primaryStep * 2, 5, 10, 25, 50, 100 };

        foreach (var offset in offsets.Distinct())
        {
            if (correctAmount - offset > 0) results.Add(correctAmount - offset);
            results.Add(correctAmount + offset);
            if (results.Count >= 8) break;
        }

        while (results.Count < 6)
        {
            results.Add(Math.Max(1, correctAmount + ((_random.Next(2) == 0 ? -1 : 1) * (primaryStep + (_random.Next(1, 4) * smallestValue)))));
        }

        var options = results.Where(value => value != correctAmount).ToList();
        Shuffle(options);
        var picks = options.Take(2).Append(correctAmount).ToList();
        Shuffle(picks);
        return picks.ToArray();
    }

    private string BuildLessonTitle(IReadOnlyList<MoneyPieceKind> pieces, int puzzleNumber)
    {
        if (pieces.All(piece => piece == pieces[0]))
        {
            return GetDefinition(pieces[0]).ValueCents switch
            {
                1 => "COUNT BY ONES",
                5 => "COUNT BY FIVES",
                10 => "COUNT BY TENS",
                25 => "COUNT BY TWENTY FIVES",
                _ => "COUNT DOLLAR STEPS",
            };
        }

        return puzzleNumber < 6 ? "ADD THE COINS" : "START BIG THEN ADD MORE";
    }

    private string BuildLessonBody(IReadOnlyList<MoneyPieceKind> pieces, int puzzleNumber)
    {
        if (pieces.All(piece => piece == pieces[0]))
        {
            return $"{GetDefinition(pieces[0]).Name} PRACTICE WITH ONE TOTAL CARD THAT MATCHES";
        }

        return puzzleNumber < 6
            ? "LOOK AT EACH COIN AND ADD THE TOTAL TOGETHER"
            : "COUNT THE BIGGER MONEY FIRST THEN ADD THE SMALLER PARTS";
    }

    private string BuildHintMessage(IReadOnlyList<MoneyPieceKind> pieces, int total)
    {
        if (pieces.All(piece => piece == pieces[0]))
        {
            var def = GetDefinition(pieces[0]);
            if (def.ValueCents == 1)
            {
                return $"{pieces.Count} {def.PluralName}. COUNT THEM ONE BY ONE TO GET {FormatMoney(total)}.";
            }

            var steps = Enumerable.Range(1, pieces.Count).Select(index => FormatMoney(def.ValueCents * index));
            return $"{pieces.Count} {def.PluralName}. COUNT BY {FormatStepName(def.ValueCents)}: {string.Join(", ", steps)}.";
        }

        var grouped = pieces.GroupBy(piece => piece).OrderByDescending(group => GetDefinition(group.Key).ValueCents).Select(group => $"{group.Count()} {GetDefinition(group.Key).PluralName}");
        var mathTrail = pieces.OrderByDescending(piece => GetDefinition(piece).ValueCents).Select(piece => FormatMoney(GetDefinition(piece).ValueCents));
        return $"{string.Join(", ", grouped)}. ADD THEM LIKE THIS: {string.Join(" + ", mathTrail)} = {FormatMoney(total)}.";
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
            _detailMessage = $"TOTAL {FormatMoney(_currentPuzzle.CorrectAmountCents)}";
            _hintChoiceIndex = choiceIndex;
            _hintTimer = 2.5f;

            if (ActiveGameMode.UsesTimer)
            {
                _modeTimerSeconds += ActiveGameMode.ClearTimeBonusSeconds;
                _detailMessage = $"RIGHT TOTAL PLUS {ActiveGameMode.ClearTimeBonusSeconds:0} SEC";
            }

            TryPlaySound(_matchSound, 0.7f);
            TryPlaySound(_celebrateSound, 0.6f);
            return;
        }

        _choices[choiceIndex].Feedback = 1f;
        _choices[choiceIndex].WrongPulse = true;
        _statusMessage = "TRY AGAIN";
        _detailMessage = "LOOK AT THE MONEY AND COUNT ONE MORE TIME";
        TryPlaySound(_oopsSound, 0.55f);

        if (ActiveGameMode.Kind == GameModeKind.PennySteps)
        {
            ActivateHint(true);
        }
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
        if (pointer.IsDown && pointer.IsTouch) return;

        for (var i = 0; i < GameModes.Length; i++)
        {
            if (GetMenuCardBounds(i).Contains(pointer.Position))
            {
                SetMenuSelection(i);
                return;
            }
        }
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
        SetMenuSelection((_selectedMenuModeIndex + GameModes.Length + delta) % GameModes.Length);
    }

    private void SetMenuSelection(int index)
    {
        _selectedMenuModeIndex = Math.Clamp(index, 0, GameModes.Length - 1);
        var mode = SelectedMenuMode;
        _statusMessage = mode.Name;
        _detailMessage = mode.Description;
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
            new(SettingsRowKind.Motion, "MOTION", _lowMotion ? "LOW" : "FULL"),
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
            case SettingsRowKind.Motion:
                _lowMotion = !_lowMotion;
                break;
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
