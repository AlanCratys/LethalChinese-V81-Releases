<h1 align="center">LethalChinese</h1>

<p align="center">
  <a href="https://github.com/AlanCratys/LethalChinese-V81-Releases/releases"><img alt="模组版本 0.2.2" src="https://img.shields.io/badge/%E6%A8%A1%E7%BB%84%E7%89%88%E6%9C%AC-0.2.2-E35B18?style=flat-square"></a>
  <a href="https://store.steampowered.com/app/1966720/Lethal_Company/"><img alt="支持游戏版本 V81" src="https://img.shields.io/badge/%E6%B8%B8%E6%88%8F%E7%89%88%E6%9C%AC-V81-E35B18?style=flat-square"></a>
  <a href="https://bepinex.org/"><img alt="运行环境 BepInEx 5" src="https://img.shields.io/badge/%E8%BF%90%E8%A1%8C%E7%8E%AF%E5%A2%83-BepInEx%205-526D82?style=flat-square"></a>
</p>

**《致命公司》V81 纯客户端简繁汉化** —— **只需自己安装，房主和队友完全不用装！** 不改游戏数值、不碰联机同步，菜单、终端、扫描、图鉴、结算、**70 处中文贴图**以及**百余款热门模组与卫斯理星球包**都能直接看中文；内置精简离线字体，全包仅约 **7.9 MB**，下载即玩。

**纯客户端免同步 · 简繁实时切换 · 终端中文/首字母 · 70 处分大类贴图 · 按需零负担 · 小白/AI 友好扩展**

---

## 0.2.2 四大核心升级（一看就懂）

这次更新不只补了一大批新内容，更把老版本攒下来的细节毛病、操作顺手度和扩展门槛一次理顺：

1. **老毛病一次清干净，简繁和排版更扎实**
   - 彻底清理了繁体中文里的错别字、异体回退和简繁混排问题，顺手修好了开机自检框末行文字压边框、启动按钮悬停字太长、以及 `LethalConfig` 设置下拉框在中文下变空白的显示瑕疵。
   - 内置词库逐条消除了跨文件译文冲突，在游戏里切换繁简体或刷新词库时，当前屏幕、终端和生物图鉴会直接实时跟着刷新。
2. **人机交互全面升级，日常操作顺手很多**
   - **电脑终端能直接打中文和拼音首字母了**：保留全部原版与模组英文指令的同时，买东西、去星球、查图鉴都可以直接敲中文或首字母（如 `商店`/`sd`、`铲子 2`/`两把铲子`/`cz 2`、`泰坦`/`tt`、`确认`/`qr`），再也不用频繁切输入法。
   - **设置页大幅精简不再刷屏**：整理成 `01 基础`、`02 贴图`、`03 自定义与调试` 3 个日常分组，打开默认只展开常用基础项，底层调试项藏在按需展开区，收起也不会丢掉你的手调设置。
   - **70 处贴图拆成 4 大类独立开关**：总开关之外，可以按**巡航车**、**物品道具**、**飞船与场景**、**界面与过场**分别挑着开，想保留原版罗盘或原版过场随手一关就行。
3. **真正模块化按需生效，卫斯理星球包全套开箱即用**
   - 所有热门大模组拆成独立词库——装了**卫斯理星球包 v7（53 颗星球、13 套室内图、5 种天气、34 种怪、约 700 件道具）**、**后期飞船升级（LGU）**、**随机事件（BCM / BCMER）**、**应急骰子**、**TooManyEmotes**、**Locker / Football** 等，**进游戏自动识别生效，不用专门翻总开关**；没装的时候连文件都不会读，零内存占用。
