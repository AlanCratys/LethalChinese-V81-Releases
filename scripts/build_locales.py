# -*- coding: utf-8 -*-
"""
Independent glossary & locale builder for ALAN_TEAM.LethalChinese.
Generates modular clean-room zh-CN and zh-TW dictionaries:
  - core.json      (Menus, Settings, HUD, Prompts, Items, Scrap, Monsters, Weather, Cruiser, Death causes)
  - terminal.json  (Terminal OS, Help, Store, Moons, Planet Info, Radar Booster, Storage, Bestiary/Sigurd headers)
  - mod-compat.cfg (Third-party mod compat + LethalConfig + dynamic regex rules)
"""
import argparse
import ctypes
import tempfile
import json
from pathlib import Path

LOCALES = Path(__file__).resolve().parents[1] / "assets" / "locales"

_kernel32 = ctypes.windll.kernel32
_LCMAP_TRADITIONAL_CHINESE = 0x04000000

TW_PHRASE_FIXES = [
    ("简体中文", "繁體中文"),
    ("设置", "設定"),
    ("默认", "預設"),
    ("信息", "資訊"),
    ("数据", "資料"),
    ("文件", "檔案"),
    ("服务器", "伺服器"),
    ("客户端", "用戶端"),
    ("内存", "記憶體"),
    ("鼠标", "滑鼠"),
    ("屏幕", "螢幕"),
    ("视频", "影片"),
    ("音频", "音訊"),
    ("游戏", "遊戲"),
    ("模组", "模組"),
    ("信号翻译器", "訊號翻譯器"),
    ("生物图鉴", "生物圖鑑"),
    ("半身鱼", "半身魚"),
    ("公司巡航车", "公司巡航車"),
    ("强光手电", "強光手電"),
    ("电击枪", "電擊槍"),
    ("震爆弹", "震爆彈"),
    ("雷达信标", "雷達信標"),
]


def to_traditional(text: str) -> str:
    if not text:
        return text
    working = text
    for s, t in TW_PHRASE_FIXES:
        working = working.replace(s, t)
    buf_len = _kernel32.LCMapStringEx(
        "zh-CN", _LCMAP_TRADITIONAL_CHINESE, working, -1, None, 0, None, None, 0
    )
    if buf_len <= 0:
        return working
    buf = ctypes.create_unicode_buffer(buf_len + 1)
    _kernel32.LCMapStringEx(
        "zh-CN", _LCMAP_TRADITIONAL_CHINESE, working, -1, buf, buf_len, None, None, 0
    )
    return buf.value


