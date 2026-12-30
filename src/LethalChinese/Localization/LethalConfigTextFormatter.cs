using System;
using System.Text;
using System.Text.RegularExpressions;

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
    private static readonly TimeSpan RxTimeout = TimeSpan.FromMilliseconds(40);

    // Compact template matchers for large auto-generated community configs (zero global hot-path cost)
    private static readonly Regex ShipColorsMatRegex = new(
        @"^Change (color|alpha) of material,\s*(.+?)\s+as part of object\s+(.+?)(?:\s+in\s+(.+))?$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex UnlockOnStartRegex = new(
        @"^How many (.+?) to unlock on new save\.$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex StarlancerEscapeRegex = new(
        @"^Chance for (.+?) to go into or out of the facility\.\s*Set to -1 to use the value from the chosen preset\.$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex SurfacedCurveRegex = new(
        @"^Curve weights for (.+?) when spawning (inside|outside) using (Interior|Moon) weights\.$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex SurfacedCostRegex = new(
        @"^Cost for (.+?) in the shop\.$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex TubeRemovalRegex = new(
        @"^Deletes the (.+?)(\.\s*CAUTION:\s*THIS MAY CAUSE CONFLICTS WITH OTHER MODS)?$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex WeatherEnableRegex = new(
        @"^Enable or disable (.+?) weather\.?$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex SolarFlareChanceRegex = new(
        @"^Chance of (.+?) (malfunctioning|reactivating|opening/closing by themselves|exploding|triggering) during Solar Flare\.(.*)$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex WeatherSectionRegex = new(
        @"^(Modded Weather|Vanilla Weather|WeatherTweaks Weather|Weather):\s*(.+)$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex LllEnableConfigRegex = new(
        @"^Enable This To Utilise Any Of The Configuration Options For '(.+?)'$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex WeatherTransitionRegex = new(
        @"^Semicolon-separated list of weather-to-weather weights - if previous day was (.+?), next day should have weights:$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex InteriorTitleOverrideRegex = new(
        @"^Override name for (.+?) interior \(leave blank to use default\)$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex UniversalRadarSpritesRegex = new(
        @"^Adds new radar sprites for (.+?), showing buildings, obstacles, catwalks, and more \(will replace any vanilla radar objects\)\.$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex UniversalRadarColorRegex = new(
        @"^The colour of the radar sprites on (.+?)\.$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex ChameleonMoonAssignRegex = new(
        @"^A list of moons for which to assign ""(.+?)"" (caves|windows), with their respective weights\.",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex ScrapEaterWeightRegex = new(
        @"^The spawn chance weight (.+?) will spawn\?! \(scrap eater\)$",
        RegexOptions.IgnoreCase, RxTimeout);
    private static readonly Regex Vector3RotationDefaultRegex = new(
        @"^Comma separated Vector3 rotation\nvanilla default = '(.+?)'$",
        RegexOptions.IgnoreCase, RxTimeout);

    public static string FormatConfigInfo(string raw, Action<string>? onObserveUntranslated = null)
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
            defaultFooter = ChineseVariantConverter.ApplyVariant("\n\n默认值：" + FormatDefaultValueBlock(rawDefault));
        }

        // 2. Extract trailing notice tags (auto-generated / requires restart)
        string? suffixNotice = null;
        if (TryStripTrailingNotice(ref mainPart, AutoGenNotice, ChineseVariantConverter.ApplyVariant("<b>此项由配置自动生成，修改后可能需要重启游戏。</b>"), out var n1))
            suffixNotice = n1;
        else if (TryStripTrailingNotice(ref mainPart, RestartNotice, ChineseVariantConverter.ApplyVariant("<b>修改后需重启游戏。</b>"), out var n2))
            suffixNotice = n2;

        // Also handle inline notices if any non-standard controller places them mid-text
        mainPart = mainPart
            .Replace(AutoGenNotice, ChineseVariantConverter.ApplyVariant("<b>此项由配置自动生成，修改后可能需要重启游戏。</b>"))
            .Replace(RestartNotice, ChineseVariantConverter.ApplyVariant("<b>修改后需重启游戏。</b>"));

        // 3. Extract leading bold header "<b>{Key}</b>\n\n" so the multi-line description body can hit whole-block exact translations!
        string? headerPart = null;
        string bodyPart = mainPart;
        if (mainPart.StartsWith("<b>", StringComparison.Ordinal))
        {
            int closeBold = mainPart.IndexOf("</b>", 3, StringComparison.Ordinal);
            if (closeBold > 3)
            {
                string rawHeader = mainPart.Substring(3, closeBold - 3);
                int afterBold = closeBold + 4;
                if (afterBold == mainPart.Length)
                {
                    headerPart = TranslateBoldHeader(rawHeader, onObserveUntranslated);
                    bodyPart = string.Empty;
                }
                else if (afterBold + 2 <= mainPart.Length &&
                         mainPart[afterBold] == '\n' && mainPart[afterBold + 1] == '\n')
                {
                    headerPart = TranslateBoldHeader(rawHeader, onObserveUntranslated);
                    bodyPart = mainPart.Substring(afterBold + 2);
                }
                else if (afterBold + 1 <= mainPart.Length && mainPart[afterBold] == '\n')
                {
                    headerPart = TranslateBoldHeader(rawHeader, onObserveUntranslated);
                    bodyPart = mainPart.Substring(afterBold + 1);
                }
            }
        }

        string translatedBody = string.Empty;
        if (!string.IsNullOrEmpty(bodyPart))
        {
            // Whole-block lookup -> paragraph (\n\n) lookup -> compact generated-config templates -> line-by-line Translate().
            // Observe missing keys ONLY AFTER whole-block / paragraph / template translation fails so already-translated
            // multi-line config descriptions are never falsely reported as missing!
            if (LocalizationEngine.TryTranslateWholeBlock(bodyPart, out var whole))
            {
                translatedBody = whole;
            }
            else if (TryTranslateConfigTemplate(bodyPart, out var templated))
            {
                translatedBody = ChineseVariantConverter.ApplyVariant(templated);
            }
            else if (TryTranslateParagraphs(bodyPart, out var paraTranslated, onObserveUntranslated))
            {
                translatedBody = paraTranslated;
            }
            else
            {
                translatedBody = LocalizationEngine.Translate(bodyPart);
                if (onObserveUntranslated != null && string.Equals(translatedBody, bodyPart, StringComparison.Ordinal))
                    onObserveUntranslated(bodyPart);
            }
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

        return sb.ToString();
    }

    private static bool TryTranslateParagraphs(string bodyPart, out string translated, Action<string>? onObserveUntranslated)
    {
        translated = bodyPart;
        if (bodyPart.IndexOf("\n\n", StringComparison.Ordinal) < 0)
            return false;

        string[] paragraphs = bodyPart.Split(new[] { "\n\n" }, StringSplitOptions.None);
        bool anyChanged = false;
        for (int i = 0; i < paragraphs.Length; i++)
        {
            string p = paragraphs[i];
            if (string.IsNullOrWhiteSpace(p) || !LocalizationEngine.ContainsAsciiLetter(p))
                continue;

            if (LocalizationEngine.TryTranslateWholeBlock(p, out var pWhole))
            {
                paragraphs[i] = pWhole;
                anyChanged = true;
            }
            else if (TryTranslateConfigTemplate(p, out var pTpl))
            {
                paragraphs[i] = ChineseVariantConverter.ApplyVariant(pTpl);
                anyChanged = true;
            }
            else
            {
                string pLine = LocalizationEngine.Translate(p);
                if (!string.Equals(pLine, p, StringComparison.Ordinal))
                {
                    paragraphs[i] = pLine;
                    anyChanged = true;
                }
                else
                {
                    onObserveUntranslated?.Invoke(p);
                }
            }
        }

        if (!anyChanged)
            return false;

        translated = string.Join("\n\n", paragraphs);
        return true;
    }

    private static string TranslateBoldHeader(string innerKey, Action<string>? onObserveUntranslated = null)
    {
        string tr = LocalizationEngine.Translate(innerKey);
        if (string.Equals(tr, innerKey, StringComparison.Ordinal))
        {
            if (TryTranslateWeatherSectionHeader(innerKey, out var wSec))
                tr = wSec;
            else if (ModLocaleRegistry.IsEmergencyDiceActive &&
                     EmergencyDiceTranslator.TryTranslateConfigLabel(innerKey, out var edCfg))
                tr = edCfg;
            else
                onObserveUntranslated?.Invoke(innerKey);
        }
        return "<b>" + tr + "</b>";
    }

    internal static bool TryTranslateWeatherSectionHeader(string raw, out string translated)
    {
        translated = raw;
        if ((!ModLocaleRegistry.IsModpackCompatEnabled && !ModLocaleRegistry.IsWeatherModActive) || string.IsNullOrEmpty(raw))
            return false;

        var m = WeatherSectionRegex.Match(raw.Trim());
        if (!m.Success)
            return false;

        string prefix = m.Groups[1].Value.ToLowerInvariant() switch
        {
            "modded weather" => "模组天气",
            "vanilla weather" => "原版天气",
            "weathertweaks weather" => "天气调整",
            _ => "天气"
        };
        string weatherCn = DynamicTranslator.TranslateWeatherExpression(m.Groups[2].Value.Trim());
        translated = ChineseVariantConverter.ApplyVariant($"{prefix}：{weatherCn}");
        return true;
    }

    internal static bool TryTranslateConfigTemplate(string raw, out string translated)
    {
        translated = raw;
        string trimmed = raw.Trim();
        if (trimmed.Length < 12)
            return false;

        // Matty_Fixes Vector3 default hint is part of common base-mod support
        var mv = Vector3RotationDefaultRegex.Match(trimmed);
        if (mv.Success)
        {
            translated = $"以逗号分隔的三维旋转角度（Vector3）\n原版默认值 = '{mv.Groups[1].Value}'";
            return true;
        }

        // LethalLevelLoader & WeatherRegistry templates activate automatically when detected OR when EnableModpackCompat is on
        if (ModLocaleRegistry.IsLllOrWesleyActive || ModLocaleRegistry.IsModpackCompatEnabled)
        {
            var mLll = LllEnableConfigRegex.Match(trimmed);
            if (mLll.Success)
            {
                string target = TranslateEntityToken(mLll.Groups[1].Value.Trim());
                translated = $"开启此项以启用「{target}」的全部自定义配置选项。";
                return true;
            }
        }

        if (ModLocaleRegistry.IsWeatherModActive || ModLocaleRegistry.IsModpackCompatEnabled)
        {
            var mWe = WeatherEnableRegex.Match(trimmed);
            if (mWe.Success)
            {
                string weather = DynamicTranslator.TranslateWeatherExpression(mWe.Groups[1].Value.Trim());
                translated = $"启用或禁用「{weather}」天气。";
                return true;
            }

            var mSf = SolarFlareChanceRegex.Match(trimmed);
            if (mSf.Success)
            {
                string target = TranslateEntityToken(mSf.Groups[1].Value.Trim());
                string action = mSf.Groups[2].Value.ToLowerInvariant() switch
                {
                    "malfunctioning" => "发生故障",
                    "reactivating" => "重新激活",
                    "opening/closing by themselves" => "自行开关",
                    "exploding" => "爆炸",
                    _ => "触发异常"
                };
                translated = $"太阳耀斑期间「{target}」{action}的概率（0.1 = 10%，0.5 = 50%，1.0 = 100%）。";
                return true;
            }

            var mWt = WeatherTransitionRegex.Match(trimmed);
            if (mWt.Success)
            {
                string prevWeather = DynamicTranslator.TranslateWeatherExpression(mWt.Groups[1].Value.Trim());
                translated = $"以分号分隔的天气转移权重——若前一天为「{prevWeather}」，次日各天气权重如下：";
                return true;
            }
        }

        // Remaining generated-config templates belong to extended modpacks
        if (!ModLocaleRegistry.IsModpackCompatEnabled)
            return false;

        var m = ShipColorsMatRegex.Match(trimmed);
        if (m.Success)
        {
            string prop = m.Groups[1].Value.Equals("alpha", StringComparison.OrdinalIgnoreCase) ? "透明度" : "颜色";
            string mat = m.Groups[2].Value.Trim();
            string obj = m.Groups[3].Value.Trim();
            string parent = m.Groups[4].Success ? $"（位于 {m.Groups[4].Value.Trim()}）" : string.Empty;
            translated = $"修改对象 {obj}{parent}材质 {mat} 的{prop}。";
            return true;
        }

        m = UnlockOnStartRegex.Match(trimmed);
        if (m.Success)
        {
            string item = TranslateEntityToken(m.Groups[1].Value.Trim());
            translated = $"新存档开始时默认解锁「{item}」的数量。";
            return true;
        }

        m = StarlancerEscapeRegex.Match(trimmed);
        if (m.Success)
        {
            string enemy = TranslateEntityToken(m.Groups[1].Value.Trim());
            translated = $"「{enemy}」进出设施的概率。设为 -1 表示沿用所选预设的数值。";
            return true;
        }

        m = SurfacedCurveRegex.Match(trimmed);
        if (m.Success)
        {
            string target = TranslateEntityToken(m.Groups[1].Value.Trim());
            string loc = m.Groups[2].Value.Equals("inside", StringComparison.OrdinalIgnoreCase) ? "室内" : "室外";
            string src = m.Groups[3].Value.Equals("Interior", StringComparison.OrdinalIgnoreCase) ? "室内建筑" : "星球";
            translated = $"「{target}」使用{src}权重在{loc}生成时的曲线权重。";
            return true;
        }

        m = SurfacedCostRegex.Match(trimmed);
        if (m.Success)
        {
            string item = TranslateEntityToken(m.Groups[1].Value.Trim());
            translated = $"「{item}」在商店中的价格。";
            return true;
        }

        m = TubeRemovalRegex.Match(trimmed);
        if (m.Success)
        {
            string part = m.Groups[1].Value.Trim();
            string warn = m.Groups[2].Success ? "。注意：开启此项可能与其他模组冲突" : string.Empty;
            translated = $"移除飞船上的 {part}{warn}。";
            return true;
        }

        m = InteriorTitleOverrideRegex.Match(trimmed);
        if (m.Success)
        {
            string interior = TranslateEntityToken(m.Groups[1].Value.Trim());
            translated = $"自定义「{interior}」室内地图的标题卡显示名称（留空则使用默认名称）。";
            return true;
        }

        m = UniversalRadarSpritesRegex.Match(trimmed);
        if (m.Success)
        {
            string moon = TranslateEntityToken(m.Groups[1].Value.Trim());
            translated = $"为「{moon}」启用新版雷达贴图（显示建筑、障碍物、栈道等，将替换原版雷达图标）。";
            return true;
        }

        m = UniversalRadarColorRegex.Match(trimmed);
        if (m.Success)
        {
            string moon = TranslateEntityToken(m.Groups[1].Value.Trim());
            translated = $"「{moon}」雷达图标的颜色。";
            return true;
        }

        m = ChameleonMoonAssignRegex.Match(trimmed);
        if (m.Success)
        {
            string theme = m.Groups[1].Value.Trim();
            string kind = m.Groups[2].Value.Equals("caves", StringComparison.OrdinalIgnoreCase) ? "洞穴" : "窗户";
            translated = $"指定分配「{theme}」风格{kind}的星球及对应权重列表（留空则禁用；星球名不区分大小写且支持前缀匹配，填写 ALL 将应用于全部星球）。";
            return true;
        }

        m = ScrapEaterWeightRegex.Match(trimmed);
        if (m.Success)
        {
            string eater = m.Groups[1].Value.Trim();
            translated = $"「{eater}」（食废怪）的生成概率权重。";
            return true;
        }

        return false;
    }

    private static string TranslateEntityToken(string token)
    {
        return LocalizationEngine.TryTranslateFastExact(token, out var exact) ? exact : token;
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
