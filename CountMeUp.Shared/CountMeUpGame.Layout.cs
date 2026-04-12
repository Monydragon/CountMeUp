using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace CountMeUp;

public partial class CountMeUpGame
{
    private void LayoutBoard()
    {
        var viewport = GraphicsDevice.Viewport.Bounds;
        var isRawPortrait = viewport.Height > viewport.Width;
        var isMainMenu = _screenState == ScreenState.MainMenu;
        var outerMargin = Math.Clamp(Math.Min(viewport.Width, viewport.Height) / (isRawPortrait ? 40 : 28), isRawPortrait ? 4 : 10, isRawPortrait ? 14 : 28);
        var safeBounds = new Rectangle(
            viewport.X + _safeAreaInsets.Left + outerMargin,
            viewport.Y + _safeAreaInsets.Top + outerMargin,
            Math.Max(1, viewport.Width - _safeAreaInsets.Left - _safeAreaInsets.Right - (outerMargin * 2)),
            Math.Max(1, viewport.Height - _safeAreaInsets.Top - _safeAreaInsets.Bottom - (outerMargin * 2)));

        var isPortrait = safeBounds.Height > safeBounds.Width;
        var isCompact = safeBounds.Width < 940 || safeBounds.Height < 700;
        var isNarrowPhone = safeBounds.Width < 480;
        var isShortLandscape = !isPortrait && safeBounds.Height < 520;
        var headerHeight = Math.Clamp((int)(safeBounds.Height * (isPortrait ? (isMainMenu ? 0.08f : 0.10f) : isShortLandscape ? 0.12f : isCompact ? 0.15f : 0.17f)), isPortrait ? 52 : isShortLandscape ? 68 : 88, isPortrait ? (isMainMenu ? 82 : 94) : isShortLandscape ? 108 : 148);
        var footerHeight = Math.Clamp((int)(safeBounds.Height * (isPortrait ? (isMainMenu ? 0.065f : 0.14f) : isShortLandscape ? 0.17f : isCompact ? 0.22f : 0.20f)), isPortrait ? (isMainMenu ? 42 : 74) : isShortLandscape ? 88 : 124, isPortrait ? (isMainMenu ? 64 : 122) : isShortLandscape ? 136 : 188);
        var sectionGap = isNarrowPhone ? 8 : isShortLandscape ? 8 : isPortrait ? 10 : 14;
        var headerBand = new Rectangle(safeBounds.X, safeBounds.Y, safeBounds.Width, headerHeight);
        var footerBounds = new Rectangle(safeBounds.X, safeBounds.Bottom - footerHeight, safeBounds.Width, footerHeight);
        var mainArea = new Rectangle(
            safeBounds.X,
            headerBand.Bottom + sectionGap,
            safeBounds.Width,
            Math.Max(120, footerBounds.Y - headerBand.Bottom - (sectionGap * 2)));
        var moneyAreaHeight = Math.Clamp((int)(mainArea.Height * (isPortrait ? 0.42f : isShortLandscape ? 0.38f : isCompact ? 0.44f : 0.46f)), isShortLandscape ? 90 : isPortrait ? 134 : 120, Math.Max(isShortLandscape ? 96 : isPortrait ? 160 : 140, mainArea.Height - (isShortLandscape ? 80 : isPortrait ? 116 : 120)));
        var moneyArea = new Rectangle(mainArea.X, mainArea.Y, mainArea.Width, moneyAreaHeight);
        var choicesArea = new Rectangle(mainArea.X, moneyArea.Bottom + sectionGap, mainArea.Width, Math.Max(100, mainArea.Bottom - moneyArea.Bottom - sectionGap));
        var chipWidth = Math.Clamp(safeBounds.Width / (isPortrait ? 4 : 5), isPortrait ? 92 : 116, 220);
        var chipHeight = isPortrait ? 30 : isShortLandscape ? 32 : isCompact ? 36 : 44;
        var leftChip = new Rectangle(safeBounds.X, safeBounds.Y, chipWidth, chipHeight);
        var settingsSize = isPortrait ? 34 : isShortLandscape ? 38 : isCompact ? 42 : 48;
        var settingsButton = new Rectangle(safeBounds.Right - settingsSize, safeBounds.Y, settingsSize, settingsSize);
        var actionButtonWidth = isPortrait ? 82 : isShortLandscape ? 84 : isCompact ? 92 : 114;
        var actionButtonHeight = isPortrait ? 28 : isShortLandscape ? 30 : isCompact ? 34 : 40;
        var hintButton = new Rectangle(footerBounds.Right - actionButtonWidth - 16, footerBounds.Y + 14, actionButtonWidth, actionButtonHeight);
        var autoHintToggleButton = new Rectangle(hintButton.X - actionButtonWidth - 10, footerBounds.Y + 14, actionButtonWidth, actionButtonHeight);
        var menuButton = new Rectangle(autoHintToggleButton.X - actionButtonWidth - 10, footerBounds.Y + 14, actionButtonWidth, actionButtonHeight);
        var menuDetailHeight = isPortrait
            ? Math.Clamp((int)(mainArea.Height * (isMainMenu ? 0.27f : 0.24f)), 132, 190)
            : Math.Clamp((int)(mainArea.Height * (isCompact ? 0.34f : 0.30f)), 108, 164);
        var menuDetailBounds = new Rectangle(safeBounds.X, mainArea.Bottom - menuDetailHeight, safeBounds.Width, menuDetailHeight);
        var dialogWidth = Math.Clamp((int)(safeBounds.Width * (isNarrowPhone ? 0.90f : 0.62f)), 260, 580);
        var dialogHeight = Math.Clamp((int)(safeBounds.Height * (isNarrowPhone ? 0.30f : 0.26f)), 164, 250);
        var completionDialogBounds = new Rectangle(
            safeBounds.Center.X - (dialogWidth / 2),
            safeBounds.Center.Y - (dialogHeight / 2),
            dialogWidth,
            dialogHeight);
        var nextButtonWidth = Math.Clamp(dialogWidth / 2, 120, 220);
        var nextButtonHeight = isCompact ? 34 : 42;
        var nextButton = new Rectangle(
            completionDialogBounds.Center.X - (nextButtonWidth / 2),
            completionDialogBounds.Bottom - nextButtonHeight - 18,
            nextButtonWidth,
            nextButtonHeight);
        var hintDialogBounds = completionDialogBounds;
        var hintDialogButton = new Rectangle(
            hintDialogBounds.Center.X - 54,
            hintDialogBounds.Bottom - nextButtonHeight - 18,
            108,
            nextButtonHeight);
        var settingsDialogWidth = Math.Clamp((int)(safeBounds.Width * (isNarrowPhone ? 0.94f : 0.72f)), 280, 840);
        var settingsDialogHeight = Math.Clamp((int)(safeBounds.Height * 0.72f), 300, 640);
        var settingsDialogBounds = new Rectangle(
            safeBounds.Center.X - (settingsDialogWidth / 2),
            safeBounds.Center.Y - (settingsDialogHeight / 2),
            settingsDialogWidth,
            settingsDialogHeight);
        var settingsCloseButton = new Rectangle(settingsDialogBounds.Right - 48, settingsDialogBounds.Y + 10, 38, 38);

        _layout = new LayoutMetrics(
            viewport,
            safeBounds,
            headerBand,
            leftChip,
            settingsButton,
            moneyArea,
            choicesArea,
            footerBounds,
            menuButton,
            autoHintToggleButton,
            hintButton,
            menuDetailBounds,
            completionDialogBounds,
            nextButton,
            hintDialogBounds,
            hintDialogButton,
            settingsDialogBounds,
            settingsCloseButton,
            outerMargin,
            sectionGap,
            Math.Max(1, (isNarrowPhone ? 2 : isCompact ? 3 : 4) + _textScaleBias),
            Math.Max(1, (isNarrowPhone ? 1 : isCompact ? 2 : 3) + _textScaleBias),
            Math.Max(1, (isNarrowPhone ? 1 : isCompact ? 2 : 3) + _textScaleBias),
            1,
            Math.Max(1, (isNarrowPhone ? 1 : isCompact ? 2 : 3) + _textScaleBias),
            isCompact,
            isPortrait,
            isNarrowPhone,
            isShortLandscape);

        LayoutPuzzleItems();
    }

