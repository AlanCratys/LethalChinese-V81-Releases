# 资源来源与分发边界 · 2026-12-14

## 文字

ALAN_TEAM 的 core.json、terminal.json、mod-compat.cfg 由本项目脚本和人工校订维护。ui-extra.json、lore-terminal.json、mod-ui.json 依据开发记录由英文源句分批翻译，包含对本机游戏和模组配置界面的识别文本。control-actions.json、field-ui.json 和 field-messages.cfg 为本项目维护的操作、配置和受限动态句式。英语原文的权利归各自作者。扫描对照仅提取英语源键。清单不代表对每条短语作独创性认定。

旧版 chn-core.json 和 chn-regex.cfg 曾混合旧 LC Chinese Project 与 Chinese_moduleconfiguration 的内容。两份文件及其繁体变体均不参与本版构建或安装。未将其他汉化译文作为补全来源。纯标识符 Blep2、原始键帽 [TAB] 及非英语输入维持原样。

## 图片

本版使用 35 张已有的本地自烘焙成品，文件 SHA-256 清单见 Source/texture-hashes.json（仓库根目录为 texture-hashes.json）。未重新生成图片。0.1.1 仅对能缩小的 PNG 重压缩原始 IDAT 数据；35 张的尺寸、完整 RGBA 像素及色彩与透明度元数据已和 v0.1.0 比对无差异。源码目录不重复包含贴图；从发布包重建请依 BUILD.md 使用运行时的同一份资源。

- 早期本机处理的 8 张为 StopSign、YieldSign、FireExitLabel、YellowMineDoor、PowerBox、AirhornTexLocalized、SodaCanTex1Localized、ToiletPaperTexLocalized。前五张曾在本地 LC Chinese Project 工作目录制作后转入。无法逐层区分的底图一并保留上游署名。
- 其余 27 张的底图来自 [LC Chinese Project 的中文贴图目录](https://github.com/Auuueser/LC-Chinese-Project/tree/4077eea344d5bebd1ebd9c233422b0d41f3159b2/assets/textures/zh-CN/Texture)。本地在既有图稿上进行材质、纸张、织物或屏幕效果烘焙。历史处理工具见 scripts/bake_all_textures.py，切勿在成品上重复执行。链接指向可查的同期上游版本，未声称逐张还原当时工作区的中间文件。
- 保留 Auuueser 的 MIT 声明、同期 THIRD_PARTY_LICENSES.md 和 OFL-1.1.txt。上游声明所列的其他依赖仅供归属参考。本包仅分发原样的开源霞鹜文楷 Regular，不分发商业字库、语音模型、Emoji 图集或其他汉化程序。

原程序 GPL 许可与外部素材许可分别适用。本包不代表上游项目或游戏官方。

## 随包字体

- [LXGW WenKai Regular v1.530](https://github.com/lxgw/LxgwWenKai/releases/tag/v1.530)，原始文件 LXGWWenKai-Regular.ttf，未修改、未重命名。
- 官方 SHA-256：2D73EEA94AD808999D90C0000C239A84A33B09D4BC6AB6C5B8BBF1EDA8A7FC8B。
- 原始 SIL OFL 1.1 许可证及版权声明见 licenses/LXGW-WenKai-v1.530-OFL.txt。字体只在包的运行时 assets/fonts 中存放一份。
