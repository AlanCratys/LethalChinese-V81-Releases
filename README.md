<h1 align="center">LethalChinese</h1>

<p align="center">
  <a href="https://github.com/AlanCratys/LethalChinese-V81-Releases/releases"><img alt="模组版本 0.2.0" src="https://img.shields.io/badge/%E6%A8%A1%E7%BB%84%E7%89%88%E6%9C%AC-0.2.0-E35B18?style=flat-square"></a>
  <a href="https://store.steampowered.com/app/1966720/Lethal_Company/"><img alt="支持游戏版本 V81" src="https://img.shields.io/badge/%E6%B8%B8%E6%88%8F%E7%89%88%E6%9C%AC-V81-E35B18?style=flat-square"></a>
  <a href="https://bepinex.org/"><img alt="运行环境 BepInEx 5" src="https://img.shields.io/badge/%E8%BF%90%E8%A1%8C%E7%8E%AF%E5%A2%83-BepInEx%205-526D82?style=flat-square"></a>
</p>

**致命公司 V81 简繁汉化**　只需自己安装，房主和队友无需同步。菜单、终端、扫描、图鉴和结算都能看中文，终端仍输入 `STORE`、`MOONS`、`ROUTE` 等英文指令。

**简繁切换 · 35 张贴图 · 离线文楷**

## 飞船、路牌与警报贴图

维修手册保留了密排的规格表，工作海报沿用橙红色网点，便签上还能看到西格德的手写签名。

![维修手册、工作小贴士海报与西格德的便签](docs/showcase/print.jpg)

从消防出口到结算印章，中文沿用原来的标牌轮廓和警报配色。这两组展示的是贴图细节，场景中的明暗会随光照变化。

![消防出口、停车和让行路牌、辐射警报、员工徽章与结算印章](docs/showcase/safety.jpg)

35 张贴图固定使用简体。若想保留英文贴图，将 `EnableWeatheredTextures` 设为 `false` 后重启游戏即可。

## 字体与实机界面

默认使用随包附带的霞鹜文楷，首次启动无需下载字体。下图上半部分为内置字体排印样张，下半部分为同一条入场提示的简繁实机对照。

![内置霞鹜文楷简繁字样及 AutoKai 华文楷体实机对照](docs/showcase/type.jpg)

星球名默认保留英文并附中文，方便和队友核对目的地。右侧是按键和星球资料的局部放大。实机截图来自早期版本，`AutoKai` 在这台电脑上选中了华文楷体。

![在飞船中查看 41 Experimentation 的繁体星球资料与简体按键提示](docs/showcase/hud.jpg)

## 安装与切换

1. 在 Gale、r2modman 或 Thunderstore Mod Manager 中安装 **ALAN_TEAM / LethalChinese**。管理器会自动安装 BepInExPack。请停用同一配置档中的其他全局汉化模组。
2. 启动游戏，默认使用简体。在可选的 LethalConfig 中将 `ChineseVariant` 改为 `Traditional` 即可切换繁体。
3. 不使用 LethalConfig 时，退出游戏后编辑 `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`，再启动游戏。

手动安装时，将压缩包中的 `BepInEx` 文件夹合并到配置档根目录，保留 `ALAN_TEAM.LethalChinese.dll` 与同级的 `assets/`。

<details>
<summary><strong>常用配置与自定义字体</strong></summary>

| 分组 | 配置项 | 默认值 | 说明 |
| --- | --- | --- | --- |
| 外观与语言 | `ChineseVariant` | `Simplified` | `Simplified`（简体中文）/ `Traditional`（繁體中文），实时生效 |
| 外观与语言 | `FontFileName` | `WenKaiV81-Regular.ttf` | 默认使用内置精简离线楷体；也可选 `AutoKai`、`SystemDefault` 或自定义字体 |
| 外观与语言 | `MoonNameStyle` | `EnglishFirst` | `EnglishFirst`（如 `41 Experimentation (实验)`）/ `ChineseOnly`（`41 实验`） |
| 贴图与视觉 | `EnableWeatheredTextures` | `true` | 开关 35 张中文贴图（修改后需重启）；关闭则保留原版英文贴图 |
| 第三方兼容 | `EnableModCompat` | `true` | 开关内置第三方模组纯反射兼容层（修改后需重启） |
| 第三方兼容 | `EnableCustomLocales` | `true` | 加载 `BepInEx/config/LethalChinese/custom/` 下的用户自定义词库 JSON，支持在 `LethalConfig` 中一键热重载 |
| 诊断反馈 | `CollectMissing` | `false` | 默认关闭（零开销）；开启后生成 `LethalChinese.missing-report.json` 与可直填补丁模板 `LethalChinese.custom-template.json` |

