using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace LethalChinese.Localization;

/// <summary>
/// Pure C# zero-Unity-dependency rewriter for InteractiveTerminalAPI BoxedScreen &amp; BoxedOutputScreen
/// layouts (used by Lategame Upgrades store, contracts, credit conversion, and trading apps).
/// Merges wrapped English paragraphs before translating, then re-wraps and pads using exact
/// East Asian monospace display width so right-hand box borders (" │") stay pixel-aligned.
/// </summary>
internal static class InteractiveTerminalTranslator
{
    private const int UpgradeNameColWidth = 18;
    private static readonly TimeSpan RxTimeout = TimeSpan.FromMilliseconds(50);

    // UpgradeCursorElement line inside body:
    // Handles both 2-space and 4-space indentation plus nested <mark=...><color=#FFFFFFFF>  <color=#666666> tags
    private static readonly Regex UpgradeDotRowRegex = new(
        @"^(?<prefix>(?:>\s|\s+)(?:(?:<mark=[^>\r\n]{1,32}>|<color=[^>\r\n]{1,32}>|\s)*))(?<name>[^<●○\r\n]+?)(?<pad>\s+)(?<dots>[●○]+)(?<rest>.*)$",
        RegexOptions.Compiled, RxTimeout);

    // Cursor menu highlight line: "> <mark=...><color=...>  <color=...>ItemText</color></mark>" or "    <color=...>ItemText</color>"
    private static readonly Regex CursorRowRegex = new(
        @"^(?<lead>>\s|\s{2,})(?<open>(?:(?:<mark=[^>\r\n]{1,32}>|<color=[^>\r\n]{1,32}>|\s)*))(?<inner>.*?)(?<close>(?:</color>)*(?:</mark>)?)$",
        RegexOptions.Compiled, RxTimeout);

