using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using LethalChinese.Config;
using LethalChinese.Localization;

namespace LethalChinese.Compat;

/// <summary>
/// Full 11-node deferred compatibility layer for mrov-TerminalFormatter.
/// IMPORTANT: Must ONLY be installed inside Terminal.Start (never Plugin.Awake),
/// to avoid triggering TerminalUtils static constructor before MrovLib initializes.
/// </summary>
internal static class TerminalFormatterCompat
{
    private const int TerminalWidth = 48;
    private const int StoreNameColumnWidth = 29;
    private const int ColumnSplitSpaces = 2;

    private static bool _attempted;
    private static int _patchedCount;
    private static string? _lastFormattedOutput;

    public static bool WasRecentlyFormatted(string? text)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(_lastFormattedOutput))
            return false;

        if (string.Equals(text, _lastFormattedOutput, StringComparison.Ordinal) ||
            text!.EndsWith(_lastFormattedOutput, StringComparison.Ordinal))
        {
            _lastFormattedOutput = null;
            return true;
        }

        return false;
    }

    private static readonly Dictionary<string, string> HeaderCaptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MOONS CATALOGUE"] = "星球目录",
        ["COMPANY STORE"] = "公司商店",
        ["SCANNER"] = "扫描仪",
        ["BESTIARY"] = "生物图鉴",
        ["STORAGE"] = "仓库",
        ["CONFIRM PURCHASE"] = "确认购买",
        ["CONFIRM ROUTE"] = "确认航线",
        ["ROUTE LOCKED"] = "航线已锁定",
        ["SUCCESS!"] = "操作成功!"
    };

    private static readonly Dictionary<string, string> InlineUiTerms = new(StringComparer.Ordinal)
    {
        ["MOONS CATALOGUE"] = "星球目录",
        ["COMPANY STORE"] = "公司商店",
        ["PREVIEW:"] = "预览:",
        ["SORT:"] = "排序:",
        ["FILTER:"] = "筛选:",
        ["SCANNING SHIP"] = "正在扫描飞船",
        ["SCANNING MOON"] = "正在扫描星球",
        ["ITEMS:"] = "物品数:",
        ["VALUE:"] = "总价值:",
        ["The Company"] = "公司大楼",
        ["Buying at"] = "收购价"
    };

    private static readonly Dictionary<string, string> MoonsHeaderOptionTerms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PRICE"] = "价格",
        ["WEATHER"] = "天气",
        ["DIFFICULTY"] = "难度",
        ["NAME"] = "名称",
        ["NONE"] = "无",
        ["ALL"] = "全部",
        ["RISK"] = "风险",
        ["DEFAULT"] = "默认",
        ["ALPHABETICAL"] = "字母",
        ["FREE"] = "免费",
        ["PAID"] = "付费"
    };

    private static readonly Dictionary<string, string> WeatherTerms = new(StringComparer.Ordinal)
    {
        ["MeteorShower"] = "流星雨",
        ["Meteor Shower"] = "流星雨",
        ["DustClouds"] = "沙尘",
        ["Dust Clouds"] = "沙尘",
        ["Foggy"] = "大雾",
        ["Stormy"] = "雷暴",
        ["Eclipsed"] = "日食",
        ["Rainy"] = "雨天",
        ["Flooded"] = "洪水"
    };

    private static readonly Dictionary<string, string> ShopItemOverrides = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Record player"] = "唱片机",
        ["Cruiser"] = "公司巡航车",
        ["Company Cruiser"] = "公司巡航车",
        ["JackOLantern"] = "杰克南瓜灯",
        ["Plushie pajama man"] = "睡衣毛绒玩偶",
        ["Welcome mat"] = "欢迎地垫",
        ["Hazard suit"] = "防护套装",
        ["Weed killer"] = "除草剂",
        ["Zap gun"] = "电击枪",
        ["Inverse Teleporter"] = "反向传送器",
        ["Loud horn"] = "高音喇叭",
        ["Signal translator"] = "信号翻译器",
        ["Teleporter"] = "传送器"
    };

    private static readonly Dictionary<string, string> WholeLineUiTerms = new(StringComparer.Ordinal)
    {
        ["[ITEMS]"] = "[物品]",
        ["[VEHICLES]"] = "[载具]",
        ["[UNLOCKABLES]"] = "[可解锁]",
        ["[DECORATIONS]"] = "[装饰]",
        ["[SUITS]"] = "[套装]",
        ["Name"] = "名称",
        ["Price"] = "价格",
        ["Owned"] = "持有",
        ["Title"] = "名称",
        ["Things"] = "内容",
        ["Two-handed?"] = "双手?",
        ["Welcome to the Company store."] = "欢迎来到公司商店。",
        ["Use words BUY and INFO on any item."] = "对任意物品使用 BUY 或 INFO。",
        ["Order items in bulk by typing a number."] = "输入数字可批量订购物品。",
        ["Welcome to the exomoons catalogue!"] = "欢迎查看星球目录！",
        ["Use ROUTE to to set the autopilot route."] = "使用 ROUTE 设定自动驾驶航线。",
        ["Use ROUTE to set the autopilot route."] = "使用 ROUTE 设定自动驾驶航线。",
        ["Use INFO to learn about any moon."] = "使用 INFO 查看任意星球资料。",
        ["Welcome to the Bestiary!"] = "欢迎查阅生物图鉴！",
        ["Use INFO after creature name to learn more."] = "在生物名称后输入 INFO 可查看详情。",
        ["NO DATA COLLECTED"] = "暂无收集数据",
        ["Scan creatures to unlock their data."] = "扫描生物以解锁相关资料。",
        ["Welcome to the Storage!"] = "欢迎查看仓库！",
        ["Type item's name to retrieve it."] = "输入物品名称即可取出。",
        ["To store items, use [X] while moving the object."] = "移动物品时按 [X] 可将其收纳进仓库。",
        ["No items stored."] = "仓库中暂无物品。",
        ["Please CONFIRM or DENY the purchase:"] = "请确认 (CONFIRM) 或拒绝 (DENY) 本次购买：",
        ["Thank you for your purchase!"] = "感谢您的购买！",
        ["Your unlockable is now available!"] = "您购买的解锁物品现已可用！",
        ["You cannot afford this purchase!"] = "您的余额不足，无法完成此次购买！",
        ["Please CONFIRM or DENY routing the autopilot:"] = "请确认 (CONFIRM) 或拒绝 (DENY) 自动驾驶航线：",
        ["You're currently headed to:"] = "飞船正前往：",
        ["You cannot currently route to the selected moon."] = "当前无法前往所选星球。"
    };

    private static readonly Dictionary<string, string> KeyValueLabels = new(StringComparer.Ordinal)
    {
        ["ITEM:"] = "物品:",
        ["PRICE:"] = "价格:",
        ["DISCOUNT:"] = "折扣:",
        ["AMOUNT:"] = "数量:",
        ["TOTAL:"] = "总计:",
        ["YOUR CREDITS:"] = "当前余额:",
        ["PLANET:"] = "星球:",
        ["WEATHER:"] = "天气:"
    };

    private static readonly Dictionary<string, string> MoonNameAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["41-Experimentation"] = "实验",
        ["220-Assurance"] = "保障",
        ["56-Vow"] = "誓言",
        ["61-March"] = "三月",
        ["21-Offense"] = "进攻",
        ["20-Adamance"] = "坚毅",
        ["85-Rend"] = "撕裂",
        ["7-Dine"] = "饕餮",
        ["8-Titan"] = "泰坦",
        ["68-Artifice"] = "巧匠",
        ["5-Embrion"] = "胚胎",
        ["71-Gordion"] = "公司大楼",
        ["44-Liquidation"] = "清算",
        ["Experimentation"] = "实验",
        ["Assurance"] = "保障",
        ["Vow"] = "誓言",
        ["March"] = "三月",
        ["Offense"] = "进攻",
        ["Adamance"] = "坚毅",
        ["Rend"] = "撕裂",
        ["Dine"] = "饕餮",
        ["Titan"] = "泰坦",
        ["Artifice"] = "巧匠",
        ["Embrion"] = "胚胎",
        ["Gordion"] = "公司大楼",
        ["Liquidation"] = "清算"
    };

    private static readonly char[] DividerGlyphs = { '═', '║', '╔', '╗', '╚', '╝', '╭', '╮', '╯', '╰', '╢', '╟', '─', '│', '^', '&' };

    private static readonly Regex StoreDiscountSuffixRegex = new(
        @"^(?<name>.+?)\s+(?<discount>\(?-\d+%\)?)$",
        RegexOptions.Compiled);

    private static readonly Regex BuyAfterItemsRegex = new(
        @"^Your items? \((?<count>\d+)\s*x\s*(?<name>.+?)\) (?:is|are) on (?:its|their) way!$",
        RegexOptions.Compiled);

    private static readonly Regex UpperWordRegex = new(
        @"\b[A-Z]{3,}\b",
        RegexOptions.Compiled);

    public static void EnsureInstalled(Harmony harmony)
    {
        if (_attempted || !LethalChineseConfig.EnableModCompat.Value)
            return;

        _attempted = true;

        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.Store", nameof(StorePostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.Moons", nameof(MoonsPostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.Scan", nameof(ScanPostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.Bestiary", nameof(BestiaryPostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.Storage", nameof(StoragePostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.Buy", nameof(BuyPostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.BuyAfter", nameof(BuyAfterPostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.CannotAfford", nameof(CannotAffordPostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.Route", nameof(RoutePostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.RouteAfter", nameof(RouteAfterPostfix));
        TryPatchNodeBuilder(harmony, "TerminalFormatter.Nodes.RouteLocked", nameof(RouteLockedPostfix));

        if (_patchedCount > 0)
            Plugin.Log.LogInfo($"[TerminalFormatterCompat] Installed safely on {_patchedCount} node builder(s).");
    }

    private static void TryPatchNodeBuilder(Harmony harmony, string typeName, string postfixMethodName)
    {
        try
        {
            var targetType = LethalChineseConfig.FindType(typeName);
            if (targetType == null)
                return;

            var method = targetType.GetMethod(
                "GetNodeText",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);

            if (method == null)
                return;

            var postfix = new HarmonyMethod(typeof(TerminalFormatterCompat), postfixMethodName);
            harmony.Patch(method, postfix: postfix);
            _patchedCount++;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[TerminalFormatterCompat] Could not patch {typeName}.GetNodeText: {ex.Message}");
        }
    }

    // ---------------------------------------------------------------- Postfix Entrypoints

    private static void StorePostfix(ref string __result)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(__result))
            return;

        try
        {
            string localized = RewriteStoreText(__result);
            if (!string.Equals(localized, __result, StringComparison.Ordinal))
                __result = ChineseVariantConverter.ApplyVariant(localized);
            _lastFormattedOutput = __result;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[TerminalFormatterCompat] Store format error: {ex.Message}");
        }
    }
    private static void ScanPostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeScanLine);
    private static void BestiaryPostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeBestiaryLine);
    private static void StoragePostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeStorageLine);
    private static void BuyPostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeKeyValueLine);
    private static void BuyAfterPostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeBuyAfterLine, "购买成功!");
    private static void CannotAffordPostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeKeyValueLine);
    private static void RoutePostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeKeyValueLine);
    private static void RouteAfterPostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeRouteAfterLine, "航线设定完成!");
    private static void RouteLockedPostfix(ref string __result) => ApplyRewrite(ref __result, LocalizeKeyValueLine);

    private static void MoonsPostfix(ref string __result)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(__result))
            return;

        try
        {
            string localized = RewriteMoonsText(__result);
            if (!string.Equals(localized, __result, StringComparison.Ordinal))
                __result = ChineseVariantConverter.ApplyVariant(localized);
            _lastFormattedOutput = __result;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[TerminalFormatterCompat] Moons format error: {ex.Message}");
        }
    }

    private delegate string LineRewriter(string line);

    private static void ApplyRewrite(ref string result, LineRewriter rewriter, string? successCaptionOverride = null)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(result))
            return;

        try
        {
            var lines = result.Split('\n');
            bool changed = RedrawHeaderBlocks(lines, successCaptionOverride);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string next = rewriter(line);
                if (!string.Equals(next, line, StringComparison.Ordinal))
                {
                    lines[i] = next;
                    changed = true;
                }
            }

            if (changed)
                result = ChineseVariantConverter.ApplyVariant(string.Join("\n", lines));
            _lastFormattedOutput = result;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[TerminalFormatterCompat] Format error: {ex.Message}");
        }
    }

    // ---------------------------------------------------------------- Header Box Redraw

    private static bool RedrawHeaderBlocks(string[] lines, string? successCaptionOverride = null)
    {
        if (lines.Length < 3)
            return false;

        bool changed = false;
        for (int i = 0; i <= lines.Length - 3; i++)
        {
            if (!TrySplitBoxLine(lines[i], '╔', '╗', requireHorizontalRule: true, out var topIndent, out _, out var topSuffix, out var topCr))
                continue;

            bool isPlain = TrySplitBoxLine(lines[i + 1], '║', '║', requireHorizontalRule: false, out var midIndent, out var rawCaption, out var midSuffix, out var midCr);
            bool isConnected = !isPlain && TrySplitBoxLine(lines[i + 1], '╢', '╟', requireHorizontalRule: false, out midIndent, out rawCaption, out midSuffix, out midCr);
            if (!isPlain && !isConnected)
                continue;

            if (!TrySplitBoxLine(lines[i + 2], '╚', '╝', requireHorizontalRule: true, out var botIndent, out _, out var botSuffix, out var botCr))
                continue;

            string captionKey = rawCaption.Trim();
            if (captionKey.Length == 0)
                continue;

            string localizedCaption;
            if (successCaptionOverride != null && string.Equals(captionKey, "SUCCESS!", StringComparison.OrdinalIgnoreCase))
                localizedCaption = successCaptionOverride;
            else if (!HeaderCaptions.TryGetValue(captionKey, out localizedCaption!))
                localizedCaption = captionKey;

            int captionWidth = DisplayWidth(localizedCaption);
            if (captionWidth <= 0)
                continue;

            string rule = new string('═', captionWidth + 2);
            string newTop = topIndent + "╔" + rule + "╗" + topSuffix + topCr;
            string newMid = midIndent + (isConnected ? "╢ " : "║ ") + localizedCaption + (isConnected ? " ╟" : " ║") + midSuffix + midCr;
            string newBot = botIndent + "╚" + rule + "╝" + botSuffix + botCr;

            if (!string.Equals(newTop, lines[i], StringComparison.Ordinal) ||
                !string.Equals(newMid, lines[i + 1], StringComparison.Ordinal) ||
                !string.Equals(newBot, lines[i + 2], StringComparison.Ordinal))
            {
                lines[i] = newTop;
                lines[i + 1] = newMid;
                lines[i + 2] = newBot;
                changed = true;
            }

            i += 2;
        }

        return changed;
    }

    private static bool TrySplitBoxLine(
        string rawLine,
        char openGlyph,
        char closeGlyph,
        bool requireHorizontalRule,
        out string prefix,
        out string inner,
        out string suffix,
        out string trailingCr)
    {
        prefix = string.Empty;
        inner = string.Empty;
        suffix = string.Empty;
        trailingCr = string.Empty;

        string line = rawLine;
        if (line.Length > 0 && line[line.Length - 1] == '\r')
        {
            trailingCr = "\r";
            line = line.Substring(0, line.Length - 1);
        }

        int openIdx = line.IndexOf(openGlyph);
        if (openIdx < 0) return false;

        int closeIdx = line.IndexOf(closeGlyph, openIdx + 1);
        if (closeIdx <= openIdx + 1) return false;

        string between = line.Substring(openIdx + 1, closeIdx - openIdx - 1);
        if (requireHorizontalRule)
        {
            for (int i = 0; i < between.Length; i++)
            {
                if (between[i] != '═') return false;
            }
        }

        prefix = line.Substring(0, openIdx);
        inner = between;
        suffix = line.Substring(closeIdx + 1);
        return true;
    }

    // ---------------------------------------------------------------- Store (Two-Pass Bilingual: "Original (汉化)")

    private readonly struct StoreRowPlan
    {
        public readonly int LineIndex;
        public readonly int LeadingSpaces;
        public readonly bool Starred;
        public readonly string Bare;
        public readonly string Localized;
        public readonly string? DiscountTag;
        public readonly string Rest;

        public StoreRowPlan(int lineIndex, int leadingSpaces, bool starred, string bare, string localized, string? discountTag, string rest)
        {
            LineIndex = lineIndex;
            LeadingSpaces = leadingSpaces;
            Starred = starred;
            Bare = bare;
            Localized = localized;
            DiscountTag = discountTag;
            Rest = rest;
        }
    }

    private static string RewriteStoreText(string text)
    {
        var lines = text.Split('\n');
        bool changed = RedrawHeaderBlocks(lines);

        var rows = new List<StoreRowPlan>();
        int maxRequiredLeftWidth = StoreNameColumnWidth;
        int maxTrailingWidth = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            string next = ReplaceInlineTerms(line);
            if (!string.Equals(next, line, StringComparison.Ordinal))
            {
                lines[i] = next;
                line = next;
                changed = true;
            }

            string trimmed = line.Trim();
            if (trimmed.Length == 0 || IsDividerLine(trimmed))
                continue;

            if (WholeLineUiTerms.TryGetValue(trimmed, out var ui))
            {
                lines[i] = line.Replace(trimmed, ui);
                changed = true;
                continue;
            }

            if (TryLocalizeColumnHeaderLine(line, priceLabel: "价格", out var headerLine))
            {
                lines[i] = headerLine;
                changed = true;
                continue;
            }

            int leadingSpaces = CountLeadingSpaces(line);
            int colEnd = leadingSpaces + StoreNameColumnWidth;
            if (line.Length < colEnd)
                continue;

            string cellRaw = line.Substring(leadingSpaces, StoreNameColumnWidth);
            string rest = line.Substring(colEnd);
            string cell = cellRaw.Trim();
            if (cell.Length == 0)
                continue;

            bool starred = cell.StartsWith("* ", StringComparison.Ordinal);
            string bare = starred ? cell.Substring(2).Trim() : cell;

            string? discountTag = null;
            var discountMatch = StoreDiscountSuffixRegex.Match(bare);
            if (discountMatch.Success)
            {
                bare = discountMatch.Groups["name"].Value.Trim();
                discountTag = discountMatch.Groups["discount"].Value;
            }

            if (bare.Length == 0 || !TryTranslateName(bare, out var localized))
                continue;

            rows.Add(new StoreRowPlan(i, leadingSpaces, starred, bare, localized, discountTag, rest));

            string bilingual = (starred ? "* " : string.Empty) + $"{bare} ({localized})";
            int needed = DisplayWidth(bilingual) + (discountTag != null ? DisplayWidth(discountTag) + 2 : ColumnSplitSpaces);
            if (needed > maxRequiredLeftWidth)
                maxRequiredLeftWidth = needed;

            int tw = DisplayWidth(rest.TrimEnd());
            if (tw > maxTrailingWidth)
                maxTrailingWidth = tw;
        }

        if (rows.Count == 0)
            return changed ? string.Join("\n", lines) : text;

        int sampleIndent = rows[0].LeadingSpaces;
        int maxAllowedColWidth = Math.Max(StoreNameColumnWidth, TerminalWidth - sampleIndent - maxTrailingWidth);
        int sharedColWidth = Math.Min(maxRequiredLeftWidth, maxAllowedColWidth);

        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            string prefix = row.Starred ? "* " : string.Empty;
            string display = $"{prefix}{row.Bare} ({row.Localized})";
            int discountW = row.DiscountTag != null ? DisplayWidth(row.DiscountTag) : 0;
            int minGap = discountW > 0 ? discountW + 2 : ColumnSplitSpaces;

            if (DisplayWidth(display) + minGap > sharedColWidth)
                display = $"{prefix}{row.Bare}({row.Localized})";

            string formattedCell;
            if (row.DiscountTag != null)
            {
                int targetLeft = sharedColWidth - discountW;
                int leftW = DisplayWidth(display);
                if (leftW > 0 && discountW > 0 && leftW < targetLeft)
                    formattedCell = PadToDisplayWidth(display, targetLeft) + row.DiscountTag;
                else
                    formattedCell = PadToDisplayWidth(display + " " + row.DiscountTag, Math.Max(sharedColWidth, leftW + discountW + 2));
            }
            else
            {
                int targetWidth = Math.Max(sharedColWidth, DisplayWidth(display) + ColumnSplitSpaces);
                formattedCell = PadToDisplayWidth(display, targetWidth);
            }

            string rebuilt = new string(' ', row.LeadingSpaces) + formattedCell + row.Rest;
            if (!string.Equals(rebuilt, lines[row.LineIndex], StringComparison.Ordinal))
            {
                lines[row.LineIndex] = rebuilt;
                changed = true;
            }
        }

        return changed ? string.Join("\n", lines) : text;
    }

    // ---------------------------------------------------------------- Moons

    private readonly struct MoonRowPlan
    {
        public readonly int LineIndex;
        public readonly int Indent;
        public readonly string Display;
        public readonly string Trailing;
        public readonly int OriginalColWidth;

        public MoonRowPlan(int lineIndex, int indent, string display, string trailing, int originalColWidth)
        {
            LineIndex = lineIndex;
            Indent = indent;
            Display = display;
            Trailing = trailing;
            OriginalColWidth = originalColWidth;
        }
    }

    private static string RewriteMoonsText(string text)
    {
        var lines = text.Split('\n');
        bool changed = RedrawHeaderBlocks(lines);

        var moonRows = new List<MoonRowPlan>();
        int maxOriginalColWidth = 0;
        int maxRequiredColWidth = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            string next = ReplaceInlineTerms(line);
            next = LocalizeMoonsHeaderStripOptions(next);
            if (!string.Equals(next, line, StringComparison.Ordinal))
            {
                lines[i] = next;
                line = next;
                changed = true;
            }

            string trimmed = line.Trim();
            if (trimmed.Length == 0 || IsDividerLine(trimmed))
                continue;

            if (WholeLineUiTerms.TryGetValue(trimmed, out var ui))
            {
                lines[i] = line.Replace(trimmed, ui);
                changed = true;
                continue;
            }

            int indent = CountLeadingSpaces(line);
            if (indent >= line.Length)
                continue;

            string body = line.Substring(indent);
            if (!body.StartsWith("* ", StringComparison.Ordinal))
                continue;

            int nextColStart = FindNextColumnStart(body, ColumnSplitSpaces);
            string namePart;
            string trailing;
            int originalColWidth;
            if (nextColStart > 2)
            {
                namePart = body.Substring(0, nextColStart).TrimEnd(' ');
                trailing = body.Substring(nextColStart);
                originalColWidth = nextColStart;
            }
            else
            {
                namePart = body.TrimEnd(' ');
                trailing = string.Empty;
                originalColWidth = namePart.Length;
            }

            string bare = namePart.Substring(2).Trim();
            if (bare.Length == 0)
                continue;

            string display = TryBuildMoonDisplayName(bare, out var localizedMoon) ? localizedMoon : bare;
            string renderedLeft = "* " + display;
            int leftWidth = DisplayWidth(renderedLeft);
            if (leftWidth <= 0)
                continue;

            moonRows.Add(new MoonRowPlan(i, indent, display, trailing, originalColWidth));
            if (originalColWidth > maxOriginalColWidth)
                maxOriginalColWidth = originalColWidth;

            if (trailing.Length > 0)
            {
                int needed = leftWidth + ColumnSplitSpaces;
                if (needed > maxRequiredColWidth)
                    maxRequiredColWidth = needed;
            }
        }

        if (moonRows.Count == 0)
            return changed ? string.Join("\n", lines) : text;

        int maxTrailingWidth = 0;
        int sampleIndent = moonRows[0].Indent;
        for (int r = 0; r < moonRows.Count; r++)
        {
            int tw = DisplayWidth(moonRows[r].Trailing.TrimEnd());
            if (tw > maxTrailingWidth)
                maxTrailingWidth = tw;
        }

        int maxAllowedColWidth = Math.Max(maxOriginalColWidth, TerminalWidth - sampleIndent - maxTrailingWidth);
        int sharedColWidth = Math.Min(Math.Max(maxOriginalColWidth, maxRequiredColWidth), maxAllowedColWidth);

        for (int r = 0; r < moonRows.Count; r++)
        {
            var row = moonRows[r];
            string display = row.Display;
            string left = "* " + display;

            if (row.Trailing.Length > 0)
            {
                int targetWidth = Math.Max(row.OriginalColWidth, sharedColWidth);
                if (DisplayWidth(left) > targetWidth - 1)
                {
                    int bareEnd = display.IndexOf('(');
                    if (bareEnd < 0) bareEnd = display.IndexOf('[');
                    if (bareEnd > 0)
                        left = "* " + display.Substring(0, bareEnd).TrimEnd();
                }

                string rebuilt = new string(' ', row.Indent) + PadToDisplayWidth(left, targetWidth) + row.Trailing;
                if (!string.Equals(rebuilt, lines[row.LineIndex], StringComparison.Ordinal))
                {
                    lines[row.LineIndex] = rebuilt;
                    changed = true;
                }
            }
            else
            {
                string rebuilt = new string(' ', row.Indent) + left;
                if (!string.Equals(rebuilt, lines[row.LineIndex], StringComparison.Ordinal))
                {
                    lines[row.LineIndex] = rebuilt;
                    changed = true;
                }
            }
        }

        return changed ? string.Join("\n", lines) : text;
    }

    private static string LocalizeMoonsHeaderStripOptions(string line)
    {
        int idx = line.IndexOf("预览:", StringComparison.Ordinal);
        if (idx < 0) idx = line.IndexOf("排序:", StringComparison.Ordinal);
        if (idx < 0) idx = line.IndexOf("筛选:", StringComparison.Ordinal);
        if (idx < 0) return line;

        string head = line.Substring(0, idx + 3);
        string tail = line.Substring(idx + 3);
        string localizedTail = UpperWordRegex.Replace(tail, match =>
            MoonsHeaderOptionTerms.TryGetValue(match.Value, out var cn) ? cn : match.Value);
        return string.Equals(localizedTail, tail, StringComparison.Ordinal) ? line : head + localizedTail;
    }

    // ---------------------------------------------------------------- Scan / Bestiary / Storage

    private static string LocalizeScanLine(string line)
    {
        line = ReplaceInlineTerms(line);
        string trimmed = line.Trim();
        if (trimmed.Length == 0 || IsDividerLine(trimmed))
            return line;

        if (TryLocalizeColumnHeaderLine(line, priceLabel: "价值", out var headerLine))
            return headerLine;

        int indent = CountLeadingSpaces(line);
        if (indent >= line.Length) return line;

        string body = line.Substring(indent);
        int nextColStart = FindNextColumnStart(body, ColumnSplitSpaces);
        if (nextColStart <= 0) return line;

        string rawName = body.Substring(0, nextColStart).TrimEnd(' ');
        string rest = body.Substring(nextColStart);
        if (rawName.Length == 0 || !TryTranslateName(rawName, out var localized))
            return line;

        int localizedWidth = DisplayWidth(localized);
        if (localizedWidth <= 0) return line;

        int targetWidth = Math.Max(nextColStart, localizedWidth + ColumnSplitSpaces);
        return new string(' ', indent) + PadToDisplayWidth(localized, targetWidth) + rest;
    }

    private static string LocalizeBestiaryLine(string line)
    {
        string trimmed = line.Trim();
        if (trimmed.Length == 0 || IsDividerLine(trimmed))
            return line;

        if (WholeLineUiTerms.TryGetValue(trimmed, out var ui))
            return line.Replace(trimmed, ui);

        int indent = CountLeadingSpaces(line);
        string body = line.Substring(indent);
        bool starred = body.StartsWith("* ", StringComparison.Ordinal);
        string bare = (starred ? body.Substring(2) : body).Trim();
        if (bare.Length == 0 || bare.IndexOf('<') >= 0 || !TryTranslateName(bare, out var localized))
            return line;

        return new string(' ', indent) + (starred ? "* " : string.Empty) + $"{bare} [{localized}]";
    }

    private static string LocalizeStorageLine(string line)
    {
        string trimmed = line.Trim();
        if (trimmed.Length == 0 || IsDividerLine(trimmed))
            return line;

        if (WholeLineUiTerms.TryGetValue(trimmed, out var ui))
            return line.Replace(trimmed, ui);

        int indent = CountLeadingSpaces(line);
        string body = line.Substring(indent);
        bool starred = body.StartsWith("* ", StringComparison.Ordinal);
        string bare = (starred ? body.Substring(2) : body).Trim();
        if (bare.Length == 0 || !TryTranslateName(bare, out var localized))
            return line;

        return new string(' ', indent) + (starred ? "* " : string.Empty) + localized;
    }

    // ---------------------------------------------------------------- Buy / Route / CannotAfford

    private static string LocalizeBuyAfterLine(string line)
    {
        string trimmed = line.Trim();
        if (trimmed.Length > 0)
        {
            var match = BuyAfterItemsRegex.Match(trimmed);
            if (match.Success)
            {
                string count = match.Groups["count"].Value;
                string rawName = match.Groups["name"].Value.Trim();
                string itemName = TryTranslateName(rawName, out var localized) ? localized : rawName;
                int indent = CountLeadingSpaces(line);
                return new string(' ', indent) + $"您订购的物品（{count} × {itemName}）正在配送途中！";
            }
        }

        return LocalizeKeyValueLine(line);
    }

    private static string LocalizeRouteAfterLine(string line)
    {
        string trimmed = line.Trim();
        if (string.Equals(trimmed, "Thank you for your purchase!", StringComparison.Ordinal))
            return line.Replace(trimmed, "航线设定完成！");

        return LocalizeKeyValueLine(line);
    }

    private static string LocalizeKeyValueLine(string line)
    {
        string trimmed = line.Trim();
        if (trimmed.Length == 0 || IsDividerLine(trimmed))
            return line;

        if (WholeLineUiTerms.TryGetValue(trimmed, out var ui))
            return line.Replace(trimmed, ui);

        int indent = CountLeadingSpaces(line);
        string body = line.Substring(indent);
        int nextColStart = FindNextColumnStart(body, ColumnSplitSpaces);
        if (nextColStart <= 0) return line;

        string keyRaw = body.Substring(0, nextColStart).TrimEnd(' ');
        if (!KeyValueLabels.TryGetValue(keyRaw, out var cnKey))
            return line;

        string value = body.Substring(nextColStart);
        string trimmedValue = value.Trim();

        switch (keyRaw)
        {
            case "ITEM:":
                if (TryTranslateName(trimmedValue, out var cnItem))
                    value = cnItem;
                break;
            case "PLANET:":
                if (TryBuildMoonDisplayName(trimmedValue, out var cnMoon))
                    value = cnMoon;
                break;
            case "WEATHER:":
                value = LocalizeWeatherValue(trimmedValue);
                break;
            case "PRICE:":
                value = value.Replace("after routing)", "航行后余额)");
                break;
            case "TOTAL:":
                value = value.Replace("after purchase)", "购后余额)");
                break;
        }

        int colWidth = Math.Max(nextColStart, DisplayWidth(cnKey) + ColumnSplitSpaces);
        return new string(' ', indent) + PadToDisplayWidth(cnKey, colWidth) + value;
    }

    private static string LocalizeWeatherValue(string value)
    {
        if (string.Equals(value, "Clear", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "Mild", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "None", StringComparison.OrdinalIgnoreCase))
            return "晴朗";

        string result = value;
        foreach (var pair in WeatherTerms)
        {
            if (result.IndexOf(pair.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                result = Regex.Replace(result, Regex.Escape(pair.Key), pair.Value, RegexOptions.IgnoreCase);
        }
        return result;
    }

    // ---------------------------------------------------------------- Shared Helpers

    private static bool TryLocalizeColumnHeaderLine(string line, string priceLabel, out string localized)
    {
        localized = line;
        int nameIdx = line.IndexOf("Name", StringComparison.Ordinal);
        int priceIdx = line.IndexOf("Price", StringComparison.Ordinal);
        if (nameIdx < 0 || priceIdx <= nameIdx) return false;

        int ownedIdx = line.IndexOf("Owned", priceIdx, StringComparison.Ordinal);
        int twoHandedIdx = line.IndexOf("Two-handed?", priceIdx, StringComparison.Ordinal);
        if (ownedIdx < 0 && twoHandedIdx < 0) return false;

        var sb = new StringBuilder();
        sb.Append(line, 0, nameIdx);
        sb.Append("名称");
        PadBuilderToWidth(sb, priceIdx);
        sb.Append(priceLabel);

        if (ownedIdx > priceIdx)
        {
            PadBuilderToWidth(sb, ownedIdx);
            sb.Append("持有");
        }
        else if (twoHandedIdx > priceIdx)
        {
            PadBuilderToWidth(sb, twoHandedIdx);
            sb.Append("双手?");
        }

        localized = sb.ToString();
        return true;
    }

    private static void PadBuilderToWidth(StringBuilder sb, int targetWidth)
    {
        int current = DisplayWidth(sb.ToString());
        if (current >= 0 && current < targetWidth)
            sb.Append(' ', targetWidth - current);
        else
            sb.Append(' ');
    }

    private static bool TryBuildMoonDisplayName(string bare, out string formatted)
    {
        bool chineseOnly = LethalChineseConfig.MoonStyle?.Value == MoonNameStyle.ChineseOnly;

        if (MoonNameAliases.TryGetValue(bare, out var alias))
        {
            formatted = chineseOnly ? alias : $"{bare} ({alias})";
            return true;
        }

        if (LocalizationEngine.TryTranslateFastExact(bare, out var translated))
        {
            formatted = chineseOnly ? translated : $"{bare} ({translated})";
            return true;
        }

        formatted = bare;
        return false;
    }

    private static string ReplaceInlineTerms(string line)
    {
        string result = line;
        foreach (var pair in InlineUiTerms)
        {
            if (result.IndexOf(pair.Key, StringComparison.Ordinal) >= 0)
                result = result.Replace(pair.Key, pair.Value);
        }

        foreach (var pair in WeatherTerms)
        {
            if (result.IndexOf(pair.Key, StringComparison.Ordinal) >= 0)
                result = result.Replace(pair.Key, pair.Value);
        }

        return result;
    }

    private static bool TryTranslateName(string name, out string localized)
    {
        if (ShopItemOverrides.TryGetValue(name, out localized!))
            return true;

        if (MoonNameAliases.TryGetValue(name, out localized!))
            return true;

        if (WholeLineUiTerms.TryGetValue(name, out localized!))
            return true;

        if (LocalizationEngine.TryTranslateFastExact(name, out localized))
            return true;

        if (name.Length > 3 && name.EndsWith("s", StringComparison.Ordinal))
        {
            string singular = name.Substring(0, name.Length - 1);
            if (ShopItemOverrides.TryGetValue(singular, out localized!))
                return true;

            if (LocalizationEngine.TryTranslateFastExact(singular, out localized))
                return true;
        }

        localized = name;
        return false;
    }

    private static bool IsDividerLine(string trimmed)
    {
        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (Array.IndexOf(DividerGlyphs, c) >= 0)
                return true;
            if (c != '-' && c != '=' && c != '_' && c != ' ')
                return false;
        }
        return true;
    }

    private static int CountLeadingSpaces(string s)
    {
        int i = 0;
        while (i < s.Length && s[i] == ' ') i++;
        return i;
    }

    private static int FindNextColumnStart(string s, int minSpaces)
    {
        int run = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == ' ')
            {
                run++;
            }
            else
            {
                if (run >= minSpaces) return i;
                run = 0;
            }
        }
        return -1;
    }

    public static int DisplayWidth(string s)
    {
        if (string.IsNullOrEmpty(s))
            return 0;

        int width = 0;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '<' && i + 1 < s.Length && (char.IsLetter(s[i + 1]) || s[i + 1] == '/' || s[i + 1] == '#'))
            {
                int end = s.IndexOf('>', i + 1);
                if (end >= 0)
                {
                    i = end;
                    continue;
                }
            }
            if (c == '\r' || c == '\n' || c == '\t') return -1;
            if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
            {
                width += 2;
                i++;
                continue;
            }
            width += IsWideChar(c) ? 2 : 1;
        }
        return width;
    }

    public static string PadToDisplayWidth(string s, int targetWidth)
    {
        int current = DisplayWidth(s);
        if (current < 0 || current >= targetWidth)
            return s;
        return s + new string(' ', targetWidth - current);
    }

    private static bool IsWideChar(char c)
    {
        if (c < 0x1100) return false;
        return c <= 0x115F
            || (c >= 0x2E80 && c <= 0x303E)
            || (c >= 0x3041 && c <= 0x33FF)
            || (c >= 0x3400 && c <= 0x4DBF)
            || (c >= 0x4E00 && c <= 0x9FFF)
            || (c >= 0xA000 && c <= 0xA4CF)
            || (c >= 0xAC00 && c <= 0xD7A3)
            || (c >= 0xF900 && c <= 0xFAFF)
            || (c >= 0xFE30 && c <= 0xFE6F)
            || (c >= 0xFF00 && c <= 0xFF60)
            || (c >= 0xFFE0 && c <= 0xFFE6);
    }
}
