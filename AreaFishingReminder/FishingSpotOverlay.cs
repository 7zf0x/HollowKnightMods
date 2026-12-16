using System;
using System.Collections.Generic;
using BepInEx.Logging;
using TeamCherry.Localization;
using UnityEngine;

namespace AreaFishingReminder;

internal sealed class FishingSpotOverlay : IDisposable
{
    private enum RowTransitionPhase
    {
        Idle,
        Fading,
        Settling
    }

    private sealed class FishRowState
    {
        public FishRowState(FishEntry fish, int rowIndex, float visibility)
        {
            Fish = fish;
            RowIndex = rowIndex;
            DisplayRowIndex = rowIndex;
            Visibility = visibility;
        }

        public FishEntry Fish { get; set; }

        public int RowIndex { get; set; }

        public float DisplayRowIndex { get; set; }

        public float Visibility { get; set; }
    }

    private sealed class DepartingFishRow
    {
        public DepartingFishRow(FishEntry fish, int rowIndex, float visibility)
        {
            Fish = fish;
            RowIndex = rowIndex;
            Visibility = visibility;
        }

        public FishEntry Fish { get; }

        public int RowIndex { get; }

        public float Visibility { get; set; }
    }

    private const string TopOrnamentPrefix = "pause_top_fleur";
    private const string BottomOrnamentPrefix = "bottom_fleur";
    private const float MenuFadeSpeed = 5f;
    private const float RowLayoutTransitionSeconds = 0.2f;
    private const float OrnamentTransitionSeconds = 0.3f;
    private const int OrnamentFrameCount = 9;
    private const float MissingEntryGray = 85f / 255f;
    private const float TopSourceWidth = 426f;
    private const float TopSourceFullHeight = 123f;
    private const float TopSourceBottomOffset = 7.07612f;
    private const float TopSourceVisibleHeight = 84.84776f;
    private const float BottomSourceVisibleWidth = 336.84778f;
    private const float BottomSourceFullWidth = 355f;
    private const float BottomSourceFullHeight = 134f;
    private const float BottomSourceBottomOffset = 42.07612f;
    private const float BottomSourceVisibleHeight = 65.84776f;

    private static readonly Color BorderColor = new(0.93f, 0.95f, 0.98f);
    private static readonly Color CollectedNameColor = new(0.96f, 0.96f, 0.96f);
    private static readonly Color MissingNameColor = new(MissingEntryGray, MissingEntryGray, MissingEntryGray);
    private static readonly Color CollectedIconColor = Color.white;
    private static readonly Color MissingIconColor = Color.white;
    private static readonly Color CollectedCheckColor = new(0.94f, 0.81f, 0.48f);
    private static readonly Color SpecialLureHintColor = Color.white;

    private readonly GameUiOrnaments _ornaments;
    private readonly GameUiFont _gameFont;
    private readonly GameUiLureIcons _lureIcons;

    private Texture2D? _pixel;
    private Font? _font;
    private Font? _styleFont;
    private GUIStyle? _collectedNameStyle;
    private GUIStyle? _missingNameStyle;
    private GUIStyle? _collectedCheckStyle;
    private GUIStyle? _specialLureHintStyle;
    private GUIStyle? _specialLureCollectedNameStyle;
    private GUIStyle? _specialLureMissingNameStyle;
    private GUIStyle? _moreStyle;

    private int _fontSize;
    private int _screenHeight;
    private bool _chinese;
    private bool _stylesReady;
    private FishingSpotInfo? _spot;
    private readonly List<FishRowState> _rows = new();
    private readonly List<DepartingFishRow> _departingRows = new();
    private RowTransitionPhase _rowPhase;
    private float _layoutRowCount;
    private float _layoutFromRowCount;
    private float _layoutToRowCount;
    private float _layoutProgress = 1f;
    private bool _nearWater;
    private float _visibility;
    private float _ornamentProgress;
    private float _specialLureTitleProgress;
    private float _drawAlpha = 1f;

    public FishingSpotOverlay(ManualLogSource log)
    {
        _ornaments = new GameUiOrnaments(log);
        _gameFont = new GameUiFont(log);
        _lureIcons = new GameUiLureIcons(log);
    }

    public void Preload()
    {
        _ornaments.EnsureLoaded();
        _gameFont.EnsureLoaded();
        _lureIcons.EnsureLoaded();
    }

    public bool IsActive => _spot != null && (_nearWater || _visibility > 0f);

    public void Acquire(FishingSpotInfo spot)
    {
        bool firstSpot = _spot == null;
        if (firstSpot)
        {
            _ornamentProgress = 0f;
            _specialLureTitleProgress = 0f;
        }

        UpdateRows(spot, firstSpot);
        _spot = spot;
        _nearWater = true;
    }

    public void Release()
    {
        _nearWater = false;
    }

    public void ResetImmediate()
    {
        _spot = null;
        _nearWater = false;
        _visibility = 0f;
        _ornamentProgress = 0f;
        _specialLureTitleProgress = 0f;
        _rows.Clear();
        _departingRows.Clear();
        _rowPhase = RowTransitionPhase.Idle;
        _layoutRowCount = 0f;
        _layoutFromRowCount = 0f;
        _layoutToRowCount = 0f;
        _layoutProgress = 1f;
    }

