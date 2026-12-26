## 0.2.1 · 2026-12-27

- **新增 35 处原版贴图汉化（总计 70 处 / 86 份贴图文件）**：
  - **公司巡航车 4 页维修手册与双状态车身**：完整汉化手册规格表、安全须知、挡位说明、引擎盖红字涂鸦、磁铁与终身质保，并为完好与烧毁双状态 4K 车身加入中文车门涂装（「公司巡航车 / 霍尔登电子 ®」）与机舱「注意！」警示贴；
  - **HUD 罗盘、警报大字与 V81 开场过场**：新增高清 2× **「北/东/南/西」中文 HUD 罗盘**与红色「警报！」横幅大字，完整汉化 V81 开场过场（`ColdOpen1` / `ColdOpen2`）的 6 帧「警告 / 氧气告急」故障动画、「世间确有此地」/「醒来」剧情字卡及「十月」猫咪日历；同时加固剪贴板手册 2–4 页贴图匹配；
  - **设施贴纸、矿井电梯、公司钻机与 14 类手持/场景道具**：新增设施警示贴（`warningStickers`）、储物箱贴纸（`containerStickers`）、机身型号标牌、矿井电梯面板 4 处「启动」标识（含镜像 UV 精准对齐）、公司大楼巨型钻机（「电池仓 / 公司专有 / 严禁挪用」与红字涂鸦「别说出去」）与抽水泵（「公司财产 / 型号 B410-61」）、头号马克杯与「早安！」咖啡杯、随机药瓶（瓶签与手写纸条）、震爆弹罐身军规喷字、吹风机「高/关/低」挡位、电池「动力电池」、生日彩旗「生日快乐」与粉色气球、瓦楞纸箱（「男式袜子 / 中国制造」）、电视「H.公司 / 调台 / 电源」、微波炉后盖高压警示铭牌与庄园卫浴瓶罐标签；所有大型 1K/2K/4K 道具贴图均保留原版材质质感且体积极小。
- **百余款常用模组配置说明 100% 补全**：补全 110+ 款常用社区模组在 `LethalConfig` 中的选项说明、多行长说明与通用分组标题（涵盖 `GeneralImprovements`、`LethalSponge`、`ImmersiveVisor`、`OpenBodyCams`、`MattyFixes`、`CullFactory`、`CruiserImproved`、`GoodItemScan`、`ButteryFixes`、`BetterFog`、`BetterStamina`、`LethalPerformance`、`PathfindingLagFix`、`DawnLib` 等）；仅在安装 `LethalConfig` 且开启配置汉化时按需加载，未安装零内存占用，简繁中文均自动生效。
- **自研系列模组与应急骰子补全**：完整补齐 `ALAN_TEAM` 系列模组（`AntiCheat`、`LethalGifts`、`HostRandomSize`、`RealisticMasked`、`StayLobby`、`SkinwalkersCompat`、`LethalChinese` 等）的配置分组、选项名、按钮与 `/size` 聊天用法提示，并补齐 `Emergency Dice Updated` 全部剩余设置说明。
- **整合包扩展汉化独立开关（`EnableModpackCompat`，默认关闭，支持实时切换）**：默认仅加载原版与 `PURE` 基础优化向内容，未启用的整合包与单模组词库区块在读取时直接跳过、不占内存与性能，并修复仅安装 `Interactive_Terminal_API` 时误加载后期升级词库的问题；使用 `LITE_V81`、后期飞船升级、随机事件、应急骰子等整合包时，在配置中开启 `EnableModpackCompat` 即可即时启用全部已适配整合包汉化与按模组精确加载。
- **多模组生态兼容与排版体验优化**：新增 `FontUpdate` 聊天输入法与字体材质兼容、修复 `ReservedItemSlotCore` 侧边预留槽导致「双手已满 / 正在输入」上移的问题，并错开两者同时显示时的垂直位置避免重叠；修复繁体模式下多行提示与自定义 `.cfg` 词库的转换遗漏；加固 `ChuxiaFixes` 玩家头顶名牌保护；扩展 `WeatherRegistry` / `WeatherTweaks` / `LethalElements` 复合彩色天气（含双天气、变天与不确定天气）在大屏与终端中的中文显示；补充 `LethalSettings`、`QuickerVote`、`TooManyEmotes`、`ReviveCompany`、`BunkbedRevive`、`LethalCasino`、`SellMyScrap`、`LethalProgression`、`Interior Title Cards` 等界面与常用社区配置说明，并为 `LethalLevelLoader`、`FurnitureLock`、`WeatherRegistry`、`ShipColors`、`UnlockOnStart`、`UniversalRadar` 等大型自动生成配置加入动态说明模板。
- **模组简介与说明文案精简**：将商店简介、主页与更新日志调整为简洁直观的玩家视角说明。

