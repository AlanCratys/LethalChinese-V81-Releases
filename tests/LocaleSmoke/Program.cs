using System.Text.Json;
using System.Text.RegularExpressions;
using LethalChinese.Config;
using LethalChinese.Localization;

string root = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? ".");
string[] sources = args.Contains("--stdin")
    ? JsonSerializer.Deserialize<string[]>(Console.In.ReadToEnd())!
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
    string commands = tw ? "輸入 help 查指令 | moons 查航線 | store 看商店" : "输入 help 查指令 | moons 查航线 | store 看商店";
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
    var labels = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(
        Path.Combine(root, "assets", "locales", tw ? "zh-TW" : "zh-CN", "mod-ui.json")))!;
    const string wheelPrefix = "EmoteWheel/";
    foreach (var (key, label) in labels.Where(pair => pair.Key.StartsWith(wheelPrefix, StringComparison.Ordinal)))
    {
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
    var missions = JsonSerializer.Deserialize<Dictionary<string, string>>(
        File.ReadAllText(Path.Combine(path, "mod-ui.json")))!.Keys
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
    Expect("Masked Mimic Player Cosmetics", tw ? "假人模仿玩家妝容" : "假人模仿玩家妆容");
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
Console.WriteLine($"PASS: {verbs.Count * 5} prompts per locale, CN -> TW -> CN");