如需使用自定义中文字体，将 `.ttf` / `.otf` / `.ttc` 放入以下目录并在 `LethalConfig` 中切换即可实时生效：

```text
BepInEx/plugins/ALAN_TEAM-LethalChinese/assets/fonts/
```

</details>

## 模组汉化范围

以下模组均为可选项。只安装汉化即可使用原版游戏的中文界面。安装下列模组后，汉化会自动翻译相应的界面文字。

### 管理器启动与终端提示

默认开启 `ProtectManager`，本次运行期间隐藏并保护共用的 BepInEx 管理对象。无需修改 `BepInEx.cfg`。若其他模组依赖该对象可见，可在 LethalConfig 或 `ALAN_TEAM.LethalChinese.cfg` 中关闭此项并重启，恢复沿用全局设置。

在终端输入 `help` 查指令、`moons` 查航线、`store` 看商店。首页提示会随简繁设置切换。

### 0.2.0 架构升级与新增汉化内容

0.2.0 起采用**单主源 + 繁中差量 + 按需模块化词库**架构：未安装下列大型模组时其词库与动态规则零内存加载；并支持玩家将自制词库放入 `BepInEx/config/LethalChinese/custom/` 后在 `LethalConfig` 中一键热重载。安装包同步瘦身约 33%（贴图与 5,427 字形离线文楷全面优化）。全部内容均为纯显示层渲染，简体和繁体中文均可使用：

| 场景 | 汉化内容 |
| --- | --- |
| 应急骰子（原版 &amp; Updated） | `Theronguard-Emergency_Dice`（1.1.26）与 `slayer6409-Emergency_Dice_Updated`（1.14.2）：完整覆盖 222 个随机效果名称与提示、9 种骰子与扫描副标题、商店说明、幸运女神（Lady Luck）、调试/选效果菜单、`InputUtils` 键位、两版本聊天播报与 200+ 项 `LethalConfig` 配置；短词严格隔离，零污染原版词条 |
| 后期飞船升级与交互终端 | `malco-Lategame_Upgrades`（3.14.3）与 `WhiteSpike-Interactive_Terminal_API`（1.3.3）：完整覆盖 63 项飞船/个人升级、14 种怪物样本、契约与商店道具、11 项键位、`LGU_InfoStrings` 详情页与 603 项 `LethalConfig` 配置说明；按东亚宽度对齐重绘交互终端方框，保留全部英文指令 |
| 随机事件（BCM / BCMER） | `DrinkableWater-Brutal_Company_Minus`（0.13.22）与 `SoftDiamond-BrutalCompanyMinusExtraReborn`（2.3.0）：完整覆盖 231 个独立事件共 908 条描述、`EventGUI` 面板（自动中文字体回退并保护键帽 `K`）、血月/面具掉落隐藏提示、自定义实体（手持地雷/机枪/自爆囤积虫/胡桃杀手/反制弹簧头）与终端/聊天播报 |

### 0.1.6 新增汉化内容

断线提示会区分房主关闭房间和服务器关闭两种情况。以下内容已随 0.1.6 发布，简体和繁体中文均可使用。

| 场景 | 汉化内容 |
| --- | --- |
| 猎杀与员工任务 | `Huntdown` 的 38 种任务、进度、奖励和终端查询（输入 `target`），以及 `EmployeeAssignmentsRevived` 的任务指派、扫描标签、HUD 和结算提示 |
| 动作与舞蹈 | `TooManyEmotes` 和 `BetterEmotesV81` 共新增 353 条轮盘译文，涵盖动作名、分类、收藏与翻页提示，保留颜色、收藏星号和快捷键。`TooManyEmotes` 商店和购买回执同时显示中文名与英文原名，另有价格、余额及已购买提示 |
| 腰包与快捷栏 | `BagConfig` 的「清空腰包」和装入失败原因，以及 `HotbarPlus` 的购买价格、余额和格数上限 |
| 观战、联机与扫描 | 补充 `AdvancedSpectator`、`StayLobby`、`PlanetLootScan`、`SkinwalkersCompat` 和 `AntiCheat` 的界面提示或设置说明 |
| 舷窗与体力 | 补充 `ShipWindows` 的舷窗、窗板设置和 `BetterStamina` 的体力与移动倍率说明 |