# ---------------------------------------------------------------------------
# 1. Core Dictionary (Menus, Settings, HUD, Prompts, Items, Monsters, Weather)
# ---------------------------------------------------------------------------
CORE_ENTRIES = {
    # Main Menu & Lobby & Buttons
    "ONLINE": "在线模式",
    "LAN": "局域网模式",
    "PLAY": "开始游戏",
    "HOST": "创建房间",
    "JOIN A CREW": "加入船员",
    "JOIN": "加入",
    "SETTINGS": "设置",
    "CREDITS": "制作人员",
    "QUIT": "退出游戏",
    "CONTINUE": "继续",
    "BACK": "返回",
    "CONFIRM": "确认",
    "CANCEL": "取消",
    "DENY": "取消",
    "APPLY": "应用",
    "RESET": "重置",
    "SAVE": "保存",
    "DELETE": "删除",
    "REFRESH": "刷新",
    "START": "开始",
    "READY": "已准备",
    "NOT READY": "未准备",
    "RESUME": "继续游戏",
    "INVITE FRIENDS": "邀请好友",
    "CHANGE KEYBINDS": "修改按键绑定",
    "Change keybinds": "修改按键绑定",
    "DISCARD": "放弃更改",
    "DISCARD CHANGES": "放弃更改",
    "Confirm changes?": "确认保存更改？",
    "[ Back ]": "[ 返回 ]",
    "[ Confirm ]": "[ 确认 ]",
    "[ Continue ]": "[ 继续 ]",
    "[ Play again ]": "[ 再来一局 ]",
    "[ Refresh ]": "[ 刷新 ]",
    "[ Remove my score ]": "[ 清除我的成绩 ]",
    "[ Delete files and restart]": "[ 删除存档并重启 ]",
    "[ At least two players needed to start! ]": "[ 至少需要两名玩家才能开始！ ]",
    "[ Must be server host. ]": "[ 仅限房主操作。 ]",
    "[ Players are loading. ]": "[ 玩家正在加载中。 ]",
    "> CONFIRM": "> 确认",
    "> DENY": "> 取消",
    "Confirm": "确认",
    "Cancel": "取消",
    "Back": "返回",
    "Quit": "退出",
    "Settings": "设置",
    "Resume": "继续游戏",
    "Host": "创建房间",
    "Host LAN Server:": "创建局域网房间：",
    "Join a crew": "加入船员",
    "Online": "在线模式",
    "Launch mode:": "启动模式：",
    "Server name": "房间名称",
    "Server tag": "房间标签",
    "Public": "公开",
    "Friends-only": "仅限好友",
    "Invite only": "仅限邀请",
    "INVITE ONLY means you must send invites through Steam for players to join.": "仅限邀请表示你必须通过 Steam 发送邀请，其他玩家才能加入。",
    "FRIENDS ONLY means only friends or invited people can join.": "仅限好友表示只有好友或受邀玩家才能加入。",
    "PUBLIC means your game will be visible on the server list for all to see.": "公开模式表示你的房间会显示在公共服务器列表中，所有人均可加入。",
    "PUBLIC means your game will be visible on the lobby list by anyone on your network.": "公开模式表示局域网内所有人都能在房间列表中看到你的房间。",
    "IP ONLY means your game will be joinable by anyone who has the ip & port.": "仅限 IP 表示任何知道 IP 与端口的玩家都可以加入。",
    "LOCALHOST means your game will only be joinable from your local machine.": "仅限本机表示只有当前设备可以加入该房间。",
    "The host is detected to be using a modified version of Lethal Company; you are likely to experience unintended behavior. (Modding requires caution and is not supported.)": "检测到房主正在使用模组版《致命公司》，您可能会遇到意外行为。（使用模组需谨慎，官方不提供支持。）",
    "The host may be using a modified version of Lethal Company; you might experience unintended behavior. (Modding requires caution and is not supported.)": "房主可能正在使用模组版《致命公司》，您可能会遇到意外行为。（使用模组需谨慎，官方不提供支持。）",
    "The host is detected to be using a modified version of Lethal Company; you are likely to experience unintended behavior. (Modifying Lethal Company is dangerous and not recommended.)": "检测到房主正在使用模组版《致命公司》，您可能会遇到意外行为。（修改游戏存在风险，官方不建议这么做。）",
    "File name:": "存档名称：",
    "File name": "存档名称",
    "Name your file...": "为存档命名……",
    "Enter a name...": "输入房间名称……",
    "File name...": "输入存档名称……",
    "Seed number:": "地图种子：",
    "Seed number": "地图种子",
    "Randomize": "随机生成",
    "[ Randomize ]": "[ 随机生成 ]",
    "Save Files": "存档列表",
    "Challenge Moon": "挑战星球",
    "CHALLENGE RESULTS:": "挑战结果：",
    "Save File": "存档",
    "File 1": "存档 1",
    "File 2": "存档 2",
    "File 3": "存档 3",
    "LOADING...": "加载中...",
    "Loading...": "加载中...",
    "CONNECTING...": "正在连接...",
    "WAITING FOR CREW...": "等待船员加入...",
    "SERVER FULL": "房间已满",
    "An error occured!": "发生错误！",
    "An error occurred!": "发生错误！",
    "An error occured! Try again": "发生错误，请重试。",
    "DISCONNECTED": "已断开连接",
    "You were kicked from the server.": "你已被移出房间。",
    "The host disconnected.": "房主已断开连接。",
    "A member of the server has blocked you!": "房间内有成员屏蔽了你！",
    "CREW:": "船员：",

    # Settings & Input
    "DISPLAY": "显示",
    "AUDIO": "音频",
    "CONTROLS": "控制",
    "ACCESSIBILITY": "辅助功能",
    "Display mode": "显示模式",
    "Display mode:": "显示模式：",
    "Fullscreen": "全屏",
    "Windowed fullscreen": "无边框窗口",
    "Maximized window": "最大化窗口",
    "Windowed": "窗口化",
    "Frame rate cap": "帧率上限",
    "Frame rate cap:": "帧率上限：",
    "Uncapped": "无限制",
    "Use monitor (V-Sync)": "垂直同步 (V-Sync)",
    "Gamma/Brightness": "亮度 / 伽马",
    "Gamma/Brightness:": "亮度 / 伽马：",
    "Brightness:": "亮度：",
    "Master volume": "主音量",
    "Look sensitivity": "视角灵敏度",
    "Invert Y-Axis": "反转 Y 轴",
    "Push to talk": "按键说话",
    "Voice activation": "自由麦",
    "Voice mode": "语音模式",
    "Microphone": "麦克风",
    "Arachnophobia mode": "蜘蛛恐惧症模式",
    "Current input device:": "当前输入设备：",
    "Input:": "输入：",
    "Key:": "按键：",
    "ENABLED": "已启用",
    "DISABLED": "已禁用",
    "Enabled": "已启用",
    "Disabled": "已禁用",
    "ON": "开",
    "OFF": "关",
    "[LMB]": "[左键]",
    "[RMB]": "[右键]",
    "[TAB]": "[TAB]",
    "[R-Trigger]": "[右扳机]",
    "[D-pad up]": "[方向键上]",
    "[D-pad down]": "[方向键下]",

    # HUD / Gameplay Prompts / Ship Controls / Cruiser
    "HANDS FULL": "双手已满",
    "[Hands full]": "[双手已满]",
    "[ Not holding items ]": "[ 未手持物品 ]",
    "Inventory full!": "背包已满！",
    "WEIGHT:": "负重：",
    "PROFIT QUOTA:": "利润配额：",
    "PROFIT QUOTA": "利润配额",
    "NEW PROFIT QUOTA:": "新的利润配额：",
    "NEW PROFIT QUOTA": "新的利润配额",
    "PROFIT:": "收益：",
    "DEADLINE:": "截止期限：",
    "DEADLINE": "截止期限",
    "DAYS LEFT": "剩余天数",
    "NOW": "就是今天",
    "Now": "当前",
    "Items / tools": "道具 / 工具",
    "Miniatures": "微缩模型",
    "CRITICAL INJURY": "重伤警告",
    "SPECTATING": "观战中",
    "(Spectating:": "(观战中：",
    "(Spectating: )": "(观战中：)",
    "YOU ARE DEAD": "你已阵亡",
    "DECEASED": "已阵亡",
    "ALIVE": "存活",
    "MISSING": "失踪",
    "ALL PLAYERS DEAD": "全员阵亡",
    "PERFORMANCE REPORT": "绩效报告",
    "QUOTA REACHED": "配额已达成",
    "YOU ARE FIRED": "你被解雇了",
    "DISCIPLINARY PROCESS": "纪律处分程序",
    "WARNING!": "警告！",
    "ALERT!": "警报！",
    "AUTOPILOT": "自动驾驶",
    "AUTOPILOT SHIP": "飞船自动驾驶",
    "SHIP LEAVING": "飞船即将起飞",
    "SHIP LEAVING IN 1 HOUR": "飞船将在 1 小时后起飞",
    "LANDING": "正在降落",
    "IN ORBIT": "轨道待命中",
    "Orbiting:": "当前环绕：",
    "LANDED": "已着陆",
    "ROUTING": "正在航行",
    "SCANNING...": "扫描中...",
    "TOTAL": "总计",
    "VALUE": "价值",
    "Value:": "价值：",
    "Amount:": "数量：",
    "Item:": "物品：",
    "Collected:": "已回收：",
    "Scrap collected": "回收废料",
    "Days on the job": "工作天数",
    "Steps taken": "行走步数",
    "Deaths": "死亡次数",
    "Your rank:": "当前职级：",
    "Notes:": "评语：",
    "Most profitable": "最佳员工",
    "The laziest employee": "最摸鱼员工",
    "The most paranoid": "最警惕员工",
    "Sustained the most injuries": "受伤最多",
    "DOOR HYDRAULICS:": "舱门液压：",
    "[LIFE SUPPORT: OFFLINE]": "[维生系统：离线]",
    "[Near activity detected!]": "[检测到附近存在生命活动！]",
    "Press [E] to pick up": "按 [E] 拾取",
    "Grab : [E]": "拾取 : [E]",
    "Grab: [E]": "拾取 : [E]",
    "Drop : [G]": "丢弃 : [G]",
    "Use : [LMB]": "使用 : [左键]",
    "Scan : [RMB]": "扫描 : [右键]",
    "Inspect : [Z]": "检视 : [Z]",
    "Inspect: [Z]": "检视 : [Z]",
    "Inspect map : [Z]": "查看地图 : [Z]",
    "Sprint: [Shift]": "冲刺 : [Shift]",
    "Switch item : [Scroll]": "切换物品 : [滚轮]",
    "Use door": "开关门",
    "Open gift": "拆开礼物",
    "Start game": "开始游戏",
    "Ship in motion": "飞船航行中",
    "[Ship in motion]": "[飞船航行中]",
    "Target on ship": "目标在飞船上",
    "Signal lost": "信号丢失",
    "Antenna stored": "天线已收纳",
    "CLEAR!": "晴朗！",
    "Power button : [Q]": "电源开关 : [Q]",
    "Quit terminal : [TAB]": "退出终端 : [TAB]",
    "Shake can : [Q]": "摇晃喷漆罐 : [Q]",
    "Confirm: [B]   |   Rotate: [R]   |   Store: [X]": "确认摆放: [B]   |   旋转: [R]   |   收入仓库: [X]",
    "Confirm: [V]   |   Rotate: [R]   |   Store: [X]": "确认摆放: [V]   |   旋转: [R]   |   收入仓库: [X]",
    "Press [B] to rearrange objects in your ship and [V] to confirm.": "按 [B] 移动船内家具，按 [V] 确认摆放。",
    "Press [B] to rearrange fish in your ship and [V] to confirm.": "按 [B] 移动金鱼缸，按 [V] 确认摆放。",
    "Tell autopilot ship to leave early : [RMB] (Hold)": "投票提前起飞 : [长按右键]",
    "Tell autopilot ship to leave early : [R-trigger] (Hold)": "投票提前起飞 : [长按右扳机]",
    "(Cannot hold until ship has landed)": "（需等飞船着陆后方可操作）",
    "(Requires battery-powered item)": "（需要可充电设备）",
    "[Cannot pull valve]": "[无法转动阀门]",
    "[Pulling valve]": "[正在转动阀门]",
    "[Pulling cord]": "[正在拉动拉绳]",
    "[ Trying ignition ]": "[ 正在尝试点火 ]",
    "[Nothing to store]": "[没有可收纳的物品]",
    "[Wait for ship to land]": "[请等待飞船降落]",
    "[No items available]": "[暂无可用物品]",
    "[No items in stock!]": "[库存已空！]",
    "Enter": "进入",
    "Exit": "离开",
    "Open": "打开",
    "Close": "关闭",
    "Locked": "已上锁",
    "Use key": "使用钥匙",
    "Climb": "攀爬",
    "Use terminal": "使用终端",
    "Pull lever": "拉动拉杆",
    "Start ship": "启动飞船",
    "Beam out": "反向传送",
    "Beam up": "传送回船",
    "Lift glass": "掀开玻璃盖",
    "Shut glass": "合上玻璃盖",
    "Open glass": "打开玻璃盖",
    "Close glass": "关闭玻璃盖",
    "Spray": "喷洒",
    "Switch light": "开关灯光",
    "Play with toy": "把玩玩具",
    "You've got work to do.": "你还有活要干。",
    "You've got work to do": "你还有活要干",
    "Try ignition": "尝试点火",
    "Turn off engine": "关闭引擎",
    "Open hood": "打开引擎盖",
    "Close hood": "关闭引擎盖",
    "Open back door": "打开后车门",
    "Close back door": "关闭后车门",
    "Toggle headlights": "开关车灯",
    "Toggle windshield wipers": "开关雨刷",
    "Shift into drive": "挂入前进挡",
    "Shift into reverse": "挂入倒车挡",
    "Shift into park": "挂入驻车挡",
    "Sit in driver seat": "坐上驾驶座",
    "Sit in passenger seat": "坐上副驾驶座",
    "Honk horn": "鸣笛",
    "Boost": "加速",
    "Eject": "弹射",
    "Land ship": "降落飞船",
    "Ring bell": "按铃",
    "Sell": "出售",
    "Charge item": "给物品充电",
    "Switch camera": "切换监控画面",
    "Turn on/off": "开关电源",
    "Flush": "冲水",
    "Toggle light": "开关灯光",
    "Open door": "开门",
    "Close door": "关门",
    "Press button": "按下按钮",
    "Wait for ship to land": "等待飞船降落",
    "Ship is already in orbit": "飞船已在轨道中",
    "Pulling lever...": "正在拉动拉杆...",
    "Cannot be sold": "无法出售",
    "Place on counter": "放到柜台上",
    "Deposit items on counter": "将物品放在柜台上",
    "Switch radar": "切换雷达视角",
    "Power": "电力",
    "Door power": "舱门电力",
    "Hydraulic door": "液压舱门",
    "Main entrance": "正门入口",
    "Fire exit": "消防出口",
    "Emergency exit": "紧急出口",
    "Breaker box": "配电箱",
    "Valve": "阀门",
    "Pull apparatus": "拔出反应堆核心",
    "WARNING: Radiation levels increasing": "警告：辐射水平正在上升",
    "Power surge detected": "检测到电力浪涌",
    "Found journal entry:": "发现新日志记录：",
    "Cause of death: Gravity": "死因：坠落",
    "Cause of death: Bludgeoning": "死因：钝器重击",
    "Cause of death: Mauling": "死因：撕咬致死",
    "Cause of death: Gunshots": "死因：枪击",
    "Cause of death: Blast": "死因：爆炸",
    "Cause of death: Strangulation": "死因：窒息/勒毙",
    "Cause of death: Suffocation": "死因：窒息",
    "Cause of death: Drowning": "死因：溺水",
    "Cause of death: Abandoned": "死因：被遗弃在星球",
    "Cause of death: Electrocution": "死因：触电",
    "Cause of death: Crushing": "死因：碾压",
    "Cause of death: Burning": "死因：烧死",
    "Cause of death: Stabbing": "死因：刺杀",
    "Cause of death: Snipped": "死因：被剪断",
    "Cause of death: Unknown": "死因：未知",
    "Enemy type:": "生物种类：",
    "Enemy:": "威胁目标：",

    # Weather
    "None": "晴朗",
    "Clear": "晴朗",
    "Mild": "温和",
    "Rainy": "雨天",
    "Stormy": "雷暴",
    "Foggy": "大雾",
    "Flooded": "洪水",
    "Eclipsed": "日食",
    "DustClouds": "沙尘",
    "Dust Clouds": "沙尘",

    # Store Equipment & Tools (Community Consensus)
    "Walkie-talkie": "对讲机",
    "Flashlight": "手电筒",
    "Shovel": "铲子",
    "Lockpicker": "开锁器",
    "Pro-flashlight": "强光手电",
    "Stun grenade": "震爆弹",
    "Boombox": "音响",
    "TZP-Inhalant": "TZP 吸入剂",
    "Zap gun": "电击枪",
    "Jetpack": "喷气背包",
    "Extension ladder": "伸缩梯",
    "Radar-booster": "雷达信标",
    "Spray paint": "喷漆",
    "Weed killer": "除草剂",
    "Belt bag": "腰包",
    "Cruiser": "公司巡航车",
    "Company Cruiser": "公司巡航车",
    "Company cruiser": "公司巡航车",
    "Survival kit": "生存套件",
    "Key": "钥匙",
    "Shotgun": "霰弹枪",
    "Ammo": "霰弹枪弹药",
    "Shotgun shell": "霰弹枪弹药",
    "Homemade flashbang": "自制闪光弹",
    "Easter egg": "复活节彩蛋",
    "Kitchen knife": "菜刀",
    "Clipboard": "记录板",
    "Sticky note": "便利贴",

    # Ship Upgrades & Decor
    "Loud horn": "高音喇叭",
    "Signal translator": "信号翻译器",
    "Teleporter": "传送器",
    "Inverse Teleporter": "反向传送器",
    "Inverse teleporter": "反向传送器",
    "Green suit": "绿色套装",
    "Hazard suit": "防护套装",
    "Pajama suit": "睡衣套装",
    "Purple suit": "紫色套装",
    "Orange suit": "橙色套装",
    "Brown suit": "棕色套装",
    "Bee suit": "蜜蜂套装",
    "Bunny suit": "兔子套装",
    "Cozy lights": "暖光灯串",
    "Television": "电视机",
    "Toilet": "马桶",
    "Shower": "淋浴间",
    "Record player": "唱片机",
    "Table": "桌子",
    "Romantic table": "浪漫桌",
    "JackOLantern": "南瓜灯",
    "Jack O Lantern": "南瓜灯",
    "Welcome mat": "迎宾地毯",
    "Goldfish": "金鱼缸",
    "Plushie pajama man": "睡衣毛绒玩偶",
    "Disco ball": "迪斯科球",
    "Classic painting": "经典画作",
    "Light switch": "电灯开关",
    "Bunkbeds": "上下铺",
    "File Cabinet": "文件柜",
    "Cupboard": "储物柜",
    "Terminal": "终端",
    "Charging coil": "充电线圈",
    "Storage closet": "储物柜",
    "Suit rack": "服装架",

    # Scrap Items (Vanilla + V50-V81)
    "Airhorn": "气喇叭",
    "Apparatus": "反应堆核心",
    "Bell": "黄铜铃铛",
    "Big bolt": "大螺栓",
    "Bottles": "一箱瓶子",
    "Brush": "梳子",
    "Candy": "糖果",
    "Cash register": "收银机",
    "Chemical jug": "化学品桶",
    "Clock": "闹钟",
    "Clown horn": "小丑喇叭",
    "Coffee mug": "咖啡杯",
    "Comedy": "喜剧面具",
    "Control pad": "控制面板",
    "Cookie mold pan": "曲奇模具盘",
    "Dust pan": "簸箕",
    "Egg beater": "打蛋器",
    "Fancy lamp": "精致台灯",
    "Flask": "烧瓶",
    "Garbage lid": "垃圾桶盖",
    "Gift": "礼物盒",
    "Gift box": "礼物盒",
    "Gold bar": "金条",
    "Golden cup": "金杯",
    "Hairdryer": "吹风机",
    "Hive": "蜂巢",
    "Bee hive": "蜂巢",
    "Jar of pickles": "腌黄瓜罐",
    "Large axle": "大车轴",
    "Laser pointer": "激光笔",
    "Magic 7 ball": "神奇七号球",
    "Magnifying glass": "放大镜",
    "Metal sheet": "金属板",
    "Old phone": "老式电话",
    "Painting": "名画",
    "Perfume bottle": "香水瓶",
    "Pill bottle": "药瓶",
    "Plastic cup": "塑料杯",
    "Plastic fish": "塑料鱼",
    "Red soda": "红罐汽水",
    "Remote": "遥控器",
    "Ring": "钻戒",
    "Wedding ring": "钻戒",
    "Rubber Ducky": "橡皮鸭",
    "Soccer ball": "足球",
    "Steering wheel": "方向盘",
    "Stop sign": "停车标志",
    "Tea kettle": "茶壶",
    "Teeth": "假牙",
    "Toilet paper": "卷纸",
    "Toothpaste": "牙膏",
    "Toy cube": "魔方",
    "Toy robot": "玩具机器人",
    "Toy train": "玩具火车",
    "Tragedy": "悲剧面具",
    "V-type engine": "V型发动机",
    "Whoopie cushion": "放屁垫",
    "Yield sign": "让行标志",
    "Zed Dog": "泽德犬玩偶",
    "Maneater": "食人虫",
    "Sapsucker egg": "巨型啄木鸟蛋",
    "Giant kiwi egg": "巨型啄木鸟蛋",

    # Entities / Monsters (Community Consensus — Thumper = 半身鱼!)
    "Snare Flea": "抱脸虫",
    "Bunker Spider": "地堡蜘蛛",
    "Hoarding Bug": "囤积虫",
    "Bracken": "小黑",
    "Thumper": "半身鱼",
    "Hygrodere": "史莱姆",
    "Ghost Girl": "小女孩",
    "Spore Lizard": "孢子蜥蜴",
    "Nutcracker": "胡桃夹子",
    "Coil-Head": "弹簧头",
    "Jester": "小丑",
    "Masked": "面具人",
    "Butler": "管家",
    "Barber": "理发师",
    "Circuit Bees": "电路蜜蜂",
    "Roaming Locusts": "游荡蝗虫",
    "Manticoil": "鳐鱼",
    "Baboon Hawk": "狒狒鹰",
    "Eyeless Dog": "无眼狗",
    "Forest Keeper": "森林巨人",
    "Earth Leviathan": "沙虫",
    "Tulip Snake": "郁金香蛇",
    "Old Bird": "老鸟",
    "Kidnapper Fox": "绑架狐",
    "Giant Sapsucker": "巨型啄木鸟",
    "Landmine": "地雷",
    "Turret": "机枪炮台",
    "Spike Roof Trap": "尖刺陷阱",
}

