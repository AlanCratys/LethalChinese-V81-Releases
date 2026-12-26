<h1 align="center">LethalChinese</h1>

<p align="center">
  <a href="https://github.com/AlanCratys/LethalChinese-V81-Releases/releases"><img alt="模组版本 0.2.1" src="https://img.shields.io/badge/%E6%A8%A1%E7%BB%84%E7%89%88%E6%9C%AC-0.2.1-E35B18?style=flat-square"></a>
  <a href="https://store.steampowered.com/app/1966720/Lethal_Company/"><img alt="支持游戏版本 V81" src="https://img.shields.io/badge/%E6%B8%B8%E6%88%8F%E7%89%88%E6%9C%AC-V81-E35B18?style=flat-square"></a>
  <a href="https://bepinex.org/"><img alt="运行环境 BepInEx 5" src="https://img.shields.io/badge/%E8%BF%90%E8%A1%8C%E7%8E%AF%E5%A2%83-BepInEx%205-526D82?style=flat-square"></a>
</p>

**致命公司 V81 简繁汉化**　只需自己安装，房主和队友无需同步。菜单、终端、扫描、图鉴、结算与常用模组设置都能看中文，终端仍输入 `STORE`、`MOONS`、`ROUTE` 等英文指令。

**简繁切换 · 70 处中文贴图 · 离线文楷 · 百余款模组配置**

## 飞船、路牌与警报贴图

维修手册保留了密排的规格表，工作海报沿用橙红色网点，便签上还能看到西格德的手写签名。

![维修手册、工作小贴士海报与西格德的便签](docs/showcase/print.jpg)

从消防出口到结算印章，中文沿用原来的标牌轮廓和警报配色。这两组展示的是贴图细节，场景中的明暗会随光照变化。

![消防出口、停车和让行路牌、辐射警报、员工徽章与结算印章](docs/showcase/safety.jpg)

共 70 处游戏贴图（86 份贴图与局部贴片文件，涵盖飞船/路牌/墙面警示贴、HUD 罗盘与警报横幅、公司巡航车 4 页维修手册与双状态车身、V81 开场过场缺氧警告动画及字卡、矿井电梯面板、公司大楼巨型钻机与抽水泵、咖啡杯/药瓶/震爆弹/吹风机/电池/生日气球与横幅/纸箱/微波炉/电视/卫浴道具等）固定使用简体。若想保留英文贴图，将 `EnableWeatheredTextures` 设为 `false` 后重启游戏即可。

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
| 外观与语言 | `FontFileName` | `WenKaiV81-Regular.ttf` | 默认使用内置离线文楷；也可选 `AutoKai`、`SystemDefault` 或自定义字体 |
| 外观与语言 | `MoonNameStyle` | `EnglishFirst` | `EnglishFirst`（如 `41 Experimentation (实验)`）/ `ChineseOnly`（`41 实验`） |
| 贴图与视觉 | `EnableWeatheredTextures` | `true` | 开关全部 70 处中文贴图（修改后需重启）；关闭则保留原版英文贴图 |
| 第三方兼容 | `EnableModCompat` | `true` | 开关基础模组界面兼容（修改后需重启） |
| 第三方兼容 | `EnableModpackCompat` | `false` | 默认关闭，仅加载原版与纯净基础向（PURE）内容；开启后加载大型整合包与扩展玩法模组汉化（实时生效） |
| 第三方兼容 | `EnableCustomLocales` | `true` | 加载 `BepInEx/config/LethalChinese/custom/` 下的自定义词库文件，可在 `LethalConfig` 中一键立即刷新 |
| 诊断反馈 | `CollectMissing` | `false` | 默认关闭（零开销）；开启后生成漏翻报告与可直接填写的补丁模板 |

如需使用自定义中文字体，将 `.ttf` / `.otf` / `.ttc` 放入以下目录并在 `LethalConfig` 中切换即可实时生效：

```text
BepInEx/plugins/ALAN_TEAM-LethalChinese/assets/fonts/
```

</details>

## 模组汉化范围

以下模组均为可选项。只安装汉化即可使用原版游戏的中文界面。安装下列模组后，汉化会自动翻译相应的界面与设置文字。

### 管理器启动与终端提示

