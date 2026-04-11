using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CountMeUp;

public partial class CountMeUpGame
{
    private sealed class SaveState
    {
        public int ActiveGameModeIndex { get; set; }
        public int SelectedMenuModeIndex { get; set; }
        public int PuzzleNumber { get; set; }
        public int SessionSeed { get; set; }
        public int LevelsCompletedThisRun { get; set; }
        public int SelectedChoiceIndex { get; set; }
        public int HintChoiceIndex { get; set; }
        public float HintTimer { get; set; }
        public float IdleHelpTimer { get; set; }
        public float ModeTimerSeconds { get; set; }
        public bool PuzzleComplete { get; set; }
        public bool SessionEnded { get; set; }
        public bool AudioEnabled { get; set; }
        public bool AutoHintsEnabled { get; set; }
        public bool LowMotion { get; set; }
        public int TextScaleBias { get; set; }
        public float MasterVolume { get; set; }
        public float EffectsVolume { get; set; }
        public float VisualIntensity { get; set; }
        public string ThemeMode { get; set; } = "Light";
        public string StatusMessage { get; set; } = string.Empty;
        public string DetailMessage { get; set; } = string.Empty;
    }

    private string SaveFilePath => _saveFilePath ??= ResolveSaveFilePath();

    private void TryLoadSave()
    {
        _hasSavedProgress = false;

        try
        {
            if (!File.Exists(SaveFilePath))
            {
                return;
            }

            var values = ParseSaveLines(File.ReadAllLines(SaveFilePath));
            var save = new SaveState
            {
                ActiveGameModeIndex = GetInt(values, nameof(SaveState.ActiveGameModeIndex), 1),
                SelectedMenuModeIndex = GetInt(values, nameof(SaveState.SelectedMenuModeIndex), 1),
                PuzzleNumber = GetInt(values, nameof(SaveState.PuzzleNumber), 1),
                SessionSeed = GetInt(values, nameof(SaveState.SessionSeed), 0),
                LevelsCompletedThisRun = GetInt(values, nameof(SaveState.LevelsCompletedThisRun), 0),
                SelectedChoiceIndex = GetInt(values, nameof(SaveState.SelectedChoiceIndex), 0),
                HintChoiceIndex = GetInt(values, nameof(SaveState.HintChoiceIndex), -1),
                HintTimer = GetFloat(values, nameof(SaveState.HintTimer), 0f),
                IdleHelpTimer = GetFloat(values, nameof(SaveState.IdleHelpTimer), 0f),
                ModeTimerSeconds = GetFloat(values, nameof(SaveState.ModeTimerSeconds), 0f),
                PuzzleComplete = GetBool(values, nameof(SaveState.PuzzleComplete), false),
                SessionEnded = GetBool(values, nameof(SaveState.SessionEnded), false),
                AudioEnabled = GetBool(values, nameof(SaveState.AudioEnabled), true),
                AutoHintsEnabled = GetBool(values, nameof(SaveState.AutoHintsEnabled), true),
                LowMotion = GetBool(values, nameof(SaveState.LowMotion), true),
                TextScaleBias = GetInt(values, nameof(SaveState.TextScaleBias), 0),
                MasterVolume = GetFloat(values, nameof(SaveState.MasterVolume), 1f),
                EffectsVolume = GetFloat(values, nameof(SaveState.EffectsVolume), 1f),
                VisualIntensity = GetFloat(values, nameof(SaveState.VisualIntensity), 1f),
                ThemeMode = GetString(values, nameof(SaveState.ThemeMode), "Light"),
                StatusMessage = GetString(values, nameof(SaveState.StatusMessage), string.Empty),
                DetailMessage = GetString(values, nameof(SaveState.DetailMessage), string.Empty)
            };

            _loadedSave = save;
            _hasSavedProgress = save.SessionSeed != 0;
            _selectedMenuModeIndex = Math.Clamp(save.SelectedMenuModeIndex, 0, GameModes.Length - 1);
            _activeGameModeIndex = Math.Clamp(save.ActiveGameModeIndex, 0, GameModes.Length - 1);
            _audioEnabled = save.AudioEnabled;
            _autoHintsEnabled = save.AutoHintsEnabled;
            _lowMotion = save.LowMotion;
            _textScaleBias = Math.Clamp(save.TextScaleBias, -1, 2);
            _masterVolume = Math.Clamp(save.MasterVolume, 0f, 1f);
            _effectsVolume = Math.Clamp(save.EffectsVolume, 0f, 1f);
            _visualIntensity = Math.Clamp(save.VisualIntensity, 0.2f, 1.8f);
            _themeMode = string.Equals(save.ThemeMode, nameof(ThemeMode.Dark), StringComparison.OrdinalIgnoreCase)
                ? ThemeMode.Dark
                : ThemeMode.Light;
        }
        catch
        {
            _loadedSave = null;
            _hasSavedProgress = false;
        }
    }

