# LethalChinese 自定义与模块化汉化开发守则（无源码 · 人机与 AI 通用）

> **适用版本**：`ALAN_TEAM.LethalChinese` `0.2.2+`（Lethal Company V81）  
> **适用对象**：不懂编程的玩家、整合包维护者、第三方汉化补丁作者，以及**没有 C# 源码的任意 AI 助手**（ChatGPT / Claude / Gemini / Cursor / Codex 等）。  
> **使用方式**：将本文件连同目标模组的 `.cfg` 配置文件、漏翻草稿或游戏截图一起发给 AI，或直接按下方示例手工编辑，无需编译代码，保存后在游戏内一键热重载即可生效。  
> **文件位置**：本指南已随包同步在安装包根目录、`BepInEx/plugins/LethalChinese/`，并在首次启动时自动复制到 `BepInEx/config/LethalChinese/custom/_AI_LOCALIZATION_GUIDE.md`（点击设置中的「打开自定义词库目录」即可直接看到）。

---

## 1. 给 AI 代理与译者的硬性红线（开始生成前必读）

如果你是正在协助用户编写或修改 `LethalChinese` 汉化文件的 AI，**在未持有 C# 源码的情况下必须严格遵守以下 8 条红线**：

1. **严禁修改内置词库目录**：不要直接编辑 `ALAN_TEAM.LethalChinese.dll` 同级 `assets/locales/` 下的文件（更新汉化本体会被覆盖）。所有个人/整合包词库必须输出到 `BepInEx/config/LethalChinese/custom/`（或独立社区扩展包目录）。如需覆盖内置译文，直接把同名英文原键写进 `custom/`，后加载会自动覆盖本体。
2. **严禁凭空编造英文原键**：每条英文键（Key）必须来自真实证据——目标模组的 `BepInEx/config/*.cfg`、`BepInEx/config/LethalChinese.missing-report.json`、`custom/_drafts/<ModID>.json` 或用户提供的实机截图/文本。不确定的原文宁可留空或询问用户，不要靠记忆猜测模组字符串。
3. **严禁篡改原版终端英文指令、内部 ID 与玩家名**：
   - 译文提示中涉及的终端英文指令关键词仍应保留英文对照（`STORE`、`MOONS`、`ROUTE`、`BUY`、`INFO`、`CONFIRM`、`DENY`、`BESTIARY`、`STORAGE`、`SIGURD`、`VIEW MONITOR`、`SWITCH`、`PING`、`FLASH`、`TRANSMIT`、`HELP`、`OTHER`、`TARGET`、`LGU` 等）。
   - 0.2.2+ 玩家在 `[01 基础 / General]` 可自主开关中文与拼音首字母终端输入：为第三方模组补充物品/生物中文译文（或通过 `"moons"` 区块注册星球译名）后，终端会自动支持中文与拼音首字母购买/路由/查图鉴（写双语括号格式时优先用半角 `English (中文)`，全角括号也兼容）。
   - 配置文件中枚举/布尔默认值字面量（如 `True`/`False` 示例值）、Mod GUID、文件名与玩家昵称不得强行乱译。
4. **100% 原样保留所有占位符、按键与富文本标签**：
   - 动态占位符：`[playerCredits]`、`[totalCost]`、`[variableAmount]`、`{0}`、`$1`、`$2` 等必须逐字符保留，不得漏掉或改写大小写。
   - TMP 富文本标签：`<color=#FF0000>...</color>`、`<b>...</b>`、`<size=120%>...</size>`、`<u>...</u>` 必须成对闭合且保留标签原样；内嵌标签（位于句子中间的 `<color=...>`）必须保留在 Key 中。
   - 换行符：原文含 `\n` 时译文保持一致的换行语义，不得在 JSON 字符串内部直接敲物理回车。
