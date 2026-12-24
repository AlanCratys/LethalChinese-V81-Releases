using System;
using System.Text;

namespace LethalChinese.Localization;

/// <summary>
/// Structured parser/formatter for LethalConfig's ModConfigController.GetDescription output:
///   <b>{ConfigKey}</b>\n\n{Description (possibly multi-line)}\n\n<b>*auto-generated / restart*</b>\n\nDefault: {Val}(\nMin: ...\nMax: ...)
/// Translates header and multi-line description body independently so whole-block matches work cleanly.
/// </summary>
internal static class LethalConfigTextFormatter
{
    private const string AutoGenNotice = "<b>*This config entry was automatically generated and may require a restart*</b>";
    private const string RestartNotice = "<b>*REQUIRES RESTART*</b>";
    private const string DefaultMarker = "\n\nDefault: ";

    public static string FormatConfigInfo(string raw, Action<string>? onObserveDescriptionLine = null)
    {
        if (string.IsNullOrEmpty(raw))
            return raw;

        string normalized = raw.IndexOf('\r') >= 0
            ? raw.Replace("\r\n", "\n").Replace('\r', '\n')
            : raw;

        // 1. Split off trailing "\n\nDefault: ..." footer if present
        string mainPart = normalized;
        string? defaultFooter = null;
        int defaultIdx = normalized.LastIndexOf(DefaultMarker, StringComparison.Ordinal);
        if (defaultIdx >= 0)
        {
            mainPart = normalized.Substring(0, defaultIdx);
            string rawDefault = normalized.Substring(defaultIdx + DefaultMarker.Length);
            defaultFooter = "\n\n默认值：" + FormatDefaultValueBlock(rawDefault);
        }

        // 2. Extract trailing notice tags (auto-generated / requires restart)
        string? suffixNotice = null;
        if (TryStripTrailingNotice(ref mainPart, AutoGenNotice, "<b>此项由配置自动生成，修改后可能需要重启游戏。</b>", out var n1))
            suffixNotice = n1;
        else if (TryStripTrailingNotice(ref mainPart, RestartNotice, "<b>修改后需重启游戏。</b>", out var n2))
            suffixNotice = n2;

        // Also handle inline notices if any non-standard controller places them mid-text
        mainPart = mainPart
            .Replace(AutoGenNotice, "<b>此项由配置自动生成，修改后可能需要重启游戏。</b>")
            .Replace(RestartNotice, "<b>修改后需重启游戏。</b>");

        // 3. Extract leading bold header "<b>{Key}</b>\n\n" so the multi-line description body can hit whole-block exact translations!
        string? headerPart = null;
        string bodyPart = mainPart;
        if (mainPart.StartsWith("<b>", StringComparison.Ordinal))
        {
            int closeBold = mainPart.IndexOf("</b>", 3, StringComparison.Ordinal);
            if (closeBold > 3)
            {
                int afterBold = closeBold + 4;
                if (afterBold == mainPart.Length)
                {
                    headerPart = TranslateBoldHeader(mainPart.Substring(3, closeBold - 3));
                    bodyPart = string.Empty;
                }
                else if (afterBold + 2 <= mainPart.Length &&
                         mainPart[afterBold] == '\n' && mainPart[afterBold + 1] == '\n')
                {
                    headerPart = TranslateBoldHeader(mainPart.Substring(3, closeBold - 3));
                    bodyPart = mainPart.Substring(afterBold + 2);
                }
                else if (afterBold + 1 <= mainPart.Length && mainPart[afterBold] == '\n')
                {
                    headerPart = TranslateBoldHeader(mainPart.Substring(3, closeBold - 3));
                    bodyPart = mainPart.Substring(afterBold + 1);
                }
            }
        }

        string translatedBody = string.Empty;
        if (!string.IsNullOrEmpty(bodyPart))
        {
            if (onObserveDescriptionLine != null)
            {
                foreach (string line in bodyPart.Split('\n'))
                    onObserveDescriptionLine(line);
            }

            // Whole-block lookup first (handles multi-line LethalConfig descriptions cleanly),
            // falling back to standard Translate() line-by-line + dynamic rules.
            translatedBody = LocalizationEngine.TryTranslateWholeBlock(bodyPart, out var whole)
                ? whole
                : LocalizationEngine.Translate(bodyPart);
        }

        var sb = new StringBuilder(raw.Length + 64);
        if (headerPart != null)
        {
            sb.Append(headerPart);
            if (!string.IsNullOrEmpty(translatedBody))
            {
                sb.Append("\n\n");
                sb.Append(translatedBody);
            }
        }
        else
        {
            sb.Append(translatedBody);
        }

        if (suffixNotice != null)
        {
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append(suffixNotice);
        }

        if (defaultFooter != null)
            sb.Append(defaultFooter);

        return ChineseVariantConverter.ApplyVariant(sb.ToString());
    }

    private static string TranslateBoldHeader(string innerKey)
    {
        string tr = LocalizationEngine.Translate(innerKey);
        if (string.Equals(tr, innerKey, StringComparison.Ordinal) &&
            ModLocaleRegistry.IsEmergencyDiceActive &&
            EmergencyDiceTranslator.TryTranslateConfigLabel(innerKey, out var edCfg))
        {
            tr = edCfg;
        }
        return "<b>" + tr + "</b>";
    }

    private static bool TryStripTrailingNotice(ref string text, string needle, string localized, out string? notice)
    {
        notice = null;
        string trimmedEnd = text.TrimEnd();
        if (!trimmedEnd.EndsWith(needle, StringComparison.Ordinal))
            return false;

        text = trimmedEnd.Substring(0, trimmedEnd.Length - needle.Length).TrimEnd('\n', ' ');
        notice = localized;
        return true;
    }

    private static string FormatDefaultValueBlock(string val)
    {
        string s = val
            .Replace("\nMin: ", "\n最小值：")
            .Replace("\nMax: ", "\n最大值：");

        int nl = s.IndexOf('\n');
        if (nl < 0)
        {
            return s switch
            {
                "True" => "开启",
                "False" => "关闭",
                _ => s
            };
        }

        string head = s.Substring(0, nl);
        string tail = s.Substring(nl);
        head = head switch
        {
            "True" => "开启",
            "False" => "关闭",
            _ => head
        };
        return head + tail;
    }
}