- Added 35 new localized textures (70 total across 86 asset/patch files): all 4 pages of the Company Cruiser Service Manual, intact and destroyed Company Cruiser 4K body decals and caution stickers, a crisp 2x Chinese HUD compass (`北/东/南/西`), the HUD `ALERT!` banner, V81 `ColdOpen1/2` 6-frame `O2 CRITICAL` glitch animations, story cards and October calendar, plus facility warning/container stickers, mineshaft elevator panels, Company Building drill and pump stencils, coffee mugs, pill bottle labels and notes, stun grenade military stencils, hairdryer switches, battery, birthday banners and balloons, cardboard boxes, television bezel, microwave nameplate, and manor bathroom labels. Completed Chinese titles, section headers, and multi-line descriptions for 110+ popular community mods and the `ALAN_TEAM` mod suite inside `LethalConfig`, added compatibility fixes for `FontUpdate`, `ReservedItemSlotCore`, `ChuxiaFixes`, and `WeatherRegistry`/`WeatherTweaks`/`LethalElements` combined colored weathers, added dynamic config templates and UI translations for large V81 modpacks, finished all remaining `Emergency Dice Updated` config descriptions, and refined storefront copy for clarity.

## 0.2.0 · 2026-12-24

- **更轻更快，按需加载**：未安装下列大型模组时其词库不会占用额外内存，进游戏与切换界面更流畅；优化内置贴图与离线字体，安装包体积比上个版本缩小约三分之一，下载与启动更快。
- **自定义词库与配置说明优化**：支持将自制中文词库放到 `BepInEx/config/LethalChinese/custom/` 并在 `LethalConfig` 中点一下立即刷新，无需重启游戏；开启漏翻收集时同步导出可直接填写的翻译模板；优化 `LethalConfig` 多行设置说明与默认值/范围显示。
- **后期飞船升级与交互终端（Lategame Upgrades & Interactive Terminal API）**：完整汉化 63 项飞船与个人升级、14 种怪物样本、契约与商店道具、按键说明、终端详情页与全部设置项；交互终端边框按中文宽度自动对齐，所有英文指令照常输入。
- **随机事件（Brutal Company Minus & BCMER）**：完整汉化 231 个独立事件共 908 条描述、事件面板（自动显示中文并保留按键提示）、血月与面具掉落提示、自定义怪物/陷阱（手持地雷/手持机枪/自爆囤积虫/胡桃杀手/反制弹簧头等）与终端/聊天播报，不影响联机同步。
- **应急骰子（Emergency Dice 原版 & Updated）**：完整汉化全部 222 个随机效果名称与提示、9 种骰子与扫描说明、商店介绍、幸运女神（Lady Luck）、调试/选效果菜单、按键名、两版本掷骰聊天播报与全部设置项，不干扰原版物品名。

- Added full Simplified and Traditional Chinese support for `Lategame Upgrades` (with aligned `Interactive Terminal API` menus), `Brutal Company Minus` / `BCMER`, and `Emergency Dice` (original & Updated). Added support for external custom translation files in `BepInEx/config/LethalChinese/custom/` with one-click reload in `LethalConfig`, on-demand loading so unused mod packs take zero memory, and a ~33% smaller download.

## 0.1.7 · 2026-12-21

- 修复部分管理器配置下日志显示汉化已加载，启动选项和主菜单却仍为英文的问题。默认开启 ProtectManager，重启游戏即可生效。若其他模组需要查找可见的管理对象，可关闭此项并重启。
- 缩短启动页的在线选项，为推荐标记留出间距。 Shortened the online option to leave space for the recommendation label.
- 终端欢迎页同时标出 help、moons 和 store 的用途，简繁中文均可用。指令仍用英文输入。
- Fixed English menus after successful initialization on some mod manager profiles. ProtectManager defaults to on. Disable it and restart if a mod needs a visible loader object.
- The terminal welcome screen now explains help, moons and store in both Chinese variants. Type the English commands as usual.

## 0.1.6 · 2026-12-20

- TooManyEmotes 动作商店及购买回执增加中文动作名，保留可输入的英文原名、颜色与价格，标明已购买状态。
- TooManyEmotes listings and receipts show Chinese labels beside the original names used to order, preserving colors, prices and purchased status.