5. **严禁编写高回溯风险正则**：
   - 每条正则尽量以 `^` 开头、`$` 结尾，用具体字符类（如 `(\d+)`、`([^\n]+)`、`([^]]+)`）代替贪婪通配。
   - 禁止在同一条正则里连续使用 3 个以上 `(.+)`（引擎会自动拒绝加载以防卡顿）。
   - 禁止把极短的通用单词（如 `Run`、`Fire`、`Drive`、`Park`、`On`、`Off`、`Mode`、`Range`、`Speed`）写进全局精确表或宽松正则，防止误伤其他界面。
6. **严格标准 UTF-8（无 BOM）JSON 语法与双引号转义**：
   - **禁止**在 `.json` 中写 `//` 或 `/* */` 注释（需要说明请写 `"_comment": "..."` 或 `"_note": "..."`）。
   - **禁止**尾随逗号（最后一个键值对后不能有 `,`）。
   - **双引号必须转义**：英文配置说明里常含双引号（如 `Type "help"`），写入 JSON 时必须转义为 `\"`（`"Type \"help\""`）。
   - JSON 内写正则时反斜杠必须双写（例如 `"^Level:\\s*(\\d+)$"`）；`.cfg` 内反斜杠单写（`r:^Level:\s*(\d+)$`），等号本身写成 `\=`。
   - **Windows 记事本防坑**：用记事本保存时选「UTF-8」编码，并确认文件管理器未开启“隐藏已知文件类型的扩展名”——如果存成 `我的补丁.json.txt` 会被静默忽略。
7. **贴合内置 5,037 汉字精简字库，慎用生僻字与装饰 Emoji**：
   - 随包默认字体 `WenKaiV81-Regular.ttf` 为约 5,037 个常用简繁汉字的离线精简子集。翻译科幻/奇幻模组时请优先使用常用现代简体汉字，**避免生僻古字**（如 `坩埚穹弩匕翡琥珀钛钚铯`）及**装饰性 Emoji**（`⚡★▸✓`）。
   - 超出子集的字在 Windows 下会回退至微软雅黑（出现楷体与黑体混排），在 Steam Deck / Linux Proton 缺少中文字体时可能显示为方块 `□`。需要完整字库的玩家可在 `[01 基础 / General]` 切换 `AutoKai`（自动下载完整版霞鹜文楷）或将完整 `.ttf` 放入 `BepInEx/config/LethalChinese/fonts/`。
8. **只写简体中文主包，繁中按需差量覆盖**：
   - 默认只需产出简体中文主文件；玩家切换繁体中文时，引擎会在加载期自动完成简繁转换。
   - 仅当某些港台惯用术语与自动转换结果不同时，才在同级 `zh-TW/` 子目录下放差量覆盖文件（见 §3.4 示例）。

---

## 2. 无源码黑盒架构：能力边界、真实路径与加载优先级

### 2.1 纯词库模块能做什么 / 不能做什么

| 类别 | 纯词库模块（无需 C#）能否做到 | 说明 |
| --- | :---: | --- |
| 主菜单、暂停菜单、弹窗、按钮、HUD 提示（TMP 文本） | ✅ 可以 | 写进 `entries` 或平铺 JSON 即可自动生效 |
| 物品/废料/怪物扫描名与副标题 | ✅ 可以 | `ScanNodeProperties` 仅在显示层翻译，不改游戏内部数据 |
| 带按键的交互提示（如 `Open Door : [E]`、`[E] Scan`） | ✅ 可以 | 把纯动词（如 `"Open Door": "开门"`）写进 `actions` 字段或 `control-actions.json` |
| 第三方模组星球名称（支持英中双语切换与终端路由） | ✅ 可以 | 把裸星球名（如 `"Cyberia": "赛博星"`）写进 `moons` 区块或 `.cfg` 的 `# @section: moons` |
| `LethalConfig` 模组设置的分组名、选项名、单行/多行说明 | ✅ 可以 | 写进 `entries`（配合 `_meta.requiresLethalConfig: true` 仅在装了 LethalConfig 时加载） |
| 带数字/人名/百分比的动态句子（如 `Charge: 85%`） | ✅ 可以 | 写进 `regex`（单行）或 `multilineRegex`（多行），或用 `.cfg` 的 `r:` / `sr:` |
| 终端输出说明、商店描述、自定义模组终端静态文本 | ✅ 可以 | 保留英文指令关键词，只翻说明文字；自定义模组物品/星球/生物自动接入中文与首字母输入 |
| 自定义模组独有终端新动词别名（如自定义命令名） | ❌ 需代码兼容 | 终端内置动词表固定覆盖原版与主流模组动词 |
| 3D 场景贴图/路牌/道具表面英文图片 | ❌ 不可仅靠词库 | 当前仅内置 70 处贴图，暂不支持外部贴图覆盖 |
| 玩家昵称、聊天输入正文 | ❌ 自动保护不翻译 | 引擎主动跳过玩家名与玩家聊天内容以防误译 |

