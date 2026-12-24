using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace LethalChinese.Localization;

/// <summary>
/// Display-layer localization for DrinkableWater-Brutal_Company_Minus (v0.13.22+)
/// and SoftDiamond-BrutalCompanyMinusExtraReborn (v2.3.0+).
/// Strictly local display only: NEVER mutates Net.textUI or MEvent data fields.
/// </summary>
internal static class BrutalCompanyTranslator
{
    private const string EventPrefix = "BCM/";

    private static readonly Regex BrSplitRegex = new(
        @"<br\s*/?>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex ColorWrappedRegex = new(
        @"^(?<open>(?:<color=[^>\r\n]{1,32}>)+)(?<inner>.*?)(?<close>(?:</color>)+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex PanelBulletColoredRegex = new(
        @"^(?<lead>\s*)(?<dash>(?:<color=[^>\r\n]{1,32}>)?-(?:</color>)?)(?<rest>.+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex PanelDifficultyHeaderRegex = new(
        @"^(?<lead>\s*)(?<open><color=[^>\r\n]{1,32}>)?Difficulty(?<colon1>:)?(?<close></color>)?(?<colon2>:)?\s*(?<tier>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex PanelStatLineRegex = new(
        @"^(?<lead>\s*)(?<open><color=[^>\r\n]{1,32}>)?\s*-(?<label>Difficulty|Day|Quota|Ship Scrap|Moon risk|Moon Risk|Weather|Heat|Scrap Value|Scrap Amount|Factory Size|Spawn Chance|Spawn Cap|Bonus enemy hp)\s*:(?<pad>\s*)(?<midClose></color>)?(?<rest>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex PanelEventTypeLineRegex = new(
        @"^(?<lead>\s*)(?<dash>(?:<color=[^>\r\n]{1,32}>)?-(?:</color>)?)(?<open><color=[^>\r\n]{1,32}>)?(?<kind>Insane|VeryBad|Bad|Neutral|Good|VeryGood|Rare|Remove)(?<close></color>)?(?<rest>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    // Chat fee / fine notifications (ShipmentFees & AntiBounty)
    private static readonly Regex DueBalanceRegex = new(
        @"^(?<open><color=[^>\r\n]{1,32}>)?New Due balance:(?<close></color>)?\s*(?<val>.+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex LackCreditsFeeRegex = new(
        @"^(?<o1><color=[^>\r\n]{1,32}>)?Since you lack credits to pay the full (?<kind>fee|fine), you will be due\s*(?<c1></color>)?(?<val>(?:<color=[^>\r\n]{1,32}>)?[^<\r\n]+(?:</color>)?)(?<o2><color=[^>\r\n]{1,32}>)?\s*on the next (?<next>shipment|kill)\.(?<c2></color>)?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    // Terminal commands output (MEVENT, MCLEAR, MEVENTS, MPAY, MMOONS, MHELP)
    private static readonly Regex ForcedEventRegex = new(
        @"^(?<name>.+?) will now be forced to occur\.$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex FailedFindEventRegex = new(
        @"^Failed to find (?:event\s+)?(?<name>.+?) in events(?: list)?\.$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex CurrentForcedEventsRegex = new(
        @"^Current forced events = \[(?<list>.*)\]$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex EventCategoryHeaderRegex = new(
        @"^\[(?<kind>Very Good|VeryGood|Good|Neutral|Bad|VeryBad|Very Bad|Insane|Rare|Remove|Special|Beta)\] events:$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex MscanResultRegex = new(
        @"^There are (\d+) items (outside|inside) the ship, totaling a total of (\d+) altogether\.$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex EventMetaExtraRegex = new(
        @"^\[(Aliases|EventEnabled|IsSpecialEvent|IsBetaEvent|WhitelistMode|Always Forced|MoonsToNotSpawnOn|MoonsToSpawnOn|SpeedRunSafe|Seed)\]:\s*(.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex NotACommandRegex = new(
        @"^(?<cmd>\S+) is not a command\.$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex AddedCreditsRegex = new(
        @"^Added (?<amt>-?\d+) credits\.$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex NotInt32Regex = new(
        @"^(?<val>.+?) is not an acceptable value, must be int32\.$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex MoonDumpedRegex = new(
        @"^All moon info about (?<moon>.+?) has been dumped into the console\.$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex EventMetaColorWeightTypeRegex = new(
        @"^\[(ColorHex|Weight|Type)\]:\s*(.+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex EventMetaListRegex = new(
        @"^\[(Descriptions|EventsToRemove|EventsToSpawnWith|ScaleList|MonsterEvents|TransmutationEvent)\]:\s*(.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Regex MhelpRowRegex = new(
        @"^(?<cmd>MHELP|MEVENT|MCLEAR|MEVENTS|MRANDOMWEIGHT|MRANDOM|MPAY|MENEMIES|MITEMS|MMOONS|MSCAN|MHAZARDS)(?<gap>\s*)(?<desc>Provides help information for commands\.|Forces a mEvent to occur for next day\.|Clears the forced event list\.|Displays all events\.|Displays details about your run\.|Adds or subtracts credits\.|Displays all enemies\.|Displays all items\.|Displays all moons\.|Provides a scan of all the items that are not on ship\.?|Displays all HAZARDS\.)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(50));

    private static readonly Dictionary<string, string> MhelpDescriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Provides help information for commands."] = "显示随机事件指令的帮助说明。",
        ["Forces a mEvent to occur for next day."] = "强制指定次日触发某个随机事件。",
        ["Clears the forced event list."] = "清空已强制安排的事件列表。",
        ["Displays all events."] = "列出所有可用随机事件。",
        ["Displays details about your run."] = "显示当前存档局次的随机权重与详情。",
        ["Adds or subtracts credits."] = "增加或扣除公司信用点。",
        ["Displays all enemies."] = "列出所有怪物。",
        ["Displays all items."] = "列出所有物品。",
        ["Displays all moons."] = "列出所有星球。",
        ["Provides a scan of all the items that are not on ship"] = "扫描统计飞船外的所有物品与总价值。",
        ["Provides a scan of all the items that are not on ship."] = "扫描统计飞船外的所有物品与总价值。",
        ["Displays all HAZARDS."] = "列出所有地图陷阱。"
    };

    private static readonly Dictionary<string, string> DifficultyTiers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Easy"] = "简单",
        ["Medium"] = "中等",
        ["Hard"] = "困难",
        ["Very Hard"] = "极难",
        ["Insane"] = "疯狂",
        ["Brutal"] = "残酷",
        ["Impossible"] = "不可能",
        ["Nightmare"] = "噩梦",
        ["Extreme"] = "极限"
    };

    private static readonly Dictionary<string, string> StatLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Difficulty"] = "难度值",
        ["Day"] = "天数",
        ["Quota"] = "配额",
        ["Ship Scrap"] = "船内废料",
        ["Moon risk"] = "星球风险",
        ["Moon Risk"] = "星球风险",
        ["Weather"] = "天气",
        ["Heat"] = "热度",
        ["Scrap Value"] = "废料价值",
        ["Scrap Amount"] = "废料数量",
        ["Factory Size"] = "设施规模",
        ["Spawn Chance"] = "刷怪概率",
        ["Spawn Cap"] = "刷怪上限",
        ["Bonus enemy hp"] = "怪物额外血量"
    };