    private void LayoutPuzzleItems()
    {
        if (_targetPieces.Count > 0)
        {
            var promptOffset = _layout.IsCompact ? 94 : 114;
            var moneyArea = new Rectangle(
                _layout.MoneyArea.X,
                _layout.MoneyArea.Y + promptOffset,
                _layout.MoneyArea.Width,
                Math.Max(80, _layout.MoneyArea.Height - promptOffset));
            var pieceAspectRatio = !_layout.IsPortrait && _layout.SafeBounds.Height < 500 ? 1.25f : _layout.IsPortrait ? 1.05f : 0.9f;
            var pieceLayout = CreateGridLayout(_targetPieces.Count, moneyArea, _layout.SectionGap, pieceAspectRatio, _layout.IsPortrait ? 2 : 4);
            for (var i = 0; i < _targetPieces.Count && i < pieceLayout.Bounds.Length; i++)
            {
                _targetPieces[i].Bounds = pieceLayout.Bounds[i];
            }
        }

        if (_choices.Count > 0)
        {
            var choicesArea = new Rectangle(
                _layout.ChoicesArea.X,
                _layout.ChoicesArea.Y + 42,
                _layout.ChoicesArea.Width,
                Math.Max(80, _layout.ChoicesArea.Height - 42));
            var choiceAspectRatio = !_layout.IsPortrait && _layout.SafeBounds.Height < 500 ? 1.55f : _layout.IsPortrait ? 1.35f : 1.0f;
            var choiceLayout = CreateGridLayout(_choices.Count, choicesArea, _layout.SectionGap, choiceAspectRatio, _layout.IsPortrait ? 1 : 3);
            for (var i = 0; i < _choices.Count && i < choiceLayout.Bounds.Length; i++)
            {
                _choices[i].Bounds = choiceLayout.Bounds[i];
            }
        }
    }