# ---------------------------------------------------------------------------
# 2. Terminal Dictionary (OS, Help, Store, Moons, Planet Info, Radar, Storage)
# ---------------------------------------------------------------------------
TERMINAL_ENTRIES = {
    "BESTIARY": "生物图鉴",
    "Bestiary": "生物图鉴",
    "MOONS": "星球列表",
    "Moons": "星球列表",
    "STORE": "公司商店",
    "Store": "公司商店",
    "Store:": "商店：",
    "STORAGE": "船舱仓库",
    "Storage": "船舱仓库",
    "OTHER": "其他指令",
    "HELP": "帮助",
    "SIGURD": "西格德日志",
    "SHIP UPGRADES:": "飞船升级：",
    "Welcome to the FORTUNE-9 OS": "欢迎使用 FORTUNE-9 终端系统",
    "Courtesy of the Company": "由公司倾情提供",
    "Type help for a list of commands.": "输入 help 查看可用指令列表。",
    "Type \"Help\" for a list of commands.": "输入 \"Help\" 查看可用指令列表。",
    "Please CONFIRM or DENY.": "请输入 CONFIRM（确认）或 DENY（取消）。",
    "Please enjoy your flight.": "祝您航行愉快。",
    "Good luck.": "祝你好运。",
    "Welcome to the exomoons catalogue.": "欢迎查看系外卫星航线目录。",
    "To route the autopilot to a moon, use the word ROUTE.": "使用指令 ROUTE + 星球名 可设定自动驾驶航线。",
    "To learn about any moon, use INFO.": "使用指令 INFO + 星球名 可查看星球详细情报。",
    "To see the company store's selection of useful items.": "查看公司商店供应的实用装备与物品。",
    "To see the list of moons the autopilot can route to.": "查看自动驾驶可前往的星球航线列表。",
    "To see the list of other commands": "查看其他可用终端指令列表。",
    "To see the list of wildlife on record.": "查看公司记录在案的野生生物图鉴。",
    "To sell, use the terminal to route the ship to the company building.": "如需出售废料，请使用终端将飞船航线设为公司大楼（Company）。",
    "Use words BUY and INFO on any item.": "对任意商品输入 BUY（购买）或 INFO（查看详情）。",
    "Any purchased items will arrive hourly at your approximate location.": "所有购买的物品将在着陆后由空投舱送达附近。",
    "The selection of ship decor rotates per-quota. Be sure to check back next week:": "飞船装饰品每期配额轮换一次，请下周再来看看：",
    "Do you want to route the autopilot to the Company building?": "是否要将自动驾驶航线设定为公司大楼？",
    "Toggling radar cam": "正在切换雷达监控画面",
    "Sent transmission.": "信号已发送。",
    "Cancelled ejection sequence.": "已取消弹射程序。",
    "Ejecting crew now.": "正在执行船员弹射程序。",
    "[DATA CORRUPTED OR OVERWRITTEN]": "[数据已损坏或被覆盖]",
    "[This action was not compatible with this object.]": "[此操作对该对象无效。]",
    "[There was no action supplied with the word.]": "[未识别到与该词匹配的操作指令。]",
    "[No items stored. While moving an object with B, press X to store it.]": "[仓库为空。按 B 移动飞船设施时，按 X 可将其收入仓库。]",
    ">PING [Radar booster name]": ">PING [雷达信标名称] —— 让指定信标发出提示音",
    ">FLASH [Radar booster name]": ">FLASH [雷达信标名称] —— 触发指定信标闪光震慑",
    ">SWITCH [Player name]": ">SWITCH [船员名称] —— 切换监控视角至指定船员",
    ">TRANSMIT [message]": ">TRANSMIT [消息] —— 通过信号翻译器向全员广播文字",
    ">VIEW MONITOR": ">VIEW MONITOR —— 在终端屏幕开关监控画面",
    "CELESTIAL BODY:": "天体名称：",
    "CONDITIONS:": "环境：",
    "FAUNA:": "生态：",
    "HAZARD LEVEL:": "危险等级：",
    "HISTORY:": "历史：",
    "POPULATION:": "人口：",
    "CONDITIONS: A frozen, flat landscape.": "环境：冰封而平坦的地貌。",
    "CONDITIONS: Arid. Low habitability, worsened by industrial artifacts.": "环境：干旱，宜居性极低，工业遗迹使环境进一步恶化。",
    "CONDITIONS: Humid.": "环境：潮湿。",
    "FAUNA: Diverse, teeming with plant-life": "生态：物种多样，植被繁茂。",
    "FAUNA: It's highly unlikely for complex life to exist here.": "生态：这里极不可能存在复杂生命。",
    "FAUNA: Unknown": "生态：未知",
    "[ITEMS]": "[装备道具]",
    "[DECORATIONS]": "[飞船装饰]",
    "[UPGRADES]": "[飞船升级]",
    "[SUITS]": "[船员服装]",
    "[VEHICLES]": "[载具]",
    "[SHIP UPGRADES]": "[飞船升级]",
    "[FREE]": "[免费]",
    "[PAID]": "[付费]",
    "[COMPANY]": "[公司]",
    "[UNKNOWN]": "[未知]",
    "SALE": "特惠",
    "ON SALE": "特惠中",
    "UNLOCKED": "已解锁",
    "IN STORAGE": "在仓库中",
    "WEATHER": "天气",
    "RISK": "危险度",
    "COST": "费用",
    "PRICE": "价格",
    "ROUTE": "航线",
}

