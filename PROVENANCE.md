## 0.2.2 · 2026-12-31

- **内置词库模块化拆分与无源码自定义扩展体系**：将原 `mod-ui.json`、`mods/lethal-config.json`、`field-messages.cfg` 与 `mod-compat.cfg` 拆分为 `base-ui.json` 及 `assets/locales/zh-CN/mods/` 下共 **15 份**按模组独立命名的文件（含原词库拆分 13 份：`lethal-config-common.json`、`lethal-config-extended.json`、`toomanyemotes.json/.cfg`、`huntdown.json`、`assignments.json`、`locker.json`、`football.json`、`lgu.json`、`bcm.json`、`emergency-dice.json`、`modpack-common.json`、`modpack-rules.cfg`，加下方卫斯理模块 2 份）；同步清理跨文件冲突与繁体覆写退化条目，新增随包无源码文档 `AI_LOCALIZATION_GUIDE.md`、精简折叠配置、4 大类贴图开关、终端简繁中文/拼音首字母指令及外置扩展加载与诊断代码（全部为 ALAN_TEAM 无参考独立原创，零新增第三方素材）。
- **卫斯理星球包全套无参考独立原创按需模块（`mods/wesley.json` + `mods/wesley.cfg`）**：全部英文源键（53 颗星球名称/资料/航线确认、13 套室内地图、5 种天气、34 种敌人与变体、696 条独立物品与扫描节点、168 条卫斯理专属交互提示、尸检/合成台/勋章低语/室外剧情屏幕与配置说明）均直接从原始英文上游包（`Magic_Wesley-Wesleys_Moons` v7.0.18、`Magic_Wesley-WesleysInteriors` v5.0.19、`Magic_Wesley-Wesleys_Weathers` v1.3.3、`Magic_Wesley-Wesleys_Ememy_Variants` v1.3.14、`Magic_Wesley-Wesleys_Shenanigans` v1.0.26、`Magic_Wesley-CustomStoryLogsFixed` v1.6.1、`JacobG5-JLL` v1.1.7）的 Unity 资产包、DLL 文本与 `.cfg` 配置提取；全部译文与纯显示层适配代码均由 ALAN_TEAM 在 AI 辅助下无参考独立原创，严格未读取或借鉴任何第三方中文汉化包，未打包任何上游源码或资产。

## 0.2.1 · 2026-12-26

- **51 份新增中文贴图与局部贴片无参考独立原创烘焙（覆盖 35 处原版 V81 贴图，总计 86 份贴图文件 / 70 处游戏贴图，清单见源码仓库根目录 `texture-hashes.json`）**：全部基于 Lethal Company V81 游戏原版英文贴图布局独立重绘与程序化做旧烘焙，零复用任何第三方汉化模组贴图；排印字体采用开源 SIL OFL 1.1 字体（Noto Sans SC / Noto Serif SC / WenKai V81）与系统基础字形，仅产出光栅贴图文件、不分发上述额外字库：
  - **第一梯队（18 份文件 / 16 处贴图）**：`CruiserManualPage1..4.jpg`（公司巡航车 4 页维修手册）、`Cruiser{Intact,Destroyed}{Doors,Caution}Patch.png`（4K 完好/烧毁车身动态合成局部贴片）、`AlertTextLocalized.png`（HUD 警报横幅）、`RedUIPanelGlitchOxygen1..6Localized.png` / `RefugeTextLocalized.png` / `WakeTextLocalized.png` / `OctoberCalendarLocalized.jpg`（V81 `ColdOpen1/2` 过场动画与字卡）；
  - **第二梯队（33 份文件 / 19 处贴图）**：`CompassUILocalized.png`（2× 高清 HUD 罗盘 `北/东/南/西`）、6 张直接替换贴图（`WarningStickersLocalized.png`、`ContainerStickersLocalized.png`、`ModelNumberLocalized.png`、`BirthdaySpritesLocalized.png`、`BatteryLocalized.jpg`、`StorageBox1Localized.jpg`），以及 26 份紧凑羽化 RGBA 局部贴片动态合成至 12 张 1K/2K 原版漫反射图集（`CoffeeMugTex`、`CoffeeMugTex 2`、`PillBottleTextureB`、`ElevatorControlPanelTex` 含镜像 UV 对齐、`BalloonsTex`、`HairdryerTex`、`DrillPumpTex`、`GiantDrillTex`、`StunGrenadeTex`、`TelevisionTex`、`MicrowaveTexLG`、`MiscBathroomTex`）。