    private Rectangle GetMenuCardBounds(int index)
    {
        var cardsArea = new Rectangle(
            _layout.SafeBounds.X,
            _layout.HeaderBand.Bottom + _layout.SectionGap,
            _layout.SafeBounds.Width,
            _layout.MenuDetailBounds.Y - _layout.HeaderBand.Bottom - (_layout.SectionGap * 2));
        var portraitColumns = GameModes.Length > 4 ? 2 : 1;
        var aspectRatio = _layout.IsPortrait ? (portraitColumns == 1 ? 3.0f : 1.5f) : (_layout.IsCompact ? 0.92f : 1.04f);
        var layout = CreateGridLayout(GameModes.Length, cardsArea, _layout.SectionGap, aspectRatio, _layout.IsPortrait ? portraitColumns : 3);
        var bounds = layout.Bounds;

        if (_layout.IsPortrait && bounds.Length > 0)
        {
            var minY = bounds.Min(rectangle => rectangle.Y);
            var offsetY = cardsArea.Y - minY;
            if (offsetY != 0)
            {
                var alignedBounds = new Rectangle[bounds.Length];
                for (var i = 0; i < bounds.Length; i++)
                {
                    alignedBounds[i] = new Rectangle(bounds[i].X, bounds[i].Y + offsetY, bounds[i].Width, bounds[i].Height);
                }

                bounds = alignedBounds;
            }
        }

        return bounds[Math.Clamp(index, 0, bounds.Length - 1)];
    }

    private Rectangle GetSettingsButtonHitBounds()
    {
        var bounds = _layout.SettingsButton;
        bounds.Inflate(8, 8);
        return bounds;
    }

    private Rectangle GetSettingsCloseButtonHitBounds()
    {
        var bounds = _layout.SettingsCloseButton;
        bounds.Inflate(8, 8);
        return bounds;
    }

