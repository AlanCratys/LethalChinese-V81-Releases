# Changelog

## 中文

### 0.2.2 (2026-12-31)
- **解决一批历史遗留显示与词库问题**：
  - 全面净化繁体中文转换规则与台湾常用词特调，清除简繁混排、异体回退和错误转换（包括修复下拉框偶发双繁中选项等问题）；
  - 清理内置词库跨文件冲突，切换繁简体或刷新词库时当前界面、终端指令与生物图鉴实时生效；
  - 修复开机 BIOS 自检框末行「心跳检测通过」压在橙色底框上的行距溢出问题、启动模式按钮悬停字过长问题，以及 `LethalConfig` 设置下拉框在中文下变空白的裁剪问题。
- **人机交互体验大升级**：
  - **终端支持简/繁中文与拼音首字母指令**：保留全部原版与模组英文指令的同时，新增可随时开关的中文（`商店`、`铲子 2`、`两把铲子`、`泰坦`、`去 Titan`、`小黑 详情`、`确认`/`取消`）和拼音首字母（`sd`、`cz 2`、`tt`、`qr`、`qx`）输入，并自动支持带中文译名的第三方模组星球、物品与生物；
  - **70 处贴图拆分为 4 大类独立开关**：总开关之外，可按**公司巡航车**、**物品道具**、**飞船与场景**、**界面与过场**分别开关（关闭总开关时子选项自动灰显）；
  - **设置页大幅精简并默认折叠**：整合为 `01 基础`、`02 贴图`、`03 自定义与调试` 3 组日常配置，默认仅展开基础项；底层项收进按需展开的 `04 进阶调试`，收起时保留非默认手调项，并新增不怕更新覆盖的独立自定义字体目录 `BepInEx/config/LethalChinese/fonts/`。
- **真正模块化按需生效 + 卫斯理星球包全套开箱即用**：
  - 内置词库按模组无损拆分为独立文件——安装**卫斯理星球包全套（Wesley's Moons v7：53 颗星球、13 套室内地图、5 种专属天气、34 种敌人与变体、约 700 件道具与扫描节点、168 条专属交互提示、剧情屏幕及全套配置）**、**LGU**、**随机事件**、**应急骰子**、`TooManyEmotes`、`Locker`、`Football`、`Huntdown`、`LethalLevelLoader` 等热门模组即自动生效，无需再翻总开关，未安装时零磁盘读取与内存占用。
- **小白与 AI 友好自定义闭环**：
  - 随包附带无源码 AI/手工定制指南 `AI_LOCALIZATION_GUIDE.md` 并自动同步至 `custom/`；
  - 在 `LethalConfig` 的 `03 自定义与调试` 内置一键打开目录、按真实模组导出漏翻草稿、一键刷新与防打字误触的快捷键；支持自定义星球、自定义正则优先、`zh-TW/` 繁体子目录、第三方社区汉化扩展包零代码自动发现，以及精确到文件名与行号的错误提示和诊断报告。

### 0.2.1 (2026-12-27)
- **新增 35 处原版贴图汉化（总计 70 处）**：涵盖公司巡航车 4 页维修手册与完好/烧毁车身涂装、HUD 中文「北/东/南/西」罗盘与「警报！」横幅、V81 开场过场 6 帧缺氧警告动画与字卡、矿井电梯面板、公司大楼钻机与抽水泵，以及咖啡杯、药瓶、震爆弹、吹风机、电池、生日道具、纸箱、电视、微波炉与庄园卫浴标签等。
- **补全 110+ 款热门社区模组与 `ALAN_TEAM` 系列配置说明**：在 `LethalConfig` 中直接显示中文选项名与多行说明（未装 `LethalConfig` 不占内存），并补齐 `Emergency Dice Updated` 剩余配置译文。
- **多模组兼容与排版修复**：新增扩展模组开关并优化 `FontUpdate`、`ReservedItemSlotCore`、`ChuxiaFixes` 与复合彩色天气显示。

