using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LethalChinese.Localization;

/// <summary>
/// Display-layer localization for malco-Lategame_Upgrades (MoreShipUpgrades v3.14.3+).
/// Preserves all English terminal commands and internal data fields.
/// </summary>
internal static class LategameUpgradesTranslator
{
    private const string Prefix = "LGU/";

    private static readonly TimeSpan RxTimeout = TimeSpan.FromMilliseconds(50);

    // Upgrade level line header: "LVL 1 - $200:" / "LVL 2 - $300/6 PC - ..."
    private static readonly Regex LevelPrefixRegex = new(
        @"^LVL\s+(?<lvl>\d+)\s*-\s*(?<cost>(?:\$\d+(?:/\d+\s*PC)?|\d+\s*PC))(?<sep>\s*[-:]\s*)(?<body>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RxTimeout);

    private static readonly Regex PricePrefixRegex = new(
        @"^(?<cost>\$\d+(?:/\d+\s*PC)?):\s*(?<body>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled, RxTimeout);

    // Dynamic LGU terminal / UI / HUD format strings
    private static readonly (Regex Pattern, Func<Match, string> Format)[] DynamicRules =
    {
        // Interactive store confirm / error prompts
        (Rx(@"^Do you wish to purchase this upgrade for (\d+) credits\?$"),
            m => $"是否花费 {m.Groups[1].Value} 信用点购买此升级？"),
        (Rx(@"^Do you wish to purchase this upgrade for (\d+) player credits\?$"),
            m => $"是否花费 {m.Groups[1].Value} 玩家点数（PC）购买此升级？"),
        (Rx(@"^You have surpassed the maximum amount of allowed individual upgrades purchased\.\s*\((\d+)\)$"),
            m => $"已达到允许购买的个人升级数量上限（{m.Groups[1].Value}）。"),
        (Rx(@"^Sorted by:\s*Alphabetical\s*\[([^\]]+)\]$"),
            m => $"排序：按名称 [{m.Groups[1].Value}]"),
        (Rx(@"^Sorted by:\s*Price \(Ascending\)\s*\[([^\]]+)\]$"),
            m => $"排序：价格升序 [{m.Groups[1].Value}]"),
        (Rx(@"^Sorted by:\s*Price \(Descending\)\s*\[([^\]]+)\]$"),
            m => $"排序：价格降序 [{m.Groups[1].Value}]"),
        (Rx(@"^Discovered items:\s*(.+)$"),
            m => $"已发现物品：{TranslateItemList(m.Groups[1].Value)}"),

        // ContractApplication prompts
        (Rx(@"^Do you wish to purchase a contract on (.+?) for a price of (\d+) Company credits\?$"),
            m => $"是否花费 {m.Groups[2].Value} 公司信用点接取前往 {LocalizationEngine.FormatMoonName(m.Groups[1].Value)} 的契约任务？"),
        (Rx(@"^Do you wish to purchase a randomized moon contract for a price of (\d+) Company credits\?$"),
            m => $"是否花费 {m.Groups[1].Value} 公司信用点接取随机星球的契约任务？"),
        (Rx(@"^A (.+?) contract has been accepted on the moon (.+?)!(.*)$"),
            m => $"已接取星球 {LocalizationEngine.FormatMoonName(m.Groups[2].Value)} 上的「{TranslateContractName(m.Groups[1].Value)}」契约！{m.Groups[3].Value}"),
        (Rx(@"^A (.+?) contract has been accepted for (.+?)!(.*)$"),
            m => $"已接取星球 {LocalizationEngine.FormatMoonName(m.Groups[2].Value)} 上的「{TranslateContractName(m.Groups[1].Value)}」契约！{m.Groups[3].Value}"),
        (Rx(@"^You currently have a (.+?) contract on (.+?)!$"),
            m => $"你当前已在 {LocalizationEngine.FormatMoonName(m.Groups[2].Value)} 上接取了「{TranslateContractName(m.Groups[1].Value)}」契约！"),
        (Rx(@"^Contracts costs \$(\d+) and you have \$(\d+)$"),
            m => $"契约费用为 ${m.Groups[1].Value}，你当前仅有 ${m.Groups[2].Value}。"),

        // TradePlayerCreditsApplication
        (Rx(@"^Do you wish to trade (\d+) player credits to (.+?)\?$"),
            m => $"是否向 {m.Groups[2].Value} 转账 {m.Groups[1].Value} 玩家点数（PC）？"),

        // CurrencyManager HUD tip
        (Rx(@"^You currently have (\d+) PCs? to use in the upgrade shop\.$"),
            m => $"你当前拥有 {m.Groups[1].Value} 点玩家点数（PC），可用于升级商店。"),

        // CommandParser: Discombobulator, Interns, Quantum, ForceCredits, Load LGU, Scan
        (Rx(@"^You can discombobulate again in (\d+(?:\.\d+)?) seconds\.$"),
            m => $"扰乱器冷却中，还需 {m.Groups[1].Value} 秒后可再次使用。"),
        (Rx(@"^Discombobulator hit (\d+) enemies\.$"),
            m => $"扰乱器已震晕 {m.Groups[1].Value} 个怪物。"),
        (Rx(@"^All clients should now have \$(\d+)$"),
            m => $"已将所有客户端的信用点同步为 ${m.Groups[1].Value}。"),
        (Rx(@"^Failed to parse value (.+?)\.$"),
            m => $"无法解析数值 {m.Groups[1].Value}。"),
        (Rx(@"^Interns cost (\d+) credits and you have (\d+) credits\.$"),
            m => $"雇佣实习生需要 {m.Groups[1].Value} 信用点，你当前仅有 {m.Groups[2].Value} 信用点。"),
        (Rx(@"^We currently cannot provide you with a new intern\. Please try again later\. \((\d+(?:\.\d+)?) seconds\)$"),
            m => $"当前无法派遣新的实习生，请稍后再试（剩余冷却 {m.Groups[1].Value} 秒）。"),
        (Rx(@"^You have depleted your interns for the current moon landing \((\d+) usages\)\. They will be replenished on the next moon landing$"),
            m => $"本次降落的实习生名额已用尽（已用 {m.Groups[1].Value} 次），将在下次降落星球时补充。"),
        (Rx(@"^An intern is being dispatched to replace (.+?) in (\d+(?:\.\d+)?) seconds\.$"),
            m => $"正在派遣实习生顶替 {m.Groups[1].Value}，预计 {m.Groups[2].Value} 秒后抵达。"),
        (Rx(@"^(.+?) is still alive, they can't be replaced with an intern\.$"),
            m => $"{m.Groups[1].Value} 仍然存活，无法使用实习生顶替。"),
        (Rx(@"^Successfully executed intern command for (.+?)!$"),
            m => $"已成功为 {m.Groups[1].Value} 执行实习生顶替指令！"),
        (Rx(@"^(.+?) has been replaced with:$"),
            m => $"{m.Groups[1].Value} 已被以下实习生顶替："),
        (Rx(@"^NAME:\s*(.+)$"),
            m => $"姓名：{m.Groups[1].Value}"),
        (Rx(@"^AGE:\s*(\d+)$"),
            m => $"年龄：{m.Groups[1].Value}"),
        (Rx(@"^IQ:\s*(\d+)$"),
            m => $"智商：{m.Groups[1].Value}"),
        (Rx(@"^INTERESTS:\s*(.+)$"),
            m => $"兴趣爱好：{m.Groups[1].Value}"),
        (Rx(@"^(.+?) HAS BEEN DISPATCHED TO YOUR LOCATION, PLEASE ACQUAINTANCE YOURSELF ACCORDINGLY$"),
            m => $"{m.Groups[1].Value} 已派遣至你的位置，请尽快熟悉新同事。"),
        (Rx(@"^Attempting to overwrite (local|all client's) save data with (.+?)'s save data$"),
            m => $"正在尝试使用 {m.Groups[2].Value} 的存档数据覆盖{(m.Groups[1].Value == "local" ? "本地" : "全部客户端")}存档数据"),
        (Rx(@"^The name (.+?) was not found\. The following names were found:$"),
            m => $"未找到玩家名称「{m.Groups[1].Value}」，当前可选名称如下："),
        (Rx(@"^Unwinding (.+)$"),
            m => $"正在卸载升级：{TranslateUpgradeName(m.Groups[1].Value)}"),
        (Rx(@"^Found (\d+) Hives:$"),
            m => $"已扫描到 {m.Groups[1].Value} 个蜂巢："),
        (Rx(@"^Alive Enemies:\s*(\d+)$"),
            m => $"存活怪物数量：{m.Groups[1].Value}"),
        (Rx(@"^Closest exits to (.+?):$"),
            m => $"距离 {m.Groups[1].Value} 最近的出口："),
        (Rx(@"^Entrances for (.+?):$"),
            m => $"{m.Groups[1].Value} 附近的入口："),
        (Rx(@"^(.+?)\s*-\s*(\d+(?:\.\d+)?) units away\.$"),
            m => $"{m.Groups[1].Value} - 距离 {m.Groups[2].Value} 单位。"),
        (Rx(@"^Successfully reverted back current moon's time by (.+?)\. You currently have (\d+) out of (\d+) usages\.$"),
            m => $"已成功将当前星球时间回溯 {m.Groups[1].Value}。剩余使用次数：{m.Groups[2].Value}/{m.Groups[3].Value}。"),
        (Rx(@"^There is no known data on (.+?)\. Known spirits are:$"),
            m => $"未查询到关于「{m.Groups[1].Value}」的资料。已知恶灵类型如下："),
        (Rx(@"^This command is not available for selected '(.+?)' upgrade\.$"),
            m => $"当前所选的「{TranslateUpgradeName(m.Groups[1].Value)}」升级模式不支持此指令。"),
        (Rx(@"^Reached maximum amount of usages during this moon trip\.\s*(Come back to orbit|Route to a different moon|Finish your current quota) to recharge the disruptor\.$"),
            m => $"本次星球行程的使用次数已达上限。{TranslateQuantumReset(m.Groups[1].Value)}即可为时间扰乱器重新充能。"),

        // HelpTerminalNode dynamic command descriptions (preserve English keywords!)
        (Rx(@"^Revives the selected player in radar with a new employee\. Consumes (\d+) credits for each revive\.$"),
            m => $"派遣新实习生复活雷达当前选中的阵亡队友。每次消耗 {m.Groups[1].Value} 信用点。"),
        (Rx(@"^Consumes (\d+) credits for each contract and will be unable to get another contract til current has expired\.$"),
            m => $"每次接取消耗 {m.Groups[1].Value} 信用点，当前契约结束前无法再次接取。"),
        (Rx(@"^If a moon is specified, it will generate a contract for that moon for the cost of (\d+) Company credits instead\.$"),
            m => $"若指定星球名称，则会花费 {m.Groups[1].Value} 公司信用点在该星球生成契约。"),

        // Items / Charging station / Teleporter / Medkit / NightVision
        (Rx(@"^On cooldown\.\.\.\s*\[(\d+(?:\.\d+)?)s\]$"),
            m => $"冷却中…… [{m.Groups[1].Value}秒]"),
        (Rx(@"^\[Recent intern must (enter the ship|exit the building)(?:\s+first)?\]$"),
            m => $"[新派遣的实习生须先{(m.Groups[1].Value.StartsWith("enter", StringComparison.OrdinalIgnoreCase) ? "返回飞船" : "离开设施")}]"),
        (Rx(@"^MEDKIT\s*-\s*\$(\d+)$"),
            m => $"医疗包 - ${m.Groups[1].Value}"),
        (Rx(@"^Left click to heal yourself for (\d+) health\.$"),
            m => $"点击左键为自己恢复 {m.Groups[1].Value} 点生命值。"),
        (Rx(@"^Can be used (\d+) times\.$"),
            m => $"共可使用 {m.Groups[1].Value} 次。"),
        (Rx(@"^Has a (\d+(?:\.\d+)?)% chance to self destruct on use\.$"),
            m => $"使用时有 {m.Groups[1].Value}% 概率自毁。"),
        (Rx(@"^Blocks all incoming damage, has (\d+) durability\.$"),
            m => $"抵挡所有来袭伤害，耐久度 {m.Groups[1].Value} 点。"),
        (Rx(@"^Grants night vision, pick up and left click to equip\. This will grant night vision for (all|one) players and will (be|not be) lost on death\.$"),
            m => $"提供夜视能力，拾取后点击左键装备。该效果对{(m.Groups[1].Value == "all" ? "全体" : "单名")}玩家生效，且死亡后{(m.Groups[2].Value == "be" ? "会" : "不会")}丢失。"),
        (Rx(@"^The affected item \(Night vision Googles\) has a base drain time to empty of (\d+(?:\.\d+)?) seconds and regeneration time to full of (\d+(?:\.\d+)?) seconds\.$"),
            m => $"夜视仪基础电量耗尽时间为 {m.Groups[1].Value} 秒，充满电恢复时间为 {m.Groups[2].Value} 秒。"),

        // Sick Beats / Bigger Lungs / TZP Buffer / Aluminium Coils sub-bullets
        (Rx(@"^Sick Beats\s*-\s*(.+)$"),
            m => $"劲爆节拍 - {m.Groups[1].Value}"),
        (Rx(@"^Players within a (\d+(?:\.\d+)?) unit radius from an active boombox will have the following effects:$"),
            m => $"距离开启的音响 {m.Groups[1].Value} 单位内的玩家将获得以下增益："),
        (Rx(@"^Movement speed increased by (\d+(?:\.\d+)?)$"),
            m => $"移动速度提高 {m.Groups[1].Value}"),
        (Rx(@"^Damage inflicted increased by (\d+(?:\.\d+)?)$"),
            m => $"造成伤害提高 {m.Groups[1].Value}"),
        (Rx(@"^Incoming Damage multiplied by (\d+(?:\.\d+)?)$"),
            m => $"受到伤害倍率变为 {m.Groups[1].Value}"),
        (Rx(@"^Stamina Regeneration multiplied by (\d+(?:\.\d+)?)$"),
            m => $"体力恢复倍率变为 {m.Groups[1].Value}"),
        (Rx(@"^Also applies on stamina drain overtime \(with the multiplier value of (\d+(?:\.\d+)?)\)$"),
            m => $"同时作用于持续体力消耗（倍率 {m.Groups[1].Value}）"),
        (Rx(@"^Stamina regeneration is increased by (\d+(?:\.\d+)?)%$"),
            m => $"体力恢复速度提高 {m.Groups[1].Value}%"),
        (Rx(@"^Stamina used when jumping is reduced by (\d+(?:\.\d+)?)%$"),
            m => $"跳跃体力消耗降低 {m.Groups[1].Value}%"),
        (Rx(@"^- Increases the buff effect \(movement speed and stamina usage reduction\) by (\d+(?:\.\d+)?)%$"),
            m => $"- 增益效果（移速与省力）提高 {m.Groups[1].Value}%"),
        (Rx(@"^- Decreases the debuff effect \(visual impairment\) by (\d+(?:\.\d+)?)%$"),
            m => $"- 负面效果（视野干扰）降低 {m.Groups[1].Value}%"),
        (Rx(@"^- Increases zap gun's range by (\d+(?:\.\d+)?)%$"),
            m => $"- 电击枪射程提高 {m.Groups[1].Value}%"),
        (Rx(@"^- Stun time increased by (\d+(?:\.\d+)?) seconds$"),
            m => $"- 眩晕持续时间延长 {m.Groups[1].Value} 秒"),
        (Rx(@"^- Decreases the minigame's difficulty by (\d+(?:\.\d+)?)%$"),
            m => $"- 控枪小游戏难度降低 {m.Groups[1].Value}%"),
        (Rx(@"^- Decreases the zap gun's cooldown by (\d+(?:\.\d+)?)%$"),
            m => $"- 电击枪冷却时间缩短 {m.Groups[1].Value}%"),
        (Rx(@"^Broadcasted codes now disable map hazards for (\d+(?:\.\d+)?) seconds\.$"),
            m => $"广播终端代码现在可瘫痪地图陷阱 {m.Groups[1].Value} 秒。"),
        (Rx(@"^On maximum level, applies a (\d+(?:\.\d+)?)% scrap value increase on beehives\.$"),
            m => $"升至满级后，电路蜜蜂蜂巢的废料价值额外提高 {m.Groups[1].Value}%。"),
        (Rx(@"^Drain time:\s*(\d+(?:\.\d+)?) seconds\s*//\s*Regen time:\s*(\d+(?:\.\d+)?) seconds$"),
            m => $"续航耗电：{m.Groups[1].Value} 秒 // 充电恢复：{m.Groups[2].Value} 秒"),
        (Rx(@"^Circuit bees do (\d+(?:\.\d+)?)% of their base damage\.$"),
            m => $"电路蜜蜂造成的伤害降至基础值的 {m.Groups[1].Value}%。"),
        (Rx(@"^Increase damage done with shovels by (\d+(?:\.\d+)?)$"),
            m => $"铲子造成的伤害提高 {m.Groups[1].Value} 点。"),
        (Rx(@"^Lightning has an effective distance of (\d+(?:\.\d+)?) units$"),
            m => $"避雷针有效引雷距离为 {m.Groups[1].Value} 单位。"),

        // DataPCScript terminal minigame (keep LS/CD/MV/survey.db commands in English!)
        (Rx(@"^(.+?) WAS NOT RECOGNIZED AS A COMMAND$"),
            m => $"{m.Groups[1].Value} 不是有效指令"),
        (Rx(@"^(.+?) IS NOT A VALID DIRECTORY$"),
            m => $"{m.Groups[1].Value} 不是有效目录"),
        (Rx(@"^(.+?) IS NOT A FILE OF INTEREST$"),
            m => $"{m.Groups[1].Value} 不是目标文件"),
        (Rx(@"^(.+?) IS NOT A VALID FILE$"),
            m => $"{m.Groups[1].Value} 不是有效文件"),

        // LGU Config dynamic formats (LethalConfig)
        (Rx(@"^Enable (.+?) Upgrade$"),
            m => $"启用「{TranslateUpgradeName(m.Groups[1].Value)}」升级"),
        (Rx(@"^Price of (.+?) Upgrade$"),
            m => $"「{TranslateUpgradeName(m.Groups[1].Value)}」升级价格"),
        (Rx(@"^Alternative name for (.+?) upgrade$"),
            m => $"「{TranslateUpgradeName(m.Groups[1].Value)}」的自定义替代名称"),
        (Rx(@"^Enable scan node of (.+)$"),
            m => $"启用「{TranslateItemOrUpgrade(m.Groups[1].Value)}」的扫描节点"),
        (Rx(@"^Minimum scrap value of a (.+?) sample$"),
            m => $"{TranslateEnemyOrRaw(m.Groups[1].Value)}样本的最低废料价值"),
        (Rx(@"^Maximum scrap value of a (.+?) sample$"),
            m => $"{TranslateEnemyOrRaw(m.Groups[1].Value)}样本的最高废料价值"),
        (Rx(@"^Stun Duration:\s*(\d+(?:\.\d+)?)\s*seconds\.$"),
            m => $"眩晕剩余时长：{m.Groups[1].Value} 秒。"),
        (Rx(@"^Overwrit?ing local save data with the save under player id:\s*(.+)$"),
            m => $"正在使用玩家 ID「{m.Groups[1].Value}」的存档覆盖本地存档数据"),
        (Rx(@"^Press (.+?) to toggle Night Vision!!!$"),
            m => $"按 {m.Groups[1].Value} 开关夜视仪！！！"),
        (Rx(@"^Serial:\s*\[([^\]]+)\]$"),
            m => $"序列号：[{m.Groups[1].Value}]"),
        (Rx(@"^(POLTERGEIST|PHANTOM|WRAITH|BANSHEE|JINN|HANTU|MOROI|MYLING|GORYO|DE OGEN)\s+ALTAR$"),
            m => $"{TranslateSpiritName(m.Groups[1].Value)}祭坛"),
        (Rx(@"^Switch the monitor to target a dead player and enter `intern` into the terminal\. This will cost (\d+) and will replace \(revive\) the dead player with an intern\.$"),
            m => $"将监控切换到阵亡队友并在终端输入 `intern`。消耗 {m.Groups[1].Value} 信用点，即可派遣实习生顶替（复活）该队友。"),
        (Rx(@"^(.+?) is active!$"),
            m => TryLookupScoped(m.Groups[1].Value, out var upg) ? $"升级「{upg}」已激活！" : m.Value),
        (Rx(@"^(.+?) has been disabled!$"),
            m => TryLookupScoped(m.Groups[1].Value, out var upg) ? $"升级「{upg}」已停用！" : m.Value),
    };

    // Upgrade LVL line bodies (matches the part after "LVL X - $Y - " or "LVL X - $Y: ")
    private static readonly (Regex Pattern, Func<Match, string> Format)[] LevelBodyRules =
    {
        (Rx(@"^Stamina Time is (\d+(?:\.\d+)?) units longer$"),
            m => $"体力持续时间延长 {m.Groups[1].Value} 单位"),
        (Rx(@"^You can run (\d+(?:\.\d+)?) units faster$"),
            m => $"奔跑速度提高 {m.Groups[1].Value} 单位"),
        (Rx(@"^Jump (\d+(?:\.\d+)?) units higher\.?$"),
            m => $"跳跃高度提高 {m.Groups[1].Value} 单位。"),
        (Rx(@"^Audible Noise Distance is reduced by (\d+(?:\.\d+)?) units\.?$"),
            m => $"脚步声可听距离缩短 {m.Groups[1].Value} 单位。"),
        (Rx(@"^Stun enemies around your ship for (\d+(?:\.\d+)?) seconds\.?$"),
            m => $"震晕飞船周围的怪物 {m.Groups[1].Value} 秒。"),
        (Rx(@"^Carry weight becomes (\d+(?:\.\d+)?)% of original\.?$"),
            m => $"负重降至原来的 {m.Groups[1].Value}%。"),
        (Rx(@"^Reduces the weight's influence on player's running speed by (\d+(?:\.\d+)?)%$"),
            m => $"降低负重对奔跑速度的影响 {m.Groups[1].Value}%"),
        (Rx(@"^Reduces the weight's influence on player's stamina consumption while running by (\d+(?:\.\d+)?)%$"),
            m => $"降低负重对奔跑体力消耗的影响 {m.Groups[1].Value}%"),
        (Rx(@"^General scan distance increased by (\d+(?:\.\d+)?) units\. Ship and Entrance scan distance increased by (\d+(?:\.\d+)?) units\.?$"),
            m => $"常规扫描距离增加 {m.Groups[1].Value} 单位；飞船与入口扫描距离增加 {m.Groups[2].Value} 单位。"),
        (Rx(@"^Unlocks the `scan hives`, `scan scrap`, `scan doors`, `scan enemies` and `scan player` terminal scan command\.?$"),
            m => "解锁终端扫描指令：`scan hives`、`scan scrap`、`scan doors`、`scan enemies` 与 `scan player`。"),
        (Rx(@"^Scanner can scan scrap( and enemies)? through the walls\.?$"),
            m => $"扫描仪可穿墙扫描废料{(m.Groups[1].Success ? "和怪物" : "")}。"),
        (Rx(@"^Increases max health by (\d+(?:\.\d+)?)\.?$"),
            m => $"生命值上限提高 {m.Groups[1].Value} 点。"),
        (Rx(@"^Collect samples from:$"),
            _ => "可采集以下怪物样本："),
        (Rx(@"^Increases the speed of climbing ladders by (\d+(?:\.\d+)?) units\.?$"),
            m => $"爬梯速度提高 {m.Groups[1].Value} 单位。"),
        (Rx(@"^Moon routing will be (\d+(?:\.\d+)?)% cheaper$"),
            m => $"前往星球的航线费用降低 {m.Groups[1].Value}%"),
        (Rx(@"^The amount of growth increase when the maneater is crying is decreased by (\d+(?:\.\d+)?)%$"),
            m => $"食人虫哭泣时的成长增速降低 {m.Groups[1].Value}%"),
        (Rx(@"^The maximum distance to spot a ""Clay Surgeon"" entity is increased by (\d+(?:\.\d+)?) additional units\.?$"),
            m => $"发现「理发师」实体的最大视野距离额外增加 {m.Groups[1].Value} 单位。"),
        (Rx(@"^Whenever purchasing an item from the Company store, it has (\d+(?:\.\d+)?)% chance of being duplicated when dropped \(without occupying space\)\.?$"),
            m => $"从公司商店购买物品空投落地时，有 {m.Groups[1].Value}% 概率额外复制一件（不占空投位）。"),
        (Rx(@"^The acceleration of the jetpack during flight is increased by (\d+(?:\.\d+)?)%$"),
            m => $"喷气背包飞行加速度提高 {m.Groups[1].Value}%"),
        (Rx(@"^The maximum speed of the jetpack during flight is increased by (\d+(?:\.\d+)?)%$"),
            m => $"喷气背包最高飞行速度提高 {m.Groups[1].Value}%"),
        (Rx(@"^Decreases the rate of battery used on the items by (\d+(?:\.\d+)?)%$"),
            m => $"物品电量消耗速度降低 {m.Groups[1].Value}%"),
        (Rx(@"^Provides charging stations to the radar boosters\. After used, goes on cooldown for (\d+(?:\.\d+)?) seconds$"),
            m => $"为雷达信标加装充电站功能，使用后冷却 {m.Groups[1].Value} 秒"),
        (Rx(@"^Radar boosters will have a recharge cooldown of (\d+(?:\.\d+)?) seconds\.?$"),
            m => $"雷达信标充电冷却时间缩短为 {m.Groups[1].Value} 秒。"),
        (Rx(@"^In case of a full team wipe, each scrap present in the ship has a (\d+(?:\.\d+)?)% chance of not being discarded\.?$"),
            m => $"全员阵亡时，船内每件废料有 {m.Groups[1].Value}% 概率保留不丢失。"),
        (Rx(@"^Damage dealt by the shotgun is increased by (\d+(?:\.\d+)?)$"),
            m => $"霰弹枪造成的伤害提高 {m.Groups[1].Value} 点"),
        (Rx(@"^Shotgun's range and its effective damage ranges are increased by (\d+(?:\.\d+)?)%$"),
            m => $"霰弹枪射程及有效伤害距离提高 {m.Groups[1].Value}%"),
        (Rx(@"^The reload speed of weaponry is increased by (\d+(?:\.\d+)?)%$"),
            m => $"武器装填速度提高 {m.Groups[1].Value}%"),
        (Rx(@"^The lockpicker item is (\d+(?:\.\d+)?)% more efficient \(faster\) at opening up locked doors\.?$"),
            m => $"开锁器开锁效率（速度）提高 {m.Groups[1].Value}%。"),
        (Rx(@"^Upgrades to TZP Inhaler:$"),
            _ => "TZP 吸入剂强化："),
        (Rx(@"^Effectiveness of the Weed Killer item in eradicating plants is increased by (\d+(?:\.\d+)?)%$"),
            m => $"除草剂清除植物的效率提高 {m.Groups[1].Value}%"),
        (Rx(@"^Upgrades to zap gun:$"),
            _ => "电击枪强化："),
        (Rx(@"^Increases the ship's landing speed by (\d+(?:\.\d+)?)%$"),
            m => $"飞船降落速度提高 {m.Groups[1].Value}%"),
        (Rx(@"^Increases the damage resistance to bullets by (\d+(?:\.\d+)?)%$"),
            m => $"对子弹伤害的抗性提高 {m.Groups[1].Value}%"),
        (Rx(@"^Reduces the movement speed loss while crouching by (\d+(?:\.\d+)?)%$"),
            m => $"蹲行时的移速损失降低 {m.Groups[1].Value}%"),
        (Rx(@"^Increases the two handed carry capacity of the player by (\d+(?:\.\d+)?)$"),
            m => $"可同时携带的双手物品上限增加 {m.Groups[1].Value} 件"),
        (Rx(@"^Increases the amount of health regenerated by (\d+(?:\.\d+)?)$"),
            m => $"生命值恢复量提高 {m.Groups[1].Value} 点"),
        (Rx(@"^Increases the damage resistance to explosions by (\d+(?:\.\d+)?)%$"),
            m => $"对爆炸伤害的抗性提高 {m.Groups[1].Value}%"),
        (Rx(@"^Reduces the movement speed change when going through slopes by (\d+(?:\.\d+)?)%$"),
            m => $"在斜坡行走时的移速衰减降低 {m.Groups[1].Value}%"),
        (Rx(@"^Increases the player's interaction range by (\d+(?:\.\d+)?) units\.?$"),
            m => $"玩家交互距离增加 {m.Groups[1].Value} 单位。"),
        (Rx(@"^Increases the player's health regeneration cap by (\d+(?:\.\d+)?)%$"),
            m => $"玩家自动回血上限提高 {m.Groups[1].Value}%"),
        (Rx(@"^Reduces oxygen consumption rate by (\d+(?:\.\d+)?)%$"),
            m => $"氧气消耗速度降低 {m.Groups[1].Value}%"),
        (Rx(@"^Increases interaction speed of the player by (\d+(?:\.\d+)?)%$"),
            m => $"玩家交互速度提高 {m.Groups[1].Value}%"),
        (Rx(@"^Reduces fall damage by (\d+(?:\.\d+)?)%$"),
            m => $"坠落伤害降低 {m.Groups[1].Value}%"),
        (Rx(@"^Reduces the movement debuff when walking on water surfaces by (\d+(?:\.\d+)?)%$"),
            m => $"涉水行走时的减速惩罚降低 {m.Groups[1].Value}%"),
        (Rx(@"^Increases the player's traction to the ground by (\d+(?:\.\d+)?)%$"),
            m => $"角色地面抓地力提高 {m.Groups[1].Value}%"),
        (Rx(@"^Allows safekeeping the following items when teleporting:\s*(.+)$"),
            m => $"传送时可保留以下物品：{TranslateItemList(m.Groups[1].Value)}"),
        (Rx(@"^Reduces the credit loss when leaving a body behind when exiting a moon by (\d+(?:\.\d+)?)%$"),
            m => $"离星时遗留队友遗体的罚金损失降低 {m.Groups[1].Value}%"),
        (Rx(@"^Increases the value of the scrap found in the moons by (\d+(?:\.\d+)?)%\.?$"),
            m => $"星球上发现的废料价值提高 {m.Groups[1].Value}%。"),
        (Rx(@"^Increases the teleporter's speed by (\d+(?:\.\d+)?)%$"),
            m => $"传送器传送速度提高 {m.Groups[1].Value}%"),
        (Rx(@"^Decreases the landed moon's rotation force \(time passing\) by (\d+(?:\.\d+)?)%$"),
            m => $"减缓当前星球自转（时间流逝速度）{m.Groups[1].Value}%"),
        (Rx(@"^(Unlocks 'quantum' command which reverts|Reverts) curret moon's time by (\d+(?:\.\d+)?) hours and can only be used (\d+) times per (moon landing|moon routing|completed quota)$"),
            m => $"{(m.Groups[1].Value.StartsWith("Unlocks", StringComparison.OrdinalIgnoreCase) ? "解锁 `quantum` 指令，可回溯" : "可回溯")}当前星球时间 {m.Groups[2].Value} 小时，每{TranslateQuantumResetPeriod(m.Groups[4].Value)}限用 {m.Groups[3].Value} 次"),
        (Rx(@"^Increases the average amount of scrap spawns by (\d+(?:\.\d+)?) additional items\.?$"),
            m => $"平均废料刷新数量额外增加 {m.Groups[1].Value} 件。"),
        (Rx(@"^Increases the door's hydraulic capacity to remain closed by (\d+(?:\.\d+)?) units$"),
            m => $"飞船防爆门闭合电力耐久提高 {m.Groups[1].Value} 单位"),
        (Rx(@"^Increases the amount of items that can be on sale by (\d+(?:\.\d+)?)$"),
            m => $"商店同时打折商品数量上限增加 {m.Groups[1].Value} 件"),
        (Rx(@"^Guarantees the item sales' percentage to be at least (\d+(?:\.\d+)?)%$"),
            m => $"保证商店打折商品的折扣力度至少为 {m.Groups[1].Value}%"),
    };

    private static Regex Rx(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled, RxTimeout);

    public static bool TryLookupScoped(string key, out string translated)
    {
        if (LocalizationEngine.TryTranslateFastExact(Prefix + key.Trim(), out translated))
            return true;
        translated = key;
        return false;
    }

    public static string TranslateUpgradeName(string rawName)
    {
        string key = rawName.Trim();
        if (key.Length == 0) return rawName;
        if (LocalizationEngine.TryTranslateFastExact(Prefix + key, out var scoped))
            return scoped;
        if (LocalizationEngine.TryTranslateFastExact(key, out var exact))
            return exact;
        return rawName;
    }

    /// <summary>
    /// Translates LGU system chat announcements (upgrade activation/disable &amp; discombobulator stun countdown).
    /// Only invoked for system chat (empty sender), never player messages.
    /// </summary>
    public static bool TryTranslateChat(string raw, out string translated)
    {
        translated = raw;
        if (string.IsNullOrEmpty(raw) || !LocalizationEngine.ContainsAsciiLetter(raw))
            return false;

        string trimmed = raw.Trim();
        var m = Regex.Match(trimmed, @"^(?<open>(?:<color=[^>\r\n]{1,32}>)+)(?<inner>.*?)(?<close>(?:</color>)+)$",
            RegexOptions.IgnoreCase, RxTimeout);
        if (!m.Success)
            return false;

        string open = m.Groups["open"].Value;
        string inner = m.Groups["inner"].Value.Trim();
        string close = m.Groups["close"].Value;

        if (inner.Equals("Effected enemies are no longer stunned!", StringComparison.OrdinalIgnoreCase))
        {
            translated = ChineseVariantConverter.ApplyVariant(open + "受影响的怪物已解除眩晕！" + close);
            return true;
        }

        if (TryTranslateDynamicLine(inner, out var dyn) && !string.Equals(dyn, inner, StringComparison.Ordinal))
        {
            translated = open + dyn + close;
            return true;
        }

        return false;
    }

    public static bool TryTranslateDynamicLine(string trimmed, out string result)
    {
        result = trimmed;
        if (string.IsNullOrEmpty(trimmed) || !LocalizationEngine.ContainsAsciiLetter(trimmed))
            return false;

        // 1. "LVL X - $Y - <body...>"
        if (trimmed.StartsWith("LVL ", StringComparison.OrdinalIgnoreCase))
        {
            var lm = LevelPrefixRegex.Match(trimmed);
            if (lm.Success)
            {
                string lvl = lm.Groups["lvl"].Value;
                string cost = lm.Groups["cost"].Value;
                string body = lm.Groups["body"].Value.Trim();
                if (body.Length == 0)
                {
                    result = ChineseVariantConverter.ApplyVariant($"等级 {lvl} - {cost}：");
                    return true;
                }
                if (TryTranslateLevelBody(body, out var bodyCn))
                {
                    result = ChineseVariantConverter.ApplyVariant($"等级 {lvl} - {cost} - {bodyCn}");
                    return true;
                }
            }
        }

        // 2. "$150: <body...>" (LightningRod / OneTime upgrades)
        if (trimmed[0] == '$')
        {
            var pm = PricePrefixRegex.Match(trimmed);
            if (pm.Success)
            {
                string cost = pm.Groups["cost"].Value;
                string body = pm.Groups["body"].Value.Trim();
                if (body.Length > 0 && TryTranslateDynamicLine(body, out var bodyCn))
                {
                    result = ChineseVariantConverter.ApplyVariant($"{cost}：{bodyCn}");
                    return true;
                }
            }
        }

        // 3. "- <one-time description>"
        if (trimmed.StartsWith("- ", StringComparison.Ordinal))
        {
            string rest = trimmed.Substring(2).Trim();
            if (LocalizationEngine.TryTranslateFastExact(Prefix + "- " + rest, out var scopedBullet) ||
                LocalizationEngine.TryTranslateFastExact(Prefix + rest, out scopedBullet))
            {
                result = "- " + scopedBullet;
                return true;
            }
        }

        // 4. Scoped world-building text with individual/crew variants (normalized lookup)
        if (trimmed.Length >= 40 && TryTranslateWorldBuilding(trimmed, out var loreCn))
        {
            result = loreCn;
            return true;
        }

        // 5. Dynamic regex rules
        for (int i = 0; i < DynamicRules.Length; i++)
        {
            try
            {
                var m = DynamicRules[i].Pattern.Match(trimmed);
                if (m.Success)
                {
                    result = ChineseVariantConverter.ApplyVariant(DynamicRules[i].Format(m));
                    return true;
                }
            }
            catch (RegexMatchTimeoutException) { }
        }

        return false;
    }

    private static bool TryTranslateLevelBody(string body, out string translated)
    {
        translated = body;
        for (int i = 0; i < LevelBodyRules.Length; i++)
        {
            try
            {
                var m = LevelBodyRules[i].Pattern.Match(body);
                if (m.Success)
                {
                    translated = LevelBodyRules[i].Format(m);
                    return true;
                }
            }
            catch (RegexMatchTimeoutException) { }
        }
        return false;
    }

    private static bool TryTranslateWorldBuilding(string text, out string translated)
    {
        translated = text;
        // Exact scoped lookup first (handles all static world-building texts)
        if (LocalizationEngine.TryTranslateFastExact(Prefix + text, out var exact))
        {
            translated = exact;
            return true;
        }

        // Normalized lookup for the 8 upgrades that substitute "you"/"your crew" or level count
        string norm = text
            .Replace("your crew's suit oxigen delivery systems", "{0}")
            .Replace("your suit's oxygen delivery system", "{0}")
            .Replace("proprietary pressure-assisted kneebraces to your crew", "{0}")
            .Replace("a proprietary pressure-assisted kneebrace", "{0}")
            .Replace("could give your crew", "{0}")
            .Replace("can give you", "{0}")
            .Replace("y'all's", "{1}")
            .Replace(" for each of your coworkers.", " {1}.")
            .Replace(" for each of your coworkers", " {1}")
            .Replace("on a metal rod .", "on a metal rod {1}.")
            .Replace("high-performing departments", "high-performing {0}")
            .Replace("high-performing employees", "high-performing {0}")
            .Replace("your crew", "{0}")
            .Replace(" for you,", " for {0},")
            .Replace(" supplies you ", " supplies {0} ")
            .Replace(" instructs you ", " instructs {0} ")
            .Replace(" allows you ", " allows {0} ")
            .Replace(" program, you ", " program, {0} ")
            .Replace(" in your shoes?", " in {1} shoes?");

        norm = Regex.Replace(norm, @"LVL \d+ Certification", "LVL {1} Certification", RegexOptions.None, RxTimeout);
        if (!string.Equals(norm, text, StringComparison.Ordinal) &&
            LocalizationEngine.TryTranslateFastExact(Prefix + norm, out var normCn))
        {
            // Fill {1} if LVL number existed
            var lvlM = Regex.Match(text, @"LVL (\d+) Certification", RegexOptions.None, RxTimeout);
            if (lvlM.Success)
                normCn = normCn.Replace("{1}", lvlM.Groups[1].Value);
            translated = normCn;
            return true;
        }

        return false;
    }

    private static string TranslateContractName(string raw)
    {
        return raw.Trim().ToLowerInvariant() switch
        {
            "data" => "数据窃取",
            "exterminator" => "害虫清剿",
            "extraction" => "人员撤离",
            "exorcism" => "驱魔仪式",
            "defusal" => "拆弹任务",
            _ => raw.Trim()
        };
    }

    private static string TranslateQuantumReset(string raw) => raw.Trim().ToLowerInvariant() switch
    {
        "come back to orbit" => "返回轨道后",
        "route to a different moon" => "切换至其他星球后",
        "finish your current quota" => "完成本期配额后",
        _ => raw
    };

    private static string TranslateQuantumResetPeriod(string raw) => raw.Trim().ToLowerInvariant() switch
    {
        "moon landing" => "次降落",
        "moon routing" => "次航行",
        "completed quota" => "期配额",
        _ => raw
    };

    private static string TranslateItemList(string csv)
    {
        var parts = csv.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            string item = parts[i].Trim();
            if (item.Length == 0) continue;
            if (LocalizationEngine.TryTranslateFastExact(Prefix + item, out var scoped))
                parts[i] = scoped;
            else if (LocalizationEngine.TryTranslateFastExact(item, out var exact))
                parts[i] = exact;
            else
                parts[i] = item;
        }
        return string.Join("、", parts);
    }

    private static string TranslateItemOrUpgrade(string raw)
    {
        string key = raw.Trim();
        if (LocalizationEngine.TryTranslateFastExact(Prefix + key, out var scoped))
            return scoped;
        if (LocalizationEngine.TryTranslateFastExact(key, out var exact))
            return exact;
        return key;
    }

    private static string TranslateEnemyOrRaw(string raw)
    {
        string key = raw.Trim();
        if (LocalizationEngine.TryTranslateFastExact(key, out var exact))
            return exact;
        return key;
    }

    private static string TranslateSpiritName(string raw) => raw.ToUpperInvariant() switch
    {
        "POLTERGEIST" => "骚灵",
        "PHANTOM" => "幻影",
        "WRAITH" => "魅影",
        "BANSHEE" => "女妖",
        "JINN" => "巨灵",
        "HANTU" => "寒魔",
        "MOROI" => "魔洛伊",
        "MYLING" => "鬼婴",
        "GORYO" => "御灵",
        "DE OGEN" => "雾影",
        _ => raw
    };
}
