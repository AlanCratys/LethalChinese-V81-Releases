## 0.1.7 · 2026-12-21

ALAN_TEAM 使用 AI 辅助开发启动保护与终端提示。参考 [LC Chinese Project v3.4.1](https://github.com/Auuueser/LC-Chinese-Project)（Auuueser，MIT）公开说明中的终端易用性设计，本次新增提示独立编写。保留既有上游署名及许可，见 licenses/LC-Chinese-MIT.txt。

## 来源及修改说明 · 2026-12-20
LC Chinese Project（https://github.com/Auuueser/LC-Chinese-Project），Copyright (c) 2026 Auuueser，MIT。完整版权及授权条款见 licenses/LC-Chinese-MIT.txt。
本发行版将以下沿用或改编范围一并归属于上游：中文贴图底稿、公司广播及电视提示等字幕和时序、内置界面及终端译文中的沿用部分、字幕播放与文本替换等相关程序实现。ALAN_TEAM 对贴图做旧与排版、字幕显示、简繁切换及 V81 兼容进行了调整。历史混合词库未直接打包，不能据此推断现存内容均为原创。这里按功能范围保留许可，不对每行代码或每条译文的来源作排他认定。
字体为霞鹜文楷的精简重命名版本，按 SIL OFL 1.1 分发。licenses/THIRD_PARTY_LICENSES.md 为上游随附说明，并非本包实际安装清单。

[对应版本源码与构建文件](https://github.com/AlanCratys/LethalChinese-V81-Releases/tree/v0.1.7)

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
- 0.1.4 使用 `fontTools.subset` 保留全部简繁译文、GB2312、Big5 常用字、ASCII 与终端制表符（共 9,350 字形），并按 SIL OFL 1.1 保留字体名称（RFN）条款重命名为 `WenKaiV81-Regular.ttf`（家族名 `WenKai V81`，不含保留名称）。
- 精简后 SHA-256：`B00F60596B2ADB41FE28304000E209E5A270EFBF8276C42E0FC1B7932C3D3BD0`。
- 原始 SIL OFL 1.1 许可证及版权声明见 `licenses/LXGW-WenKai-v1.530-OFL.txt`。字体只在包的运行时 `assets/fonts` 中存放一份。
