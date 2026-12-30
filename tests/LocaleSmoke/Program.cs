using System.Text.Json;
using System.Text.RegularExpressions;
using LethalChinese.Config;
using LethalChinese.Localization;

static Dictionary<string, string> ReadLocaleDict(string filePath)
{
    var result = new Dictionary<string, string>(StringComparer.Ordinal);
    using var doc = JsonDocument.Parse(File.ReadAllText(filePath));
    foreach (var prop in doc.RootElement.EnumerateObject())
    {
        if (prop.Name is "_meta" or "_comment" or "_note")
            continue;
        if (prop.Value.ValueKind == JsonValueKind.String)
            result[prop.Name] = prop.Value.GetString()!;
        else if (prop.Value.ValueKind == JsonValueKind.Object)
        {
            foreach (var inner in prop.Value.EnumerateObject())
                if (inner.Value.ValueKind == JsonValueKind.String)
                    result[inner.Name] = inner.Value.GetString()!;
        }
    }
    return result;
}

string root = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? ".");
string[] sources = args.Contains("--stdin")
    ? JsonSerializer.Deserialize<string[]>(Console.In.ReadToEnd().TrimStart('\uFEFF'))!
    : [];
string path = Path.Combine(root, "assets", "locales", "zh-CN");
var actions = JsonSerializer.Deserialize<Dictionary<string, string>>(
    File.ReadAllText(Path.Combine(path, "control-actions.json")))!;
var verbs = actions.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
if (verbs.Count == 0) throw new Exception("Missing action fixtures");

LocalizationEngine.Initialize(root);
if (args.Contains("--audit"))
{
    var candidates = JsonSerializer.Deserialize<string[]>(Console.In.ReadToEnd())!;
    foreach (bool traditional in new[] { false, true })
    {
        LethalChineseConfig.IsTraditional = traditional;
        LethalChineseConfig.Change();
        var missing = candidates.Where(k => LocalizationEngine.Translate(k) == k).ToArray();
        Console.WriteLine((traditional ? "zh-TW" : "zh-CN") + "\t" + JsonSerializer.Serialize(missing));
    }
    return;
}
void Expect(string input, string expected)
{
    var output = LocalizationEngine.Translate(input);
    if (output != expected) throw new Exception($"{input} => {output}, expected {expected}");
}

const string orbit = "Orbiting: 21-Offense";
var previous = LocalizationEngine.Translate(orbit);
LethalChineseConfig.MoonStyle.Value = MoonNameStyle.ChineseOnly;
LethalChineseConfig.Change();
if (previous == LocalizationEngine.Translate(orbit)) throw new Exception("Stale moon cache");
LethalChineseConfig.MoonStyle.Value = MoonNameStyle.Both;
LethalChineseConfig.Change();
Expect(orbit, previous);
if (Plugin.Log.Loads != 1) throw new Exception("Moon style reloaded locale files");

