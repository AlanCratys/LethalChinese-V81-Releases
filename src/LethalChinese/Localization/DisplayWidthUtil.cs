using System;
using System.Collections.Generic;
using System.Text;

namespace LethalChinese.Localization;

/// <summary>
/// Shared East Asian monospace display-width and TMP rich-text tag helpers.
/// Zero Unity dependency so both runtime and LocaleSmoke unit tests share exact metrics.
/// </summary>
internal static class DisplayWidthUtil
{
    public static int CharWidth(char c)
    {
        if (c == '\r' || c == '\n')
            return 0;

        if ((c >= 0x1100 && c <= 0x115F) ||
            (c >= 0x2E80 && c <= 0xA4CF) ||
            (c >= 0xAC00 && c <= 0xD7A3) ||
            (c >= 0xF900 && c <= 0xFAFF) ||
            (c >= 0xFE10 && c <= 0xFE19) ||
            (c >= 0xFE30 && c <= 0xFE6F) ||
            (c >= 0xFF00 && c <= 0xFF60) ||
            (c >= 0xFFE0 && c <= 0xFFE6))
            return 2;

        return 1;
    }

    /// <summary>
    /// Returns true if <paramref name="text"/> at <paramref name="ltIndex"/> starts a real TMP
    /// rich-text tag (e.g. &lt;color=...&gt;, &lt;/color&gt;, &lt;mark=...&gt;, &lt;b&gt;, &lt;br&gt;),
    /// and false for literal bracketed text such as InteractiveTerminalAPI counters (&lt;0&gt;).
    /// </summary>
    public static bool TryMatchRichTextTag(string text, int ltIndex, out int gtIndex)
    {
        gtIndex = -1;
        if (ltIndex < 0 || ltIndex + 2 >= text.Length || text[ltIndex] != '<')
            return false;

        char next = text[ltIndex + 1];
        if (!((next >= 'a' && next <= 'z') || (next >= 'A' && next <= 'Z') || next == '/' || next == '#'))
            return false;

        int maxEnd = Math.Min(text.Length - 1, ltIndex + 48);
        for (int i = ltIndex + 2; i <= maxEnd; i++)
        {
            char c = text[i];
            if (c == '>')
            {
                gtIndex = i;
                return true;
            }
            if (c == '<' || c == '\r' || c == '\n')
                return false;
        }
        return false;
    }

