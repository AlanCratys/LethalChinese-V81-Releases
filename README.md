<h1 align="center">LethalChinese</h1>

<p align="center">
  <a href="https://github.com/AlanCratys/LethalChinese-V81-Releases/releases"><img alt="模组版本 0.1.4" src="https://img.shields.io/badge/%E6%A8%A1%E7%BB%84%E7%89%88%E6%9C%AC-0.1.4-E35B18?style=flat-square"></a>
  <a href="https://store.steampowered.com/app/1966720/Lethal_Company/"><img alt="支持游戏版本 V81" src="https://img.shields.io/badge/%E6%B8%B8%E6%88%8F%E7%89%88%E6%9C%AC-V81-E35B18?style=flat-square"></a>
  <a href="https://bepinex.org/"><img alt="运行环境 BepInEx 5" src="https://img.shields.io/badge/%E8%BF%90%E8%A1%8C%E7%8E%AF%E5%A2%83-BepInEx%205-526D82?style=flat-square"></a>
  <a href="https://github.com/AlanCratys/LethalChinese-V81-Releases/blob/main/LICENSE"><img alt="GPL-3.0-only 许可证" src="https://img.shields.io/badge/%E8%AE%B8%E5%8F%AF-GPL--3.0--only-E35B18?style=flat-square"></a>
</p>
<p align="center">
  <a href="https://github.com/AlanCratys/LethalChinese-V81-Releases"><img alt="GitHub 项目主页" src="https://img.shields.io/badge/GitHub-%E9%A1%B9%E7%9B%AE%E4%B8%BB%E9%A1%B5-24292F?style=flat-square&amp;logo=github"></a>
  <a href="https://github.com/AlanCratys/LethalChinese-V81-Releases/issues"><img alt="问题反馈" src="https://img.shields.io/badge/%E9%97%AE%E9%A2%98%E5%8F%8D%E9%A6%88-GitHub%20Issues-E35B18?style=flat-square&amp;logo=github"></a>
</p>

<details open>
<summary><strong>简体中文（中国大陆）</strong></summary>

## 核心特性

面向 **致命公司（Lethal Company）V81** 的纯客户端中文汉化模组。仅在显示层翻译界面、HUD、终端与常用模组文本，**不改动游戏数据层**，房主与队友无需安装，终端保留原版英文指令。

<table width="100%">
<tbody>
<tr>
<td width="33.3333%" align="center"><strong>原版全流程汉化</strong></td>
<td width="33.3333%" align="center"><strong>35 张本地化贴图</strong></td>
<td width="33.3333%" align="center"><strong>内置离线中文字体</strong></td>
</tr>
<tr>
<td>覆盖菜单、HUD、按键提示、商店、星球、图鉴、日志与结算；保留真实按键键帽与英文终端指令</td>
<td>覆盖消防出口、告示牌、手册、道具与警告/结算界面；保留场景光影与阴影（固定简体，可开关）</td>
<td>随包内置开源霞鹜文楷 Regular（SIL OFL 1.1），新配置零联网开箱即用，支持东亚/Emoji 回退</td>
</tr>
<tr>
<td width="33.3333%" align="center"><strong>简繁实时切换</strong></td>
<td width="33.3333%" align="center"><strong>主流模组软兼容</strong></td>
<td width="33.3333%" align="center"><strong>专用漏翻反馈报告</strong></td>
</tr>
<tr>
<td>同一配置档支持简体/繁體实时切换，星球名称支持“英文优先”或“纯中文”两种风格</td>
<td>纯反射兼容 TerminalFormatter、LethalConfig、Coroner、Locker、Football 等常用模组，无需 GameTranslator</td>
<td>默认关闭；开启后在日志外单独生成 JSON 补充报告并区分原版/模组来源，可直接提交 Issue</td>
</tr>
</tbody>
</table>

## 安装与配置

在 **Gale**、**r2modman** 或 **Thunderstore Mod Manager** 中点击安装 **ALAN_TEAM / LethalChinese**，`BepInExPack` 会作为依赖自动安装；请先停用同一配置档中的其他全局汉化模组，避免重复替换。

手动安装时，将发布包内的 `BepInEx` 文件夹合并到配置档根目录（保留 `ALAN_TEAM.LethalChinese.dll` 与同级 `assets/`）。首次启动后，配置文件位于：

```text
BepInEx/config/ALAN_TEAM.LethalChinese.cfg
```

终端继续输入 `STORE`、`MOONS`、`ROUTE`、`BESTIARY` 等英文指令即可。

<details>
<summary><strong>常用配置与自定义字体</strong></summary>