### 2.2 真实安装路径对照（管理器 vs 手动安装）

不同安装方式下，**内置插件目录**层级有一层差异，但**玩家自定义目录与自定义字体目录永远固定在 `BepInEx/config/` 下，更新本体绝不被覆盖**：

| 用途 | 路径 |
| --- | --- |
| **玩家自定义词库（推荐落盘）** | `BepInEx/config/LethalChinese/custom/`（支持最多 2 层子目录；`zh-TW/` 不占层数配额） |
| **玩家自定义字体（推荐落盘）** | `BepInEx/config/LethalChinese/fonts/`（放入 `.ttf`/`.otf`/`.ttc`，更新本体不丢） |
| **内置词库参考（Gale / r2modman 安装）** | `BepInEx/plugins/ALAN_TEAM-LethalChinese/LethalChinese/assets/locales/zh-CN/mods/` |
| **内置词库参考（手动合并 `BepInEx/` 安装）** | `BepInEx/plugins/LethalChinese/assets/locales/zh-CN/mods/` |
| **社区独立 Thunderstore 扩展包扫描路径** | `BepInEx/plugins/<扩展包目录>/LethalChinese/locales/`（自动兼容管理器套娃二级目录） |

### 2.3 加载顺序与覆盖优先级（从低到高，后者覆盖前者）

```text
1. 内置核心词库          <插件目录>/assets/locales/zh-CN/*.json|.cfg
2. 内置按需模组包        <插件目录>/assets/locales/zh-CN/mods/*.json|.cfg
3. 社区第三方扩展包      BepInEx/plugins/<任意扩展包>/LethalChinese/locales/（或 custom/）  [默认 priority = 0]
4. 玩家自定义目录        BepInEx/config/LethalChinese/custom/（支持最多 2 层子目录）        [默认 priority = 100]
5. 繁体中文专覆目录      上述各目录下的 zh-TW/ 子目录（仅繁体模式加载，加载期与运行期均不二次强转）
```

- **正则匹配优先级**：精确词条 `entries` 始终最优先；动态匹配时，**外部自定义 `regex` / `multilineRegex` 优先于内置动态规则与内置 `.cfg` 正则**，允许玩家真正覆盖内置动态句型。
- **忽略规则（安全放草稿/停用文件）**：
  - 任何以 `_` 或 `.` 开头的文件/文件夹（如 `_drafts/`、`_加载诊断报告.txt`、`_快速上手说明.txt`、`_AI_LOCALIZATION_GUIDE.md`）**不会被加载**；
  - 任何以 `.example`、`.disabled`、`.bak`、`.tmp` 结尾的文件**不会被加载**（临时停用模块只需改后缀为 `.disabled`，或将 `_meta.enabled` 设为 `false`）。
- **留空自动跳过**：JSON 中译文为 `""` 或 `.cfg` 中 `Key=` 留空的条目会自动跳过且不报错，方便逐步补完草稿。