foreach (bool tw in new[] { false, true, false })
{
    LethalChineseConfig.IsTraditional = tw;
    LethalChineseConfig.Change();
    Expect("> Online", tw ? "> 線上" : "> 在线");
    string commands = tw
        ? "輸入 help(幫助/bz) 查指令 | moons(星球/xq) 查航線 | store(商店/sd) 看商店"
        : "输入 help(帮助/bz) 查指令 | moons(星球/xq) 查航线 | store(商店/sd) 看商店";
    Expect("Type help for a list of commands.", commands);
    Expect("Type \"Help\" for a list of commands.", commands);
    Expect("Disconnected due to host shutting down.", tw ? "房主已關閉房間，連線已斷開。" : "房主已关闭房间，连接已断开。");
    Expect("Disconnected due to server shutting down.", tw ? "伺服器已關閉，連線已斷開。" : "服务器已关闭，连接已断开。");
    Expect("Empty Bag: [E]", "清空腰包 : [E]");
    Expect("Empty Bag : [F]", "清空腰包 : [F]");
    Expect("Purchase additional hotbar slot: $125", tw ? "購買一格快捷欄：$125" : "购买一格快捷栏：$125");
    Expect("Current purchased hotbar slots: (1/3)", tw ? "已購買快捷欄格數：(1/3)" : "已购买快捷栏格数：(1/3)");
    Expect("Cannot store Shovel inside of the bag!", tw ? "腰包無法裝入「鏟子」！" : "腰包无法装入「铲子」！");
    Expect("Cannot store any more Mod Gear inside of the bag!", tw ? "腰包不能再裝入更多「Mod Gear」！" : "腰包不能再装入更多「Mod Gear」！");
    Expect("Page [3 / 41]", tw ? "第 [3 / 41] 頁" : "第 [3 / 41] 页");
    Expect("Remaining emote credit balance: $129", tw ? "動作點數餘額：$129" : "动作点数余额：$129");
    Expect("CHARACTERS LEFT: <color=yellow>25</color>", tw ? "剩餘字符：<color=yellow>25</color>" : "剩余字符：<color=yellow>25</color>");
    Expect("Your team's mission: Left 4 Dead 2", tw ? "小隊獵殺目標：求生之路 2" : "小队猎杀目标：求生之路 2");
    Expect("Gangnam style", "Gangnam style");
    Expect("Emotes", "Emotes");
    const string row = "* <color=#CA1111>Gangnam style</color>   //   [Purchased]";
    string store = LocalizationEngine.Translate("[TooManyEmotes]\n\nStore\n---\n" + row + "\n* Mine   //   $75\n* Mod Name   //   $90\n");
    if (!store.Contains(tw ? "動作商店" : "动作商店") ||
        !store.Contains(tw ? "Gangnam style</color>（江南風格）   //   [已購買]" : "Gangnam style</color>（江南风格）   //   [已购买]") ||
        !store.Contains("* Mine（我的）   //   $75") || !store.Contains("* Mod Name   //   $90"))
        throw new Exception("Emote store listing: " + store);
    var receipt = LocalizationEngine.Translate("You have already purchased this emote!\n> [<color=orange>Mine</color>]\n\n");
    if (!receipt.Contains("> [<color=orange>Mine</color>]（我的）")) throw new Exception(receipt);
    var windows = LocalizationEngine.TranslateMultiline("[TooManyEmotes]\r\n\r\nStore\r\n* Mine   //   $75\r\n");
    if (!windows.EndsWith("\r\n* Mine（我的）   //   $75\r\n")) throw new Exception("Store CRLF");
    Expect(row, row);
    Expect("> [Mine]", "> [Mine]");
    Expect("emote Gangnam style", "emote Gangnam style");
    if (EmoteLabels.StoreLine("* Mine   //   $75 chat", false) != "* Mine   //   $75 chat")
        throw new Exception("Invalid store row");
    if (EmoteLabels.Translate("<color=#FF2222>Gangnam style</color> *") !=
        (tw ? "<color=#FF2222>江南風格</color> *" : "<color=#FF2222>江南风格</color> *")
        || EmoteLabels.Translate("SHY\n[5]") != "害羞\n[5]"
        || EmoteLabels.Translate("Favorites [10]") != "收藏 [10]"
        || EmoteLabels.Translate("Mine") != "我的")
        throw new Exception("Wheel label, favorite, counter or key changed");
    var labels = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var kv in ReadLocaleDict(Path.Combine(root, "assets", "locales", "zh-CN", "base-ui.json")))
        labels[kv.Key] = kv.Value;
    foreach (var kv in ReadLocaleDict(Path.Combine(root, "assets", "locales", "zh-CN", "mods", "toomanyemotes.json")))
        labels[kv.Key] = kv.Value;
    Dictionary<string, string>? twOverrides = null;
    if (tw)
    {
        var ovPath = Path.Combine(root, "assets", "locales", "zh-TW", "overrides.json");
        if (File.Exists(ovPath))
            twOverrides = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(ovPath))!;
    }
    const string wheelPrefix = "EmoteWheel/";
    foreach (var (key, cnLabel) in labels.Where(pair => pair.Key.StartsWith(wheelPrefix, StringComparison.Ordinal)))
    {
        var label = tw
            ? (twOverrides != null && twOverrides.TryGetValue(key, out var ov) ? ov : ChineseVariantConverter.ToTraditional(cnLabel))
            : cnLabel;
        var title = key[wheelPrefix.Length..].ToUpperInvariant();
        if (EmoteLabels.Translate($"<color=#AB12CD>{title}</color> *") != $"<color=#AB12CD>{label}</color> *")
            throw new Exception($"Wheel translation failed for {title}");
    }
    const string intro = "YOU HAVE BEEN SELECTED BY THE COMPANY FOR ASSIGNMENT, YOU MUST ";
    const string marker = "] IT WILL BE MARKED AS [ASSIGNMENT TARGET]";
    Expect("ASSIGNMENT:REPAIR VALVE", tw ? "員工任務：修理閥門" : "员工任务：修理阀门");
    Expect("YOU FAILED TO COMPLETE THE ASSIGNMENT. REASON: THE ENEMY WAS NOT KILLED",
        tw ? "任務失敗。原因：未能擊殺目標。" : "任务失败。原因：未能击杀目标。");
    Expect(intro + "COLLECT THE FOLLOWING SCRAP ITEM: [SHOVEL" + marker,
        tw ? "公司指派你回收標有 [任務目標] 的 [鏟子]。" : "公司指派你回收标有 [任务目标] 的 [铲子]。");
    Expect(intro + "HUNT AND KILL THE FOLLOWING ENEMY: [CRAWLER" + marker,
        tw ? "公司指派你擊殺標有 [任務目標] 的 [半身魚]。" : "公司指派你击杀标有 [任务目标] 的 [半身鱼]。");
    Expect("FIND THE [MOD BOX] MARKED 'ASSIGNMENT TARGET' 12m",
        tw ? "找到標有「任務目標」的 [MOD BOX] 12m" : "找到标有「任务目标」的 [MOD BOX] 12m");
    Expect("FIND AND KILL THE [CENTIPEDE]", tw ? "找到並擊殺 [抱臉蟲]" : "找到并击杀 [抱脸虫]");
    Expect("FIND AND REPAIR THE BROKEN VALVE 0m", tw ? "找到並修好損壞的閥門 0m" : "找到并修好损坏的阀门 0m");
    Expect("FIND AND KILL THE [CRAWLER] tomorrow", "FIND AND KILL THE [CRAWLER] tomorrow");
    Expect("target", "target");
    Expect("Your team's mission: Bug Mafia", tw ? "小隊獵殺目標：蟲幫" : "小队猎杀目标：虫帮");
    // Huntdown 1.6.5 uses the same mission name in the terminal and both chat announcements.
    const string missionPrefix = "Your team's mission: ";
    var missions = ReadLocaleDict(Path.Combine(path, "mods", "huntdown.json")).Keys
        .Where(k => k.StartsWith(missionPrefix, StringComparison.Ordinal)).ToArray();
    if (missions.Length < 38) throw new Exception("Missing Huntdown missions");
    foreach (var key in missions)
    {
        var name = key[missionPrefix.Length..];
        var terminal = LocalizationEngine.TranslateMultiline(key);
        var prefix = tw ? "小隊獵殺目標：" : "小队猎杀目标：";
        if (!terminal.StartsWith(prefix, StringComparison.Ordinal) || terminal.Length == prefix.Length)
            throw new Exception("Huntdown terminal: " + key);
        var label = terminal[prefix.Length..];
        var tail = "</color><color=white>" + label + "</color>";
        Expect($"<color=purple>TARGET: </color><color=white>{name}</color>",
            (tw ? "<color=purple>獵殺目標：" : "<color=purple>猎杀目标：") + tail);
        Expect($"<color=red>MISSION FAILED. TARGET WAS: </color><color=white>{name}</color>",
            (tw ? "<color=red>任務失敗。目標是：" : "<color=red>任务失败。目标是：") + tail);
    }
    Expect("<color=green>REWARD: </color><color=white>Mod Item 42</color>",
        (tw ? "<color=green>獎勵：" : "<color=green>奖励：") + "</color><color=white>Mod Item 42</color>");
    Expect("<color=white>TARGET</color>", tw ? "<color=white>獵殺目標</color>" : "<color=white>猎杀目标</color>");
    Expect("(2/15) <color=purple>TARGETS TERMINATED</color>",
        tw ? "(2/15) <color=purple>已擊殺目標</color>" : "(2/15) <color=purple>已击杀目标</color>");
    foreach (string nl in new[] { "\n", "\r\n" })
    {
        var reward = DynamicTranslator.TranslateSystemChat("<color=purple>MISSION COMPLETED</color>" + nl +
            "<color=green>REWARD: </color><color=white>Shovel</color>");
        if (reward != (tw ? "<color=purple>任務完成</color>" : "<color=purple>任务完成</color>") + nl +
            (tw ? "<color=green>獎勵：</color><color=white>鏟子</color>" : "<color=green>奖励：</color><color=white>铲子</color>"))
            throw new Exception("Huntdown reward: " + reward);
    }
    const string retry = "<size=12><color=red>Password Protection:<color=white>\nYou have entered an incorrect password.";
    Expect(retry, retry);
    Expect("None", "晴朗");
    string expectedRetry = tw
        ? "<size=12><color=red>密碼保護：<color=white>\n房間密碼錯誤，請重新輸入。"
        : "<size=12><color=red>密码保护：<color=white>\n房间密码错误，请重新输入。";
    if (LobbyPasswordText.Notification(retry) != expectedRetry ||
        LobbyPasswordText.Notification(expectedRetry) != expectedRetry ||
        LobbyPasswordText.Notification("None") != "None" ||
        LobbyPasswordText.Hint(true) != (tw ? "請輸入房間密碼" : "请输入房间密码") ||
        LobbyPasswordText.Hint(false) != (tw ? "留空則不設密碼" : "留空则不设密码"))
        throw new Exception("LobbyImprovements password dialog");
    const string ping = ">PING [Radar booster name]";
    const string switchDetail = "To switch the player view on the main monitor";
    foreach (var newline in new[] { "\n", "\r\n" })
    {
        var other = ">SWITCH {RADAR}" + newline + switchDetail + newline + newline + ping;
        if (DynamicTranslator.TranslateTerminalPostProcessResidue(other + newline + switchDetail) != other ||
            DynamicTranslator.TranslateTerminalPostProcessResidue(other + newline + switchDetail + "!") != other + newline + switchDetail + "!")
            throw new Exception("Unexpected OTHER command description");
    }
    Expect("Set Plugin Languge", tw ? "設定外掛語言" : "设置插件语言");
    Expect("Show the players info(death or inship)", tw ? "查看玩家狀態（是否死亡、是否在飛船內）" : "查看玩家状态（是否死亡、是否在飞船内）");
    const string queue = "Join Queue is Full !\nQueued connections: 3\nPlease Wait a bit before retrying";
    var message = tw ? "加入隊列已滿！\n正在排隊：3 人\n請稍後再試" : "加入队列已满！\n正在排队：3 人\n请稍后再试";
    Expect("HIGH FEVER DETECTED!", tw ? "偵測到高燒！" : "检测到高烧！");
    Expect("HIGH FEVER DETECTED!!!\nFOREIGN BODIES DETECTED!!!\nIRREGULAR BRAINWAVE DETECTED!!!",
           tw ? "偵測到高燒！！！\n偵測到體內異物！！！\n偵測到腦波異常！！！" : "检测到高烧！！！\n检测到体内异物！！！\n检测到脑波异常！！！");
    Expect(@"HIGH FEVER DETECTED!!!\nFOREIGN BODIES DETECTED!!!\nIRREGULAR BRAINWAVE DETECTED!!!",
           tw ? "偵測到高燒！！！\n偵測到體內異物！！！\n偵測到腦波異常！！！" : "检测到高烧！！！\n检测到体内异物！！！\n检测到脑波异常！！！");
    Expect(queue, message);
    Expect(queue.Replace(": 3", ": 12"), message.Replace("3 人", "12 人"));
    Expect("Queued connections: 3 players", "Queued connections: 3 players");
    Expect("Cooldown: 2.5 sec", tw ? "冷卻時間：2.5 秒" : "冷却时间：2.5 秒");
    Expect("The server host disconnected", tw ? "房主已中斷連線" : "房主已断开连接");
    Expect("Let go : [LMB]", tw ? "鬆手 : [左鍵]" : "松手 : [左键]");
    Expect("  <color=red>High (Default)</color>  ",
           tw ? "  <color=red>高（預設）</color>  " : "  <color=red>高（默认）</color>  ");
    foreach (var raw in new[] { "Drive", "Park", "Fire", "High voltage", "I set Cooldown: 5 sec yesterday", "[TAB]" })
        Expect(raw, raw);

    Expect("DEADLINE:\n3 Days", "截止期限：\n3 天");
    Expect("DEADLINE:\nNOW", "截止期限：\n立即");
    Expect("SOLD SCRAP:\n$0", tw ? "已售廢料：\n$0" : "已售废料：\n$0");
    Expect("NO EXTERNAL SCRAP DETECTED", tw ? "未偵測到外部廢料" : "未检测到外部废料");
    Expect("TIME:\n(PENDING)", tw ? "時間：\n(待定)" : "时间：\n(待定)");
    Expect("DANGER LEVEL:\nLETHAL", tw ? "危險等級：\n致命" : "危险等级：\n致命");
    Expect("DAY'S PROFIT:\n$120", tw ? "當日收益：\n$120" : "当日收益：\n$120");
    Expect("TOTAL DEATHS:\n3", tw ? "累計死亡：\n3" : "累计死亡：\n3");
    Expect("PLAYERS ALIVE:\n4", tw ? "存活人數：\n4" : "存活人数：\n4");
    Expect("ZERO DEATHS (YET)", tw ? "暫零傷亡" : "暂零伤亡");
    Expect("PROFIT\nQUOTA:\n$0 /\n$276", tw ? "利潤\n配額：\n$0 /\n$276" : "利润\n配额：\n$0 /\n$276");
    Expect("Invite-only", tw ? "僅限邀請" : "仅限邀请");
    Expect("Cadavers", tw ? "屍花" : "尸花");
    Expect("Cadaver", tw ? "屍花" : "尸花");
    Expect("Cadaver Bloom", tw ? "屍花" : "尸花");
    Expect("CadaverHUD", tw ? "屍花感染 HUD" : "尸花感染 HUD");
    Expect("Body of Alan", tw ? "Alan 的屍體" : "Alan 的尸体");
    Expect("Challenge Moon 42-Alpha Results", tw ? "挑戰星球 42-Alpha 結算" : "挑战星球 42-Alpha 结算");
    Expect("Casualties (2): -40%", tw ? "傷亡 (2)：-40%" : "伤亡 (2)：-40%");
    Expect("Kick out Alan?", tw ? "確認踢出 Alan？" : "确认踢出 Alan？");
    Expect("There are 14 objects inside the ship and cruiser, totalling at an exact value of $850.",
        tw ? "飛船與巡航車內共有 14 件物品，總值 $850。" : "飞船与巡航车内共有 14 件物品，总值 $850。");
    Expect("Alan started the ship.", tw ? "Alan 啟動了飛船。" : "Alan 启动了飞船。");
    Expect("Large axle collected!", "已收集 Large axle！");
    Expect("Press [B] to rearrange objects in your ship and [X] to confirm.",
        tw ? "按 [B] 重新擺放飛船內物品，按 [X] 確認。" : "按 [B] 重新摆放飞船内物品，按 [X] 确认。");
    Expect("[CoilHeadStare]", tw ? "[彈簧頭凝視]" : "[弹簧头凝视]");
    Expect("Found an Issue? <color=#007fd4><u><link=\"issue\">Click here</link></u></color>",
        tw ? "發現問題？<color=#007fd4><u><link=\"issue\">點此回報</link></u></color>"
           : "发现问题？<color=#007fd4><u><link=\"issue\">点此反馈</link></u></color>");
    Expect("I saw SOLD SCRAP: $0", "I saw SOLD SCRAP: $0");
    Expect("DUE: $650", tw ? "應繳金額：$650" : "应缴金额：$650");
    Expect("I said DUE: $650", "I said DUE: $650");
    Expect("The server host is playing on version 81 while you are on version 80.",
        tw ? "房主的版本為 81，你的版本為 80。" : "房主的版本为 81，你的版本为 80。");
    Expect("Do you want to delete\nFile 2?", tw ? "確定要刪除\n存檔 2 嗎？" : "确定要删除\n存档 2 吗？");
    Expect("Do you want to delete File 2?", tw ? "確定要刪除存檔 2 嗎？" : "确定要删除存档 2 吗？");
    Expect("File 2", tw ? "存檔 2" : "存档 2");
    Expect("Welcome to\n220-Assurance", tw ? "歡迎來到\n220-Assurance" : "欢迎来到\n220-Assurance");
    Expect("[General]", tw ? "[一般]" : "[常规]");
    Expect("GAME START CANCELLED", tw ? "已取消開始遊戲" : "已取消开始游戏");
    Expect("1 Players Connecting!!", tw ? "有 1 名玩家正在連接！" : "有 1 名玩家正在连接！");
    Expect("there are still 1 Players connecting!!\n", tw ? "仍有 1 名玩家正在連接！\n" : "仍有 1 名玩家正在连接！\n");
    Expect("Late-Join SYSTEM", tw ? "中途加入系統" : "中途加入系统");
    Expect("Killed Centipede", tw ? "擊殺 抱臉蟲" : "击杀 抱脸虫");
    Expect("Alan Killed Crawler", tw ? "Alan 擊殺 半身魚" : "Alan 击杀 半身鱼");
    Expect("Killed Spring", tw ? "擊殺 彈簧頭" : "击杀 弹簧头");
    Expect("Flowerman -1 HP", "小黑 -1 HP");
    Expect("Search Mods", tw ? "搜尋模組" : "搜索模组");
    Expect("Search Configs", tw ? "搜尋設定" : "搜索配置");
    Expect("Confirm: [B]   |   Rotate: [R]   |   Store: [X]\nFree Rotate: Hold [LeftAlt]  |  CCW: Hold [LeftShift]",
        tw ? "確認擺放: [B]   |   旋轉: [R]   |   收入倉庫: [X]\n自由旋轉: 按住 [左Alt]   |   逆時針旋轉: 按住 [左Shift]"
           : "确认摆放: [B]   |   旋转: [R]   |   收入仓库: [X]\n自由旋转: 按住 [左Alt]   |   逆时针旋转: 按住 [左Shift]");
    Expect("Free Rotate: Hold [LeftAlt]", tw ? "自由旋轉: 按住 [左Alt]" : "自由旋转: 按住 [左Alt]");
    Expect("CCW: Hold [LeftShift]", tw ? "逆時針旋轉: 按住 [左Shift]" : "逆时针旋转: 按住 [左Shift]");
    Expect("Modified 2 item(s) that requires a restart.",
        tw ? "已修改 2 項需要重新啟動遊戲才能生效的設定。" : "已修改 2 项需要重启游戏才能生效的配置。");
    Expect("Masked Mimic Player Cosmetics", tw ? "面具人模仿玩家妝容" : "面具人模仿玩家妆容");
    Expect("LIMITED TIME ONLY!", tw ? "限時搶購！" : "限时抢购！");
    Expect("AVAILABLE NOW!", tw ? "現已開售！" : "现已开售！");
    Expect("CURES CANCER!", "包治百病！");
    Expect("NO WAY!", tw ? "絕無僅有！" : "绝无仅有！");
    Expect("ShowRecovery", tw ? "顯示回收進度" : "显示回收进度");
    Expect("Show animated round results.", tw ? "顯示本局結算動畫。" : "显示本局结算动画。");
    Expect("40% OFF!", tw ? "立減 40%！" : "立减 40%！");
    Expect("Join LAN Server:", tw ? "加入區域網路伺服器：" : "加入局域网服务器：");
    Expect("No Reason Specified", tw ? "未說明原因" : "未说明原因");
    Expect("Ban", tw ? "封鎖" : "封禁");
    Expect("Color Picker", "取色器");
    Expect("Hex:", tw ? "十六進位：" : "十六进制：");
    Expect("Enemy -1 HP", tw ? "敵人 -1 生命值" : "敌人 -1 生命值");
    Expect("Eject : [E]", tw ? "彈射 : [E]" : "弹射 : [E]");
    Expect("Locker", tw ? "儲物櫃" : "储物柜");
    Expect("Football", "足球");
    Expect("FOOTBALL WANTS TO PLAY", tw ? "足球想和你玩遊戲" : "足球想和你玩游戏");
    Expect("Don't Stop Running!", tw ? "別停下，快跑！" : "别停下，快跑！");
    Expect("You have 5.5 seconds left.", tw ? "還剩 5.5 秒" : "还剩 5.5 秒");
    Expect("[ Football says... \"play my game\" ]", tw ? "[ 足球說……「來玩我的遊戲吧」 ]" : "[ 足球说……“来玩我的游戏吧” ]");
    Expect("Scientific name: Cophinus-Custodi", tw ? "學名：Cophinus-Custodi（儲物櫃）" : "学名：Cophinus-Custodi（储物柜）");
    Expect("显示尸体感染进度，并提供原版 HUD、布局和截图测试选项。HUD 测试显示可在游戏内实时切换。",
        tw ? "顯示屍花感染進度，並提供原版 HUD、佈局和截圖測試選項。HUD 測試顯示可在遊戲內即時切換。"
           : "显示尸花感染进度，并提供原版 HUD、布局和截图测试选项。HUD 测试显示可在游戏内实时切换。");
    Expect("Blep2","Blep2"); // Unknown identifier, keep verbatim pending UI evidence.

    // --- BrutalCompanyMinus & BrutalCompanyMinusExtraReborn compatibility tests ---
    {
        // 1. Vanilla BCM <br> panel
        string bcmPanel = "<br>Events:<br>-<color=#FF0000>Nightmare facility</color><br>-<color=#00FF00>Everything is on sale!!!!</color><br>Difficulty: <color=#008000>Medium</color><br> -Difficulty:  <color=#008000>22.5</color><br> -Day:        <color=#00FF00>+5.0</color><br><br>Other:<br> -Scrap Value: x1.25<br> -Scrap Amount: x1.10<br> -Bonus enemy hp: +2";
        string bcmOut = LocalizationEngine.Translate(bcmPanel);
        if (!bcmOut.Contains(tw ? "隨機事件：" : "随机事件：") ||
            !bcmOut.Contains("<color=#FF0000>" + (tw ? "噩夢設施" : "噩梦设施") + "</color>") ||
            !bcmOut.Contains("<color=#00FF00>" + (tw ? "全場大甩賣！！！！" : "全场大甩卖！！！！") + "</color>") ||
            !bcmOut.Contains(tw ? "當前難度：" : "当前难度：") ||
            !bcmOut.Contains("<color=#008000>中等</color>") ||
            !bcmOut.Contains(tw ? " -廢料價值：" : " -废料价值：") ||
            !bcmOut.Contains(tw ? " -怪物額外血量：" : " -怪物额外血量："))
            throw new Exception("BCM panel failed: " + bcmOut);

        // 2. BCMER fully-colored long <br> panel (> 2048 chars test via repeating event lines + EventType Chances)
        var bcmerSb = new System.Text.StringBuilder();
        bcmerSb.Append("<br><color=#00FF00>EventType Chances:</color><br> <color=#00FF00>-</color><color=#8B008B>Insane</color><color=#00FF00>:   1.5%</color><br> <color=#00FF00>-</color><color=#FF0000>Bad</color><color=#00FF00>:      25.0%</color><br><color=#00FF00>Difficulty:</color> <color=#FF0000>Hard</color><br><color=#00FF00> -Difficulty:</color>  <color=#FF0000>35.0</color><br><color=#00FF00> -Heat:      </color><color=#FF0000>+12.0</color><br><color=#00FF00>Events:</color>");
        for (int i = 0; i < 45; i++)
            bcmerSb.Append("<br><color=#00FF00>-</color><color=#FF0000>You are going to want to burn this facility down.</color>");
        string bcmerPanel = bcmerSb.ToString();
        if (bcmerPanel.Length <= 2048) throw new Exception("Expected BCMER panel > 2048 chars");
        string bcmerOut = LocalizationEngine.Translate(bcmerPanel);
        if (!bcmerOut.Contains(tw ? "事件類型機率：" : "事件类型概率：") ||
            !bcmerOut.Contains("<color=#8B008B>" + (tw ? "瘋狂" : "疯狂") + "</color>") ||
            !bcmerOut.Contains("<color=#FF0000>" + (tw ? "困難" : "困难") + "</color>") ||
            !bcmerOut.Contains(tw ? " -熱度：" : " -热度：") ||
            !bcmerOut.Contains(tw ? "你會恨不得把整座設施一把火燒光。" : "你会恨不得把整座设施一把火烧光。"))
            throw new Exception("BCMER long panel failed: " + bcmerOut.Substring(0, Math.Min(400, bcmerOut.Length)));

        // 3. BCM/BCMER system chat announcements
        string chatEv = DynamicTranslator.TranslateSystemChat("<color=#FFFFFF>Events:</color>");
        if (chatEv != "<color=#FFFFFF>" + (tw ? "隨機事件：" : "随机事件：") + "</color>")
            throw new Exception("BCM chat header failed: " + chatEv);
        string chatDesc = DynamicTranslator.TranslateSystemChat("<color=#FF0000>Your neck tingles...</color>");
        if (chatDesc != "<color=#FF0000>" + (tw ? "你的後頸一陣發涼……" : "你的后颈一阵发凉……") + "</color>")
            throw new Exception("BCM chat event desc failed: " + chatDesc);
        string chatDue = DynamicTranslator.TranslateSystemChat("<color=#FF0000>Since you lack credits to pay the full fee, you will be due </color><color=#800000>120</color><color=#FF0000> on the next shipment.</color>");
        if (!chatDue.Contains(tw ? "信用點不足" : "信用点不足") || !chatDue.Contains("<color=#800000>120</color>"))
            throw new Exception("BCM chat fee failed: " + chatDue);

        // 4. BCM/BCMER HUD & terminal commands
        Expect("BOMBARDMENT IN 15 SECONDS", tw ? "15 秒後開始炮火轟炸" : "15 秒后开始炮火轰炸");
        Expect("Format: (xScrapValue, xScrapAmount)", tw ? "格式：(×廢料價值, ×廢料數量)" : "格式：(×废料价值, ×废料数量)");
        Expect("Arachnophobia will now be forced to occur.", tw ? "已強制安排事件 Arachnophobia 於次日觸發。" : "已强制安排事件 Arachnophobia 于次日触发。");
        Expect("There are 15 items outside the ship, totaling a total of 640 altogether.",
            tw ? "飛船船外共有 15 件物品，總價值 640。" : "飞船船外共有 15 件物品，总价值 640。");
        string metaDesc = LocalizationEngine.Translate("[Descriptions]: Nightmare facility|I recommend bringing a vacuum cleaner.");
        if (!metaDesc.Contains(tw ? "噩夢設施" : "噩梦设施") || !metaDesc.Contains(tw ? "吸塵器" : "吸尘器"))
            throw new Exception("BCM MEVENTS descriptions failed: " + metaDesc);
        Expect("MHELP     Provides help information for commands.",
            tw ? "MHELP     顯示隨機事件指令的幫助說明。" : "MHELP     显示随机事件指令的帮助说明。");
        Expect("MRANDOMWEIGHTDisplays details about your run.",
            tw ? "MRANDOMWEIGHT  顯示當前存檔局次的隨機權重與詳情。" : "MRANDOMWEIGHT  显示当前存档局次的随机权重与详情。");
    }

    // --- InteractiveTerminalAPI & Lategame Upgrades compatibility tests ---
    {
        // 1. BoxedOutputScreen alignment & translation test (UpgradeStoreApplication)
        string rawStore = string.Join("\n", new[]
        {
            " ╔═══════════════════╗",
            "╭╢ Lategame Upgrades ╟──────────────────────────────╮",
            "│╚═══════════════════╝                              │",
            "│ Select an upgrade to purchase:                    │",
            "│                                                   │",
            "│ > <mark=#00FF0066><color=#FFFFFFFF>Drop Pod Thruster ●○○○  $500 (20% OFF)</color></mark>          │",
            "│ > <mark=#66666633><color=#FFFFFFFF>  <color=#666666>Aluminium Coils   ○○○○    <color=#8B0000>750$</color></color></color></mark>              │",
            "│     <color=#666666>Bargain Connectio ○○○○    <color=#8B0000>200$</color></color>              │",
            "│   Beekeeper         ●●●   Maxed!                  │",
            "│   <0> Amount of credits to convert   $0           │",
            "│   Malware Broadcast       $650                    │",
            "│   Leave                                           │",
            "│           ╔═════════════════════════════╗         │",
            "╰───────────╢ Sorted by: Alphabetical [F] ╟─────────╯",
            "            ╚═════════════════════════════╝",
            "                     Page 1/4                        "
        });
        string locStore = InteractiveTerminalTranslator.Rewrite(rawStore);
        if (!locStore.Contains(tw ? "後期飛船升級" : "后期飞船升级") ||
            !locStore.Contains(tw ? "空投艙推進器" : "空投舱推进器") ||
            !locStore.Contains(tw ? "鋁製電擊線圈" : "铝制电击线圈") ||
            !locStore.Contains(tw ? "特價人脈" : "特价人脉") ||
            !locStore.Contains(tw ? "養蜂專家" : "养蜂专家") ||
            !locStore.Contains(tw ? "已滿級" : "已满级") ||
            !locStore.Contains(tw ? "(立減20%)" : "(立减20%)") ||
            !locStore.Contains(tw ? "惡意軟體廣播器" : "恶意软件广播器") ||
            !locStore.Contains(tw ? "排序：按名稱 [F]" : "排序：按名称 [F]") ||
            !locStore.Contains(tw ? "第 1/4 頁" : "第 1/4 页"))
            throw new Exception("ITA store translation failed:\n" + locStore);

        if (DisplayWidthUtil.DisplayWidth("<0> 测试") != 8 || DisplayWidthUtil.DisplayWidth("<color=#FF0000>测试</color>") != 4)
            throw new Exception("DisplayWidthUtil literal <0> vs TMP tag width mismatch");

        // Verify EVERY boxed row (╭...╮, │...│, ╰...╯) has identical display width!
        int expectedBoxWidth = -1;
        foreach (var line in locStore.Split('\n'))
        {
            if (line.StartsWith("╭") || line.StartsWith("│") || line.StartsWith("╰"))
            {
                int w = DisplayWidthUtil.DisplayWidth(line);
                if (expectedBoxWidth < 0) expectedBoxWidth = w;
                else if (w != expectedBoxWidth)
                    throw new Exception($"ITA box alignment mismatch (got {w}, expected {expectedBoxWidth}) on line:\n{line}\nFull:\n{locStore}");
            }
        }

        // 2. BoxedScreen wrapped upgrade info & world-building (both individual & shared variants)
        string rawDetail = string.Join("\n", new[]
        {
            " ╔═══════════╗",
            "╭╢ Locksmith ╟──────────────────────────────────────╮",
            "│╚═══════════╝                                      │",
            "│ - Allows you to pick door locks by completing a   │",
            "│ minigame.                                         │",
            "│ - Decreases the zap gun's cooldown by 40%         │",
            "│ On-the-job training package that supplies you     │",
            "│ with proprietary knowledge of the 'Ram, Scan,     │",
            "│ Bump' technique for bypassing The Company's       │",
            "│ proprietary Low-Tech Manual Security Doors'       │",
            "│ security system. Comes with an 'all-nines-notched'│",
            "│ key, a rubber gasket, and a plastic handle on a   │",
            "│ metal rod .                                       │",
            "│                                                   │",
            "│ > <mark=#00FF0066><color=#FFFFFFFF>Purchase with Company Credits</color></mark>                   │",
            "│   Cancel                                          │",
            "╰───────────────────────────────────────────────────╯"
        });
        string locDetail = InteractiveTerminalTranslator.Rewrite(rawDetail);
        if (!locDetail.Contains(tw ? "開鎖大師" : "开锁大师") ||
            !locDetail.Contains(tw ? "撬鎖小遊戲" : "撬锁小游戏") ||
            !locDetail.Contains(tw ? "電擊槍冷卻時間縮短 40%" : "电击枪冷却时间缩短 40%") ||
            !locDetail.Contains(tw ? "在職培訓禮包" : "在职培训礼包") ||
            !locDetail.Contains(tw ? "使用公司信用點購買" : "使用公司信用点购买"))
            throw new Exception("ITA detail translation failed:\n" + locDetail);
        int detailW = -1;
        foreach (var line in locDetail.Split('\n'))
        {
            if (line.StartsWith("╭") || line.StartsWith("│") || line.StartsWith("╰"))
            {
                int w = DisplayWidthUtil.DisplayWidth(line);
                if (detailW < 0) detailW = w;
                else if (w != detailW)
                    throw new Exception($"ITA detail box alignment mismatch ({w} vs {detailW}):\n{line}");
            }
        }

        if (InteractiveTerminalTranslator.Rewrite(locStore) != locStore)
            throw new Exception("ITA store Rewrite is not idempotent!");
        if (InteractiveTerminalTranslator.Rewrite(locDetail) != locDetail)
            throw new Exception("ITA detail Rewrite is not idempotent!");

        // 3. LGU LVL lines, dynamic prompts, HUD & chat
        Expect("LVL 1 - $200 - Increases max health by 20.", tw ? "等級 1 - $200 - 生命值上限提高 20 點。" : "等级 1 - $200 - 生命值上限提高 20 点。");
        Expect("LVL 2 - $350/7 PC - Moon routing will be 15% cheaper", tw ? "等級 2 - $350/7 PC - 前往星球的航線費用降低 15%" : "等级 2 - $350/7 PC - 前往星球的航线费用降低 15%");
        Expect("[Recent intern must enter the ship first]", tw ? "[新派遣的實習生須先返回飛船]" : "[新派遣的实习生须先返回飞船]");
        Expect("Lockpick : [LMB]", tw ? "撬鎖 : [左鍵]" : "撬锁 : [左键]");
        Expect("On cooldown... [12.5s]", tw ? "冷卻中…… [12.5秒]" : "冷却中…… [12.5秒]");
        Expect("You currently have 5 PCs to use in the upgrade shop.", tw ? "你當前擁有 5 點玩家點數（PC），可用於升級商店。" : "你当前拥有 5 点玩家点数（PC），可用于升级商店。");
        string lguChat1 = DynamicTranslator.TranslateSystemChat("<color=#FFFFFF>Stun Duration: 10.0 seconds.</color>");
        if (lguChat1 != "<color=#FFFFFF>" + (tw ? "眩暈剩餘時長：10.0 秒。" : "眩晕剩余时长：10.0 秒。") + "</color>")
            throw new Exception("LGU chat stun failed: " + lguChat1);
        string lguChat2 = DynamicTranslator.TranslateSystemChat("<color=#FF0000>Beekeeper is active!</color>");
        if (lguChat2 != "<color=#FF0000>" + (tw ? "升級「養蜂專家」已激活！" : "升级「养蜂专家」已激活！") + "</color>")
            throw new Exception("LGU chat upgrade active failed: " + lguChat2);

        // 4. Negative isolation tests: scoped BCM/ and LGU/ short keys must NEVER pollute bare English text or vanilla items!
        Expect("Clock", tw ? "鬧鐘" : "闹钟"); // Vanilla scrap item stays "闹钟", NOT BCM/Clock ("满地时钟")!
        if (!BrutalCompanyTranslator.TryLookupEventDescription("Clock", out var bcmClock) || bcmClock != (tw ? "滿地時鐘" : "满地时钟"))
            throw new Exception("BCM/Clock scoped lookup failed: " + bcmClock);
        foreach (var bare in new[] { "Leave", "Abort", "Data", "Balls", "Trash", "Ok", "Trees", "Horns", "Enjoy", "Birds", "Dogs" })
            Expect(bare, bare);

        // 5. Phase 2A deep LGU & BCMER tests
        Expect("Thumper Flear Sample", tw ? "半身魚樣本" : "半身鱼样本");
        Expect("Bracken Sample", tw ? "小黑樣本" : "小黑样本");
        Expect("Night Vision Goggles", tw ? "夜視儀" : "夜视仪");
        Expect("Demon Tome", tw ? "惡魔典籍" : "恶魔典籍");
        Expect("Contracts", tw ? "契約任務" : "契约任务");
        Expect("Alternative name for Beekeeper upgrade", tw ? "「養蜂專家」的自訂替代名稱" : "「养蜂专家」的自定义替代名称");
        Expect("Press [N] to toggle Night Vision!!!", tw ? "按 [N] 開關夜視儀！！！" : "按 [N] 开关夜视仪！！！");
        Expect("POLTERGEIST ALTAR", tw ? "騷靈祭壇" : "骚灵祭坛");
        Expect("UNAUTHORIZED SHIPS DETECTED", tw ? "偵測到未經授權的飛船" : "检测到未经授权的飞船");
        Expect("Grabbable Landmine", tw ? "手持地雷" : "手持地雷");
        Expect("Kamikazie Bug", tw ? "自爆囤積蟲" : "自爆囤积虫");
        Expect("NutSlayer", tw ? "胡桃殺手" : "胡桃杀手");
        Expect("Anti Coil-Head", tw ? "反制彈簧頭" : "反制弹簧头");
    }

    // --- Emergency Dice (Original 1.1.26 & Updated 1.14.2) compatibility & isolation tests ---
    {
        // 1. Dice items, scan subtitles, store INFO & InputUtils keybinds
        Expect("Emergency Die", tw ? "應急骰子" : "应急骰子");
        Expect("The Gambler", tw ? "賭徒骰子" : "赌徒骰子");
        Expect("The Saint", tw ? "聖徒骰子" : "圣徒骰子");
        Expect("The Sacrificer", tw ? "獻祭骰子" : "献祭骰子");
        Expect("Time Dice", tw ? "時光骰子" : "时光骰子");
        Expect("Surfaced Die", tw ? "水下骰子" : "水下骰子");
        Expect("Code Rebirth Die", tw ? "重生代碼骰子" : "重生代码骰子");
        Expect("Steve Le Dice", tw ? "史蒂夫魚骰子" : "史蒂夫鱼骰子");
        Expect("Lady Luck", tw ? "幸運女神" : "幸运女神");
        Expect("DebugMenu", tw ? "應急骰子調試選單" : "应急骰子调试菜单");
        Expect("Return to ship together", tw ? "與附近隊友攜物返船" : "与附近队友携物返船");
        Expect("Spawned a bracken outside!", tw ? "室外刷出了一隻小黑！" : "室外刷出了一只小黑！");
        Expect("A lot of maneaters spawned inside!", tw ? "室內刷出了大批食人蟲！" : "室内刷出了大批食人虫！");

        // 2. Scoped DisplayTip & Debug Menu resolution (ED/)
        if (!EmergencyDiceTranslator.TryTranslateTip("Rolled 6", out var r6) || r6 != (tw ? "擲出 6 點" : "掷出 6 点"))
            throw new Exception("ED tip Rolled 6 failed: " + r6);
        if (!EmergencyDiceTranslator.TryTranslateTip("Rolled 1...", out var r1) || r1 != (tw ? "擲出 1 點..." : "掷出 1 点..."))
            throw new Exception("ED tip Rolled 1... failed: " + r1);
        if (!EmergencyDiceTranslator.TryTranslateTip("Alarm", out var edAlarm) || edAlarm != (tw ? "警報詛咒" : "警报诅咒"))
            throw new Exception("ED tip Alarm failed: " + edAlarm);
        if (!EmergencyDiceTranslator.TryTranslateTip("Shotgun", out var edSg) || edSg != (tw ? "賜予霰彈槍" : "赐予霰弹枪"))
            throw new Exception("ED tip Shotgun failed: " + edSg);
        if (!EmergencyDiceTranslator.TryTranslateTip("Run", out var edRun) || edRun != (tw ? "快跑！" : "快跑！"))
            throw new Exception("ED tip Run failed: " + edRun);

        // 3. System chat roll announcements (both Updated & Original formats, with color tags)
        string edChat1 = DynamicTranslator.TranslateSystemChat("<color=#00ffff>[Debug] Alice rolled a 6: Return to ship together</color>");
        if (edChat1 != "<color=#00ffff>" + (tw ? "[調試] Alice 擲出了 6 點：與附近隊友攜物返船" : "[调试] Alice 掷出了 6 点：与附近队友携物返船") + "</color>")
            throw new Exception("ED chat Updated failed: " + edChat1);
        string edChat2 = DynamicTranslator.TranslateSystemChat("<color=#00ffff>A ghost rolled a Brutal: Alarm</color>");
        if (edChat2 != "<color=#00ffff>" + (tw ? "一名幽靈 擲出了 殘酷事件：警報詛咒" : "一名幽灵 掷出了 残酷事件：警报诅咒") + "</color>")
            throw new Exception("ED chat Brutal failed: " + edChat2);
        string edChat3 = DynamicTranslator.TranslateSystemChat("<color=#00ffff>[Debug] Player: Bob rolled Shotgun</color>");
        if (edChat3 != "<color=#00ffff>" + (tw ? "[調試] 玩家 Bob 擲出了「賜予霰彈槍」" : "[调试] 玩家 Bob 掷出了「赐予霰弹枪」") + "</color>")
            throw new Exception("ED chat Orig failed: " + edChat3);
        string edChat4 = DynamicTranslator.TranslateSystemChat("<color=#00ffff>Oops! Everyone is now wearing Alice's suit (ID 3)</color>");
        if (!edChat4.Contains("Alice") || !edChat4.Contains(tw ? "宇航服（編號 3）" : "宇航服（编号 3）"))
            throw new Exception("ED chat suit failed: " + edChat4);

        // 4. Dynamic LethalConfig headers/descriptions & EDCFG scoped labels
        Expect("Emergency Die Spawn rates", tw ? "應急骰子 生成權重" : "应急骰子 生成权重");
        Expect("CustomEnemy1", tw ? "自訂怪物 1" : "自定义怪物 1");
        Expect("Does the enemy Spawn inside for Custom1", tw ? "自訂事件 1 的怪物是否在室內生成" : "自定义事件 1 的怪物是否在室内生成");
        Expect("Maximum number of Items to spawn for Custom2", tw ? "自訂事件 2 最多生成的物品數量" : "自定义事件 2 最多生成的物品数量");
        Expect("Do traps of the type: Landmine move", tw ? "類型為「Landmine」的陷阱是否會自行移動" : "类型为「Landmine」的陷阱是否会自行移动");
        if (!EmergencyDiceTranslator.TryTranslateConfigLabel("Clientside", out var edCfg1) || edCfg1 != (tw ? "用戶端設定" : "客户端设置"))
            throw new Exception("EDCFG Clientside failed: " + edCfg1);
        if (!EmergencyDiceTranslator.TryTranslateConfigLabel("Fly", out var edCfg2) || edCfg2 != (tw ? "自由飛行" : "自由飞行"))
            throw new Exception("EDCFG Fly toggle failed: " + edCfg2);
        string edLcInfo = LethalConfigTextFormatter.FormatConfigInfo(
            "<b>Brutal Scale Type</b>\n\nSets how it scales\n0: Scales based off how many days, maxing out at 50 days\n1: Scales based off how much scrap is on the ship\n2: Scales based off how many days survived in a row\n3: Scales based off a combo of 0 and 1\n4: Disable Scaling\n\nDefault: 0");
        if (!edLcInfo.Contains(tw ? "殘酷模式難度遞增方式" : "残酷模式难度递增方式") ||
            !edLcInfo.Contains(tw ? "按總天數遞增" : "按总天数递增") ||
            !edLcInfo.Contains(tw ? "預設值：0" : "默认值：0"))
            throw new Exception("ED LethalConfigTextFormatter failed:\n" + edLcInfo);

        // 5. Negative isolation tests: ED/ and EDCFG/ short words MUST NEVER leak into bare Translate() or overwrite vanilla!
        Expect("Shotgun", tw ? "霰彈槍" : "霰弹枪"); // Vanilla stays "霰弹枪", NOT ED/Shotgun ("赐予霰弹枪")
        Expect("Fly", tw ? "飛行" : "飞行"); // Vanilla stays "飞行", NOT ED/Fly ("自由飞行")
        Expect("Alarm", tw ? "警報" : "警报"); // Vanilla stays "警报", NOT ED/Alarm ("警报诅咒")
        Expect("Eggs", "蛋"); // Vanilla stays "蛋", NOT ED/Eggs ("爆炸彩蛋")
        Expect("Swap", tw ? "交換" : "交换"); // Vanilla stays "交换", NOT ED/Swap ("两人换位")
        Expect("Scrap", tw ? "廢料" : "废料"); // Vanilla stays "废料", NOT EDCFG/Scrap ("作为地图废料生成")
        foreach (var bare in new[] { "Run", "Fans", "Stairs", "Brutal", "Gal", "Bald", "Penalty", "Awful" })
            Expect(bare, bare);
    }

    // --- 0.2.1 Local-Developed Mods & Emergency Dice Updated Supplement Tests ---
    {
        Expect("1. Quick Play", "1. 快速上手");
        Expect("3. AntiCheatAndKick", tw ? "3. 反作弊與踢出" : "3. 反作弊与踢出");
        Expect("Mode.QuickdrawEasterEgg", tw ? "模式·快槍手彩蛋" : "模式·快枪手彩蛋");
        Expect("EnableProtocolFirewall", tw ? "啟用協議防火牆" : "启用协议防火墙");
        Expect("GlobalGiftPercent", tw ? "全局地圖禮盒占比（%）" : "全局地图礼盒占比（%）");
        Expect("VanillaCompatibleMode", tw ? "原版兼容模式（純主機端 AI）" : "原版兼容模式（纯主机端 AI）");
        Expect("SizingScope", tw ? "隨機體型生效範圍" : "随机体型生效范围");
        Expect("CollectMissing", tw ? "收集未漢化詞條" : "收集未汉化词条");
        Expect("Reload Custom Locales", tw ? "重載自訂詞庫" : "重载自定义词库");
        Expect("HideExtraSuitsForUnverifiedClients", tw ? "對未校驗客機隱藏額外衣架皮膚" : "对未校验客机隐藏额外衣架皮肤");
        Expect("Verbose Voice Logging", tw ? "詳細語音同步日誌" : "详细语音同步日志");
        Expect("TriggerChancePercent", tw ? "賞金合同觸發機率（%）" : "赏金合同触发概率（%）");
        Expect("Unknown subcommand. Use /size help.", tw ? "未知子命令，請輸入 /size help 查看用法。" : "未知子命令，请输入 /size help 查看用法。");
        Expect("Disables size based things", tw ? "禁用與體型縮放相關的效果" : "禁用与体型缩放相关的效果");
    }

    if (sources.Length > 0)
    {
        var unchanged = sources.Where(k => LocalizationEngine.Translate(k) == k).ToArray();
        Console.WriteLine($"Samples: {sources.Length}, unchanged: {string.Join(", ", unchanged)}");
        if (unchanged.Any(k => k != "[TAB]" && k != "Blep2" && LocalizationEngine.ContainsAsciiLetter(k)))
            throw new Exception("Unreviewed untranslated English source");
    }

    var hold = tw ? "（長按）" : "（长按）";
    foreach (var verb in verbs)
    {
        var samples = new (string Input, string Key, bool Hold)[] {
            ($"{verb} : [E]", "[E]", false),
            ($"[E] {verb}", "[E]", false),
            ($"{verb} : [RMB]", tw ? "[右鍵]" : "[右键]", false),
            ($"{verb} : [LMB] (Hold)", tw ? "[左鍵]" : "[左键]", true),
            ($"{verb} : [Hold E]", "[E]", true)
        };
        foreach (var (input, key, held) in samples)
        {
            var output = LocalizationEngine.Translate(input);
            if (!output.Contains(key) || output.Contains(hold) != held ||
                Regex.IsMatch(output.Replace("TZP", ""), "[A-Za-z]{2,}") ||
                !Regex.IsMatch(output.Replace(hold, "").Replace(key, ""), "[一-鿿]"))
                throw new Exception($"{input} => {output}");
        }
    }
}
if (Plugin.Log.Loads != 3) throw new Exception("Unexpected locale reload count");