    /// <summary>
    /// Computes visible monospace cell width, ignoring TMP rich-text tags (&lt;...&gt;).
    /// </summary>
    public static int DisplayWidth(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        int width = 0;
        for (int i = 0; i < text!.Length; i++)
        {
            char c = text[i];
            if (c == '<' && TryMatchRichTextTag(text, i, out int gt))
            {
                i = gt;
                continue;
            }
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                width += 2;
                i++;
                continue;
            }
            width += CharWidth(c);
        }
        return width;
    }

    public static string PadRightDisplayWidth(string text, int targetWidth)
    {
        int w = DisplayWidth(text);
        if (w >= targetWidth)
            return text;
        return text + new string(' ', targetWidth - w);
    }

    /// <summary>
    /// Wraps text (possibly containing TMP rich-text tags) into lines whose visible
    /// monospace display width does not exceed <paramref name="maxWidth"/>.
    /// Breaks cleanly on ASCII word boundaries or between CJK characters, and re-opens
    /// active rich-text tags across wrapped lines.
    /// </summary>
    public static List<string> WrapToDisplayWidth(string text, int maxWidth)
    {
        var result = new List<string>();
        if (maxWidth < 4) maxWidth = 4;
        if (string.IsNullOrEmpty(text))
        {
            result.Add(string.Empty);
            return result;
        }

        string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var rawLines = normalized.Split('\n');
        for (int li = 0; li < rawLines.Length; li++)
        {
            WrapSingleLine(rawLines[li], maxWidth, result);
        }
        return result;
    }

    private static void WrapSingleLine(string line, int maxWidth, List<string> output)
    {
        if (line.Length == 0)
        {
            output.Add(string.Empty);
            return;
        }

        if (DisplayWidth(line) <= maxWidth)
        {
            output.Add(line);
            return;
        }

        var openTags = new List<string>();
        var cur = new StringBuilder(line.Length);
        int curWidth = 0;
        int lastBreakCharIdx = -1;

        int i = 0;
        while (i < line.Length)
        {
            char c = line[i];

            // Copy rich-text tag atomically with zero width
            if (c == '<' && TryMatchRichTextTag(line, i, out int end))
            {
                string tag = line.Substring(i, end - i + 1);
                cur.Append(tag);
                TrackTag(openTags, tag);
                i = end + 1;
                continue;
            }

            int cw = CharWidth(c);

            // If adding this char overflows maxWidth, flush line
            if (curWidth + cw > maxWidth && curWidth > 0)
            {
                if (c == ' ')
                {
                    // Drop the space at the wrap boundary
                    FlushLine(cur, openTags, output);
                    cur.Clear();
                    AppendOpenTags(cur, openTags);
                    curWidth = 0;
                    lastBreakCharIdx = -1;
                    i++;
                    continue;
                }

                if (lastBreakCharIdx > 0 && cw == 1 && !IsCjkPunctuation(c))
                {
                    // Rewind to last whitespace break for ASCII words
                    string full = cur.ToString();
                    string head = full.Substring(0, lastBreakCharIdx).TrimEnd(' ');
                    string tail = full.Substring(lastBreakCharIdx).TrimStart(' ');

                    var headOpen = ComputeOpenTags(head);
                    output.Add(head + BuildCloseTags(headOpen));

                    cur.Clear();
                    AppendOpenTags(cur, headOpen);
                    cur.Append(tail);
                    curWidth = DisplayWidth(tail);
                    lastBreakCharIdx = -1;

                    if (curWidth + cw > maxWidth && curWidth > 0)
                    {
                        FlushLine(cur, openTags, output);
                        cur.Clear();
                        AppendOpenTags(cur, openTags);
                        curWidth = 0;
                    }
                }
                else
                {
                    FlushLine(cur, openTags, output);
                    cur.Clear();
                    AppendOpenTags(cur, openTags);
                    curWidth = 0;
                    lastBreakCharIdx = -1;
                }
            }

            if (c == ' ')
            {
                lastBreakCharIdx = cur.Length;
            }

            cur.Append(c);
            curWidth += cw;

            // CJK character or CJK punctuation is a natural break opportunity after it
            if (cw == 2)
            {
                lastBreakCharIdx = cur.Length;
            }

            i++;
        }

        if (cur.Length > 0 || output.Count == 0)
            output.Add(cur.ToString());
    }

    private static void FlushLine(StringBuilder cur, List<string> openTags, List<string> output)
    {
        string s = cur.ToString().TrimEnd(' ');
        if (openTags.Count > 0)
            s += BuildCloseTags(openTags);
        output.Add(s);
    }

    private static void TrackTag(List<string> openTags, string tag)
    {
        if (tag.Length < 3) return;
        if (tag[1] == '/')
        {
            string name = ExtractTagName(tag, 2);
            for (int k = openTags.Count - 1; k >= 0; k--)
            {
                if (string.Equals(ExtractTagName(openTags[k], 1), name, StringComparison.OrdinalIgnoreCase))
                {
                    openTags.RemoveAt(k);
                    break;
                }
            }
        }
        else if (!tag.EndsWith("/>", StringComparison.Ordinal) &&
                 !tag.Equals("<br>", StringComparison.OrdinalIgnoreCase))
        {
            openTags.Add(tag);
        }
    }

    private static List<string> ComputeOpenTags(string s)
    {
        var tags = new List<string>();
        int idx = 0;
        while (idx < s.Length)
        {
            int lt = s.IndexOf('<', idx);
            if (lt < 0) break;
            if (TryMatchRichTextTag(s, lt, out int gt))
            {
                TrackTag(tags, s.Substring(lt, gt - lt + 1));
                idx = gt + 1;
            }
            else
            {
                idx = lt + 1;
            }
        }
        return tags;
    }

    private static void AppendOpenTags(StringBuilder sb, List<string> openTags)
    {
        for (int i = 0; i < openTags.Count; i++)
            sb.Append(openTags[i]);
    }

    private static string BuildCloseTags(List<string> openTags)
    {
        if (openTags.Count == 0) return string.Empty;
        var sb = new StringBuilder(openTags.Count * 10);
        for (int i = openTags.Count - 1; i >= 0; i--)
        {
            string name = ExtractTagName(openTags[i], 1);
            if (name.Length > 0)
                sb.Append("</").Append(name).Append('>');
        }
        return sb.ToString();
    }

    private static string ExtractTagName(string tag, int start)
    {
        int end = start;
        while (end < tag.Length && tag[end] != '>' && tag[end] != '=' && tag[end] != ' ')
            end++;
        return tag.Substring(start, end - start);
    }

    private static bool IsCjkPunctuation(char c) =>
        c is '，' or '。' or '！' or '？' or '：' or '；' or '、' or '）' or '】' or '》' or '”' or '’';
}