    public void Tick(float unscaledDeltaTime, bool showSpecialLureHint)
    {
        if (_nearWater)
        {
            _visibility = Mathf.Min(1f, _visibility + unscaledDeltaTime * MenuFadeSpeed);
            if (_visibility >= 0.95f)
            {
                _visibility = 1f;
            }

            _ornamentProgress = Mathf.MoveTowards(
                _ornamentProgress,
                1f,
                unscaledDeltaTime / OrnamentTransitionSeconds);
        }
        else
        {
            _visibility = Mathf.Max(0f, _visibility - unscaledDeltaTime * MenuFadeSpeed);
            if (_visibility <= 0.05f)
            {
                _visibility = 0f;
            }

            _ornamentProgress = Mathf.MoveTowards(
                _ornamentProgress,
                0f,
                unscaledDeltaTime / OrnamentTransitionSeconds);
        }

        bool showSpecialLureTitle = showSpecialLureHint
            && _spot != null
            && HasSpecialLureFish(_spot.Fish);
        _specialLureTitleProgress = Mathf.MoveTowards(
            _specialLureTitleProgress,
            showSpecialLureTitle ? 1f : 0f,
            unscaledDeltaTime / RowLayoutTransitionSeconds);

        float rowStep = unscaledDeltaTime * MenuFadeSpeed;
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Visibility < 1f
                && _rowPhase == RowTransitionPhase.Fading
                && _layoutProgress < 1f)
            {
                continue;
            }

            float visibility = Mathf.Min(1f, _rows[i].Visibility + rowStep);
            if (visibility >= 0.95f)
            {
                visibility = 1f;
            }