- **本机模组与常用模组配置说明无参考独立原创补全**：新增按需模块 `assets/locales/zh-CN/mods/lethal-config.json`（0.2.2 拆分为 `lethal-config-common.json` / `lethal-config-extended.json`，仅在安装 `LethalConfig` 且开启配置汉化时加载），收录 111 份社区模组 `.cfg` 配置文件中的 1,490 条英文说明与通用分组译文（覆盖单行与全部多行长说明）；同步补齐 `ALAN_TEAM` 系列模组配置与提示及 `Emergency Dice Updated` 全部剩余配置描述（757 条）。全部英文键均直接源自各模组原始配置描述，排除任何其他汉化模组配置，译文由 ALAN_TEAM 在 AI 辅助下独立编写。

## 0.2.0 · 2026-12-24

- **词库架构与无参考独立原创模组词库**：词库重构为 `assets/locales/zh-CN/` 单主源 + 按需模块包（`zh-CN/mods/{lgu,bcm,emergency-dice}.json`）+ `assets/locales/zh-TW/` 精选差量覆盖（`overrides.json` / `control-actions.json` / `regex-overrides.cfg`）。`lgu.json`、`bcm.json`、`emergency-dice.json` 及交互动作的新增英文原文均直接提取自 `malco-Lategame_Upgrades` 3.14.3、`WhiteSpike-Interactive_Terminal_API` 1.3.3、`DrinkableWater-Brutal_Company_Minus` 0.13.22、`SoftDiamond-BrutalCompanyMinusExtraReborn` 2.3.0、`Theronguard-Emergency_Dice` 1.1.26 与 `slayer6409-Emergency_Dice_Updated` 1.14.2 官方 Thunderstore 发行包；全部译文与纯反射兼容代码均由 ALAN_TEAM 在 AI 辅助下无参考独立原创编写，零复用第三方汉化模组，未打包任何上游源码、DLL 或资产。
- **贴图与字体瘦身**：基于既有 35 张成品源图统一优化（`TetraChemicalTexLocalized.jpg` 规范降至 1024×1024，完全不透明的 `YellowMineDoor` 转为高质量 JPEG，15 张 JPG 采用 4:2:0 优化渐进编码，`FireExitLabel.png` 及全部透明 PNG 保持无损透明，总大小 5.02 MB → 3.60 MB，最新清单见源码仓库根目录 `texture-hashes.json`）。`WenKaiV81-Regular.ttf` 重新基于开源霞鹜文楷 Regular v1.530 子集化为 5,427 字形（约 5,037 常用简繁汉字，覆盖全部简繁词库、源码用字、GB2312 一级 3,755 常用简体及对应繁体、ASCII/标点/框线符，保留 SIL OFL 1.1 RFN 家族名 `WenKai V81`，总大小 4.78 MB → 2.60 MB，新 SHA-256：`DB34AA1743C7C1CA8817308A84EA35490BAD6A503DA6187DFCD0471B94FD8815`）。

## 0.1.7 · 2026-12-21

