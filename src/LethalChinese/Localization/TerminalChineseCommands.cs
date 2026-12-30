using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LethalChinese.Localization;

internal readonly struct DynamicTerminalEntry
{
    public readonly string EnglishCommand;
    public readonly string LocalizedName;
    public readonly string PinyinInitials;
    public readonly string NumberTag;

    public DynamicTerminalEntry(string englishCommand, string localizedName, string pinyinInitials, string numberTag = "")
    {
        EnglishCommand = englishCommand;
        LocalizedName = localizedName;
        PinyinInitials = pinyinInitials;
        NumberTag = numberTag;
    }
}

internal sealed class TerminalCommandContext
{
    public bool IsOverrideOptions;
    public IReadOnlyCollection<string>? ExistingKeywords;
    public IReadOnlyList<DynamicTerminalEntry>? DynamicItems;
    public IReadOnlyList<DynamicTerminalEntry>? DynamicMoons;
    public IReadOnlyList<DynamicTerminalEntry>? DynamicCreatures;
}

/// <summary>
/// Pure-logic Chinese &amp; Pinyin-initials terminal command translator.
/// Translates player input into standard vanilla/mod English terminal commands right before
/// Terminal.ParsePlayerSentence runs, keeping 100% of native English commands untouched.
/// </summary>
internal static class TerminalChineseCommands
{
    private static readonly HashSet<string> ProtectedEnglishTokens = new(StringComparer.OrdinalIgnoreCase)
    {
        // Vanilla 1-2 char shortcuts & prefixes
        "c", "d", "y", "n",
        "mo", "st", "sh", "fl", "pr", "wa", "za", "lo", "bo", "sp", "we", "je", "ra", "be", "cr",
        "te", "in", "sw", "pi", "tr", "vi", "sc", "he", "ot", "si", "ex", "as", "vo", "of", "ma",
        "ad", "re", "di", "ti", "ar", "em", "go", "co", "de", "bu", "ro", "ej",
        // Full common English & mod verbs
        "buy", "info", "route", "store", "moons", "help", "other", "scan", "bestiary", "storage",
        "sigurd", "confirm", "deny", "switch", "ping", "flash", "transmit", "view", "eject",
        "lgu", "lategame", "contract", "emotes", "target", "lobby", "roll", "clear", "exit", "quit"
    };