# ---------------------------------------------------------------------------
# 3. Dynamic Regex Rules (Terminal, HUD, Prompts, Mod Compat)
# ---------------------------------------------------------------------------
REGEX_RULES = [
    # LobbyControl 2.6.0: join queue rejection
    (r"^Queued connections:\s*([0-9]+)$", "正在排队：$1 人"),
    # Terminal dynamic responses
    (r"^You have requested to order (.+?)\.$", "您已申请订购 $1。"),
    (r"^Total cost of items?:\s*(.+?)\.$", "物品总费用：$1。"),
    (r"^Your balance is (.+?)\. Total cost of these items is (.+?)\.$", "当前余额为 $1，本次订单总费用为 $2。"),
    (r"^Your new balance is (.+?)\.$", "您的最新余额为 $1。"),
    (r"^Routing autopilot to (.+?)\.$", "正在将自动驾驶航线设定至 $1。"),
    (r"^The cost to route to (.+?) is (.+?)\. It is$", "前往 $1 的航行费用为 $2，当前天气为"),
    (r"^currently (.+?) on this moon\.$", "该星球当前处于 $1 状态。"),
    (r"^The Company is buying at (\d+)%\.$", "公司当前收购价为 $1%。"),
    (r"^The Company is buying your goods at (\d+)%\.$", "公司当前以 $1% 的倍率收购您的货品。"),
    (r"^Buying at (\d+)%\.$", "收购倍率：$1%。"),
    (r"^(\d+) purchased items? on route\.$", "已有 $1 件已购物品正在空投途中。"),
    (r"^Ordered (.+)$", "已下单：$1"),

    # HUD / Quota / Weight / Scrap / Crew
    (r"^Days left:\s*(\d+)$", "剩余天数：$1"),
    (r"^(\d+)\s+Days?\s+Left$", "剩余 $1 天"),
    (r"^PROFIT QUOTA:\s*(\$?\d+)\s*/\s*(\$?\d+)$", "利润配额：$1 / $2"),
    (r"^Value:\s*(\$\d+)$", "价值：$1"),
    (r"^VALUE:\s*(\$\d+)$", "价值：$1"),
    (r"^(\d+(?:\.\d+)?)\s*lb$", "$1 磅"),
    (r"^(\d+(?:\.\d+)?)\s*lbs$", "$1 磅"),
    (r"^Ship loot:\s*(\$\d+)$", "船内战利品：$1"),
    (r"^SHIP:\s*(\$\d+)$", "船内：$1"),
    (r"^Total:\s*(\$\d+)$", "总计：$1"),
    (r"^Scrap:\s*(\$\d+)$", "废料：$1"),
    (r"^Credits:\s*(\$\d+)$", "信用点：$1"),
    (r"^Balance:\s*(\$\d+)$", "余额：$1"),
    (r"^You have (\d+) days? left to meet the profit quota\.?$", "距离利润配额截止还剩 $1 天。"),
    (r"^Picked up (.+)$", "已拾取 $1"),
    (r"^(.+) was left behind\.?$", "$1 被遗留在了星球上。"),
    (r"^(.+) joined the ship\.?$", "$1 加入了飞船。"),
    (r"^(.+) disconnected\.?$", "$1 已断开连接。"),
    (r"^TIP:\s*(.+)$", "提示：$1"),
    (r"^(\d+)%\s*OFF$", "优惠 $1%"),
    (r"^(\d+)%\s*off$", "优惠 $1%"),
    (r"^(\d+)/(\d+)\s+items?$", "$1/$2 件物品"),
    (r"^(\d+)\s+items?$", "$1 件物品"),
    (r"^Quota\s+(\d+)$", "第 $1 期配额"),
    (r"^Day\s+(\d+)$", "第 $1 天"),
    (r"^HP:\s*(\d+)$", "生命值：$1"),
    (r"^Ammo:\s*(\d+)\s*/\s*(\d+)$", "弹药：$1 / $2"),
    (r"^Shells:\s*(\d+)$", "霰弹：$1"),
    (r"^Loaded:\s*(\d+)$", "已装填：$1"),
    (r"^Cruiser:\s*(\$\d+)$", "巡航车：$1"),
    (r"^Planet:\s*(\$\d+)$", "星球残留：$1"),
    (r"^Outside:\s*(\$\d+)$", "外部战利品：$1"),
    (r"^Inside:\s*(\$\d+)$", "设施内部：$1"),
    (r"^Sold:\s*(\$\d+)$", "已出售：$1"),
    (r"^Desk:\s*(\$\d+)$", "柜台价值：$1"),
    (r"^SOLD\s+SCRAP:\s*(\$\d+)$", "已售废料：$1"),
    (r"^Cause of death:\s*(.+)$", "死因：$1"),
]

