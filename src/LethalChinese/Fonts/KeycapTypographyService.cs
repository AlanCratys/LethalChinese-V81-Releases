using System;
using System.Text.RegularExpressions;
using LethalChinese.Config;
using TMPro;

namespace LethalChinese.Fonts;

/// <summary>
/// Preserves Lethal Company's crisp native pixel/monospace font for keycap tokens
/// ([E], [G], [TAB], [Shift], [左键], etc.) and normalizes spacing around ":" inside HUD
/// control tips and interaction prompts, without mutating Item ScriptableObject data
/// and without injecting fragile &lt;font="..."&gt; tags that TMP cannot resolve for
/// bundle-loaded runtime font assets (e.g. 3270-HUDIngame).
/// </summary>
internal static class KeycapTypographyService
{
    // Matches ASCII or fullwidth brackets around keycap tokens: "[E]", "[ TAB ]", "［左键］", "【E】"
    private static readonly Regex KeycapTokenRegex = new(
        @"[\[［【]([^\]］】\r\n]{1,18})[\]］】]",
        RegexOptions.Compiled);

    // Normalizes wide Chinese colon spacing right before a keycap ("开关门 ： [E]" -> "开关门 : [E]")
    private static readonly Regex ColonBeforeKeycapRegex = new(
        @"\s*[：:]\s*(?=[\[［【])",
        RegexOptions.Compiled);

    public static void ResetCache()
    {
        // Stateless typography formatter; retained for scene-change lifecycle compatibility.
    }

    /// <summary>
    /// Formats a TMP_Text control tip / cursorTip in-place so colons and keycap brackets use
    /// ASCII glyphs rendered directly by the game's native primary font (3270-HUDIngame),
    /// while Chinese text falls back cleanly via fallbackFontAssetTable. Safe and idempotent.
    /// </summary>
    public static void ApplyToTipText(TMP_Text? tmp)
    {
        if (tmp == null || LethalChineseConfig.EnableNativeKeycapTypography?.Value == false)
            return;

        string current = tmp.text;
        if (string.IsNullOrEmpty(current))
            return;

        if (current.IndexOf('[') < 0 && current.IndexOf('［') < 0 && current.IndexOf('【') < 0)
            return;

        string formatted = FormatKeycaps(current);
        tmp.characterSpacing = 0f;

        if (!string.Equals(formatted, current, StringComparison.Ordinal))
            tmp.text = formatted;
    }

    public static string FormatKeycaps(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        if (input.IndexOf('[') < 0 && input.IndexOf('［') < 0 && input.IndexOf('【') < 0)
            return input;

        string normalized = ColonBeforeKeycapRegex.Replace(input, " : ");

        return KeycapTokenRegex.Replace(normalized, match =>
        {
            string inner = match.Groups[1].Value.Trim();
            if (inner.Length == 0 || !LooksLikeKeycap(inner))
                return match.Value;

            // Always use ASCII '[' ']' so the game's primary pixel font renders the brackets
            // and ASCII key names natively, with zero rich-text <font=...> tag leakage risk.
            return $"[{inner}]";
        });
    }

    private static bool LooksLikeKeycap(string inner)
    {
        // Exclude longer Chinese status prompts like "[飞船航行中]", "[双手已满]", "[等待飞船降落]"
        if (IsPureAscii(inner))
        {
            // Short key labels: E, G, Q, TAB, Shift, LMB, RMB, Ctrl, Space, F1, 1-9, R-trigger, Scroll
            if (inner.Length <= 12 && inner.IndexOf(' ') < 0)
                return true;

            if (inner.Equals("Left Mouse", StringComparison.OrdinalIgnoreCase) ||
                inner.Equals("Right Mouse", StringComparison.OrdinalIgnoreCase) ||
                inner.Equals("D-pad up", StringComparison.OrdinalIgnoreCase) ||
                inner.Equals("D-pad down", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        // Known localized short mouse/gamepad keycap tokens
        return inner == "左键" || inner == "右键" || inner == "中键" || inner == "滚轮" ||
               inner == "左鍵" || inner == "右鍵" || inner == "中鍵" || inner == "滾輪" ||
               inner == "左扳机" || inner == "右扳机" || inner == "左扳機" || inner == "右扳機" ||
               inner == "方向键上" || inner == "方向键下" || inner == "方向鍵上" || inner == "方向鍵下";
    }

    private static bool IsPureAscii(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] > 0x7F)
                return false;
        }
        return true;
    }
}