// --- 0.2.0 Architecture & Performance Regression Tests ---
{
    // 1. Single-map case-sensitive conflict preservation
    LethalChineseConfig.IsTraditional = false;
    LethalChineseConfig.Change();
    if (LocalizationEngine.CaseOverrideCount < 2)
        throw new Exception($"Expected >=2 case-specific overrides, got {LocalizationEngine.CaseOverrideCount}");
    Expect("QUIT", "退出游戏");
    Expect("Quit", "退出");
    Expect("NOW", "就是今天");
    Expect("Now", "当前");

    // 2. RegexRouter indexing coverage
    if (LocalizationEngine.RegexCount < 80 || LocalizationEngine.IndexedRegexCount < LocalizationEngine.RegexCount * 0.7)
        throw new Exception($"RegexRouter indexing too low: {LocalizationEngine.IndexedRegexCount}/{LocalizationEngine.RegexCount}");

    // 3. TwoGenCache hot-entry survival across generation rotation
    var cache = new TwoGenCache<string, int>(64, StringComparer.Ordinal);
    cache.Set("hot_key", 999);
    for (int i = 0; i < 70; i++) cache.Set($"cold_a_{i}", i);
    // hot_key is now in Gen1; reading it promotes it back into Gen0
    if (!cache.TryGetValue("hot_key", out int hv) || hv != 999)
        throw new Exception("TwoGenCache failed Gen1 lookup");
    for (int i = 0; i < 70; i++) cache.Set($"cold_b_{i}", i);
    // After second rotation, cold_a_* are evicted, but promoted hot_key MUST still survive in Gen1!
    if (!cache.TryGetValue("hot_key", out hv) || hv != 999)
        throw new Exception("TwoGenCache failed hot promotion survival");

    // 4. LethalConfigTextFormatter structured multi-line description + header + default footer
    string rawLcInfo = "<b>Enable Alternative Currency System</b>\n\nAlternative Item Progression\nIf true, items retrieved can be used for ship upgrades.\n\n<b>*This config entry was automatically generated and may require a restart*</b>\n\nDefault: True\nMin: 0\nMax: 100";
    string fmtInfo = LethalConfigTextFormatter.FormatConfigInfo(rawLcInfo);
    if (!fmtInfo.Contains("此项由配置自动生成，修改后可能需要重启游戏。") ||
        !fmtInfo.Contains("默认值：开启") ||
        !fmtInfo.Contains("最小值：0") ||
        !fmtInfo.Contains("最大值：100"))
        throw new Exception("LethalConfigTextFormatter failed:\n" + fmtInfo);

    // 5. On-demand modular pack gating (disabling LGU/BCM/LethalConfig drops them cleanly with zero leak; re-enabling restores them)
    LethalChineseConfig.EnableModpackCompat.Value = true;
    ModLocaleRegistry.SetActivePacksForTesting(); // none active
    LocalizationEngine.Reload();
    int baseExact = LocalizationEngine.ExactCount;
    if (LocalizationEngine.Translate("LGU/Beekeeper") != "LGU/Beekeeper")
        throw new Exception("Expected LGU pack unloaded when inactive");
    if (LocalizationEngine.Translate("BOMBARDMENT IN 15 SECONDS") != "BOMBARDMENT IN 15 SECONDS")
        throw new Exception("Expected BCM pack unloaded when inactive");
    if (LocalizationEngine.Translate("The current maximum number of simultaneously audible sounds in the game. Game default: 40") !=
        "The current maximum number of simultaneously audible sounds in the game. Game default: 40")
        throw new Exception("Expected lethal-config pack unloaded when inactive");
    ModLocaleRegistry.SetActivePacksForTesting(ModLocaleRegistry.PackLethalConfig);
    LethalChineseConfig.EnableLethalConfigTranslation.Value = false;
    LocalizationEngine.Reload();
    if (LocalizationEngine.ExactCount != baseExact)
        throw new Exception($"Expected lethal-config pack skipped when EnableLethalConfigTranslation=false ({LocalizationEngine.ExactCount} vs {baseExact})");
    LethalChineseConfig.EnableLethalConfigTranslation.Value = true;
    LocalizationEngine.Reload();
    int lcOnlyExact = LocalizationEngine.ExactCount;
    if (lcOnlyExact <= baseExact + 1500)
        throw new Exception($"Expected lethal-config + pure-config scopes to add >1500 entries ({baseExact} -> {lcOnlyExact})");
    Expect("The current maximum number of simultaneously audible sounds in the game. Game default: 40",
        "游戏中同时可听见的最大音效数量。原版默认：40");
    string lcPureCheck = LethalConfigTextFormatter.FormatConfigInfo(
        "<b>MaxSounds</b>\n\nThe current maximum number of simultaneously audible sounds in the game. Game default: 40\n\nDefault: 40");
    if (!lcPureCheck.Contains("游戏中同时可听见的最大音效数量。原版默认：40") || !lcPureCheck.Contains("默认值：40"))
        throw new Exception("LethalConfig pack whole-block lookup failed:\n" + lcPureCheck);
    ModLocaleRegistry.EnableAllPacks();
    LocalizationEngine.Reload();
    if (LocalizationEngine.ExactCount <= lcOnlyExact + 1000)
        throw new Exception($"Expected all modular packs to add >1000 more entries ({lcOnlyExact} -> {LocalizationEngine.ExactCount})");

    // 6. External user custom locale hot-reload (CN + TW override)
    string tmpCustom = Path.Combine(Path.GetTempPath(), "lc_custom_smoke_" + Guid.NewGuid().ToString("N"));
    try
    {
        Directory.CreateDirectory(Path.Combine(tmpCustom, "zh-TW"));
        File.WriteAllText(Path.Combine(tmpCustom, "my-mod.json"), "{\"Custom Demo Entry\":\"自定义测试条目\",\"QUIT\":\"自定义退出\"}");
        File.WriteAllText(Path.Combine(tmpCustom, "zh-TW", "tw-fix.json"), "{\"Custom Demo Entry\":\"自訂正體測試\"}");
        LocalizationEngine.SetCustomLocalesDir(tmpCustom);
        LethalChineseConfig.IsTraditional = false;
        LocalizationEngine.Reload();
        Expect("Custom Demo Entry", "自定义测试条目");
        Expect("QUIT", "自定义退出");
        LethalChineseConfig.IsTraditional = true;
        LocalizationEngine.Reload();
        Expect("Custom Demo Entry", "自訂正體測試");
    }
    finally
    {
        LocalizationEngine.SetCustomLocalesDir(null);
        LethalChineseConfig.IsTraditional = false;
        LocalizationEngine.Reload();
        if (Directory.Exists(tmpCustom)) Directory.Delete(tmpCustom, true);
    }

    // 7. Extended modpack compatibility regression suite (WeatherRegistry/WeatherTweaks/LethalElementsTheta,
    //    LethalConfig generated templates, and popular extended mod UI strings)
    {
        // 7a. Modded, combined, progressing, uncertain & rich-text-colored weather expressions
        string wColored = DynamicTranslator.TranslateWeatherExpression("<color=#FF0000>Eclipsed</color> + <color=#0088FF>Flooded</color>");
        if (wColored != "<color=#FF0000>日食</color> + <color=#0088FF>洪水</color>")
            throw new Exception("Colored combined weather failed: " + wColored);

        string wProg = DynamicTranslator.TranslateWeatherExpression("Foggy > None");
        if (wProg != "大雾 > 晴朗")
            throw new Exception("Progressing weather failed: " + wProg);

        string wMod = DynamicTranslator.TranslateWeatherExpression("Solar Flare + Toxic Smog ?");
        if (wMod != "太阳耀斑 + 毒雾 ?")
            throw new Exception("Modded weather failed: " + wMod);

        string wPlanet = DynamicTranslator.TranslatePlanetInfo("ORBITING: 8-Titan\nWEATHER: <color=#00FF00>Blizzard</color> > <color=#FFFFFF>Clear</color>");
        if (!wPlanet.Contains("天气：<color=#00FF00>暴风雪</color> > <color=#FFFFFF>晴朗</color>"))
            throw new Exception("PlanetInfo colored modded weather failed: " + wPlanet);

        // 7b. LethalConfig dynamic templates for large generated mod configs
        string tpl1 = LethalConfigTextFormatter.FormatConfigInfo("<b>Modded Weather: Solar Flare</b>\n\nSemicolon-separated list of weather-to-weather weights - if previous day was Eclipsed + Flooded, next day should have weights:\n\nDefault: None");
        if (!tpl1.Contains("<b>模组天气：太阳耀斑</b>") || !tpl1.Contains("若前一天为「日食 + 洪水」"))
            throw new Exception("WeatherRegistry template failed:\n" + tpl1);

        string tpl2 = LethalConfigTextFormatter.FormatConfigInfo("<b>Material</b>\n\nChange color of material, ShipHull (Instance) as part of object HullMesh in Ship\n\nDefault: #FFFFFF");
        if (!tpl2.Contains("修改对象 HullMesh（位于 Ship）材质 ShipHull (Instance) 的颜色。"))
            throw new Exception("ShipColors template failed:\n" + tpl2);

        string tpl3 = LethalConfigTextFormatter.FormatConfigInfo("<b>Crawler</b>\n\nChance for Crawler to go into or out of the facility. Set to -1 to use the value from the chosen preset.\n\nDefault: -1");
        if (!tpl3.Contains("进出设施的概率"))
            throw new Exception("Starlancer template failed:\n" + tpl3);

        string tpl4 = LethalConfigTextFormatter.FormatConfigInfo("<b>Enable</b>\n\nEnable This To Utilise Any Of The Configuration Options For 'Titan'\n\nDefault: True");
        if (!tpl4.Contains("全部自定义配置选项"))
            throw new Exception("LLL template failed:\n" + tpl4);

        string tpl5 = LethalConfigTextFormatter.FormatConfigInfo("<b>Ammo Tin</b>\n\nHow many Ammo Tin to unlock on new save.\n\nDefault: 0");
        if (!tpl5.Contains("新存档开始时默认解锁"))
            throw new Exception("UnlockOnStart template failed:\n" + tpl5);

        // 7c. High-visibility extended mod UI & Emergency Dice 1.14.2 config strings
        Expect("Mod Settings", "模组设置");
        Expect("Voted for ship to leave early.", "已投票提前起飞。");
        Expect("Tell autopilot ship to leave early : Voting... <size=120%>50%</size>", "投票提前起飞：投票中…… <size=120%>50%</size>");
        Expect("Swap Page: [1/4]", "翻页 : [1/4]");
        Expect("[Reviving! 2.5/5s]", "[正在复活！2.5/5s]");
        Expect("Not enough credits - Need: $100, Have: $50", "信用点不足——需要：$100，当前：$50");
        Expect("Level: 5", "等级：5");
        Expect("NOW ENTERING...", "正在进入……");
        Expect("Adds a weather to the day", "为当天额外叠加一种天气。");
        Expect("if true the furniture piece will not be movable", "开启后，该家具将被锁定无法移动。");
    }

    // 8. EnableModpackCompat=false (base optimization mods) vs partial extended modpack vs full streaming-skip suite
    {
        // 8a. Pure vanilla (no LethalConfig, EnableModpackCompat=false)
        LethalChineseConfig.EnableModpackCompat.Value = false;
        ModLocaleRegistry.SetActivePacksForTesting();
        LocalizationEngine.Reload();
        int vanillaOnlyExact = LocalizationEngine.ExactCount;
        int vanillaOnlyRegex = LocalizationEngine.RegexCount;
        if (vanillaOnlyExact < 3500 || vanillaOnlyExact > 4200)
            throw new Exception($"Pure vanilla exact count out of expected range [3500..4200] (base-ui dropped or modpack leaked?): {vanillaOnlyExact}");
        Expect("> Online", "> 在线");
        Expect("Culling type", "剔除方式");
        Expect("Empty Bag: [E]", "清空腰包 : [E]");
        Expect("CHARACTERS LEFT: <color=yellow>25</color>", "剩余字符：<color=yellow>25</color>");
        if (EmoteLabels.Translate("SHY\n[5]") != "害羞\n[5]")
            throw new Exception("PURE BetterEmotesV81 label regressed when EnableModpackCompat=false");
        // Modpack entries & rules must stay completely unloaded
        Expect("NOW ENTERING...", "NOW ENTERING...");
        Expect("[Reviving! 2.5/5s]", "[Reviving! 2.5/5s]");
        Expect("LGU/Beekeeper", "LGU/Beekeeper");
        Expect("BOMBARDMENT IN 15 SECONDS", "BOMBARDMENT IN 15 SECONDS");
        Expect("Your team's mission: Bug Mafia", "Your team's mission: Bug Mafia");
        Expect("FOOTBALL WANTS TO PLAY", "FOOTBALL WANTS TO PLAY");
        Expect("if true the furniture piece will not be movable", "if true the furniture piece will not be movable");
        if (EmoteLabels.Translate("<color=#FF2222>Gangnam style</color> *") != "<color=#FF2222>Gangnam style</color> *")
            throw new Exception("TooManyEmotes label leaked when EnableModpackCompat=false");
        if (DynamicTranslator.TranslateWeatherExpression("Solar Flare") != "Solar Flare")
            throw new Exception("Modded weather leaked when EnableModpackCompat=false");
        if (DynamicTranslator.TranslateWeatherExpression("Stormy") != "雷暴")
            throw new Exception("Vanilla weather regressed when EnableModpackCompat=false");
        string pureTplSkip = LethalConfigTextFormatter.FormatConfigInfo("<b>Material</b>\n\nChange color of material, ShipHull (Instance) as part of object HullMesh in Ship\n\nDefault: #FFFFFF");
        if (pureTplSkip.Contains("修改对象"))
            throw new Exception("Modpack config template leaked when EnableModpackCompat=false");
        string pureMattyOk = LethalConfigTextFormatter.FormatConfigInfo("<b>Rot</b>\n\nComma separated Vector3 rotation\nvanilla default = '0,0,0'\n\nDefault: 0,0,0");
        if (!pureMattyOk.Contains("三维旋转角度"))
            throw new Exception("PURE MattyFixes template regressed when EnableModpackCompat=false");

        // 8b. PURE profile simulation (LethalConfig + InteractiveTerminalAPI present, EnableModpackCompat=false)
        ModLocaleRegistry.ConfigureFromLoadedPlugins(
            new[] { "ainavt.lc.lethalconfig", "WhiteSpike.InteractiveTerminalAPI", "ShaosilGaming.GeneralImprovements" },
            new[] { "LethalConfig", "InteractiveTerminalAPI", "GeneralImprovements" });
        LocalizationEngine.Reload();
        int pureProfileExact = LocalizationEngine.ExactCount;
        if (pureProfileExact <= vanillaOnlyExact + 2500 || pureProfileExact > 8000)
            throw new Exception($"Unexpected PURE profile exact count: {pureProfileExact} (vanilla={vanillaOnlyExact})");
        if (ModLocaleRegistry.IsLguActive)
            throw new Exception("InteractiveTerminalAPI alone must NOT activate PackLgu in PURE");
        Expect("The current maximum number of simultaneously audible sounds in the game. Game default: 40",
            "游戏中同时可听见的最大音效数量。原版默认：40");
        string pureCullCheck = LethalConfigTextFormatter.FormatConfigInfo(
            "<b>Culling type</b>\n\nThe culling type to use.\nOptions:\n\"PortalOcclusionCulling\": Hides all the rooms that aren't visible to the camera (Recommended)\n\"DepthCulling\": Hides rooms that aren't adjacent to the player's current room\n\nDefault: PortalOcclusionCulling");
        if (pureCullCheck.Contains("The culling type to use"))
            throw new Exception("PURE CullFactory multi-line block failed when EnableModpackCompat=false");
        Expect("LGU/Beekeeper", "LGU/Beekeeper");
        Expect("if true the furniture piece will not be movable", "if true the furniture piece will not be movable");

        // 8c. Traditional Chinese + EnableModpackCompat=false must NOT leak unloaded keys via zh-TW/overrides.json
        int pureUniqueKeys = pureProfileExact - LocalizationEngine.CaseOverrideCount;
        LethalChineseConfig.IsTraditional = true;
        LocalizationEngine.Reload();
        int pureTwUniqueKeys = LocalizationEngine.ExactCount - LocalizationEngine.CaseOverrideCount;
        if (pureTwUniqueKeys != pureUniqueKeys)
            throw new Exception($"zh-TW delta leaked unloaded keys into PURE baseline ({pureTwUniqueKeys} vs {pureUniqueKeys})");
        Expect("NOW ENTERING...", "NOW ENTERING...");
        Expect("LGU/Beekeeper", "LGU/Beekeeper");
        Expect("Your team's mission: Bug Mafia", "Your team's mission: Bug Mafia");
        LethalChineseConfig.IsTraditional = false;

        // 8d. Partial extended modpack simulation (EnableModpackCompat=true, partial mod set: no LGU/BCM/Huntdown/Assignments)
        LethalChineseConfig.EnableModpackCompat.Value = true;
        ModLocaleRegistry.ConfigureFromLoadedPlugins(
            new[] { "ainavt.lc.lethalconfig", "FlipMods.TooManyEmotes", "zealsprince.Locker", "Kittenji.Football", "EmergencyDiceUpdated", "mrov.WeatherRegistry" },
            new[] { "LethalConfig", "TooManyEmotes", "Locker", "FootballEntity", "MysteryDice", "WeatherRegistry" });
        LocalizationEngine.Reload();
        int liteExact = LocalizationEngine.ExactCount;
        int liteRegex = LocalizationEngine.RegexCount;
        if (liteExact <= pureProfileExact + 1500 || liteRegex <= vanillaOnlyRegex + 15)
            throw new Exception($"Expected extended modpack scopes to activate cleanly (exact {pureProfileExact}->{liteExact}, regex {vanillaOnlyRegex}->{liteRegex})");
        Expect("NOW ENTERING...", "正在进入……");
        Expect("[Reviving! 2.5/5s]", "[正在复活！2.5/5s]");
        Expect("FOOTBALL WANTS TO PLAY", "足球想和你玩游戏");
        Expect("Adds a weather to the day", "为当天额外叠加一种天气。");
        Expect("if true the furniture piece will not be movable", "开启后，该家具将被锁定无法移动。");
        if (EmoteLabels.Translate("<color=#FF2222>Gangnam style</color> *") != "<color=#FF2222>江南风格</color> *")
            throw new Exception("TooManyEmotes failed to activate in extended modpack simulation");
        if (DynamicTranslator.TranslateWeatherExpression("Solar Flare") != "太阳耀斑")
            throw new Exception("Modded weather failed to activate in extended modpack simulation");
        // Uninstalled mod scopes MUST stay skipped even when EnableModpackCompat=true!
        Expect("LGU/Beekeeper", "LGU/Beekeeper");
        Expect("BOMBARDMENT IN 15 SECONDS", "BOMBARDMENT IN 15 SECONDS");
        Expect("Your team's mission: Bug Mafia", "Your team's mission: Bug Mafia");
        Expect("ASSIGNMENT:REPAIR VALVE", "ASSIGNMENT:REPAIR VALVE");

        // 8e. Traditional Chinese multiline sr: regexes & custom .cfg conversion must convert to Traditional cleanly
        LethalChineseConfig.IsTraditional = true;
        LocalizationEngine.Reload();
        Expect("PROFIT QUOTA:\n$130 / $500", "利潤配額：\n$130 / $500");
        Expect("DANGER LEVEL:\nHAZARDOUS", "危險等級：\n較高");
        Expect("Welcome to\nExperimentation", "歡迎來到\nExperimentation");
        string tmpCfgCustom = Path.Combine(Path.GetTempPath(), "lc_custom_cfg_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(tmpCfgCustom);
            File.WriteAllText(Path.Combine(tmpCfgCustom, "demo.cfg"), "Custom Cfg Key=飞船菜单\nr:^Demo (\\d+)$=测试 $1\n");
            LocalizationEngine.SetCustomLocalesDir(tmpCfgCustom);
            LocalizationEngine.Reload();
            Expect("Custom Cfg Key", "飛船選單");
            Expect("Demo 42", "測試 42");
        }
        finally
        {
            LocalizationEngine.SetCustomLocalesDir(null);
            if (Directory.Exists(tmpCfgCustom)) Directory.Delete(tmpCfgCustom, true);
        }
        LethalChineseConfig.IsTraditional = false;

        // 8f. ReservedItemSlotCore Hold/Toggle prompts must work in modpack even without TooManyEmotes
        ModLocaleRegistry.ConfigureFromLoadedPlugins(
            new[] { "ainavt.lc.lethalconfig", "FlipMods.ReservedItemSlotCore" },
            new[] { "LethalConfig", "ReservedItemSlotCore" });
        LocalizationEngine.Reload();
        Expect("Hold: [L-Alt]", "按住 : [L-Alt]");
        Expect("Toggle: [R-Alt]", "开关 : [R-Alt]");

        // Restore full test state
        LethalChineseConfig.EnableModpackCompat.Value = true;
        ModLocaleRegistry.EnableAllPacks();
        LocalizationEngine.Reload();
    }

    // 9. 0.2.2 Modular Custom & Plugin Addon Pack Suite (grouped JSON, _meta requires/priority/enabled,
    //    subfolders, addon discovery, enhanced CFG, Line:Col syntax diagnostics, & non-destructive scaffold)
    {
        string tmpBase = Path.Combine(Path.GetTempPath(), "lc_modular_022_" + Guid.NewGuid().ToString("N"));
        string tmpPlugins = Path.Combine(tmpBase, "plugins");
        string tmpOwn = Path.Combine(tmpPlugins, "ALAN_TEAM-LethalChinese", "LethalChinese");
        string tmpAddonLoc = Path.Combine(tmpPlugins, "Community-CoolPack", "LethalChinese", "locales");
        string tmpCustom022 = Path.Combine(tmpBase, "custom");
        try
        {
            Directory.CreateDirectory(tmpOwn);
            Directory.CreateDirectory(Path.Combine(tmpAddonLoc, "zh-TW"));
            CustomLocaleLoader.EnsureCustomFolderScaffold(tmpCustom022, tmpOwn);

            // Verify scaffold files & folders created and non-destructive
            if (!Directory.Exists(Path.Combine(tmpCustom022, "zh-TW")) ||
                !Directory.Exists(Path.Combine(tmpCustom022, "_drafts")) ||
                !File.Exists(Path.Combine(tmpCustom022, "_快速上手说明.txt")) ||
                !File.Exists(Path.Combine(tmpCustom022, "_示例_模块化完整版.json.example")))
                throw new Exception("EnsureCustomFolderScaffold missed starter files");

            File.WriteAllText(Path.Combine(tmpCustom022, "_快速上手说明.txt"), "USER_EDITED_MARKER");
            CustomLocaleLoader.EnsureCustomFolderScaffold(tmpCustom022, tmpOwn);
            if (File.ReadAllText(Path.Combine(tmpCustom022, "_快速上手说明.txt")) != "USER_EDITED_MARKER")
                throw new Exception("EnsureCustomFolderScaffold overwrote existing file");

            // Addon pack (default priority 0): requires com.demo.coolmod
            File.WriteAllText(Path.Combine(tmpAddonLoc, "coolmod.json"),
                """
                {
                  "_meta": {
                    "name": "CoolMod Addon",
                    "requiresAny": ["com.demo.coolmod", "CoolModAsm"]
                  },
                  "entries": {
                    "Cool Gadget": "酷炫装置",
                    "Shared Priority Key": "来自扩展包",
                    "UI Group": {
                      "Grouped Setting": "分组设置项"
                    },
                    "Unfilled Draft Key": ""
                  },
                  "actions": {
                    "Zap Target": "电击目标"
                  },
                  "regex": {
                    "^Pulse:\\s*(\\d+)%$": "脉冲：$1%"
                  },
                  "multilineRegex": {
                    "^Beacon:\\n(.+)$": "信标：\n$1"
                  }
                }
                """);
            File.WriteAllText(Path.Combine(tmpAddonLoc, "zh-TW", "coolmod.json"),
                "{\"Cool Gadget\":\"酷炫裝置（繁）\"}");

            // User custom subfolder (default priority 100 -> overrides addon) + disabled + missing-mod + CFG + ignored _drafts
            Directory.CreateDirectory(Path.Combine(tmpCustom022, "MyMod"));
            File.WriteAllText(Path.Combine(tmpCustom022, "MyMod", "override.json"),
                """
                {
                  "_comment": "human comment ignored cleanly",
                  "Shared Priority Key": "来自玩家自定义",
                  "Custom Subfolder Group": {
                    "Subfolder Entry": "子目录分组生效"
                  }
                }
                """);
            File.WriteAllText(Path.Combine(tmpCustom022, "disabled-pack.json"),
                "{\"_meta\":{\"enabled\":false},\"Disabled Key\":\"不应生效\"}");
            File.WriteAllText(Path.Combine(tmpCustom022, "absent-mod.json"),
                "{\"_meta\":{\"requires\":[\"com.missing.notinstalled\"]},\"Absent Mod Key\":\"不应加载\"}");
            File.WriteAllText(Path.Combine(tmpCustom022, "ignored.json.disabled"),
                "{\"Ignored Disabled File\":\"不应加载\"}");
            File.WriteAllText(Path.Combine(tmpCustom022, "_drafts", "draft.json"),
                "{\"Draft Ignored Key\":\"不应加载\"}");
            File.WriteAllText(Path.Combine(tmpCustom022, "custom-rules.cfg"),
                "# @name: Custom CFG Rules\n# @requires: com.demo.coolmod\nCfg Exact Key=配置固定词\nr:^Shield:\\s*(\\d+)$=护盾：$1\n# @section: actions\nCharge Shield=充能护盾\n");

            var discoveredAddons = CustomLocaleLoader.DiscoverPluginAddonDirs(tmpPlugins, tmpOwn);
            if (discoveredAddons.Count != 1 || !discoveredAddons[0].EndsWith("locales", StringComparison.OrdinalIgnoreCase))
                throw new Exception($"DiscoverPluginAddonDirs unexpected count={discoveredAddons.Count}");

            ModLocaleRegistry.ConfigureFromLoadedPlugins(
                new[] { "ainavt.lc.lethalconfig", "com.demo.coolmod" },
                new[] { "LethalConfig", "CoolModAsm" });
            LocalizationEngine.SetPluginAddonDirs(discoveredAddons);
            LocalizationEngine.SetCustomLocalesDir(tmpCustom022);
            LethalChineseConfig.IsTraditional = false;
            LocalizationEngine.Reload(writeDiagnosticReport: true);

            Expect("Cool Gadget", "酷炫装置");
            Expect("Shared Priority Key", "来自玩家自定义"); // user priority 100 > addon 0
            Expect("Grouped Setting", "分组设置项"); // fixed 0.2.1 silent-drop bug!
            Expect("Subfolder Entry", "子目录分组生效");
            Expect("Unfilled Draft Key", "Unfilled Draft Key"); // empty string skipped safely
            Expect("Zap Target : [E]", "电击目标 : [E]");
            Expect("Pulse: 88%", "脉冲：88%");
            Expect("Beacon:\nOnline", "信标：\nOnline");
            Expect("Cfg Exact Key", "配置固定词");
            Expect("Shield: 50", "护盾：50");
            Expect("Charge Shield : [RMB]", "充能护盾 : [右键]");
            // Skipped / ignored packs MUST NOT leak
            Expect("Disabled Key", "Disabled Key");
            Expect("Absent Mod Key", "Absent Mod Key");
            Expect("Ignored Disabled File", "Ignored Disabled File");
            Expect("Draft Ignored Key", "Draft Ignored Key");

            var sum = LocalizationEngine.LastCustomSummary;
            if (sum.LoadedFiles != 3 || sum.SkippedFiles != 2 || sum.ErrorFiles != 0 || sum.EmptyEntries != 1)
                throw new Exception($"Unexpected summary: loaded={sum.LoadedFiles} skipped={sum.SkippedFiles} err={sum.ErrorFiles} empty={sum.EmptyEntries}");

            // Traditional Chinese override inside addon zh-TW/
            LethalChineseConfig.IsTraditional = true;
            LocalizationEngine.Reload();
            Expect("Cool Gadget", "酷炫裝置（繁）");
            Expect("Subfolder Entry", "子目錄分組生效");
            LethalChineseConfig.IsTraditional = false;

            // Malformed JSON must report exact Line:Col in diagnostic report without crashing or blocking valid packs
            File.WriteAllText(Path.Combine(tmpCustom022, "broken.json"), "{\n  \"A\": \"甲\"\n  \"B\": \"乙\"\n}\n");
            Plugin.Log.ThrowOnWarning = false;
            try
            {
                LocalizationEngine.Reload(writeDiagnosticReport: true);
            }
            finally
            {
                Plugin.Log.ThrowOnWarning = true;
            }
            var errSum = LocalizationEngine.LastCustomSummary;
            if (errSum.ErrorFiles != 1 || errSum.LoadedFiles != 3)
                throw new Exception($"Malformed JSON isolation failed: err={errSum.ErrorFiles} loaded={errSum.LoadedFiles}");
            string diagPath = Path.Combine(tmpCustom022, CustomLocaleLoader.DiagnosticReportFileName);
            string diagText = File.ReadAllText(diagPath);
            if (!diagText.Contains("broken.json:第 3 行") || !diagText.Contains("语法错误 1 个"))
                throw new Exception("Diagnostic report missing exact line number:\n" + diagText);
            Expect("Subfolder Entry", "子目录分组生效"); // valid pack still works!
        }
        finally
        {
            LocalizationEngine.SetPluginAddonDirs(null);
            LocalizationEngine.SetCustomLocalesDir(null);
            LethalChineseConfig.IsTraditional = false;
            ModLocaleRegistry.EnableAllPacks();
            LocalizationEngine.Reload();
            if (Directory.Exists(tmpBase)) Directory.Delete(tmpBase, true);
        }
    }

    // 10. Chinese & Pinyin-initials terminal command translation + English collision protection
    {
        // 10a. Pinyin helper checks (Simplified & Traditional)
        static void ExpectInitials(string text, string expected)
        {
            string actual = ChinesePinyinHelper.GetInitials(text);
            if (actual != expected)
                throw new Exception($"Pinyin initials mismatch for '{text}': expected '{expected}', got '{actual}'");
        }
        ExpectInitials("强光手电", "qgsd");
        ExpectInitials("強光手電", "qgsd");
        ExpectInitials("公司巡航车", "gsxhc");
        ExpectInitials("公司巡航車", "gsxhc");
        ExpectInitials("嗜血蜘蛛", "sxzz");
        ExpectInitials("震爆弹", "zbd");
        ExpectInitials("監控", "jk");

        var ctx = new TerminalCommandContext
        {
            ExistingKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "store", "moons", "help", "bestiary", "storage", "sigurd", "scan",
                "buy", "route", "info", "confirm", "deny", "switch", "ping", "flash",
                "transmit", "view", "monitor", "eject", "lgu", "czxmod"
            },
            DynamicItems = new[]
            {
                new DynamicTerminalEntry("plasma rifle", "等离子步枪", ChinesePinyinHelper.GetInitials("等离子步枪"))
            },
            DynamicMoons = new[]
            {
                new DynamicTerminalEntry("solace", "静谧", ChinesePinyinHelper.GetInitials("静谧"), "99")
            },
            DynamicCreatures = new[]
            {
                new DynamicTerminalEntry("nightmare stalker", "梦魇潜行者", ChinesePinyinHelper.GetInitials("梦魇潜行者"))
            }
        };

        static void ExpectCmd(string input, string expected, TerminalCommandContext? c, bool zh = true, bool py = true)
        {
            if (!TerminalChineseCommands.TryTranslate(input, c, zh, py, out string got) || got != expected)
                throw new Exception($"TerminalCmd '{input}' (zh={zh},py={py}): expected '{expected}', got '{got}'");
        }
        static void ExpectPassThrough(string input, TerminalCommandContext? c, bool zh = true, bool py = true)
        {
            if (TerminalChineseCommands.TryTranslate(input, c, zh, py, out string got))
                throw new Exception($"TerminalCmd '{input}' (zh={zh},py={py}) MUST NOT rewrite, but got '{got}'");
        }

        // 10b. Core Chinese & Pinyin menu commands
        ExpectCmd("商店", "store", ctx);
        ExpectCmd("星球", "moons", ctx);
        ExpectCmd("帮助", "help", ctx);
        ExpectCmd("生物图鉴", "bestiary", ctx);
        ExpectCmd("仓库", "storage", ctx);
        ExpectCmd("日志", "sigurd", ctx);
        ExpectCmd("扫描", "scan", ctx);
        ExpectCmd("查看监控", "view monitor", ctx);
        ExpectCmd("弹射", "eject", ctx);
        ExpectCmd("确认", "confirm", ctx);
        ExpectCmd("取消", "deny", ctx);

        ExpectCmd("sd", "store", ctx);
        ExpectCmd("xq", "moons", ctx);
        ExpectCmd("bz", "help", ctx);
        ExpectCmd("tj", "bestiary", ctx);
        ExpectCmd("ck", "storage", ctx);
        ExpectCmd("sm", "scan", ctx);
        ExpectCmd("jk", "view monitor", ctx);
        ExpectCmd("ts", "eject", ctx);
        ExpectCmd("qr", "confirm", ctx);
        ExpectCmd("qx", "deny", ctx);

        // 10c. Radar & transmit preserve raw arguments verbatim
        ExpectCmd("切换 Alan", "switch Alan", ctx);
        ExpectCmd("qh Bob", "switch Bob", ctx);
        ExpectCmd("定位 Booster1", "ping Booster1", ctx);
        ExpectCmd("闪光 Booster1", "flash Booster1", ctx);
        ExpectCmd("传输 快回船", "transmit 快回船", ctx);
        ExpectCmd("cs 123", "transmit 123", ctx);

        // 10d. Buying items, vehicles & unlockables with optional quantities
        ExpectCmd("买 铲子", "buy shovel", ctx);
        ExpectCmd("买铲子 2", "buy shovel 2", ctx);
        ExpectCmd("买强光手电4", "buy pro-flashlight 4", ctx);
        ExpectCmd("购买 对讲机 3", "buy walkie-talkie 3", ctx);
        ExpectCmd("铲子 2", "buy shovel 2", ctx);
        ExpectCmd("铲子", "buy shovel", ctx);
        ExpectCmd("巡航车", "buy cruiser", ctx);
        ExpectCmd("传送器", "buy teleporter", ctx);
        ExpectCmd("逆向传送器", "buy inverse teleporter", ctx);
        ExpectCmd("信号发射器", "buy signal translator", ctx);
        ExpectCmd("信号翻译器", "buy signal translator", ctx);
        ExpectCmd("闪光弹", "buy stun grenade", ctx);
        ExpectCmd("cz 2", "buy shovel 2", ctx);
        ExpectCmd("qgsd 3", "buy pro-flashlight 3", ctx);
        ExpectCmd("djj", "buy walkie-talkie", ctx);
        ExpectCmd("xhc", "buy cruiser", ctx);
        ExpectCmd("csq", "buy teleporter", ctx);
        ExpectCmd("gm cz 5", "buy shovel 5", ctx);

        // 10e. Moon routing (Chinese, Pinyin, numeric prefixes)
        ExpectCmd("泰坦", "route titan", ctx);
        ExpectCmd("去 泰坦", "route titan", ctx);
        ExpectCmd("前往 巧匠", "route artifice", ctx);
        ExpectCmd("公司", "route company", ctx);
        ExpectCmd("tt", "route titan", ctx);
        ExpectCmd("qj", "route artifice", ctx);
        ExpectCmd("gs", "route company", ctx);
        ExpectCmd("去 68", "route artifice", ctx);
        ExpectCmd("qw 8", "route titan", ctx);
        ExpectCmd("qw sy", "route experimentation", ctx);

        // 10f. Info / bestiary & Traditional Chinese input
        ExpectCmd("详情 小黑", "info bracken", ctx);
        ExpectCmd("查看 半身鱼", "info thumper", ctx);
        ExpectCmd("xx bsy", "info thumper", ctx);
        ExpectCmd("xx tht", "info coil-head", ctx);
        ExpectCmd("xx dht", "info coil-head", ctx);
        ExpectCmd("详情 铲子", "info shovel", ctx);
        ExpectCmd("買 強光手電 2", "buy pro-flashlight 2", ctx);
        ExpectCmd("確認", "confirm", ctx);
        ExpectCmd("公司巡航車", "buy cruiser", ctx);

        // 10g. Dynamic modded items, moons & creatures
        ExpectCmd("买 等离子步枪 2", "buy plasma rifle 2", ctx);
        ExpectCmd("dlzbq 3", "buy plasma rifle 3", ctx);
        ExpectCmd("去 99", "route solace", ctx);
        ExpectCmd("静谧", "route solace", ctx);
        ExpectCmd("jm", "route solace", ctx);
        ExpectCmd("详情 梦魇潜行者", "info nightmare stalker", ctx);
        ExpectCmd("xx myqxz", "info nightmare stalker", ctx);

        // 10h. Strict English & runtime keyword collision protection
        foreach (string native in new[]
        {
            "c", "d", "y", "n", "st", "mo", "sh", "co", "de",
            "store", "moons", "buy shovel 2", "route titan", "confirm", "deny", "lgu", "czx"
        })
        {
            ExpectPassThrough(native, ctx);
        }

        // Runtime mod registering "ts" keyword must block Pinyin "ts" -> "eject"
        var modConflictCtx = new TerminalCommandContext
        {
            ExistingKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ts" }
        };
        ExpectPassThrough("ts", modConflictCtx);

        // 10i. Confirmation overrideOptions context
        var confirmCtx = new TerminalCommandContext { IsOverrideOptions = true, ExistingKeywords = ctx.ExistingKeywords };
        ExpectCmd("确认", "confirm", confirmCtx);
        ExpectCmd("qr", "confirm", confirmCtx);
        ExpectCmd("取消", "deny", confirmCtx);
        ExpectCmd("qx", "deny", confirmCtx);
        ExpectPassThrough("商店", confirmCtx);
        ExpectPassThrough("sd", confirmCtx);

        // 10j. Independent Chinese vs Pinyin toggle isolation
        ExpectPassThrough("商店", ctx, zh: false, py: false);
        ExpectPassThrough("sd", ctx, zh: false, py: false);
        ExpectCmd("商店", "store", ctx, zh: true, py: false);
        ExpectCmd("铲子 2", "buy shovel 2", ctx, zh: true, py: false);
        ExpectPassThrough("sd", ctx, zh: true, py: false);
        ExpectPassThrough("cz 2", ctx, zh: true, py: false);
        ExpectCmd("sd", "store", ctx, zh: false, py: true);
        ExpectCmd("cz 2", "buy shovel 2", ctx, zh: false, py: true);
        ExpectPassThrough("商店", ctx, zh: false, py: true);
        ExpectPassThrough("铲子 2", ctx, zh: false, py: true);
    }

    // 11. Wesley's Moons v7 & LLL clean-room on-demand pack (zero-leak isolation, 53 moons, dossiers, weathers, actions, CN/TW, terminal CN/Pinyin)
    {
        try
        {
            // 11a. Zero-leak isolation when Wesley plugins are NOT installed
            ModLocaleRegistry.ConfigureFromLoadedPlugins(
                new[] { "ainavt.lc.lethalconfig" },
                new[] { "LethalConfig" });
            LethalChineseConfig.EnableModpackCompat.Value = false;
            LethalChineseConfig.IsTraditional = false;
            LocalizationEngine.Reload();

            if (ModLocaleRegistry.IsWesleyActive)
                throw new Exception("PackWesley MUST be inactive when Wesley plugins are absent and EnableModpackCompat=false");
            if (LocalizationEngine.FormatMoonName("240 Alcatras") != "240 Alcatras")
                throw new Exception("Wesley moon name leaked while PackWesley inactive");
            Expect("Atlantica videotape", "Atlantica videotape");
            Expect("Autopsy Report", "Autopsy Report");
            Expect("End of shift", "End of shift");

            // Even with EnableModpackCompat=true, absent Wesley plugins MUST still keep PackWesley inactive
            LethalChineseConfig.EnableModpackCompat.Value = true;
            LocalizationEngine.Reload();
            if (ModLocaleRegistry.IsWesleyActive)
                throw new Exception("PackWesley MUST stay inactive when Wesley plugins are not installed");
            if (LocalizationEngine.FormatMoonName("98 Galetry") != "98 Galetry")
                throw new Exception("Wesley moon leaked without Wesley plugin installed");

            // 11b. Active Wesley suite auto-loads by exact GUID even when EnableModpackCompat=false!
            ModLocaleRegistry.ConfigureFromLoadedPlugins(
                new[] { "ainavt.lc.lethalconfig", "JacobG5.WesleyMoons", "MagicWesley.WesleysInteriorTools" },
                new[] { "LethalConfig", "WesleyMoons", "WesleysInteriorTools" });
            LethalChineseConfig.EnableModpackCompat.Value = false;
            LethalChineseConfig.IsTraditional = false;
            LocalizationEngine.Reload();

            if (!ModLocaleRegistry.IsWesleyActive)
                throw new Exception("PackWesley MUST auto-activate by exact GUID when JacobG5.WesleyMoons is installed (even with EnableModpackCompat=false)");
            // Generic modpack-common MUST still stay unloaded when EnableModpackCompat=false
            Expect("NOW ENTERING...", "NOW ENTERING...");
            // Vanilla actions MUST NOT be regressed by wesley.json
            Expect("Use door : [E]", "开关门 : [E]");
            Expect("Ring bell : [E]", "按铃 : [E]");
            Expect("Use horn : [E]", "鸣笛 : [E]");

            // Special / negative / hyphenated / alphanumeric moon name formatting & idempotency
            var moonChecks = new (string Raw, string EnglishFirst, string ChineseOnly)[]
            {
                ("240 Alcatras", "240 Alcatras (阿尔卡特拉斯)", "240 阿尔卡特拉斯"),
                ("98 Galetry", "98 Galetry (伽莱特里)", "98 伽莱特里"),
                ("-42 Hyx", "-42 Hyx (海克斯)", "-42 海克斯"),
                ("141-2 Centrus", "141-2 Centrus (森特鲁斯)", "141-2 森特鲁斯"),
                ("67-2 Vindict", "67-2 Vindict (温迪克特)", "67-2 温迪克特"),
                ("25 Fission-C", "25 Fission-C (裂变C)", "25 裂变C"),
                ("57 Asteroid-13", "57 Asteroid-13 (13号小行星)", "57 13号小行星"),
                ("135 Duckstroid-14", "135 Duckstroid-14 (鸭子小行星14)", "135 鸭子小行星14"),
                ("Researcher_6_x1753B", "Researcher_6_x1753B (研究员6号)", "研究员6号"),
                ("End", "End (终焉)", "终焉"),
                ("* End", "* End (终焉)", "* 终焉"),
                ("* 240 Alcatras (Minefield)", "* 240 Alcatras (阿尔卡特拉斯) (雷区)", "* 240 阿尔卡特拉斯 (雷区)"),
                ("* 240 Alcatras (Locked)", "* 240 Alcatras (阿尔卡特拉斯) (已上锁)", "* 240 阿尔卡特拉斯 (已上锁)"),
                ("* 98 Galetry (Forsaken)", "* 98 Galetry (伽莱特里) (遗弃之地)", "* 98 伽莱特里 (遗弃之地)")
            };

            LethalChineseConfig.MoonStyle.Value = MoonNameStyle.Both;
            foreach (var (raw, ef, _) in moonChecks)
            {
                string got = LocalizationEngine.FormatMoonName(raw);
                if (got != ef)
                    throw new Exception($"Wesley moon EnglishFirst mismatch for '{raw}': expected '{ef}', got '{got}'");
                string twice = LocalizationEngine.FormatMoonName(got);
                if (twice != ef)
                    throw new Exception($"Wesley moon FormatMoonName not idempotent for '{raw}': '{twice}'");
            }

            LethalChineseConfig.MoonStyle.Value = MoonNameStyle.ChineseOnly;
            foreach (var (raw, _, co) in moonChecks)
            {
                string got = LocalizationEngine.FormatMoonName(raw);
                if (got != co)
                    throw new Exception($"Wesley moon ChineseOnly mismatch for '{raw}': expected '{co}', got '{got}'");
            }
            LethalChineseConfig.MoonStyle.Value = MoonNameStyle.Both;

            // Ambiguous English noun moon names MUST NEVER hijack normal prose
            foreach (string prose in new[] { "End of shift", "Release button", "Core module", "Faith in the company", "Crowd control" })
            {
                string got = LocalizationEngine.FormatMoonName(prose);
                if (got != prose)
                    throw new Exception($"Prose collision guard failed for '{prose}': got '{got}'");
            }

            // 11c. Planet dossiers, Wesley special risk levels & Researcher_6_x1753B labels
            string alcatrasInfo = DynamicTranslator.TranslatePlanetInfo(
                "240 Alcatras\nPOPULATION: Deceased.\nCONDITIONS: Cold, mountainous terrain, very snowy.\nFAUNA: A desperate ecosystem, remaining fauna display aggressive behaviour.");
            if (!alcatrasInfo.Contains("240 Alcatras (阿尔卡特拉斯)") || !alcatrasInfo.Contains("已全部死亡。") || !alcatrasInfo.Contains("寒冷的山地地形"))
                throw new Exception("Alcatras dossier mismatch:\n" + alcatrasInfo);

            string hyveInfo = DynamicTranslator.TranslatePlanetInfo(
                "58 Hyve\nRISK LEVEL: B.. for Bees\nCONDITIONS: Rocky terrain highly populated by bee hives.");
            if (!hyveInfo.Contains("58 Hyve (蜂巢星)") || !hyveInfo.Contains("B……全是蜜蜂") || !hyveInfo.Contains("遍布蜂巢"))
                throw new Exception("Hyve dossier mismatch:\n" + hyveInfo);

            string duckInfo = DynamicTranslator.TranslatePlanetInfo("135 Duckstroid-14\nRISK LEVEL: QUACK");
            if (!duckInfo.Contains("135 Duckstroid-14 (鸭子小行星14)") || !duckInfo.Contains("嘎嘎"))
                throw new Exception("Duckstroid dossier mismatch:\n" + duckInfo);

            string hyxInfo = DynamicTranslator.TranslatePlanetInfo("-42 Hyx\nRISK LEVEL: I see you");
            if (!hyxInfo.Contains("-42 Hyx (海克斯)") || !hyxInfo.Contains("我看见你了"))
                throw new Exception("Hyx dossier mismatch:\n" + hyxInfo);

            string researcherInfo = DynamicTranslator.TranslatePlanetInfo(
                "Researcher_6_x1753B\nCREW: Deceased.\nCONDITION: Intact, aged, few components destroyed.");
            if (!researcherInfo.Contains("Researcher_6_x1753B (研究员6号)") || !researcherInfo.Contains("船员：已全部死亡。") || !researcherInfo.Contains("状况：主体尚存"))
                throw new Exception("Researcher_6_x1753B dossier mismatch:\n" + researcherInfo);

            // 11d. LLL & Wesley dynamic route / locked / simulate / discovery + wesley.cfg + actions + store/help polish
            Expect("Route to 240 Alcatras is currently locked.", "前往 240 Alcatras (阿尔卡特拉斯) 的航线目前处于锁定状态。");
            Expect("Simulating arrival to 98 Galetry", "正在模拟抵达 98 Galetry (伽莱特里)");
            Expect("The cost to route to 240 Alcatras is $500. It is currently Minefield on this moon.",
                "设定航线前往 240 Alcatras (阿尔卡特拉斯) 的费用为 $500。该星球当前天气为：雷区。");
            Expect("The cost to route to 98 Galetry is $0. It is currently Mild weather on this moon.",
                "设定航线前往 98 Galetry (伽莱特里) 的费用为 $0。该星球当前天气为：温和。");
            Expect("* The Company building //  Buying at 30%.", "* 公司大楼 // 当前收购价 30%。");
            Expect("* Walkie-talkie  //  Price: $10", "* Walkie-talkie (对讲机)  //  价格：$10");
            Expect("* Shovel  //  Price: $30   (20% OFF!)", "* Shovel (铲子)  //  价格：$30   (立减 20%！)");
            Expect("To see the list of other commands.", "查看其他可用终端指令列表。");
            Expect("To see the list of SellMyScrap v73+ commands.", "查看 SellMyScrap v73+ 可用指令列表。");
            Expect("Routing autopilot to -42 Hyx. Your new balance is $120.",
                "正在将自动驾驶目的地设为 -42 Hyx (海克斯)。您当前的余额为 $120。");
            Expect("Discovered: 240 Alcatras", "发现新航线：240 Alcatras (阿尔卡特拉斯)");
            Expect("Failsafe moon unlocked : 98 Galetry", "已恢复解锁星球：98 Galetry (伽莱特里)");
            Expect("Filter blockage: 65%", "过滤器堵塞度：65%");
            Expect("Insert machine parts [2/4] : [E]", "放入机械零件 [2/4] : [E]");
            Expect("Floor 3 : [E]", "前往 3 楼 : [E]");
            Expect("Inspect: [Z]", "检视 : [Z]");
            Expect("Squeeze : [RMB]", "挤压 : [右键]");
            Expect("Insert tape : [E]", "插入录像带 : [E]");

            // 11e. Wesley items, interiors, weathers, enemies, configs in CN & TW
            Expect("Atlantica videotape", "亚特兰蒂卡录像带");
            Expect("Failsafe floppy disk", "故障保护软盘");
            Expect("Webley", "Webley 玩偶");
            Expect("Rataratus", "鼠形能源核心");
            Expect("ContaminatedCentipede", "污染抱脸虫");
            Expect("Toy Store", "玩具店");
            Expect("Toy vault key", "玩具金库钥匙");
            Expect("Forsaken", "遗弃之地");
            Expect("Hallowed", "万圣异象");
            Expect("Minefield", "雷区");
            Expect("LockMoons", "锁定剧情星球");
            Expect("Banana launcher mode", "香蕉发射器模式");
            Expect("Carnophobia Mode", "低血腥模式");

            LethalChineseConfig.IsTraditional = true;
            LocalizationEngine.Reload();
            Expect("Route to 240 Alcatras is currently locked.", "前往 240 Alcatras (阿爾卡特拉斯) 的航線目前處於鎖定狀態。");
            Expect("Atlantica videotape", "亞特蘭蒂卡錄像帶");
            Expect("Failsafe floppy disk", "故障保護軟盤");
            Expect("Toy vault key", "玩具金庫鑰匙");
            Expect("LockMoons", "鎖定劇情星球");
            LethalChineseConfig.IsTraditional = false;
            LocalizationEngine.Reload();

            // 11f. Terminal Chinese & Pinyin routing for Wesley moons (including negative & hyphenated numbers)
            var wesleyMoons = new List<DynamicTerminalEntry>();
            foreach (var (num, eng) in new[]
            {
                ("240", "Alcatras"),
                ("98", "Galetry"),
                ("-42", "Hyx"),
                ("67-2", "Vindict"),
                ("141-2", "Centrus"),
                ("25", "Fission-C"),
                ("13", "Asteroid-13"),
                ("24", "Infernis")
            })
            {
                if (!LocalizationEngine.TryLookupMoonChineseName(eng, out string cn))
                    throw new Exception($"TryLookupMoonChineseName missing Wesley moon '{eng}'");
                wesleyMoons.Add(new DynamicTerminalEntry(eng.ToLowerInvariant(), cn, ChinesePinyinHelper.GetInitials(cn), num));
            }
            var wesleyTermCtx = new TerminalCommandContext { DynamicMoons = wesleyMoons };
            static void ExpectWesleyCmd(string input, string expected, TerminalCommandContext c)
            {
                if (!TerminalChineseCommands.TryTranslate(input, c, true, true, out string got) || got != expected)
                    throw new Exception($"Wesley TerminalCmd '{input}': expected '{expected}', got '{got}'");
            }
            ExpectWesleyCmd("去 240", "route alcatras", wesleyTermCtx);
            ExpectWesleyCmd("阿尔卡特拉斯", "route alcatras", wesleyTermCtx);
            ExpectWesleyCmd("aektls", "route alcatras", wesleyTermCtx);
            ExpectWesleyCmd("去 98", "route galetry", wesleyTermCtx);
            ExpectWesleyCmd("伽莱特里", "route galetry", wesleyTermCtx);
            ExpectWesleyCmd("gltl", "route galetry", wesleyTermCtx);
            ExpectWesleyCmd("去 -42", "route hyx", wesleyTermCtx);
            ExpectWesleyCmd("海克斯", "route hyx", wesleyTermCtx);
            ExpectWesleyCmd("hks", "route hyx", wesleyTermCtx);
            ExpectWesleyCmd("去 67-2", "route vindict", wesleyTermCtx);
            ExpectWesleyCmd("温迪克特", "route vindict", wesleyTermCtx);
            ExpectWesleyCmd("去 141-2", "route centrus", wesleyTermCtx);
            ExpectWesleyCmd("去 25", "route fission-c", wesleyTermCtx);
            // Traditional Chinese Wesley moon inputs
            ExpectWesleyCmd("伽萊特里", "route galetry", wesleyTermCtx);
            ExpectWesleyCmd("13號小行星", "route asteroid-13", wesleyTermCtx);
            ExpectWesleyCmd("溫迪克特", "route vindict", wesleyTermCtx);
            ExpectWesleyCmd("煉獄", "route infernis", wesleyTermCtx);
            ExpectWesleyCmd("去 44-Galetry", "route galetry", wesleyTermCtx);
        }
        finally
        {
            LethalChineseConfig.IsTraditional = false;
            LethalChineseConfig.MoonStyle.Value = MoonNameStyle.Both;
            ModLocaleRegistry.EnableAllPacks();
            LocalizationEngine.Reload();
        }
    }

    // 12. 0.2.2 Audit Regression & Data Invariant Gate (TW purity/idempotency, custom moons, regex priority,
    //     bad regex ErrorFiles counting, # @requires-any:, depth-2 zh-TW/, LethalConfig observer & paragraph fallback,
    //     and expanded CN/TW/Pinyin terminal ergonomics)
    {
        // 12a. Traditional Chinese conversion accuracy & idempotency
        var twChecks = new (string Simp, string ExpectedTw)[]
        {
            ("深渊裂谷", "深淵裂谷"),
            ("烟斗", "菸斗"),
            ("理发师", "理髮師"),
            ("盐碱平原", "鹽鹼平原"),
            ("皇后批准", "皇后批准"),
            ("这里干燥", "這裡乾燥"),
            ("制作人员", "製作人員"),
            ("剩余天数", "剩餘天數"),
            ("放到柜台上", "放到櫃檯上"),
            ("复制房间 ID", "複製房間 ID"),
            ("余额不足", "餘額不足"),
            ("处于", "處於"),
            ("1 小时后", "1 小時後"),
            ("贴图汉化总开关", "貼圖漢化總開關"),
            ("千难万险与艰苦厨房门槛", "千難萬險與艱苦廚房門檻"),
            ("简体中文", "簡體中文"),
            ("繁体中文", "繁體中文"),
            ("脉冲冲动与蝠鲼瘆人", "脈衝衝動與蝠鱝瘮人"),
            ("这家伙真恶心", "這傢伙真噁心")
        };
        foreach (var (s, expectedTw) in twChecks)
        {
            string got = ChineseVariantConverter.ToTraditional(s);
            if (got != expectedTw)
                throw new Exception($"ToTraditional mismatch for '{s}': expected '{expectedTw}', got '{got}'");
            string twice = ChineseVariantConverter.ToTraditional(got);
            if (twice != got)
                throw new Exception($"ToTraditional not idempotent for '{got}': '{twice}'");
        }
        // Main menu CREDITS must NEVER be hijacked by "信用点", Simplified option must stay "簡體中文" in TW,
        // and HIGH FEVER multiline key must hit exact lookup directly.
        LethalChineseConfig.IsTraditional = false;
        ModLocaleRegistry.EnableAllPacks();
        LocalizationEngine.Reload();
        Expect("CREDITS", "制作人员");
        Expect("Simplified", "简体中文");
        Expect("Traditional", "繁體中文");
        Expect("HIGH FEVER DETECTED!!!\nFOREIGN BODIES DETECTED!!!\nIRREGULAR BRAINWAVE DETECTED!!!",
            "检测到高烧！！！\n检测到体内异物！！！\n检测到脑波异常！！！");
        LethalChineseConfig.IsTraditional = true;
        LocalizationEngine.Reload();
        Expect("CREDITS", "製作人員");
        Expect("Simplified", "簡體中文");
        Expect("Traditional", "繁體中文");
        LethalChineseConfig.IsTraditional = false;

        // mods/*.cfg must load cleanly under SetActivePacksForTesting without requiring LoadedGuids
        ModLocaleRegistry.SetActivePacksForTesting(ModLocaleRegistry.PackTooManyEmotes);
        LocalizationEngine.Reload();
        Expect("Page [2 / 5]", "第 [2 / 5] 页");

        // 12b. LethalConfig observer MUST NOT fire on already-translated multi-line blocks, AND must support \n\n paragraph fallback
        LethalChineseConfig.EnableModpackCompat.Value = false;
        ModLocaleRegistry.ConfigureFromLoadedPlugins(
            new[] { "ainavt.lc.lethalconfig" },
            new[] { "LethalConfig" });
        LocalizationEngine.Reload();
        var observedMissing = new List<string>();
        string lcTranslatedBlock = LethalConfigTextFormatter.FormatConfigInfo(
            "<b>Culling type</b>\n\nThe culling type to use.\nOptions:\n\"PortalOcclusionCulling\": Hides all the rooms that aren't visible to the camera (Recommended)\n\"DepthCulling\": Hides rooms that aren't adjacent to the player's current room\n\nDefault: PortalOcclusionCulling",
            miss => observedMissing.Add(miss));
        if (observedMissing.Count != 0)
            throw new Exception($"LethalConfig observer falsely reported {observedMissing.Count} line(s) for already-translated block: {string.Join(" | ", observedMissing)}");
        if (!lcTranslatedBlock.Contains("剔除方式") || !lcTranslatedBlock.Contains("视野剔除模式"))
            throw new Exception("LethalConfig whole-block check failed: " + lcTranslatedBlock);

        observedMissing.Clear();
        string lcParagraphMix = LethalConfigTextFormatter.FormatConfigInfo(
            "<b>CustomOption</b>\n\nThe current maximum number of simultaneously audible sounds in the game. Game default: 40\n\nBrand new untranslated second paragraph xyz.\n\nDefault: 40",
            miss => observedMissing.Add(miss));
        if (!lcParagraphMix.Contains("游戏中同时可听见的最大音效数量") || !lcParagraphMix.Contains("Brand new untranslated second paragraph xyz."))
            throw new Exception("LethalConfig paragraph fallback failed: " + lcParagraphMix);
        if (!observedMissing.Any(m => m.Contains("Brand new untranslated second paragraph")))
            throw new Exception("LethalConfig observer missed untranslated second paragraph");

        // 12c. Custom loader contract: bad regex -> ErrorFiles > 0, # @requires-any:, Key= empty value, depth-2 zh-TW/,
        //      custom moons, custom regex priority over DynamicTranslator, ReloadVersion monotonic increment
        string tmpAudit = Path.Combine(Path.GetTempPath(), "lc_audit12_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(tmpAudit, "packA", "subMod", "zh-TW"));
            // Bad regex file (JSON valid, 1 invalid regex)
            File.WriteAllText(Path.Combine(tmpAudit, "bad_rx.json"),
                """
                {
                  "_meta": { "name": "Bad Regex Pack" },
                  "entries": { "AuditGoodKey": "审计正常词条" },
                  "regex": { "^Broken([0-9+$": "坏正则 $1" }
                }
                """);
            // Disabled bad regex file (MUST NOT increment ErrorFiles / ErrorIssueCount)
            File.WriteAllText(Path.Combine(tmpAudit, "disabled_bad_rx.json"),
                """
                {
                  "_meta": { "name": "Disabled Bad Regex", "enabled": false },
                  "regex": { "^DisabledBroken([0-9+$": "不应报错 $1" }
                }
                """);
            // Valid .cfg with # @requires-any: + empty value Key= + custom moon + high-priority custom regex
            File.WriteAllText(Path.Combine(tmpAudit, "custom_mod.cfg"),
                "# @name: Audit CFG Pack\n" +
                "# @requires-any: com.audit.present, com.audit.alt\n" +
                "EmptyPlaceholder=\n" +
                "r:^(\\d+) Keys Collected$=已收集 $1 把自定义钥匙\n" +
                "r:^Charge \\((\\d+)%\\) : \\[LMB\\]$=自定义充能 ($1%) : [左键]\n" +
                "# @section: moons\n" +
                "Cyberia=赛博星\n");
            // Depth-2 subfolder + zh-TW/ override with 峽谷 / 批准 (must NOT be double-converted to 峽穀 / 批準)
            File.WriteAllText(Path.Combine(tmpAudit, "packA", "subMod", "zh-TW", "tw_only.json"),
                """
                {
                  "_meta": { "name": "Depth-2 TW Override" },
                  "entries": { "AuditTwKey": "峽谷批准測試" },
                  "regex": { "^Canyon (\\d+)$": "峽谷 $1 號" }
                }
                """);

            ModLocaleRegistry.ConfigureFromLoadedPlugins(
                new[] { "ainavt.lc.lethalconfig", "com.audit.present" },
                new[] { "LethalConfig", "AuditPresent" });
            LocalizationEngine.SetCustomLocalesDir(tmpAudit);
            int verBefore = LocalizationEngine.ReloadVersion;
            bool prevThrow = Plugin.Log.ThrowOnWarning;
            Plugin.Log.ThrowOnWarning = false;
            try
            {
                LethalChineseConfig.IsTraditional = false;
                LocalizationEngine.Reload(writeDiagnosticReport: true);
            }
            finally
            {
                Plugin.Log.ThrowOnWarning = prevThrow;
            }
            if (LocalizationEngine.ReloadVersion <= verBefore)
                throw new Exception("ReloadVersion did not increment on Reload()");

            var s = LocalizationEngine.LastCustomSummary;
            if (s.ErrorFiles != 1 || s.ErrorIssueCount != 1)
                throw new Exception($"Active bad regex MUST give ErrorFiles==1 & ErrorIssueCount==1 (disabled bad regex excluded), got ErrorFiles={s.ErrorFiles}, ErrorIssueCount={s.ErrorIssueCount}");
            if (s.EmptyEntries < 1)
                throw new Exception($"CFG Key= empty value MUST increment EmptyEntries (got {s.EmptyEntries})");
            if (s.Issues.Any(i => i.Message.Contains("CFG 行格式无效")))
                throw new Exception("CFG Key= empty value falsely emitted format-invalid warning");

            // Custom regex beats built-in DynamicTranslator ("3 Keys Collected" & "Charge (50%) : [LMB]")
            Expect("3 Keys Collected", "已收集 3 把自定义钥匙");
            Expect("Charge (50%) : [LMB]", "自定义充能 (50%) : [左键]");

            // Custom moon works in FormatMoonName (EnglishFirst + ChineseOnly)
            if (LocalizationEngine.FormatMoonName("99 Cyberia") != "99 Cyberia (赛博星)")
                throw new Exception("Custom moon EnglishFirst failed: " + LocalizationEngine.FormatMoonName("99 Cyberia"));
            LethalChineseConfig.MoonStyle.Value = MoonNameStyle.ChineseOnly;
            if (LocalizationEngine.FormatMoonName("99 Cyberia") != "99 赛博星")
                throw new Exception("Custom moon ChineseOnly failed: " + LocalizationEngine.FormatMoonName("99 Cyberia"));
            LethalChineseConfig.MoonStyle.Value = MoonNameStyle.Both;

            // Depth-2 zh-TW/ loads AND runtime regex does NOT double-convert 峽谷 -> 峽穀
            Plugin.Log.ThrowOnWarning = false;
            try
            {
                LethalChineseConfig.IsTraditional = true;
                LocalizationEngine.Reload();
            }
            finally
            {
                Plugin.Log.ThrowOnWarning = prevThrow;
            }
            Expect("AuditTwKey", "峽谷批准測試");
            Expect("Canyon 7", "峽谷 7 號");

            // # @requires-any: skips when target mod absent
            ModLocaleRegistry.ConfigureFromLoadedPlugins(
                new[] { "ainavt.lc.lethalconfig" },
                new[] { "LethalConfig" });
            Plugin.Log.ThrowOnWarning = false;
            try
            {
                LethalChineseConfig.IsTraditional = false;
                LocalizationEngine.Reload();
            }
            finally
            {
                Plugin.Log.ThrowOnWarning = prevThrow;
            }
            if (LocalizationEngine.FormatMoonName("99 Cyberia") != "99 Cyberia")
                throw new Exception("# @requires-any: failed to skip when target mod absent");
        }
        finally
        {
            LocalizationEngine.SetCustomLocalesDir(null);
            LethalChineseConfig.IsTraditional = false;
            LethalChineseConfig.MoonStyle.Value = MoonNameStyle.Both;
            ModLocaleRegistry.EnableAllPacks();
            LocalizationEngine.Reload();
            if (Directory.Exists(tmpAudit)) Directory.Delete(tmpAudit, true);
        }

        // 12d. Expanded Terminal CN/TW/Pinyin Ergonomics & Collision Protection
        var ergoCtx = new TerminalCommandContext
        {
            ExistingKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "store", "moons", "help", "buy", "route", "info", "confirm", "deny", "switch", "ping", "flash", "transmit"
            },
            DynamicItems = new List<DynamicTerminalEntry>
            {
                new("signal flare", "信号弹", "xhd"),
                new("locator", "定位仪", "dwy"),
                new("potion2", "药水2", "ys2")
            },
            DynamicMoons = new List<DynamicTerminalEntry>
            {
                new("galetry", "伽莱特里", "gltl", "98"),
                new("cyberia", "赛博星", "sbx", "99")
            },
            DynamicCreatures = new List<DynamicTerminalEntry>
            {
                new("bracken", "小黑", "xh")
            }
        };
        void ExpectErgo(string input, string expected, bool zh = true, bool py = true)
        {
            if (!TerminalChineseCommands.TryTranslate(input, ergoCtx, zh, py, out var got) || got != expected)
                throw new Exception($"Terminal ergo '{input}' (zh={zh},py={py}) => '{got}', expected '{expected}'");
        }
        // Traditional commands
        ExpectErgo("公司大樓", "route company");
        ExpectErgo("傳輸 快回船", "transmit 快回船");
        ExpectErgo("貨車", "buy cruiser");
        ExpectErgo("買 2把鏟子", "buy shovel 2");
        // Prefix quantities & Chinese numerals
        ExpectErgo("买 2个铲子", "buy shovel 2");
        ExpectErgo("2把铲子", "buy shovel 2");
        ExpectErgo("买两把铲子", "buy shovel 2");
        ExpectErgo("铲子 两个", "buy shovel 2");
        ExpectErgo("买三个强光手电", "buy pro-flashlight 3");
        // Mixed CN+EN & numbered moons
        ExpectErgo("去 Titan", "route titan");
        ExpectErgo("前往 Artifice", "route artifice");
        ExpectErgo("去 44-Galetry", "route galetry");
        ExpectErgo("去 41 实验", "route experimentation");
        ExpectErgo("41 实验", "route experimentation");
        ExpectErgo("买 Shovel 2", "buy shovel 2");
        ExpectErgo("查看 Bracken", "info bracken");
        // Postfix INFO
        ExpectErgo("小黑 info", "info bracken");
        ExpectErgo("小黑 详情", "info bracken");
        ExpectErgo("铲子 info", "info shovel");
        // English verb + Chinese target when Pinyin initials OFF
        ExpectErgo("route 泰坦", "route titan", zh: true, py: false);
        ExpectErgo("buy 铲子 2", "buy shovel 2", zh: true, py: false);
        ExpectErgo("info 小黑", "info bracken", zh: true, py: false);
        // Natural phrasing
        ExpectErgo("卖货", "route company");
        ExpectErgo("飞 泰坦", "route titan");
        ExpectErgo("订购 铲子 2", "buy shovel 2");
        ExpectErgo("月亮", "moons");
        ExpectErgo("看商店", "store");
        ExpectErgo("不要", "deny");
        // Collision safety: modded items starting with 信号/定位 MUST NOT be hijacked by ArgPassZh; bare 雷达 MUST NOT buy radar-booster;
        // punctuation in ArgPass commands MUST NOT shift tail; digit-suffixed modded items MUST match exact before SplitQuantity.
        ExpectErgo("信号弹", "buy signal flare");
        ExpectErgo("定位仪", "buy locator");
        ExpectErgo("药水2", "buy potion2");
        ExpectErgo("切换：Alan", "switch Alan");
        ExpectErgo("！！切换 Alan", "switch Alan");
        if (TerminalChineseCommands.TryTranslate("雷达", ergoCtx, true, true, out var radarHit))
            throw new Exception($"Bare '雷达' must NOT trigger accidental radar-booster purchase (got '{radarHit}')");
        ExpectErgo("雷达信标", "buy radar-booster");
    }
}
Console.WriteLine($"PASS: {verbs.Count * 5} prompts per locale, CN -> TW -> CN + 0.2.0 architecture + modpack compat + EnableModpackCompat + 0.2.2 custom/addon + terminal Chinese/Pinyin + Wesley's Moons v7 + audit invariants (12 suites)");