    private void ContinueSavedGame()
    {
        if (_loadedSave == null)
        {
            return;
        }

        ApplySaveState(_loadedSave);
    }

    private void ApplySaveState(SaveState save)
    {
        _activeGameModeIndex = Math.Clamp(save.ActiveGameModeIndex, 0, GameModes.Length - 1);
        _selectedMenuModeIndex = Math.Clamp(save.SelectedMenuModeIndex, 0, GameModes.Length - 1);
        _sessionSeed = save.SessionSeed;
        _levelsCompletedThisRun = Math.Max(0, save.LevelsCompletedThisRun);
        _selectedChoiceIndex = Math.Max(0, save.SelectedChoiceIndex);
        _hintChoiceIndex = save.HintChoiceIndex;
        _hintTimer = Math.Max(0f, save.HintTimer);
        _idleHelpTimer = Math.Max(0f, save.IdleHelpTimer);
        _modeTimerSeconds = Math.Max(0f, save.ModeTimerSeconds);
        _puzzleComplete = save.PuzzleComplete;
        _sessionEnded = save.SessionEnded;
        _audioEnabled = save.AudioEnabled;
        _autoHintsEnabled = save.AutoHintsEnabled;
        _lowMotion = save.LowMotion;
        _textScaleBias = Math.Clamp(save.TextScaleBias, -1, 2);
        _masterVolume = Math.Clamp(save.MasterVolume, 0f, 1f);
        _effectsVolume = Math.Clamp(save.EffectsVolume, 0f, 1f);
        _visualIntensity = Math.Clamp(save.VisualIntensity, 0.2f, 1.8f);
        _themeMode = string.Equals(save.ThemeMode, nameof(ThemeMode.Dark), StringComparison.OrdinalIgnoreCase)
            ? ThemeMode.Dark
            : ThemeMode.Light;
        _statusMessage = string.IsNullOrWhiteSpace(save.StatusMessage) ? "COUNT THE MONEY" : save.StatusMessage;
        _detailMessage = string.IsNullOrWhiteSpace(save.DetailMessage) ? "BABY STEPS WITH U.S. COINS" : save.DetailMessage;

        _random = new Random(_sessionSeed);
        _sessionPuzzles.Clear();
        for (var i = 1; i <= InitialSessionPuzzleCount; i++)
        {
            _sessionPuzzles.Add(GeneratePuzzlePlan(i));
        }

        _screenState = ScreenState.Gameplay;
        BuildPuzzle(Math.Max(1, save.PuzzleNumber));
        _selectedChoiceIndex = Math.Clamp(save.SelectedChoiceIndex, 0, Math.Max(0, _choices.Count - 1));
        _hintChoiceIndex = save.HintChoiceIndex >= 0 && save.HintChoiceIndex < _choices.Count ? save.HintChoiceIndex : -1;
        _puzzleComplete = save.PuzzleComplete;
        _sessionEnded = save.SessionEnded;
        _modeTimerSeconds = Math.Max(0f, save.ModeTimerSeconds);
        _statusMessage = string.IsNullOrWhiteSpace(save.StatusMessage) ? _statusMessage : save.StatusMessage;
        _detailMessage = string.IsNullOrWhiteSpace(save.DetailMessage) ? _detailMessage : save.DetailMessage;
    }