### 0.2.0 (2026-12-24)
- **更轻更快、按需加载**：重构词库与贴图/离线字体，下载体积缩小约三分之一，未安装大型玩法模组时不额外占内存。
- **新增三大热门玩法模组完整汉化**：覆盖 **后期飞船升级（Lategame Upgrades & Interactive Terminal API，自动对齐方框）**、**随机事件（Brutal Company Minus / BCMER，231 个事件）** 与 **应急骰子（Emergency Dice 原版 & Updated，222 个随机效果）**。
- **支持个人自定义词库**：可在 `BepInEx/config/LethalChinese/custom/` 放入自制译文并在游戏内一键刷新生效。

### 0.1.7 (2026-12-21)
- 修复部分模组管理器启动后菜单仍显示英文的问题，优化启动页按钮间距，并在终端欢迎页补充 `help`、`moons`、`store` 中文说明。

### 0.1.6 (2026-12-20)
- 新增 `TooManyEmotes` 与 `BetterEmotesV81` 共 353 条动作轮盘译文（商店中英并排）、`Huntdown` 38 种任务与 `EmployeeAssignmentsRevived` 任务汉化；补充 `BagConfig`、`HotbarPlus`、`ShipWindows`、`BetterStamina` 等设置，并区分房主关房与服务器关闭断线提示。

### 0.1.5 (2026-12-19)
- 修复巡航车等交互提示错误显示 `[左键]` 而非真实交互键的问题，新增 `LobbyImprovements` 房间密码弹窗汉化。

### 0.1.4 (2026-12-18)
- 优化字体预热与文本缓存减少首次打开卡顿，减少消防出口闪烁；内置精简离线文楷并压缩贴图，体积缩小约 80%。

### 0.1.3 (2026-12-17)
- 精简运行安装包体积（开发与构建文件移至 GitHub），游戏内汉化与配置不变。

### 0.1.2 (2026-12-16)
- 新增 **Locker（储物柜）** 与 **Football（足球）** 怪物模组完整简繁汉化（含全部 14 组西蒙说提示与配置说明）。

### 0.1.1 (2026-12-15)
- 默认内置开源离线字体**霞鹜文楷**，首次启动免联网即开即用；移除重复贴图缩小安装包。

### 0.1.0 (2026-12-14)
- 首个 Lethal Company V81 纯客户端简繁汉化公开版：简繁实时切换、35 处做旧中文贴图、公司广播字幕、常用模组软兼容与可选漏翻导出。

---

## 繁體中文

### 0.2.2 (2026-12-31)
- **清理歷史遺留顯示與詞庫問題**：全面淨化繁體轉換規則與台灣用語覆寫，消除簡繁混排與跨檔譯文衝突；修復開機自檢框末行壓邊框、啟動按鈕懸停字過長及 `LethalConfig` 下拉選單中文空白問題，切換語言與重載詞庫即時刷新。
- **人機互動大幅升級**：終端機新增可即時開關的簡／繁體中文與拼音首字母指令（保留全部英文指令）；70 處貼圖拆分為 4 大類獨立開關；設定頁精簡為 3 組預設折疊日常分組並支援無損收起進階除錯區，新增不隨更新覆蓋的自訂字型目錄 `BepInEx/config/LethalChinese/fonts/`。
- **真正模組化按需生效 + 衛斯理星球包全套**：精準識別的熱門單模組（衛斯理星球包 v7 全套 53 顆星球/13 套地牢/5 種天氣/34 種敵人/約 700 件道具、LGU、隨機事件、應急骰子等）安裝即自動啟用，未安裝零記憶體佔用。
- **小白與 AI 友好自訂閉環**：隨包附帶無原始碼指南 `AI_LOCALIZATION_GUIDE.md` 並同步至 `custom/`；設定頁內建一鍵開目錄、按模組匯出漏翻草稿、一鍵重載與精確行號報錯，並支援社群獨立漢化擴充包免程式碼自動發現。

### 0.2.1 (2026-12-27)
- 新增 35 處原版貼圖漢化（總計 70 處，涵蓋公司巡航車手冊與雙狀態車身、HUD 羅盤與警報橫幅、V81 開場動畫、礦井電梯與多類道具）；補齊 110+ 款熱門模組設定說明並修復多項多模組排版相容問題。