默认开启 `ProtectManager`，本次运行期间隐藏并保护共用的 BepInEx 管理对象。无需修改 `BepInEx.cfg`。若其他模组依赖该对象可见，可在 LethalConfig 或 `ALAN_TEAM.LethalChinese.cfg` 中关闭此项并重启，恢复沿用全局设置。

在终端输入 `help` 查指令、`moons` 查航线、`store` 看商店。首页提示会随简繁设置切换。

### 0.2.1 与 0.2.0 新增汉化内容

0.2 系列大幅缩小了安装包体积，未安装对应大型模组时不会额外占用内存，进游戏和切界面更顺手。你还可以把自己的中文词库放到 `BepInEx/config/LethalChinese/custom/`，在 `LethalConfig` 里点一下就能立刻刷新生效。以下内容均支持简体与繁体中文，保留全部英文终端指令，不影响多人联机：

| 场景 | 汉化内容 |
| --- | --- |
| 巡航车、罗盘、场景道具与开场贴图 | 0.2.1 新增 35 处游戏贴图汉化（总计 70 处 / 86 份贴图文件）：**公司巡航车 4 页维修手册**与**完好/烧毁双状态车身涂装及机舱警示贴**、HUD **「北/东/南/西」中文罗盘**与**「警报！」大字横幅**、V81 开场过场（`ColdOpen1/2`）**6 帧缺氧警告故障动画**与字卡/十月猫咪日历，以及**设施警示贴、储物箱贴纸、矿井电梯「启动」面板、公司大楼巨型钻机与抽水泵、咖啡杯（头号马克杯/早安！）、随机药瓶（含手写纸条）、震爆弹罐身军规喷字、吹风机挡位、电池、生日横幅与气球、瓦楞纸箱、电视边框、微波炉后盖铭牌与庄园卫浴日用品** |
| 模组配置与自研模组覆盖 | 补全 110+ 款常用模组在 `LethalConfig` 中的选项名与详细中文说明（涵盖 `GeneralImprovements`、`LethalSponge`、`ImmersiveVisor`、`OpenBodyCams`、`MattyFixes`、`CullFactory`、`CruiserImproved`、`GoodItemScan`、`ButteryFixes`、`DawnLib` 等），并完整覆盖 `ALAN_TEAM` 系列模组（`AntiCheat`、`AdvancedSpectator`、`LethalGifts`、`HostRandomSize`、`RealisticMasked`、`StayLobby`、`PlanetLootScan`、`SkinwalkersCompat`、`BetterEmotesV81` 等）的配置与提示；未安装 `LethalConfig` 时不占内存 |
| 应急骰子（原版 &amp; Updated） | `Emergency_Dice` 与 `Emergency_Dice_Updated`：覆盖全部 222 个随机效果名称与提示、9 种骰子与扫描说明、商店介绍、幸运女神（Lady Luck）、调试/选效果菜单、按键名、两版本掷骰聊天播报与全部设置说明 |
| 后期飞船升级与交互终端 | `Lategame_Upgrades` 与 `Interactive_Terminal_API`：覆盖 63 项飞船与个人升级、14 种怪物样本、契约与商店道具、按键说明、终端详情页与全部设置项；交互终端方框自动对齐，所有英文指令照常输入 |
| 随机事件（BCM / BCMER） | `Brutal_Company_Minus` 与 `BrutalCompanyMinusExtraReborn`：覆盖 231 个独立事件共 908 条描述、事件面板（自动显示中文并保留按键提示）、血月与面具掉落提示、自定义实体（手持地雷/手持机枪/自爆囤积虫/胡桃杀手/反制弹簧头）与终端/聊天播报 |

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

- **界面与终端**：`LethalConfig`（含取色器与常用配置说明）、`TerminalFormatter`（终端列表对齐）、`LethalCompany_InputUtils`、`GeneralImprovements`、`OpenBodyCams`、`MoreCompany`、`LobbyImprovements`、`Coroner`（自动启用中文并补齐 25 条死因标签）、`Hitmarker`、`TooManyEmotes`、`LCBetterSaves`、`QuickSell` 等。
- **怪物扩展**：`Locker`（储物柜：生物图鉴、扫描名与全部配置项）、`Football`（足球：生物图鉴、扫描名、全部 14 组西蒙说提示、玩具火车与全部配置项）。