- 补充房主关闭房间和服务器关闭时的断连提示，区分两种原因。
- 补齐 `BagConfig` 的「清空腰包」提示，显示实际绑定的按键。装入失败时优先显示物品中文名，未知物品保留原名。
- 为 `TooManyEmotes` 和 `BetterEmotesV81` 增加 353 条轮盘专用译文，涵盖动作名称与分类。保留颜色、收藏星号和快捷键，补充翻页、动作价格与余额提示。
- 新增 `Huntdown` 38 种任务和 `EmployeeAssignmentsRevived` 三类任务的简繁中文提示，涵盖目标、进度、扫描标签与奖励。终端查询仍输入 `target`。
- 补充 `HotbarPlus` 快捷栏购买提示，以及观战、房间管理、战利品扫描、反作弊、舷窗和体力等模组的设置说明。

## English

- Added separate Chinese disconnect messages for lobby closures by the host and server shutdowns.
- Localized the `BagConfig` Empty Bag prompt while preserving the bound key. Storage errors use translated item names when available.
- Added 353 wheel-specific names and categories for `TooManyEmotes` and `BetterEmotesV81`. Labels retain colors, favorite stars, and shortcuts. Also translated page controls, emote prices, and balances.
- Added Simplified and Traditional Chinese text for 38 `Huntdown` missions and three `EmployeeAssignmentsRevived` assignment types, including objectives, progress, scan labels, and rewards. The `target` command stays in English.
- Translated `HotbarPlus` slot purchases and added settings descriptions for spectator, lobby, loot scanning, anti-cheat, ship window, and stamina mods.

# 0.1.5

- 修复巡航车等交互提示提前将 `[LMB]` 译为 `[左键]` 导致未能显示真实交互键（默认 `[E]`）的问题，并将 `Eject` 简繁译名统一为 `弹射` / `彈射`。
- 新增 `LobbyImprovements` 房间密码保护弹窗、密码错误提示及建房/加入占位符的简繁汉化，保留原版密码重试流程与已有输入内容。
- Fixed Cruiser and vehicle interact prompts displaying `[左键]` instead of the actual interact key (default `[E]`), and unified `Eject` to `弹射` / `彈射`.
- Added Simplified and Traditional Chinese localization for `LobbyImprovements` password protection dialogs, error prompts, and lobby placeholders while preserving retry behavior.

# 0.1.4

- 优化中文字体图集与后台预热机制，显著改善首次打开或切换终端页面、HUD 与表情轮盘时的卡顿。
- 优化多行文本翻译缓存、降落星球时的场景贴图扫描与船内换装刷新，减少掉帧与消防出口标牌闪烁，并修复终端输入光标偶发报错。
- 压缩 35 张本地化贴图并内置精简版离线楷体（`WenKaiV81-Regular.ttf`，覆盖简繁常用字与全部译文，旧配置无缝兼容），大幅缩小约 80% 安装包体积，下载与启动更快。
- Improved Chinese font atlas sizing and background prewarming to reduce first-time stutter when switching terminal pages or opening HUD/wheels.
- Added multiline translation caching, smoothed landing texture scans and suit switches, reduced fire-exit sign flicker, and fixed an occasional terminal caret error.
- Compressed the 35 localized textures and bundled a CJK-subset offline Kai font (`WenKaiV81-Regular.ttf`, keeping existing configs compatible), cutting archive size by ~80% for faster downloads and startup.

# 0.1.3

- 精简安装包，源码和构建工具移至 GitHub。游戏功能和配置保持不变。
- Smaller install. Source and build tools are on GitHub. Gameplay and settings are unchanged.

# 更新日志 / 更新日誌 / Changelog

<details open>
<summary><strong>简体中文（中国大陆）</strong></summary>

<details open>
<summary><strong>0.1.2 · Locker &amp; Football 怪物模组汉化与文档排版重构</strong></summary>

- 新增 **Locker（储物柜）** 与 **Football（足球）** 怪物模组的完整简繁汉化，覆盖生物图鉴全文、扫描节点名、玩具火车道具、`Football` 全部 14 组“西蒙说”互动提示、带小数倒计时以及两个模组在 `LethalConfig` 中的全部配置项与说明。
- 参考 `LC Chinese Project` 的分语言折叠与卡片表格结构，重构 `README.md` 与 `CHANGELOG.md` 的简体中文 / 繁體中文 / English 三语排版。
- 简繁词库增至各 5,470 条精确词条、93 条单行规则、16 条多行规则与 114 条按键动作短语，并通过 `LocaleSmoke` 与 97 插件隔离 V81 实机验证。

</details>

## 历史版本

<details>
<summary><strong>0.1.1 · 内置离线中文字体与包体精简</strong></summary>