    // Counter line from ConvertPlayerCreditApplication: "  <0> Amount of credits to convert   $0"
    private static readonly Regex CounterRowRegex = new(
        @"^(?<counter><\d+>\s+)(?<label>.+?)(?<tail>\s+(?:\$\d+|\d+\s*PCs?))$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RxTimeout);

    private static readonly Regex PageFooterRegex = new(
        @"^(?<pad>\s*)Page\s+(?<cur>\d+)\s*/\s*(?<tot>\d+)(?<tail>\s*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RxTimeout);

    private static readonly Regex SaleTagRegex = new(
        @"\((\d+)%\s*OFF\)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RxTimeout);

    private static readonly Regex PriceAndSaleSuffixRegex = new(
        @"^(?<name>.+?)(?<gap>\s{2,})(?<tail>(?:<color=[^>\r\n]{1,32}>)?(?:(?:\$\d+|\d+\$)(?:/\d+\s*PC)?|\d+\s*PC|Maxed!)(?:</color>)?(?:\s*\(\d+%\s*OFF\))?)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RxTimeout);

    /// <summary>
    /// Rewrites an InteractiveTerminalAPI rendered screen string into CJK-aligned localized text.
    /// Returns original string unchanged if input is not an InteractiveTerminalAPI box screen.
    /// </summary>
    public static string Rewrite(string? raw)
    {
        if (string.IsNullOrEmpty(raw) || raw!.IndexOf('╭') < 0 || raw.IndexOf('╢') < 0)
            return raw ?? string.Empty;

        string normalized = raw.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');

        // Locate header triplet:
        //   line h-1: " ╔═══╗"
        //   line h  : "╭╢ Title ╟───╮"
        //   line h+1: "│╚═══╝   │"
        int headerMid = -1;
        for (int i = 1; i < lines.Length - 1; i++)
        {
            if (lines[i].StartsWith("╭╢ ", StringComparison.Ordinal) &&
                lines[i].IndexOf(" ╟", StringComparison.Ordinal) > 3 &&
                lines[i].EndsWith("╮", StringComparison.Ordinal))
            {
                headerMid = i;
                break;
            }
        }

        if (headerMid < 1)
            return raw;

        int boxWidth = Math.Max(32, DisplayWidthUtil.DisplayWidth(lines[headerMid]));
        int innerWidth = boxWidth - 4; // "│ " + inner + " │"

        int titleEnd = lines[headerMid].IndexOf(" ╟", StringComparison.Ordinal);
        string rawTitle = lines[headerMid].Substring(3, titleEnd - 3).Trim();
        // Idempotency guard: if title is already CJK, this boxed screen was already localized
        // (checking title rather than whole body preserves translation when a player has a CJK nickname).
        if (ContainsCjk(rawTitle))
            return raw;
        string locTitle = TranslateTitle(rawTitle);

        // Locate body end: either "╰───╯" (BoxedScreen) or "│   ╔═══╗   │" + "╰───╢ Output ╟───╯" (BoxedOutputScreen)
        int bodyStart = headerMid + 2;
        int bodyEnd = lines.Length;
        int outputMid = -1;
        int plainBottom = -1;

        for (int i = bodyStart; i < lines.Length; i++)
        {
            string l = lines[i];
            if (l.StartsWith("╰", StringComparison.Ordinal) && l.EndsWith("╯", StringComparison.Ordinal))
            {
                if (l.IndexOf('╢') > 0 && l.IndexOf('╟') > l.IndexOf('╢'))
                {
                    outputMid = i;
                    bodyEnd = Math.Max(bodyStart, i - 1); // exclude "│  ╔═══╗  │"
                }
                else
                {
                    plainBottom = i;
                    bodyEnd = i;
                }
                break;
            }
        }

        if (outputMid < 0 && plainBottom < 0)
            return raw;

        var sb = new StringBuilder(raw.Length + 128);

        // Preserve any leading blank lines before top border
        for (int i = 0; i < headerMid - 1; i++)
            sb.Append(lines[i]).Append('\n');

        // 1. Rebuild title box using CJK display width
        AppendTitleBox(sb, locTitle, boxWidth);

        // 2. Extract raw body inner lines
        var bodyLines = new List<string>(Math.Max(0, bodyEnd - bodyStart));
        for (int i = bodyStart; i < bodyEnd; i++)
        {
            string l = lines[i];
            if (l.StartsWith("│ ", StringComparison.Ordinal) && l.EndsWith(" │", StringComparison.Ordinal) && l.Length >= 4)
                bodyLines.Add(l.Substring(2, l.Length - 4));
            else if (l.StartsWith("│", StringComparison.Ordinal) && l.EndsWith("│", StringComparison.Ordinal) && l.Length >= 2)
                bodyLines.Add(l.Substring(1, l.Length - 2).Trim());
            else
                bodyLines.Add(l);
        }

        // 3. Translate body (merging wrapped prose paragraphs, keeping menu/upgrade/bullet rows crisp)
        var outBodyLines = TranslateBodyLines(bodyLines, innerWidth);
        for (int i = 0; i < outBodyLines.Count; i++)
        {
            string padded = DisplayWidthUtil.PadRightDisplayWidth(outBodyLines[i], innerWidth);
            sb.Append("│ ").Append(padded).Append(" │\n");
        }

        // 4. Rebuild bottom border (plain or BoxedOutputScreen)
        int afterBox;
        if (outputMid >= 0)
        {
            int oStart = lines[outputMid].IndexOf('╢');
            int oEnd = lines[outputMid].IndexOf('╟', oStart + 1);
            string rawOut = lines[outputMid].Substring(oStart + 1, oEnd - oStart - 1).Trim();
            string locOut = TranslateInlineFragment(rawOut);
            AppendOutputBoxBottom(sb, locOut, boxWidth);
            afterBox = Math.Min(lines.Length, outputMid + 2); // skip "   ╚═══╝"
        }
        else
        {
            sb.Append('╰').Append('─', Math.Max(0, boxWidth - 2)).Append("╯\n");
            afterBox = plainBottom + 1;
        }

        // 5. Trailing footer lines (e.g., "Page 1/4")
        for (int i = afterBox; i < lines.Length; i++)
        {
            string l = lines[i];
            var pm = PageFooterRegex.Match(l);
            if (pm.Success)
                sb.Append(pm.Groups["pad"].Value)
                  .Append(ChineseVariantConverter.ApplyVariant($"第 {pm.Groups["cur"].Value}/{pm.Groups["tot"].Value} 页"))
                  .Append(pm.Groups["tail"].Value);
            else
                sb.Append(l);

            if (i < lines.Length - 1)
                sb.Append('\n');
        }

        return ChineseVariantConverter.ApplyVariant(sb.ToString());
    }

    private static void AppendTitleBox(StringBuilder sb, string title, int boxWidth)
    {
        int titleW = DisplayWidthUtil.DisplayWidth(title);
        int maxTitleW = Math.Max(4, boxWidth - 6);
        if (titleW > maxTitleW)
        {
            title = TruncateToDisplayWidth(title, maxTitleW);
            titleW = DisplayWidthUtil.DisplayWidth(title);
        }

        int ruleLen = titleW + 2;
        int rightDashes = Math.Max(0, boxWidth - titleW - 6);

        sb.Append(" ╔").Append('═', ruleLen).Append("╗\n");
        sb.Append("╭╢ ").Append(title).Append(" ╟").Append('─', rightDashes).Append("╮\n");
        sb.Append("│╚").Append('═', ruleLen).Append('╝').Append(' ', rightDashes).Append("│\n");
    }

    private static void AppendOutputBoxBottom(StringBuilder sb, string output, int boxWidth)
    {
        int outW = DisplayWidthUtil.DisplayWidth(output);
        int maxOutW = Math.Max(4, boxWidth - 8);
        if (outW > maxOutW)
        {
            output = TruncateToDisplayWidth(output, maxOutW);
            outW = DisplayWidthUtil.DisplayWidth(output);
        }

        int innerBoxW = outW + 4; // "╔═...═╗" or "╢ ... ╟"
        int remain = Math.Max(2, boxWidth - 2 - innerBoxW);
        int leftPad = remain / 2;
        int rightPad = remain - leftPad;

        sb.Append('│').Append(' ', leftPad).Append('╔').Append('═', outW + 2).Append('╗').Append(' ', rightPad).Append("│\n");
        sb.Append('╰').Append('─', leftPad).Append("╢ ").Append(output).Append(" ╟").Append('─', rightPad).Append("╯\n");
        sb.Append(' ').Append(' ', leftPad).Append('╚').Append('═', outW + 2).Append("╝\n");
    }

    private static List<string> TranslateBodyLines(List<string> rawLines, int innerWidth)
    {
        var output = new List<string>(rawLines.Count + 4);
        var paraBuf = new StringBuilder();

        void FlushPara()
        {
            if (paraBuf.Length == 0)
                return;
            string merged = paraBuf.ToString().Trim();
            paraBuf.Clear();
            string translated = TranslateParagraph(merged);
            var wrapped = DisplayWidthUtil.WrapToDisplayWidth(translated, innerWidth);
            output.AddRange(wrapped);
        }

        for (int i = 0; i < rawLines.Count; i++)
        {
            string line = rawLines[i].TrimEnd(' ');
            string trimmed = line.Trim();

            if (trimmed.Length == 0)
            {
                FlushPara();
                output.Add(string.Empty);
                continue;
            }

            // 1. Upgrade store row (with ●/○ level dots)
            if (line.IndexOf('●') >= 0 || line.IndexOf('○') >= 0)
            {
                FlushPara();
                string row = TranslateUpgradeRow(line, innerWidth);
                output.AddRange(DisplayWidthUtil.WrapToDisplayWidth(row, innerWidth));
                continue;
            }

            // 2. Cursor menu row ("> ..." or "  ..." that is a menu option / price row)
            if (line.StartsWith("> ", StringComparison.Ordinal) ||
                (line.StartsWith("  ", StringComparison.Ordinal) && LooksLikeMenuOption(line)))
            {
                FlushPara();
                string row = TranslateCursorRow(line, innerWidth);
                output.AddRange(DisplayWidthUtil.WrapToDisplayWidth(row, innerWidth));
                continue;
            }

            // 3. Structured line starts that begin a new block (LVL, - bullet, $price:, Discovered items:, >COMMAND)
            bool startsNewBlock =
                trimmed.StartsWith("LVL ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("- ", StringComparison.Ordinal) ||
                trimmed.StartsWith(">", StringComparison.Ordinal) ||
                trimmed.StartsWith("Discovered items:", StringComparison.OrdinalIgnoreCase) ||
                (trimmed[0] == '$' && trimmed.IndexOf(':') > 0);

            if (startsNewBlock)
                FlushPara();
            else if (paraBuf.Length > 0)
            {
                // If paraBuf is already a complete standalone "- ..." or "LVL ..." line (e.g. the last
                // bullet right before a lore paragraph with no blank separator), flush it before starting
                // the following prose block so neither line gets merged and missed.
                string existing = paraBuf.ToString().Trim();
                if ((existing.StartsWith("- ", StringComparison.Ordinal) ||
                     existing.StartsWith("LVL ", StringComparison.OrdinalIgnoreCase)) &&
                    (LategameUpgradesTranslator.TryLookupScoped(existing, out _) ||
                     LategameUpgradesTranslator.TryTranslateDynamicLine(existing, out _)))
                {
                    FlushPara();
                }
            }

            if (paraBuf.Length > 0)
                paraBuf.Append(' ');
            paraBuf.Append(trimmed);
        }

        FlushPara();
        return output;
    }

    private static bool LooksLikeMenuOption(string line)
    {
        if (line.IndexOf("<mark=", StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        string inner = line.Substring(2).Trim();
        if (inner.Length == 0)
            return false;

        // Counter rows ("<0> Amount of ...")
        if (inner[0] == '<' && inner.Length > 3 && char.IsDigit(inner[1]))
            return true;

        // Price suffix ("Beekeeper     500$" or "Maxed!")
        if (PriceAndSaleSuffixRegex.IsMatch(inner))
            return true;

        // Known menu item labels or upgrade/moon/contract names
        string bare = StripOuterRichTags(inner, out _, out _).Trim();
        if (LategameUpgradesTranslator.TryLookupScoped(bare, out _))
            return true;

        if (bare is "Back" or "Leave" or "Confirm" or "Abort" or "Cancel" or "Shared Upgrades" or "Individual Upgrades" or
            "Contract Info" or "Pick a Contract" or "Current Contract" or "Random Moon" or "Specified Moon" or
            "Cancel Current Contract" or "Purchase with Company Credits" or "Purchase with Player Credits" or
            "Refund Upgrade Level" or "Refund Upgrade Level for Company Credits" or "Refund Upgrade Level for Player Credits" or
            "Give 1 Player Credit" or "Give 5 Player Credits" or "Give All Player Credits" or
            "Convert Credits to Player Credits (PCs)" or "Convert Player Credits (PCs) to Credits" or
            "Data" or "Exterminator" or "Extraction" or "Exorcism" or "Defusal")
            return true;

        // Moon names inside PickSpecifiedMoonContract
        if (!string.Equals(LocalizationEngine.FormatMoonName(bare), bare, StringComparison.Ordinal))
            return true;

        return false;
    }

    private static string TranslateUpgradeRow(string line, int innerWidth)
    {
        var m = UpgradeDotRowRegex.Match(line);
        if (!m.Success)
            return TranslateCursorRow(line, innerWidth);

        string prefix = m.Groups["prefix"].Value;
        string rawName = m.Groups["name"].Value.Trim();
        string dots = m.Groups["dots"].Value;
        string rest = TranslatePriceTail(m.Groups["rest"].Value);

        string cnName = LategameUpgradesTranslator.TranslateUpgradeName(rawName);
        int nameW = DisplayWidthUtil.DisplayWidth(cnName);
        int padCount = Math.Max(1, UpgradeNameColWidth - nameW);

        // Keep total width within innerWidth if possible
        string built = prefix + cnName + new string(' ', padCount) + dots + rest;
        if (DisplayWidthUtil.DisplayWidth(built) > innerWidth && padCount > 1)
        {
            int excess = DisplayWidthUtil.DisplayWidth(built) - innerWidth;
            int shrink = Math.Min(padCount - 1, excess);
            built = prefix + cnName + new string(' ', padCount - shrink) + dots + rest;
        }
        return built;
    }

    private static string TranslateCursorRow(string line, int innerWidth)
    {
        var cm = CursorRowRegex.Match(line);
        if (!cm.Success)
            return TranslateInlineFragment(line);

        string lead = cm.Groups["lead"].Value;
        string open = cm.Groups["open"].Value;
        string inner = cm.Groups["inner"].Value.Trim();
        string close = cm.Groups["close"].Value;

        // 1. Counter row ("<0> Amount of credits to convert   $0")
        var cnt = CounterRowRegex.Match(inner);
        if (cnt.Success)
        {
            string labelCn = TranslateInlineFragment(cnt.Groups["label"].Value.Trim());
            return lead + open + cnt.Groups["counter"].Value + labelCn + cnt.Groups["tail"].Value + close;
        }

        // 2. One-time upgrade row without level dots ("Malware Broadcast   500$" or "Lethal Deals   Maxed!")
        var pm = PriceAndSaleSuffixRegex.Match(inner);
        if (pm.Success)
        {
            string rawName = pm.Groups["name"].Value.Trim();
            string cnName = LategameUpgradesTranslator.TranslateUpgradeName(rawName);
            string tail = TranslatePriceTail(pm.Groups["tail"].Value);
            int padCount = Math.Max(2, UpgradeNameColWidth - DisplayWidthUtil.DisplayWidth(cnName));
            string built = lead + open + cnName + new string(' ', padCount) + tail + close;
            if (DisplayWidthUtil.DisplayWidth(built) > innerWidth && padCount > 1)
            {
                int shrink = Math.Min(padCount - 1, DisplayWidthUtil.DisplayWidth(built) - innerWidth);
                built = lead + open + cnName + new string(' ', padCount - shrink) + tail + close;
            }
            return built;
        }

        // 3. Regular cursor label
        string loc = TranslateInlineFragment(inner);
        return lead + open + loc + close;
    }

    private static string TranslatePriceTail(string tail)
    {
        if (string.IsNullOrEmpty(tail))
            return tail;

        string s = tail;
        if (s.IndexOf("Maxed!", StringComparison.OrdinalIgnoreCase) >= 0)
            s = Regex.Replace(s, "Maxed!", "已满级", RegexOptions.IgnoreCase, RxTimeout);
        if (s.IndexOf("OFF)", StringComparison.OrdinalIgnoreCase) >= 0)
            s = SaleTagRegex.Replace(s, m => $"(立减{m.Groups[1].Value}%)");
        return s;
    }

    private static string TranslateTitle(string rawTitle)
    {
        if (string.IsNullOrEmpty(rawTitle))
            return rawTitle;

        // Current contract title format: "Data - 41 Experimentation"
        int dashIdx = rawTitle.IndexOf(" - ", StringComparison.Ordinal);
        if (dashIdx > 0 && dashIdx < rawTitle.Length - 3)
        {
            string left = rawTitle.Substring(0, dashIdx).Trim();
            string right = rawTitle.Substring(dashIdx + 3).Trim();
            string leftCn = TranslateInlineFragment(left);
            string rightCn = LocalizationEngine.FormatMoonName(right);
            return $"{leftCn} - {rightCn}";
        }

        return TranslateInlineFragment(rawTitle);
    }

    private static string TranslateParagraph(string text)
    {
        if (string.IsNullOrEmpty(text) || !LocalizationEngine.ContainsAsciiLetter(text))
            return text;

        if (LategameUpgradesTranslator.TryLookupScoped(text, out var scoped))
            return scoped;

        if (LategameUpgradesTranslator.TryTranslateDynamicLine(text, out var dyn))
            return dyn;

        string generic = LocalizationEngine.Translate(text);
        if (!string.Equals(generic, text, StringComparison.Ordinal))
            return generic;

        return text;
    }

    private static string TranslateInlineFragment(string text)
    {
        if (string.IsNullOrEmpty(text) || !LocalizationEngine.ContainsAsciiLetter(text))
            return text;

        if (LategameUpgradesTranslator.TryLookupScoped(text, out var scoped))
            return scoped;

        if (LategameUpgradesTranslator.TryTranslateDynamicLine(text, out var dyn))
            return dyn;

        string moon = LocalizationEngine.FormatMoonName(text);
        if (!string.Equals(moon, text, StringComparison.Ordinal))
            return moon;

        return LocalizationEngine.Translate(text);
    }

    private static string StripOuterRichTags(string input, out string open, out string close)
    {
        open = string.Empty;
        close = string.Empty;
        int start = 0;
        while (start < input.Length && input[start] == '<')
        {
            int end = input.IndexOf('>', start);
            if (end < 0) break;
            start = end + 1;
        }
        int stop = input.Length;
        while (stop > start && input[stop - 1] == '>')
        {
            int lt = input.LastIndexOf('<', stop - 1);
            if (lt < start) break;
            stop = lt;
        }
        open = input.Substring(0, start);
        close = input.Substring(stop);
        return input.Substring(start, stop - start);
    }

    private static bool ContainsCjk(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c >= 0x4E00 && c <= 0x9FFF)
                return true;
        }
        return false;
    }

    private static string TruncateToDisplayWidth(string text, int maxWidth)
    {
        var sb = new StringBuilder(text.Length);
        int w = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '<' && DisplayWidthUtil.TryMatchRichTextTag(text, i, out int gt))
            {
                sb.Append(text, i, gt - i + 1);
                i = gt;
                continue;
            }
            int cw = DisplayWidthUtil.CharWidth(c);
            if (w + cw > maxWidth)
                break;
            sb.Append(c);
            w += cw;
        }
        return sb.ToString();
    }
}
