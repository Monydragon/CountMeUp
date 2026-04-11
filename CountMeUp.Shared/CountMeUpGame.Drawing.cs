using System;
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
        DrawLedgerLines(_layout.ViewportBounds, theme.PanelBorder * (_themeMode == ThemeMode.Dark ? 0.12f : 0.08f));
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
        var titleScale = FitScaleToWidth(title, _layout.TitleScale, 2, _layout.SafeBounds.Width - 180);
        var titleSize = _text.MeasureText(title, titleScale);
        var titlePosition = new Vector2(
            _layout.SafeBounds.Center.X - (titleSize.X / 2f),
            _layout.HeaderBand.Y + (_layout.IsCompact ? 12 : 16));
        DrawText(title, titlePosition, theme.TextPrimary, titleScale);

        var subtitle = _screenState == ScreenState.MainMenu
            ? "BABY STEPS WITH REAL U.S. MONEY"
            : ActiveGameMode.UsesTimer
                ? $"{ActiveGameMode.Name}   {MathF.Ceiling(_modeTimerSeconds):0} SEC LEFT"
                : $"{ActiveGameMode.Name}   LEVEL {_puzzleNumber}";
        var subtitleScale = _layout.SubtitleScale;
        var subtitleSize = _text.MeasureText(subtitle, subtitleScale);
        var subtitlePosition = new Vector2(
            _layout.SafeBounds.Center.X - (subtitleSize.X / 2f),
            titlePosition.Y + titleSize.Y + 8);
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
            _selectedMenuModeIndex,
            _themeMode == ThemeMode.Dark ? 0.34f : 0.24f);
        DrawText(SelectedMenuMode.Name, new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Y + 22), theme.TextPrimary, _layout.IsCompact ? 2 : 3);
        DrawText("COUNT COINS AND DOLLARS ONE CLEAR STEP AT A TIME", new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Y + 54), theme.TextMuted, 1);
        DrawText(
            WrapText(SelectedMenuMode.Description, _layout.BodyScale, _layout.MenuDetailBounds.Width - 32),
            new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Y + 78),
            theme.TextSecondary,
            _layout.BodyScale);
        DrawText("CLICK A MODE OR PRESS ENTER", new Vector2(_layout.MenuDetailBounds.X + 18, _layout.MenuDetailBounds.Bottom - 26), theme.TextMuted, 1);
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
            var preview = new Rectangle(bounds.X + 12, bounds.Y + 22, 60, 60);
            DrawModePreview(preview, mode.PreviewPiece, selected);
            DrawText(mode.Name, new Vector2(bounds.X + 82, bounds.Y + 28), theme.TextPrimary, 1);
            DrawText(mode.Subtitle, new Vector2(bounds.X + 82, bounds.Y + 48), theme.TextMuted, 1);
            DrawText(selected ? "PRESS ENTER TO START" : "TAP TO PICK", new Vector2(bounds.X + 82, bounds.Bottom - 22), theme.TextMuted, 1);
            return;
        }

        if (_layout.SafeBounds.Height < 500)
        {
            var preview = new Rectangle(bounds.Center.X - 24, bounds.Y + 22, 48, 48);
            DrawModePreview(preview, mode.PreviewPiece, selected);
            var compactLabel = mode.Kind switch
            {
                GameModeKind.PennySteps => "STEPS",
                GameModeKind.CoinCombo => "COMBO",
                _ => "QUICK",
            };
            DrawCenteredText(compactLabel, new Rectangle(bounds.X + 8, preview.Bottom + 6, bounds.Width - 16, 14), theme.TextPrimary, 1);
            DrawCenteredText(selected ? "START" : "PICK", new Rectangle(bounds.X + 8, bounds.Bottom - 22, bounds.Width - 16, 14), theme.TextMuted, 1);
            return;
        }

        var previewSize = Math.Min(bounds.Width - 44, 112);
        var previewBounds = new Rectangle(bounds.Center.X - (previewSize / 2), bounds.Y + 26, previewSize, previewSize);
        DrawMoneyPiece(previewBounds, mode.PreviewPiece, false, selected);

        var titleBounds = new Rectangle(bounds.X + 14, previewBounds.Bottom + 4, bounds.Width - 28, 18);
        DrawCenteredText(mode.Name, titleBounds, theme.TextPrimary, _layout.IsCompact ? 1 : 2);
        DrawCenteredText(mode.Subtitle, new Rectangle(bounds.X + 14, titleBounds.Bottom + 2, bounds.Width - 28, 14), theme.TextMuted, 1);
        DrawText(WrapText(mode.Description, 1, bounds.Width - 28), new Vector2(bounds.X + 14, titleBounds.Bottom + 24), theme.TextSecondary, 1);
        DrawText(selected ? "PRESS ENTER TO START" : "PICK THIS MODE", new Vector2(bounds.X + 18, bounds.Bottom - 22), theme.TextMuted, 1);
    }

    private void DrawGameplay()
    {
        var theme = CurrentTheme;
        DrawRaisedPanel(_layout.MoneyArea, theme.PanelFill, theme.PanelBorder);
        DrawRaisedPanel(_layout.ChoicesArea, theme.PanelFill, theme.PanelBorder);

        DrawSectionBanner(new Rectangle(_layout.MoneyArea.X + 10, _layout.MoneyArea.Y + 8, _layout.MoneyArea.Width - 20, 28), _currentPuzzle.LessonTitle, _palette[1], true);
        DrawSectionBanner(new Rectangle(_layout.ChoicesArea.X + 10, _layout.ChoicesArea.Y + 8, _layout.ChoicesArea.Width - 20, 28), "WHICH TOTAL?", _palette[0], false);

        foreach (var piece in _targetPieces)
        {
            DrawMoneyPiece(piece.Bounds, piece.Kind, false, false);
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

        var amount = FormatMoney(choice.AmountCents);
        var amountScale = FitScaleToWidth(amount, _layout.IsCompact ? 2 : 3, 1, choice.Bounds.Width - 24);
        DrawCenteredText(amount, new Rectangle(choice.Bounds.X + 12, choice.Bounds.Y + 34, choice.Bounds.Width - 24, 36), theme.TextPrimary, amountScale);
        DrawCenteredText("MATCHING TOTAL", new Rectangle(choice.Bounds.X + 12, choice.Bounds.Y + 82, choice.Bounds.Width - 24, 16), theme.TextMuted, 1);

        if (hinted && !_puzzleComplete)
        {
            var badge = new Rectangle(choice.Bounds.Right - 52, choice.Bounds.Y + 24, 42, 16);
            FillRectangle(badge, theme.CandidateHintBorder);
            DrawBorder(badge, theme.PanelBorder, 1);
            DrawCenteredText("HINT", badge, _themeMode == ThemeMode.Dark ? new Color(22, 28, 52) : Color.White, 1);
        }
    }

    private void DrawMoneyPiece(Rectangle bounds, MoneyPieceKind kind, bool muted, bool emphasize)
    {
        var theme = CurrentTheme;
        var definition = GetDefinition(kind);
        var palette = _palette[definition.PaletteIndex];
        var texture = GetMoneyTexture(kind);
        var artBounds = new Rectangle(bounds.X + 8, bounds.Y + 10, bounds.Width - 16, Math.Max(20, bounds.Height - 42));
        var fitted = FitTextureToBounds(texture, artBounds, definition.IsBill ? 0.96f : 0.92f);
        var shadowOpacity = _themeMode == ThemeMode.Dark ? 0.28f : 0.16f;
        var imageTint = muted ? Color.White * 0.62f : Color.White;

        DrawTextureWithShadow(texture, fitted, imageTint, shadowOpacity);

        if (emphasize)
        {
            var frame = fitted;
            frame.Inflate(4, 4);
            DrawBorder(frame, palette.Outline, 2);
        }

        var badgeWidth = Math.Clamp(bounds.Width / 3, 34, 58);
        var badge = new Rectangle(bounds.X + 10, bounds.Y + 10, badgeWidth, 16);
        FillRectangle(badge, palette.Fill);
        DrawBorder(badge, palette.Outline, 1);
        DrawCenteredText(definition.ShortLabel, badge, _themeMode == ThemeMode.Dark ? new Color(22, 28, 52) : Color.White, 1);

        var labelBounds = new Rectangle(bounds.X, bounds.Bottom - 22, bounds.Width, 16);
        DrawCenteredText(definition.Name, labelBounds, theme.TextMuted, 1);
    }

    private void DrawFooter()
    {
        var theme = CurrentTheme;
        var isShortFooter = _layout.IsNarrowPhone || (!_layout.IsPortrait && _layout.SafeBounds.Height < 500);
        DrawText(_statusMessage, new Vector2(_layout.FooterBounds.X + 20, _layout.FooterBounds.Y + 18), theme.TextPrimary, _layout.StatusScale);
        DrawText(
            WrapText(_detailMessage, _layout.BodyScale, _layout.FooterBounds.Width - 44),
            new Vector2(_layout.FooterBounds.X + 20, _layout.FooterBounds.Y + 52),
            theme.TextSecondary,
            _layout.BodyScale);
        DrawActionButton(_layout.MenuButton, "MENU", false, theme.DialogButton, _layout.IsCompact ? 1 : 2);
        DrawActionButton(_layout.HintButton, "HINT", false, theme.HintButton, _layout.IsCompact ? 1 : 2);
        DrawText(
            isShortFooter ? "H HINT   O SETTINGS" : "CLICK A TOTAL   H HINT   ESC MENU   O SETTINGS",
            new Vector2(_layout.FooterBounds.X + 20, _layout.FooterBounds.Bottom - 20),
            theme.TextMuted,
            1);
        DrawText($"{_platform.TargetLabel} V{AppVersion}", new Vector2(_layout.FooterBounds.Right - 96, _layout.FooterBounds.Bottom - 20), theme.TextMuted, 1);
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

            if (entry.Kind is SettingsRowKind.MasterVolume or SettingsRowKind.EffectsVolume)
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
        var value = row == SettingsRowKind.MasterVolume ? _masterVolume : _effectsVolume;
        DrawRaisedPanel(bounds, theme.CandidateFill, theme.CandidateBorder);
        var track = new Rectangle(bounds.X + 8, bounds.Y + 7, Math.Max(18, bounds.Width - 16), Math.Max(14, bounds.Height - 14));
        DrawPanel(track, theme.PanelFill, theme.PanelBorder);
        var fillWidth = Math.Max(12, (int)(track.Width * value));
        FillRectangle(new Rectangle(track.X + 2, track.Y + 2, Math.Max(6, fillWidth - 4), Math.Max(10, track.Height - 4)), theme.NextButton.Fill);
        DrawCenteredText(VolumePercent(value), track, fillWidth > track.Width * 0.40f ? theme.NextButton.Text : theme.TextPrimary, _layout.IsNarrowPhone ? 1 : 2);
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
        DrawShadow(new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width, bounds.Height), CurrentTheme.Shadow * (_themeMode == ThemeMode.Dark ? 0.42f : 0.20f));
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
        _spriteBatch.Draw(texture, shadow, Color.Black * shadowOpacity);
        _spriteBatch.Draw(texture, destination, tint);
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
}