- 新配置默认使用随包附带的开源霞鹜文楷 Regular（SIL OFL 1.1），首次启动无需联网或安装系统字体；保留既有配置与简繁/系统字体回退。
- 移除 `Source/` 中重复打包的 35 张贴图并对保留贴图进行无损压缩，显著缩小发布包体积。
- 更新模组安装、配置切换与漏翻反馈说明。

</details>

<details>
<summary><strong>0.1.0 · 首个 V81 公开版本</strong></summary>

- 提供 Lethal Company V81 纯客户端简体/繁體实时切换，保留原版英文终端指令、实际按键键帽与多人联机数据兼容性。
- 内置 35 张本地做旧中文贴图（保留上游 `LC Chinese Project` MIT 署名与许可）、公司广播字幕与主流社区模组纯反射软兼容（`TerminalFormatter`、`LethalConfig`、`Coroner`、`GeneralImprovements`、`OpenBodyCams`、`MoreCompany`、`LobbyImprovements`、`InputUtils`、`Hitmarker` 等）。
- 新增默认关闭的 `[Diagnostics] CollectMissing` 开关，开启后在日志外单独生成 `BepInEx/config/LethalChinese.missing-report.json`，按原版与模组来源分组，方便通过 GitHub Issues 反馈漏翻。

</details>

</details>

<details>
<summary><strong>繁體中文（台灣 / 香港）</strong></summary>

<details open>
<summary><strong>0.1.2 · Locker &amp; Football 怪物模組中文化與文件排版重構</strong></summary>

- 新增 **Locker（儲物櫃）** 與 **Football（足球）** 怪物模組完整簡繁中文化，涵蓋生物圖鑑全文、掃描節點名稱、玩具火車道具、`Football` 全部 14 組「西蒙說」互動提示、小數倒數與兩個模組於 `LethalConfig` 中的全部設定項說明。
- 參考 `LC Chinese Project` 的分語言折疊與卡片表格結構，重構 `README.md` 與 `CHANGELOG.md` 三語排版。
- 簡繁詞庫擴充至各 5,470 條精確詞條、93 條單行規則、16 條多行規則與 114 條按鍵動作短語。

</details>

## 歷史版本

<details>
<summary><strong>0.1.1 · 內建離線中文字型與封包瘦身</strong></summary>

- 新設定檔預設使用隨包附帶的開源霞鶩文楷 Regular（SIL OFL 1.1），首次啟動免聯網即開即用；保留既有字型設定。
- 移除 `Source/` 重複封裝的 35 張貼圖並進行無損壓縮，縮小發佈包體積。

</details>

<details>
<summary><strong>0.1.0 · 首個 V81 公開版本</strong></summary>

- 提供 Lethal Company V81 純用戶端簡繁即時切換、35 張在地化貼圖、公司廣播字幕與常用模組軟相容。
- 新增預設關閉的 `[Diagnostics] CollectMissing`，開啟後獨立匯出 `BepInEx/config/LethalChinese.missing-report.json` 供 GitHub Issues 回報漏翻。

</details>

</details>

<details>
<summary><strong>English</strong></summary>

<details open>
<summary><strong>0.1.2 · Locker &amp; Football Mod Localization &amp; Docs Overhaul</strong></summary>

- Added full Simplified and Traditional Chinese localization for the **Locker** and **Football** monster mods (Bestiary entries, scan nodes, Toy Train item, all 14 Simon Says prompts with decimal countdowns, and all LethalConfig options).
- Reworked `README.md` and `CHANGELOG.md` with centered badges, collapsible Simplified / Traditional / English sections, and structured feature tables inspired by `LC Chinese Project`.
- Expanded both locale sets to 5,470 exact entries, 93 line regexes, 16 multiline regexes, and 114 control actions; verified with `LocaleSmoke` and a 97-plugin isolated V81 instance.

</details>

<details>
<summary><strong>0.1.1 · Bundled Offline Font &amp; Smaller Archive</strong></summary>

- Bundled open-source LXGW WenKai Regular (SIL OFL 1.1) as the offline default for new profiles while preserving existing font settings.
- Removed duplicate texture copies from `Source/` and losslessly re-compressed retained textures.

</details>

<details>
<summary><strong>0.1.0 · Initial V81 Public Release</strong></summary>

- Client-side Simplified and Traditional Chinese localization for Lethal Company V81 with 35 locally baked textures, company broadcast subtitles, and pure-reflection compatibility for popular mods.
- Added opt-in `Diagnostics → CollectMissing` (off by default) exporting `BepInEx/config/LethalChinese.missing-report.json` grouped by vanilla/mod for GitHub Issue submissions.

</details>

</details>