    private static readonly Dictionary<string, string> EventKinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Insane"] = "疯狂",
        ["VeryBad"] = "极坏",
        ["Very Bad"] = "极坏",
        ["Bad"] = "坏事件",
        ["Neutral"] = "中性",
        ["Good"] = "好事件",
        ["VeryGood"] = "极好",
        ["Very Good"] = "极好",
        ["Rare"] = "稀有",
        ["Remove"] = "移除",
        ["Special"] = "特殊",
        ["Beta"] = "测试"
    };

    public static bool LooksLikeBrutalPanel(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        if (text!.IndexOf("<br>", StringComparison.OrdinalIgnoreCase) < 0 &&
            text.IndexOf("<br/>", StringComparison.OrdinalIgnoreCase) < 0)
            return false;

        return text.IndexOf("Events:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               text.IndexOf("EventType Chances", StringComparison.OrdinalIgnoreCase) >= 0 ||
               text.IndexOf("Difficulty:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               text.IndexOf("Scrap Value:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               text.IndexOf("Bonus enemy hp", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool TryTranslateBrutalBlock(string raw, out string translated)
    {
        translated = raw;
        if (!LooksLikeBrutalPanel(raw))
            return false;

        var parts = BrSplitRegex.Split(raw);
        if (parts.Length <= 1)
            return false;

        bool anyChanged = false;
        var sb = new StringBuilder(raw.Length + 64);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0) sb.Append("<br>");
            string seg = parts[i];
            string next = TranslatePanelSegment(seg);
            if (!string.Equals(next, seg, StringComparison.Ordinal))
                anyChanged = true;
            sb.Append(next);
        }

        if (!anyChanged)
            return false;

        translated = ChineseVariantConverter.ApplyVariant(sb.ToString());
        return true;
    }

    private static string TranslatePanelSegment(string seg)
    {
        if (string.IsNullOrEmpty(seg) || !LocalizationEngine.ContainsAsciiLetter(seg))
            return seg;

        string trimmed = seg.Trim();
        if (trimmed.Length == 0)
            return seg;

        // 1. Standalone section headers (plain or color-wrapped): "Events:", "Other:", "EventType Chances:"
        string plainHeader = StripColorWrapper(trimmed, out var hOpen, out var hClose);
        if (plainHeader.Equals("Events:", StringComparison.OrdinalIgnoreCase))
            return hOpen + "随机事件：" + hClose;
        if (plainHeader.Equals("Other:", StringComparison.OrdinalIgnoreCase))
            return hOpen + "其他倍率：" + hClose;
        if (plainHeader.Equals("EventType Chances:", StringComparison.OrdinalIgnoreCase) ||
            plainHeader.Equals("EventType Chances", StringComparison.OrdinalIgnoreCase))
            return hOpen + "事件类型概率：" + hClose;

        // 2. "Difficulty: <color=#...>Medium</color>" (both BCM & BCMER color layouts)
        var dm = PanelDifficultyHeaderRegex.Match(seg);
        if (dm.Success && (dm.Groups["colon1"].Success || dm.Groups["colon2"].Success))
        {
            string tierPart = TranslateTierText(dm.Groups["tier"].Value.Trim());
            string open = dm.Groups["open"].Value;
            string close = dm.Groups["close"].Value;
            return $"{dm.Groups["lead"].Value}{open}当前难度：{close} {tierPart}".TrimEnd();
        }

        // 3. Stat lines: " -Scrap Value: x1.20", "<color=#...> -Day:   </color><color=#...>+5.0</color>"
        var sm = PanelStatLineRegex.Match(seg);
        if (sm.Success && StatLabels.TryGetValue(sm.Groups["label"].Value, out var cnLabel))
        {
            string rest = sm.Groups["rest"].Value;
            string midClose = sm.Groups["midClose"].Value;
            string open = sm.Groups["open"].Value;
            // Compact padding cleanly when translated to Chinese
            string pad = sm.Groups["pad"].Value.Length > 0 ? " " : "";
            return $"{sm.Groups["lead"].Value}{open} -{cnLabel}：{pad}{midClose}{rest}";
        }

        // 4. EventType Chances rows: " -<color=#FF0000>Bad</color>: 25.0%"
        var em = PanelEventTypeLineRegex.Match(seg);
        if (em.Success && EventKinds.TryGetValue(em.Groups["kind"].Value, out var cnKind))
        {
            string rest = em.Groups["rest"].Value;
            return $"{em.Groups["lead"].Value}{em.Groups["dash"].Value}{em.Groups["open"].Value}{cnKind}{em.Groups["close"].Value}{rest}";
        }

        // 5. Bullet event description row: "-<color=#FF0000>Arachnophobia</color>" or "<color=#00FF00>-</color><color=#FF0000>...</color>"
        var bm = PanelBulletColoredRegex.Match(seg);
        if (bm.Success)
        {
            string rest = bm.Groups["rest"].Value;
            string translatedRest = TranslateColoredEventDescription(rest);
            if (!string.Equals(translatedRest, rest, StringComparison.Ordinal))
                return bm.Groups["lead"].Value + bm.Groups["dash"].Value + translatedRest;
        }

        // 6. Direct event description fallback (without dash)
        string directEvent = TranslateColoredEventDescription(trimmed);
        if (!string.Equals(directEvent, trimmed, StringComparison.Ordinal))
            return directEvent;

        return seg;
    }

    private static string TranslateTierText(string rawTier)
    {
        if (string.IsNullOrEmpty(rawTier))
            return rawTier;

        string inner = StripColorWrapper(rawTier, out var open, out var close);
        if (DifficultyTiers.TryGetValue(inner.Trim(), out var cn))
            return open + cn + close;
        return rawTier;
    }

    public static string TranslateColoredEventDescription(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        string inner = StripColorWrapper(text.Trim(), out var open, out var close);
        if (TryLookupEventDescription(inner, out var cn))
            return open + cn + close;
        return text;
    }

    public static bool TryLookupEventDescription(string rawDesc, out string translated)
    {
        translated = rawDesc;
        if (string.IsNullOrEmpty(rawDesc))
            return false;

        string key = rawDesc.Trim();
        if (LocalizationEngine.TryTranslateFastExact(EventPrefix + key, out var hit))
        {
            translated = hit;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Translates BrutalCompanyMinus system chat announcements (events list & shipment/antibounty fees).
    /// Only called for system chat (empty sender name), never player-typed chat.
    /// </summary>
    public static bool TryTranslateChat(string raw, out string translated)
    {
        translated = raw;
        if (string.IsNullOrEmpty(raw) || !LocalizationEngine.ContainsAsciiLetter(raw))
            return false;

        string trimmed = raw.Trim();

        // "<color=#FFFFFF>Events:</color>"
        string inner = StripColorWrapper(trimmed, out var open, out var close);
        if (open.Length > 0 && inner.Equals("Events:", StringComparison.OrdinalIgnoreCase))
        {
            translated = ChineseVariantConverter.ApplyVariant(open + "随机事件：" + close);
            return true;
        }

        // "<color=#FF0000>Due payment.</color>"
        if (open.Length > 0 && inner.Equals("Due payment.", StringComparison.OrdinalIgnoreCase))
        {
            translated = ChineseVariantConverter.ApplyVariant(open + "欠款扣缴通知。" + close);
            return true;
        }

        // "<color=#FF0000>New Due balance:</color> <color=#800000>120</color>"
        var db = DueBalanceRegex.Match(trimmed);
        if (db.Success)
        {
            translated = ChineseVariantConverter.ApplyVariant(
                $"{db.Groups["open"].Value}最新欠款余额：{db.Groups["close"].Value} {db.Groups["val"].Value}");
            return true;
        }

        // "<color=#FF0000>Since you lack credits to pay the full fee, you will be due </color><color=#800000>120</color><color=#FF0000> on the next shipment.</color>"
        var lc = LackCreditsFeeRegex.Match(trimmed);
        if (lc.Success)
        {
            bool isFine = lc.Groups["kind"].Value.Equals("fine", StringComparison.OrdinalIgnoreCase);
            string kindCn = isFine ? "罚金" : "运费";
            string nextCn = lc.Groups["next"].Value.Equals("kill", StringComparison.OrdinalIgnoreCase)
                ? "下次击杀时补缴。" : "下次空投时补缴。";
            translated = ChineseVariantConverter.ApplyVariant(
                $"{lc.Groups["o1"].Value}由于信用点不足以支付全额{kindCn}，剩余欠款 {lc.Groups["c1"].Value}{lc.Groups["val"].Value}{lc.Groups["o2"].Value} 将于{nextCn}{lc.Groups["c2"].Value}");
            return true;
        }

        // Colored event description broadcast to chat: "<color=#RRGGBB>Event Description</color>"
        if (open.Length > 0 && TryLookupEventDescription(inner, out var evCn))
        {
            translated = open + evCn + close;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Single-line dynamic BrutalCompanyMinus terminal / HUD / WeatherTerminal strings.
    /// </summary>
    public static bool TryTranslateDynamicLine(string trimmed, out string result)
    {
        result = trimmed;
        if (string.IsNullOrEmpty(trimmed) || !LocalizationEngine.ContainsAsciiLetter(trimmed))
            return false;

        if (trimmed.Equals("Format: (xScrapValue, xScrapAmount)", StringComparison.OrdinalIgnoreCase))
        {
            result = ChineseVariantConverter.ApplyVariant("格式：(×废料价值, ×废料数量)");
            return true;
        }

        var mh = MhelpRowRegex.Match(trimmed);
        if (mh.Success && MhelpDescriptions.TryGetValue(mh.Groups["desc"].Value, out var mhCn))
        {
            string cmd = mh.Groups["cmd"].Value;
            string gap = mh.Groups["gap"].Value.Length > 0 ? mh.Groups["gap"].Value : "  ";
            result = ChineseVariantConverter.ApplyVariant($"{cmd}{gap}{mhCn}");
            return true;
        }

        var m = ForcedEventRegex.Match(trimmed);
        if (m.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"已强制安排事件 {m.Groups["name"].Value} 于次日触发。");
            return true;
        }

        m = FailedFindEventRegex.Match(trimmed);
        if (m.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"事件列表中未找到「{m.Groups["name"].Value}」。");
            return true;
        }

        m = CurrentForcedEventsRegex.Match(trimmed);
        if (m.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"当前已强制事件 = [{m.Groups["list"].Value}]");
            return true;
        }

        m = EventCategoryHeaderRegex.Match(trimmed);
        if (m.Success && EventKinds.TryGetValue(m.Groups["kind"].Value, out var kindCn))
        {
            result = ChineseVariantConverter.ApplyVariant($"[{kindCn}] 事件：");
            return true;
        }

        m = NotACommandRegex.Match(trimmed);
        if (m.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"{m.Groups["cmd"].Value} 不是有效指令。");
            return true;
        }

        m = AddedCreditsRegex.Match(trimmed);
        if (m.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"已增减 {m.Groups["amt"].Value} 信用点。");
            return true;
        }

        m = NotInt32Regex.Match(trimmed);
        if (m.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"{m.Groups["val"].Value} 不是有效数值，必须为 32 位整数。");
            return true;
        }

        m = MoonDumpedRegex.Match(trimmed);
        if (m.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"关于 {m.Groups["moon"].Value} 的全部星球信息已输出至控制台。");
            return true;
        }

        m = EventMetaColorWeightTypeRegex.Match(trimmed);
        if (m.Success)
        {
            string tag = m.Groups[1].Value;
            string val = m.Groups[2].Value.Trim();
            string cnTag = tag.ToLowerInvariant() switch
            {
                "colorhex" => "颜色代码",
                "weight" => "权重",
                "type" => "类型",
                _ => tag
            };
            if (tag.Equals("Type", StringComparison.OrdinalIgnoreCase) && EventKinds.TryGetValue(val, out var tv))
                val = tv;
            result = ChineseVariantConverter.ApplyVariant($"[{cnTag}]：{val}");
            return true;
        }

        m = EventMetaListRegex.Match(trimmed);
        if (m.Success)
        {
            string tag = m.Groups[1].Value;
            string val = m.Groups[2].Value;
            string cnTag = tag.ToLowerInvariant() switch
            {
                "descriptions" => "事件描述",
                "eventstoremove" => "互斥移除事件",
                "eventstospawnwith" => "伴生触发事件",
                "scalelist" => "难度缩放列表",
                "monsterevents" => "怪物生成事件",
                "transmutationevent" => "废料转化事件",
                _ => tag
            };
            if (tag.Equals("Descriptions", StringComparison.OrdinalIgnoreCase) && val.Length > 0)
            {
                var descs = val.Split('|');
                for (int i = 0; i < descs.Length; i++)
                {
                    if (TryLookupEventDescription(descs[i], out var dCn))
                        descs[i] = dCn;
                }
                val = string.Join(" | ", descs);
            }
            result = ChineseVariantConverter.ApplyVariant($"[{cnTag}]：{val}");
            return true;
        }

        m = MscanResultRegex.Match(trimmed);
        if (m.Success)
        {
            string where = m.Groups[2].Value.Equals("outside", StringComparison.OrdinalIgnoreCase) ? "船外" : "船内";
            result = ChineseVariantConverter.ApplyVariant($"飞船{where}共有 {m.Groups[1].Value} 件物品，总价值 {m.Groups[3].Value}。");
            return true;
        }

        m = EventMetaExtraRegex.Match(trimmed);
        if (m.Success)
        {
            string tag = m.Groups[1].Value;
            string val = m.Groups[2].Value;
            string cnTag = tag.ToLowerInvariant() switch
            {
                "aliases" => "别名",
                "eventenabled" => "是否启用",
                "isspecialevent" => "特殊事件",
                "isbetaevent" => "测试事件",
                "whitelistmode" => "白名单模式",
                "always forced" => "始终强制触发",
                "moonstonotspawnon" => "禁用星球列表",
                "moonstospawnon" => "限定星球列表",
                "speedrunsafe" => "速通模式安全",
                "seed" => "随机种子",
                _ => tag
            };
            result = ChineseVariantConverter.ApplyVariant($"[{cnTag}]：{val}");
            return true;
        }

        return false;
    }

    private static string StripColorWrapper(string text, out string open, out string close)
    {
        open = string.Empty;
        close = string.Empty;
        if (text.Length < 16 || text[0] != '<')
            return text;

        var m = ColorWrappedRegex.Match(text);
        if (!m.Success)
            return text;

        open = m.Groups["open"].Value;
        close = m.Groups["close"].Value;
        return m.Groups["inner"].Value;
    }
}