            _rows[i].Visibility = visibility;
        }

        for (int i = _departingRows.Count - 1; i >= 0; i--)
        {
            float visibility = Mathf.Max(0f, _departingRows[i].Visibility - rowStep);
            if (visibility <= 0.05f)
            {
                _departingRows.RemoveAt(i);
            }
            else
            {
                _departingRows[i].Visibility = visibility;
            }
        }

        UpdateLayoutAnimation(unscaledDeltaTime);

        if (_rowPhase == RowTransitionPhase.Fading
            && _departingRows.Count == 0
            && _layoutProgress >= 1f)
        {
            BeginSettling();
        }
        else if (_rowPhase == RowTransitionPhase.Settling
            && _layoutProgress >= 1f
            && AreActiveRowsFullyVisible())
        {
            _rowPhase = RowTransitionPhase.Idle;
            _layoutRowCount = _layoutToRowCount;
        }

        if (!_nearWater && _visibility <= 0f)
        {
            _spot = null;
            _ornamentProgress = 0f;
            _specialLureTitleProgress = 0f;
            _rows.Clear();
            _departingRows.Clear();
            _rowPhase = RowTransitionPhase.Idle;
            _layoutRowCount = 0f;
            _layoutFromRowCount = 0f;
            _layoutToRowCount = 0f;
            _layoutProgress = 1f;
        }
    }

    private void UpdateLayoutAnimation(float unscaledDeltaTime)
    {
        if (_layoutProgress >= 1f)
        {
            _layoutRowCount = _layoutToRowCount;
            return;
        }

        _layoutProgress = Mathf.Min(1f, _layoutProgress + unscaledDeltaTime / RowLayoutTransitionSeconds);
        _layoutRowCount = Mathf.Lerp(
            _layoutFromRowCount,
            _layoutToRowCount,
            Mathf.SmoothStep(0f, 1f, _layoutProgress));
    }

    private bool AreActiveRowsFullyVisible()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Visibility < 1f)
            {
                return false;
            }
        }

        return true;
    }

    private void BeginSettling()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].DisplayRowIndex = _rows[i].RowIndex;
        }

        _rowPhase = RowTransitionPhase.Settling;
        BeginLayoutTransition(_rows.Count);
    }

    private void BeginLayoutTransition(float targetRowCount)
    {
        _layoutFromRowCount = _layoutRowCount;
        _layoutToRowCount = targetRowCount;
        _layoutProgress = Mathf.Approximately(_layoutFromRowCount, _layoutToRowCount) ? 1f : 0f;
    }

    private void UpdateRows(FishingSpotInfo spot, bool firstSpot)
    {
        var previousRows = new Dictionary<string, FishRowState>(StringComparer.Ordinal);
        for (int i = 0; i < _rows.Count; i++)
        {
            previousRows[_rows[i].Fish.DisplayName] = _rows[i];
        }

        if (firstSpot)
        {
            _rows.Clear();
            _departingRows.Clear();
            for (int i = 0; i < spot.Fish.Count; i++)
            {
                _rows.Add(new FishRowState(spot.Fish[i], i, 1f));
            }

            _rowPhase = RowTransitionPhase.Idle;
            _layoutRowCount = spot.Fish.Count;
            _layoutFromRowCount = spot.Fish.Count;
            _layoutToRowCount = spot.Fish.Count;
            _layoutProgress = 1f;
            return;
        }

        int nextSlot = FindNextFreeSlot(previousRows.Values);
        var nextRows = new List<FishRowState>(spot.Fish.Count);
        bool rowsChanged = false;
        for (int i = 0; i < spot.Fish.Count; i++)
        {
            FishEntry fish = spot.Fish[i];
            string key = fish.DisplayName;
            if (previousRows.TryGetValue(key, out FishRowState? existing))
            {
                previousRows.Remove(key);
                existing.Fish = fish;
                existing.RowIndex = i;
                nextRows.Add(existing);
                continue;
            }

            rowsChanged = true;
            float visibility = 0f;
            float displayRowIndex = nextSlot++;
            for (int departingIndex = _departingRows.Count - 1; departingIndex >= 0; departingIndex--)
            {
                DepartingFishRow departing = _departingRows[departingIndex];
                if (!string.Equals(departing.Fish.DisplayName, key, StringComparison.Ordinal))
                {
                    continue;
                }

                visibility = departing.Visibility;
                displayRowIndex = departing.RowIndex;
                _departingRows.RemoveAt(departingIndex);
                break;
            }

            var newRow = new FishRowState(fish, i, visibility)
            {
                DisplayRowIndex = displayRowIndex
            };
            nextRows.Add(newRow);
        }

        foreach (FishRowState removed in previousRows.Values)
        {
            rowsChanged = true;
            _departingRows.Add(
                new DepartingFishRow(
                    removed.Fish,
                    Mathf.RoundToInt(removed.DisplayRowIndex),
                    removed.Visibility));
        }

        _rows.Clear();
        _rows.AddRange(nextRows);

        if (!rowsChanged)
        {
            if (_rowPhase == RowTransitionPhase.Idle)
            {
                for (int i = 0; i < _rows.Count; i++)
                {
                    _rows[i].DisplayRowIndex = _rows[i].RowIndex;
                }
            }

            return;
        }

        float highestOccupiedSlot = _layoutRowCount - 1f;
        for (int i = 0; i < _rows.Count; i++)
        {
            highestOccupiedSlot = Mathf.Max(highestOccupiedSlot, _rows[i].DisplayRowIndex);
        }

        for (int i = 0; i < _departingRows.Count; i++)
        {
            highestOccupiedSlot = Mathf.Max(highestOccupiedSlot, _departingRows[i].RowIndex);
        }

        _rowPhase = RowTransitionPhase.Fading;
        BeginLayoutTransition(Mathf.Max(_layoutRowCount, highestOccupiedSlot + 1f));
    }

    private int FindNextFreeSlot(Dictionary<string, FishRowState>.ValueCollection rows)
    {
        float highestOccupiedSlot = Mathf.CeilToInt(_layoutRowCount) - 1;
        foreach (FishRowState row in rows)
        {
            highestOccupiedSlot = Mathf.Max(highestOccupiedSlot, row.DisplayRowIndex);
        }

        for (int i = 0; i < _departingRows.Count; i++)
        {
            highestOccupiedSlot = Mathf.Max(highestOccupiedSlot, _departingRows[i].RowIndex);
        }

        return Mathf.Max(0, Mathf.CeilToInt(highestOccupiedSlot + 1f));
    }

    public void Draw(
        int configuredFontSize,
        float opacity,
        bool showSpecialLureHint)
    {
        if (!IsActive || _spot == null)
        {
            return;
        }

        FishingSpotInfo spot = _spot;
        bool chinese = IsChinese();
        bool hasLavaLure = false;
        bool hasLifebloodLure = false;
        FindSpecialLures(spot.Fish, out hasLavaLure, out hasLifebloodLure);
        bool hasSpecialLureFish = hasLavaLure || hasLifebloodLure;
        bool lavaLureCollected = hasLavaLure
            && IsSpecialLureCollected(spot.Fish, Reelbug.LureTypes.Lava);
        bool lifebloodLureCollected = hasLifebloodLure
            && IsSpecialLureCollected(spot.Fish, Reelbug.LureTypes.Lifeblood);
        Font? gameFont = _gameFont.GetFont();
        if (!_stylesReady
            || _fontSize != configuredFontSize
            || _screenHeight != Screen.height
            || _chinese != chinese
            || (gameFont != null && !ReferenceEquals(_styleFont, gameFont)))
        {
            InitializeStyles(configuredFontSize, Screen.height, chinese);
        }

        if (!_stylesReady
            || _collectedNameStyle == null
            || _missingNameStyle == null
            || _collectedCheckStyle == null
            || _specialLureHintStyle == null
            || _specialLureCollectedNameStyle == null
            || _specialLureMissingNameStyle == null
            || _moreStyle == null)
        {
            return;
        }

        _ornaments.EnsureLoaded();
        _lureIcons.EnsureLoaded();

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.8f, 1.45f);
        float panelWidth = Mathf.Min(Mathf.Round(320f * scale), Screen.width - 96f * scale);
        if (panelWidth < 230f * scale)
        {
            return;
        }

        float paddingX = Mathf.Round(21f * scale);
        float iconSize = Mathf.Round(32f * scale);
        float rowHeight = Mathf.Ceil(Mathf.Max(_collectedNameStyle.fontSize * 1.65f, iconSize + 8f * scale));
        float specialLureTitleHeight = Mathf.Ceil(
            Mathf.Max(_specialLureHintStyle.fontSize * 1.35f, 20f * scale));
        float specialLureTitleGap = Mathf.Round(4f * scale);
        float topWidth = Mathf.Round(panelWidth * 0.90f);
        float topHeight = topWidth * (85f / 426f);
        float bottomWidth = Mathf.Round(panelWidth * 0.74f);
        float bottomHeight = bottomWidth * (66f / 337f);
        float paddingTop = Mathf.Round(topHeight * 0.44f + 10f * scale);
        float paddingBottom = Mathf.Round(bottomHeight * 0.42f + 8f * scale);
        float contentWidth = panelWidth - paddingX * 2f;
        float fixedHeight = paddingTop + paddingBottom;

        float maxPanelHeight = Mathf.Max(180f * scale, Screen.height - 76f * scale);
        float reservedTitleHeight = showSpecialLureHint && hasSpecialLureFish
            ? specialLureTitleHeight + specialLureTitleGap
            : 0f;
        int maxRows = Mathf.FloorToInt(
            (maxPanelHeight - fixedHeight - reservedTitleHeight) / rowHeight);
        if (maxRows <= 0)
        {
            return;
        }

        bool truncated = _rowPhase == RowTransitionPhase.Idle && spot.Fish.Count > maxRows;
        float visibleLayoutRows = Mathf.Min(_layoutRowCount, maxRows);
        float specialLureTitleSectionHeight =
            (specialLureTitleHeight + specialLureTitleGap) * _specialLureTitleProgress;
        float panelHeight = fixedHeight + specialLureTitleSectionHeight + visibleLayoutRows * rowHeight;
        float marginX = Mathf.Round(34f * scale);
        float marginY = Mathf.Round(26f * scale);
        float panelX = Mathf.Round(Screen.width - panelWidth - marginX);
        float panelY = Mathf.Round(Mathf.Max(marginY, (Screen.height - panelHeight) * 0.5f));
        var panelRect = new Rect(panelX, panelY, panelWidth, panelHeight);
        float panelAlpha = Mathf.Clamp(opacity, 0.35f, 1f);
        _drawAlpha = _visibility;
        ApplyTextAlpha(_drawAlpha);

        if (_ornaments.IsReady)
        {
            DrawGameOrnaments(
                panelRect,
                topWidth,
                topHeight,
                bottomWidth,
                bottomHeight,
                panelAlpha);
        }
        else
        {
            DrawFallbackOrnaments(panelRect, topWidth, bottomWidth, scale, panelAlpha);
        }

        float contentX = panelX + paddingX;
        float currentY = panelY + paddingTop;
        float iconGap = Mathf.Round(9f * scale);
        float checkGap = Mathf.Round(6f * scale);
        float specialLureGap = Mathf.Round(7f * scale);

        if (_specialLureTitleProgress > 0.01f && hasSpecialLureFish)
        {
            _drawAlpha = _visibility * Mathf.Clamp01(_specialLureTitleProgress);
            ApplyTextAlpha(_drawAlpha);
            DrawSpecialLureTitle(
                contentX,
                currentY,
                contentWidth,
                specialLureTitleHeight,
                scale,
                hasLavaLure,
                hasLifebloodLure,
                lavaLureCollected,
                lifebloodLureCollected);
            currentY += specialLureTitleSectionHeight;
        }

        _drawAlpha = _visibility;
        ApplyTextAlpha(_drawAlpha);

        for (int i = 0; i < _departingRows.Count; i++)
        {
            DepartingFishRow departing = _departingRows[i];
            if (departing.RowIndex >= maxRows)
            {
                continue;
            }

            _drawAlpha = _visibility * Mathf.Clamp01(departing.Visibility);
            ApplyTextAlpha(_drawAlpha);
            DrawFishRow(
                departing.Fish,
                panelRect,
                currentY + departing.RowIndex * rowHeight,
                rowHeight,
                contentWidth,
                iconSize,
                scale,
                iconGap,
                checkGap,
                specialLureGap,
                showSpecialLureHint);
        }

        int activeRowLimit = truncated ? maxRows - 1 : maxRows;
        for (int i = 0; i < _rows.Count; i++)
        {
            FishRowState row = _rows[i];
            if (row.DisplayRowIndex >= activeRowLimit)
            {
                continue;
            }

            _drawAlpha = _visibility * Mathf.Clamp01(row.Visibility);
            ApplyTextAlpha(_drawAlpha);
            DrawFishRow(
                row.Fish,
                panelRect,
                currentY + row.DisplayRowIndex * rowHeight,
                rowHeight,
                contentWidth,
                iconSize,
                scale,
                iconGap,
                checkGap,
                specialLureGap,
                showSpecialLureHint);
        }

        _drawAlpha = _visibility;
        ApplyTextAlpha(_drawAlpha);

        if (truncated)
        {
            int hiddenCount = spot.Fish.Count - activeRowLimit;
            string moreText = _chinese
                ? $"+ 另有 {hiddenCount} 种未显示"
                : $"+ {hiddenCount} more species not shown";
            GUI.Label(
                new Rect(contentX, currentY + activeRowLimit * rowHeight, contentWidth, rowHeight),
                moreText,
                _moreStyle);
        }

    }

    private void DrawFishRow(
        FishEntry fish,
        Rect panelRect,
        float rowY,
        float rowHeight,
        float contentWidth,
        float iconSize,
        float scale,
        float iconGap,
        float checkGap,
        float specialLureGap,
        bool showSpecialLureHint)
    {
        GUIStyle collectedNameStyle = _collectedNameStyle!;
        GUIStyle missingNameStyle = _missingNameStyle!;
        GUIStyle collectedCheckStyle = _collectedCheckStyle!;
        GUIStyle specialLureCollectedNameStyle = _specialLureCollectedNameStyle!;
        GUIStyle specialLureMissingNameStyle = _specialLureMissingNameStyle!;
        Sprite? specialLureIcon = showSpecialLureHint
            ? _lureIcons.GetSprite(fish.LureType)
            : null;
        string specialLureHint = showSpecialLureHint && specialLureIcon == null
            ? FormatSpecialLure(fish.LureType)
            : string.Empty;
        float specialLureIconSize = Mathf.Round(20f * scale);
        float specialLureWidth = 0f;
        if (specialLureIcon != null)
        {
            specialLureWidth = specialLureIconSize;
        }
        else if (specialLureHint.Length > 0)
        {
            specialLureWidth = Mathf.Min(
                contentWidth * 0.42f,
                specialLureCollectedNameStyle.CalcSize(new GUIContent(specialLureHint)).x);
        }

        float checkWidth = 0f;
        if (fish.Collected)
        {
            checkWidth = collectedCheckStyle.CalcSize(new GUIContent("✓")).x;
        }

        float trailingWidth = 0f;
        if (specialLureWidth > 0f)
        {
            trailingWidth += specialLureGap + specialLureWidth;
        }

        if (checkWidth > 0f)
        {
            trailingWidth += checkGap + checkWidth;
        }

        GUIStyle nameStyle = fish.Collected ? collectedNameStyle : missingNameStyle;
        float nameMaxWidth = Mathf.Max(
            48f * scale,
            contentWidth - iconSize - iconGap - trailingWidth);
        string displayName = FitText(fish.DisplayName, nameStyle, nameMaxWidth);
        float nameWidth = Mathf.Min(
            nameMaxWidth,
            Mathf.Ceil(nameStyle.CalcSize(new GUIContent(displayName)).x));
        float compositeWidth = iconSize + iconGap + nameWidth + trailingWidth;
        float rowStartX = panelRect.x + Mathf.Floor((panelRect.width - compositeWidth) * 0.5f);
        var iconRect = new Rect(
            rowStartX,
            rowY + (rowHeight - iconSize) * 0.5f,
            iconSize,
            iconSize);
        DrawFishIcon(fish.Icon, iconRect, fish.Collected);

        float nameX = rowStartX + iconSize + iconGap;
        GUI.Label(new Rect(nameX, rowY, nameWidth, rowHeight), displayName, nameStyle);

        float cursorX = nameX + nameWidth;
        if (specialLureWidth > 0f)
        {
            cursorX += specialLureGap;
            if (specialLureIcon != null)
            {
                var specialLureRect = new Rect(
                    cursorX,
                    rowY + (rowHeight - specialLureIconSize) * 0.5f,
                    specialLureIconSize,
                    specialLureIconSize);
                DrawSprite(
                    specialLureIcon,
                    specialLureRect,
                    true,
                    false,
                    false,
                    CollectedIconColor);
            }
            else
            {
                GUI.Label(
                    new Rect(cursorX, rowY, specialLureWidth, rowHeight),
                    specialLureHint,
                    fish.Collected ? specialLureCollectedNameStyle : specialLureMissingNameStyle);
            }

            cursorX += specialLureWidth;
        }

        if (checkWidth > 0f)
        {
            cursorX += checkGap;
            GUI.Label(new Rect(cursorX, rowY, checkWidth, rowHeight), "✓", collectedCheckStyle);
        }
    }

    private void DrawGameOrnaments(
        Rect panelRect,
        float topWidth,
        float topHeight,
        float bottomWidth,
        float bottomHeight,
        float alpha)
    {
        Color borderTint = WithAlpha(BorderColor, Mathf.Clamp01(0.82f + alpha * 0.18f));
        int frameIndex = Mathf.Min(
            OrnamentFrameCount - 1,
            Mathf.FloorToInt(_ornamentProgress * OrnamentFrameCount));
        string suffix = frameIndex.ToString("0000");
        float topScale = topWidth / TopSourceWidth;
        float topFullHeight = TopSourceFullHeight * topScale;
        float topFullY =
            panelRect.y
            - topHeight * 0.56f
            - (TopSourceFullHeight - TopSourceBottomOffset - TopSourceVisibleHeight) * topScale;
        var topFullRect = new Rect(
            panelRect.center.x - topWidth * 0.5f,
            topFullY,
            topWidth,
            topFullHeight);
        float bottomScale = bottomWidth / BottomSourceVisibleWidth;
        float bottomFullWidth = BottomSourceFullWidth * bottomScale;
        float bottomFullHeight = BottomSourceFullHeight * bottomScale;
        float bottomFullY =
            panelRect.yMax
            - bottomHeight * 0.42f
            - (BottomSourceFullHeight - BottomSourceBottomOffset - BottomSourceVisibleHeight)
                * bottomScale;
        var bottomFullRect = new Rect(
            panelRect.center.x - bottomFullWidth * 0.5f,
            bottomFullY,
            bottomFullWidth,
            bottomFullHeight);

        if (_ornaments.TryGet(TopOrnamentPrefix + suffix, out Sprite? top) && top != null)
        {
            DrawTrimmedSprite(
                top,
                topFullRect,
                borderTint);
        }

        if (_ornaments.TryGet(BottomOrnamentPrefix + suffix, out Sprite? bottom) && bottom != null)
        {
            DrawTrimmedSprite(
                bottom,
                bottomFullRect,
                borderTint);
        }
    }

    private void DrawFallbackOrnaments(
        Rect panelRect,
        float topWidth,
        float bottomWidth,
        float scale,
        float alpha)
    {
        float thickness = Mathf.Max(1f, Mathf.Round(scale));
        Color borderColor = WithAlpha(BorderColor, 0.55f * alpha);
        DrawSolid(
            new Rect(panelRect.center.x - topWidth * 0.5f, panelRect.y, topWidth, thickness),
            borderColor);
        DrawSolid(
            new Rect(panelRect.center.x - bottomWidth * 0.5f, panelRect.yMax - thickness, bottomWidth, thickness),
            borderColor);
    }

    private void DrawFishIcon(Sprite? sprite, Rect destination, bool collected)
    {
        if (sprite == null || sprite.texture == null)
        {
            DrawIconPlaceholder(destination);
            return;
        }

        DrawSprite(
            sprite,
            destination,
            true,
            false,
            false,
            collected ? CollectedIconColor : MissingIconColor);
    }

    private void DrawSprite(
        Sprite sprite,
        Rect destination,
        bool fitAspect,
        bool flipX,
        bool flipY,
        Color tint)
    {
        Texture2D texture = sprite.texture;
        Rect textureRect = sprite.textureRect;
        if (textureRect.width <= 0f || textureRect.height <= 0f)
        {
            return;
        }

        Rect drawRect = fitAspect
            ? FitAspect(destination, textureRect.width / textureRect.height)
            : destination;
        var uvRect = new Rect(
            textureRect.x / texture.width,
            textureRect.y / texture.height,
            textureRect.width / texture.width,
            textureRect.height / texture.height);

        bool packedFlipX = false;
        bool packedFlipY = false;
        if (sprite.packed)
        {
            switch (sprite.packingRotation)
            {
                case SpritePackingRotation.FlipHorizontal:
                    packedFlipX = true;
                    break;
                case SpritePackingRotation.FlipVertical:
                    packedFlipY = true;
                    break;
                case SpritePackingRotation.Rotate180:
                    packedFlipX = true;
                    packedFlipY = true;
                    break;
            }
        }

        DrawAtlasSprite(
            texture,
            uvRect,
            false,
            drawRect,
            flipX ^ packedFlipX,
            flipY ^ packedFlipY,
            tint);
    }

    private void DrawTrimmedSprite(Sprite sprite, Rect fullDestination, Color tint)
    {
        Texture2D texture = sprite.texture;
        Rect textureRect = sprite.textureRect;
        Rect sourceRect = sprite.rect;
        if (textureRect.width <= 0f
            || textureRect.height <= 0f
            || sourceRect.width <= 0f
            || sourceRect.height <= 0f)
        {
            return;
        }

        Vector2 sourceOffset = sprite.textureRectOffset;
        float scaleX = fullDestination.width / sourceRect.width;
        float scaleY = fullDestination.height / sourceRect.height;
        var destination = new Rect(
            fullDestination.x + sourceOffset.x * scaleX,
            fullDestination.y
                + (sourceRect.height - sourceOffset.y - textureRect.height) * scaleY,
            textureRect.width * scaleX,
            textureRect.height * scaleY);
        var uvRect = new Rect(
            textureRect.x / texture.width,
            textureRect.y / texture.height,
            textureRect.width / texture.width,
            textureRect.height / texture.height);

        bool flipX = false;
        bool flipY = false;
        if (sprite.packed)
        {
            switch (sprite.packingRotation)
            {
                case SpritePackingRotation.FlipHorizontal:
                    flipX = true;
                    break;
                case SpritePackingRotation.FlipVertical:
                    flipY = true;
                    break;
                case SpritePackingRotation.Rotate180:
                    flipX = true;
                    flipY = true;
                    break;
            }
        }

        DrawAtlasSprite(texture, uvRect, false, destination, flipX, flipY, tint);
    }

    private void DrawIconPlaceholder(Rect destination)
    {
        float thickness = Mathf.Max(1f, destination.width * 0.06f);
        Color color = CollectedIconColor;
        DrawSolid(new Rect(destination.x, destination.y, destination.width, thickness), color);
        DrawSolid(new Rect(destination.x, destination.yMax - thickness, destination.width, thickness), color);
        DrawSolid(new Rect(destination.x, destination.y, thickness, destination.height), color);
        DrawSolid(new Rect(destination.xMax - thickness, destination.y, thickness, destination.height), color);
    }

    private void DrawAtlasSprite(
        Texture texture,
        Rect uvRect,
        bool rotatedClockwise90,
        Rect destination,
        bool flipX,
        bool flipY,
        Color tint)
    {
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        tint.a = Mathf.Clamp01(tint.a * _drawAlpha);
        GUI.color = tint;

        if (!rotatedClockwise90)
        {
            if (flipX || flipY)
            {
                GUIUtility.ScaleAroundPivot(
                    new Vector2(flipX ? -1f : 1f, flipY ? -1f : 1f),
                    destination.center);
            }

            GUI.DrawTextureWithTexCoords(destination, texture, uvRect, true);
        }
        else
        {
            var baseRect = new Rect(
                destination.center.x - destination.height * 0.5f,
                destination.center.y - destination.width * 0.5f,
                destination.height,
                destination.width);

            bool baseFlipX = flipY;
            bool baseFlipY = flipX;
            if (baseFlipX || baseFlipY)
            {
                GUIUtility.ScaleAroundPivot(
                    new Vector2(baseFlipX ? -1f : 1f, baseFlipY ? -1f : 1f),
                    destination.center);
            }

            GUIUtility.RotateAroundPivot(90f, destination.center);
            GUI.DrawTextureWithTexCoords(baseRect, texture, uvRect, true);
        }

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    private void InitializeStyles(int configuredFontSize, int screenHeight, bool chinese)
    {
        _fontSize = configuredFontSize;
        _screenHeight = screenHeight;
        _chinese = chinese;
        _stylesReady = true;

        float scale = Mathf.Clamp(screenHeight / 1080f, 0.8f, 1.45f);
        int baseSize = Mathf.Max(10, Mathf.RoundToInt(configuredFontSize * scale));

        if (_font != null)
        {
            UnityEngine.Object.Destroy(_font);
            _font = null;
        }

        Font? styleFont = _gameFont.GetFont();
        if (styleFont == null)
        {
            string[] preferredFontNames = chinese
                ? new[]
                {
                    "Microsoft YaHei UI",
                    "Microsoft YaHei",
                    "Noto Sans SC",
                    "Arial Unicode MS"
                }
                : new[]
                {
                    "Segoe UI",
                    "Microsoft YaHei UI",
                    "Arial",
                    "Helvetica Neue",
                    "Liberation Sans"
                };
            string[] fontNames = ResolveInstalledFonts(preferredFontNames);

            _font = Font.CreateDynamicFontFromOSFont(fontNames, baseSize + 8);
            Font? fallbackFont = GUI.skin != null ? GUI.skin.font : null;
            styleFont = _font != null ? _font : fallbackFont;
        }

        _styleFont = styleFont;

        _collectedNameStyle = CreateStyle(
            styleFont,
            baseSize,
            FontStyle.Normal,
            CollectedNameColor,
            TextAnchor.MiddleLeft);
        _missingNameStyle = CreateStyle(
            styleFont,
            baseSize,
            FontStyle.Normal,
            MissingNameColor,
            TextAnchor.MiddleLeft);
        _collectedCheckStyle = CreateStyle(
            styleFont,
            baseSize + 1,
            FontStyle.Bold,
            CollectedCheckColor,
            TextAnchor.MiddleCenter);
        int specialLureFontSize = Mathf.Max(10, baseSize - 4);
        _specialLureHintStyle = CreateStyle(
            styleFont,
            specialLureFontSize,
            FontStyle.Normal,
            SpecialLureHintColor,
            TextAnchor.MiddleLeft);
        _specialLureCollectedNameStyle = CreateStyle(
            styleFont,
            specialLureFontSize,
            FontStyle.Normal,
            CollectedNameColor,
            TextAnchor.MiddleLeft);
        _specialLureMissingNameStyle = CreateStyle(
            styleFont,
            specialLureFontSize,
            FontStyle.Normal,
            MissingNameColor,
            TextAnchor.MiddleLeft);
        _moreStyle = CreateStyle(
            styleFont,
            Mathf.Max(10, baseSize - 2),
            FontStyle.Italic,
            MissingNameColor,
            TextAnchor.MiddleCenter);
    }

    private void ApplyTextAlpha(float alpha)
    {
        _collectedNameStyle!.normal.textColor = WithAlpha(CollectedNameColor, alpha);
        _missingNameStyle!.normal.textColor = WithAlpha(MissingNameColor, alpha);
        _collectedCheckStyle!.normal.textColor = WithAlpha(CollectedCheckColor, alpha);
        _specialLureHintStyle!.normal.textColor = WithAlpha(SpecialLureHintColor, alpha);
        _specialLureCollectedNameStyle!.normal.textColor = WithAlpha(CollectedNameColor, alpha);
        _specialLureMissingNameStyle!.normal.textColor = WithAlpha(MissingNameColor, alpha);
        _moreStyle!.normal.textColor = WithAlpha(MissingNameColor, alpha);
    }

    private static string[] ResolveInstalledFonts(string[] preferredFontNames)
    {
        try
        {
            string[] installedFonts = Font.GetOSInstalledFontNames();
            var available = new List<string>();
            for (int i = 0; i < preferredFontNames.Length; i++)
            {
                string fontName = preferredFontNames[i];
                if (Array.IndexOf(installedFonts, fontName) >= 0)
                {
                    available.Add(fontName);
                }
            }

            if (available.Count > 0)
            {
                return available.ToArray();
            }
        }
        catch
        {
            // Fall back to Unity's built-in font.
        }

        return new[] { "Arial" };
    }

    private static GUIStyle CreateStyle(
        Font? font,
        int fontSize,
        FontStyle fontStyle,
        Color textColor,
        TextAnchor alignment)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontSize = fontSize,
            fontStyle = fontStyle,
            alignment = alignment,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false
        };
        style.normal.textColor = textColor;
        return style;
    }

    private void DrawSpecialLureTitle(
        float x,
        float y,
        float width,
        float height,
        float scale,
        bool hasLavaLure,
        bool hasLifebloodLure,
        bool lavaLureCollected,
        bool lifebloodLureCollected)
    {
        GUIStyle titleStyle = _specialLureHintStyle!;
        string title = _chinese ? "特殊鱼饵：" : "Special lures:";
        string lavaText = hasLavaLure ? FormatSpecialLureName(Reelbug.LureTypes.Lava) : string.Empty;
        string lifebloodText = hasLifebloodLure
            ? FormatSpecialLureName(Reelbug.LureTypes.Lifeblood)
            : string.Empty;
        Sprite? lavaSprite = hasLavaLure
            ? _lureIcons.GetSprite(Reelbug.LureTypes.Lava)
            : null;
        Sprite? lifebloodSprite = hasLifebloodLure
            ? _lureIcons.GetSprite(Reelbug.LureTypes.Lifeblood)
            : null;
        float iconSize = Mathf.Round(18f * scale);
        float iconTextGap = Mathf.Round(3f * scale);
        float labelGap = Mathf.Round(7f * scale);
        float pairGap = Mathf.Round(10f * scale);
        float titleWidth = Mathf.Ceil(titleStyle.CalcSize(new GUIContent(title)).x);
        float lavaTextWidth = hasLavaLure
            ? Mathf.Ceil(titleStyle.CalcSize(new GUIContent(lavaText)).x)
            : 0f;
        float lifebloodTextWidth = hasLifebloodLure
            ? Mathf.Ceil(titleStyle.CalcSize(new GUIContent(lifebloodText)).x)
            : 0f;
        float lavaWidth = hasLavaLure
            ? (lavaSprite != null ? iconSize + iconTextGap : 0f) + lavaTextWidth
            : 0f;
        float lifebloodWidth = hasLifebloodLure
            ? (lifebloodSprite != null ? iconSize + iconTextGap : 0f) + lifebloodTextWidth
            : 0f;
        int pairCount = (hasLavaLure ? 1 : 0) + (hasLifebloodLure ? 1 : 0);
        float totalWidth = titleWidth;
        if (pairCount > 0)
        {
            totalWidth += labelGap + (pairCount - 1) * pairGap + lavaWidth + lifebloodWidth;
        }

        float cursorX = x + Mathf.Floor((width - totalWidth) * 0.5f);
        GUI.Label(new Rect(cursorX, y, titleWidth, height), title, titleStyle);
        cursorX += titleWidth;

        if (hasLavaLure)
        {
            cursorX += labelGap;
            DrawSpecialLureTitleItem(
                lavaSprite,
                lavaText,
                lavaTextWidth,
                lavaLureCollected,
                cursorX,
                y,
                height,
                iconSize,
                iconTextGap);
            cursorX += lavaWidth;
        }

        if (hasLifebloodLure)
        {
            cursorX += hasLavaLure ? pairGap : labelGap;
            DrawSpecialLureTitleItem(
                lifebloodSprite,
                lifebloodText,
                lifebloodTextWidth,
                lifebloodLureCollected,
                cursorX,
                y,
                height,
                iconSize,
                iconTextGap);
        }
    }

    private void DrawSpecialLureTitleItem(
        Sprite? sprite,
        string text,
        float textWidth,
        bool collected,
        float x,
        float y,
        float height,
        float iconSize,
        float iconTextGap)
    {
        float cursorX = x;
        if (sprite != null)
        {
            var iconRect = new Rect(
                cursorX,
                y + (height - iconSize) * 0.5f,
                iconSize,
                iconSize);
            DrawSprite(sprite, iconRect, true, false, false, CollectedIconColor);
            cursorX += iconSize + iconTextGap;
        }

        GUIStyle nameStyle = collected
            ? _specialLureCollectedNameStyle!
            : _specialLureMissingNameStyle!;
        GUI.Label(new Rect(cursorX, y, textWidth, height), text, nameStyle);
    }

    private static bool HasSpecialLureFish(List<FishEntry> fish)
    {
        for (int i = 0; i < fish.Count; i++)
        {
            if (IsSpecialLureType(fish[i].LureType))
            {
                return true;
            }
        }

        return false;
    }

    private static void FindSpecialLures(
        List<FishEntry> fish,
        out bool hasLavaLure,
        out bool hasLifebloodLure)
    {
        hasLavaLure = false;
        hasLifebloodLure = false;
        for (int i = 0; i < fish.Count; i++)
        {
            Reelbug.LureTypes lureType = fish[i].LureType;
            if (lureType == Reelbug.LureTypes.Lava)
            {
                hasLavaLure = true;
            }
            else if (lureType == Reelbug.LureTypes.Lifeblood)
            {
                hasLifebloodLure = true;
            }
        }
    }

    private static bool IsSpecialLureType(Reelbug.LureTypes lureType)
    {
        return lureType == Reelbug.LureTypes.Lava
            || lureType == Reelbug.LureTypes.Lifeblood;
    }

    private static bool IsSpecialLureCollected(
        List<FishEntry> fish,
        Reelbug.LureTypes lureType)
    {
        bool found = false;
        for (int i = 0; i < fish.Count; i++)
        {
            FishEntry entry = fish[i];
            if (entry.LureType != lureType)
            {
                continue;
            }

            found = true;
            if (!entry.Collected)
            {
                return false;
            }
        }

        return found;
    }

    private string FormatSpecialLureName(Reelbug.LureTypes lureType)
    {
        return lureType switch
        {
            Reelbug.LureTypes.Lava => _chinese ? "熔岩" : "Lava",
            Reelbug.LureTypes.Lifeblood => _chinese ? "生命血" : "Lifeblood",
            _ => string.Empty
        };
    }

    private string FormatSpecialLure(Reelbug.LureTypes lureType)
    {
        return lureType switch
        {
            Reelbug.LureTypes.Lava => _chinese ? "熔岩鱼饵" : "Lava lure",
            Reelbug.LureTypes.Lifeblood => _chinese ? "生命血鱼饵" : "Lifeblood lure",
            _ => string.Empty
        };
    }

    private static bool IsChinese()
    {
        try
        {
            return Language.CurrentLanguage()
                .ToString()
                .StartsWith("ZH", StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    private static string FitText(string text, GUIStyle style, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || style.CalcSize(new GUIContent(text)).x <= maxWidth)
        {
            return text;
        }

        const string ellipsis = "…";
        for (int length = text.Length - 1; length > 0; length--)
        {
            string candidate = text.Substring(0, length).TrimEnd() + ellipsis;
            if (style.CalcSize(new GUIContent(candidate)).x <= maxWidth)
            {
                return candidate;
            }
        }

        return ellipsis;
    }

    private static Rect FitAspect(Rect bounds, float aspect)
    {
        if (aspect <= 0f)
        {
            return bounds;
        }

        float width = bounds.width;
        float height = width / aspect;
        if (height > bounds.height)
        {
            height = bounds.height;
            width = height * aspect;
        }

        return new Rect(
            bounds.x + (bounds.width - width) * 0.5f,
            bounds.y + (bounds.height - height) * 0.5f,
            width,
            height);
    }

    private void DrawSolid(Rect rect, Color color)
    {
        _pixel ??= CreatePixelTexture();
        Color previousColor = GUI.color;
        color.a = Mathf.Clamp01(color.a * _drawAlpha);
        GUI.color = color;
        GUI.DrawTexture(rect, _pixel, ScaleMode.StretchToFill, true);
        GUI.color = previousColor;
    }

    private static Texture2D CreatePixelTexture()
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            name = "AreaFishingReminderPixel",
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return texture;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        return color;
    }

    public void Dispose()
    {
        _ornaments.Dispose();
        _gameFont.Dispose();
        _lureIcons.Dispose();
        _styleFont = null;

        if (_font != null)
        {
            UnityEngine.Object.Destroy(_font);
            _font = null;
        }

        if (_pixel != null)
        {
            UnityEngine.Object.Destroy(_pixel);
            _pixel = null;
        }

        _stylesReady = false;
    }
}