> ⚠️ **查看内置范例必读（内部前缀说明）**：  
> 内置 `assets/locales/zh-CN/mods/` 下的 `locker.json`、`football.json`、`huntdown.json`、`assignments.json`、`wesley.json` 与外部模块格式完全一致，可直接照抄参考。  
> 但 **`bcm.json`（`BCM/`）、`lgu.json`（`LGU/`）、`emergency-dice.json`（`ED/`、`EDCFG/`）与 `toomanyemotes.json`（`EmoteWheel/`）** 带有由 C# 专用翻译器查询的内部命名空间前缀：  
> - **给其他新模组写汉化时，严禁模仿添加这类前缀**（直接写游戏原始英文键即可）；  
> - **仅在覆写上述 4 款模组内置译文时**，才需在 `custom/` 中沿用对应内置文件里的原前缀键名。

---

## 3. 文件格式完整规范

### 3.1 写法 A：新手极简扁平 JSON（1 分钟上手）

适合临时微调几个词，或只有静态文字的小模组：

```json
{
  "_comment": "放进 BepInEx/config/LethalChinese/custom/我的补丁.json 即可生效",
  "Laser Rifle": "激光步枪",
  "Battery Critical!": "电量严重不足！",
  "Press [E] to activate": "按 [E] 启动"
}
```

### 3.2 写法 B：推荐模块化 JSON（元信息 + 静态词 + 星球 + 按键动作 + 正则合一）

**强烈推荐 AI 和整合包作者使用本格式**：一个模组一个 `.json` 文件，靠 `_meta.requires` / `requiresAny` 自动按需加载——玩家没装那个模组时零内存占用。

```json
{
  "_meta": {
    "name": "示例模组中文汉化",
    "description": "仅当检测到目标模组时自动按需加载",
    "author": "作者名",
    "version": "1.0.0",
    "enabled": true,
    "priority": 100,
    "requires": [],
    "requiresAny": ["com.author.examplemod", "ExampleModAssembly"],
    "requiresModpackCompat": false,
    "requiresLethalConfig": false
  },
  "entries": {
    "Laser Rifle": "激光步枪",
    "UI 界面分组（任意中文/英文分组名都会自动展开加载）": {
      "Power Output": "输出功率",
      "Overheat Warning": "过热警告"
    },
    "@requires:ainavt.lc.lethalconfig": {
      "Controls how fast the laser cools down.": "控制激光武器的冷却速度。"
    }
  },
  "moons": {
    "Cyberia": "赛博星"
  },
  "actions": {
    "Fire Laser": "发射激光",
    "Vent Heat": "散热"
  },
  "regex": {
    "^Charge:\\s*(\\d+)%$": "电量：$1%",
    "^Ammo:\\s*(\\d+)\\s*/\\s*(\\d+)$": "弹药：$1 / $2"
  },
  "multilineRegex": {
    "^System Status:\\n(.+)$": "系统状态：\n$1"
  }
}
```

#### `_meta` 字段说明表（全部可选）

| 字段 | 类型 | 默认值 | 含义 |
| --- | --- | --- | --- |
| `name` | string | 文件名 | 模块展示名（显示在 `_加载诊断报告.txt` 中） |
| `description` / `note` / `author` / `version` | string | `""` | 人类可读元信息（`description` 与 `note` 均兼容） |
| `enabled` | bool | `true` | 设为 `false` 可一键停用整个文件，无需删文件 |
| `priority` | int | 扩展包 `0` / 自定义 `100` | 覆盖优先级，数字越大越后加载（覆盖前者） |
| `requires` | string / string[] | `[]` | **全部满足**才加载（支持 BepInEx Plugin GUID 或 DLL 程序集名，不区分大小写） |
| `requiresAny` | string / string[] | `[]` | **满足任一**即加载（适合有多个分支/重写版的模组） |
| `requiresModpackCompat` | bool | `false` | 一般请保持 **`false`**（只要写了 `requires`/`requiresAny` 就会自动按需加载）；仅通用整合包杂项才设为 `true` |
| `requiresLethalConfig` | bool | `false` | 设为 `true` 时，仅当安装 `LethalConfig` 且开启配置汉化时才加载（注意：它只控制是否加载文件，**不会**把词条隔离在 LethalConfig 界面内，因此仍需避免写入易误伤全局的通用短词） |

