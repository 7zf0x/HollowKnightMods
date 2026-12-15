using System;
using TeamCherry.Localization;
using UnityEngine;

namespace AreaFishingReminder;

internal sealed class FishingSpotOverlay : IDisposable
{
    private static readonly Color PanelColor = new(0.035f, 0.05f, 0.075f);
    private static readonly Color AccentColor = new(0.96f, 0.79f, 0.4f);
    private static readonly Color TitleColor = new(0.98f, 0.87f, 0.61f);
    private static readonly Color SubtitleColor = new(0.78f, 0.83f, 0.88f);
    private static readonly Color CollectedColor = new(0.59f, 0.94f, 0.64f);
    private static readonly Color MissingColor = new(0.93f, 0.93f, 0.9f);
    private static readonly Color CollectedTagColor = new(0.85f, 0.74f, 0.43f);
    private static readonly Color MissingTagColor = new(0.6f, 0.67f, 0.74f);

    private Texture2D? _pixel;
    private Font? _font;
    private GUIStyle? _titleStyle;
    private GUIStyle? _subtitleStyle;
    private GUIStyle? _progressStyle;
    private GUIStyle? _collectedStyle;
    private GUIStyle? _missingStyle;
    private GUIStyle? _tagCollectedStyle;
    private GUIStyle? _tagMissingStyle;
    private GUIStyle? _moreStyle;

    private int _fontSize;
    private int _screenHeight;
    private bool _chinese;
    private bool _stylesReady;

    public void Draw(
        FishingSpotInfo spot,
        int configuredFontSize,
        float opacity,
        bool showLureRequirement)
    {
        bool chinese = IsChinese();
        if (!_stylesReady
            || _fontSize != configuredFontSize
            || _screenHeight != Screen.height
            || _chinese != chinese)
        {
            InitializeStyles(configuredFontSize, Screen.height, chinese);
        }

        if (!_stylesReady
            || _titleStyle == null
            || _subtitleStyle == null
            || _progressStyle == null
            || _collectedStyle == null
            || _missingStyle == null
            || _tagCollectedStyle == null
            || _tagMissingStyle == null
            || _moreStyle == null)
        {
            return;
        }

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.8f, 1.4f);
        float margin = Mathf.Round(24f * scale);
        float padding = Mathf.Round(16f * scale);
        float accentWidth = Mathf.Max(3f, Mathf.Round(4f * scale));
        float width = Mathf.Min(Mathf.Round(430f * scale), Screen.width - margin * 2f);
        if (width < 240f)
        {
            return;
        }

        float titleHeight = Mathf.Ceil(_titleStyle.fontSize * 1.4f);
        float subtitleHeight = Mathf.Ceil(_subtitleStyle.fontSize * 1.5f);
        float barHeight = Mathf.Max(4f, Mathf.Round(5f * scale));
        float gap = Mathf.Round(7f * scale);
        float headerHeight = padding
            + titleHeight
            + Mathf.Round(gap * 0.35f)
            + subtitleHeight
            + Mathf.Round(gap * 0.55f)
            + barHeight
            + gap;
        float rowHeight = Mathf.Ceil(Mathf.Max(_collectedStyle.fontSize * 1.6f, 25f * scale));
        int visibleFishCount = spot.Fish.Count;
        bool truncated = false;

        float maxHeight = Mathf.Max(180f, Screen.height - margin * 2f);
        float desiredHeight = headerHeight + visibleFishCount * rowHeight + padding;
        if (desiredHeight > maxHeight)
        {
            int maxRows = Mathf.FloorToInt((maxHeight - headerHeight - padding) / rowHeight);
            if (maxRows <= 0)
            {
                return;
            }

            visibleFishCount = Mathf.Max(0, maxRows - 1);
            truncated = true;
            desiredHeight = headerHeight + (visibleFishCount + 1) * rowHeight + padding;
        }

        float x = Mathf.Round(Screen.width - width - margin);
        float y = Mathf.Round(Mathf.Max(margin, (Screen.height - desiredHeight) * 0.5f));
        var panelRect = new Rect(x, y, width, desiredHeight);
        float alpha = Mathf.Clamp(opacity, 0.35f, 1f);

        DrawSolid(panelRect, WithAlpha(PanelColor, alpha));
        DrawSolid(new Rect(x, y, width, Mathf.Max(1f, Mathf.Round(scale))), WithAlpha(Color.white, 0.14f * alpha));
        DrawSolid(new Rect(x, y + desiredHeight - 1f, width, 1f), WithAlpha(Color.black, 0.45f * alpha));
        DrawSolid(new Rect(x, y, accentWidth, desiredHeight), WithAlpha(AccentColor, Mathf.Clamp01(alpha + 0.1f)));

        float contentX = x + padding + accentWidth;
        float contentWidth = width - padding * 2f - accentWidth;
        float currentY = y + padding;

        string title = _chinese ? "区域钓鱼提醒" : "Area Fishing Reminder";
        GUI.Label(new Rect(contentX, currentY, contentWidth, titleHeight), title, _titleStyle);
        currentY += titleHeight + Mathf.Round(gap * 0.35f);

        string subtitle = _chinese
            ? $"可钓鱼水体 · {spot.Fish.Count} 种鱼"
            : $"Fishing spot · {spot.Fish.Count} species";
        string progress = _chinese
            ? $"{spot.CollectedCount}/{spot.Fish.Count} 已收集"
            : $"{spot.CollectedCount}/{spot.Fish.Count} collected";