| 分组 | 配置项 | 默认值 | 说明 |
| --- | --- | --- | --- |
| 外观与语言 | `ChineseVariant` | `Simplified` | `Simplified`（简体中文）/ `Traditional`（繁體中文），实时生效 |
| 外观与语言 | `FontFileName` | `WenKaiV81-Regular.ttf` | 默认使用内置精简离线楷体；也可选 `AutoKai`、`SystemDefault` 或自定义字体 |
| 外观与语言 | `MoonNameStyle` | `EnglishFirst` | `EnglishFirst`（如 `41 Experimentation (实验)`）/ `ChineseOnly`（`41 实验`） |
| 贴图与视觉 | `EnableWeatheredTextures` | `true` | 开关 35 张中文贴图（修改后需重启）；关闭则保留原版英文贴图 |
| 第三方兼容 | `EnableModCompat` | `true` | 开关内置第三方模组纯反射兼容层（修改后需重启） |
| 诊断反馈 | `CollectMissing` | `false` | 默认关闭（零开销）；开启后生成专用 `LethalChinese.missing-report.json` |

如需使用自定义中文字体，将 `.ttf` / `.otf` / `.ttc` 放入以下目录并在 `LethalConfig` 中切换即可实时生效：

```text
BepInEx/plugins/ALAN_TEAM-LethalChinese/assets/fonts/
```

</details>

## 已兼容热门模组

全部采用纯反射软兼容，**均非前置依赖**，未安装时静默跳过：

- **界面与终端**：`LethalConfig`（含取色器与常用配置说明）、`TerminalFormatter`（CJK 东亚列宽对齐）、`LethalCompany_InputUtils`、`GeneralImprovements`、`OpenBodyCams`、`MoreCompany`、`LobbyImprovements`、`Coroner`（自动启用中文并补齐 25 条死因标签）、`Hitmarker`、`TooManyEmotes`、`LCBetterSaves`、`QuickSell` 等。
- **怪物扩展**：`Locker`（储物柜：生物图鉴、扫描名与全部配置项）、`Football`（足球：生物图鉴、扫描名、全部 14 组西蒙说提示、玩具火车与全部配置项）。

<details>
<summary><strong>漏翻反馈与常见问题</strong></summary>