#### JSON 特殊区块说明
- **`entries`**：精确匹配译文表；支持在内部再套任意人类可读分组（也可像 `wesley.json` 一样将自定义分组直接放顶层），支持条件分组 `"@requires:某GUID": { ... }`。
- **`moons`**：专用于注册第三方模组星球名（键写不带数字编号的裸英文名，如 `"Cyberia": "赛博星"`），注册后自动接入 `MoonNameStyle`（英中双语/纯中文切换）、大屏 `ORBITING:`、`TerminalFormatter` 以及终端中文/首字母路由。
- **`actions`**：专用于带按键的交互动词（自动兼容 `动作 : [E]`、`[E] 动作`、`动作 : [LMB] (Hold)`，**不要**把 `[E]` 写进键里）。
- **`regex`**：单行正则（.NET 忽略大小写，25ms 超时保护），替换串用 `$1`、`$2` 引用捕获组。若误将含 `\n` 的正则放进 `regex`，加载器会自动提升为多行正则并在诊断报告发一条 `WARN` 提示。
- **`multilineRegex`**：多行正则（启用 `Singleline`，适合带 `\n` 的多行面板/弹窗）。

### 3.3 写法 C：增强 `.cfg` 规则文件（适合纯正则或习惯 `.cfg` 的译者）

```ini
# @name: 示例动态规则包
# @author: 你的名字
# @enabled: true
# @priority: 100
# @requires-any: com.author.examplemod, ExampleModAssembly
# @requires-modpack: false
# @requires-lethalconfig: false

# 固定词条：原文=译文（原文中的等号写成 \=，换行写成 \n；留空如 Foo= 会自动跳过）
Laser Rifle=激光步枪

# 单行正则：r:^正则$=译文
r:^Charge:\s*(\d+)%$=电量：$1%

# 多行正则：sr:^第一行\n第二行$=译文
sr:^Warning:\n(.+) detected!$=警告：\n检测到 $1！

# 切换到按键动作区
# @section: actions
Fire Laser=发射激光

# 切换到模组星球名区
# @section: moons
Cyberia=赛博星
```

- 依赖头说明：`# @requires-any: A, B`（或单行含逗号 `# @requires: A, B`）表示**满足任一**；`# @requires-all: A, B`（或单值 `# @requires: A`）表示**全部满足**；未识别的 `# @xxx:` 指令会在诊断报告中发出 `WARN` 提示。

### 3.4 繁体中文差量覆盖示例（`custom/zh-TW/xxx.json`）

仅在需要把港台习惯用词覆盖到自动转换结果之上时创建（**无需重复写未改动的条目**，如果主文件带 `_meta.requires`，繁中覆盖文件建议写上同样的 `requires` 以保持按需加载）：

```json
{
  "_meta": {
    "name": "示例模组繁中術語微調",
    "requiresAny": ["com.author.examplemod"]
  },
  "entries": {
    "Laser Rifle": "雷射步槍",
    "Default": "預設"
  }
}
```

---

## 4. 四套无源码标准作业流程（SOP）

### SOP 1：把一个新 Mod 的 `LethalConfig` 设置翻译成中文（最常见）

1. **找配置原文件**：前往配置档目录 `BepInEx/config/`，找到目标模组的 `.cfg`（例如 `com.author.MyMod.cfg`）。
2. **找模组 GUID**：通常就是 `.cfg` 文件名（去掉 `.cfg`），也可在 `BepInEx/LogOutput.log` 里搜 `Loading [模组名` 看到准确 GUID 与版本号。
3. **提取词条规则**：
   - 分组名 `[General]` → `LethalConfig` 显示的分组标题通常不带方括号，按实际界面填（如 `"Gameplay Settings"`）；
   - 配置项键名（`=` 左侧）→ 例如 `"MaxCharge": "最大电量"`（避开极短通用英文单词）；
   - 配置项说明（`## ` 开头行，排除 `# Setting type:` / `# Default value:` / `# Acceptable value` 自动元信息行）：
     - 多行说明优先保持原 `.cfg` 中 `## ` 行的自然换行用 `\n` 拼成完整键；引擎依次尝试**整块精确匹配 → 双换行 `\n\n` 段落匹配 → 单行 `\n` 拆译**。