ALAN_TEAM 使用 AI 辅助开发启动保护与终端提示。参考 [LC Chinese Project v3.4.1](https://github.com/Auuueser/LC-Chinese-Project)（Auuueser，MIT）公开说明中的终端易用性设计，本次新增提示独立编写。保留既有上游署名及许可，见 licenses/LC-Chinese-MIT.txt。

## 来源及修改说明 · 2026-12-20
LC Chinese Project（https://github.com/Auuueser/LC-Chinese-Project），Copyright (c) 2026 Auuueser，MIT。完整版权及授权条款见 licenses/LC-Chinese-MIT.txt。
本发行版将以下沿用或改编范围一并归属于上游：中文贴图底稿、公司广播及电视提示等字幕和时序、内置界面及终端译文中的沿用部分、字幕播放与文本替换等相关程序实现。ALAN_TEAM 对贴图做旧与排版、字幕显示、简繁切换及 V81 兼容进行了调整。历史混合词库未直接打包，不能据此推断现存内容均为原创。这里按功能范围保留许可，不对每行代码或每条译文的来源作排他认定。
字体为霞鹜文楷的精简重命名版本，按 SIL OFL 1.1 分发。licenses/THIRD_PARTY_LICENSES.md 为上游随附说明，并非本包实际安装清单。

[对应版本源码与构建文件](https://github.com/AlanCratys/LethalChinese-V81-Releases/tree/v0.2.2)

# 资源来源与分发边界 · 2026-12-14

## 文字

ALAN_TEAM 的 core.json、terminal.json、mod-compat.cfg 由本项目脚本和人工校订维护。ui-extra.json、lore-terminal.json、mod-ui.json 依据开发记录由英文源句分批翻译，包含对本机游戏和模组配置界面的识别文本。control-actions.json、field-ui.json 和 field-messages.cfg 为本项目维护的操作、配置和受限动态句式。英语原文的权利归各自作者。扫描对照仅提取英语源键。清单不代表对每条短语作独创性认定。

旧版 chn-core.json 和 chn-regex.cfg 曾混合旧 LC Chinese Project 与 Chinese_moduleconfiguration 的内容。两份文件及其繁体变体均不参与本版构建或安装。纯标识符 Blep2、原始键帽 [TAB] 及非英语输入维持原样。

## 图片

本版使用 35 张本地自烘焙成品，文件 SHA-256 清单见仓库根目录 texture-hashes.json。0.1.4 对 35 张贴图做了分发瘦身：15 张不含透明通道的大尺寸做旧贴图转为 4:4:4 高质量 JPEG（Q90），19 张透明或扁平贴图压为 256 色 PNG-8，FireExitLabel.png 保留无损 RGBA PNG；全部保持原始像素分辨率不变。源码目录不重复包含贴图；从发布包重建请依 BUILD.md 使用运行时的同一份资源。

- 早期本机处理的 8 张为 StopSign、YieldSign、FireExitLabel、YellowMineDoor、PowerBox、AirhornTexLocalized、SodaCanTex1Localized、ToiletPaperTexLocalized。前五张曾在本地 LC Chinese Project 工作目录制作后转入。无法逐层区分的底图一并保留上游署名。
- 其余 27 张的底图来自 [LC Chinese Project 的中文贴图目录](https://github.com/Auuueser/LC-Chinese-Project/tree/4077eea344d5bebd1ebd9c233422b0d41f3159b2/assets/textures/zh-CN/Texture)。本地在既有图稿上进行材质、纸张、织物或屏幕效果烘焙。历史处理工具见 scripts/bake_all_textures.py，切勿在成品上重复执行。链接指向可查的同期上游版本，未声称逐张还原当时工作区的中间文件。
- 保留 Auuueser 的 MIT 声明、同期 THIRD_PARTY_LICENSES.md 和 OFL-1.1.txt。上游声明所列的其他依赖仅供归属参考。本包仅分发基于开源霞鹜文楷 Regular v1.530 精简重命名的 WenKaiV81-Regular.ttf（SIL OFL 1.1），不分发商业字库、语音模型、Emoji 图集或其他汉化程序。

原程序 GPL 许可与外部素材许可分别适用。本包不代表上游项目或游戏官方。

## 随包字体

- 源自 [LXGW WenKai Regular v1.530](https://github.com/lxgw/LxgwWenKai/releases/tag/v1.530)（原始 SHA-256：`2D73EEA94AD808999D90C0000C239A84A33B09D4BC6AB6C5B8BBF1EDA8A7FC8B`）。
- 0.2.0 重新使用 `fontTools.subset` 精简至 5,427 字形（覆盖全部简繁词库与源码用字、GB2312 一级 3,755 常用简体字及对应繁体字、ASCII、全角标点与终端制表符，去除 Unity TMP SDFAA 未使用的 TrueType hinting 及竖排表；冷门生僻字由系统字体无缝回退），仍按 SIL OFL 1.1 保留字体名称（RFN）条款命名为 `WenKaiV81-Regular.ttf`（家族名 `WenKai V81`，不含保留名称）。
- 0.2.0 精简后 SHA-256：`DB34AA1743C7C1CA8817308A84EA35490BAD6A503DA6187DFCD0471B94FD8815`。
- 原始 SIL OFL 1.1 许可证及版权声明见 `licenses/LXGW-WenKai-v1.530-OFL.txt`。字体只在包的运行时 `assets/fonts` 中存放一份。
