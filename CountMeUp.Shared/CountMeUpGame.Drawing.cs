using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CountMeUp;

public partial class CountMeUpGame
{
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(CurrentTheme.Clear);
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        DrawBackground();
        DrawHeader();

        if (_screenState == ScreenState.MainMenu)
        {
            DrawMainMenu();
        }
        else
        {
            DrawGameplay();
            DrawFooter();
        }

        DrawBottomVersion();

        DrawCompletionDialog();
        DrawHintDialog();
        DrawSettingsDialog();

        _spriteBatch.End();
        SaveQueuedScreenshotIfNeeded();
        base.Draw(gameTime);
    }

    private void DrawBackground()
    {
        var theme = CurrentTheme;
        FillRectangle(_layout.ViewportBounds, theme.Background);
        DrawLedgerLines(_layout.ViewportBounds, theme.PanelBorder * Intensity(_themeMode == ThemeMode.Dark ? 0.12f : 0.08f));
        FillRectangle(_layout.HeaderBand, theme.HeaderBand);
        FillRectangle(_layout.FooterBounds, theme.FooterBand);

        DrawPaletteRibbon(
            new Rectangle(_layout.HeaderBand.X, _layout.HeaderBand.Bottom - 8, _layout.HeaderBand.Width, 8),
            0,
            _themeMode == ThemeMode.Dark ? 0.42f : 0.34f);

        DrawPaletteRibbon(
            new Rectangle(_layout.FooterBounds.X, _layout.FooterBounds.Y, _layout.FooterBounds.Width, 8),
            2,
            _themeMode == ThemeMode.Dark ? 0.38f : 0.30f);
    }

    private void DrawHeader()
    {
        var theme = CurrentTheme;
        var title = "COUNT ME UP";
        var titleScale = FitScaleToWidth(title, _layout.TitleScale, 1, _layout.SafeBounds.Width - 180);
        var titleSize = _text.MeasureText(title, titleScale);
        var titlePosition = new Vector2(
            _layout.SafeBounds.Center.X - (titleSize.X / 2f),
            _layout.HeaderBand.Y + (_layout.IsPortrait ? 10 : _layout.IsCompact ? 12 : 16));
        DrawText(title, titlePosition, theme.TextPrimary, titleScale);
        var titleBottom = (int)(titlePosition.Y + titleSize.Y + (_layout.IsPortrait ? 4 : 8));

        var subtitle = _screenState == ScreenState.MainMenu
            ? "BABY STEPS WITH REAL U.S. MONEY"
            : ActiveGameMode.UsesTimer
                ? $"{ActiveGameMode.Name}   {MathF.Ceiling(_modeTimerSeconds):0} SEC LEFT"
                : $"{ActiveGameMode.Name}   LEVEL {_puzzleNumber}";
        var subtitleScale = _layout.IsPortrait ? 1 : _layout.SubtitleScale;
        var subtitleSize = _text.MeasureText(subtitle, subtitleScale);
        var subtitlePosition = new Vector2(
            _layout.SafeBounds.Center.X - (subtitleSize.X / 2f),
            titleBottom + (_layout.IsPortrait ? 1 : 0));
        DrawText(subtitle, subtitlePosition, theme.TextSecondary, subtitleScale);

        var leftChipText = _screenState == ScreenState.MainMenu
            ? "MODES"
            : ActiveGameMode.UsesTimer
                ? $"{MathF.Ceiling(_modeTimerSeconds):0} SEC"
                : $"LEVEL {_puzzleNumber}";
        DrawRaisedPanel(_layout.LeftChip, theme.PanelFill, theme.PanelBorder);
        DrawCenteredText(leftChipText, _layout.LeftChip, theme.TextPrimary, _layout.IsCompact ? 1 : 2);

        DrawRaisedPanel(_layout.SettingsButton, theme.ThemeButton.Fill, theme.ThemeButton.Border);
        DrawSettingsIcon(_layout.SettingsButton, theme.ThemeButton.Text);
    }

    private void DrawMainMenu()
    {
        for (var i = 0; i < GameModes.Length; i++)
        {
            DrawModeCard(GameModes[i], i);
        }

        var theme = CurrentTheme;
        DrawRaisedPanel(_layout.MenuDetailBounds, theme.PanelFill, theme.PanelBorder);
        DrawPaletteRibbon(
            new Rectangle(_layout.MenuDetailBounds.X + 12, _layout.MenuDetailBounds.Y + 12, _layout.MenuDetailBounds.Width - 24, 8),
            HasMenuSelection ? _selectedMenuModeIndex : 0,
            _themeMode == ThemeMode.Dark ? 0.34f : 0.24f);
        var menuTitle = HasMenuSelection ? SelectedMenuMode.Name : "SELECT A MODE";
        var menuIntro = HasMenuSelection
            ? "PRACTICE ADDING MONEY OR MAKING CHANGE ONE CLEAR STEP AT A TIME"
            : "TAP, CLICK, OR PRESS ENTER TO CHOOSE A MODE FIRST";
        var menuBody = HasMenuSelection
            ? SelectedMenuMode.Description
            : "ONCE A CARD IS SELECTED, NEW GAME AND CONTINUE STAY AVAILABLE AS SEPARATE BUTTONS SO NOTHING STARTS BY ACCIDENT.";
        var continueButton = GetMenuContinueButtonBounds();
        var newGameButton = GetMenuNewGameButtonBounds();
        var buttonAnchor = _layout.IsPortrait
            ? _layout.MenuDetailBounds.X + 18
            : _layout.MenuDetailBounds.Right - Math.Max(continueButton.Width, newGameButton.Width) - 18;
        var bodyMaxWidth = _layout.IsPortrait
            ? _layout.MenuDetailBounds.Width - 36
            : Math.Max(220, buttonAnchor - _layout.MenuDetailBounds.X - 34);
        var modeType = HasMenuSelection
            ? SelectedMenuMode.Operation == PuzzleOperation.Subtract
                ? "CHANGE-MAKING MODE"
                : "ADDING MODE"
            : "PICK A MODE TO SEE THE MONEY TYPE";

        if (_layout.IsPortrait)
        {
            var detailInner = new Rectangle(
                _layout.MenuDetailBounds.X + 18,
                _layout.MenuDetailBounds.Y + 18,
                _layout.MenuDetailBounds.Width - 36,
                _layout.MenuDetailBounds.Height - 36);
            var titleScale = _layout.IsCompact ? 2 : 3;
            var titleHeight = (int)_text.MeasureText(menuTitle, titleScale).Y;
            var titlePosition = new Vector2(detailInner.X, detailInner.Y);
            DrawText(menuTitle, titlePosition, theme.TextPrimary, titleScale);

            var introY = detailInner.Y + titleHeight + 8;
            DrawText(menuIntro, new Vector2(detailInner.X, introY), theme.TextMuted, 1);
            var modeTypeY = introY + 14;
            DrawText(modeType, new Vector2(detailInner.X, modeTypeY), theme.TextPrimary, 1);

            var buttonsTop = detailInner.Bottom - (continueButton.Height * (_hasSavedProgress ? 2 : 1)) - (_hasSavedProgress ? 8 : 0);
            var galleryHeight = _layout.IsCompact ? 20 : 24;
            var galleryBounds = new Rectangle(detailInner.X, buttonsTop - galleryHeight - 10, detailInner.Width, galleryHeight);
            var bodyTop = modeTypeY + 14;
            var bodyBounds = new Rectangle(detailInner.X, bodyTop, detailInner.Width, Math.Max(10, galleryBounds.Y - bodyTop - 8));
            var wrappedBody = WrapTextToBounds(menuBody, 1, bodyBounds.Width, bodyBounds.Height);
            DrawText(wrappedBody, new Vector2(bodyBounds.X, bodyBounds.Y), theme.TextSecondary, 1);
            DrawModeMoneyGallery(galleryBounds, HasMenuSelection ? SelectedMenuMode : null);
        }
        else
        {
            var wrappedBody = WrapText(menuBody, 1, bodyMaxWidth);
            DrawText(menuTitle, new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Y + 18), theme.TextPrimary, _layout.IsCompact ? 2 : 3);
            DrawText(menuIntro, new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Y + 48), theme.TextMuted, 1);
            DrawText(modeType, new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Y + 62), theme.TextPrimary, 1);
            DrawText(wrappedBody, new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Y + 78), theme.TextSecondary, 1);

            var galleryBounds = new Rectangle(
                _layout.MenuDetailBounds.X + 14,
                _layout.MenuDetailBounds.Bottom - (_layout.IsCompact ? 56 : 62),
                Math.Max(180, buttonAnchor - _layout.MenuDetailBounds.X - 32),
                _layout.IsCompact ? 38 : 42);
            DrawModeMoneyGallery(galleryBounds, HasMenuSelection ? SelectedMenuMode : null);
        }

        if (_hasSavedProgress)
        {
            DrawActionButton(continueButton, "CONTINUE", false, theme.NextButton, _layout.IsCompact ? 1 : 2);
            DrawActionButton(newGameButton, "NEW GAME", false, HasMenuSelection ? theme.HintButton : theme.DialogButton, _layout.IsCompact ? 1 : 2);
        }
        else
        {
            var singleButton = _layout.IsPortrait
                ? new Rectangle(continueButton.X, continueButton.Y, continueButton.Width, continueButton.Height)
                : new Rectangle(newGameButton.X, newGameButton.Y, continueButton.Right - newGameButton.X, newGameButton.Height);
            DrawActionButton(singleButton, "NEW GAME", false, HasMenuSelection ? theme.HintButton : theme.DialogButton, _layout.IsCompact ? 1 : 2);
        }
    }

    private void DrawModeCard(GameModeDefinition mode, int index)
    {
        var theme = CurrentTheme;
        var bounds = GetMenuCardBounds(index);
        var selected = index == _selectedMenuModeIndex;
        var palette = _palette[GetDefinition(mode.PreviewPiece).PaletteIndex];
        var fill = selected ? theme.CandidateSelectedFill : theme.PanelFill;
        var border = selected ? theme.CandidateSelectedBorder : theme.PanelBorder;

        DrawRaisedPanel(bounds, fill, border);

        var accent = new Rectangle(bounds.X + 10, bounds.Y + 10, bounds.Width - 20, 8);
        DrawPaletteRibbon(accent, index, selected ? 0.56f : 0.34f);

        if (selected)
        {
            var selectionFrame = bounds;
            selectionFrame.Inflate(4, 4);
            DrawBorder(selectionFrame, palette.Outline, 2);
        }

        var badge = new Rectangle(bounds.Right - 66, bounds.Y + 22, 56, 16);
        FillRectangle(badge, palette.Fill);
        DrawBorder(badge, palette.Outline, 1);
        DrawCenteredText(mode.Badge, badge, _themeMode == ThemeMode.Dark ? new Color(22, 28, 52) : Color.White, 1);

        if (_layout.IsPortrait)
        {
            var previewSize = _layout.IsNarrowPhone ? 42 : 48;
            var preview = new Rectangle(bounds.X + 12, bounds.Y + 16, previewSize, previewSize);
            DrawModePreview(preview, mode.PreviewPiece, selected);
            var contentLeft = preview.Right + 10;
            var contentRight = badge.X - 8;
            var contentWidth = Math.Max(68, contentRight - contentLeft);
            var titleY = bounds.Y + 18;
            DrawText(FitTextWithEllipsis(mode.Name, 1, contentWidth), new Vector2(contentLeft, titleY), theme.TextPrimary, 1);
            var subtitleY = titleY + 14;
            DrawText(FitTextWithEllipsis(mode.Subtitle, 1, contentWidth), new Vector2(contentLeft, subtitleY), theme.TextMuted, 1);

            var statusBounds = new Rectangle(bounds.X + 12, bounds.Bottom - 22, bounds.Width - 24, 12);
            var descriptionBounds = new Rectangle(contentLeft, subtitleY + 14, contentWidth, Math.Max(10, statusBounds.Y - (subtitleY + 18)));
            var wrappedDescription = WrapTextToBounds(mode.Description, 1, descriptionBounds.Width, descriptionBounds.Height);
            if (!string.IsNullOrEmpty(wrappedDescription))
            {
                DrawText(wrappedDescription, new Vector2(descriptionBounds.X, descriptionBounds.Y), theme.TextSecondary, 1);
            }

            DrawCenteredText(selected ? "SELECTED" : "TAP TO SELECT", statusBounds, theme.TextMuted, 1);
            return;
        }

        if (_layout.SafeBounds.Height < 500)
        {
            var preview = new Rectangle(bounds.X + 10, bounds.Y + 22, bounds.Width - 20, 58);
            DrawModeShowcase(preview, mode, selected);
            var compactLabel = mode.Kind switch
            {
                GameModeKind.PennySteps when mode.Operation == PuzzleOperation.Subtract => "CHANGE",
                GameModeKind.PennySteps => "STEPS",
                GameModeKind.CoinCombo when mode.Operation == PuzzleOperation.Subtract => "SHOP",
                GameModeKind.CoinCombo => "COMBO",
                GameModeKind.QuickCount when mode.Operation == PuzzleOperation.Subtract => "RUSH",
                _ => "QUICK",
            };
            DrawCenteredText(compactLabel, new Rectangle(bounds.X + 8, preview.Bottom + 6, bounds.Width - 16, 14), theme.TextPrimary, 1);
            DrawCenteredText(selected ? "SELECTED" : "SELECT", new Rectangle(bounds.X + 8, bounds.Bottom - 22, bounds.Width - 16, 14), theme.TextMuted, 1);
            return;
        }

        var showcaseBounds = new Rectangle(bounds.X + 10, bounds.Y + 34, bounds.Width - 20, bounds.Height - 72);
        DrawModeShowcase(showcaseBounds, mode, selected);

        var labelBand = new Rectangle(bounds.X + 10, bounds.Bottom - 28, bounds.Width - 20, 18);
        DrawPanel(labelBand, Color.Lerp(theme.PanelFill, theme.Background, _themeMode == ThemeMode.Dark ? 0.10f : 0.52f), Color.Lerp(palette.Outline, theme.PanelBorder, 0.5f));
        var label = GetModeCardLabel(mode);
        var labelScale = FitScaleToBounds(label, 1, 1, new Rectangle(labelBand.X + 4, labelBand.Y + 2, labelBand.Width - 8, labelBand.Height - 4));
        DrawCenteredText(label, labelBand, selected ? theme.TextPrimary : theme.TextSecondary, labelScale);
    }

    private void DrawGameplay()
    {
        var theme = CurrentTheme;
        DrawRaisedPanel(_layout.MoneyArea, theme.PanelFill, theme.PanelBorder);
        DrawRaisedPanel(_layout.ChoicesArea, theme.PanelFill, theme.PanelBorder);

        DrawSectionBanner(new Rectangle(_layout.MoneyArea.X + 10, _layout.MoneyArea.Y + 8, _layout.MoneyArea.Width - 20, 28), _currentPuzzle.LessonTitle, _palette[1], true);
        DrawSectionBanner(new Rectangle(_layout.ChoicesArea.X + 10, _layout.ChoicesArea.Y + 8, _layout.ChoicesArea.Width - 20, 28), _currentPuzzle.ChoiceTitle, _palette[0], false);

        var promptBounds = new Rectangle(_layout.MoneyArea.X + 14, _layout.MoneyArea.Y + 42, _layout.MoneyArea.Width - 28, _layout.IsCompact ? 48 : 64);
        var promptScale = DeterminePromptScale(_currentPuzzle.LessonBody, promptBounds);
        DrawText(
            WrapText(_currentPuzzle.LessonBody, promptScale, promptBounds.Width),
            new Vector2(promptBounds.X, promptBounds.Y),
            theme.TextPrimary,
            promptScale);

        foreach (var piece in _targetPieces)
        {
            DrawMoneyPiece(piece.Bounds, piece.Kind, piece.Count, false, false);
        }

        for (var i = 0; i < _choices.Count; i++)
        {
            DrawChoiceCard(i);
        }
    }

    private void DrawChoiceCard(int index)
    {
        var theme = CurrentTheme;
        var choice = _choices[index];
        var selected = index == _selectedChoiceIndex && !_puzzleComplete;
        var hinted = index == _hintChoiceIndex && _hintTimer > 0f;
        var fill = selected ? theme.CandidateSelectedFill : theme.CandidateFill;
        var border = selected ? theme.CandidateSelectedBorder : theme.CandidateBorder;

        if (choice.WrongPulse)
        {
            fill = Color.Lerp(fill, theme.ErrorFill, 0.55f);
            border = theme.ErrorBorder;
        }

        if (_puzzleComplete && choice.AmountCents == _currentPuzzle.CorrectAmountCents)
        {
            fill = Color.Lerp(fill, theme.SuccessFill, 0.45f);
            border = theme.NextButton.Border;
        }
        else if (hinted)
        {
            fill = Color.Lerp(fill, theme.CandidateSelectedFill, 0.32f);
            border = theme.CandidateHintBorder;
        }

        DrawRaisedPanel(choice.Bounds, fill, border);
        var accent = new Rectangle(choice.Bounds.X + 12, choice.Bounds.Y + 12, choice.Bounds.Width - 24, 8);
        DrawPaletteRibbon(accent, index, _themeMode == ThemeMode.Dark ? 0.44f : 0.34f);
        var amountPanel = new Rectangle(
            choice.Bounds.X + 10,
            choice.Bounds.Y + 26,
            choice.Bounds.Width - 20,
            Math.Max(42, choice.Bounds.Height - 60));
        var amountPanelFill = Color.Lerp(theme.PanelFill, theme.Background, _themeMode == ThemeMode.Dark ? 0.30f : 0.60f);
        DrawPanel(amountPanel, amountPanelFill, Color.Lerp(border, theme.PanelBorder, 0.45f));

        var amount = FormatMoney(choice.AmountCents);
        var amountScale = FitScaleToBounds(amount, _layout.IsNarrowPhone ? 5 : _layout.IsCompact ? 6 : 7, 2, new Rectangle(amountPanel.X + 8, amountPanel.Y + 8, amountPanel.Width - 16, Math.Max(26, amountPanel.Height - 30)));
        DrawCenteredText(amount, new Rectangle(amountPanel.X + 8, amountPanel.Y + 8, amountPanel.Width - 16, Math.Max(26, amountPanel.Height - 30)), theme.TextPrimary, amountScale);
        var helperLabel = _puzzleComplete
            ? choice.AmountCents == _currentPuzzle.CorrectAmountCents ? "CORRECT TOTAL" : "TOTAL OPTION"
            : selected ? "READY TO CHECK" : "TAP TO CHOOSE";
        DrawCenteredText(helperLabel, new Rectangle(amountPanel.X + 8, amountPanel.Bottom - 20, amountPanel.Width - 16, 14), selected ? theme.TextPrimary : theme.TextMuted, 1);

        if (selected)
        {
            var selectionFrame = amountPanel;
            selectionFrame.Inflate(4, 4);
            DrawBorder(selectionFrame, theme.CandidateSelectedBorder, 2);
        }

        if (hinted && !_puzzleComplete)
        {
            var badge = new Rectangle(choice.Bounds.Right - 52, choice.Bounds.Y + 24, 42, 16);
            FillRectangle(badge, theme.CandidateHintBorder);
            DrawBorder(badge, theme.PanelBorder, 1);
            DrawCenteredText("HINT", badge, _themeMode == ThemeMode.Dark ? new Color(22, 28, 52) : Color.White, 1);
        }
    }

    private void DrawMoneyPiece(Rectangle bounds, MoneyPieceKind kind, long count, bool muted, bool emphasize)
    {
        var theme = CurrentTheme;
        var definition = GetDefinition(kind);
        var palette = _palette[definition.PaletteIndex];
        var texture = GetMoneyTexture(kind);
        var labelBandHeight = _layout.IsNarrowPhone ? 30 : _layout.IsCompact ? 36 : 42;
        var artBounds = new Rectangle(bounds.X + 8, bounds.Y + 10, bounds.Width - 16, Math.Max(20, bounds.Height - labelBandHeight - 26));
        var imageTint = muted ? Color.White * 0.62f : Color.White;
        DrawMoneyStackArt(artBounds, texture, definition, count, imageTint, emphasize, palette);

        var badgeWidth = Math.Clamp(bounds.Width / 3, 34, 58);
        var badge = new Rectangle(bounds.X + 10, bounds.Y + 10, badgeWidth, 16);
        FillRectangle(badge, palette.Fill);
        DrawBorder(badge, palette.Outline, 1);
        DrawCenteredText(definition.ShortLabel, badge, _themeMode == ThemeMode.Dark ? new Color(22, 28, 52) : Color.White, 1);

        var visibleCount = DetermineVisibleMoneyCount(count, definition.IsBill);
        if (count > visibleCount)
        {
            var countLabel = $"+{count - visibleCount}";
            var countScale = 1;
            var countWidth = Math.Clamp((int)_text.MeasureText(countLabel, countScale).X + 10, 26, Math.Max(26, bounds.Width - 20));
            var countBadge = new Rectangle(bounds.Right - countWidth - 8, bounds.Y + 10, countWidth, countScale == 1 ? 16 : 22);
            FillRectangle(countBadge, theme.PanelFill);
            DrawBorder(countBadge, theme.PanelBorder, 1);
            DrawCenteredText(countLabel, countBadge, theme.TextPrimary, countScale);
        }

        var labelBand = new Rectangle(bounds.X + 8, bounds.Bottom - labelBandHeight - 8, bounds.Width - 16, labelBandHeight);
        var labelBandFill = Color.Lerp(theme.PanelFill, theme.Background, _themeMode == ThemeMode.Dark ? 0.16f : 0.48f);
        DrawPanel(labelBand, labelBandFill, Color.Lerp(palette.Outline, theme.PanelBorder, 0.4f));
        var pieceLabel = count > 1 ? $"{count} {definition.PluralName}" : definition.Name;
        var nameBounds = new Rectangle(labelBand.X + 6, labelBand.Y + 4, labelBand.Width - 12, labelBand.Height / 2);
        var valueBounds = new Rectangle(labelBand.X + 6, labelBand.Bottom - 16, labelBand.Width - 12, 12);
        var nameScale = FitScaleToBounds(pieceLabel, _layout.IsNarrowPhone ? 1 : 2, 1, nameBounds);
        DrawCenteredText(pieceLabel, nameBounds, theme.TextPrimary, nameScale);
        DrawCenteredText(definition.ShortLabel, valueBounds, palette.Outline, 1);
    }

    private void DrawMoneyStackArt(Rectangle artBounds, Texture2D texture, MoneyPieceDefinition definition, long count, Color tint, bool emphasize, PaletteColor palette)
    {
        var shadowOpacity = _themeMode == ThemeMode.Dark ? 0.28f : 0.16f;
        var visibleCount = DetermineVisibleMoneyCount(count, definition.IsBill);
        var aspectRatio = definition.IsBill ? 1.58f : 1f;
        var maxColumns = definition.IsBill
            ? (_layout.IsPortrait ? 2 : 3)
            : (_layout.IsPortrait ? 3 : 4);
        var cells = CreateGridLayout(visibleCount, artBounds, Math.Max(4, _layout.SectionGap / 2), aspectRatio, maxColumns).Bounds;

        for (var i = 0; i < cells.Length; i++)
        {
            var fillFactor = definition.IsBill
                ? (_layout.IsNarrowPhone ? 0.92f : 0.9f)
                : (_layout.IsNarrowPhone ? 0.86f : 0.82f);
            var fitted = FitTextureToBounds(texture, cells[i], fillFactor);
            DrawTextureWithShadow(texture, fitted, tint, shadowOpacity);

            if (emphasize && i == 0)
            {
                var frame = fitted;
                frame.Inflate(4, 4);
                DrawBorder(frame, palette.Outline, 2);
            }
        }
    }

    private int DetermineVisibleMoneyCount(long count, bool isBill)
    {
        var maxVisible = isBill
            ? (_layout.IsPortrait ? 4 : 6)
            : (_layout.IsPortrait ? 6 : 8);
        return (int)Math.Clamp(count, 1L, maxVisible);
    }

    private void DrawFooter()
    {
        var theme = CurrentTheme;
        var isShortFooter = _layout.IsNarrowPhone || (!_layout.IsPortrait && _layout.SafeBounds.Height < 500);
        var detailMaxWidth = Math.Max(150, _layout.MenuButton.X - _layout.FooterBounds.X - 36);
        DrawText(_statusMessage, new Vector2(_layout.FooterBounds.X + 20, _layout.FooterBounds.Y + 18), theme.TextPrimary, _layout.StatusScale);
        DrawText(
            WrapText(_detailMessage, _layout.BodyScale, detailMaxWidth),
            new Vector2(_layout.FooterBounds.X + 20, _layout.FooterBounds.Y + 52),
            theme.TextSecondary,
            _layout.BodyScale);
        DrawActionButton(_layout.MenuButton, "MENU", false, theme.DialogButton, _layout.IsCompact ? 1 : 2);
        DrawActionButton(
            _layout.AutoHintToggleButton,
            _autoHintsEnabled ? "AUTO ON" : "AUTO OFF",
            false,
            _autoHintsEnabled ? theme.NextButton : theme.DialogButton,
            _layout.IsCompact ? 1 : 2);
        DrawActionButton(_layout.HintButton, "HINT", false, theme.HintButton, _layout.IsCompact ? 1 : 2);
        DrawText(
            isShortFooter ? "A AUTO   H HINT   O SETTINGS" : "CLICK A TOTAL   A AUTO   H HINT   ESC MENU   O SETTINGS",
            new Vector2(_layout.FooterBounds.X + 20, _layout.FooterBounds.Bottom - 20),
            theme.TextMuted,
            1);
    }

    private void DrawBottomVersion()
    {
        var theme = CurrentTheme;
        var text = $"{_platform.TargetLabel} V{AppVersion}";
        var size = _text.MeasureText(text, 1);
        var position = new Vector2(
            _layout.SafeBounds.Right - size.X,
            _layout.SafeBounds.Bottom - size.Y);
        DrawText(text, position, theme.TextMuted, 1);
    }

    private void DrawCompletionDialog()
    {
        if (!_puzzleComplete && !_sessionEnded)
        {
            return;
        }

        var theme = CurrentTheme;
        var bounds = _layout.CompletionDialogBounds;
        FillRectangle(_layout.ViewportBounds, theme.Shadow * (_themeMode == ThemeMode.Dark ? 1.1f : 0.95f));
        DrawRaisedPanel(bounds, theme.PanelFill, theme.NextButton.Border);
        var title = _sessionEnded ? "TIME UP" : "LEVEL CLEAR";
        var body = _sessionEnded
            ? (_levelsCompletedThisRun > 0 ? $"YOU CLEARED {_levelsCompletedThisRun} LEVELS" : "PLAY AGAIN FOR ANOTHER RUN")
            : _currentPuzzle.Operation == PuzzleOperation.Subtract
                ? $"THE CHANGE WAS {FormatMoney(_currentPuzzle.CorrectAmountCents)}"
                : $"THE MONEY TOTAL WAS {FormatMoney(_currentPuzzle.CorrectAmountCents)}";
        DrawCenteredText(title, new Rectangle(bounds.X + 12, bounds.Y + 18, bounds.Width - 24, 26), theme.ModalTitle, _layout.IsCompact ? 2 : 3);
        DrawText(WrapText(body, _layout.BodyScale, bounds.Width - 36), new Vector2(bounds.X + 18, bounds.Y + 64), theme.ModalText, _layout.BodyScale);
        DrawActionButton(_layout.NextButton, _sessionEnded ? "PLAY AGAIN" : "NEXT LEVEL", false, theme.NextButton, _layout.IsCompact ? 1 : 2);
    }

    private void DrawHintDialog()
    {
        if (!_hintDialogVisible)
        {
            return;
        }

        var theme = CurrentTheme;
        var bounds = _layout.HintDialogBounds;
        FillRectangle(_layout.ViewportBounds, theme.Shadow * (_themeMode == ThemeMode.Dark ? 1.1f : 0.95f));
        DrawRaisedPanel(bounds, theme.PanelFill, theme.PanelBorder);
        DrawCenteredText(_hintDialogTitle, new Rectangle(bounds.X + 12, bounds.Y + 18, bounds.Width - 24, 18), theme.ModalTitle, _layout.IsCompact ? 1 : 2);
        DrawText(WrapText(_hintDialogMessage, _layout.BodyScale, bounds.Width - 36), new Vector2(bounds.X + 18, bounds.Y + 56), theme.ModalText, _layout.BodyScale);
        DrawActionButton(_layout.HintDialogButton, "OK", false, theme.DialogButton, _layout.IsCompact ? 1 : 2);
    }

    private void DrawSettingsDialog()
    {
        if (!_settingsDialogVisible)
        {
            return;
        }

        var theme = CurrentTheme;
        FillRectangle(_layout.ViewportBounds, theme.Shadow * (_themeMode == ThemeMode.Dark ? 1.1f : 0.95f));
        DrawRaisedPanel(_layout.SettingsDialogBounds, theme.PanelFill, theme.PanelBorder);
        DrawCenteredText("SETTINGS", new Rectangle(_layout.SettingsDialogBounds.X + 12, _layout.SettingsDialogBounds.Y + 16, _layout.SettingsDialogBounds.Width - 24, 20), theme.ModalTitle, _layout.IsCompact ? 2 : 3);
        DrawText("BIG EASY CONTROLS FOR SOUND AND PLAY", new Vector2(_layout.SettingsDialogBounds.X + 20, _layout.SettingsDialogBounds.Y + 54), theme.TextMuted, 1);
        DrawSettingsCloseButton(_layout.SettingsCloseButton, theme);

        var entries = BuildSettingsEntries();
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var (rowBounds, labelBounds, valueBounds) = GetSettingsEntryBounds(i);
            DrawRaisedPanel(rowBounds, theme.PanelFill, i == _selectedSettingsEntryIndex ? theme.CandidateSelectedBorder : theme.PanelBorder);
            DrawText(entry.Label, new Vector2(labelBounds.X, labelBounds.Y + 4), theme.TextPrimary, _layout.IsCompact ? 1 : 2);

            if (entry.Kind is SettingsRowKind.MasterVolume or SettingsRowKind.EffectsVolume or SettingsRowKind.TextSize or SettingsRowKind.VisualIntensity)
            {
                DrawVolumeSlider(entry.Kind, valueBounds, theme);
            }
            else
            {
                DrawActionButton(valueBounds, entry.Value, false, theme.NextButton, _layout.IsCompact ? 1 : 2);
            }
        }
    }

    private void DrawVolumeSlider(SettingsRowKind row, Rectangle bounds, GameTheme theme)
    {
        var value = GetSettingsRowNormalizedValue(row);
        DrawRaisedPanel(bounds, theme.CandidateFill, theme.CandidateBorder);
        var track = new Rectangle(bounds.X + 8, bounds.Y + 7, Math.Max(18, bounds.Width - 16), Math.Max(14, bounds.Height - 14));
        DrawPanel(track, theme.PanelFill, theme.PanelBorder);
        var fillWidth = Math.Max(12, (int)(track.Width * value));
        FillRectangle(new Rectangle(track.X + 2, track.Y + 2, Math.Max(6, fillWidth - 4), Math.Max(10, track.Height - 4)), theme.NextButton.Fill);
        DrawCenteredText(GetSettingsRowValueLabel(row), track, fillWidth > track.Width * 0.40f ? theme.NextButton.Text : theme.TextPrimary, _layout.IsNarrowPhone ? 1 : 2);
    }

    private void DrawSettingsCloseButton(Rectangle bounds, GameTheme theme)
    {
        DrawRaisedPanel(bounds, theme.DialogButton.Fill, theme.DialogButton.Border);
        DrawText("X", new Vector2(bounds.X + 12, bounds.Y + 10), theme.DialogButton.Text, 2);
    }

    private void DrawSettingsIcon(Rectangle bounds, Color color)
    {
        var centerX = bounds.Center.X;
        var centerY = bounds.Center.Y;
        FillRectangle(new Rectangle(centerX - 4, centerY - 4, 8, 8), color);
        FillRectangle(new Rectangle(centerX - 1, bounds.Y + 7, 2, 8), color);
        FillRectangle(new Rectangle(centerX - 1, bounds.Bottom - 15, 2, 8), color);
        FillRectangle(new Rectangle(bounds.X + 7, centerY - 1, 8, 2), color);
        FillRectangle(new Rectangle(bounds.Right - 15, centerY - 1, 8, 2), color);
        FillRectangle(new Rectangle(bounds.X + 10, bounds.Y + 10, 3, 3), color);
        FillRectangle(new Rectangle(bounds.Right - 13, bounds.Y + 10, 3, 3), color);
        FillRectangle(new Rectangle(bounds.X + 10, bounds.Bottom - 13, 3, 3), color);
        FillRectangle(new Rectangle(bounds.Right - 13, bounds.Bottom - 13, 3, 3), color);
        FillRectangle(new Rectangle(centerX - 2, centerY - 2, 4, 4), CurrentTheme.ThemeButton.Fill);
    }

    private void DrawSectionBanner(Rectangle bounds, string label, PaletteColor palette, bool emphasize)
    {
        var theme = CurrentTheme;
        var fill = Color.Lerp(theme.PanelFill, palette.Fill, emphasize ? 0.18f : 0.10f);
        var border = emphasize ? palette.Outline : theme.PanelBorder;
        DrawPanel(bounds, fill, border);
        DrawText(label, new Vector2(bounds.X + 12, bounds.Y + 6), theme.TextPrimary, _layout.IsCompact ? 1 : 2);
    }

    private void DrawActionButton(Rectangle bounds, string text, bool pressed, ButtonColors colors, int scale)
    {
        DrawRaisedPanel(bounds, pressed ? colors.PressedFill : colors.Fill, pressed ? colors.PressedBorder : colors.Border);
        DrawCenteredText(text, bounds, colors.Text, scale);
    }

    private void DrawRaisedPanel(Rectangle bounds, Color fill, Color border)
    {
        DrawShadow(new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width, bounds.Height), CurrentTheme.Shadow * Intensity(_themeMode == ThemeMode.Dark ? 0.42f : 0.20f));
        DrawPanel(bounds, fill, border);
    }

    private void DrawPanel(Rectangle bounds, Color fill, Color border)
    {
        FillRectangle(bounds, fill);
        DrawBorder(bounds, border, 2);
    }

    private void DrawShadow(Rectangle bounds, Color color)
    {
        FillRectangle(bounds, color);
    }

    private void FillRectangle(Rectangle bounds, Color color)
    {
        _spriteBatch.Draw(_pixel, bounds, color);
    }

    private void DrawBorder(Rectangle bounds, Color color, int thickness)
    {
        FillRectangle(new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        FillRectangle(new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        FillRectangle(new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        FillRectangle(new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }

    private void DrawCenteredText(string text, Rectangle bounds, Color color, int scale)
    {
        var size = _text.MeasureText(text, scale);
        var position = new Vector2(
            bounds.X + Math.Max(0f, (bounds.Width - size.X) / 2f),
            bounds.Y + Math.Max(0f, (bounds.Height - size.Y) / 2f));
        DrawText(text, position, color, scale);
    }

    private void DrawText(string text, Vector2 position, Color color, int scale)
    {
        _text.DrawString(_spriteBatch, _pixel, text, position + new Vector2(1, 1), CurrentTheme.Shadow * (_themeMode == ThemeMode.Dark ? 0.95f : 0.78f), scale);
        _text.DrawString(_spriteBatch, _pixel, text, position, color, scale);
    }

    private void DrawPaletteRibbon(Rectangle bounds, int offset, float opacity)
    {
        opacity = Intensity(opacity);
        var stripeWidth = Math.Max(10, bounds.Width / _palette.Length);
        for (var i = 0; i < _palette.Length; i++)
        {
            var x = bounds.X + (i * stripeWidth);
            var width = i == _palette.Length - 1 ? bounds.Right - x : stripeWidth + 2;
            FillRectangle(new Rectangle(x, bounds.Y, Math.Max(1, width), bounds.Height), _palette[(i + offset) % _palette.Length].Fill * opacity);
        }
    }

    private void DrawLedgerLines(Rectangle bounds, Color lineColor)
    {
        var spacing = _layout.IsCompact ? 18 : 22;
        for (var y = bounds.Y + spacing; y < bounds.Bottom; y += spacing)
        {
            FillRectangle(new Rectangle(bounds.X, y, bounds.Width, 1), lineColor);
        }
    }

    private Rectangle FitTextureToBounds(Texture2D texture, Rectangle bounds, float fillFactor)
    {
        fillFactor = MathHelper.Clamp(fillFactor, 0.1f, 1f);
        var targetWidth = bounds.Width * fillFactor;
        var targetHeight = bounds.Height * fillFactor;
        var scale = Math.Min(targetWidth / texture.Width, targetHeight / texture.Height);
        var width = Math.Max(1, (int)Math.Round(texture.Width * scale));
        var height = Math.Max(1, (int)Math.Round(texture.Height * scale));
        return new Rectangle(
            bounds.Center.X - (width / 2),
            bounds.Center.Y - (height / 2),
            width,
            height);
    }

    private void DrawTextureWithShadow(Texture2D texture, Rectangle destination, Color tint, float shadowOpacity)
    {
        var shadow = destination;
        shadow.Offset(_layout.IsCompact ? 3 : 4, _layout.IsCompact ? 3 : 4);
        _spriteBatch.End();
        _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        _spriteBatch.Draw(texture, shadow, Color.Black * shadowOpacity);
        _spriteBatch.Draw(texture, destination, tint);
        _spriteBatch.End();
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
    }

    private void DrawModePreview(Rectangle bounds, MoneyPieceKind kind, bool emphasize)
    {
        var definition = GetDefinition(kind);
        var palette = _palette[definition.PaletteIndex];
        var texture = GetMoneyTexture(kind);
        var fit = FitTextureToBounds(texture, bounds, definition.IsBill ? 0.9f : 0.88f);
        DrawTextureWithShadow(texture, fit, Color.White, _themeMode == ThemeMode.Dark ? 0.26f : 0.14f);
        if (emphasize)
        {
            var frame = fit;
            frame.Inflate(3, 3);
            DrawBorder(frame, palette.Outline, 2);
        }

        var badge = new Rectangle(bounds.X, bounds.Y, Math.Clamp(bounds.Width / 2, 26, 34), 14);
        FillRectangle(badge, palette.Fill);
        DrawBorder(badge, palette.Outline, 1);
        DrawCenteredText(definition.ShortLabel, badge, _themeMode == ThemeMode.Dark ? new Color(22, 28, 52) : Color.White, 1);
    }

    private void DrawModeShowcase(Rectangle bounds, GameModeDefinition mode, bool selected)
    {
        var theme = CurrentTheme;
        var displayBounds = new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        var fill = Color.Lerp(theme.PanelFill, theme.Background, _themeMode == ThemeMode.Dark ? 0.14f : 0.54f);
        DrawPanel(displayBounds, fill, Color.Lerp(theme.PanelBorder, theme.CandidateBorder, 0.4f));

        var showcaseKinds = GetModeShowcaseKinds(mode);
        var gap = Math.Max(4, _layout.SectionGap / 2);
        var layout = CreateGridLayout(showcaseKinds.Length, new Rectangle(displayBounds.X + 8, displayBounds.Y + 8, displayBounds.Width - 16, displayBounds.Height - 16), gap, 1.48f, showcaseKinds.Length >= 3 ? 3 : showcaseKinds.Length);
        for (var i = 0; i < showcaseKinds.Length && i < layout.Bounds.Length; i++)
        {
            DrawModeCurrencyCell(layout.Bounds[i], showcaseKinds[i], selected && i == 0);
        }
    }

    private void DrawModeCurrencyCell(Rectangle bounds, MoneyPieceKind kind, bool emphasize)
    {
        var definition = GetDefinition(kind);
        var palette = _palette[definition.PaletteIndex];
        var texture = GetMoneyTexture(kind);
        var artBounds = new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width - 8, Math.Max(20, bounds.Height - 22));
        var fit = FitTextureToBounds(texture, artBounds, definition.IsBill ? 0.98f : 0.88f);
        DrawTextureWithShadow(texture, fit, Color.White, _themeMode == ThemeMode.Dark ? 0.22f : 0.12f);

        if (emphasize)
        {
            var frame = fit;
            frame.Inflate(3, 3);
            DrawBorder(frame, palette.Outline, 2);
        }

        var badgeWidth = Math.Clamp((int)_text.MeasureText(definition.ShortLabel, 1).X + 10, 20, Math.Max(20, bounds.Width - 4));
        var badge = new Rectangle(bounds.X + 2, bounds.Y + 2, badgeWidth, 12);
        FillRectangle(badge, palette.Fill * (_themeMode == ThemeMode.Dark ? 0.92f : 0.86f));
        DrawBorder(badge, palette.Outline, 1);
        DrawCenteredText(definition.ShortLabel, badge, _themeMode == ThemeMode.Dark ? new Color(22, 28, 52) : Color.White, 1);
    }

    private void DrawModeMoneyGallery(Rectangle bounds, GameModeDefinition? mode)
    {
        var theme = CurrentTheme;
        DrawPanel(bounds, Color.Lerp(theme.PanelFill, theme.Background, _themeMode == ThemeMode.Dark ? 0.16f : 0.60f), theme.PanelBorder);
        var title = mode == null ? "ALL MONEY IN PLAY" : "CURRENCY IN THIS MODE";
        DrawText(title, new Vector2(bounds.X + 10, bounds.Y + 4), theme.TextPrimary, 1);

        var kinds = mode == null
            ? PieceDefinitions.Select(definition => definition.Kind).ToArray()
            : GetModeGalleryKinds(mode.Value);
        var gridBounds = new Rectangle(bounds.X + 8, bounds.Y + 16, bounds.Width - 16, bounds.Height - 22);
        var aspect = _layout.IsCompact ? 1.58f : 1.7f;
        var maxColumns = _layout.IsPortrait ? 4 : Math.Min(Math.Max(4, kinds.Length), 10);
        var layout = CreateGridLayout(kinds.Length, gridBounds, Math.Max(4, _layout.SectionGap / 2), aspect, maxColumns);
        for (var i = 0; i < kinds.Length && i < layout.Bounds.Length; i++)
        {
            DrawModeCurrencyCell(layout.Bounds[i], kinds[i], false);
        }
    }

    private MoneyPieceKind[] GetModeShowcaseKinds(GameModeDefinition mode)
    {
        return mode.Kind switch
        {
            GameModeKind.PennySteps when mode.Operation == PuzzleOperation.Subtract => [MoneyPieceKind.Penny, MoneyPieceKind.Dime, MoneyPieceKind.Quarter],
            GameModeKind.PennySteps => [MoneyPieceKind.Penny, MoneyPieceKind.Nickel, MoneyPieceKind.Quarter],
            GameModeKind.CoinCombo when mode.Operation == PuzzleOperation.Subtract => [MoneyPieceKind.Quarter, MoneyPieceKind.DollarBill, MoneyPieceKind.TwentyDollarBill],
            GameModeKind.CoinCombo => [MoneyPieceKind.Dime, MoneyPieceKind.DollarCoin, MoneyPieceKind.FiveDollarBill],
            GameModeKind.QuickCount when mode.Operation == PuzzleOperation.Subtract => [MoneyPieceKind.DollarBill, MoneyPieceKind.TwentyDollarBill, MoneyPieceKind.HundredDollarBill],
            _ => [MoneyPieceKind.Quarter, MoneyPieceKind.TenDollarBill, MoneyPieceKind.FiftyDollarBill],
        };
    }

    private MoneyPieceKind[] GetModeGalleryKinds(GameModeDefinition mode)
    {
        return mode.Kind switch
        {
            GameModeKind.PennySteps when mode.Operation == PuzzleOperation.Subtract => [MoneyPieceKind.Penny, MoneyPieceKind.Nickel, MoneyPieceKind.Dime, MoneyPieceKind.Quarter, MoneyPieceKind.DollarBill, MoneyPieceKind.FiveDollarBill],
            GameModeKind.PennySteps => [MoneyPieceKind.Penny, MoneyPieceKind.Nickel, MoneyPieceKind.Dime, MoneyPieceKind.Quarter, MoneyPieceKind.HalfDollar, MoneyPieceKind.DollarCoin, MoneyPieceKind.DollarBill, MoneyPieceKind.FiveDollarBill],
            GameModeKind.CoinCombo when mode.Operation == PuzzleOperation.Subtract => [MoneyPieceKind.Nickel, MoneyPieceKind.Dime, MoneyPieceKind.Quarter, MoneyPieceKind.DollarBill, MoneyPieceKind.TwoDollarBill, MoneyPieceKind.FiveDollarBill, MoneyPieceKind.TenDollarBill, MoneyPieceKind.TwentyDollarBill],
            GameModeKind.CoinCombo => [MoneyPieceKind.Penny, MoneyPieceKind.Nickel, MoneyPieceKind.Dime, MoneyPieceKind.Quarter, MoneyPieceKind.HalfDollar, MoneyPieceKind.DollarCoin, MoneyPieceKind.DollarBill, MoneyPieceKind.TwoDollarBill, MoneyPieceKind.FiveDollarBill, MoneyPieceKind.TenDollarBill],
            GameModeKind.QuickCount when mode.Operation == PuzzleOperation.Subtract => [MoneyPieceKind.Dime, MoneyPieceKind.Quarter, MoneyPieceKind.DollarBill, MoneyPieceKind.FiveDollarBill, MoneyPieceKind.TenDollarBill, MoneyPieceKind.TwentyDollarBill, MoneyPieceKind.FiftyDollarBill, MoneyPieceKind.HundredDollarBill],
            _ => [MoneyPieceKind.Quarter, MoneyPieceKind.HalfDollar, MoneyPieceKind.DollarCoin, MoneyPieceKind.DollarBill, MoneyPieceKind.TwoDollarBill, MoneyPieceKind.FiveDollarBill, MoneyPieceKind.TenDollarBill, MoneyPieceKind.TwentyDollarBill, MoneyPieceKind.FiftyDollarBill, MoneyPieceKind.HundredDollarBill],
        };
    }

    private static string GetModeCardLabel(GameModeDefinition mode)
    {
        return mode.Kind switch
        {
            GameModeKind.PennySteps when mode.Operation == PuzzleOperation.Subtract => "STEPS CHANGE",
            GameModeKind.PennySteps => "STEPS ADD",
            GameModeKind.CoinCombo when mode.Operation == PuzzleOperation.Subtract => "COMBO CHANGE",
            GameModeKind.CoinCombo => "COMBO ADD",
            GameModeKind.QuickCount when mode.Operation == PuzzleOperation.Subtract => "QUICK CHANGE",
            _ => "QUICK ADD",
        };
    }

    private int DeterminePromptScale(string text, Rectangle bounds)
    {
        var preferredScale = _layout.IsNarrowPhone ? 1 : _layout.IsCompact ? 2 : 3;
        for (var scale = preferredScale; scale >= 1; scale--)
        {
            var wrapped = WrapText(text, scale, bounds.Width);
            var measured = _text.MeasureText(wrapped, scale);
            if (measured.X <= bounds.Width && measured.Y <= bounds.Height)
            {
                return scale;
            }
        }

        return 1;
    }

    private float Intensity(float opacity)
    {
        return MathHelper.Clamp(opacity * _visualIntensity, 0.02f, 1f);
    }

    private float GetSettingsRowNormalizedValue(SettingsRowKind row)
    {
        return row switch
        {
            SettingsRowKind.TextSize => (_textScaleBias + 1f) / 3f,
            SettingsRowKind.VisualIntensity => (_visualIntensity - 0.2f) / 1.6f,
            SettingsRowKind.MasterVolume => _masterVolume,
            SettingsRowKind.EffectsVolume => _effectsVolume,
            _ => 1f,
        };
    }

    private string GetSettingsRowValueLabel(SettingsRowKind row)
    {
        return row switch
        {
            SettingsRowKind.TextSize => TextSizeLabel(),
            SettingsRowKind.VisualIntensity => VisualIntensityLabel(),
            SettingsRowKind.MasterVolume => VolumePercent(_masterVolume),
            SettingsRowKind.EffectsVolume => VolumePercent(_effectsVolume),
            _ => string.Empty,
        };
    }
}
