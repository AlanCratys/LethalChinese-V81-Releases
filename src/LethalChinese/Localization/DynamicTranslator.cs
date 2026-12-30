using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace LethalChinese.Localization;

/// <summary>
/// Compact, zero-allocation-friendly dynamic translators refactored from the proven
/// V81 localization patterns: control tips, planet info, HUD/scanner/rewards,
/// terminal order/BIOS flow, end-game stats, system chat, and weight units.
/// </summary>
internal static class DynamicTranslator
{
    // --- Control Tips (e.g. "Access terminal : [E]", "Drop Flashlight : [G]", "[E] Sync emote") ---
    private static readonly Regex ActionKeySuffixRegex = new(
        @"^(.+?)\s*:\s*(\[[^\]]+\])(\s*\(Hold\))?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex KeyFirstActionRegex = new(
        @"^(\[[^\]]+\])\s+(.+?)(\s*\(Hold\))?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex DropThrowItemRegex = new(
        @"^(Drop|Throw)\s+(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex FireAmmoActionRegex = new(
        @"^Fire\s*(\([^)]+\)(?:\s*\([^)]+\))?)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex ChangeSuitRegex = new(
        @"^Change\s*:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex CooldownRegex = new(
        @"^\[Cooldown:\s*(\d+(?:\.\d+)?)\s*sec\.?\]$",
        RegexOptions.IgnoreCase);

    private static readonly Regex PlainCooldownRegex = new(
        @"^Cooldown(?:\s*:\s*|\s+)(\d+(?:\.\d+)?)\s*sec\.?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex PickingLockRegex = new(
        @"^Picking lock:\s*(\d+(?:\.\d+)?)\s*sec(?:s|\(s\))?\.?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex BracketedStatusRegex = new(
        @"^\[(\s*)([^\]\r\n]+?)(\s*)\]$",
        RegexOptions.None);

    private static readonly Regex AirFilterQualityRegex = new(
        @"Filter\s+quality:\s*(\d+(?:\.\d+)?%?)",
        RegexOptions.IgnoreCase);

    private static readonly Regex LostOrCollectedScrapRegex = new(
        @"^(Lost|Collected)\s+(\d+(?:\.\d+)?%)\s+scrap$",
        RegexOptions.IgnoreCase);

    private static readonly Regex ScrapCollectedGradeRegex = new(
        @"^Scrap\s+collected:\s*(.+?)\s*-\s*Grade\s+([A-Z+\-]+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex BodyCamPriceRegex = new(
        @"^Body\s+cam\s*(\$\d+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex KeyTokenNormalizeRegex = new(
        @"\[\s*(LMB|RMB|Scroll|R-trigger|L-trigger)\s*\]",
        RegexOptions.IgnoreCase);

    // --- HUD / Scanner / End-Game / Ship Monitors ---
    private static readonly Regex ValueRegex = new(
        @"^VALUE:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex CauseOfDeathRegex = new(
        @"^Cause of death:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex DaysLeftRegex = new(
        @"^(\d+)\s+Days?\s+Left$",
        RegexOptions.IgnoreCase);

    private static readonly Regex BareDaysRegex = new(
        @"^(\d+)\s+Days?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex VotesRegex = new(
        @"^\((\d+\s*/\s*\d+)\s+Votes?\)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex SpectatingRegex = new(
        @"^(\(?)Spectating:\s*(.+?)(\)?)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex PlayersLoadedRegex = new(
        @"^Players\s+loaded:\s*(\d+\s*/\s*\d+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex RandomSeedRegex = new(
        @"^Random\s+seed:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex SoldScrapRegex = new(
        @"^SOLD SCRAP:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex GiDayRegex = new(
        @"^DAY\s+(\d+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex GiQuotaRegex = new(
        @"^QUOTA\s+(\d+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex GiDaysWithoutDeathsRegex = new(
        @"^(\d+)\s+DAYS?\s+WITHOUT\s+DEATHS?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex GiPageOfRegex = new(
        @"^PAGE\s+(\d+)\s+OF\s+(\d+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex GiItemsCountRegex = new(
        @"^\((\d+)\s+ITEMS?\)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex GiPercentOffRegex = new(
        @"^(\d+%)\s+OFF\s+(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex GiSalesCountRegex = new(
        @"^(\d+)\s+SALES?(:)?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex HudMetricPrefixRegex = new(
        @"^(QUOTA|OVERTIME(?:\s+BONUS|\s+ESTIMATE)?)\s*:\s*(.+)$",
        RegexOptions.IgnoreCase);

    // --- LobbyControl dynamic notifications ---
    private static readonly Regex LobbyControlStructuredRequestRegex = new(
        @"^(?:Player|Client)\s+\{Name:\s*(.+?),\s*(?:SteamID|Endpoint):\s*[^,}]+,\s*ClientId:\s*(\d+)\}\s+requested a connection(\s+but queue was full!)?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlGenericRequestRegex = new(
        @"^(?:Player|Client)\s+(.+?)\s+requested a connection(\s+but queue was full!)?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlConnectingRegex = new(
        @"^Player\s+(.+?)\s+is now connecting$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlExpiredRegex = new(
        @"^Connection to\s+(.+?)\s+expired,\s*Disconnecting!$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlPlayersConnectingRegex = new(
        @"^(\d+)\s+Players?\s+Connecting!+$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlStillConnectingRegex = new(
        @"^there\s+(?:are|is)\s+(?:still\s+)?(\d+)\s+Players?\s+connecting!+$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlCompletedConnectionRegex = new(
        @"^(.+?)\s+completed the connection$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlPlayerDisconnectedRegex = new(
        @"^Player\s+(.+?)\s+has been disconnected$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlPlayersWaitingRegex = new(
        @"^(\d+)\s+Players?\s+are waiting in queue$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LobbyControlTimeoutWarnRegex = new(
        @"^Lobby took (\d+)ms to load but the configured connectionTimeout is only (\d+)ms\s*!?$",
        RegexOptions.IgnoreCase);

    // --- Hitmarker kill / damage notifications ("Killed Centipede", "Alice Killed Crawler", "Centipede -1 HP") ---
    private static readonly Regex HitmarkerLocalKillRegex = new(
        @"^Killed\s+(.+)$",
        RegexOptions.None);

    private static readonly Regex HitmarkerPlayerKillRegex = new(
        @"^(.+?)\s+Killed\s+(.+)$",
        RegexOptions.None);

    private static readonly Regex HitmarkerDamageRegex = new(
        @"^(.+?)\s+(-\d+\s*HP)$",
        RegexOptions.IgnoreCase);

    // --- Ship Build Mode hints (vanilla + GeneralImprovements free-rotate / CCW modifiers) ---
    private static readonly Regex BuildModeMainRegex = new(
        @"^Confirm:\s*(\[[^\]]+\])\s*\|\s*Rotate:\s*(\[[^\]]+\])\s*\|\s*Store:\s*(\[[^\]]+\])$",
        RegexOptions.IgnoreCase);

    private static readonly Regex BuildModeFreeRotateRegex = new(
        @"^Free\s+Rotate:\s*Hold\s*(\[[^\]]+\])(?:\s*\|\s*CCW:\s*Hold\s*(\[[^\]]+\]))?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex BuildModeCcwOnlyRegex = new(
        @"^CCW:\s*Hold\s*(\[[^\]]+\])$",
        RegexOptions.IgnoreCase);

    private static readonly Regex ModifierKeyTokenRegex = new(
        @"\[\s*(LeftAlt|RightAlt|LeftShift|RightShift|LeftCtrl|LeftControl|RightCtrl|RightControl|LMB|RMB|Scroll)\s*\]",
        RegexOptions.IgnoreCase);

    private static readonly Regex MultiWhitespaceRegex = new(
        @"\s+",
        RegexOptions.None);

    private static readonly Regex CompanyBuyingRegex = new(
        @"^(\*\s*)?The Company(?:\s+building)?\s*//\s*Buying at\s*(\d+%?)\.?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex StoreCatalogLineRegex = new(
        @"^(\*\s*)(.+?)\s+//\s+Price:\s*(\$\d+)(?:\s+\((\d+)%\s*OFF!?\))?\s*$",
        RegexOptions.IgnoreCase);

    private static readonly Regex HelpCommandsListRegex = new(
        @"^To see the list of (.{1,48}) commands\.?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex WeightUnitRegex = new(
        @"^(\s*(?:<[^>]+>)*\s*\d+(?:\.\d+)?\s*)(lb|kg)(\s*(?:<[^>]+>)*\s*)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex PlanetLabelRegex = new(
        @"^(\s*)(ORBITING|CELESTIAL BODY|CELESTIAL_BODY|POPULATION|CONDITIONS|CONDITION|CREW|HISTORY|FAUNA|HAZARD LEVEL|RISK LEVEL|WEATHER|CURRENT TIME|ROUTING COST)\s*:\s*(.*)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex ChatSystemSuffixRegex = new(
        @"^((?:<[^>]+>)*)(.+?)\s+(joined the ship\.|started the ship\.|disconnected\.|was left behind\.|was kicked\.|died\.)((?:<[^>]+>)*)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex ChatKickBanReasonRegex = new(
        @"^((?:<[^>]+>)*)(.+?)\s+was\s+(kicked|banned|baned)\s+for\s+(.+?)((?:<[^>]+>)*)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex SaveDaysRegex = new(
        @"^Days:\s*(\d+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex SaveFileRegex = new(
        @"^File\s+(\d+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex ChallengeCollectedRegex = new(
        @"^(.+?)\s+Collected$",
        RegexOptions.IgnoreCase);

    private static readonly Regex EndRunDaysRegex = new(
        @"^Days on the job:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex EndRunScrapRegex = new(
        @"^Scrap value collected:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex EndRunDeathsRegex = new(
        @"^Deaths:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex EndRunStepsRegex = new(
        @"^Steps taken:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex PenaltyCasualtiesRegex = new(
        @"^(\d+)\s+casualt(?:y|ies):\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex PenaltyBodiesRecoveredRegex = new(
        @"^(\d+)\s+bod(?:y|ies)\s+recovered:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex PenaltyBodiesRecoveredParenRegex = new(
        @"^\((\d+)\s+bod(?:y|ies)\s+recovered\)$",
        RegexOptions.IgnoreCase);

    private static readonly Regex TerminalScanInShipRegex = new(
        @"^There are (\d+) objects? in the ship,\s*totalling at (\$\d+)\.$",
        RegexOptions.IgnoreCase);

    private static readonly Regex TerminalScanOutsideShipRegex = new(
        @"^There are (\d+) objects? outside the ship,\s*totalling at an approximate value of (\$\d+)\.$",
        RegexOptions.IgnoreCase);

    private static readonly Regex TerminalItemsOnRouteRegex = new(
        @"^(\d+) purchased items? on route\.$",
        RegexOptions.IgnoreCase);

    // LethalLevelLoader & Wesley dynamic terminal route/locked/simulate/discovery lines
    private static readonly Regex LllRouteLockedRegex = new(
        @"^Route to (.{1,64}) is currently locked\.$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LllSimulatingArrivalRegex = new(
        @"^Simulating arrival to (.{1,64})$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LllRouteCostWeatherRegex = new(
        @"^The cost to route to (.{1,64}) is (\[totalCost\]|\$\d+)\. It is currently (.{1,64}?)(?:\s+weather)? on this moon\.$",
        RegexOptions.IgnoreCase);