    // Confirm / Deny aliases (safe in overrideOptions confirmation prompts AND normal prompts)
    private static readonly Dictionary<string, string> ConfirmDenyZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["确认"] = "confirm", ["确定"] = "confirm", ["同意"] = "confirm", ["是"] = "confirm",
        ["好的"] = "confirm", ["好"] = "confirm", ["行"] = "confirm", ["是的"] = "confirm", ["对"] = "confirm",
        ["取消"] = "deny", ["拒绝"] = "deny", ["否"] = "deny", ["不"] = "deny", ["算了"] = "deny",
        ["不要"] = "deny", ["不用"] = "deny", ["不行"] = "deny", ["不买"] = "deny", ["不去"] = "deny"
    };

    private static readonly Dictionary<string, string> ConfirmDenyPy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["qr"] = "confirm", ["qd"] = "confirm",
        ["qx"] = "deny", ["jj"] = "deny"
    };

    // Standalone menu & utility commands
    private static readonly Dictionary<string, string> StandaloneZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["商店"] = "store", ["购物"] = "store", ["商城"] = "store", ["看商店"] = "store", ["查看商店"] = "store", ["打开商店"] = "store",
        ["星球"] = "moons", ["航线"] = "moons", ["地图"] = "moons", ["卫星"] = "moons", ["月亮"] = "moons",
        ["查航线"] = "moons", ["看星球"] = "moons", ["查看星球"] = "moons",
        ["帮助"] = "help", ["指令"] = "help", ["菜单"] = "help", ["查指令"] = "help", ["查看指令"] = "help", ["查看帮助"] = "help",
        ["其他"] = "other", ["其它"] = "other",
        ["图鉴"] = "bestiary", ["生物图鉴"] = "bestiary", ["怪物图鉴"] = "bestiary",
        ["仓库"] = "storage", ["储藏"] = "storage", ["储藏室"] = "storage",
        ["西格德"] = "sigurd", ["日志"] = "sigurd", ["西格德日志"] = "sigurd",
        ["扫描"] = "scan",
        ["监控"] = "view monitor", ["监视器"] = "view monitor", ["查看监控"] = "view monitor", ["雷达图"] = "view monitor",
        ["弹射"] = "eject", ["弹出"] = "eject",
        ["卖货"] = "route company", ["去卖货"] = "route company", ["去公司"] = "route company", ["回公司"] = "route company", ["公司卖货"] = "route company",
        // Popular optional mod commands (pass through harmlessly if mod not installed)
        ["升级商店"] = "lgu", ["后期升级"] = "lgu", ["飞船升级"] = "lgu",
        ["契约"] = "contract", ["合同"] = "contract",
        ["动作商店"] = "emotes", ["表情商店"] = "emotes",
        ["猎杀"] = "target", ["猎杀目标"] = "target"
    };

    private static readonly Dictionary<string, string> StandalonePy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sd"] = "store",
        ["xq"] = "moons", ["hx"] = "moons",
        ["bz"] = "help",
        ["qt"] = "other",
        ["tj"] = "bestiary", ["swtj"] = "bestiary",
        ["ck"] = "storage",
        ["xgd"] = "sigurd", ["rz"] = "sigurd",
        ["sm"] = "scan",
        ["jk"] = "view monitor", ["jsq"] = "view monitor",
        ["ts"] = "eject",
        ["sjsd"] = "lgu", ["hqsj"] = "lgu",
        ["qy"] = "contract",
        ["dzsd"] = "emotes",
        ["lsmb"] = "target"
    };

    // Radar / Signal commands that keep their trailing argument verbatim (e.g. player name or message)
    private static readonly Dictionary<string, string> ArgPassZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["切换"] = "switch", ["切视角"] = "switch",
        ["标记"] = "ping", ["呼叫"] = "ping", ["定位"] = "ping",
        ["闪光"] = "flash", ["致盲"] = "flash",
        ["传输"] = "transmit", ["广播"] = "transmit", ["信号"] = "transmit", ["发信号"] = "transmit"
    };

    private static readonly Dictionary<string, string> ArgPassPy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["qh"] = "switch",
        ["bj"] = "ping", ["hj"] = "ping", ["dw"] = "ping",
        ["sg"] = "flash",
        ["cs"] = "transmit", ["gb"] = "transmit", ["xh"] = "transmit"
    };

    // Curated store items, vehicles, ship upgrades, furniture & suits
    private static readonly Dictionary<string, string> ItemZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["对讲机"] = "walkie-talkie",
        ["手电"] = "flashlight", ["手电筒"] = "flashlight", ["普通手电"] = "flashlight",
        ["铲子"] = "shovel", ["铁铲"] = "shovel", ["铁锹"] = "shovel",
        ["开锁器"] = "lockpicker",
        ["强光手电"] = "pro-flashlight", ["强光"] = "pro-flashlight", ["强光手电筒"] = "pro-flashlight",
        ["震爆弹"] = "stun grenade", ["闪光弹"] = "stun grenade",
        ["音响"] = "boombox",
        ["吸入剂"] = "tzp-inhalant", ["tzp吸入剂"] = "tzp-inhalant",
        ["电击枪"] = "zap gun",
        ["喷气背包"] = "jetpack", ["背包"] = "jetpack",
        ["伸缩梯"] = "extension ladder", ["梯子"] = "extension ladder",
        ["雷达信标"] = "radar-booster", ["信标"] = "radar-booster", ["雷达增幅器"] = "radar-booster",
        ["喷漆"] = "spray paint", ["喷漆罐"] = "spray paint",
        ["除草剂"] = "weed killer",
        ["腰包"] = "belt bag", ["工具腰包"] = "belt bag",
        // Vehicles & ship upgrades
        ["公司巡航车"] = "cruiser", ["巡航车"] = "cruiser", ["卡车"] = "cruiser", ["货车"] = "cruiser", ["车"] = "cruiser",
        ["传送器"] = "teleporter",
        ["反向传送器"] = "inverse teleporter", ["逆向传送器"] = "inverse teleporter", ["反传"] = "inverse teleporter", ["逆传"] = "inverse teleporter",
        ["高音喇叭"] = "loud horn", ["喇叭"] = "loud horn",
        ["信号翻译器"] = "signal translator", ["信号发射器"] = "signal translator", ["翻译器"] = "signal translator",
        // Ship furniture & suits
        ["电视"] = "television", ["电视机"] = "television",
        ["马桶"] = "toilet",
        ["淋浴"] = "shower", ["淋浴间"] = "shower",
        ["唱片机"] = "record player",
        ["浪漫桌"] = "romantic table", ["桌子"] = "romantic table",
        ["迪斯科球"] = "disco ball",
        ["暖光灯串"] = "cozy lights", ["灯串"] = "cozy lights",
        ["经典画作"] = "classic painting",
        ["毛绒睡衣"] = "plushie pajama suit",
        ["睡衣"] = "pajama suit", ["睡衣套装"] = "pajama suit",
        ["绿色套装"] = "green suit", ["绿套"] = "green suit",
        ["防护套装"] = "hazard suit", ["防护服"] = "hazard suit",
        ["蜜蜂套装"] = "bee suit", ["蜂衣"] = "bee suit",
        ["兔子套装"] = "bunny suit", ["兔耳装"] = "bunny suit",
        ["紫色套装"] = "purple suit", ["紫套"] = "purple suit",
        ["棕色套装"] = "brown suit", ["棕套"] = "brown suit",
        ["生存套件"] = "survival kit",
        ["金鱼缸"] = "goldfish", ["杰克灯"] = "jack o lantern", ["南瓜灯"] = "jack o lantern",
        ["迎宾垫"] = "welcome mat", ["地毯"] = "welcome mat", ["冰箱"] = "fridge", ["微波炉"] = "microwave", ["沙发"] = "sofa"
    };

    private static readonly Dictionary<string, string> ItemPy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["djj"] = "walkie-talkie",
        ["sdt"] = "flashlight",
        ["cz"] = "shovel",
        ["ksq"] = "lockpicker",
        ["qgsd"] = "pro-flashlight", ["qg"] = "pro-flashlight",
        ["zbd"] = "stun grenade", ["sgd"] = "stun grenade",
        ["yx"] = "boombox",
        ["xrj"] = "tzp-inhalant",
        ["djq"] = "zap gun",
        ["pqbb"] = "jetpack",
        ["sst"] = "extension ladder", ["tz"] = "extension ladder",
        ["ldxb"] = "radar-booster", ["xb"] = "radar-booster",
        ["pq"] = "spray paint",
        ["ccj"] = "weed killer",
        ["yb"] = "belt bag",
        ["gsxhc"] = "cruiser", ["xhc"] = "cruiser",
        ["csq"] = "teleporter",
        ["fxcsq"] = "inverse teleporter", ["fc"] = "inverse teleporter",
        ["gylb"] = "loud horn", ["lb"] = "loud horn",
        ["xhfyq"] = "signal translator", ["fyq"] = "signal translator",
        ["ds"] = "television",
        ["mt"] = "toilet",
        ["lyj"] = "shower",
        ["cpj"] = "record player",
        ["lmz"] = "romantic table",
        ["dskq"] = "disco ball",
        ["ngdc"] = "cozy lights",
        ["jdhz"] = "classic painting",
        ["mrsy"] = "plushie pajama suit",
        ["syz"] = "pajama suit",
        ["lt"] = "green suit",
        ["fhf"] = "hazard suit", ["fhtz"] = "hazard suit",
        ["mftz"] = "bee suit",
        ["tztz"] = "bunny suit",
        ["sctj"] = "survival kit"
    };

    // Curated vanilla moons (full Chinese name + unambiguous Pinyin initials + moon number tags)
    private static readonly Dictionary<string, string> MoonZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["公司"] = "company", ["公司大楼"] = "company", ["戈迪恩"] = "company",
        ["实验"] = "experimentation", ["实验星"] = "experimentation",
        ["保障"] = "assurance", ["保障星"] = "assurance",
        ["誓言"] = "vow", ["誓言星"] = "vow",
        ["进攻"] = "offense", ["进攻星"] = "offense",
        ["三月"] = "march", ["三月星"] = "march",
        ["坚毅"] = "adamance", ["坚毅星"] = "adamance",
        ["撕裂"] = "rend", ["撕裂星"] = "rend",
        ["饕餮"] = "dine", ["饕餮星"] = "dine",
        ["泰坦"] = "titan", ["泰坦星"] = "titan",
        ["巧匠"] = "artifice", ["巧匠星"] = "artifice",
        ["胚胎"] = "embrion", ["胚胎星"] = "embrion",
        ["清算"] = "liquidation", ["清算星"] = "liquidation"
    };

    private static readonly Dictionary<string, string> MoonPy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gs"] = "company", ["gsdl"] = "company",
        ["syx"] = "experimentation", ["shiyan"] = "experimentation",
        ["bzx"] = "assurance",
        ["shiy"] = "vow", ["shiyanx"] = "experimentation",
        ["jg"] = "offense",
        ["sanyue"] = "march",
        ["jy"] = "adamance",
        ["sl"] = "rend",
        ["tq"] = "dine",
        ["tt"] = "titan",
        ["qj"] = "artifice",
        ["pt"] = "embrion",
        ["qs"] = "liquidation"
    };

    // Contextual moon Pinyin (resolved ONLY when an explicit route verb like "去"/"qw"/"route" is present,
    // avoiding collisions with standalone commands like "bz"=help or ambiguous "sy")
    private static readonly Dictionary<string, string> MoonPyWithVerb = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sy"] = "experimentation",
        ["bz"] = "assurance",
        ["71"] = "company",
        ["41"] = "experimentation",
        ["220"] = "assurance",
        ["56"] = "vow",
        ["21"] = "offense",
        ["61"] = "march",
        ["20"] = "adamance",
        ["85"] = "rend",
        ["7"] = "dine",
        ["8"] = "titan",
        ["68"] = "artifice",
        ["5"] = "embrion",
        ["44"] = "liquidation"
    };

    // Curated bestiary creatures (for "信息/详情 <怪物>" or "xx <首字母>")
    private static readonly Dictionary<string, string> CreatureZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["半身鱼"] = "thumper",
        ["小黑"] = "bracken",
        ["抱脸虫"] = "snare flea",
        ["弹簧头"] = "coil-head",
        ["无眼狗"] = "eyeless dog",
        ["森林巨人"] = "forest keeper",
        ["小丑"] = "jester",
        ["老鸟"] = "old bird",
        ["孢子蜥蜴"] = "spore lizard",
        ["鳐鱼"] = "manticoil",
        ["郁金香蛇"] = "tulip snake",
        ["绑架狐"] = "kidnapper fox",
        ["理发师"] = "barber",
        ["巨型啄木鸟"] = "giant sapsucker",
        ["沙虫"] = "earth leviathan",
        ["史莱姆"] = "hygrodere",
        ["小女孩"] = "ghost girl",
        ["囤积虫"] = "hoarding bug",
        ["地堡蜘蛛"] = "bunker spider",
        ["胡桃夹子"] = "nutcracker",
        ["狒狒鹰"] = "baboon hawk",
        ["面具人"] = "masked",
        ["管家"] = "butler",
        ["食人虫"] = "maneater",
        ["电路蜜蜂"] = "circuit bees",
        ["尸花"] = "cadaver"
    };

    private static readonly Dictionary<string, string> CreaturePy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bsy"] = "thumper",
        ["xh"] = "bracken",
        ["blc"] = "snare flea",
        ["tht"] = "coil-head", ["dht"] = "coil-head",
        ["wyg"] = "eyeless dog",
        ["sljr"] = "forest keeper",
        ["xc"] = "jester",
        ["ln"] = "old bird",
        ["bzxy"] = "spore lizard",
        ["yy"] = "manticoil",
        ["yjxs"] = "tulip snake",
        ["bjh"] = "kidnapper fox",
        ["lfs"] = "barber",
        ["jxzmn"] = "giant sapsucker",
        ["slm"] = "hygrodere",
        ["xnh"] = "ghost girl",
        ["tjc"] = "hoarding bug",
        ["dbzz"] = "bunker spider",
        ["htjz"] = "nutcracker",
        ["ffy"] = "baboon hawk",
        ["mjr"] = "masked",
        ["gj"] = "butler",
        ["src"] = "maneater",
        ["dlmf"] = "circuit bees"
    };

    // Full Traditional -> Simplified input normalization derived directly from ChineseVariantConverter
    // so every Traditional moon, item, creature, and command works seamlessly in Terminal!
    private static readonly Dictionary<char, char> TradToSimpChars = BuildTradToSimp();
    private static readonly (string Trad, string Simp)[] TradPhraseToSimp =
    {
        ("選單", "菜单"),
        ("資訊", "信息"),
        ("訊號", "信号"),
        ("預設", "默认"),
        ("設定", "设置"),
        ("檔案", "文件"),
        ("開啟", "打开"),
        ("關閉", "关闭")
    };

    private static readonly HashSet<string> KnownVanillaMoonEnglish = new(MoonZh.Values, StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> KnownVanillaItemEnglish = new(ItemZh.Values, StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> KnownVanillaCreatureEnglish = new(CreatureZh.Values, StringComparer.OrdinalIgnoreCase);

    private static Dictionary<char, char> BuildTradToSimp()
    {
        var map = new Dictionary<char, char>(1600);
        foreach (var kv in ChineseVariantConverter.SimplifiedToTraditionalMap)
        {
            if (kv.Key != kv.Value && !map.ContainsKey(kv.Value))
                map[kv.Value] = kv.Key;
        }

        // Explicit 1-to-many Traditional -> Simplified overrides commonly typed in terminal commands
        const string extraTrad = "臺檯裡餘後於櫃複牆誌髮乾幹錶麵鬆摺採佈佔捲製菸準穀鬥鬱曆這箇個兩訊資檔設預開關啟導飛廣對講鐵鍬實驗詳號衛幫倉庫換閃購掃監視儲鑑彈傳標強電鏟鎖震爆響劑擊槍噴氣縮梯雷達車譯機視桶唱片畫綠護裝進堅撕巧胚魚蟲頭無鳥蜥鰩綁師啄萊囤蛛夾狒屍廠區級契動獵殺溫煉擁終號樓";
        const string extraSimp = "台台里余后于柜复墙志发干干表面松折采布占卷制烟准谷斗郁历这个个两讯资档设预开关启导飞广对讲铁锹实验详号卫帮仓库换闪购扫监视储鉴弹传标强电铲锁震爆响剂击枪喷气缩梯雷达车译机视桶唱片画绿护装进坚撕巧胚鱼虫头无鸟蜥鳐绑师啄莱囤蛛夹狒尸厂区级契动猎杀温炼拥终号楼";
        int len = Math.Min(extraTrad.Length, extraSimp.Length);
        for (int i = 0; i < len; i++)
        {
            if (extraTrad[i] != extraSimp[i])
                map[extraTrad[i]] = extraSimp[i];
        }
        return map;
    }

    /// <summary>
    /// Attempts to translate a Chinese or Pinyin-initials terminal input into a standard English command.
    /// Returns false when disabled, when input is already a valid English keyword, or when no match applies.
    /// </summary>
    public static bool TryTranslate(
        string? rawInput,
        TerminalCommandContext? context,
        bool enableChinese,
        bool enablePinyinInitials,
        out string englishCommand)
    {
        englishCommand = string.Empty;
        if ((!enableChinese && !enablePinyinInitials) || string.IsNullOrWhiteSpace(rawInput))
            return false;

        string trimmed = rawInput!.Trim();
        bool hasCjk = ChinesePinyinHelper.ContainsCjk(trimmed);
        if (hasCjk && !enableChinese)
            return false;
        if (!hasCjk && !enablePinyinInitials)
            return false;

        string normalized = hasCjk ? NormalizeZhInput(trimmed) : trimmed;

        // 1. Confirmation prompt (overrideOptions: confirm / deny)
        if (context != null && context.IsOverrideOptions)
        {
            if (ConfirmDenyZh.TryGetValue(normalized, out var cdZh))
            {
                englishCommand = cdZh;
                return true;
            }
            if (!hasCjk && enablePinyinInitials &&
                !IsEnglishKeywordTaken(normalized, context) &&
                ConfirmDenyPy.TryGetValue(normalized, out var cdPy))
            {
                englishCommand = cdPy;
                return true;
            }
            return false;
        }

        // For pure ASCII input, NEVER hijack an existing English terminal keyword (vanilla or mod)
        if (!hasCjk)
        {
            string firstTok = GetFirstToken(normalized);
            if (IsEnglishKeywordTaken(normalized, context) || IsEnglishKeywordTaken(firstTok, context))
                return false;
        }

        // 2. Confirm / Deny standalone (some modded confirmation screens don't set overrideOptions)
        if (ConfirmDenyZh.TryGetValue(normalized, out var cd))
        {
            englishCommand = cd;
            return true;
        }
        if (!hasCjk && enablePinyinInitials && ConfirmDenyPy.TryGetValue(normalized, out var cdP))
        {
            englishCommand = cdP;
            return true;
        }

        // 3. Standalone commands (store, moons, help, scan, view monitor, bestiary, storage, sigurd, etc.)
        if (StandaloneZh.TryGetValue(normalized, out var stZh))
        {
            englishCommand = stZh;
            return true;
        }
        if (!hasCjk && enablePinyinInitials && StandalonePy.TryGetValue(normalized, out var stPy))
        {
            englishCommand = stPy;
            return true;
        }

        // 4. Radar / Signal commands preserving trailing argument verbatim (switch / ping / flash / transmit)
        if (TryTranslateArgPassCommand(trimmed, normalized, hasCjk, enablePinyinInitials, context, out englishCommand))
            return true;

        // 5. Explicit verb commands: Route (去/前往/飞/飞去/开往/导航/路由/航线 + qw/dh/ly/fw/qu + route)
        if (TryStripVerb(normalized, out string routeRest,
            zhVerbs: RouteZhVerbs,
            enVerbs: enableChinese ? RouteEnVerbs : Array.Empty<string>(),
            pyVerbs: enablePinyinInitials ? RoutePyVerbs : Array.Empty<string>(),
            allowConcatZh: true))
        {
            if (TryResolveMoon(routeRest, allowVerbOnlyAliases: true, allowEnglishPassThrough: true, enablePinyinInitials, context, out string moon))
            {
                englishCommand = "route " + moon;
                return true;
            }
        }

        // 6. Explicit verb commands: Buy (买/购买/购入/订购/下单/采购 + gm/mai/dg/xd + buy)
        if (TryStripVerb(normalized, out string buyRest,
            zhVerbs: BuyZhVerbs,
            enVerbs: enableChinese ? BuyEnVerbs : Array.Empty<string>(),
            pyVerbs: enablePinyinInitials ? BuyPyVerbs : Array.Empty<string>(),
            allowConcatZh: true))
        {
            SplitQuantity(buyRest, allowLeadingQuantity: true, out string itemPart, out string qty);
            if (TryResolveItem(itemPart, allowEnglishPassThrough: true, enablePinyinInitials, context, out string item))
            {
                englishCommand = string.IsNullOrEmpty(qty) ? "buy " + item : $"buy {item} {qty}";
                return true;
            }
        }

        // 7. Explicit verb commands: Info (信息/详情/查看/查询/图鉴/资料 + xx + info)
        if (TryStripVerb(normalized, out string infoRest,
            zhVerbs: InfoZhVerbs,
            enVerbs: enableChinese ? InfoEnVerbs : Array.Empty<string>(),
            pyVerbs: enablePinyinInitials ? InfoPyVerbs : Array.Empty<string>(),
            allowConcatZh: true))
        {
            if (TryResolveInfoTarget(infoRest, allowEnglishPassThrough: true, enablePinyinInitials, context, out string target))
            {
                englishCommand = "info " + target;
                return true;
            }
        }

        // 7b. Postfix Info syntax matching Bestiary instruction ("<生物/物品/星球> info" or "<生物> 详情/信息")
        if (TryStripPostfixInfo(normalized, out string postfixInfoTarget))
        {
            if (TryResolveInfoTarget(postfixInfoTarget, allowEnglishPassThrough: true, enablePinyinInitials, context, out string target))
            {
                englishCommand = "info " + target;
                return true;
            }
        }

        // 8. Implicit bare Moon routing (e.g. "泰坦", "巧匠", "公司", "41 实验", "tt", "qj", "gs")
        if (TryResolveMoon(normalized, allowVerbOnlyAliases: false, allowEnglishPassThrough: false, enablePinyinInitials, context, out string bareMoon))
        {
            englishCommand = "route " + bareMoon;
            return true;
        }

        // 9. Implicit bare Item purchase with optional trailing/leading quantity
        // Try exact full match FIRST so modded items ending in digits (e.g. "药水2") aren't split prematurely.
        if (TryResolveItem(normalized, allowEnglishPassThrough: false, enablePinyinInitials, context, out string exactBareItem))
        {
            englishCommand = "buy " + exactBareItem;
            return true;
        }
        SplitQuantity(normalized, allowLeadingQuantity: hasCjk, out string bareItemPart, out string bareQty);
        if (!string.IsNullOrEmpty(bareItemPart) &&
            TryResolveItem(bareItemPart, allowEnglishPassThrough: false, enablePinyinInitials, context, out string bareItem))
        {
            englishCommand = string.IsNullOrEmpty(bareQty) ? "buy " + bareItem : $"buy {bareItem} {bareQty}";
            return true;
        }

        return false;
    }

    private static readonly string[] RouteZhVerbs = { "前往", "飞往", "飞去", "开往", "导航", "路由", "航线", "去", "飞" };
    private static readonly string[] RouteEnVerbs = { "route" };
    private static readonly string[] RoutePyVerbs = { "qw", "dh", "ly", "fw", "qu" };
    private static readonly string[] BuyZhVerbs = { "购买", "购入", "订购", "下单", "采购", "买", "购" };
    private static readonly string[] BuyEnVerbs = { "buy" };
    private static readonly string[] BuyPyVerbs = { "gm", "mai", "dg", "xd" };
    private static readonly string[] InfoZhVerbs = { "信息", "详情", "查看", "查询", "图鉴", "资料" };
    private static readonly string[] InfoEnVerbs = { "info" };
    private static readonly string[] InfoPyVerbs = { "xx" };
    private static readonly string[] InfoPostfixTokens = { "info", "详情", "信息", "资料", "图鉴" };

    private static bool TryTranslateArgPassCommand(
        string rawTrimmed,
        string normalized,
        bool hasCjk,
        bool enablePinyinInitials,
        TerminalCommandContext? context,
        out string englishCommand)
    {
        englishCommand = string.Empty;

        // Find first whitespace separating verb from raw tail
        int sp = normalized.IndexOf(' ');
        string head = sp > 0 ? normalized.Substring(0, sp) : normalized;
        string rawTail = sp > 0 ? ExtractRawTailAfterNormalizedPrefix(rawTrimmed, head.Length) : string.Empty;

        if (ArgPassZh.TryGetValue(head, out string? eng))
        {
            englishCommand = string.IsNullOrEmpty(rawTail) ? eng : $"{eng} {rawTail}";
            return true;
        }

        if (!hasCjk && enablePinyinInitials && ArgPassPy.TryGetValue(head, out string? engPy))
        {
            englishCommand = string.IsNullOrEmpty(rawTail) ? engPy : $"{engPy} {rawTail}";
            return true;
        }

        // Also support no-space Chinese prefix like "传输快回船" / "切换Alan" / "切换：Alan",
        // but NEVER hijack an exact item (static OR modded dynamic), moon, or creature name
        // (e.g. "信号发射器", "信号翻译器", "闪光弹", "信号弹", "定位仪").
        if (hasCjk && sp < 0 &&
            !ItemZh.ContainsKey(normalized) &&
            !MoonZh.ContainsKey(normalized) &&
            !CreatureZh.ContainsKey(normalized) &&
            !TryResolveItem(normalized, allowEnglishPassThrough: false, enablePinyinInitials: false, context, out _) &&
            !TryResolveMoon(normalized, allowVerbOnlyAliases: false, allowEnglishPassThrough: false, enablePinyinInitials: false, context, out _))
        {
            foreach (var kv in ArgPassZh)
            {
                if (normalized.StartsWith(kv.Key, StringComparison.Ordinal) && normalized.Length > kv.Key.Length)
                {
                    string tail = ExtractRawTailAfterNormalizedPrefix(rawTrimmed, kv.Key.Length);
                    englishCommand = string.IsNullOrEmpty(tail) ? kv.Value : $"{kv.Value} {tail}";
                    return true;
                }
            }
        }

        return false;
    }

    private static string ExtractRawTailAfterNormalizedPrefix(string rawTrimmed, int normalizedPrefixLen)
    {
        int i = 0;
        int matched = 0;
        while (i < rawTrimmed.Length && matched < normalizedPrefixLen)
        {
            char c = rawTrimmed[i];
            if (char.IsWhiteSpace(c) || c == '　' || c is '，' or '。' or '！' or '？' or '、' or '：')
            {
                i++;
                continue;
            }
            matched++;
            i++;
        }
        while (i < rawTrimmed.Length)
        {
            char c = rawTrimmed[i];
            if (char.IsWhiteSpace(c) || c == '　' || c is '：' or ':' or '，' or '、')
            {
                i++;
                continue;
            }
            break;
        }
        return i < rawTrimmed.Length ? rawTrimmed.Substring(i).Trim() : string.Empty;
    }

    private static bool TryStripVerb(
        string normalized,
        out string rest,
        string[] zhVerbs,
        string[] enVerbs,
        string[] pyVerbs,
        bool allowConcatZh)
    {
        rest = string.Empty;

        int sp = normalized.IndexOf(' ');
        string head = sp > 0 ? normalized.Substring(0, sp) : normalized;

        if (sp > 0)
        {
            for (int i = 0; i < zhVerbs.Length; i++)
            {
                if (string.Equals(head, zhVerbs[i], StringComparison.OrdinalIgnoreCase))
                {
                    rest = normalized.Substring(sp + 1).Trim();
                    return rest.Length > 0;
                }
            }
            for (int i = 0; i < enVerbs.Length; i++)
            {
                if (string.Equals(head, enVerbs[i], StringComparison.OrdinalIgnoreCase))
                {
                    rest = normalized.Substring(sp + 1).Trim();
                    return rest.Length > 0;
                }
            }
            for (int i = 0; i < pyVerbs.Length; i++)
            {
                if (string.Equals(head, pyVerbs[i], StringComparison.OrdinalIgnoreCase))
                {
                    rest = normalized.Substring(sp + 1).Trim();
                    return rest.Length > 0;
                }
            }
        }

        if (allowConcatZh)
        {
            for (int i = 0; i < zhVerbs.Length; i++)
            {
                string v = zhVerbs[i];
                if (normalized.StartsWith(v, StringComparison.Ordinal) && normalized.Length > v.Length)
                {
                    rest = normalized.Substring(v.Length).Trim();
                    return rest.Length > 0;
                }
            }
        }

        return false;
    }

    private static bool TryStripPostfixInfo(string normalized, out string targetPart)
    {
        targetPart = string.Empty;
        int lastSp = normalized.LastIndexOf(' ');
        if (lastSp <= 0 || lastSp >= normalized.Length - 1)
            return false;

        string tail = normalized.Substring(lastSp + 1).Trim();
        for (int i = 0; i < InfoPostfixTokens.Length; i++)
        {
            if (string.Equals(tail, InfoPostfixTokens[i], StringComparison.OrdinalIgnoreCase))
            {
                targetPart = normalized.Substring(0, lastSp).Trim();
                return targetPart.Length > 0;
            }
        }

        return false;
    }

    private static bool IsMeasureWord(char c)
        => c is '个' or '把' or '台' or '件' or '瓶' or '颗' or '根' or '套' or '支' or '罐' or '份' or '组' or '枚' or '辆' or '张' or '盒';

    private static bool TryParseChineseSmallNumber(string token, out int value)
    {
        value = 0;
        if (string.IsNullOrEmpty(token))
            return false;
        switch (token)
        {
            case "一": value = 1; return true;
            case "二":
            case "两":
            case "俩": value = 2; return true;
            case "三": value = 3; return true;
            case "四": value = 4; return true;
            case "五": value = 5; return true;
            case "六": value = 6; return true;
            case "七": value = 7; return true;
            case "八": value = 8; return true;
            case "九": value = 9; return true;
            case "十": value = 10; return true;
            case "十一": value = 11; return true;
            case "十二": value = 12; return true;
            default: return false;
        }
    }

    private static void SplitQuantity(string input, bool allowLeadingQuantity, out string itemPart, out string quantity)
    {
        itemPart = input.Trim();
        quantity = string.Empty;
        if (itemPart.Length == 0)
            return;

        // 1. Check leading quantity when allowed (e.g. "2个铲子", "2把铲子", "2 铲子", "两把铲子", "三个强光手电", "十二个对讲机")
        if (allowLeadingQuantity)
        {
            // 1a. Leading 1-2 Arabic digits + optional space / measure word + item
            int digitEnd = 0;
            while (digitEnd < itemPart.Length && digitEnd < 2 && itemPart[digitEnd] >= '0' && itemPart[digitEnd] <= '9')
                digitEnd++;
            if (digitEnd > 0 && digitEnd < itemPart.Length)
            {
                string numStr = itemPart.Substring(0, digitEnd);
                string afterNum = itemPart.Substring(digitEnd);
                bool hasSeparator = false;
                if (afterNum[0] == ' ')
                {
                    hasSeparator = true;
                    afterNum = afterNum.TrimStart();
                }
                if (afterNum.Length > 1 && IsMeasureWord(afterNum[0]))
                {
                    hasSeparator = true;
                    afterNum = afterNum.Substring(1).TrimStart();
                }
                if (hasSeparator && afterNum.Length > 0 &&
                    int.TryParse(numStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0)
                {
                    itemPart = afterNum;
                    quantity = numStr;
                    return;
                }
            }

            // 1b. Leading Chinese small number (1-12) + measure word (or space) + item (e.g. "两把铲子", "三个强光手电", "两个 铲子")
            for (int numLen = Math.Min(2, itemPart.Length - 1); numLen >= 1; numLen--)
            {
                string leadTok = itemPart.Substring(0, numLen);
                if (!TryParseChineseSmallNumber(leadTok, out int cnVal))
                    continue;

                string rest = itemPart.Substring(numLen);
                bool sep = false;
                if (rest.Length > 0 && rest[0] == ' ')
                {
                    sep = true;
                    rest = rest.TrimStart();
                }
                if (rest.Length > 1 && IsMeasureWord(rest[0]))
                {
                    sep = true;
                    rest = rest.Substring(1).TrimStart();
                }
                if (sep && rest.Length > 0)
                {
                    itemPart = rest;
                    quantity = cnVal.ToString(CultureInfo.InvariantCulture);
                    return;
                }
            }
        }

        // 2. Trailing quantity: strip optional trailing measure word (e.g. "铲子 2个", "铲子 两个", "铲子两把")
        string working = itemPart;
        bool hadTrailingUnit = false;
        if (working.Length > 1 && IsMeasureWord(working[working.Length - 1]))
        {
            working = working.Substring(0, working.Length - 1).TrimEnd();
            hadTrailingUnit = true;
        }

        // 2a. Trailing 1-2 Arabic digits
        int end = working.Length;
        int start = end;
        while (start > 0 && working[start - 1] >= '0' && working[start - 1] <= '9')
            start--;

        int digitLen = end - start;
        if (digitLen >= 1 && digitLen <= 2 && start > 0)
        {
            string numStr = working.Substring(start, digitLen);
            if (int.TryParse(numStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0)
            {
                string prefix = working.Substring(0, start).TrimEnd();
                if (prefix.Length > 1 && (prefix[prefix.Length - 1] == 'x' || prefix[prefix.Length - 1] == 'X' || prefix[prefix.Length - 1] == '*'))
                {
                    char before = prefix[prefix.Length - 2];
                    if (before == ' ' || ChinesePinyinHelper.ContainsCjk(before.ToString()) || prefix[prefix.Length - 1] == '*')
                        prefix = prefix.Substring(0, prefix.Length - 1).TrimEnd();
                }
                if (prefix.Length > 0)
                {
                    itemPart = prefix;
                    quantity = numStr;
                    return;
                }
            }
        }

        // 2b. Trailing Chinese small number (e.g. "铲子 两个", "铲子两把", "强光手电 三")
        for (int numLen = Math.Min(2, working.Length - 1); numLen >= 1; numLen--)
        {
            int tokStart = working.Length - numLen;
            string tailTok = working.Substring(tokStart, numLen);
            if (!TryParseChineseSmallNumber(tailTok, out int cnVal))
                continue;

            bool separated = hadTrailingUnit || (tokStart > 0 && working[tokStart - 1] == ' ');
            if (!separated)
                continue;

            string prefix = working.Substring(0, tokStart).TrimEnd();
            if (prefix.Length > 0)
            {
                itemPart = prefix;
                quantity = cnVal.ToString(CultureInfo.InvariantCulture);
                return;
            }
        }
    }

    private static bool TryResolveMoon(
        string query,
        bool allowVerbOnlyAliases,
        bool allowEnglishPassThrough,
        bool enablePinyinInitials,
        TerminalCommandContext? context,
        out string englishMoon)
    {
        englishMoon = string.Empty;
        if (string.IsNullOrWhiteSpace(query))
            return false;

        string q = query.Trim();
        if (TryResolveMoonCore(q, allowVerbOnlyAliases, allowEnglishPassThrough, enablePinyinInitials, context, out englishMoon))
            return true;

        // Support numbered moon combos like "44-Galetry", "41 实验", "98 伽莱特里", "-42 海克斯"
        int sepIdx = -1;
        int i = q[0] == '-' ? 1 : 0;
        while (i < q.Length && ((q[i] >= '0' && q[i] <= '9') || (q[i] == '-' && i + 1 < q.Length && q[i + 1] >= '0' && q[i + 1] <= '9')))
            i++;
        if (i > (q[0] == '-' ? 1 : 0) && i < q.Length && (q[i] == ' ' || q[i] == '-'))
        {
            sepIdx = i;
            string numPart = q.Substring(0, sepIdx).Trim();
            string namePart = q.Substring(sepIdx + 1).Trim();
            if (!string.IsNullOrEmpty(namePart))
            {
                // Match either the name part (e.g. "41 实验" / "44-Galetry") or the number tag
                if (TryResolveMoonCore(namePart, allowVerbOnlyAliases: true, allowEnglishPassThrough: true, enablePinyinInitials, context, out englishMoon))
                    return true;
                if (TryResolveMoonCore(numPart, allowVerbOnlyAliases: true, allowEnglishPassThrough: false, enablePinyinInitials, context, out englishMoon))
                    return true;
            }
        }

        return false;
    }

    private static bool TryResolveMoonCore(
        string q,
        bool allowVerbOnlyAliases,
        bool allowEnglishPassThrough,
        bool enablePinyinInitials,
        TerminalCommandContext? context,
        out string englishMoon)
    {
        englishMoon = string.Empty;
        if (string.IsNullOrWhiteSpace(q))
            return false;

        if (MoonZh.TryGetValue(q, out var mz))
        {
            englishMoon = mz;
            return true;
        }

        if (allowEnglishPassThrough && KnownVanillaMoonEnglish.Contains(q))
        {
            englishMoon = q.ToLowerInvariant();
            return true;
        }

        if (enablePinyinInitials)
        {
            if (MoonPy.TryGetValue(q, out var mp))
            {
                englishMoon = mp;
                return true;
            }
            if (allowVerbOnlyAliases && MoonPyWithVerb.TryGetValue(q, out var mpv))
            {
                englishMoon = mpv;
                return true;
            }
        }
        else if (allowVerbOnlyAliases && IsDigitsOnly(q) && MoonPyWithVerb.TryGetValue(q, out var mNum))
        {
            englishMoon = mNum;
            return true;
        }

        // Dynamic modded/localized moons from StartOfRound.levels
        if (context?.DynamicMoons != null)
        {
            for (int i = 0; i < context.DynamicMoons.Count; i++)
            {
                var dm = context.DynamicMoons[i];
                if (allowVerbOnlyAliases && !string.IsNullOrEmpty(dm.NumberTag) &&
                    string.Equals(dm.NumberTag, q, StringComparison.OrdinalIgnoreCase))
                {
                    englishMoon = dm.EnglishCommand;
                    return true;
                }
                if (allowEnglishPassThrough && !string.IsNullOrEmpty(dm.EnglishCommand) &&
                    string.Equals(dm.EnglishCommand, q, StringComparison.OrdinalIgnoreCase))
                {
                    englishMoon = dm.EnglishCommand;
                    return true;
                }
                if (!string.IsNullOrEmpty(dm.LocalizedName) &&
                    string.Equals(NormalizeZhInput(dm.LocalizedName), q, StringComparison.OrdinalIgnoreCase))
                {
                    englishMoon = dm.EnglishCommand;
                    return true;
                }
                if (enablePinyinInitials && !string.IsNullOrEmpty(dm.PinyinInitials) && dm.PinyinInitials.Length >= 2 &&
                    string.Equals(dm.PinyinInitials, q, StringComparison.OrdinalIgnoreCase))
                {
                    englishMoon = dm.EnglishCommand;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryResolveItem(
        string query,
        bool allowEnglishPassThrough,
        bool enablePinyinInitials,
        TerminalCommandContext? context,
        out string englishItem)
    {
        englishItem = string.Empty;
        if (string.IsNullOrWhiteSpace(query))
            return false;

        string q = query.Trim();
        if (ItemZh.TryGetValue(q, out var iz))
        {
            englishItem = iz;
            return true;
        }

        if (allowEnglishPassThrough && KnownVanillaItemEnglish.Contains(q))
        {
            englishItem = q.ToLowerInvariant();
            return true;
        }

        if (enablePinyinInitials && ItemPy.TryGetValue(q, out var ip))
        {
            englishItem = ip;
            return true;
        }

        // Dynamic buyable items, vehicles, and ship unlockables (including modded items!)
        if (context?.DynamicItems != null)
        {
            for (int i = 0; i < context.DynamicItems.Count; i++)
            {
                var di = context.DynamicItems[i];
                if (allowEnglishPassThrough && !string.IsNullOrEmpty(di.EnglishCommand) &&
                    string.Equals(di.EnglishCommand, q, StringComparison.OrdinalIgnoreCase))
                {
                    englishItem = di.EnglishCommand;
                    return true;
                }
                if (!string.IsNullOrEmpty(di.LocalizedName) &&
                    string.Equals(NormalizeZhInput(di.LocalizedName), q, StringComparison.OrdinalIgnoreCase))
                {
                    englishItem = di.EnglishCommand;
                    return true;
                }
                if (enablePinyinInitials && !string.IsNullOrEmpty(di.PinyinInitials) && di.PinyinInitials.Length >= 2 &&
                    string.Equals(di.PinyinInitials, q, StringComparison.OrdinalIgnoreCase))
                {
                    englishItem = di.EnglishCommand;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryResolveInfoTarget(
        string query,
        bool allowEnglishPassThrough,
        bool enablePinyinInitials,
        TerminalCommandContext? context,
        out string englishTarget)
    {
        if (TryResolveItem(query, allowEnglishPassThrough, enablePinyinInitials, context, out englishTarget))
            return true;

        if (TryResolveMoon(query, allowVerbOnlyAliases: true, allowEnglishPassThrough, enablePinyinInitials, context, out englishTarget))
            return true;

        string q = query.Trim();
        if (CreatureZh.TryGetValue(q, out var cz))
        {
            englishTarget = cz;
            return true;
        }

        if (allowEnglishPassThrough && KnownVanillaCreatureEnglish.Contains(q))
        {
            englishTarget = q.ToLowerInvariant();
            return true;
        }

        if (enablePinyinInitials && CreaturePy.TryGetValue(q, out var cp))
        {
            englishTarget = cp;
            return true;
        }

        if (context?.DynamicCreatures != null)
        {
            for (int i = 0; i < context.DynamicCreatures.Count; i++)
            {
                var dc = context.DynamicCreatures[i];
                if (allowEnglishPassThrough && !string.IsNullOrEmpty(dc.EnglishCommand) &&
                    string.Equals(dc.EnglishCommand, q, StringComparison.OrdinalIgnoreCase))
                {
                    englishTarget = dc.EnglishCommand;
                    return true;
                }
                if (!string.IsNullOrEmpty(dc.LocalizedName) &&
                    string.Equals(NormalizeZhInput(dc.LocalizedName), q, StringComparison.OrdinalIgnoreCase))
                {
                    englishTarget = dc.EnglishCommand;
                    return true;
                }
                if (enablePinyinInitials && !string.IsNullOrEmpty(dc.PinyinInitials) && dc.PinyinInitials.Length >= 2 &&
                    string.Equals(dc.PinyinInitials, q, StringComparison.OrdinalIgnoreCase))
                {
                    englishTarget = dc.EnglishCommand;
                    return true;
                }
            }
        }

        englishTarget = string.Empty;
        return false;
    }

    private static bool IsEnglishKeywordTaken(string token, TerminalCommandContext? context)
    {
        if (string.IsNullOrEmpty(token))
            return false;

        if (ProtectedEnglishTokens.Contains(token))
            return true;

        if (context?.ExistingKeywords == null)
            return false;

        foreach (string kw in context.ExistingKeywords)
        {
            if (string.IsNullOrEmpty(kw))
                continue;
            if (string.Equals(kw, token, StringComparison.OrdinalIgnoreCase))
                return true;
            // Vanilla Terminal.ParseWord matches prefixes of length >= 3
            if (token.Length >= 3 && kw.StartsWith(token, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static string GetFirstToken(string s)
    {
        int sp = s.IndexOf(' ');
        return sp > 0 ? s.Substring(0, sp) : s;
    }

    private static bool IsDigitsOnly(string s)
    {
        if (s.Length == 0) return false;
        for (int i = 0; i < s.Length; i++)
            if (s[i] < '0' || s[i] > '9') return false;
        return true;
    }

    internal static string NormalizeZhInput(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        string src = input;
        for (int i = 0; i < TradPhraseToSimp.Length; i++)
        {
            if (src.IndexOf(TradPhraseToSimp[i].Trad, StringComparison.Ordinal) >= 0)
                src = src.Replace(TradPhraseToSimp[i].Trad, TradPhraseToSimp[i].Simp);
        }

        var sb = new StringBuilder(src.Length);
        bool prevSpace = false;
        for (int i = 0; i < src.Length; i++)
        {
            char c = src[i];
            if (char.IsWhiteSpace(c) || c == '　')
            {
                if (!prevSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
                continue;
            }
            if (c is '，' or '。' or '！' or '？' or '、' or '：')
                continue;

            if (TradToSimpChars.TryGetValue(c, out char simp))
                c = simp;

            sb.Append(c);
            prevSpace = false;
        }

        if (sb.Length > 0 && sb[sb.Length - 1] == ' ')
            sb.Length--;

        return sb.ToString();
    }
}