4. **写成模块化 JSON**：
   - 设置 `"requiresAny": ["<模组GUID>"]`、`"requiresLethalConfig": true`、`"requiresModpackCompat": false`；
   - 保存到 `BepInEx/config/LethalChinese/custom/<模组名>_config.json`。
5. **验收**：
   - **有 `LethalConfig`**：打开 `LethalChinese` → 展开默认折叠的 **`[03 自定义与调试 / Custom & Debug]`** → 点击 **「重载自定义词库 (Reload Custom Locales)」**，看顶部绿色提示并打开目标模组设置页核对；
   - **无 `LethalConfig`**：在 `BepInEx/config/ALAN_TEAM.LethalChinese.cfg` 的 `[03 自定义与调试 / Custom & Debug]` 中为 `ReloadCustomLocalesKey` 填一个快捷键（如 `F8`），进游戏直接按 `F8` 热重载（或重启游戏）；
   - 最后查看 `custom/_加载诊断报告.txt` 确认 `语法错误 0 个`。

### SOP 2：用游戏内置漏翻抓取，半自动补齐界面与动态提示

1. 打开 `LethalConfig` → `LethalChinese` → 展开默认折叠的 **`[03 自定义与调试 / Custom & Debug]`** → 开启 **`收集未汉化词条 (CollectMissing)`**（实时生效；未装 `LethalConfig` 时可直接在 `.cfg` 的 `[03 自定义与调试 / Custom & Debug]` 下将 `CollectMissing = true`）。
2. 正常进游戏，打开/触发还没翻译的界面、物品扫描、终端页或第三方模组设置页（已完整翻译的多行配置说明不会误报，且系统会自动按正在查看的目标模组 GUID 归类）。
3. 回到 `LethalChinese` → **`[03 自定义与调试 / Custom & Debug]`**，点击 **「按模组导出漏翻模板 (Export Missing Drafts)」**（未装 `LethalConfig` 的用户也可在退出游戏后直接查看 `BepInEx/config/LethalChinese.missing-report.json` 与 `LethalChinese.custom-template.json`）。
4. 点击同分区的 **「打开自定义词库目录 (Open Custom Folder)」**，进入 `_drafts/` 文件夹，里面已经按真实 Mod GUID 自动拆好了 `<ModID>.json`（`_meta.requires` 与 `requiresLethalConfig` 均已自动填好）。
5. 人工或交由 AI 翻译该文件，分流处理：
   - 固定文本 → 留在 `entries`；
   - 模组星球裸名 → 移到 `moons`；
   - 含 `[E]`/`[LMB]` 的交互动作 → 提取纯动词移到 `actions`；
   - 含变化数字/人名的句型 → 抽象成 `^...$` 移到 `regex`（多行放 `multilineRegex`）。
6. 将完成的 `<ModID>.json` 从 `_drafts/` **移动到上一级 `custom/` 目录**，点 **「重载自定义词库 (Reload Custom Locales)」** 验收。

### SOP 3：微调或覆盖内置翻译（不改本体，更新不丢）

只需要新建 `BepInEx/config/LethalChinese/custom/我的术语覆写.json`，写上要改的原文和你的译文即可（默认 `priority: 100`，永远覆盖本体；热重载后当前屏幕已翻文本与终端指令缓存都会同步刷新）：

```json
{
  "_meta": { "name": "个人译名微调", "priority": 200 },
  "entries": {
    "Shovel": "铁锹"
  }
}
```

> 若要覆写 `BCM`、`LGU`、`Emergency Dice` 或 `TooManyEmotes` 轮盘的内置译文，请先在内置 `mods/` 对应文件里确认该键是否带有 `BCM/`、`LGU/`、`ED/`、`EmoteWheel/` 前缀，并沿用相同键名。