<details>
<summary><strong>漏翻反馈与常见问题</strong></summary>

- **提交漏翻报告**：在 `[Diagnostics]` 开启 `CollectMissing = true`，进游戏触发未汉化界面后，将生成的 `BepInEx/config/LethalChinese.missing-report.json`（已自动过滤玩家昵称、聊天、输入框与隐私信息）附到 [GitHub Issues](https://github.com/AlanCratys/LethalChinese-V81-Releases/issues) 即可。
- **字体回退与排查**：已有旧配置档若想改用内置离线字体，可将 `FontFileName` 设为 `WenKaiV81-Regular.ttf`（旧值 `LXGWWenKai-Regular.ttf` 也会自动兼容）；如遇个别环境缺字，可先切换 `SystemDefault` 排查，并在仅启用 `BepInExPack` + `LethalChinese` 的配置档复现。

</details>

## 灵感来源与致谢 / Inspiration & Credits

[GitHub 项目主页](https://github.com/AlanCratys/LethalChinese-V81-Releases) · [反馈问题](https://github.com/AlanCratys/LethalChinese-V81-Releases/issues) · [许可证](https://github.com/AlanCratys/LethalChinese-V81-Releases/blob/main/LICENSE)

- 感谢 **Auuueser** 与 [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) 提供贴图、字幕、译文及相关程序实现（MIT）。归属与修改范围见 NOTICE.md 和 PROVENANCE.md。
- 感谢 [Lategame Upgrades](https://github.com/Malcolm-Q/LC-LateGameUpgrades)（Malcolm / `malco`，MIT）、[Interactive Terminal API](https://github.com/WhiteSpike/InteractiveTerminalAPI)（WhiteSpike）、[Brutal Company Minus](https://github.com/Sylkadi/BrutalCompanyMinus)（Sylkadi / DrinkableWater）、[BrutalCompanyMinusExtraReborn](https://github.com/TheSoftDiamond/BrutalCompanyMinusExtraReborn)（TheSoftDiamond）以及 [Emergency Dice](https://github.com/Theronguard/EmergencyDice)（Theronguard）与 [Emergency Dice Updated](https://github.com/slayer6409/Emergency-Dice-Updated)（slayer6409）等上游社区模组作者；本汉化仅针对其公开英文界面与配置文本提供翻译，未包含任何上游代码或资源。
- 感谢 [霞鹜文楷（LXGW WenKai）](https://github.com/lxgw/LxgwWenKai) 项目提供开源字体（SIL OFL 1.1，随包保留完整许可）。
- 原创程序采用 **GPL-3.0-only** 许可（见 `LICENSE`），版权边界详见 `NOTICE.md`。
- **AI 辅助开发声明**：`ALAN_TEAM` 使用 AI 辅助编写代码、文档、图标与离线测试。

<details>
<summary><strong>繁體中文（台灣 / 香港）</strong></summary>

## 核心特色

面向 **致命公司（Lethal Company）V81** 的純用戶端中文化模組。只翻譯顯示文字，不改動遊戲資料與多人同步，房主與隊友無須安裝，終端機保留原版英文指令。

**0.2.1 &amp; 0.2.0 更新重點**　新增 35 處中文貼圖（總計 70 處 / 86 份貼圖檔），涵蓋公司巡航車 4 頁維修手冊、完好／燒毀雙狀態車身與警示貼、HUD 中文「北/東/南/西」羅盤與「警報！」橫幅、V81 開場過場 6 幀缺氧警告動畫及字卡，以及設施警示貼、儲物箱貼紙、礦井電梯面板、公司大樓巨型鑽機與抽水泵、咖啡杯、隨機藥瓶、震爆彈、吹風機、電池、生日橫幅與氣球、紙箱、微波爐銘牌與莊園衛浴用品；補齊 110+ 款常用模組（含多行詳細說明與分組標題）與 `ALAN_TEAM` 系列模組於 `LethalConfig` 中的設定說明（未安裝 `LethalConfig` 時不佔記憶體）；完整新增 **後期飛船升級（Lategame Upgrades，含交互終端機框線對齊）**、**隨機事件（Brutal Company Minus / BCMER）** 與 **應急骰子（Emergency Dice 原版與 Updated）** 的簡繁中文化；支援在 `BepInEx/config/LethalChinese/custom/` 放入自訂詞庫並在 `LethalConfig` 一鍵立即刷新；同步縮小安裝包體積，載入與切換介面更流暢。

**0.1.7**　修正透過模組管理器啟動後選單仍為英文的問題。更新後請重新啟動遊戲。終端機首頁新增常用指令提示。

**0.1.6 新增漢化內容**　斷線提示會區分房主關閉房間與伺服器關閉。「清空腰包」會顯示你設定的按鍵。`Huntdown` 的 38 種任務及 `EmployeeAssignmentsRevived` 的任務目標、進度與獎勵均有中文提示。

`TooManyEmotes` 與 `BetterEmotesV81` 共新增 353 條輪盤譯文，保留顏色、收藏星號與快捷鍵。`TooManyEmotes` 商店和購買收據會並列顯示中文動作名稱與英文原名，購買時仍輸入英文原名。

預設使用內建霞鶩文楷。介面可即時切換簡繁，70 處貼圖固定使用簡體，可在設定中關閉。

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

Client-side Simplified and Traditional Chinese localization for **Lethal Company V81**. Translates menus, HUD, key prompts, terminal info, and popular mod configs without modifying gameplay data or breaking English terminal commands. Hosts and other players do not need to install it.

**New in 0.2.1 &amp; 0.2.0** · Added 35 new localized textures (70 total across 86 texture/patch files) covering all 4 pages of the **Company Cruiser Service Manual**, intact &amp; destroyed **Company Cruiser** body decals and caution stickers, the HUD **Compass (北/东/南/西)** and **ALERT!** banner, V81 `ColdOpen1/2` **6-frame O2 Critical warning animation**, story cards and October calendar, plus facility warning/container stickers, mineshaft elevator panels, Company Building drill &amp; pump markings, coffee mugs, pill bottle notes, stun grenade markings, hairdryer switches, battery, birthday banners/balloons, cardboard boxes, television bezel, microwave nameplate, and manor bathroom props. Added complete Chinese titles and multi-line descriptions for 110+ popular mods and the `ALAN_TEAM` mod suite inside `LethalConfig` (loaded only when `LethalConfig` is installed), plus full Simplified &amp; Traditional Chinese support for **Lategame Upgrades** (with aligned `Interactive Terminal API` menus), **Brutal Company Minus / BCMER**, and **Emergency Dice** (original &amp; Updated). Supports player-supplied custom translation files in `BepInEx/config/LethalChinese/custom/` with a one-click reload button in `LethalConfig`.

**New in 0.1.6** · Disconnect messages distinguish a lobby closed by the host from a server shutdown. Empty Bag shows your assigned key. Chinese objective, progress and reward text covers all 38 `Huntdown` mission types and tasks in `EmployeeAssignmentsRevived`.

The `TooManyEmotes` and `BetterEmotesV81` wheels now have 353 Chinese text entries and retain colors, favorite stars and shortcuts. The `TooManyEmotes` shop and receipts display both names so you can order by typing the English name.

The bundled LXGW WenKai font works offline. Switch interface text between Simplified and Traditional Chinese at any time. The 70 optional textures use Simplified Chinese only.

## Installation

1. Install **BepInExPack** and **ALAN_TEAM / LethalChinese** on the client; disable other global Chinese localization mods in the same profile.
2. Adjust settings in **LethalConfig** (optional) or edit `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`.
3. Keep typing English terminal commands (`STORE`, `MOONS`, `ROUTE`, `BESTIARY`, etc.).

## Credits, License & AI Disclosure

- Thanks to **Auuueser** and [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) for artwork, subtitles, translations and related code (MIT). See NOTICE.md. Font credits: LXGW WenKai (SIL OFL 1.1).
- Original code by `ALAN_TEAM` is licensed under **GPL-3.0-only** (`LICENSE`, `NOTICE.md`).
- **AI disclosure:** `ALAN_TEAM` used AI assistance for coding, documentation, icon design, and offline testing.

</details>

[完整对应源码与构建说明 · Corresponding source and build files · v0.2.1](https://github.com/AlanCratys/LethalChinese-V81-Releases/tree/v0.2.1)