    private Rectangle GetMenuContinueButtonBounds()
    {
        var width = _layout.IsNarrowPhone ? 112 : 148;
        var height = _layout.IsCompact ? 34 : 40;
        var bounds = new Rectangle(
            _layout.MenuDetailBounds.Right - width - 18,
            _layout.MenuDetailBounds.Bottom - height - 18,
            width,
            height);

        if (_layout.IsPortrait)
        {
            bounds = new Rectangle(
                _layout.MenuDetailBounds.X + 18,
                _layout.MenuDetailBounds.Bottom - (height * 2) - 26,
                _layout.MenuDetailBounds.Width - 36,
                height);
        }

        return bounds;
    }

    private Rectangle GetMenuNewGameButtonBounds()
    {
        var continueBounds = GetMenuContinueButtonBounds();
        if (_layout.IsPortrait)
        {
            return new Rectangle(
                continueBounds.X,
                continueBounds.Bottom + 8,
                continueBounds.Width,
                continueBounds.Height);
        }

        return new Rectangle(
            continueBounds.X - continueBounds.Width - 10,
            continueBounds.Y,
            continueBounds.Width,
            continueBounds.Height);
    }

    private (Rectangle Row, Rectangle Label, Rectangle Value) GetSettingsEntryBounds(int index)
    {
        var entries = BuildSettingsEntries();
        var dialogBounds = _layout.SettingsDialogBounds;
        var top = dialogBounds.Y + 84;
        var availableHeight = Math.Max(140, dialogBounds.Height - 106);
        var gap = _layout.IsCompact ? 8 : 10;
        var rowHeight = Math.Clamp((availableHeight - (gap * Math.Max(0, entries.Count - 1))) / Math.Max(1, entries.Count), 44, 68);
        var rowBounds = new Rectangle(dialogBounds.X + 18, top + (index * (rowHeight + gap)), dialogBounds.Width - 36, rowHeight);
        var valueWidth = Math.Clamp((int)(rowBounds.Width * 0.36f), 150, 280);
        var labelBounds = new Rectangle(rowBounds.X + 14, rowBounds.Y + 8, rowBounds.Width - valueWidth - 30, rowHeight - 16);
        var valueBounds = new Rectangle(rowBounds.Right - valueWidth - 10, rowBounds.Y + 6, valueWidth, rowHeight - 12);
        return (rowBounds, labelBounds, valueBounds);
    }

