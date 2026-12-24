## 0.2.0 · 2026-12-24

### 架构与性能优化
- **单主源 + 繁中差量覆盖**：词库改为 `zh-CN/` 单主源与 3 份精简繁中差量文件，切换语言加载时一次性生成内存映射（运行时零简繁转换开销），并补齐 67 组常用繁简字对及地区/量词规则。
- **按需模块化词库**：将 `Lategame Upgrades`、`Brutal Company Minus`、`Emergency Dice` 独立拆分为按需模块词库；未安装对应模组时零内存与热路径开销，安装后自动识别激活。
- **翻译引擎与渲染提速**：合并精确词表为单字典 + 微型大小写覆写表；新增锚点分桶正则路由（113/114 条行级正则自动建索引）、双代晋升有界缓存消除清空抖动，以及飞船加载期贴图单帧新解码上传配额。
- **实用新功能**：新增 `LethalConfig` 多行配置描述与默认/最值页脚结构化整块翻译；新增外置自定义词库目录 `BepInEx/config/LethalChinese/custom/`（支持简繁覆写与 `LethalConfig` 一键「重载词库」热重载）；开启 `CollectMissing` 时同步导出扁平可直填的 `LethalChinese.custom-template.json`。

### 热门大型模组深度汉化（纯显示层，保留全部英文指令与多人联机兼容）
- **Lategame Upgrades（后期飞船升级）v3.14.3 + Interactive Terminal API v1.3.3**：覆盖全部 63 项飞船/个人升级（含 17 字符截断显示名）、等级说明与个人/共享世界观、`lgu` / `contract` / 点数兑换等交互终端按东亚视觉宽度对齐重绘、14 种怪物样本、契约与商店道具、11 项键位、`InfoStrings` 终端详情与 603 项 `LethalConfig` 配置。
- **随机事件（Brutal Company Minus v0.13.22 & BrutalCompanyMinusExtraReborn v2.3.0）**：覆盖合并去重后 231 个独立事件共 908 条描述、两版本 `EventGUI` 面板（自动挂载中文字体回退并保护键帽 `K`）、血月静电与面具掉落隐藏提示、自定义实体（手持地雷/手持机枪/自爆囤积虫/胡桃杀手/反制弹簧头等）、系统聊天事件/运费播报与 `moons` / `MHELP` / `MEVENTS` 等终端输出；不改动联机网络同步变量。
- **应急骰子（Emergency Dice v1.1.26 & Emergency Dice Updated v1.14.2）**：覆盖全部 222 个随机效果名称与提示、9 种骰子道具与扫描副标题、商店 `INFO`、幸运女神（Lady Luck）、调试/选效果菜单、`InputUtils` 键位、两版本聊天掷骰播报与 200+ 项 `LethalConfig` 配置；短词严格作用域隔离，不污染原版物品与界面。

### 安装包体积大幅缩减（约 -33%）
- 35 张本地化贴图基于干净源图统一优化（`TetraChemicalTexLocalized` 规范降至 1024×1024，不透明 `YellowMineDoor` 转为高质量 JPEG，`FireExitLabel.png` 及所有透明 PNG 保持无损透明，贴图体积下降 28.3%）。
- 内置离线楷体 `WenKaiV81-Regular.ttf` 重新精简为 5,427 字形（100% 覆盖全部简繁词库、GB2312 一级 3,755 常用简体及对应繁体与终端制表符，冷门生僻字由系统字体无缝回退，字体体积下降 45.5%），保留 SIL OFL 1.1 合规家族名 `WenKai V81`。

- Major 0.2.0 release: single-master `zh-CN` + delta `zh-TW` overlay, on-demand modular mod packs, bucketed regex router & two-generation cache, structured `LethalConfig` multi-line formatter, and external `custom/` locale hot-reload. Added full display-layer Chinese support for `Lategame Upgrades` (with CJK-aligned `Interactive Terminal API` boxes), `Brutal Company Minus` / `BCMER`, and `Emergency Dice` (1.1.26 & Updated 1.14.2). Re-optimized textures and 5,427-glyph `WenKai V81` subset shrink the runtime package by ~33%.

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