> **V81 兼容提醒**　`EmployeeAssignmentsRevived` 2.0.1 可能无法判定废料回收任务完成。关闭汉化后也能复现。房主可暂时从任务白名单中移除 `collect_scrap`，并同步移除对应权重。

### 其他已支持模组

- **界面与终端**：`LethalConfig`（含取色器与常用配置说明）、`TerminalFormatter`（CJK 东亚列宽对齐）、`LethalCompany_InputUtils`、`GeneralImprovements`、`OpenBodyCams`、`MoreCompany`、`LobbyImprovements`、`Coroner`（自动启用中文并补齐 25 条死因标签）、`Hitmarker`、`TooManyEmotes`、`LCBetterSaves`、`QuickSell` 等。
- **怪物扩展**：`Locker`（储物柜：生物图鉴、扫描名与全部配置项）、`Football`（足球：生物图鉴、扫描名、全部 14 组西蒙说提示、玩具火车与全部配置项）。

<details>
<summary><strong>漏翻反馈与常见问题</strong></summary>

- **提交漏翻报告**：在 `[Diagnostics]` 开启 `CollectMissing = true`，进游戏触发未汉化界面后，将生成的 `BepInEx/config/LethalChinese.missing-report.json`（已自动过滤玩家昵称、聊天、输入框、敏感词与预制体占位符）附到 [GitHub Issues](https://github.com/AlanCratys/LethalChinese-V81-Releases/issues) 即可。维护者可通过 `python scripts/collect_missing.py --report <文件路径>` 直接审校合入。
- **字体回退与排查**：已有旧配置档若想改用内置离线字体，可将 `FontFileName` 设为 `WenKaiV81-Regular.ttf`（旧值 `LXGWWenKai-Regular.ttf` 也会自动兼容）；如遇个别环境缺字，可先切换 `SystemDefault` 排查，并在仅启用 `BepInExPack` + `LethalChinese` 的配置档复现。

</details>

## 灵感来源与致谢 / Inspiration & Credits

[GitHub 项目主页](https://github.com/AlanCratys/LethalChinese-V81-Releases) · [反馈问题](https://github.com/AlanCratys/LethalChinese-V81-Releases/issues) · [许可证](https://github.com/AlanCratys/LethalChinese-V81-Releases/blob/main/LICENSE)

- 感谢 **Auuueser** 与 [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) 提供贴图、字幕、译文及相关程序实现（MIT）。归属与修改范围见 NOTICE.md 和 PROVENANCE.md。
- 感谢 [Lategame Upgrades](https://github.com/Malcolm-Q/LC-LateGameUpgrades)（Malcolm / `malco`，MIT）、[Interactive Terminal API](https://github.com/WhiteSpike/InteractiveTerminalAPI)（WhiteSpike）、[Brutal Company Minus](https://github.com/Sylkadi/BrutalCompanyMinus)（Sylkadi / DrinkableWater）、[BrutalCompanyMinusExtraReborn](https://github.com/TheSoftDiamond/BrutalCompanyMinusExtraReborn)（TheSoftDiamond）以及 [Emergency Dice](https://github.com/Theronguard/EmergencyDice)（Theronguard）与 [Emergency Dice Updated](https://github.com/slayer6409/Emergency-Dice-Updated)（slayer6409）等上游社区模组作者；本汉化仅针对其公开英文界面文本提供纯显示层翻译，未包含任何上游代码或资源。
- 感谢 [霞鹜文楷（LXGW WenKai）](https://github.com/lxgw/LxgwWenKai) 项目提供开源字体（SIL OFL 1.1，随包保留完整许可）。
- 原创程序采用 **GPL-3.0-only** 许可（见 `LICENSE`），版权边界详见 `NOTICE.md`。
- **AI 辅助开发声明**：`ALAN_TEAM` 使用 AI 辅助编写代码、文档、图标与离线测试。

<details>
<summary><strong>繁體中文（台灣 / 香港）</strong></summary>

## 核心特色

面向 **致命公司（Lethal Company）V81** 的純用戶端中文化模組。僅於顯示層翻譯介面、HUD、終端與常用模組文字，**不修改遊戲資料層**，房主與隊友無須安裝，終端保留原版英文指令。

**0.2.0 大版本升級**　重構為單主源 + 繁中差量與按需模組詞庫架構（未裝大型模組零佔用），新增玩家外置詞庫目錄 `BepInEx/config/LethalChinese/custom/` 與 `LethalConfig` 一鍵熱重載；完整新增 **Lategame Upgrades（後期飛船升級，含交互終端框線對齊）**、**隨機事件（Brutal Company Minus / BCMER）** 與 **應急骰子（Emergency Dice 原版與 Updated）** 純顯示層簡繁漢化；同步壓縮 35 張貼圖與精簡版霞鶩文楷，安裝包體積直降約 33%。

**0.1.7**　修正透過模組管理器啟動後選單仍為英文的問題。更新後請重新啟動遊戲。終端機首頁新增常用指令提示。

**0.1.6 新增漢化內容**　斷線提示會區分房主關閉房間與伺服器關閉。「清空腰包」會顯示你設定的按鍵。`Huntdown` 的 38 種任務及 `EmployeeAssignmentsRevived` 的任務目標、進度與獎勵均有中文提示。

`TooManyEmotes` 與 `BetterEmotesV81` 共新增 353 條輪盤譯文，保留顏色、收藏星號與快捷鍵。`TooManyEmotes` 商店和購買收據會並列顯示中文動作名稱與英文原名，購買時仍輸入英文原名。

預設使用內建霞鶩文楷。介面可即時切換簡繁，35 張貼圖固定使用簡體，可在設定中關閉。

## 安裝與切換

1. 安裝 **BepInExPack** 與 **ALAN_TEAM / LethalChinese**，並停用其他全局中文化模組。
2. 啟動後可在 **LethalConfig**（可選）將 `ChineseVariant` 切換為 `Traditional`，或編輯 `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`。
3. 終端繼續輸入 `STORE`、`MOONS`、`ROUTE` 等英文指令。

## 致謝與授權

- 感謝 **Auuueser** 與 [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) 提供貼圖、字幕、譯文與相關程式實作（MIT）。字型採用霞鶩文楷（SIL OFL 1.1）。
- 原創程式碼採用 **GPL-3.0-only** 授權（見 `LICENSE` 與 `NOTICE.md`）；`ALAN_TEAM` 使用 AI 輔助編寫程式碼、文件、圖示與離線測試。

</details>

<details>
<summary><strong>English</strong></summary>

## Overview

Client-side Simplified and Traditional Chinese localization for **Lethal Company V81**. Translates menus, HUD, key prompts, terminal info, and popular mods at render time without modifying gameplay data or breaking English terminal commands. Hosts and other players do not need to install it.

**New in 0.2.0** · Major architecture & size upgrade: single-master `zh-CN` + delta `zh-TW` overlay, on-demand modular mod packs (zero memory overhead when unused), indexed regex routing & two-generation caching, and external `BepInEx/config/LethalChinese/custom/` hot-reload with a one-click reload button in `LethalConfig`. Added full display-layer Chinese support for **Lategame Upgrades** (with CJK-aligned `Interactive Terminal API` box rendering), **Brutal Company Minus / BCMER**, and **Emergency Dice** (original & Updated). Re-optimized textures and the bundled WenKai V81 subset cut package size by ~33%.

**New in 0.1.6** · Disconnect messages distinguish a lobby closed by the host from a server shutdown. Empty Bag shows your assigned key. Chinese objective, progress and reward text covers all 38 `Huntdown` mission types and tasks in `EmployeeAssignmentsRevived`.

The `TooManyEmotes` and `BetterEmotesV81` wheels now have 353 Chinese text entries and retain colors, favorite stars and shortcuts. The `TooManyEmotes` shop and receipts display both names so you can order by typing the English name.

The bundled LXGW WenKai font works offline. Switch interface text between Simplified and Traditional Chinese at any time. The 35 optional textures use Simplified Chinese only.

## Installation

1. Install **BepInExPack** and **ALAN_TEAM / LethalChinese** on the client; disable other global Chinese localization mods in the same profile.
2. Adjust settings in **LethalConfig** (optional) or edit `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`.
3. Keep typing English terminal commands (`STORE`, `MOONS`, `ROUTE`, `BESTIARY`, etc.).

## Credits, License & AI Disclosure

- Thanks to **Auuueser** and [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) for artwork, subtitles, translations and related code (MIT). See NOTICE.md. Font credits: LXGW WenKai (SIL OFL 1.1).
- Original code by `ALAN_TEAM` is licensed under **GPL-3.0-only** (`LICENSE`, `NOTICE.md`).
- **AI disclosure:** `ALAN_TEAM` used AI assistance for coding, documentation, icon design, and offline testing.

</details>

[完整对应源码与构建说明 · Corresponding source and build files · v0.2.0](https://github.com/AlanCratys/LethalChinese-V81-Releases/tree/v0.2.0)