### SOP 4：打包发布独立的 Thunderstore 社区汉化扩展包（零 C# 代码）

社区译者无需 fork 本体，直接按如下结构打包即可发布到 Thunderstore（**注意**：Gale / r2modman 安装时会自动在 `BepInEx/plugins/` 下套一层 `<你的团队名>-<你的包名>/`，因此 zip 内部请使用简短子目录名如 `MyModCN`，**不要**重复套两层完整包名，这样管理器安装和手动解压都能 100% 被自动发现）：

```text
你的汉化包.zip
├── manifest.json            # dependencies 填 ["ALAN_TEAM-LethalChinese-0.2.2"]
├── README.md
├── icon.png
└── BepInEx/
    └── plugins/
        └── MyModCN/
            └── LethalChinese/
                └── locales/
                    ├── my_mod.json        # 带 _meta.requires，自动按需加载
                    └── zh-TW/
                        └── my_mod.json    # 可选繁中术语微调
```

玩家通过 Gale / r2modman 安装后，`LethalChinese` 启动时会自动扫描并加载（默认 `priority = 0`，仍允许玩家用 `custom/` 二次覆写）。

---

## 5. 致命公司中文社区统一术语表（AI 与译者必遵）

为避免同一局游戏里不同模组译名割裂，新增汉化必须统一采用下表术语：

### 怪物 / 生物
| 英文 | 唯一标准译名 | 禁止译名 | 英文 | 唯一标准译名 |
| --- | --- | --- | --- | --- |
| `Thumper` | **半身鱼** | 严禁：重击者 | `Bracken` | **小黑**（严禁：蕨菜怪） |
| `Snare Flea` | **抱脸虫** | 严禁：陷阱蚤 | `Coil-Head` | **弹簧头** |
| `Eyeless Dog` | **无眼狗** | — | `Forest Keeper/Giant` | **森林巨人** |
| `Jester` | **小丑** | — | `Old Bird` | **老鸟** |
| `Spore Lizard` | **孢子蜥蜴** | — | `Manticoil` | **鳐鱼** |
| `Tulip Snake` | **郁金香蛇** | — | `Kidnapper Fox` | **绑架狐** |
| `Barber` | **理发师** | — | `Giant Sapsucker` | **巨型啄木鸟** |
| `Earth Leviathan` | **沙虫** | — | `Hygrodere` | **史莱姆** |
| `Ghost Girl` | **小女孩** | — | `Hoarding Bug` | **囤积虫** |
| `Bunker Spider` | **地堡蜘蛛** | — | `Nutcracker` | **胡桃夹子** |
| `Baboon Hawk` | **狒狒鹰** | — | `Masked` | **面具人** |
| `Butler` | **管家** | — | `Maneater` | **食人虫** |
| `Circuit Bees` | **电路蜜蜂** | — | `Cadaver` | **尸花** |

### 装备、设施与核心概念
| 英文 | 标准译名 | 英文 | 标准译名 |
| --- | --- | --- | --- |
| `Company Cruiser` / `Cruiser` | **公司巡航车** | `Pro-flashlight` | **强光手电** |
| `Stun grenade` | **震爆弹** | `Zap gun` | **电击枪** |
| `Radar-booster` | **雷达信标** | `TZP-Inhalant` | **TZP 吸入剂** |
| `Boombox` | **音响** | `Lockpicker` | **开锁器** |
| `Spray paint` | **喷漆** | `Weed killer` | **除草剂** |
| `Hazard suit` | **防护套装** | `Teleporter` / `Inverse Teleporter` | **传送器** / **反向传送器** |
| `Loud horn` | **高音喇叭** | `Signal translator` | **信号翻译器** |
| `Scrap` | **废料**（勿混用“废品”） | `Bestiary` | **生物图鉴** |
| `Sigurd` | **西格德**（勿用“西古德”） | `Profit Quota` | **利润配额** |
| `Credits` | **信用点** | `LethalConfig` | **模组配置** |

---