# ---------------------------------------------------------------------------
# 4. Third-party Mod Compat & LethalConfig Entries (Clean-room)
# ---------------------------------------------------------------------------
MOD_COMPAT_ENTRIES = {
    # GeneralImprovements Monitors
    "PROFIT QUOTA": "利润配额",
    "DEADLINE": "截止期限",
    "SHIP LOOT": "船内战利品",
    "TOTAL LOOT": "战利品总计",
    "CREDITS": "信用点",
    "WEATHER": "天气",
    "TIME": "时间",
    "PLAYER HEALTH": "玩家生命",
    "DOOR POWER": "舱门电力",
    "DANGER LEVEL": "危险等级",
    "SCRAP LEFT": "剩余废料",
    "DAYS LEFT": "剩余天数",
    "SALES": "今日特惠",
    "NO SALES TODAY": "今日暂无特惠",
    "CURRENT MOON": "当前星球",
    "DAILY PROFIT": "今日收益",
    "QUOTA PROGRESS": "配额进度",
    "SHIP POWER": "飞船电力",
    "OXYGEN": "氧气",

    # ShowLootOnPlanet / ShipLootCruiser / UISellTracker / GrabToSellUpdated / ShotgunAmmoIndicator
    "Loot on planet": "星球剩余战利品",
    "Remaining loot": "剩余战利品",
    "Cruiser loot": "巡航车战利品",
    "Ship + Cruiser": "飞船 + 巡航车",
    "Sell value": "出售价值",
    "Company buying rate": "公司收购价",
    "Buying rate": "收购倍率",
    "Grab to sell": "抓取即出售",
    "Drop all scrap": "一键丢弃废料",
    "Safety ON": "保险已开",
    "Safety OFF": "保险已关",
    "SAFETY ON": "保险已开",
    "SAFETY OFF": "保险已关",
    "Reload": "装弹",
    "Empty": "空膛",

    # MoreTerminalCommands / LethalAPI.Terminal
    "Layout Debug": "布局调试",
    "Load Layout From File": "从文件加载布局",
    "Save Layout To File": "保存布局到文件",
    "Calculate Loot Value In Ship": "计算飞船内战利品总价值",
    "Teleport the player displayed on the current monitor": "传送当前监视器显示的玩家",
    "Inverse Teleporter": "反向传送器",
    "Shows further information about a command": "显示指定命令的详细信息",
    "Loot In Ship Value": "船内战利品价值",
    "Today Scrap": "今日废料",
    "Other commands:": "其他命令：",
    "To scan for the number of items left on the current planet": "扫描当前星球剩余物品数量",
    "To switch the player view on the main monitor": "切换主监视器显示的玩家视角",
    "To toggle on/off the main monitor's map cam": "开关主监视器的地图视角",
    "Transmit a message with the signal translator": "通过信号翻译器发送消息",

    # LobbyImprovements / Pause Menu Lobby Controls
    "Copy Lobby ID": "复制房间 ID",
    "Copy Lobby IP": "复制房间 IP",
    "Copied To Clipboard": "已复制到剪贴板",
    "Invalid Code": "无效代码",
    "Enter tag or id...": "输入标签或房间 ID……",
    "Lobby List": "房间列表",
    "Lobby Names": "房间名称",
    "Validate Clients:": "验证客户端：",
    "Validate Steam Sessions:": "验证 Steam 会话：",
    "Kick out Player?": "确认踢出该玩家？",
    "You cannot rejoin after being kicked.": "被踢出后无法重新加入。",
    "This lobby requires you to have the LobbyImprovements mod.": "此房间需要安装 LobbyImprovements 模组。",
    "This lobby is password protected which requires you to have the LobbyImprovements mod.": "此房间设有密码保护，需要安装 LobbyImprovements 模组。",
    "This lobby name is blocked in vanilla. If you wish to use it anyway click confirm again.": "此房间名称在原版中被屏蔽。如仍要使用，请再次点击确认。",

    # ScanShipEverywhere
    "Drop Ship": "空投舱",
    "Get your items :>": "来取你的物资 :>",
    "Light Switch": "灯光开关",
    "Toggles the light :3": "开关飞船灯光 :3",

    # LobbyControl
    "GAME START CANCELLED": "已取消开始游戏",
    "Another player is connecting": "另一名玩家正在连接",
    "Late-Join SYSTEM": "中途加入系统",
    "To allow new players to join the lobby use \"lobby open\" in Terminal or \"auto_lobby\" in config": "如需允许新玩家加入房间，请在终端输入 \"lobby open\" 或在配置中开启 \"auto_lobby\"",
    "Lobby cannot be changed at the moment": "当前无法更改房间状态",
    "Lobby Status:": "房间状态：",
    "Lobby Queue Status:": "房间队列状态：",
    "No client is currently connecting": "当前没有正在连接的客户端",
    "Type 'lobby status queue' for more details": "输入 'lobby status queue' 查看详情",
    "You disconnected!": "您已断开连接！",
    "Connection request": "连接请求",
    "Connection resumed": "连接已恢复",
    "Connection refused": "连接被拒绝",
    "Connection Timeout": "连接超时",
    "Low Connection Timeout!": "连接超时时间过短！",
    "Closing Connection": "正在关闭连接",
    "Host has disconnected!": "房主已断开连接！",
    "Ship has landed!": "飞船已着陆！",
    "Ship has already landed!": "飞船已着陆！",
    "Lobby is full!": "房间已满！",
    "Lobby has been closed!": "房间已关闭！",
    "Lobby is now Open": "房间已开放",
    "Lobby is now Closed": "房间已关闭",
    "Lobby is now Public": "房间已设为公开",
    "Lobby is now Private": "房间已设为私密",
    "Lobby is now Friends Only": "房间已设为仅限好友",
    "Lobby is now Empty!": "房间已清空！",
    "Lobby can be re-opened": "房间可重新开放",
    "Join Queue is Full !": "加入队列已满！",
    "Please Wait a bit before retrying": "请稍后再试",
    "Dropping all Items": "正在丢弃所有物品",
    "All Items Dropped": "已丢弃所有物品",
    "Saving Lobby": "正在保存房间",
    "Reloading Lobby": "正在重载房间",
    "Clearing Lobby": "正在清空房间",
    "Switching Lobby": "正在切换房间",

    # LoadingInfo
    "Waiting for Client...": "等待客户端加载……",
    "Waiting for crew...": "等待船员加载……",
    "All players loaded!": "所有玩家已加载完成！",

    # Common LethalConfig UI & Popular Mod Options
    "Mod Config": "模组配置",
    "Mods": "模组列表",
    "Search": "搜索",
    "Search...": "搜索...",
    "Apply": "应用",
    "Reset": "重置",
    "Default": "默认",
    "Requires Restart": "需要重启游戏",
    "Requires restart": "需要重启游戏",
    "General": "常规",
    "Audio": "音频",
    "Visuals": "视觉",
    "Gameplay": "玩法",
    "Performance": "性能",
    "Networking": "网络",
    "Debug": "调试",
    "HUD": "界面 HUD",
    "UI": "用户界面",
    "Terminal": "终端",
    "Ship": "飞船",
    "Monitors": "监视器",
    "Scrap": "废料",
    "Enemies": "怪物",
    "Monsters": "怪物",
    "Items": "物品",
    "Lighting": "光照",
    "Camera": "摄像机",
    "Keybinds": "按键绑定",
    "Enable": "启用",
    "Disable": "禁用",
    "True": "是",
    "False": "否",
    "Volume": "音量",
    "Scale": "缩放",
    "Color": "颜色",
    "Font": "字体",
    "Language": "语言",
    "Compatibility": "兼容性",
}