    private void AutoSaveProgress()
    {
        if (_captureScreenshots)
        {
            return;
        }

        if (_screenState == ScreenState.MainMenu && _sessionSeed == 0)
        {
            _hasSavedProgress = false;
            return;
        }

        try
        {
            var directory = Path.GetDirectoryName(SaveFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var lines = new[]
            {
                $"{nameof(SaveState.ActiveGameModeIndex)}={_activeGameModeIndex}",
                $"{nameof(SaveState.SelectedMenuModeIndex)}={_selectedMenuModeIndex}",
                $"{nameof(SaveState.PuzzleNumber)}={_puzzleNumber}",
                $"{nameof(SaveState.SessionSeed)}={_sessionSeed}",
                $"{nameof(SaveState.LevelsCompletedThisRun)}={_levelsCompletedThisRun}",
                $"{nameof(SaveState.SelectedChoiceIndex)}={_selectedChoiceIndex}",
                $"{nameof(SaveState.HintChoiceIndex)}={_hintChoiceIndex}",
                $"{nameof(SaveState.HintTimer)}={FormatFloat(_hintTimer)}",
                $"{nameof(SaveState.IdleHelpTimer)}={FormatFloat(_idleHelpTimer)}",
                $"{nameof(SaveState.ModeTimerSeconds)}={FormatFloat(_modeTimerSeconds)}",
                $"{nameof(SaveState.PuzzleComplete)}={_puzzleComplete}",
                $"{nameof(SaveState.SessionEnded)}={_sessionEnded}",
                $"{nameof(SaveState.AudioEnabled)}={_audioEnabled}",
                $"{nameof(SaveState.AutoHintsEnabled)}={_autoHintsEnabled}",
                $"{nameof(SaveState.LowMotion)}={_lowMotion}",
                $"{nameof(SaveState.TextScaleBias)}={_textScaleBias}",
                $"{nameof(SaveState.MasterVolume)}={FormatFloat(_masterVolume)}",
                $"{nameof(SaveState.EffectsVolume)}={FormatFloat(_effectsVolume)}",
                $"{nameof(SaveState.VisualIntensity)}={FormatFloat(_visualIntensity)}",
                $"{nameof(SaveState.ThemeMode)}={_themeMode}",
                $"{nameof(SaveState.StatusMessage)}={Escape(_statusMessage)}",
                $"{nameof(SaveState.DetailMessage)}={Escape(_detailMessage)}"
            };

            File.WriteAllLines(SaveFilePath, lines);

            _loadedSave = new SaveState
            {
                ActiveGameModeIndex = _activeGameModeIndex,
                SelectedMenuModeIndex = _selectedMenuModeIndex,
                PuzzleNumber = _puzzleNumber,
                SessionSeed = _sessionSeed,
                LevelsCompletedThisRun = _levelsCompletedThisRun,
                SelectedChoiceIndex = _selectedChoiceIndex,
                HintChoiceIndex = _hintChoiceIndex,
                HintTimer = _hintTimer,
                IdleHelpTimer = _idleHelpTimer,
                ModeTimerSeconds = _modeTimerSeconds,
                PuzzleComplete = _puzzleComplete,
                SessionEnded = _sessionEnded,
                AudioEnabled = _audioEnabled,
                AutoHintsEnabled = _autoHintsEnabled,
                LowMotion = _lowMotion,
                TextScaleBias = _textScaleBias,
                MasterVolume = _masterVolume,
                EffectsVolume = _effectsVolume,
                VisualIntensity = _visualIntensity,
                ThemeMode = _themeMode.ToString(),
                StatusMessage = _statusMessage,
                DetailMessage = _detailMessage
            };

            _hasSavedProgress = _sessionSeed != 0;
        }
        catch
        {
        }
    }

    private void ClearSavedProgress()
    {
        _loadedSave = null;
        _hasSavedProgress = false;

        try
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }
        }
        catch
        {
        }
    }

    private static string ResolveSaveFilePath()
    {
        try
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root))
            {
                root = AppContext.BaseDirectory;
            }

            return Path.Combine(root, "CountMeUp", "savegame.txt");
        }
        catch
        {
            return Path.Combine(AppContext.BaseDirectory, "savegame.txt");
        }
    }

    private static Dictionary<string, string> ParseSaveLines(IEnumerable<string> lines)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..];
            result[key] = Unescape(value);
        }

        return result;
    }

    private static string GetString(Dictionary<string, string> values, string key, string fallback)
    {
        return values.TryGetValue(key, out var value) ? value : fallback;
    }

    private static int GetInt(Dictionary<string, string> values, string key, int fallback)
    {
        return values.TryGetValue(key, out var value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : fallback;
    }

    private static float GetFloat(Dictionary<string, string> values, string key, float fallback)
    {
        return values.TryGetValue(key, out var value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : fallback;
    }

    private static bool GetBool(Dictionary<string, string> values, string key, bool fallback)
    {
        return values.TryGetValue(key, out var value) && bool.TryParse(value, out var parsed)
            ? parsed
            : fallback;
    }

    private static string FormatFloat(float value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string Escape(string value)
    {
        return (value ?? string.Empty)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
    }

    private static string Unescape(string value)
    {
        return (value ?? string.Empty)
            .Replace("\\n", "\n", StringComparison.Ordinal)
            .Replace("\\r", "\r", StringComparison.Ordinal)
            .Replace("\\\\", "\\", StringComparison.Ordinal);
    }
}