    private Rectangle GetVolumeSliderBounds(SettingsRowKind row)
    {
        var entries = BuildSettingsEntries();
        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].Kind == row)
            {
                var (_, _, valueBounds) = GetSettingsEntryBounds(i);
                return new Rectangle(valueBounds.X + 8, valueBounds.Y + 7, Math.Max(20, valueBounds.Width - 16), Math.Max(16, valueBounds.Height - 14));
            }
        }

        return Rectangle.Empty;
    }

    private GridLayoutResult CreateGridLayout(int itemCount, Rectangle area, int gap, float aspectRatio, int maxColumns)
    {
        maxColumns = Math.Clamp(maxColumns, 1, Math.Max(1, itemCount));
        var bestColumns = 1;
        var bestWidth = 0;
        var bestHeight = 0;

        for (var columns = 1; columns <= maxColumns; columns++)
        {
            var rows = (int)Math.Ceiling(itemCount / (float)columns);
            var width = (area.Width - (gap * (columns - 1))) / columns;
            var height = Math.Min((area.Height - (gap * (rows - 1))) / rows, (int)(width / aspectRatio));
            width = Math.Min(width, (int)(height * aspectRatio));

            if (width * height > bestWidth * bestHeight)
            {
                bestColumns = columns;
                bestWidth = width;
                bestHeight = height;
            }
        }

        var result = new Rectangle[itemCount];
        var finalRows = (int)Math.Ceiling(itemCount / (float)bestColumns);
        var totalHeight = (bestHeight * finalRows) + (gap * Math.Max(0, finalRows - 1));
        var y = area.Y + Math.Max(0, (area.Height - totalHeight) / 2);

        var index = 0;
        for (var row = 0; row < finalRows; row++)
        {
            var remaining = itemCount - index;
            var itemsThisRow = Math.Min(bestColumns, remaining);
            var totalWidth = (bestWidth * itemsThisRow) + (gap * Math.Max(0, itemsThisRow - 1));
            var x = area.X + Math.Max(0, (area.Width - totalWidth) / 2);

            for (var column = 0; column < itemsThisRow; column++)
            {
                result[index++] = new Rectangle(x, y, bestWidth, bestHeight);
                x += bestWidth + gap;
            }

            y += bestHeight + gap;
        }

        return new GridLayoutResult(bestColumns, result);
    }

    private string WrapText(string text, int scale, int maxWidth)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lines = new List<string>();
        var wordIndex = 0;

        while (wordIndex < words.Length)
        {
            var currentLine = words[wordIndex++];
            while (wordIndex < words.Length)
            {
                var candidate = $"{currentLine} {words[wordIndex]}";
                if (_text.MeasureText(candidate, scale).X > maxWidth)
                {
                    break;
                }

                currentLine = candidate;
                wordIndex++;
            }

            lines.Add(currentLine);
        }

        return string.Join('\n', lines);
    }

    private string WrapTextToBounds(string text, int scale, int maxWidth, int maxHeight)
    {
        if (string.IsNullOrWhiteSpace(text) || maxWidth <= 0 || maxHeight <= 0)
        {
            return string.Empty;
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lines = new List<string>();
        var wordIndex = 0;
        var lineHeight = (7 * scale) + 3;
        var maxLines = Math.Max(1, (maxHeight + 3) / lineHeight);

        while (wordIndex < words.Length && lines.Count < maxLines)
        {
            var currentLine = words[wordIndex++];
            while (wordIndex < words.Length)
            {
                var candidate = $"{currentLine} {words[wordIndex]}";
                if (_text.MeasureText(candidate, scale).X > maxWidth)
                {
                    break;
                }

                currentLine = candidate;
                wordIndex++;
            }

            lines.Add(currentLine);
        }

        if (wordIndex < words.Length && lines.Count > 0)
        {
            lines[^1] = FitTextWithEllipsis(lines[^1], scale, maxWidth, true);
        }

        return string.Join('\n', lines);
    }

    private string FitTextWithEllipsis(string text, int scale, int maxWidth, bool alwaysAppendEllipsis = false)
    {
        const string ellipsis = "...";
        var candidate = text.Trim();
        if (!alwaysAppendEllipsis && _text.MeasureText(candidate, scale).X <= maxWidth)
        {
            return candidate;
        }

        if (alwaysAppendEllipsis)
        {
            var ellipsized = $"{candidate}{ellipsis}";
            if (_text.MeasureText(ellipsized, scale).X <= maxWidth)
            {
                return ellipsized;
            }
        }

        while (candidate.Length > 0)
        {
            candidate = candidate[..^1].TrimEnd();
            var ellipsized = string.IsNullOrEmpty(candidate) ? ellipsis : $"{candidate}{ellipsis}";
            if (_text.MeasureText(ellipsized, scale).X <= maxWidth)
            {
                return ellipsized;
            }
        }

        return ellipsis;
    }

    private int FitScaleToWidth(string text, int preferredScale, int minimumScale, int maxWidth)
    {
        for (var scale = preferredScale; scale >= minimumScale; scale--)
        {
            if (_text.MeasureText(text, scale).X <= maxWidth)
            {
                return scale;
            }
        }

        return minimumScale;
    }

    private int FitScaleToBounds(string text, int preferredScale, int minimumScale, Rectangle bounds)
    {
        for (var scale = preferredScale; scale >= minimumScale; scale--)
        {
            var size = _text.MeasureText(text, scale);
            if (size.X <= bounds.Width && size.Y <= bounds.Height)
            {
                return scale;
            }
        }

        return minimumScale;
    }
}
