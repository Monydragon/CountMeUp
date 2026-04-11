using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CountMeUp;

public partial class CountMeUpGame : Game
{
    private const int ScreenshotCaptureSettlingFrames = 3;

    private readonly GraphicsDeviceManager _graphics;
    private readonly PixelTextRenderer _text = new();
    private readonly PlatformCapabilities _platform = GetPlatformCapabilities();
    private readonly List<PuzzlePlan> _sessionPuzzles = [];
    private readonly List<MoneyPieceSprite> _targetPieces = [];
    private readonly List<ChoiceCard> _choices = [];
    private readonly Dictionary<MoneyPieceKind, Texture2D> _moneyTextures = [];
    private readonly PaletteColor[] _palette =
    [
        new("AQUA", new Color(73, 210, 230), new Color(209, 248, 255), new Color(25, 122, 143)),
        new("PEACH", new Color(255, 153, 121), new Color(255, 227, 214), new Color(183, 84, 47)),
        new("LEMON", new Color(255, 208, 82), new Color(255, 241, 179), new Color(178, 122, 17)),
        new("SKY", new Color(121, 163, 255), new Color(224, 233, 255), new Color(69, 95, 191)),
        new("LIME", new Color(154, 221, 106), new Color(226, 248, 198), new Color(80, 140, 38)),
        new("PINK", new Color(255, 128, 177), new Color(255, 217, 234), new Color(176, 57, 105)),
    ];

    private readonly bool _captureScreenshots;
    private readonly string _screenshotDirectory;
    private readonly bool _captureDarkMode;

    private Random _random = new();
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;
    private Texture2D _logoTexture;
    private SoundEffect _pickUpSound;
    private SoundEffect _hintSound;
    private SoundEffect _matchSound;
    private SoundEffect _oopsSound;
    private SoundEffect _celebrateSound;
    private KeyboardState _previousKeyboard;
    private PointerSnapshot _previousPointer;
    private LayoutMetrics _layout;
    private Point _lastViewportSize;
    private PuzzlePlan _currentPuzzle;
    private int _selectedChoiceIndex;
    private int _selectedMenuModeIndex = -1;
    private int _selectedSettingsEntryIndex;
    private int _puzzleNumber = 1;
    private int _sessionSeed;
    private int _activeGameModeIndex = 1;
    private int _levelsCompletedThisRun;
    private int _hintChoiceIndex = -1;
    private int _automaticScreenshotStage = -1;
    private int _queuedScreenshotFrames;
    private float _hintTimer;
    private float _idleHelpTimer;
    private float _modeTimerSeconds;
    private float _sceneTime;
    private float _masterVolume = 1f;
    private float _effectsVolume = 1f;
    private float _visualIntensity = 1f;
    private ThemeMode _themeMode = ThemeMode.Light;
    private ScreenState _screenState = ScreenState.MainMenu;
    private SettingsRowKind _activeSlider = SettingsRowKind.None;
    private ThicknessInsets _safeAreaInsets;
    private string _statusMessage = "COUNT THE MONEY";
    private string _detailMessage = "BABY STEPS WITH U.S. COINS";
    private string _hintDialogTitle = string.Empty;
    private string _hintDialogMessage = string.Empty;
    private string _queuedScreenshotPath = string.Empty;
    private string _saveFilePath;
    private bool _hintDialogVisible;
    private bool _settingsDialogVisible;
    private bool _autoHintsEnabled = true;
    private bool _lowMotion = true;
    private bool _puzzleComplete;
    private bool _sessionEnded;
    private bool _audioEnabled = true;
    private bool _hasSavedProgress;
    private bool _queuedScreenshotReady;
    private SaveState _loadedSave;
    private int _textScaleBias;

    private GameTheme CurrentTheme => _themeMode == ThemeMode.Light ? LightTheme : DarkTheme;
    private GameModeDefinition ActiveGameMode => GameModes[Math.Clamp(_activeGameModeIndex, 0, GameModes.Length - 1)];
    private GameModeDefinition SelectedMenuMode => GameModes[Math.Clamp(_selectedMenuModeIndex, 0, GameModes.Length - 1)];
    private bool HasMenuSelection => _selectedMenuModeIndex >= 0 && _selectedMenuModeIndex < GameModes.Length;

    public CountMeUpGame(
        bool captureScreenshots = false,
        string screenshotDirectory = "",
        bool captureDarkMode = false,
        int preferredWidth = 1280,
        int preferredHeight = 820)
    {
        _captureScreenshots = captureScreenshots;
        _screenshotDirectory = screenshotDirectory;
        _captureDarkMode = captureDarkMode;
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "Count Me Up";
        Exiting += (_, _) => AutoSaveProgress();
        _graphics.PreferredBackBufferWidth = Math.Max(320, preferredWidth);
        _graphics.PreferredBackBufferHeight = Math.Max(320, preferredHeight);
        _graphics.SupportedOrientations =
            DisplayOrientation.LandscapeLeft |
            DisplayOrientation.LandscapeRight |
            DisplayOrientation.Portrait |
            DisplayOrientation.PortraitDown;
#if ANDROID || IOS
        _graphics.IsFullScreen = true;
#endif
    }

