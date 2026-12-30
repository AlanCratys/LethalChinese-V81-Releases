## 0.2.2 · 2026-12-31

ALAN_TEAM 使用 AI 辅助将既有内置词库无损拆分为独立可读的按模组文件（`base-ui.json` 与 `assets/locales/zh-CN/mods/` 下 15 份独立文件），新增外置模块化自定义与第三方社区扩展包加载引擎、按模组漏翻草稿导出、行号级语法诊断、终端简繁中文与拼音首字母指令、4 大类贴图开关、精简折叠配置及随包无源码开发守则 `AI_LOCALIZATION_GUIDE.md`。同时新增按需加载的**卫斯理星球包全套独立原创汉化模块**（`mods/wesley.json` 与 `mods/wesley.cfg`，仅针对 `Magic_Wesley-Wesleys_Moons` v7.0.18、`Magic_Wesley-WesleysInteriors` v5.0.19、`Magic_Wesley-Wesleys_Weathers` v1.3.3、`Magic_Wesley-Wesleys_Ememy_Variants` v1.3.14、`Magic_Wesley-Wesleys_Shenanigans` v1.0.26、`Magic_Wesley-CustomStoryLogsFixed` v1.6.1 与 `JacobG5-JLL` v1.1.7 原始英文包中的英文文本提供纯显示层匹配键与无参考独立原创译文，零参考/复用任何第三方汉化模组）。全部新增代码、示例模板与文档均为 ALAN_TEAM 无参考独立原创，未引入任何第三方源码或资产。

## 0.2.1 · 2026-12-26

ALAN_TEAM 使用 AI 辅助独立补充了本机开发模组（`ALAN_TEAM` 系列）与 110+ 款社区模组在 `LethalConfig` 中的英文配置选项名、分组标题与完整多行说明译文（存放于 `mod-ui.json`、`mods/emergency-dice.json` 与按需模块 `mods/lethal-config.json`），并基于游戏原版 V81 贴图布局独立原创烘焙了 51 份新增中文贴图与局部贴片文件（覆盖 35 处原版游戏贴图，含公司巡航车手册与 4K 车身双状态涂装、HUD 罗盘与警报大字、V81 开场过场动画与字卡、设施警示贴/储物箱贴纸、矿井电梯面板、公司钻机与抽水泵、咖啡杯/药瓶/震爆弹/吹风机/电池/生日道具/纸箱/电视/微波炉/卫浴用品等，详见 `PROVENANCE.md`）。所有英文原文均仅取自游戏本体及各模组公开生成的 BepInEx `.cfg` 配置描述作为显示层匹配键，未引入或打包任何第三方源码、DLL、贴图、字体或音频，原游戏与模组权利归各自作者所有。

## 0.2.0 · 2026-12-24

在保留既有上游署名、MIT/OFL 许可及全部历史归属说明的基础上，ALAN_TEAM 使用 AI 辅助完成了单主源模块化词库重构、性能与体积优化，并独立编写了以下六个第三方模组的纯反射显示层兼容代码与无参考独立原创简繁中文译文。本包仅从各上游官方发行包或公开仓库提取英文界面原文作为匹配键，未引入、改编或打包任何上游源码、DLL、贴图、字体或音频，原英文文本与模组权利归各自作者所有：

- `malco-Lategame_Upgrades` v3.14.3（作者 Malcolm / `malco`，MIT 许可，https://github.com/Malcolm-Q/LC-LateGameUpgrades ）
- `WhiteSpike-Interactive_Terminal_API` v1.3.3（作者 WhiteSpike，https://github.com/WhiteSpike/InteractiveTerminalAPI ，仅作纯显示层框线对齐适配）
- `DrinkableWater-Brutal_Company_Minus` v0.13.22（原作者 Sylkadi / V81 维护 DrinkableWater，https://github.com/Sylkadi/BrutalCompanyMinus ，仅作纯显示层文本匹配）
- `SoftDiamond-BrutalCompanyMinusExtraReborn` v2.3.0（作者 TheSoftDiamond / SoftDiamond，https://github.com/TheSoftDiamond/BrutalCompanyMinusExtraReborn ，仅作纯显示层文本匹配）
- `Theronguard-Emergency_Dice` v1.1.26（作者 Theronguard，https://github.com/Theronguard/EmergencyDice ，仅作纯显示层文本匹配）
- `slayer6409-Emergency_Dice_Updated` v1.14.2（维护作者 slayer6409，https://github.com/slayer6409/Emergency-Dice-Updated ，仅作纯显示层文本匹配）

## 0.1.7 · 2026-12-21

ALAN_TEAM 使用 AI 辅助开发启动保护与终端提示。参考 [LC Chinese Project v3.4.1](https://github.com/Auuueser/LC-Chinese-Project)（Auuueser，MIT）公开说明中的终端易用性设计，本次新增提示独立编写。保留既有上游署名及许可，见 licenses/LC-Chinese-MIT.txt。

## 0.1.6 · 2026-12-20

TooManyEmotes 2.3.15 兼容文本依据 FlipMods / cmooref17 的原版英文界面及终端格式编写。https://github.com/cmooref17/Lethal-Company-TooManyEmotes 。未打包其代码、DLL、动画或音频，第三方权利归原作者。

## 来源及修改说明 · 2026-12-20
LC Chinese Project（https://github.com/Auuueser/LC-Chinese-Project），Copyright (c) 2026 Auuueser，MIT。完整版权及授权条款见 licenses/LC-Chinese-MIT.txt。
本发行版将以下沿用或改编范围一并归属于上游：中文贴图底稿、公司广播及电视提示等字幕和时序、内置界面及终端译文中的沿用部分、字幕播放与文本替换等相关程序实现。ALAN_TEAM 对贴图做旧与排版、字幕显示、简繁切换及 V81 兼容进行了调整。历史混合词库未直接打包，不能据此推断现存内容均为原创。这里按功能范围保留许可，不对每行代码或每条译文的来源作排他认定。
字体为霞鹜文楷的精简重命名版本，按 SIL OFL 1.1 分发。licenses/THIRD_PARTY_LICENSES.md 为上游随附说明，并非本包实际安装清单。

Copyright (c) 2026 ALAN_TEAM. Original program code is distributed under GPL-3.0-only. See LICENSE.

Attribution clarified on 2026-12-20. The MIT credit to Auuueser and LC Chinese Project also covers reused or adapted subtitle text and timing, in-game UI and terminal translations, subtitle playback and text replacement logic. Retain licenses/LC-Chinese-MIT.txt and the font notices with repackaged copies.

Localized PNG artwork includes adaptations of LC Chinese Project, Copyright (c) 2026 Auuueser, used under the MIT license. The original license and attribution are included under licenses/. ALAN_TEAM modified typography, surface wear and localized presentation. Do not attribute upstream art to ALAN_TEAM alone. See PROVENANCE.md.

Game and mod strings are used as matching keys. Rights to third-party game content, trademarks and fonts remain with their owners. The bundled WenKaiV81-Regular.ttf font is a CJK-subsetted derivative of LXGW WenKai Regular v1.530 redistributed under SIL Open Font License 1.1 and renamed in compliance with its Reserved Font Name terms. See licenses/LXGW-WenKai-v1.530-OFL.txt for the upstream copyright notice and license. No commercial fonts, other localization plugins or historical merged dictionaries are distributed.

AI 辅助开发声明 / AI disclosure — ALAN_TEAM 使用 AI 辅助编写代码、文档、图标与离线测试。

Corresponding source for 0.2.2 (free download via Code → Download ZIP)
https://github.com/AlanCratys/LethalChinese-V81-Releases/tree/v0.2.2