### 0.2.0 (2026-12-24)
- 新增 **後期飛船升級（LGU）**、**隨機事件（BCM / BCMER）** 與 **應急骰子（原版 &amp; Updated）** 完整簡繁漢化；支援 `custom/` 自訂詞庫即時刷新並縮小約三分之一體積。

### 0.1.0 – 0.1.7
- 歷次更新涵蓋純用戶端簡繁即時切換、內建離線霞鶩文楷字型與大幅瘦身、35 處基礎貼圖、`Locker` / `Football` / `TooManyEmotes` / `BetterEmotesV81` / `Huntdown` / `LobbyImprovements` 漢化與多項啟動/按鍵修復。

---

## English

### 0.2.2 (2026-12-31)
- **Legacy Bug &amp; Consistency Cleanup**:
  - Purified Traditional Chinese conversion and overrides (zero mixed-script or cross-file dictionary conflicts) with safe live scene refresh on language switch or reload;
  - Fixed BIOS boot-screen text overflowing onto the bottom orange border, aligned launch-mode hover button widths, and fixed CJK text clipping inside `LethalConfig` dropdowns.
- **Major Ergonomics &amp; UX Upgrades**:
  - **Chinese &amp; Pinyin-Initials Terminal Commands**: Keeps 100% of native and modded English keywords protected while adding live-toggleable Chinese (`商店`, `铲子 2`, `两把铲子`, `泰坦`, `确认`/`取消`) and Pinyin shortcuts (`sd`, `cz 2`, `tt`, `qr`, `qx`) for vanilla and modded content;
  - **4-Category Texture Toggles &amp; Streamlined Collapsible Settings**: Split 70 textures across Cruiser, Items/Props, Ship/Signs, and HUD/Cutscenes; streamlined everyday config into 3 collapsible sections with a lossless on-demand `[04 Debug]` section and update-safe `BepInEx/config/LethalChinese/fonts/` directory.
- **True Modular Auto-Activation + Full Wesley's Moons v7 Suite**:
  - Split built-in locales cleanly per mod; recognized standalone mods — including the full **Wesley's Moons v7** suite (53 moons, 13 interiors, 5 weathers, 34 enemies &amp; variants, ~700 items &amp; scan nodes, lore screens, and configs), **LGU**, **BCM / BCMER**, **Emergency Dice**, **TooManyEmotes**, **Huntdown**, **Locker**, **Football**, and **LethalLevelLoader** — now activate automatically when installed with zero overhead when absent.
- **No-Code &amp; AI-Friendly Customization**:
  - Bundled `AI_LOCALIZATION_GUIDE.md` (auto-synced to `custom/`) with one-click folder open, per-mod missing-draft export, reload with line-accurate error toast/report, custom `moons` support, `zh-TW/` subfolder support, and automatic discovery of community add-on packs.

### 0.2.1 (2026-12-27)
- Added 35 new localized textures (70 total: 4-page Cruiser manual, intact/destroyed decals, HUD compass &amp; ALERT banner, V81 ColdOpen animations, mineshaft elevator, Company drill/pump, and everyday props), completed `LethalConfig` descriptions for 110+ popular mods, and fixed multi-mod layout/weather compatibility quirks.

### 0.2.0 (2026-12-24)
- Added full Simplified &amp; Traditional Chinese support for **Lategame Upgrades** (aligned `Interactive Terminal API`), **Brutal Company Minus / BCMER**, and **Emergency Dice** (original &amp; Updated), plus `custom/` folder reload, on-demand loading, and a ~33% smaller archive.

### 0.1.0 – 0.1.7
- Initial V81 client-side CN/TW release, offline WenKai subset font (~80% size cut), 35 weathered base textures, `Locker` / `Football` / `TooManyEmotes` / `BetterEmotesV81` / `Huntdown` / `LobbyImprovements` localization, and manager startup / keybind fixes.