    protected override void Initialize()
    {
        try
        {
            Window.AllowUserResizing = _platform.SupportsWindowResize;
        }
        catch
        {
        }

        Microsoft.Xna.Framework.Input.Touch.TouchPanel.EnabledGestures = Microsoft.Xna.Framework.Input.Touch.GestureType.None;
        _graphics.ApplyChanges();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = GeneratedArt.CreateSolidPixel(GraphicsDevice);
        LoadMoneyTextures();
        LoadAudio();
        TryLoadSave();
        OpenMainMenu();

        if (_captureScreenshots)
        {
            BeginAutomaticScreenshotCapture();
        }
    }

    protected override void UnloadContent()
    {
        _pickUpSound?.Dispose();
        _hintSound?.Dispose();
        _matchSound?.Dispose();
        _oopsSound?.Dispose();
        _celebrateSound?.Dispose();

        foreach (var texture in _moneyTextures.Values)
        {
            texture.Dispose();
        }

        _moneyTextures.Clear();
        _logoTexture?.Dispose();
        _pixel?.Dispose();
        _spriteBatch?.Dispose();
        base.UnloadContent();
    }

    public void SetSafeAreaInsets(int left, int top, int right, int bottom)
    {
        var next = new ThicknessInsets(
            Math.Max(0, left),
            Math.Max(0, top),
            Math.Max(0, right),
            Math.Max(0, bottom));

        if (_safeAreaInsets == next)
        {
            return;
        }

        _safeAreaInsets = next;
        if (GraphicsDevice is not null)
        {
            LayoutBoard();
        }
    }

    private enum ScreenState
    {
        MainMenu,
        Gameplay,
    }

    private enum GameModeKind
    {
        PennySteps,
        CoinCombo,
        QuickCount,
    }

    private enum ThemeMode
    {
        Light,
        Dark,
    }

    private enum SettingsRowKind
    {
        None,
        Theme,
        Motion,
        AutoHints,
        AudioEnabled,
        TextSize,
        VisualIntensity,
        MasterVolume,
        EffectsVolume,
    }

    private readonly record struct PointerSnapshot(bool IsDown, Point Position, bool IsTouch);
    private readonly record struct GridLayoutResult(int Columns, Rectangle[] Bounds);
    private readonly record struct GameModeDefinition(GameModeKind Kind, PuzzleOperation Operation, string Name, string Subtitle, string Description, string Badge, MoneyPieceKind PreviewPiece, bool UsesTimer, float StartTimeSeconds, float ClearTimeBonusSeconds, float HintDelaySeconds, int MaxPieces);
    private readonly record struct SettingsEntry(SettingsRowKind Kind, string Label, string Value);
    private readonly record struct PlatformCapabilities(string TargetLabel, bool SupportsWindowResize);
    private readonly record struct ThicknessInsets(int Left, int Top, int Right, int Bottom);
    private readonly record struct ButtonColors(Color Fill, Color Border, Color PressedFill, Color PressedBorder, Color Text);
    private readonly record struct GameTheme(
        string Name,
        Color Clear,
        Color Background,
        Color HeaderBand,
        Color FooterBand,
        Color TextPrimary,
        Color TextSecondary,
        Color TextMuted,
        Color PanelFill,
        Color PanelBorder,
        Color ModalTitle,
        Color ModalText,
        Color CandidateFill,
        Color CandidateBorder,
        Color CandidateSelectedFill,
        Color CandidateSelectedBorder,
        Color CandidateHintBorder,
        Color CandidateHintGlow,
        Color SuccessFill,
        Color SuccessGlow,
        Color ErrorFill,
        Color ErrorBorder,
        Color Shadow,
        ButtonColors ThemeButton,
        ButtonColors HintButton,
        ButtonColors NextButton,
        ButtonColors DialogButton);
    private readonly record struct LayoutMetrics(
        Rectangle ViewportBounds,
        Rectangle SafeBounds,
        Rectangle HeaderBand,
        Rectangle LeftChip,
        Rectangle SettingsButton,
        Rectangle MoneyArea,
        Rectangle ChoicesArea,
        Rectangle FooterBounds,
        Rectangle MenuButton,
        Rectangle AutoHintToggleButton,
        Rectangle HintButton,
        Rectangle MenuDetailBounds,
        Rectangle CompletionDialogBounds,
        Rectangle NextButton,
        Rectangle HintDialogBounds,
        Rectangle HintDialogButton,
        Rectangle SettingsDialogBounds,
        Rectangle SettingsCloseButton,
        int OuterMargin,
        int SectionGap,
        int TitleScale,
        int SubtitleScale,
        int BodyScale,
        int HelperScale,
        int StatusScale,
        bool IsCompact,
        bool IsPortrait,
        bool IsNarrowPhone,
        bool IsShortLandscape);

    private static PlatformCapabilities GetPlatformCapabilities()
    {
#if BLAZORGL
        return new PlatformCapabilities("WEB", false);
#elif ANDROID || IOS
        return new PlatformCapabilities("MOBILE", false);
#else
        return new PlatformCapabilities("DESKTOP", true);
#endif
    }
}