    private static readonly Regex LllRoutingAutopilotBalanceRegex = new(
        @"^Routing autopilot to (.{1,64}?)\.?\s+Your new balance is (\[playerCredits\]|\$\d+)\.?$",
        RegexOptions.IgnoreCase);

    private static readonly Regex WesleyDiscoveredMoonRegex = new(
        @"^(Discovered|Failsafe moon unlocked)\s*:\s*(.{1,64})$",
        RegexOptions.IgnoreCase);

    private static readonly Regex TerminalWeekdayWordRegex = new(
        @"\b(Monday|Tuesday|Wednesday|Thursday|Friday|Saturday|Sunday)\b",
        RegexOptions.None);

    private static readonly Regex PenaltyTotalRegex = new(
        @"^Due to\s+(\d+)\s+casualties?,\s*your company credits have been penalized by\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Dictionary<string, string> DeathCauses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Unknown"] = "未知",
        ["Bludgeoning"] = "钝器击打",
        ["Gravity"] = "坠落",
        ["Blast"] = "爆炸",
        ["Strangulation"] = "窒息",
        ["Suffocation"] = "窒息",
        ["Mauling"] = "撕咬",
        ["Gunshots"] = "枪击",
        ["Crushing"] = "碾压",
        ["Drowning"] = "溺水",
        ["Abandoned"] = "遗弃",
        ["Electrocution"] = "触电",
        ["Kicking"] = "踢击",
        ["Burning"] = "烧伤",
        ["Stabbing"] = "刺伤",
        ["Fan"] = "风扇绞杀",
        ["Inertia"] = "惯性撞击",
        ["Snipped"] = "剪断",
        ["None"] = "无"
    };

    // Vanilla V81 EnemyType.enemyName -> community-standard Chinese enemy names (consistent with core.json / ui-extra.json).
    private static readonly Dictionary<string, string> EnemyInternalNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Centipede"] = "抱脸虫",
        ["Snare Flea"] = "抱脸虫",
        ["Bunker Spider"] = "地堡蜘蛛",
        ["SandSpider"] = "地堡蜘蛛",
        ["Hoarding bug"] = "囤积虫",
        ["HoardingBug"] = "囤积虫",
        ["Flowerman"] = "小黑",
        ["Bracken"] = "小黑",
        ["Crawler"] = "半身鱼",
        ["Thumper"] = "半身鱼",
        ["Blob"] = "史莱姆",
        ["Hygrodere"] = "史莱姆",
        ["Girl"] = "小女孩",
        ["DressGirl"] = "小女孩",
        ["Ghost Girl"] = "小女孩",
        ["Puffer"] = "孢子蜥蜴",
        ["Spore Lizard"] = "孢子蜥蜴",
        ["Nutcracker"] = "胡桃夹子",
        ["Spring"] = "弹簧头",
        ["Coil-Head"] = "弹簧头",
        ["Coil Head"] = "弹簧头",
        ["Jester"] = "小丑",
        ["Masked"] = "面具人",
        ["Butler"] = "管家",
        ["Butler Bees"] = "管家蜂",
        ["Clay Surgeon"] = "理发师",
        ["ClaySurgeon"] = "理发师",
        ["Barber"] = "理发师",
        ["Maneater"] = "食人虫",
        ["MouthDog"] = "无眼狗",
        ["Eyeless Dog"] = "无眼狗",
        ["ForestGiant"] = "森林巨人",
        ["Forest Giant"] = "森林巨人",
        ["Forest Keeper"] = "森林巨人",
        ["Earth Leviathan"] = "沙虫",
        ["SandWorm"] = "沙虫",
        ["Baboon hawk"] = "狒狒鹰",
        ["BaboonHawk"] = "狒狒鹰",
        ["RadMech"] = "老鸟",
        ["Old Bird"] = "老鸟",
        ["Bush Wolf"] = "绑架狐",
        ["Kidnapper Fox"] = "绑架狐",
        ["GiantKiwi"] = "巨型啄木鸟",
        ["Giant Kiwi"] = "巨型啄木鸟",
        ["Giant Sapsucker"] = "巨型啄木鸟",
        ["Tulip Snake"] = "郁金香蛇",
        ["Manticoil"] = "鳐鱼",
        ["Red Locust Bees"] = "电路蜜蜂",
        ["Circuit Bees"] = "电路蜜蜂",
        ["Docile Locust Bees"] = "游荡蝗虫",
        ["Roaming Locusts"] = "游荡蝗虫",
        ["Cadaver"] = "尸花",
        ["Cadavers"] = "尸花",
        ["Cadaver Bloom"] = "尸花",
        ["Cadaver Blooms"] = "尸花",
        ["Cadaver Growths"] = "尸生菌丛",
        ["Cadaver Growth"] = "尸生菌丛",
        ["Lasso"] = "套索怪",
        ["Stingray"] = "刺鳐",
        ["Feiopar"] = "费奥帕尔",
        ["Puma"] = "美洲狮"
    };

    private static bool TryTranslateEnemyName(string rawName, out string translated)
    {
        string key = rawName.Trim();
        if (EnemyInternalNames.TryGetValue(key, out var known))
        {
            translated = known;
            return true;
        }
        if (LocalizationEngine.TryLookupExact(key, out var exact) &&
            !string.Equals(exact, key, StringComparison.Ordinal))
        {
            translated = exact;
            return true;
        }
        translated = key;
        return false;
    }


    private static readonly Dictionary<string, string> PlanetLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ORBITING"] = "轨道目标",
        ["CELESTIAL BODY"] = "天体",
        ["CELESTIAL_BODY"] = "天体",
        ["POPULATION"] = "人口",
        ["CONDITIONS"] = "环境",
        ["CONDITION"] = "状况",
        ["CREW"] = "船员",
        ["HISTORY"] = "历史",
        ["FAUNA"] = "生态",
        ["HAZARD LEVEL"] = "危险等级",
        ["RISK LEVEL"] = "风险等级",
        ["WEATHER"] = "天气",
        ["CURRENT TIME"] = "当前时间",
        ["ROUTING COST"] = "航线费用"
    };

    private static readonly Dictionary<string, string> PlanetDescriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["None"] = "无",
        ["Unknown"] = "未知",
        ["Abandoned"] = "废弃",
        ["Safe"] = "安全",
        ["Diverse"] = "物种多样",
        ["Humid."] = "潮湿。",
        ["Humic."] = "潮湿。",
        ["Humid. Rough terrain."] = "潮湿，地形崎岖。",
        ["Humic. Rough terrain."] = "潮湿，地形崎岖。",
        ["Rough terrain."] = "地形崎岖。",
        ["Teeming with plant-life."] = "植物繁茂。",
        ["Diverse, teeming with plant-life."] = "物种多样，植被繁茂。",
        ["Diverse, teeming with plant-life"] = "物种多样，植被繁茂。",
        // 71-Gordion (公司大楼)
        ["No land masses. Continual storms."] = "没有陆地，风暴终年不断。",
        ["Where the Company resides."] = "公司总部所在地。",
        ["Where the Company resides"] = "公司总部所在地。",
        ["Where the Company resices."] = "公司总部所在地。",
        ["Where the Company resices"] = "公司总部所在地。",
        // 41-Experimentation (实验)
        ["Arid. Thick haze, worsened by industrial artifacts."] = "干旱，浓雾因工业遗迹而加剧。",
        ["Arid. Low habitability, worsened by industrial artifacts."] = "干旱，宜居性极低，工业遗迹使环境进一步恶化。",
        ["Arid, low habitability. Worsened by industrial artifacts. Not tidally locked."] = "干旱，宜居性极低，工业遗迹使环境进一步恶化。未潮汐锁定。",
        ["Not discovered for quite some time due to its close orbit around gas giant Big Grin. However it appears to have been used in secret."] = "由于轨道紧贴气态巨行星“大笑星”（Big Grin），它曾长期未被发现，但似乎早已被秘密使用。",
        ["Dominated by a few species."] = "由少数物种主导。",
        // 220-Assurance (保障)
        ["Jagged and weathered terrain."] = "地形崎岖，风化严重。",
        ["A younger moon than its twin, featuring jagged and weathered terrain."] = "比其孪生卫星更年轻，地形崎岖且风化严重。",
        ["Similar to its twin moon, 41-Experimentation, featuring far more jagged and weathered terrain."] = "与其孪生卫星 41-Experimentation (实验) 相似，但地形更加崎岖、风化更为严重。",
        ["220-Assurance is far younger than its counterpart. Discovered not long before 41-Experimentation."] = "220-Assurance (保障) 比其孪生卫星年轻得多，发现时间略早于 41-Experimentation (实验)。",
        ["Ecosystem supports territorial behaviour."] = "生态系统孕育了极具领地意识的生物。",
        ["Ecosystem supports territorial behavior."] = "生态系统孕育了极具领地意识的生物。",
        // 56-Vow (誓言)
        ["Humid. Rough terrain. Teeming with plant-life."] = "潮湿，地形崎岖，植物繁茂。",
        ["Humic. Rough terrain. Teeming with plant-life."] = "潮湿，地形崎岖，植物繁茂。",
        ["Vow appears to have been inhabited by several colonies across its continents, but there is now no sign of life, and they have become a mystery."] = "56-Vow (誓言) 的各大陆似乎曾分布着多处殖民地，但如今已毫无生命迹象，其下落成谜。",
        ["A competitive ecosystem supports aggressive lifeforms."] = "竞争激烈的生态系统孕育了极具攻击性的生物。",
        // 21-Offense (进攻)
        ["Believed to have splintered off from its cousin Assurance, Offense features similar jagged and dry conditions but differs in its ecosystem."] = "据信 21-Offense (进攻) 从其近亲 220-Assurance (保障) 分裂而来，同样干旱崎岖，但生态系统截然不同。",
        ["21-Offense is categorized as an asteroid moon and seems to have not existed on its own for more than several hundred years. The industrial artifacts here have suffered damage; it's believed they were built long before 21-Offense was splintered off."] = "21-Offense (进攻) 被归类为小行星卫星，独立存在似乎不过数百年。这里的工业遗迹损毁严重，据推测早在它分裂出来之前便已建成。",
        ["A competitive and toughened ecosystem supports aggressive lifeforms. Travellers to 21-Offense should know it's not for the faint of heart."] = "严酷且竞争激烈的生态系统孕育了好斗的生物。前往 21-Offense (进攻) 的船员需知，这里绝非胆小者之地。",
        // 61-March (三月)
        ["Expansive. Constant rain."] = "地势开阔，常年降雨。",
        ["March undergoes constant drizzling weather. Its terrain is more expansive."] = "61-March (三月) 终年细雨连绵，地势更为开阔。",
        ["This moon is overlooked due to its twin moon, Vow."] = "由于其孪生卫星 56-Vow (誓言) 的存在，这颗卫星常被忽视。",
        // 20-Adamance (坚毅)
        ["A landscape of deep valleys and mountains."] = "深谷与群山交错的地貌。",
        ["Erosion and geographical forces have resulted in a landscape of deep valleys and mountains."] = "侵蚀与地质运动塑造了高山与深谷相间的地貌。",
        ["Adamance is the biggest and oldest of what are colloquially referred to as the \"Green Witches\": Vow, March, and Adamance, which orbit No Service."] = "56-Vow (誓言)、61-March (三月) 与 20-Adamance (坚毅) 共同环绕“无服务”（No Service）运行，俗称“绿女巫”，其中 20-Adamance (坚毅) 是最大、最古老的一颗。",
        ["Home to a lively, diverse ecosystem of smaller-sized omnivores."] = "拥有活跃而多样的小型杂食动物生态系统。",
        ["Adamance is home to a lively, diverse ecosystem of smaller-sized omnivores."] = "20-Adamance (坚毅) 拥有活跃而多样的小型杂食动物生态系统。",
        // 85-Rend (撕裂) & 7-Dine (饕餮)
        ["Frozen, rocky. Its planet orbits a white dwarf star."] = "冰封多岩。其母星围绕一颗白矮星运行。",
        ["Its planet orbits white dwarf star, making for inhospitable, cold conditions. Constant blizzards decrease visibility."] = "其母星环绕一颗白矮星运行，气候严寒且不宜居住。持续不断的暴风雪严重降低了能见度。",
        ["Its planet orbits a white dwarf star, making for inhospitable, cold conditions. Constant blizzards decrease visibility."] = "其母星环绕一颗白矮星运行，气候严寒且不宜居住。持续不断的暴风雪严重降低了能见度。",
        ["Several famous travelers went missing here, giving it some reputation. Their bodies are unlikely to be found due to the planet's conditions."] = "数位知名旅行者曾在此失踪，使这颗卫星声名远扬。受恶劣环境影响，他们的遗体恐怕难以寻回。",
        ["Unlikely for complex life to exist"] = "不太可能存在复杂生命。",
        ["Unlikely for complex life to exist."] = "不太可能存在复杂生命。",
        ["It's highly unlikely for complex life to exist here."] = "这里极不可能存在复杂生命。",
        // 8-Titan (泰坦)
        ["A frozen, flat landscape."] = "冰封而平坦的地貌。",
        ["Frozen, rocky. This moon was mined for resources. It's easy to get lost here."] = "冰封多岩。这颗卫星曾被用于资源开采，在这里很容易迷路。",
        ["Frozen, rocky. It's easy to get lost here."] = "冰封多岩，在这里很容易迷路。",
        ["It looks like this moon was mined for resources. It's easy to get lost within the giant industrial complex. There are many entrances to it littered about the landscape."] = "这颗卫星似乎曾被大规模开采资源。庞大的工业设施内部极易迷路，地表各处散布着诸多入口。",
        ["Dangerous entities have been rumored to take residence in the vast network of tunnels."] = "传闻有危险实体栖息在庞大的地下隧道网络中。",
        ["Dangerous entities rumored to reside in its vast tunnels."] = "传闻有危险实体栖息在庞大的地下隧道中。",
        // 68-Artifice (巧匠)
        ["Waning forests. Abandoned facilities littered across the landscape."] = "森林日渐衰败，废弃设施遍布地表。",
        ["Abandoned facilities are littered across the landscape, which was once teeming with life."] = "这片土地曾经生机勃勃，如今遍布废弃设施。",
        ["Weapons and classified technology has been found at various sites on the surface, dating back at least two hundred years."] = "地表多处发现了武器与机密技术，其历史至少可追溯至两百年前。",
        ["Rumored active machinery left behind."] = "传闻有仍在运转的机械遗留。",
        ["It's rumored that active machinery has been left behind."] = "传闻这里遗留着仍在运转的危险机械。",
        // 5-Embrion (胚胎)
        ["Desolate, made of amethyst."] = "一片荒凉，由紫水晶构成。",
        ["Desolate and flat with unbreathable air, Embrion's surface layer is almost entirely made of amethyst quartz, which is made possible by Embrion's distance to its nearest star and its resulting geothermal activity. The surface of Embrion is scorchingly hot."] = "地形荒凉平坦、空气无法呼吸。由于距最近恒星较近且地热活动剧烈，5-Embrion (胚胎) 的表层几乎全由紫水晶石英构成，地表酷热难耐。",
        ["Embrion was discovered in just the last century. It appears to have been used as a testing ground for Old Birds long before it was officially discovered. As a result of this danger, its status has been marked as Condemned. There are theories that a diverse geothermal ecosystem may be thriving within a vast cave network under Embrion's surface."] = "5-Embrion (胚胎) 直到上个世纪才被发现。早在正式发现之前，这里似乎就被用作“旧鸟”（Old Bird）的试验场，因此被列为禁区（Condemned）。有假说认为，地表之下庞大的洞穴网络中可能繁衍着多样的地热生态系统。",
        ["Embrion is devoid of biological life."] = "5-Embrion (胚胎) 不存在任何生物生命。",
        ["Devoid of biological life."] = "不存在任何生物生命。",
        // 44-Liquidation (清算)
        ["Previously mined for its rich industrial resources, Liquidation is now largely an ocean moon."] = "44-Liquidation (清算) 曾因丰富的工业资源而被大规模开采，如今绝大部分表面已被海洋覆盖。"
    };

    private static readonly Dictionary<string, string> GiMonitorHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SHIP SCRAP:"] = "船内废料：",
        ["SOLD SCRAP:"] = "已售废料：",
        ["SCRAP LEFT:"] = "剩余废料：",
        ["AVERAGE SCRAP:"] = "平均废料：",
        ["COMPANY RATE:"] = "公司收购率：",
        ["OVERTIME ESTIMATE:"] = "预计加班费：",
        ["DOOR POWER:"] = "舱门电力：",
        ["PLAYER HEALTH:"] = "船员生命：",
        ["PLAYERS ALIVE:"] = "存活人数：",
        ["TOTAL DEATHS:"] = "累计死亡：",
        ["DAY'S PROFIT:"] = "当日收益：",
        ["DANGER LEVEL:"] = "危险等级：",
        ["LANDED ON:"] = "已降落于：",
        ["ORBITING:"] = "轨道目标：",
        ["EXTERNAL SCRAP:"] = "外部废料：",
        ["TOTAL QUOTA:"] = "总配额：",
        ["CREDITS:"] = "资金：",
        ["PROFIT QUOTA:"] = "利润配额：",
        ["DEADLINE:"] = "截止期限：",
        ["DAYS LEFT:"] = "剩余天数：",
        ["TIME:"] = "时间：",
        ["WEATHER:"] = "天气："
    };

    private static readonly Dictionary<string, string> GiHealthStates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Healthy"] = "健康",
        ["Injured"] = "受伤",
        ["Badly Injured"] = "重伤",
        ["Near Death"] = "濒死",
        ["Deceased"] = "已阵亡",
        ["Radiant"] = "满血"
    };

    private static readonly Dictionary<string, string> VanillaWeatherWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["None"] = "晴朗",
        ["Clear"] = "晴朗",
        ["Mild"] = "温和",
        ["Rainy"] = "雨天",
        ["Stormy"] = "雷暴",
        ["Foggy"] = "大雾",
        ["Flooded"] = "洪水",
        ["Eclipsed"] = "日食",
        ["DustClouds"] = "沙尘",
        ["Dust Clouds"] = "沙尘",
        ["MeteorShower"] = "流星雨",
        ["Meteor Shower"] = "流星雨"
    };

    private static readonly Dictionary<string, string> ModdedWeatherWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // WeatherRegistry / WeatherTweaks / LethalElementsTheta modded weathers (active when EnableModpackCompat is on)
        ["Heatwave"] = "热浪",
        ["Solar Flare"] = "太阳耀斑",
        ["SolarFlare"] = "太阳耀斑",
        ["Snowfall"] = "降雪",
        ["Blizzard"] = "暴风雪",
        ["Toxic Smog"] = "毒雾",
        ["ToxicSmog"] = "毒雾",
        ["Blackout"] = "停电",
        ["Cloudy"] = "多云",
        ["Earthquakes"] = "地震",
        ["Earthquake"] = "地震",
        ["Forsaken"] = "遗弃之地",
        ["Hallowed"] = "万圣异象",
        ["Hurricane"] = "飓风",
        ["Minefield"] = "雷区",
        ["MajoraMoon"] = "马祖拉之月",
        ["Majora Moon"] = "马祖拉之月",
        ["Majora Chaos"] = "马祖拉混沌",
        ["Eclipsed Flare"] = "日食耀斑",
        ["Aurora Borealis"] = "极光",
        ["Windy"] = "狂风",
        ["Uncertain"] = "未知变化",
        ["Unknown"] = "未知"
    };

    private static readonly Regex VanillaWeatherTokenRegex = new(
        @"\b(Meteor Shower|MeteorShower|Dust Clouds|DustClouds|Eclipsed|Flooded|Stormy|Rainy|Foggy|Clear|Mild|None)\b",
        RegexOptions.IgnoreCase);

    // Longest-first weather token matcher for combined / colored / progressing weather expressions
    // (e.g. "<color=#FF0000>Eclipsed</color> + <color=#0088FF>Flooded</color>", "Foggy > None", "Stormy ?").
    private static readonly Regex ModdedWeatherTokenRegex = new(
        @"\b(Aurora Borealis|Eclipsed Flare|Majora Chaos|Meteor Shower|MeteorShower|Majora Moon|MajoraMoon|Dust Clouds|DustClouds|Solar Flare|SolarFlare|Toxic Smog|ToxicSmog|Earthquakes|Earthquake|Uncertain|Hurricane|Minefield|Heatwave|Blizzard|Snowfall|Blackout|Eclipsed|Forsaken|Hallowed|Flooded|Unknown|Stormy|Cloudy|Rainy|Foggy|Windy|Clear|Mild|None)\b",
        RegexOptions.IgnoreCase);

    private static readonly Dictionary<string, string> PlayerNoteTokens = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Most lazy employee"] = "最懒惰的员工",
        ["The laziest employee"] = "最懒惰的员工",
        ["Most profitable"] = "最会赚钱的员工",
        ["Most paranoid employee"] = "最多疑的员工",
        ["The most paranoid employee"] = "最多疑的员工",
        ["Sustained the most injuries"] = "受伤最多的员工",
        ["Sustained the most injurie"] = "受伤最多的员工",
        ["Dislikes smoke"] = "讨厌烟雾",
        ["The least likely to die next time"] = "下次最有可能生还",
        ["I think this one's a serial killer"] = "我觉得这人像个连环杀手",
        ["Go! Freaky on a Friday night"] = "周五夜晚尽情疯狂"
    };

    private static readonly Dictionary<string, string> KeybindLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["REMAP CONTROLS"] = "修改按键绑定",
        ["REBIND CONTROLLERS"] = "手柄按键绑定",
        ["Push to talk"] = "按键发言",
        ["Walk forward"] = "向前移动",
        ["Walk back"] = "向后移动",
        ["Walk left"] = "向左移动",
        ["Walk right"] = "向右移动",
        ["Jump"] = "跳跃",
        ["Sprint"] = "冲刺",
        ["Crouch"] = "蹲下",
        ["Interact"] = "交互",
        ["Ping scan"] = "扫描",
        ["Item primary use"] = "物品主要操作",
        ["Item secondary use"] = "物品次要操作",
        ["Item tertiary use"] = "物品第三操作",
        ["Item drop"] = "丢弃物品",
        ["Item switch left"] = "切换至左侧物品",
        ["Item switch right"] = "切换至右侧物品",
        ["Utility Slot"] = "工具槽位",
        ["Item inspect"] = "查看物品",
        ["Replace furniture"] = "移动家具",
        ["Turn furniture"] = "旋转家具",
        ["Store furniture"] = "收纳家具",
        ["Dance"] = "跳舞",
        ["Point"] = "指向",
        ["Enable chat"] = "打开聊天",
        ["Submit chat"] = "发送聊天"
    };

    public static bool TryTranslateKeybindLabel(string source, out string translated)
    {
        translated = source;
        if (string.IsNullOrEmpty(source) || source.Length > 96)
            return false;

        string key = source.Trim();
        bool hasColon = key.EndsWith(":", StringComparison.Ordinal);
        string lookup = hasColon ? key.Substring(0, key.Length - 1).TrimEnd() : key;
        if (!KeybindLabels.TryGetValue(lookup, out var cn))
            return false;

        translated = ChineseVariantConverter.ApplyVariant(cn + (hasColon ? "：" : string.Empty));
        return true;
    }

    /// <summary>
    /// Translates the trailing player-count line in QuickMenuManager's lobby header
    /// ("RoomName\nPlayers: 1/10" -> "RoomName\n玩家：1/10") without ever touching the room name.
    /// </summary>
    public static bool TryTranslateLobbyHeader(string? source, out string translated)
    {
        translated = source ?? string.Empty;
        if (string.IsNullOrEmpty(source))
            return false;

        int start = source!.LastIndexOf('\n') + 1;
        string line = source.Substring(start);
        string trimmedLine = line.Trim();

        if (trimmedLine.StartsWith("Players: ", StringComparison.OrdinalIgnoreCase) &&
            IsPlayerCount(trimmedLine.Substring(9)))
        {
            translated = source.Substring(0, start) +
                         ChineseVariantConverter.ApplyVariant("玩家：" + trimmedLine.Substring(9));
            return true;
        }

        if (start == 0 &&
            trimmedLine.StartsWith("CREW (", StringComparison.OrdinalIgnoreCase) &&
            trimmedLine.EndsWith("):", StringComparison.Ordinal) &&
            IsPlayerCount(trimmedLine.Substring(6, trimmedLine.Length - 8)))
        {
            translated = ChineseVariantConverter.ApplyVariant(
                "船员（" + trimmedLine.Substring(6, trimmedLine.Length - 8) + "）：");
            return true;
        }

        if (start == 0 && string.Equals(trimmedLine, "CREW:", StringComparison.OrdinalIgnoreCase))
        {
            translated = ChineseVariantConverter.ApplyVariant("船员：");
            return true;
        }

        return false;
    }


    private static bool IsPlayerCount(string value)
    {
        int slash = value.IndexOf('/');
        if (slash <= 0 || slash == value.Length - 1)
            return false;
        for (int i = 0; i < value.Length; i++)
        {
            if (i != slash && (value[i] < '0' || value[i] > '9'))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Pin-state-aware StunGrenadeItem control tip localization ("Pull pin" vs "Throw grenade").
    /// </summary>
    public static bool TryTranslateGrenadeTip(string? source, bool pinPulled, bool isHomemadeFlashbang, out string translated)
    {
        translated = source ?? string.Empty;
        if (string.IsNullOrWhiteSpace(source) || source!.Length > 160)
            return false;

        string trimmed = source.Trim();
        int colon = trimmed.IndexOf(':');
        if (colon < 0) colon = trimmed.IndexOf('：');
        if (colon <= 0)
            return false;

        string actionPart = trimmed.Substring(0, colon).Trim();
        if (!IsGrenadeAction(actionPart))
            return false;

        string binding = trimmed.Substring(colon + 1).Trim();
        if (binding.Length < 3 || binding[0] != '[' || binding.IndexOf(']') <= 1)
            return false;

        string cnAction = pinPulled && !isHomemadeFlashbang ? "投掷眩晕手雷" : "拔出拉环";
        translated = ChineseVariantConverter.ApplyVariant($"{cnAction} : {binding}");
        return !string.Equals(translated, source, StringComparison.Ordinal);
    }

    private static bool IsGrenadeAction(string action) =>
        action.Equals("Use grenade", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("Use DIY-Flashbang", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("Pull pin", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("Throw grenade", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("Throw DIY-Flashbang", StringComparison.OrdinalIgnoreCase) ||
        action.Equals("扔出 grenade", StringComparison.OrdinalIgnoreCase) ||
        action == "使用眩晕手雷" || action == "投掷眩晕手雷" ||
        action == "使用自制闪光弹" || action == "投掷自制闪光弹" ||
        action == "使用手雷" || action == "使用闪光弹" ||
        action == "拔出拉环" || action == "拔出保险销" || action == "投掷手雷";

    public static bool TryTranslatePlayerNotes(string raw, out string translated)
    {
        translated = raw;
        if (string.IsNullOrEmpty(raw))
            return false;

        int nl = raw.IndexOf('\n');
        string firstLine = (nl < 0 ? raw : raw.Substring(0, nl)).Trim();
        if (!firstLine.Equals("Notes:", StringComparison.OrdinalIgnoreCase) &&
            !firstLine.Equals("Notes：", StringComparison.OrdinalIgnoreCase) &&
            firstLine != "备注：" && firstLine != "备注:")
            return false;

        var lines = raw.Split('\n');
        var sb = new StringBuilder(raw.Length + 16);
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            bool hasCr = lines[i].EndsWith("\r", StringComparison.Ordinal);
            string content = hasCr ? lines[i].Substring(0, lines[i].Length - 1) : lines[i];

            if (i == 0)
            {
                sb.Append(ChineseVariantConverter.ApplyVariant("备注："));
            }
            else
            {
                string trimmedStart = content.TrimStart();
                string note = trimmedStart.StartsWith("*", StringComparison.Ordinal)
                    ? trimmedStart.Substring(1).TrimStart()
                    : trimmedStart;
                string normalized = note.TrimEnd().TrimEnd('.');
                if (PlayerNoteTokens.TryGetValue(normalized, out var cn))
                {
                    int prefixLen = content.Length - note.Length;
                    sb.Append(content.Substring(0, prefixLen));
                    sb.Append(ChineseVariantConverter.ApplyVariant(cn));
                }
                else
                {
                    sb.Append(content);
                }
            }

            if (hasCr) sb.Append('\r');
        }

        translated = sb.ToString();
        return true;
    }

    private static bool TryLookupWeatherRaw(string word, bool includeModded, out string cn)
    {
        if (VanillaWeatherWords.TryGetValue(word, out cn!))
            return true;
        if (includeModded && ModdedWeatherWords.TryGetValue(word, out cn!))
            return true;
        cn = word;
        return false;
    }

    public static bool TryTranslateWeatherWord(string word, out string translated)
    {
        if (TryLookupWeatherRaw(word.Trim(), ModLocaleRegistry.IsModpackCompatEnabled || ModLocaleRegistry.IsWeatherModActive, out var cn))
        {
            translated = ChineseVariantConverter.ApplyVariant(cn);
            return true;
        }
        translated = word;
        return false;
    }

    /// <summary>
    /// Translates single, combined ("Eclipsed + Flooded"), progressing ("Foggy > None"), uncertain ("Rainy ?"),
    /// or rich-text-colored ("&lt;color=#...&gt;Stormy&lt;/color&gt;") weather expressions while leaving tags untouched.
    /// Modded weather names activate automatically when WeatherRegistry/WeatherTweaks/LethalElements is detected or EnableModpackCompat is enabled.
    /// </summary>
    public static string TranslateWeatherExpression(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return raw;

        bool modpack = ModLocaleRegistry.IsModpackCompatEnabled || ModLocaleRegistry.IsWeatherModActive;
        if (TryLookupWeatherRaw(raw.Trim(), modpack, out var exact))
            return ChineseVariantConverter.ApplyVariant(exact);

        var rx = modpack ? ModdedWeatherTokenRegex : VanillaWeatherTokenRegex;

        if (raw.IndexOf('<') < 0)
        {
            string replaced = rx.Replace(raw, m =>
                TryLookupWeatherRaw(m.Value, modpack, out var cn) ? cn : m.Value);
            return string.Equals(replaced, raw, StringComparison.Ordinal)
                ? raw
                : ChineseVariantConverter.ApplyVariant(replaced);
        }

        // Preserve TMP rich-text tags (<color=...>, </color>, etc.) verbatim and translate only text segments
        var sb = new StringBuilder(raw.Length + 16);
        int i = 0;
        bool changed = false;
        while (i < raw.Length)
        {
            int tagStart = raw.IndexOf('<', i);
            int segEnd = tagStart < 0 ? raw.Length : tagStart;
            if (segEnd > i)
            {
                string seg = raw.Substring(i, segEnd - i);
                string rep = rx.Replace(seg, m =>
                    TryLookupWeatherRaw(m.Value, modpack, out var cn) ? cn : m.Value);
                if (!string.Equals(rep, seg, StringComparison.Ordinal))
                    changed = true;
                sb.Append(rep);
            }

            if (tagStart < 0)
                break;

            int tagEnd = raw.IndexOf('>', tagStart + 1);
            if (tagEnd < 0)
            {
                sb.Append(raw, tagStart, raw.Length - tagStart);
                break;
            }

            sb.Append(raw, tagStart, tagEnd - tagStart + 1);
            i = tagEnd + 1;
        }

        return changed ? ChineseVariantConverter.ApplyVariant(sb.ToString()) : raw;
    }


    [ThreadStatic]
    private static bool _inDynamic;

    /// <summary>
    /// Translates pipe-separated or newline-separated control tips (cursorTip, HUD controlTipLines, buildModeControlTip).
    /// </summary>
    public static string TranslateControlTip(string raw)
    {
        if (string.IsNullOrEmpty(raw) || !LocalizationEngine.ContainsAsciiLetter(raw))
            return raw;

        if (raw.IndexOf('\n') >= 0)
        {
            var lines = raw.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = TranslateControlTipSingle(lines[i], allowFallbackTranslate: true);
            return string.Join("\n", lines);
        }

        if (raw.IndexOf('|') >= 0)
        {
            var parts = raw.Split('|');
            for (int i = 0; i < parts.Length; i++)
                parts[i] = " " + TranslateControlTipSingle(parts[i].Trim(), allowFallbackTranslate: true) + " ";
            return string.Join("|", parts).Trim();
        }

        return TranslateControlTipSingle(raw, allowFallbackTranslate: true);
    }

    private static string TranslateControlTipSingle(string line, bool allowFallbackTranslate)
    {
        string trimmed = line.Trim();
        if (trimmed.Length == 0 || !LocalizationEngine.ContainsAsciiLetter(trimmed))
            return line;

        // 1. Direct lookup first (already materialized in active variant)
        if (LocalizationEngine.TryLookupExact(trimmed, out var direct))
            return direct;

        // 1b. Custom/addon regex rules win before built-in dynamic/control-tip partial matching
        if (LocalizationEngine.TryTranslateCustomRegex(trimmed, out var customHit))
            return customHit;

        // 2. Cooldown / Picking lock / Change suit
        var m = CooldownRegex.Match(trimmed);
        if (m.Success)
            return ChineseVariantConverter.ApplyVariant($"[冷却：{m.Groups[1].Value} 秒]");

        m = PickingLockRegex.Match(trimmed);
        if (m.Success)
            return ChineseVariantConverter.ApplyVariant($"正在开锁：{m.Groups[1].Value} 秒");

        m = ChangeSuitRegex.Match(trimmed);
        if (m.Success)
        {
            string suit = m.Groups[1].Value.Trim();
            string suitCn = LocalizationEngine.TryLookupExact(suit, out var s) ? s : suit;
            return ChineseVariantConverter.ApplyVariant("更换服装：") + suitCn;
        }

        // 3. "<Action> : [<Key>] (Hold)?"
        m = ActionKeySuffixRegex.Match(trimmed);
        if (m.Success)
        {
            string action = m.Groups[1].Value.Trim();
            string key = ChineseVariantConverter.ApplyVariant(LocalizeKeycapToken(m.Groups[2].Value, out bool inlineHold));
            string hold = inlineHold || m.Groups[3].Success ? ChineseVariantConverter.ApplyVariant("（长按）") : string.Empty;

            string actionCn = TranslateActionPhrase(action);
            if (!string.Equals(actionCn, action, StringComparison.Ordinal) ||
                !string.Equals(key, m.Groups[2].Value, StringComparison.Ordinal) ||
                m.Groups[3].Success)
                return $"{actionCn} : {key}{hold}";
        }

        // 4. "[<Key>] <Action> (Hold)?"
        m = KeyFirstActionRegex.Match(trimmed);
        if (m.Success)
        {
            string key = ChineseVariantConverter.ApplyVariant(LocalizeKeycapToken(m.Groups[1].Value, out bool inlineHold));
            string action = m.Groups[2].Value.Trim();
            string hold = inlineHold || m.Groups[3].Success ? ChineseVariantConverter.ApplyVariant("（长按）") : string.Empty;

            string actionCn = TranslateActionPhrase(action);
            if (!string.Equals(actionCn, action, StringComparison.Ordinal) ||
                !string.Equals(key, m.Groups[1].Value, StringComparison.Ordinal) ||
                m.Groups[3].Success)
                return $"{key} {actionCn}{hold}";
        }

        // 5. Bracketed status prompt ("[Ship in motion]", "[ Randomize ]", "[Wait for ship to land]")
        m = BracketedStatusRegex.Match(trimmed);
        if (m.Success)
        {
            string leadPad = m.Groups[1].Value;
            string inner = m.Groups[2].Value;
            string trailPad = m.Groups[3].Value;
            if (LocalizationEngine.TryLookupExact(inner, out var innerCn))
                return $"[{leadPad}{innerCn}{trailPad}]";
        }

        return allowFallbackTranslate ? LocalizationEngine.Translate(line) : line;
    }

    private static string LocalizeKeycapToken(string rawKey, out bool inlineHold)
    {
        inlineHold = rawKey.StartsWith("[Hold ", StringComparison.OrdinalIgnoreCase)
            && rawKey.Length > 7 && rawKey.EndsWith("]", StringComparison.Ordinal);
        if (inlineHold)
            rawKey = "[" + rawKey.Substring(6).TrimStart();
        return KeyTokenNormalizeRegex.Replace(rawKey, m =>
        {
            string tok = m.Groups[1].Value.ToLowerInvariant();
            return tok switch
            {
                "lmb" => "[左键]",
                "rmb" => "[右键]",
                "scroll" => "[滚轮]",
                "r-trigger" => "[右扳机]",
                "l-trigger" => "[左扳机]",
                _ => m.Value
            };
        });
    }

    public static bool TryTranslateAirFilterWarning(string raw, out string translated)
    {
        translated = raw;
        if (string.IsNullOrEmpty(raw) ||
            raw.IndexOf("HEALTH RISK", StringComparison.OrdinalIgnoreCase) < 0 ||
            raw.IndexOf("Air filter", StringComparison.OrdinalIgnoreCase) < 0)
            return false;

        var qm = AirFilterQualityRegex.Match(raw);
        if (qm.Success)
        {
            string pct = qm.Groups[1].Value;
            if (!pct.EndsWith("%", StringComparison.Ordinal)) pct += "%";
            translated = ChineseVariantConverter.ApplyVariant(
                $"健康风险！\n空气过滤器已被颗粒物堵塞；\n\n过滤质量：{pct}");
            return true;
        }

        if (raw.IndexOf("Filter inoperative", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            translated = ChineseVariantConverter.ApplyVariant(
                "健康风险！\n空气过滤器已被颗粒物堵塞；\n\n过滤器已失效！");
            return true;
        }

        translated = ChineseVariantConverter.ApplyVariant(
            "健康风险！\n\n空气过滤器已被颗粒物堵塞");
        return true;
    }

    public static bool IsPlanetInfoBlock(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return false;

        return raw.IndexOf("POPULATION:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               raw.IndexOf("CONDITIONS:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               raw.IndexOf("CONDITION:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               raw.IndexOf("HISTORY:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               raw.IndexOf("FAUNA:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               raw.IndexOf("ORBITING:", StringComparison.OrdinalIgnoreCase) >= 0 ||
               raw.IndexOf("CELESTIAL BODY:", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string TranslateActionPhrase(string action)
    {
        if (LocalizationEngine.TryLookupAction(action, out var exact) ||
            LocalizationEngine.TryLookupExact(action, out exact))
            return exact;

        var dt = DropThrowItemRegex.Match(action);
        if (dt.Success)
        {
            string verb = dt.Groups[1].Value.Equals("Drop", StringComparison.OrdinalIgnoreCase) ? "丢弃" : "扔出";
            string item = dt.Groups[2].Value.Trim();
            string itemCn = LocalizationEngine.TryLookupExact(item, out var ic) ? ic : item;
            return $"{verb} {itemCn}";
        }

        var fa = FireAmmoActionRegex.Match(action);
        if (fa.Success)
            return $"开火 {fa.Groups[1].Value}";

        return action;
    }

    /// <summary>
    /// Translates ship map screen / planet dossier text (multi-line), grouping wrapped continuation lines
    /// under each uppercase section label so sentences like "FAUNA: Dominated by a few\nspecies." match cleanly.
    /// </summary>
    public static string TranslatePlanetInfo(string raw)
    {
        if (string.IsNullOrEmpty(raw) || !LocalizationEngine.ContainsAsciiLetter(raw))
            return raw;

        var lines = raw.Split('\n');
        var sb = new StringBuilder(raw.Length + 64);
        int i = 0;
        bool firstOut = true;

        while (i < lines.Length)
        {
            string line = lines[i].TrimEnd('\r');
            string trimmed = line.Trim();

            if (trimmed.Length == 0)
            {
                if (!firstOut) sb.Append('\n');
                firstOut = false;
                sb.Append(line);
                i++;
                continue;
            }

            var pm = PlanetLabelRegex.Match(line);
            if (pm.Success)
            {
                string indent = pm.Groups[1].Value;
                string labelKey = pm.Groups[2].Value;
                var valSb = new StringBuilder(pm.Groups[3].Value.Trim());
                i++;

                // Join wrapped continuation lines that belong to this section (not empty, not a new label),
                // but stop if the current section already holds a complete standalone value (e.g. "FAUNA: Unknown")
                // and the next line is itself an independent known sentence (e.g. "Where the Company resides.").
                while (i < lines.Length)
                {
                    string nextLine = lines[i].TrimEnd('\r');
                    string nextTrimmed = nextLine.Trim();
                    if (nextTrimmed.Length == 0 || PlanetLabelRegex.IsMatch(nextLine))
                        break;

                    string curSoFar = MultiWhitespaceRegex.Replace(valSb.ToString().Trim(), " ");
                    string nextNorm = MultiWhitespaceRegex.Replace(nextTrimmed, " ");
                    bool curIsComplete = curSoFar.Length > 0 &&
                                         (PlanetDescriptions.ContainsKey(curSoFar) ||
                                          curSoFar.EndsWith(".", StringComparison.Ordinal) ||
                                          curSoFar.EndsWith("!", StringComparison.Ordinal) ||
                                          curSoFar.EndsWith("?", StringComparison.Ordinal));
                    bool nextIsStandalone = PlanetDescriptions.ContainsKey(nextNorm) ||
                                            LocalizationEngine.TryLookupExact(nextNorm, out _);
                    if (curIsComplete && nextIsStandalone)
                        break;

                    if (valSb.Length > 0) valSb.Append(' ');
                    valSb.Append(nextTrimmed);
                    i++;
                }

                string val = valSb.ToString().Trim();
                string labelCn = PlanetLabels.TryGetValue(labelKey, out var lc) ? lc : labelKey;
                string valCn = TranslatePlanetFieldValue(labelKey, val);

                if (!firstOut) sb.Append('\n');
                firstOut = false;
                sb.Append(indent);
                sb.Append(ChineseVariantConverter.ApplyVariant($"{labelCn}：{valCn}"));
                continue;
            }

            if (!firstOut) sb.Append('\n');
            firstOut = false;
            string norm = MultiWhitespaceRegex.Replace(trimmed, " ");
            if (PlanetDescriptions.TryGetValue(norm, out var standaloneCn))
            {
                int leadLen = line.Length - line.TrimStart().Length;
                sb.Append(leadLen > 0 ? line.Substring(0, leadLen) : string.Empty);
                sb.Append(ChineseVariantConverter.ApplyVariant(standaloneCn));
            }
            else
            {
                string moonFormatted = LocalizationEngine.FormatMoonName(line);
                if (!string.Equals(moonFormatted, line, StringComparison.Ordinal))
                    sb.Append(moonFormatted);
                else
                    sb.Append(LocalizationEngine.Translate(line));
            }
            i++;
        }

        return sb.ToString();
    }

    private static string ApplyWithPreservedRichTags(string raw, Func<string, string> translator)
    {
        if (string.IsNullOrEmpty(raw))
            return raw;

        int start = 0;
        while (start < raw.Length && raw[start] == '<')
        {
            int end = raw.IndexOf('>', start);
            if (end < 0) break;
            start = end + 1;
        }

        int stop = raw.Length;
        while (stop > start && raw[stop - 1] == '>')
        {
            int open = raw.LastIndexOf('<', stop - 1);
            if (open < start) break;
            stop = open;
        }

        if (start == 0 && stop == raw.Length)
            return translator(raw);

        string inner = raw.Substring(start, stop - start);
        string translated = translator(inner);
        return raw.Substring(0, start) + translated + raw.Substring(stop);
    }

    private static string TranslatePlanetFieldValue(string labelKey, string val)
    {
        if (string.IsNullOrEmpty(val))
            return val;

        if (labelKey.Equals("ORBITING", StringComparison.OrdinalIgnoreCase) ||
            labelKey.Equals("CELESTIAL BODY", StringComparison.OrdinalIgnoreCase) ||
            labelKey.Equals("CELESTIAL_BODY", StringComparison.OrdinalIgnoreCase))
        {
            return ApplyWithPreservedRichTags(val, LocalizationEngine.FormatMoonName);
        }

        if (labelKey.Equals("WEATHER", StringComparison.OrdinalIgnoreCase))
        {
            return TranslateWeatherExpression(val);
        }

        if (labelKey.Equals("HAZARD LEVEL", StringComparison.OrdinalIgnoreCase) ||
            labelKey.Equals("RISK LEVEL", StringComparison.OrdinalIgnoreCase))
        {
            if (val.Equals("Safe", StringComparison.OrdinalIgnoreCase))
                return "安全";
            if (val.Equals("B.. for Bees", StringComparison.OrdinalIgnoreCase))
                return "B……全是蜜蜂";
            if (val.Equals("QUACK", StringComparison.OrdinalIgnoreCase))
                return "嘎嘎";
            if (val.Equals("I see you", StringComparison.OrdinalIgnoreCase))
                return "我看见你了";
            return val.ToUpperInvariant() switch
            {
                "A" => "Ａ",
                "B" => "Ｂ",
                "C" => "Ｃ",
                "D" => "Ｄ",
                "S" => "Ｓ",
                _ => val
            };
        }

        string norm = MultiWhitespaceRegex.Replace(val, " ");
        if (PlanetDescriptions.TryGetValue(norm, out var known))
            return known;

        if (LocalizationEngine.TryLookupExact(norm, out var exact))
            return exact;

        // Dynamic sentence-splitting fallback for multi-sentence/modded planet descriptions
        if (norm.IndexOf(". ", StringComparison.Ordinal) > 0)
        {
            var sentences = norm.Split(new[] { ". " }, StringSplitOptions.RemoveEmptyEntries);
            if (sentences.Length > 1)
            {
                bool anyTranslated = false;
                var joined = new StringBuilder(norm.Length + 16);
                for (int s = 0; s < sentences.Length; s++)
                {
                    string part = sentences[s].Trim();
                    string withDot = part.EndsWith(".", StringComparison.Ordinal) ? part : part + ".";
                    if (PlanetDescriptions.TryGetValue(withDot, out var segCn) ||
                        PlanetDescriptions.TryGetValue(part, out segCn) ||
                        LocalizationEngine.TryLookupExact(withDot, out segCn) ||
                        LocalizationEngine.TryLookupExact(part, out segCn))
                    {
                        joined.Append(segCn);
                        anyTranslated = true;
                    }
                    else
                    {
                        if (joined.Length > 0) joined.Append(' ');
                        joined.Append(withDot);
                    }
                }
                if (anyTranslated)
                    return joined.ToString();
            }
        }

        // Dynamic prefix-status + trailing-sentence fallback (e.g. "Unknown Where the Company resides.")
        int firstSpace = norm.IndexOf(' ');
        if (firstSpace > 0 && firstSpace < norm.Length - 1)
        {
            string head = norm.Substring(0, firstSpace);
            string tail = norm.Substring(firstSpace + 1).Trim();
            if (tail.Length > 0 && PlanetDescriptions.TryGetValue(head, out var headCn))
            {
                string tailCn = PlanetDescriptions.TryGetValue(tail, out var knownTail)
                    ? knownTail
                    : (LocalizationEngine.TryLookupExact(tail, out var exactTail)
                        ? exactTail
                        : LocalizationEngine.Translate(tail));
                if (!string.Equals(tailCn, tail, StringComparison.Ordinal))
                    return $"{headCn}\n{tailCn}";
            }
        }

        return LocalizationEngine.Translate(norm);
    }

    /// <summary>
    /// Translates system chat messages while preserving player names and rich-text tags.
    /// </summary>
    public static string TranslateSystemChat(string raw)
    {
        if (string.IsNullOrEmpty(raw) || !LocalizationEngine.ContainsAsciiLetter(raw))
            return raw;

        if (ModLocaleRegistry.IsBcmActive && BrutalCompanyTranslator.TryTranslateChat(raw, out var brutalChat))
            return brutalChat;

        if (ModLocaleRegistry.IsLguActive && LategameUpgradesTranslator.TryTranslateChat(raw, out var lguChat))
            return lguChat;

        if (ModLocaleRegistry.IsEmergencyDiceActive && EmergencyDiceTranslator.TryTranslateChat(raw, out var edChat))
            return edChat;

        var kb = ChatKickBanReasonRegex.Match(raw);
        if (kb.Success)
        {
            string open = kb.Groups[1].Value;
            string player = kb.Groups[2].Value;
            bool isBan = kb.Groups[3].Value.StartsWith("ban", StringComparison.OrdinalIgnoreCase);
            string reason = LocalizationEngine.Translate(kb.Groups[4].Value.Trim());
            string close = kb.Groups[5].Value;
            string verb = isBan ? "被封禁" : "被踢出";
            return ChineseVariantConverter.ApplyVariant($"{open}{player} 因 {reason} {verb}{close}");
        }

        var sm = ChatSystemSuffixRegex.Match(raw);
        if (sm.Success)
        {
            string open = sm.Groups[1].Value;
            string player = sm.Groups[2].Value;
            string suffix = sm.Groups[3].Value.ToLowerInvariant();
            string close = sm.Groups[4].Value;

            string cnSuffix = suffix switch
            {
                "joined the ship." => "加入了飞船。",
                "started the ship." => "启动了飞船。",
                "disconnected." => "已断开连接。",
                "was left behind." => "被遗留在了星球上。",
                "was kicked." => "已被踢出。",
                "died." => "死亡了。",
                _ => suffix
            };
            return ChineseVariantConverter.ApplyVariant($"{open}{player} {cnSuffix}{close}");
        }

        return LocalizationEngine.Translate(raw);
    }

    /// <summary>
    /// Cleans up dynamic fragments injected by Terminal.TextPostProcess AFTER a Chinese template
    /// was pre-translated in TerminalTextPostProcessPrefix (e.g. [currentDay] weekday names,
    /// "(NEW)" badges on logs/bestiary, "(Locked)" badges).
    /// </summary>
    public static string TranslateTerminalPostProcessResidue(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return raw;

        string s = raw;
        // V81 OTHER repeats the SWITCH description under PING. Our translated
        // command headers already include these explanations. Match full pairs only.
        if (s.IndexOf(">PING [Radar booster name]", StringComparison.Ordinal) >= 0)
        {
            var lines = s.Split('\n');
            int kept = 1;
            for (int i = 1; i < lines.Length; i++)
            {
                string header = lines[kept - 1].TrimEnd('\r');
                string detail = lines[i].TrimEnd('\r');
                if ((header == ">PING [Radar booster name]" && detail == "To switch the player view on the main monitor") ||
                    (header == ">VIEW MONITOR" && detail == "To toggle on/off the main monitor's map cam") ||
                    (header == ">TRANSMIT [message]" && detail == "Transmit a message with the signal translator"))
                {
                    lines[kept - 1] = header + (lines[i].EndsWith("\r", StringComparison.Ordinal) ? "\r" : "");
                    continue;
                }
                lines[kept++] = lines[i];
            }
            s = string.Join("\n", lines, 0, kept);
        }
        if (s.IndexOf(" (NEW)", StringComparison.Ordinal) >= 0)
            s = s.Replace(" (NEW)", ChineseVariantConverter.ApplyVariant("（新）"));

        if (s.IndexOf("(Locked)", StringComparison.Ordinal) >= 0)
            s = s.Replace("(Locked)", ChineseVariantConverter.ApplyVariant("（已锁定）"));

        // Replace standalone English weekdays injected via [currentDay] into Chinese welcome screens
        if (TerminalWeekdayWordRegex.IsMatch(s) && ContainsCjk(s))
        {
            s = TerminalWeekdayWordRegex.Replace(s, m => m.Groups[1].Value switch
            {
                "Monday" => "星期一",
                "Tuesday" => "星期二",
                "Wednesday" => "星期三",
                "Thursday" => "星期四",
                "Friday" => "星期五",
                "Saturday" => "星期六",
                "Sunday" => "星期日",
                _ => m.Value
            });
        }

        return s;
    }

    private static bool ContainsCjk(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c >= '\u4E00' && c <= '\u9FFF')
                return true;
        }
        return false;
    }


    /// <summary>
    /// Fast single-line dynamic fallback called by LocalizationEngine.TranslateCore.
    /// </summary>
    public static bool TryTranslateDynamic(string trimmed, out string result)
    {
        result = trimmed;
        if (_inDynamic)
            return false;

        _inDynamic = true;
        try
        {
            return TryTranslateDynamicCore(trimmed, out result);
        }
        finally
        {
            _inDynamic = false;
        }
    }

    // EmployeeAssignmentsRevived 2.0.1 updates its legacy HUD every time the distance changes.
    // Keep the target lookup exact so arbitrary mod names never enter the dynamic parser.
    private static readonly Regex AssignmentHud = new(
        @"\A(?:FIND THE \[([^\r\n]{1,256})\] MARKED 'ASSIGNMENT TARGET'|FIND AND KILL THE \[([^\r\n]{1,256})\]|FIND AND REPAIR THE BROKEN VALVE)( [0-9]{1,10}m)?\z",
        RegexOptions.None, TimeSpan.FromMilliseconds(50));

    private static readonly Regex HuntProgress = new(
        @"\A(\([0-9]{1,6}/[0-9]{1,6}\)) <color=purple>TARGETS TERMINATED</color>\z",
        RegexOptions.None, TimeSpan.FromMilliseconds(50));

    private static string TargetName(string key) =>
        LocalizationEngine.TryTranslateFastExact(key, out var label) ? label : key;

    private static bool TryTranslateMission(string text, out string result)
    {
        result = text;
        bool tw = Config.LethalChineseConfig.IsTraditional;
        const string reward = "<color=green>REWARD: </color><color=white>";
        const string close = "</color>";
        const string intro = "YOU HAVE BEEN SELECTED BY THE COMPANY FOR ASSIGNMENT, YOU MUST ";
        const string scrap = intro + "COLLECT THE FOLLOWING SCRAP ITEM: [";
        const string hunt = intro + "HUNT AND KILL THE FOLLOWING ENEMY: [";
        const string marker = "] IT WILL BE MARKED AS [ASSIGNMENT TARGET]";
        if (text.StartsWith(reward, StringComparison.Ordinal) && text.EndsWith(close, StringComparison.Ordinal)
            && text.Length > reward.Length + close.Length)
        {
            var item = text.Substring(reward.Length, text.Length - reward.Length - close.Length);
            result = "<color=green>" + (tw ? "獎勵：" : "奖励：") + "</color><color=white>" + TargetName(item) + close;
            return true;
        }
        if (text.StartsWith(intro, StringComparison.Ordinal) && text.EndsWith(marker, StringComparison.Ordinal))
        {
            bool collect = text.StartsWith(scrap, StringComparison.Ordinal);
            if (!collect && !text.StartsWith(hunt, StringComparison.Ordinal)) return false;
            int start = collect ? scrap.Length : hunt.Length;
            if (text.Length <= start + marker.Length) return false;
            var target = TargetName(text.Substring(start, text.Length - start - marker.Length));
            result = "公司指派你" + (collect ? "回收" : tw ? "擊殺" : "击杀")
                + (tw ? "標有 [任務目標] 的 [" : "标有 [任务目标] 的 [") + target + "]。";
            return true;
        }
        if (text.StartsWith("FIND ", StringComparison.Ordinal))
        {
            var m = AssignmentHud.Match(text);
            if (!m.Success) return false;
            result = (m.Groups[1].Success
                ? (tw ? "找到標有「任務目標」的 [" : "找到标有「任务目标」的 [") + TargetName(m.Groups[1].Value) + "]"
                : m.Groups[2].Success
                    ? (tw ? "找到並擊殺 [" : "找到并击杀 [") + TargetName(m.Groups[2].Value) + "]"
                    : tw ? "找到並修好損壞的閥門" : "找到并修好损坏的阀门") + m.Groups[3].Value;
            return true;
        }
        if (text[0] == '(' && text.EndsWith("TARGETS TERMINATED</color>", StringComparison.Ordinal))
        {
            var m = HuntProgress.Match(text);
            if (!m.Success) return false;
            result = m.Groups[1].Value + (tw ? " <color=purple>已擊殺目標</color>" : " <color=purple>已击杀目标</color>");
            return true;
        }
        return false;
    }

    private static bool TryTranslateDynamicCore(string trimmed, out string result)
    {
        result = trimmed;

        const string bagEnd = " inside of the bag!";
        const string store = "Cannot store ";
        const string more = "Cannot store any more ";
        if (trimmed.StartsWith(store, StringComparison.Ordinal) && trimmed.EndsWith(bagEnd, StringComparison.Ordinal))
        {
            bool full = trimmed.StartsWith(more, StringComparison.Ordinal);
            int start = full ? more.Length : store.Length;
            if (trimmed.Length > start + bagEnd.Length)
            {
                string item = TargetName(trimmed.Substring(start, trimmed.Length - start - bagEnd.Length));
                result = (full ? "腰包不能再装入更多" : "腰包无法装入");
                result = ChineseVariantConverter.ApplyVariant(result) + "「" + item + "」！";
                return true;
            }
        }

        if (ModLocaleRegistry.IsHuntdownOrAssignmentsActive &&
            trimmed.Length >= 20 && (trimmed[0] == 'F' || trimmed[0] == 'Y' || trimmed[0] == '<' || trimmed[0] == '(')
            && TryTranslateMission(trimmed, out result))
            return true;

        // Weight unit ("15 lb", "0 lb", "12.5 kg")
        var wm = WeightUnitRegex.Match(trimmed);
        if (wm.Success)
        {
            string unit = wm.Groups[2].Value.Equals("kg", StringComparison.OrdinalIgnoreCase) ? "千克" : "磅";
            result = ChineseVariantConverter.ApplyVariant($"{wm.Groups[1].Value}{unit}{wm.Groups[3].Value}");
            return true;
        }

        // "The Company // Buying at 53%" and "* The Company building //  Buying at 30%."
        var cb = CompanyBuyingRegex.Match(trimmed);
        if (cb.Success)
        {
            string star = cb.Groups[1].Success ? "* " : string.Empty;
            string dot = cb.Groups[1].Success ? "。" : string.Empty;
            result = ChineseVariantConverter.ApplyVariant($"{star}公司大楼 // 当前收购价 {cb.Groups[2].Value}{dot}");
            return true;
        }

        // Vanilla / non-TerminalFormatter store lines: "* Walkie-talkie  //  Price: $10   (20% OFF!)"
        if (trimmed[0] == '*' && trimmed.IndexOf("Price:", StringComparison.OrdinalIgnoreCase) > 0)
        {
            var sc = StoreCatalogLineRegex.Match(trimmed);
            if (sc.Success)
            {
                string rawItem = sc.Groups[2].Value.Trim();
                string displayItem = rawItem;
                if (!ChinesePinyinHelper.ContainsCjk(rawItem) &&
                    LocalizationEngine.TryLookupExact(rawItem, out var cnItem) &&
                    !string.IsNullOrEmpty(cnItem) &&
                    !string.Equals(cnItem, rawItem, StringComparison.OrdinalIgnoreCase))
                {
                    displayItem = $"{rawItem} ({cnItem})";
                }
                string sale = sc.Groups[4].Success ? $"   (立减 {sc.Groups[4].Value}%！)" : string.Empty;
                result = ChineseVariantConverter.ApplyVariant($"{sc.Groups[1].Value}{displayItem}  //  价格：{sc.Groups[3].Value}{sale}");
                return true;
            }
        }

        // Modded HELP descriptions: "To see the list of SellMyScrap v73+ commands."
        if (trimmed.StartsWith("To see the list of ", StringComparison.OrdinalIgnoreCase))
        {
            var hc = HelpCommandsListRegex.Match(trimmed);
            if (hc.Success)
            {
                string subject = hc.Groups[1].Value.Trim();
                if (subject.Equals("other", StringComparison.OrdinalIgnoreCase))
                    result = ChineseVariantConverter.ApplyVariant("查看其他可用终端指令列表。");
                else
                    result = ChineseVariantConverter.ApplyVariant($"查看 {subject} 可用指令列表。");
                return true;
            }
        }

        // "SOLD SCRAP: $0"
        var ss = SoldScrapRegex.Match(trimmed);
        if (ss.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"已售废料：{ss.Groups[1].Value}");
            return true;
        }

        // GeneralImprovements monitor headers & health states
        if (GiMonitorHeaders.TryGetValue(trimmed, out var giHeader))
        {
            result = ChineseVariantConverter.ApplyVariant(giHeader);
            return true;
        }

        if (GiHealthStates.TryGetValue(trimmed, out var giHealth))
        {
            result = ChineseVariantConverter.ApplyVariant(giHealth);
            return true;
        }

        var gm = GiDayRegex.Match(trimmed);
        if (gm.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"第 {gm.Groups[1].Value} 天");
            return true;
        }

        gm = GiQuotaRegex.Match(trimmed);
        if (gm.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"配额 {gm.Groups[1].Value}");
            return true;
        }

        gm = GiDaysWithoutDeathsRegex.Match(trimmed);
        if (gm.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"连续 {gm.Groups[1].Value} 天零伤亡");
            return true;
        }

        gm = GiPageOfRegex.Match(trimmed);
        if (gm.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"第 {gm.Groups[1].Value} / {gm.Groups[2].Value} 页");
            return true;
        }

        gm = GiItemsCountRegex.Match(trimmed);
        if (gm.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"({gm.Groups[1].Value} 件物品)");
            return true;
        }

        gm = GiPercentOffRegex.Match(trimmed);
        if (gm.Success)
        {
            string rawItem = gm.Groups[2].Value.Trim();
            string itemCn = LocalizationEngine.TryLookupExact(rawItem, out var ic) ? ic : rawItem;
            result = ChineseVariantConverter.ApplyVariant($"{gm.Groups[1].Value} 折扣 {itemCn}");
            return true;
        }

        gm = GiSalesCountRegex.Match(trimmed);
        if (gm.Success)
        {
            string colon = gm.Groups[2].Success ? "：" : string.Empty;
            result = ChineseVariantConverter.ApplyVariant($"{gm.Groups[1].Value} 项特惠{colon}");
            return true;
        }

        gm = HudMetricPrefixRegex.Match(trimmed);
        if (gm.Success)
        {
            string key = gm.Groups[1].Value.ToUpperInvariant();
            string label = key switch
            {
                "QUOTA" => "配额：",
                "OVERTIME" => "加班费：",
                "OVERTIME BONUS" => "加班奖励：",
                "OVERTIME ESTIMATE" => "预计加班费：",
                _ => key + "："
            };
            result = ChineseVariantConverter.ApplyVariant(label + gm.Groups[2].Value.TrimStart());
            return true;
        }

        // LobbyControl dynamic notifications
        var lcReq = LobbyControlStructuredRequestRegex.Match(trimmed);
        if (lcReq.Success)
        {
            string tail = lcReq.Groups[3].Success ? "，但队列已满！" : string.Empty;
            result = ChineseVariantConverter.ApplyVariant($"玩家 {lcReq.Groups[1].Value.Trim()}（客户端 {lcReq.Groups[2].Value}）请求连接{tail}");
            return true;
        }

        var lcg = LobbyControlGenericRequestRegex.Match(trimmed);
        if (lcg.Success)
        {
            string tail = lcg.Groups[2].Success ? "，但队列已满！" : string.Empty;
            result = ChineseVariantConverter.ApplyVariant($"玩家 {lcg.Groups[1].Value.Trim()} 请求连接{tail}");
            return true;
        }

        var lcc = LobbyControlConnectingRegex.Match(trimmed);
        if (lcc.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"玩家 {lcc.Groups[1].Value.Trim()} 正在连接");
            return true;
        }

        var lce = LobbyControlExpiredRegex.Match(trimmed);
        if (lce.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"与 {lce.Groups[1].Value.Trim()} 的连接已超时，正在断开！");
            return true;
        }

        var lcp = LobbyControlPlayersConnectingRegex.Match(trimmed);
        if (lcp.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"有 {lcp.Groups[1].Value} 名玩家正在连接！");
            return true;
        }

        var lcsc = LobbyControlStillConnectingRegex.Match(trimmed);
        if (lcsc.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"仍有 {lcsc.Groups[1].Value} 名玩家正在连接！");
            return true;
        }

        var lccDone = LobbyControlCompletedConnectionRegex.Match(trimmed);
        if (lccDone.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"{lccDone.Groups[1].Value.Trim()} 已完成连接");
            return true;
        }

        var lcDc = LobbyControlPlayerDisconnectedRegex.Match(trimmed);
        if (lcDc.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"玩家 {lcDc.Groups[1].Value.Trim()} 已断开连接");
            return true;
        }

        var lcWait = LobbyControlPlayersWaitingRegex.Match(trimmed);
        if (lcWait.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"有 {lcWait.Groups[1].Value} 名玩家正在排队");
            return true;
        }

        var lct = LobbyControlTimeoutWarnRegex.Match(trimmed);
        if (lct.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"房间加载耗时 {lct.Groups[1].Value}ms，但当前连接超时设置仅为 {lct.Groups[2].Value}ms！");
            return true;
        }

        // Hitmarker kill & damage notifications ("Killed Centipede", "Player Killed Crawler", "Centipede -1 HP")
        var hlk = HitmarkerLocalKillRegex.Match(trimmed);
        if (hlk.Success)
        {
            string rawEnemy = hlk.Groups[1].Value.Trim();
            string enemyCn = TryTranslateEnemyName(rawEnemy, out var mapped) ? mapped : rawEnemy;
            result = ChineseVariantConverter.ApplyVariant($"击杀 {enemyCn}");
            return true;
        }

        var hpk = HitmarkerPlayerKillRegex.Match(trimmed);
        if (hpk.Success)
        {
            string player = hpk.Groups[1].Value.Trim();
            string rawEnemy = hpk.Groups[2].Value.Trim();
            if (player.Length > 0 && player.Length <= 48)
            {
                string enemyCn = TryTranslateEnemyName(rawEnemy, out var mapped) ? mapped : rawEnemy;
                result = ChineseVariantConverter.ApplyVariant($"{player} 击杀 {enemyCn}");
                return true;
            }
        }

        var hdmg = HitmarkerDamageRegex.Match(trimmed);
        if (hdmg.Success && TryTranslateEnemyName(hdmg.Groups[1].Value, out var dmgEnemyCn))
        {
            result = ChineseVariantConverter.ApplyVariant($"{dmgEnemyCn} {hdmg.Groups[2].Value}");
            return true;
        }

        // Ship Build Mode hints ("Confirm: [B] | Rotate: [R] | Store: [X]", "Free Rotate: Hold [LeftAlt] | CCW: Hold [LeftShift]")
        var bmMain = BuildModeMainRegex.Match(trimmed);
        if (bmMain.Success)
        {
            string k1 = NormalizeBuildKeyToken(bmMain.Groups[1].Value);
            string k2 = NormalizeBuildKeyToken(bmMain.Groups[2].Value);
            string k3 = NormalizeBuildKeyToken(bmMain.Groups[3].Value);
            result = ChineseVariantConverter.ApplyVariant($"确认摆放: {k1}   |   旋转: {k2}   |   收入仓库: {k3}");
            return true;
        }

        var bmFree = BuildModeFreeRotateRegex.Match(trimmed);
        if (bmFree.Success)
        {
            string freeKey = NormalizeBuildKeyToken(bmFree.Groups[1].Value);
            if (bmFree.Groups[2].Success)
            {
                string ccwKey = NormalizeBuildKeyToken(bmFree.Groups[2].Value);
                result = ChineseVariantConverter.ApplyVariant($"自由旋转: 按住 {freeKey}   |   逆时针旋转: 按住 {ccwKey}");
            }
            else
            {
                result = ChineseVariantConverter.ApplyVariant($"自由旋转: 按住 {freeKey}");
            }
            return true;
        }

        var bmCcw = BuildModeCcwOnlyRegex.Match(trimmed);
        if (bmCcw.Success)
        {
            string ccwKey = NormalizeBuildKeyToken(bmCcw.Groups[1].Value);
            result = ChineseVariantConverter.ApplyVariant($"逆时针旋转: 按住 {ccwKey}");
            return true;
        }

        // "VALUE: $50"
        var vm = ValueRegex.Match(trimmed);
        if (vm.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"价值：{vm.Groups[1].Value}");
            return true;
        }

        // "Cause of death: Bludgeoning"
        var cd = CauseOfDeathRegex.Match(trimmed);
        if (cd.Success)
        {
            string cause = cd.Groups[1].Value.Trim();
            string causeCn = DeathCauses.TryGetValue(cause, out var dc) ? dc : cause;
            result = ChineseVariantConverter.ApplyVariant($"死因：{causeCn}");
            return true;
        }

        // "3 Days Left" / "2 Days"
        var dl = DaysLeftRegex.Match(trimmed);
        if (dl.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"剩余 {dl.Groups[1].Value} 天");
            return true;
        }

        var bd = BareDaysRegex.Match(trimmed);
        if (bd.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"{bd.Groups[1].Value} 天");
            return true;
        }

        // "(1/4 Votes)"
        var vt = VotesRegex.Match(trimmed);
        if (vt.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"（{vt.Groups[1].Value} 票）");
            return true;
        }

        // "Spectating: PlayerName" / "(Spectating: PlayerName)"
        var sp = SpectatingRegex.Match(trimmed);
        if (sp.Success)
        {
            string open = sp.Groups[1].Value == "(" ? "（" : sp.Groups[1].Value;
            string close = sp.Groups[3].Value == ")" ? "）" : sp.Groups[3].Value;
            result = ChineseVariantConverter.ApplyVariant($"{open}正在观战：{sp.Groups[2].Value.Trim()}{close}");
            return true;
        }

        // LoadingInfo dynamic lines ("Players loaded: 1/2", "Random seed: 123456")
        var pl = PlayersLoadedRegex.Match(trimmed);
        if (pl.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"已加载玩家：{pl.Groups[1].Value}");
            return true;
        }

        var rs = RandomSeedRegex.Match(trimmed);
        if (rs.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"随机种子：{rs.Groups[1].Value.Trim()}");
            return true;
        }

        // Lobby header single-line ("Players: 1/10", "CREW (1/4):", "CREW:")
        if (TryTranslateLobbyHeader(trimmed, out var lobbyHeader))
        {
            result = lobbyHeader;
            return true;
        }

        // Save slot ("Days: 4", "File 1")
        var sd = SaveDaysRegex.Match(trimmed);
        if (sd.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"天数：{sd.Groups[1].Value}");
            return true;
        }

        var sf = SaveFileRegex.Match(trimmed);
        if (sf.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"存档 {sf.Groups[1].Value}");
            return true;
        }

        // Challenge collected ("$420 Collected")
        var cc = ChallengeCollectedRegex.Match(trimmed);
        if (cc.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"已收集：{cc.Groups[1].Value.Trim()}");
            return true;
        }

        // End-of-run stats & penalties
        var erd = EndRunDaysRegex.Match(trimmed);
        if (erd.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"在职天数：{erd.Groups[1].Value}");
            return true;
        }

        var ers = EndRunScrapRegex.Match(trimmed);
        if (ers.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"收集废料总值：{ers.Groups[1].Value}");
            return true;
        }

        var erdt = EndRunDeathsRegex.Match(trimmed);
        if (erdt.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"死亡次数：{erdt.Groups[1].Value}");
            return true;
        }

        var erst = EndRunStepsRegex.Match(trimmed);
        if (erst.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"行走步数：{erst.Groups[1].Value}");
            return true;
        }

        var pc = PenaltyCasualtiesRegex.Match(trimmed);
        if (pc.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"{pc.Groups[1].Value} 人阵亡：{pc.Groups[2].Value}");
            return true;
        }

        var pb = PenaltyBodiesRecoveredRegex.Match(trimmed);
        if (pb.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"回收 {pb.Groups[1].Value} 具遗体：{pb.Groups[2].Value}");
            return true;
        }

        var pbp = PenaltyBodiesRecoveredParenRegex.Match(trimmed);
        if (pbp.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"（已回收 {pbp.Groups[1].Value} 具遗体）");
            return true;
        }

        var pt = PenaltyTotalRegex.Match(trimmed);
        if (pt.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"因 {pt.Groups[1].Value} 人阵亡，公司已扣除罚金 {pt.Groups[2].Value}");
            return true;
        }

        // Dynamic "Lost 100% scrap" / "Collected 80% scrap" & "Scrap collected: X/Y - Grade Z"
        var lcs = LostOrCollectedScrapRegex.Match(trimmed);
        if (lcs.Success)
        {
            string verb = lcs.Groups[1].Value.Equals("Lost", StringComparison.OrdinalIgnoreCase) ? "损失" : "回收";
            result = ChineseVariantConverter.ApplyVariant($"{verb} {lcs.Groups[2].Value} 废料");
            return true;
        }

        var scg = ScrapCollectedGradeRegex.Match(trimmed);
        if (scg.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"废料收集：{scg.Groups[1].Value} - 评级 {scg.Groups[2].Value}");
            return true;
        }

        // Dynamic single-line air filter quality ("Filter quality: 100%")
        var afq = AirFilterQualityRegex.Match(trimmed);
        if (afq.Success && trimmed.StartsWith("Filter", StringComparison.OrdinalIgnoreCase))
        {
            string pct = afq.Groups[1].Value;
            if (!pct.EndsWith("%", StringComparison.Ordinal)) pct += "%";
            result = ChineseVariantConverter.ApplyVariant($"过滤质量：{pct}");
            return true;
        }

        // Terminal dynamic scan & delivery lines
        var tsi = TerminalScanInShipRegex.Match(trimmed);
        if (tsi.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"飞船内共有 {tsi.Groups[1].Value} 件物品，总价值 {tsi.Groups[2].Value}。");
            return true;
        }

        var tso = TerminalScanOutsideShipRegex.Match(trimmed);
        if (tso.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"飞船外共有 {tso.Groups[1].Value} 件物品，预估总价值约 {tso.Groups[2].Value}。");
            return true;
        }

        var tir = TerminalItemsOnRouteRegex.Match(trimmed);
        if (tir.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"有 {tir.Groups[1].Value} 件已购物品正在运送途中。");
            return true;
        }

        // LethalLevelLoader & Wesley dynamic route / locked / simulate / discovery lines (formats moon + weather names)
        if ((ModLocaleRegistry.IsLllOrWesleyActive || ModLocaleRegistry.IsModpackCompatEnabled) &&
            TryTranslateLllOrWesleyRouteLine(trimmed, out result))
            return true;

        // OpenBodyCams dynamic price ("Body cam $200")
        var bcp = BodyCamPriceRegex.Match(trimmed);
        if (bcp.Success)
        {
            result = ChineseVariantConverter.ApplyVariant($"执法记录仪 {bcp.Groups[1].Value}");
            return true;
        }

        if (trimmed.StartsWith("Cooldown", StringComparison.OrdinalIgnoreCase))
        {
            var seconds = PlainCooldownRegex.Match(trimmed);
            if (seconds.Success)
            {
                result = ChineseVariantConverter.ApplyVariant($"冷却时间：{seconds.Groups[1].Value} 秒");
                return true;
            }
        }

        // Control tip pattern ("Access terminal : [E]", "Drop Flashlight : [G]", "[Ship in motion]")
        if (trimmed.IndexOf('[') >= 0 && trimmed.IndexOf(']') > 0)
        {
            string tip = TranslateControlTipSingle(trimmed, allowFallbackTranslate: false);
            if (!string.Equals(tip, trimmed, StringComparison.Ordinal))
            {
                result = tip;
                return true;
            }
        }

        // Planet label line ("POPULATION: Abandoned", "Weather: Stormy", "ORBITING: 41 Experimentation")
        if (PlanetLabelRegex.IsMatch(trimmed))
        {
            string p = TranslatePlanetInfo(trimmed);
            if (!string.Equals(p, trimmed, StringComparison.Ordinal))
            {
                result = p;
                return true;
            }
        }

        return false;
    }

    private static bool TryTranslateLllOrWesleyRouteLine(string trimmed, out string result)
    {
        result = trimmed;
        if (trimmed.Length < 12)
            return false;

        char c0 = char.ToUpperInvariant(trimmed[0]);
        if (c0 == 'R')
        {
            var ml = LllRouteLockedRegex.Match(trimmed);
            if (ml.Success)
            {
                string moon = LocalizationEngine.FormatMoonName(ml.Groups[1].Value.Trim());
                result = ChineseVariantConverter.ApplyVariant($"前往 {moon} 的航线目前处于锁定状态。");
                return true;
            }

            var ma = LllRoutingAutopilotBalanceRegex.Match(trimmed);
            if (ma.Success)
            {
                string moon = LocalizationEngine.FormatMoonName(ma.Groups[1].Value.Trim().TrimEnd('.'));
                result = ChineseVariantConverter.ApplyVariant($"正在将自动驾驶目的地设为 {moon}。您当前的余额为 {ma.Groups[2].Value}。");
                return true;
            }
        }
        else if (c0 == 'S')
        {
            var ms = LllSimulatingArrivalRegex.Match(trimmed);
            if (ms.Success)
            {
                string moon = LocalizationEngine.FormatMoonName(ms.Groups[1].Value.Trim());
                result = ChineseVariantConverter.ApplyVariant($"正在模拟抵达 {moon}");
                return true;
            }
        }
        else if (c0 == 'T')
        {
            var mc = LllRouteCostWeatherRegex.Match(trimmed);
            if (mc.Success)
            {
                string moon = LocalizationEngine.FormatMoonName(mc.Groups[1].Value.Trim());
                string rawWeather = mc.Groups[3].Value.Trim();
                string weather = TranslateWeatherExpression(rawWeather);
                if (string.Equals(weather, rawWeather, StringComparison.Ordinal) &&
                    LocalizationEngine.TryLookupExact(rawWeather, out var exactW))
                {
                    weather = exactW;
                }
                result = ChineseVariantConverter.ApplyVariant($"设定航线前往 {moon} 的费用为 {mc.Groups[2].Value}。该星球当前天气为：{weather}。");
                return true;
            }
        }
        else if (ModLocaleRegistry.IsWesleyActive && (c0 == 'D' || c0 == 'F'))
        {
            var md = WesleyDiscoveredMoonRegex.Match(trimmed);
            if (md.Success)
            {
                string prefix = md.Groups[1].Value.StartsWith("F", StringComparison.OrdinalIgnoreCase)
                    ? "已恢复解锁星球："
                    : "发现新航线：";
                string moon = LocalizationEngine.FormatMoonName(md.Groups[2].Value.Trim());
                result = ChineseVariantConverter.ApplyVariant(prefix + moon);
                return true;
            }
        }

        return false;
    }

    private static string NormalizeBuildKeyToken(string rawKey)
    {
        return ModifierKeyTokenRegex.Replace(rawKey, m =>
        {
            return m.Groups[1].Value.ToLowerInvariant() switch
            {
                "leftalt" => "[左Alt]",
                "rightalt" => "[右Alt]",
                "leftshift" => "[左Shift]",
                "rightshift" => "[右Shift]",
                "leftctrl" or "leftcontrol" => "[左Ctrl]",
                "rightctrl" or "rightcontrol" => "[右Ctrl]",
                "lmb" => "[左键]",
                "rmb" => "[右键]",
                "scroll" => "[滚轮]",
                _ => m.Value
            };
        });
    }
}