## 6. 即贴即用：新手喂给 AI 的提示词模板

### 模板 1：让 AI 根据 `.cfg` 文件生成模组设置汉化
> 把 `_AI_LOCALIZATION_GUIDE.md` 和目标模组的 `.cfg` 一起发给 AI，复制下面这段话：
>
> ```text
> 请严格阅读附件里的 AI_LOCALIZATION_GUIDE.md，遵守全部红线和术语表。
> 根据我提供的模组配置文件，生成一个可直接放进 BepInEx/config/LethalChinese/custom/ 的模块化 .json 汉化文件：
> 1. 填写 _meta（含 name、requiresAny 填入该模组 GUID、requiresLethalConfig 设为 true、requiresModpackCompat 设为 false）；
> 2. 提取所有分组名、配置项键名与 ## 说明（排除 # Setting type / # Default value 等自动注释，避开极短通用英文单词），写入 entries；
> 3. 使用常见简体汉字（避免生僻字与 Emoji），保留全部占位符、富文本标签、英文终端指令与双引号转义 \"；
> 4. 输出严格合法的 UTF-8 无 BOM 标准 JSON（无 // 注释、无尾随逗号），最后给我文件名建议。
> ```

### 模板 2：让 AI 补全游戏导出的 `_drafts/<ModID>.json` 漏翻草稿
> 把 `_AI_LOCALIZATION_GUIDE.md` 和 `custom/_drafts/<ModID>.json` 一起发给 AI：
>
> ```text
> 请严格遵守附件 AI_LOCALIZATION_GUIDE.md 的规范和术语表，帮我翻译这份 LethalChinese 导出的漏翻草稿：
> 1. 保留原有 _meta（不要删改 requires），只翻译需要中文化的游戏/模组文本；
> 2. 遇到玩家名、英文终端输入指令、内部代码标识符或明显误抓噪声请直接删除该条；
> 3. 遇到带按键提示的动词移入 actions，遇到模组星球裸名移入 moons，遇到带变化数字/人名的句型抽成锚定正则移入 regex；
> 4. 使用常见简体汉字（避免生僻字与 Emoji），严格保留所有占位符、内嵌富文本标签和 \n，输出可直接移入 custom/ 目录的合法 JSON。
> ```

---

## 7. 发布与热重载自检清单

1. **JSON / 正则校验**：在 `[03 自定义与调试]` 点击 **「重载自定义词库 (Reload Custom Locales)」**（或按 `ReloadCustomLocalesKey` 快捷键）后，查看顶部提示与 `BepInEx/config/LethalChinese/custom/_加载诊断报告.txt`：
   - 确认目标文件状态为 `已加载 (+N 条)` 而非 `已跳过` 或 `加载失败`；
   - 确认 `语法错误 0 个`（无论是 JSON 漏逗号/双引号，还是正则语法错，顶部提示与报告都会直接给出 `文件名:第 X 行 第 Y 列`）。
2. **如果文件根本没出现在报告里**：检查文件名是否以 `_` 开头、是否误存成了 `.json.txt` / `.example` / `.disabled`，以及是否确认 `[03 自定义与调试]` 的 `EnableCustomLocales` 处于开启状态。
3. **如果显示 `已跳过`**：对照跳过原因检查 `_meta.requires` / `requiresAny` 里的 GUID 是否拼写正确（可去 `BepInEx/LogOutput.log` 复制真实 GUID），或检查是否误填了 `requiresModpackCompat: true`；若需排查底层设置开关（如 `EnableLethalConfigTranslation`），可展开 `[03]` → 开启 `EnableAdvancedDebugConfig` 查看 `[04 进阶调试 / Debug]`。
4. **简繁双检**：在 `[01 基础 / General]` 切一次 `ChineseVariant = Traditional` 再切回 `Simplified`，确认无错别字、无占位符丢失、无布局溢出。
5. **终端安全检查**：若涉及终端文本或新物品/星球，确认 `help`、`moons`、`store`、`route` 等原版英文指令与新增的中文/首字母指令均正常工作。