def write_json(path: Path, data: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)


def write_cfg(path: Path, entries: dict, regex_list: list | None = None) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    lines = ["# ALAN_TEAM.LethalChinese clean-room localization table", ""]
    for k, v in entries.items():
        k_esc = k.replace("=", "\\=").replace("\n", "\\n")
        v_esc = v.replace("\n", "\\n")
        lines.append(f"{k_esc}={v_esc}")
    if regex_list:
        lines.append("")
        lines.append("# Dynamic regex rules")
        for pat, rep in regex_list:
            lines.append(f"r:{pat}={rep}")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


# Reviewed exceptions to LCMapStringEx. Keep these scoped to the source table.
TW_OVERRIDES = {
    "compat": {"Please Wait a bit before retrying": "請稍後再試"},
    "terminal": {
        "CONDITIONS: Arid. Low habitability, worsened by industrial artifacts.": "環境：乾旱，宜居性極低，工業遺跡使環境進一步惡化。",
        "FAUNA: It's highly unlikely for complex life to exist here.": "生態：這裡極不可能存在複雜生命。"
    },
    "core": {
        "Now": "目前",
        "You've got work to do.": "你還有活要幹。",
        "You've got work to do": "你還有活要幹",
        "Open back door": "打開後車門",
        "Close back door": "關閉後車門",
        "Shift into drive": "掛入前進檔",
        "Shift into reverse": "掛入倒車檔",
        "Shift into park": "掛入駐車檔"
    }
}