        GUI.Label(new Rect(contentX, currentY, contentWidth * 0.68f, subtitleHeight), subtitle, _subtitleStyle);
        GUI.Label(new Rect(contentX, currentY, contentWidth, subtitleHeight), progress, _progressStyle);
        currentY += subtitleHeight + Mathf.Round(gap * 0.55f);

        DrawSolid(new Rect(contentX, currentY, contentWidth, barHeight), WithAlpha(Color.white, 0.13f * alpha));
        float progressRatio = spot.Fish.Count > 0
            ? Mathf.Clamp01((float)spot.CollectedCount / spot.Fish.Count)
            : 0f;
        if (progressRatio > 0f)
        {
            DrawSolid(
                new Rect(contentX, currentY, contentWidth * progressRatio, barHeight),
                WithAlpha(CollectedColor, Mathf.Clamp01(alpha + 0.05f)));
        }

        currentY = y + headerHeight;
        float tagPadding = Mathf.Round(12f * scale);
        float statusWidth = _collectedStyle.CalcSize(new GUIContent("[✓] ")).x;

        for (int i = 0; i < visibleFishCount; i++)
        {
            FishEntry fish = spot.Fish[i];
            var rowRect = new Rect(x + accentWidth, currentY, width - accentWidth, rowHeight);
            if ((i & 1) == 0)
            {
                DrawSolid(rowRect, WithAlpha(Color.white, 0.035f * alpha));
            }

            string tag = showLureRequirement ? FormatLure(fish.LureType) : string.Empty;
            float tagWidth = 0f;
            if (tag.Length > 0)
            {
                tagWidth = Mathf.Min(
                    contentWidth * 0.42f,
                    _tagCollectedStyle.CalcSize(new GUIContent(tag)).x + tagPadding);
            }

            float maxNameWidth = Mathf.Max(60f, contentWidth - statusWidth - tagWidth - 6f);
            string marker = fish.Collected ? "[✓] " : "[ ] ";
            string fishName = FitText(fish.DisplayName, fish.Collected ? _collectedStyle : _missingStyle, maxNameWidth);
            GUI.Label(
                new Rect(contentX, currentY, contentWidth - tagWidth, rowHeight),
                marker + fishName,
                fish.Collected ? _collectedStyle : _missingStyle);

            if (tag.Length > 0)
            {
                GUI.Label(
                    new Rect(contentX + contentWidth - tagWidth, currentY, tagWidth, rowHeight),
                    tag,
                    fish.Collected ? _tagCollectedStyle : _tagMissingStyle);
            }

            currentY += rowHeight;
        }

        if (truncated)
        {
            int hiddenCount = spot.Fish.Count - visibleFishCount;
            string moreText = _chinese
                ? $"+ 另有 {hiddenCount} 种未显示"
                : $"+ {hiddenCount} more species not shown";
            GUI.Label(new Rect(contentX, currentY, contentWidth, rowHeight), moreText, _moreStyle);
        }
    }

    private void InitializeStyles(int configuredFontSize, int screenHeight, bool chinese)
    {
        _fontSize = configuredFontSize;
        _screenHeight = screenHeight;
        _chinese = chinese;
        _stylesReady = true;

        float scale = Mathf.Clamp(screenHeight / 1080f, 0.8f, 1.4f);
        int baseSize = Mathf.Max(10, Mathf.RoundToInt(configuredFontSize * scale));

        if (_font != null)
        {
            UnityEngine.Object.Destroy(_font);
            _font = null;
        }

        string[] fontNames = chinese
            ? new[]
            {
                "Microsoft YaHei UI",
                "Microsoft YaHei",
                "DengXian",
                "SimHei",
                "Noto Sans CJK SC",
                "PingFang SC",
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

        _font = Font.CreateDynamicFontFromOSFont(fontNames, baseSize + 8);
        Font? fallbackFont = GUI.skin != null ? GUI.skin.font : null;
        Font? styleFont = _font != null ? _font : fallbackFont;

        _titleStyle = CreateStyle(styleFont, baseSize + 4, FontStyle.Bold, TitleColor, TextAnchor.MiddleLeft);
        _subtitleStyle = CreateStyle(styleFont, Mathf.Max(10, baseSize - 2), FontStyle.Normal, SubtitleColor, TextAnchor.MiddleLeft);
        _progressStyle = CreateStyle(styleFont, Mathf.Max(10, baseSize - 2), FontStyle.Bold, TitleColor, TextAnchor.MiddleRight);
        _collectedStyle = CreateStyle(styleFont, baseSize, FontStyle.Bold, CollectedColor, TextAnchor.MiddleLeft);
        _missingStyle = CreateStyle(styleFont, baseSize, FontStyle.Normal, MissingColor, TextAnchor.MiddleLeft);
        _tagCollectedStyle = CreateStyle(styleFont, Mathf.Max(9, baseSize - 4), FontStyle.Bold, CollectedTagColor, TextAnchor.MiddleRight);
        _tagMissingStyle = CreateStyle(styleFont, Mathf.Max(9, baseSize - 4), FontStyle.Normal, MissingTagColor, TextAnchor.MiddleRight);
        _moreStyle = CreateStyle(styleFont, Mathf.Max(10, baseSize - 2), FontStyle.Italic, SubtitleColor, TextAnchor.MiddleCenter);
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

    private string FormatLure(Reelbug.LureTypes lureType)
    {
        return lureType switch
        {
            Reelbug.LureTypes.Basic => _chinese ? "基础鱼饵" : "Basic lure",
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

    private void DrawSolid(Rect rect, Color color)
    {
        _pixel ??= CreatePixelTexture();
        Color previousColor = GUI.color;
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