4. **不懂代码也能自己补汉化，喂给 AI 就能自动出词库**
   - 随包自带一份写给普通玩家和 AI 的无源码指南 [`AI_LOCALIZATION_GUIDE.md`](https://github.com/AlanCratys/LethalChinese-V81-Releases/blob/v0.2.2/AI_LOCALIZATION_GUIDE.md)（首次启动自动复制进 `custom/` 文件夹）。
   - 遇到冷门新模组，在设置里一键开启漏翻收集并**按真实模组名导出漏翻草稿**，把草稿和指南直接发给任意 AI 就能生成规范翻译，丢进 `custom/` 文件夹点一下重载马上生效；写错格式还会直接弹窗告诉你错在哪个文件第几行，同时也支持直接安装社区作者做的独立汉化扩展包。

---

## 精简设置与中文终端实机展示

![精简三分组折叠设置、中文与首字母终端及卫斯理星球实机效果](docs/showcase/terminal_ux.jpg)

终端完整保留 `help`、`moons`、`store`、`route`、`buy` 等全部原版和第三方模组英文指令（已注册的英文指令永远优先放行），同时默认支持**简/繁中文**与**拼音首字母**输入（可在 `[01 基础]` 随时单独开关，实时生效）：

| 想做什么 | 直接打中文 | 打拼音首字母 |
| --- | --- | --- |
| 打开常用菜单 | `商店`、`星球`、`帮助`、`生物图鉴`、`仓库`、`日志`、`扫描`、`查看监控`、`卖货`、`确认`、`取消` | `sd`、`xq`、`bz`、`tj`、`ck`、`rz`、`sm`、`jk`、`qr`、`qx` |
| 买装备 / 载具（支持数量） | `铲子 2`、`两把铲子`、`买强光手电 3`、`巡航车`、`传送器` | `cz 2`、`qgsd 3`、`xhc` |
| 飞往星球（支持模组星球） | `泰坦`、`去 68`、`去 Titan`、`去 44-Galetry`、`公司` | `tt`、`qj`、`gs`、`qw 8` |
| 查图鉴 / 切监控 / 发信号 | `详情 小黑`、`小黑 info`、`切换 玩家名`、`传输 快回船` | `xx tht`、`qh 玩家名`、`cs 快回船` |

---

## 70 处中文贴图与视觉展示

共涵盖 **70 处**游戏贴图（86 份贴图与局部贴片文件，固定使用简体），在 `[02 贴图 / Textures]` 里可一键总关，也能按 **巡航车 / 物品道具 / 飞船与场景 / 界面与过场** 4 大类分别开关（修改后重启生效）。

### 巡航车、HUD 中文罗盘与 V81 开场过场

包含公司巡航车 4 页完整维修手册、完好与烧毁双状态车身涂装、HUD「北/东/南/西」中文罗盘与「警报！」横幅，以及 V81 开场过场 6 帧缺氧故障警告动画。

![公司巡航车 4 页维修手册、车身实机涂装、HUD 中文罗盘、警报横幅与 V81 开场缺氧动画](docs/showcase/cruiser_hud.jpg)

### 日常道具、派对装饰与设施贴图

覆盖十月猫咪日历、圆柱电池、瓦楞储物箱、随机药瓶与手写条、生日横幅与气球、早安/头号员工马克杯、震爆弹喷字、吹风机挡位、电视/微波炉铭牌，以及设施警示贴、矿井电梯面板与公司大楼钻机/抽水泵。

![十月日历、电池、纸箱、药瓶、生日派对、马克杯与设施抽水泵、微波炉、震爆弹贴图](docs/showcase/props_items.jpg)

### 飞船手册、海报与安全标牌

维修手册保留密排规格表，工作海报沿用橙红色网点，便签保留西格德的手写签名；消防出口、路牌、辐射警报、员工徽章与结算印章都沿用原版轮廓与警报配色（游戏内明暗会随场景光照自然变化）。

![维修手册、工作小贴士海报与西格德的便签](docs/showcase/print.jpg)

![消防出口、停车和让行路牌、辐射警报、员工徽章与结算印章](docs/showcase/safety.jpg)

---

## 离线字体与飞船实机视野

默认内置开源精简版**霞鹜文楷**（5,037 常用简繁汉字，无需联网免下载，生僻字自动回退系统字体）；也可以在设置中在线切 `AutoKai` 获取完整版霞鹜文楷，或把自定义 `.ttf` / `.otf` / `.ttc` 放到 `BepInEx/config/LethalChinese/fonts/` 文件夹里随时切换（更新汉化本体不会被覆盖）。

![内置霞鹜文楷简繁字样及 AutoKai 华文楷体实机对照](docs/showcase/type.jpg)

星球名默认「英文 + 中文」并排显示，方便跟装原版的朋友核对目的地，也可以在设置里实时切换成纯中文。

![在飞船中查看 41 Experimentation 的繁体星球资料与简体按键提示](docs/showcase/hud.jpg)

---

## 安装与精简设置指南

1. 在 **Gale**、**r2modman** 或 **Thunderstore Mod Manager** 中搜索并安装 **ALAN_TEAM / LethalChinese**（管理器会自动装好 `BepInExPack`）。请停用同一配置档里的其他全局汉化模组，避免互相抢文字。
2. 直接进游戏默认就是简体中文；如果装了可选的 **LethalConfig**，随时可以在主菜单或局内实时切繁体、换字体、开关终端中文指令。
3. 没装 `LethalConfig` 时，退出游戏后用记事本打开 `BepInEx/config/ALAN_TEAM.LethalChinese.cfg` 修改再进游戏即可。手动安装请把压缩包里的 `BepInEx` 文件夹合并到配置档根目录。

<details>
<summary><strong>点击查看精简配置项说明（3 组日常配置 + 按需展开调试区）</strong></summary>

| 分组 | 配置项 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `01 基础` | `ChineseVariant` | `Simplified` | `Simplified`（简体中文）/ `Traditional`（繁體中文），实时生效 |
| `01 基础` | `FontFileName` | `WenKaiV81-Regular.ttf` | 内置离线精简文楷；可选 `AutoKai`、`SystemDefault` 或自定义字体，实时生效 |
| `01 基础` | `MoonNameStyle` | `EnglishFirst` | `EnglishFirst`（`41 Experimentation (实验)`）/ `ChineseOnly`（`41 实验`），实时生效 |
| `01 基础` | `EnableChineseTerminalCommands` | `true` | 终端支持简繁中文指令（原版英文始终保留，实时生效） |
| `01 基础` | `EnablePinyinInitialsCommands` | `true` | 终端支持拼音首字母指令（自动避让英文指令，实时生效） |
| `01 基础` | `EnableModpackCompat` | `false` | 精准识别的热门单模组（卫斯理/LGU/随机事件/应急骰子等）安装即自动生效；使用大量杂项大整合包时可打开此项补充通用扩展词库，实时生效 |
| `02 贴图`（默认折叠） | `EnableWeatheredTextures` | `true` | 70 处中文贴图总开关（重启生效）；关闭并点应用后 4 项子开关自动灰显 |
| `02 贴图`（默认折叠） | `EnableCruiserTextures` / `EnableItemPropTextures` / `EnableShipAndSignTextures` / `EnableHudAndCutsceneTextures` | `true` | 按**大型载具（巡航车）**、**物品道具**、**飞船与场景**、**界面与过场** 4 大类分别开关（重启生效） |
| `03 自定义与调试`（默认折叠） | `EnableCustomLocales` / `ReloadCustomLocalesKey` | `true` / 留空 | 加载 `custom/` 与社区扩展包；内置一键打开目录、导出漏翻草稿与重载按钮（实时生效） |
| `03 自定义与调试`（默认折叠） | `CollectMissing` + 导出按钮 | `false` | 开启漏翻收集并按真实模组名导出到 `custom/_drafts/`（实时生效） |
| `03 自定义与调试`（默认折叠） | `EnableAdvancedDebugConfig` | `false` | 需要底层兼容、排版微调或性能记录时再开启并点应用，展开 `[04 进阶调试 / Debug]`（收起时保留你的手调项） |

</details>

---

## 热门模组汉化覆盖（安装即自动生效，不装零负担）

下面列出的模组**全都是可选项**——不装就不会读取对应词库，也不占内存；装了就能自动看简繁双语中文：

| 类别 | 已支持的代表模组与覆盖内容 |
| --- | --- |
| **大型星球与玩法扩展** | **卫斯理星球包全套（Wesley's Moons v7）**：53 颗星球（支持中文/首字母终端路由与对齐）、13 套室内地图、5 种专属天气、34 种敌人与变体、约 700 件道具与扫描节点、168 条专属交互提示、剧情屏幕及 `LLL` / `CustomStoryLogs` / `JLL` 全套配置<br>**后期飞船升级（Lategame Upgrades） & Interactive Terminal API**：63 项飞船与个人升级、14 种怪物样本、契约与道具、自动对齐的交互终端方框<br>**随机事件（Brutal Company Minus / BCMER）**：231 个独立事件共 908 条描述、事件面板、血月与自定义实体播报<br>**应急骰子（Emergency Dice 原版 & Updated）**：全部 222 个随机效果、9 种骰子、商店说明、选效果菜单与掷骰聊天播报 |
| **动作、任务与怪物模组** | **TooManyEmotes & BetterEmotesV81**：353 条动作轮盘译文，动作商店中英并排方便选购<br>**Huntdown & EmployeeAssignmentsRevived**：38 种猎杀任务、员工指派进度、扫描标签与结算奖励<br>**Locker（储物柜） & Football（足球）**：生物图鉴、扫描名、全部 14 组西蒙说提示、玩具火车与设置项 |
| **百余款常用模组配置与界面** | 完整覆盖 **110+ 款**常见模组在 `LethalConfig` 中的选项名与中文说明（涵盖 `GeneralImprovements`、`OpenBodyCams`、`CullFactory`、`CruiserImproved`、`ImmersiveVisor`、`LethalSponge`、`GoodItemScan`、`TerminalFormatter`、`Coroner`、`MoreCompany`、`LobbyImprovements`、`BagConfig`、`HotbarPlus`、`ShipWindows`、`BetterStamina`、`WeatherRegistry`、`WeatherTweaks`、`LethalCasino`、`SellMyScrap`、`FontUpdate`、`Cruiser_Additions` 等）以及 `ALAN_TEAM` 全系列 V81 模组 |

> **小提示**：使用 `EmployeeAssignmentsRevived 2.0.1` 时，其 `collect_scrap` 废料回收任务在 V81 原版下本身可能无法判定完成（关掉汉化也会复现），房主可暂时从该模组的任务白名单里移除此项。

---

## 三步给自己喜欢的模组补汉化（零代码 & AI 友好）

想把某个顺嘴的译名改成自己喜欢的说法，或者给整合包里的新模组补翻译？完全不用懂编程，也不用改本体文件：

1. **打开个人词库目录**：在 `LethalConfig` 展开 `[03 自定义与调试]`，点一下**「打开自定义词库目录」**（对应位置 `BepInEx/config/LethalChinese/custom/`）。首次启动会自动建好示例模板、快速说明，以及一份完整的 **`_AI_LOCALIZATION_GUIDE.md`**。
2. **手工微调或直接丢给 AI 生成**：
   - 想改几句词：直接复制模板，写 `"英文原文": "中文译文"`（支持 `moons` 自定义星球名和正则，也支持把繁体特调放到 `custom/zh-TW/`）。
   - 想批量汉化新模组：在 `[03 自定义与调试]` 打开 `CollectMissing`，进游戏把漏翻界面逛一圈，点**「按模组导出漏翻模板」**就能在 `custom/_drafts/` 拿到按模组拆好的草稿；把草稿（或那个模组的 `.cfg`）连同 `_AI_LOCALIZATION_GUIDE.md` 一起发给任意 AI，它就会按统一术语直接给你生成合规的 `.json` 文件。
3. **游戏内一键刷新验收**：放进 `custom/` 后点一下**「重载自定义词库」**（或绑一个快捷键），当前界面和终端立刻刷新生效；如果不小心漏了逗号或引号，屏幕顶部会直接提示精确到**文件名与行号**的错误，并在目录里生成 `_加载诊断报告.txt`。

> **社区扩展包作者**：也可以直接做独立汉化扩展包上传分享，只要把词库放进 `BepInEx/plugins/<扩展包名>/LethalChinese/locales/`，玩家装上就会零代码自动被 `LethalChinese` 识别加载。

<details>
<summary><strong>常见问题与排查</strong></summary>

- **怎么反馈漏翻？** 在 `[03 自定义与调试]` 开启 `CollectMissing = true`，进游戏触发漏翻界面后点「按模组导出漏翻模板」，或把 `BepInEx/config/LethalChinese.missing-report.json` 发到 [GitHub Issues](https://github.com/AlanCratys/LethalChinese-V81-Releases/issues)。
- **遇到个别生僻字或 Steam Deck 缺字？** 默认 `WenKaiV81-Regular.ttf` 包含 5,037 个常用简繁汉字以兼顾体积；在 `[01 基础]` 切 `AutoKai` 可按需下载完整版霞鹜文楷，也可切 `SystemDefault` 或放自备字体到 `BepInEx/config/LethalChinese/fonts/`。
- **管理器启动后主菜单仍是英文？** `[04 进阶调试]` 里的 `ProtectManager` 默认已开启保护启动流程；如与极少数特殊模组冲突，按需展开 `[04]` 关闭并重启即可。

</details>

---

## 灵感来源与致谢 / Inspiration & Credits

[GitHub 项目主页](https://github.com/AlanCratys/LethalChinese-V81-Releases) · [反馈问题](https://github.com/AlanCratys/LethalChinese-V81-Releases/issues) · [许可证](https://github.com/AlanCratys/LethalChinese-V81-Releases/blob/main/LICENSE)

- 感谢 **Auuueser** 与 [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) 提供贴图、字幕、译文及相关程序实现（MIT）。归属与修改范围见 `NOTICE.md` 和 `PROVENANCE.md`。
- 感谢 [Lategame Upgrades](https://github.com/Malcolm-Q/LC-LateGameUpgrades)（Malcolm / `malco`，MIT）、[Interactive Terminal API](https://github.com/WhiteSpike/InteractiveTerminalAPI)（WhiteSpike）、[Brutal Company Minus](https://github.com/Sylkadi/BrutalCompanyMinus)（Sylkadi / DrinkableWater）、[BrutalCompanyMinusExtraReborn](https://github.com/TheSoftDiamond/BrutalCompanyMinusExtraReborn)（TheSoftDiamond）、[Emergency Dice](https://github.com/Theronguard/EmergencyDice)（Theronguard）与 [Emergency Dice Updated](https://github.com/slayer6409/Emergency-Dice-Updated)（slayer6409），以及 **Magic_Wesley** 与 **JacobG5**（Wesley's Moons / Interiors / Weathers / Enemy Variants / Shenanigans / JLL）等上游社区模组作者；本汉化仅针对其公开英文界面与配置文本提供无参考独立原创翻译，未包含任何上游代码、资源或第三方译文。
- 感谢 [霞鹜文楷（LXGW WenKai）](https://github.com/lxgw/LxgwWenKai) 项目提供开源字体（SIL OFL 1.1，随包保留完整许可）。
- 原创程序采用 **GPL-3.0-only** 许可（见 `LICENSE`），版权边界详见 `NOTICE.md`。
- **AI 辅助开发声明**：`ALAN_TEAM` 使用 AI 辅助编写代码、文档、图标与离线测试。

<details>
<summary><strong>繁體中文（台灣 / 香港）</strong></summary>

## 0.2.2 核心亮點

面向 **《致命公司》（Lethal Company）V81** 的**純用戶端**簡繁中文化模組——只需自己安裝，房主與隊友無須同步，全包僅約 7.9 MB，內建離線霞鶩文楷字型即裝即用。

- **一次清光歷史遺留小毛病**：全面淨化繁體詞庫與簡繁轉換規則，消除錯別字與簡繁混排；修復開機自檢框末行文字壓邊框、啟動模式按鈕懸停字過長，以及 `LethalConfig` 下拉選單中文空白等顯示問題；切換繁簡或重載詞庫立即即時刷新。
- **人機互動大幅升級**：
  - **終端機支援簡／繁體中文與拼音首字母指令**：完整保留 `STORE`、`MOONS`、`ROUTE`、`BUY` 等全部原版與模組英文指令，同時預設可直接輸入中文或首字母（如 `商店`/`sd`、`鏟子 2`/`兩把鏟子`/`cz 2`、`泰坦`/`tt`、`確認`/`qr`），可在設定中即時單獨開關。
  - **精簡 3 組折疊設定與 4 大類貼圖獨立開關**：70 處中文化貼圖（固定使用簡體）可依**巡航車、物品道具、飛船與場景、介面與過場**分別開關；設定頁預設僅展開常用基礎項，底層除錯區按需展開且收起不遺失自訂數值。
- **真正模組化按需自動生效 + 衛斯理星球包全套**：內建熱門模組拆分獨立詞庫——安裝 **衛斯理星球包 v7（53 顆星球、13 套地牢、5 種天氣、34 種敵人、約 700 件道具）**、**後期飛船升級（LGU + 交互終端機對齊）**、**隨機事件（BCM / BCMER）**、**應急骰子（原版 &amp; Updated）**、`TooManyEmotes`、`Locker`、`Football` 與 110+ 款常用模組設定時即自動載入，未安裝零記憶體佔用。
- **零程式碼 &amp; AI 友好自訂閉環**：隨包附帶無原始碼指南 `AI_LOCALIZATION_GUIDE.md` 並同步至 `BepInEx/config/LethalChinese/custom/`；在 `[03 自訂與除錯]` 可一鍵打開目錄、依真實模組匯出漏翻草稿、一鍵重載並檢視精確到行號的錯誤提示；亦支援第三方社群擴充包自動發現與穩定自訂字型目錄 `BepInEx/config/LethalChinese/fonts/`。

## 安裝與切換

1. 在模組管理器中安裝 **BepInExPack** 與 **ALAN_TEAM / LethalChinese**，並停用同配置檔中的其他全局中文化模組。
2. 啟動後可在 **LethalConfig**（可選）將 `ChineseVariant` 切換為 `Traditional`，或編輯 `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`。

## 致謝與授權

- 感謝 **Auuueser** 與 [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) 提供貼圖、字幕、譯文與相關程式實作（MIT）。字型採用霞鶩文楷（SIL OFL 1.1）。
- 原創程式碼採用 **GPL-3.0-only** 授權（見 `LICENSE` 與 `NOTICE.md`）；`ALAN_TEAM` 使用 AI 輔助編寫程式碼、文件、圖示與離線測試。

</details>

<details>
<summary><strong>English</strong></summary>

## What's New in 0.2.2

A lightweight (~7.9 MB), **client-side Simplified &amp; Traditional Chinese localization for Lethal Company V81**. Only you need to install it — hosts and teammates need nothing, and multiplayer data stays completely untouched.

- **Major Polish &amp; Legacy Bug Cleanup**: Purified Traditional Chinese conversion and overrides (eliminating mixed-script regressions and cross-file conflicts), fixed BIOS boot-screen text overflowing its frame, fixed launch-button hover width, fixed blank CJK dropdown captions inside `LethalConfig`, and added safe live scene refresh when switching variants or reloading custom packs.
- **Big Ergonomics &amp; UX Upgrades**:
  - **Optional Chinese &amp; Pinyin-Initials Terminal Commands**: Keeps 100% of native and modded English commands protected (`store`, `moons`, `route`, `buy`, etc.) while letting players optionally type Simplified/Traditional Chinese (`商店`, `铲子 2`, `两把铲子`, `泰坦`, `确认`) or Pinyin shortcuts (`sd`, `cz 2`, `tt`, `qr`) — toggleable live.
  - **Streamlined 3-Section Collapsible Config &amp; 4-Category Texture Toggles**: Toggle the 70 Simplified Chinese textures globally or independently across **Cruiser**, **Items &amp; Props**, **Ship &amp; Signs**, and **HUD &amp; Cutscenes**; secondary config groups stay neatly collapsed by default with an on-demand `[04 Debug]` section.
- **True Modular On-Demand Loading + Full Wesley's Moons v7 Suite**: Built-in mod packs auto-activate on detection with zero overhead when uninstalled — covering **Wesley's Moons v7** (53 moons, 13 interiors, 5 weathers, 34 enemies/variants, ~700 items &amp; scan nodes), **Lategame Upgrades** (aligned `Interactive Terminal API`), **Brutal Company Minus / BCMER**, **Emergency Dice** (original &amp; Updated), **TooManyEmotes**, **Huntdown**, **Locker**, **Football**, and **110+ mod configs** in `LethalConfig`.
- **No-Code &amp; AI-Friendly Customization**: Bundles `AI_LOCALIZATION_GUIDE.md` (auto-synced into `BepInEx/config/LethalChinese/custom/`) alongside in-game buttons to open `custom/`, export per-mod missing drafts, and reload with line-accurate diagnostics — plus automatic discovery of community add-on packs and an update-safe custom font folder (`BepInEx/config/LethalChinese/fonts/`).

## Installation

1. Install **BepInExPack** and **ALAN_TEAM / LethalChinese** on your client; disable other global Chinese localization mods in the same profile.
2. Adjust settings live in **LethalConfig** (optional) or edit `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`.

## Credits, License &amp; AI Disclosure

- Thanks to **Auuueser** and [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project) for artwork, subtitles, translations and related code (MIT). See `NOTICE.md` and `PROVENANCE.md`. Font credits: **LXGW WenKai** (SIL OFL 1.1).
- Original code by `ALAN_TEAM` is licensed under **GPL-3.0-only** (`LICENSE`, `NOTICE.md`).
- **AI disclosure:** `ALAN_TEAM` used AI assistance for coding, documentation, icon design, and offline testing.

</details>

[完整对应源码与构建说明 · Corresponding source and build files · v0.2.2](https://github.com/AlanCratys/LethalChinese-V81-Releases/tree/v0.2.2)