def generate(root: Path) -> None:
    zh_cn = root / "zh-CN"
    zh_tw = root / "zh-TW"
    # zh-CN
    write_json(zh_cn / "core.json", CORE_ENTRIES)
    write_json(zh_cn / "terminal.json", TERMINAL_ENTRIES)
    write_cfg(zh_cn / "mod-compat.cfg", MOD_COMPAT_ENTRIES, REGEX_RULES)

    # zh-TW
    core_tw = {k: to_traditional(v) for k, v in CORE_ENTRIES.items()}
    term_tw = {k: to_traditional(v) for k, v in TERMINAL_ENTRIES.items()}
    compat_tw = {k: to_traditional(v) for k, v in MOD_COMPAT_ENTRIES.items()}
    regex_tw = [(pat, to_traditional(rep)) for pat, rep in REGEX_RULES]

    for name, table in (("core", core_tw), ("terminal", term_tw), ("compat", compat_tw)):
        for key, value in TW_OVERRIDES.get(name, {}).items():
            if key not in table:
                raise ValueError(f"Stale zh-TW override: {name} {key!r}")
            table[key] = value
    write_json(zh_tw / "core.json", core_tw)
    write_json(zh_tw / "terminal.json", term_tw)
    write_cfg(zh_tw / "mod-compat.cfg", compat_tw, regex_tw)