- **提交漏翻报告**：在 `[Diagnostics]` 开启 `CollectMissing = true`，进游戏触发未汉化界面后，将生成的 `BepInEx/config/LethalChinese.missing-report.json`（已自动过滤玩家昵称、聊天、输入框、敏感词与预制体占位符）附到 [GitHub Issues](https://github.com/AlanCratys/LethalChinese-V81-Releases/issues) 即可。维护者可通过 `python scripts/collect_missing.py --report <文件路径>` 直接审校合入。
- **字体回退与排查**：已有旧配置档若想改用内置离线字体，可将 `FontFileName` 设为 `WenKaiV81-Regular.ttf`（旧值 `LXGWWenKai-Regular.ttf` 也会自动兼容）；如遇个别环境缺字，可先切换 `SystemDefault` 排查，并在仅启用 `BepInExPack` + `LethalChinese` 的配置档复现。

</details>

## 灵感来源与致谢

- 感谢 **Auuueser** 与 [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project/tree/4077eea344d5bebd1ebd9c233422b0d41f3159b2) 提供贴图底稿及项目文档组织启发（贴图底稿按 MIT 使用，本地经材质做旧重烘焙，详见 `PROVENANCE.md` 与 `licenses/`）；界面词库与程序主体由 `ALAN_TEAM` 独立维护。
- 感谢 [霞鹜文楷（LXGW WenKai）](https://github.com/lxgw/LxgwWenKai) 项目提供开源字体（SIL OFL 1.1，随包保留完整许可）。
- 原创程序采用 **GPL-3.0-only** 许可（见 `LICENSE`），版权边界详见 `NOTICE.md`。
- **AI 辅助开发声明**：`ALAN_TEAM` 使用 AI 辅助编写代码、文档、图标与离线测试。

</details>

<details>
<summary><strong>繁體中文（台灣 / 香港）</strong></summary>

## 核心特色

面向 **致命公司（Lethal Company）V81** 的純用戶端中文化模組。僅於顯示層翻譯介面、HUD、終端與常用模組文字，**不修改遊戲資料層**，房主與隊友無須安裝，終端保留原版英文指令。

<table width="100%">
<tbody>
<tr>
<td width="33.3333%" align="center"><strong>原版全流程中文化</strong></td>
<td width="33.3333%" align="center"><strong>35 張在地化貼圖</strong></td>
<td width="33.3333%" align="center"><strong>內建離線中文字型</strong></td>
</tr>
<tr>
<td>涵蓋選單、HUD、按鍵提示、商店、星球、生物圖鑑與結算；保留實際按鍵鍵帽與英文終端指令</td>
<td>涵蓋消防出口、告示牌、手冊、道具與警告/結算介面；保留場景光影（固定簡體，可開關）</td>
<td>隨包內建開源霞鶩文楷 Regular（SIL OFL 1.1），新設定檔無須聯網即開即用</td>
</tr>
<tr>
<td width="33.3333%" align="center"><strong>簡繁即時切換</strong></td>
<td width="33.3333%" align="center"><strong>主流模組軟相容</strong></td>
<td width="33.3333%" align="center"><strong>專用漏翻回報檔</strong></td>
</tr>
<tr>
<td>同一設定檔支援簡體／繁體即時切換，星球名稱支援「英文優先」或「純中文」顯示</td>
<td>純反射相容 TerminalFormatter、LethalConfig、Coroner、Locker、Football 等常用模組</td>
<td>預設關閉；開啟後另存 JSON 補充報告並標註原版／模組來源，可直接附於 GitHub Issue</td>
</tr>
</tbody>
</table>

## 安裝與切換

1. 安裝 **BepInExPack** 與 **ALAN_TEAM / LethalChinese**，並停用其他全局中文化模組。
2. 啟動後可在 **LethalConfig**（可選）將 `ChineseVariant` 切換為 `Traditional`，或編輯 `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`。
3. 終端繼續輸入 `STORE`、`MOONS`、`ROUTE` 等英文指令。

## 致謝與授權

- 感謝 **Auuueser** 與 [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project/tree/4077eea344d5bebd1ebd9c233422b0d41f3159b2) 提供貼圖底稿（MIT，詳見 `PROVENANCE.md` 與 `licenses/`），以及 [霞鶩文楷（LXGW WenKai）](https://github.com/lxgw/LxgwWenKai) 專案（SIL OFL 1.1）。
- 原創程式碼採用 **GPL-3.0-only** 授權（見 `LICENSE` 與 `NOTICE.md`）；`ALAN_TEAM` 使用 AI 輔助編寫程式碼、文件、圖示與離線測試。

</details>

<details>
<summary><strong>English</strong></summary>

## Overview

Client-side Simplified and Traditional Chinese localization for **Lethal Company V81**. Translates menus, HUD, key prompts, terminal info, and popular mods at render time without modifying gameplay data or breaking English terminal commands. Hosts and other players do not need to install it.

<table width="100%">
<tbody>
<tr>
<td width="33.3333%" align="center"><strong>Full Client Localization</strong></td>
<td width="33.3333%" align="center"><strong>35 Localized Textures</strong></td>
<td width="33.3333%" align="center"><strong>Bundled Offline Font</strong></td>
</tr>
<tr>
<td>Live Simplified / Traditional Chinese switching with preserved physical keycaps and English terminal commands</td>
<td>Optional HDRP/Lit localized signs, manuals, props, and warning overlays (Simplified Chinese artwork)</td>
<td>Ships with open-source LXGW WenKai Regular (SIL OFL 1.1) for offline out-of-the-box CJK rendering</td>
</tr>
<tr>
<td width="33.3333%" align="center"><strong>Mod Soft-Compatibility</strong></td>
<td width="33.3333%" align="center"><strong>Monster Mod Support</strong></td>
<td width="33.3333%" align="center"><strong>Opt-in Missing Report</strong></td>
</tr>
<tr>
<td>Pure-reflection support for TerminalFormatter (CJK column width), LethalConfig, Coroner, MoreCompany, GeneralImprovements, OpenBodyCams, etc.</td>
<td>Includes full Bestiary, scan nodes, Simon Says prompts, and config translations for <strong>Locker</strong> and <strong>Football</strong></td>
<td><code>Diagnostics → CollectMissing</code> (off by default) exports <code>LethalChinese.missing-report.json</code> grouped by vanilla/mod for GitHub Issues</td>
</tr>
</tbody>
</table>

## Installation

1. Install **BepInExPack** and **ALAN_TEAM / LethalChinese** on the client; disable other global Chinese localization mods in the same profile.
2. Adjust settings in **LethalConfig** (optional) or edit `BepInEx/config/ALAN_TEAM.LethalChinese.cfg`.
3. Keep typing English terminal commands (`STORE`, `MOONS`, `ROUTE`, `BESTIARY`, etc.).

## Credits, License & AI Disclosure

- Thanks to **Auuueser** and [LC Chinese Project](https://github.com/Auuueser/LC-Chinese-Project/tree/4077eea344d5bebd1ebd9c233422b0d41f3159b2) for the original texture artwork (MIT, locally weathered and re-baked; see `PROVENANCE.md` and `licenses/`), and to [LXGW WenKai](https://github.com/lxgw/LxgwWenKai) for the bundled open-source font (SIL OFL 1.1).
- Original code by `ALAN_TEAM` is licensed under **GPL-3.0-only** (`LICENSE`, `NOTICE.md`).
- **AI disclosure:** `ALAN_TEAM` used AI assistance for coding, documentation, icon design, and offline testing.

</details>

[完整对应源码与构建说明 · Corresponding source and build files · v0.1.4](https://github.com/AlanCratys/LethalChinese-V81-Releases/tree/v0.1.4)