def main() -> int:
    parser = argparse.ArgumentParser(description="Compare generated locales by default. No live writes.")
    parser.add_argument("--output", type=Path, help="Generate a preview in a new directory")
    args = parser.parse_args()
    if args.output:
        target = args.output.resolve()
        if target.is_relative_to(LOCALES.resolve()):
            parser.error("Preview must be outside the live locale directory")
        target.mkdir(parents=True, exist_ok=False)
        generate(target)
        print(f"Preview: {target}")
        return 0

    changes = 0
    with tempfile.TemporaryDirectory() as temp:
        root = Path(temp)
        generate(root)
        for path in sorted(root.glob("*/*")):
            rel = path.relative_to(root)
            current = LOCALES / rel
            if not current.exists():
                print(f"Missing {rel}")
                changes += 1
                continue
            before = current.read_text(encoding="utf-8-sig")
            after = path.read_text(encoding="utf-8")
            if before == after:
                continue
            if path.suffix == ".json":
                a, b = json.loads(before), json.loads(after)
                diff = [k for k in a.keys() | b.keys() if a.get(k) != b.get(k)]
                if not diff:
                    continue
                print(f"{rel}: {len(diff)} changed keys: {sorted(diff)[:10]}")
            else:
                print(f"{rel}: CFG differs")
            changes += 1
    print(f"Changed files: {changes}/6")
    return int(bool(changes))


if __name__ == "__main__":
    raise SystemExit(main())
