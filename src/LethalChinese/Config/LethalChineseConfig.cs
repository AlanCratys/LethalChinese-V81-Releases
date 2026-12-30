using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;
using BepInEx.Configuration;

namespace LethalChinese.Config;

public enum ChineseVariant
{
    Simplified = 0,
    Traditional = 1
}

public enum MoonNameStyle
{
    EnglishFirst = 0,
    ChineseOnly = 1
}

internal static class LethalChineseConfig
{
    public const string DefaultFontName = "WenKaiV81-Regular.ttf";

    public const string SectionGeneral = "01 基础 / General";
    public const string SectionTextures = "02 贴图 / Textures";
    public const string SectionCustom = "03 自定义与调试 / Custom & Debug";
    public const string SectionDebug = "04 进阶调试 / Debug";

    // [01 基础 / General] — Always bound, expanded by default in LethalConfig
    public static ConfigEntry<ChineseVariant> Variant { get; private set; } = null!;
    public static ConfigEntry<string> FontName { get; private set; } = null!;
    public static ConfigEntry<MoonNameStyle> MoonStyle { get; private set; } = null!;
    public static ConfigEntry<bool> EnableChineseTerminalCommands { get; private set; } = null!;
    public static ConfigEntry<bool> EnablePinyinInitialsCommands { get; private set; } = null!;
    public static ConfigEntry<bool> EnableModpackCompat { get; private set; } = null!;

    // [02 贴图 / Textures] — Always bound, collapsed by default in LethalConfig
    public static ConfigEntry<bool> EnableWeatheredTextures { get; private set; } = null!;
    public static ConfigEntry<bool> EnableCruiserTextures { get; private set; } = null!;
    public static ConfigEntry<bool> EnableItemPropTextures { get; private set; } = null!;
    public static ConfigEntry<bool> EnableShipAndSignTextures { get; private set; } = null!;
    public static ConfigEntry<bool> EnableHudAndCutsceneTextures { get; private set; } = null!;

    // [03 自定义与调试 / Custom & Debug] — Always bound, collapsed by default in LethalConfig
    public static ConfigEntry<bool> EnableCustomLocales { get; private set; } = null!;
    public static ConfigEntry<string> ReloadCustomLocalesKey { get; private set; } = null!;
    public static ConfigEntry<bool> CollectMissing { get; private set; } = null!;
    public static ConfigEntry<bool> EnableAdvancedDebugConfig { get; private set; } = null!;

    // [04 进阶调试 / Debug] — Lazily bound ONLY when EnableAdvancedDebugConfig is true (or migrating non-default overrides)
    public static ConfigEntry<string>? PerformanceLogDirectory { get; private set; }
    public static ConfigEntry<bool>? EnableModCompat { get; private set; }
    public static ConfigEntry<bool>? EnableLethalConfigTranslation { get; private set; }
    public static ConfigEntry<bool>? ProtectManager { get; private set; }
    public static ConfigEntry<bool>? EnableHudLayoutAdjust { get; private set; }
    public static ConfigEntry<float>? HandsFullInventoryGap { get; private set; }
    public static ConfigEntry<bool>? EnableNativeKeycapTypography { get; private set; }
    public static ConfigEntry<bool>? EnablePlayerNameCompat { get; private set; }
    public static ConfigEntry<bool>? EnableEastAsianAndEmojiFallback { get; private set; }
    public static ConfigEntry<bool>? AutoFontDownload { get; private set; }
    public static ConfigEntry<bool>? PreferLocalSTKaiti { get; private set; }
    public static ConfigEntry<string>? LicensedFontUrl { get; private set; }
    public static ConfigEntry<string>? LicensedFontSHA256 { get; private set; }

    public static event Action? OnLanguageChanged;
    public static event Action? OnFontChanged;
    public static event Action? OnHudLayoutChanged;

    // Safe readouts (always valid even when [04 进阶调试 / Debug] is collapsed & unbound)
    public static bool IsTraditional => Variant != null && Variant.Value == ChineseVariant.Traditional;
    public static bool IsChineseTerminalCommandsEnabled => EnableChineseTerminalCommands?.Value ?? true;
    public static bool IsPinyinInitialsCommandsEnabled => EnablePinyinInitialsCommands?.Value ?? true;

    public static bool IsCruiserTexturesEnabled =>
        EnableWeatheredTextures?.Value == true && (EnableCruiserTextures?.Value ?? true);
    public static bool IsItemPropTexturesEnabled =>
        EnableWeatheredTextures?.Value == true && (EnableItemPropTextures?.Value ?? true);
    public static bool IsShipAndSignTexturesEnabled =>
        EnableWeatheredTextures?.Value == true && (EnableShipAndSignTextures?.Value ?? true);
    public static bool IsHudAndCutsceneTexturesEnabled =>
        EnableWeatheredTextures?.Value == true && (EnableHudAndCutsceneTextures?.Value ?? true);
    public static bool IsAnyTextureEnabled =>
        IsCruiserTexturesEnabled || IsItemPropTexturesEnabled || IsShipAndSignTexturesEnabled || IsHudAndCutsceneTexturesEnabled;

    public static bool IsCollectMissingEnabled => CollectMissing?.Value ?? false;
    public static string PerformanceLogDirectoryValue => PerformanceLogDirectory?.Value ?? string.Empty;
    public static bool IsModCompatEnabled => EnableModCompat?.Value ?? true;
    public static bool IsLethalConfigTranslationEnabled => EnableLethalConfigTranslation?.Value ?? true;
    public static bool IsProtectManagerEnabled => ProtectManager?.Value ?? true;
    public static bool IsHudLayoutAdjustEnabled => EnableHudLayoutAdjust?.Value ?? true;
    public static float HandsFullInventoryGapValue => HandsFullInventoryGap?.Value ?? 14f;
    public static bool IsNativeKeycapTypographyEnabled => EnableNativeKeycapTypography?.Value ?? true;
    public static bool IsPlayerNameCompatEnabled => EnablePlayerNameCompat?.Value ?? true;
    public static bool IsEastAsianAndEmojiFallbackEnabled => EnableEastAsianAndEmojiFallback?.Value ?? true;
    public static bool AutoFontDownloadEnabled => AutoFontDownload?.Value ?? true;
    public static bool PreferLocalSTKaitiEnabled => PreferLocalSTKaiti?.Value ?? true;
    public static string LicensedFontUrlValue => LicensedFontUrl?.Value ?? string.Empty;
    public static string LicensedFontSha256Value => LicensedFontSHA256?.Value ?? string.Empty;

    internal static bool ExpandDebugSectionOnNextLoad { get; set; }

    private static ConfigFile? _config;
    private static string _pluginRoot = string.Empty;
    private static bool _suppressDebugToggleCallback;
    private static bool _advancedEntriesBound;
    private static bool _lethalConfigAvailable;
    private static bool _advancedLethalConfigRegistered;
    private static bool _pendingLethalConfigRefresh;

    private static readonly (string OldSection, string OldKey, string NewSection, string NewKey, bool IsDebug, string DefaultValue)[] LegacyMigrationMap =
    {
        // Core settings from 0.1.x / 0.2.0 / 0.2.1 / 0.2.2-beta.1
        ("01 外观与语言 / Appearance", "ChineseVariant", SectionGeneral, "ChineseVariant", false, "Simplified"),
        ("01 外观与语言 / Appearance", "FontFileName", SectionGeneral, "FontFileName", false, DefaultFontName),
        ("01 外观与语言 / Appearance", "MoonNameStyle", SectionGeneral, "MoonNameStyle", false, "EnglishFirst"),
        ("02 贴图与视觉 / Visuals", "EnableWeatheredTextures", SectionTextures, "EnableWeatheredTextures", false, "true"),
        ("03 第三方模组兼容 / ModCompat", "EnableModpackCompat", SectionGeneral, "EnableModpackCompat", false, "false"),
        ("03 第三方模组兼容 / ModCompat", "EnableCustomLocales", SectionCustom, "EnableCustomLocales", false, "true"),
        ("03 第三方模组兼容 / ModCompat", "ReloadCustomLocalesKey", SectionCustom, "ReloadCustomLocalesKey", false, ""),
        ("Diagnostics", "CollectMissing", SectionCustom, "CollectMissing", false, "false"),
        (SectionDebug, "CollectMissing", SectionCustom, "CollectMissing", false, "false"),

        // Debug & advanced tuning settings (moved to [04 进阶调试 / Debug]; auto-enables debug section only if non-default)
        ("Diagnostics", "PerformanceLogDirectory", SectionDebug, "PerformanceLogDirectory", true, ""),
        ("03 第三方模组兼容 / ModCompat", "ProtectManager", SectionDebug, "ProtectManager", true, "true"),
        ("03 第三方模组兼容 / ModCompat", "EnableModCompat", SectionDebug, "EnableModCompat", true, "true"),
        ("03 第三方模组兼容 / ModCompat", "EnableLethalConfigTranslation", SectionDebug, "EnableLethalConfigTranslation", true, "true"),
        ("04 字体与名称兼容 / Fonts & Names", "EnableEastAsianAndEmojiFallback", SectionDebug, "EnableEastAsianAndEmojiFallback", true, "true"),
        ("04 字体与名称兼容 / Fonts & Names", "EnablePlayerNameCompat", SectionDebug, "EnablePlayerNameCompat", true, "true"),
        ("05 界面排版优化 / HUD Layout", "EnableHudLayoutAdjust", SectionDebug, "EnableHudLayoutAdjust", true, "true"),
        ("05 界面排版优化 / HUD Layout", "HandsFullInventoryGap", SectionDebug, "HandsFullInventoryGap", true, "14"),
        ("05 界面排版优化 / HUD Layout", "EnableNativeKeycapTypography", SectionDebug, "EnableNativeKeycapTypography", true, "true"),
        ("Fonts", "AutoDownload", SectionDebug, "AutoDownload", true, "true"),
        ("Fonts", "PreferLocalSTKaiti", SectionDebug, "PreferLocalSTKaiti", true, "true"),
        ("Fonts", "LicensedFontUrl", SectionDebug, "LicensedFontUrl", true, ""),
        ("Fonts", "LicensedFontSHA256", SectionDebug, "LicensedFontSHA256", true, "")
    };

    private static readonly (string Key, string DefaultValue)[] DebugKeyDefaults =
    {
        ("PerformanceLogDirectory", ""),
        ("EnableModCompat", "true"),
        ("EnableLethalConfigTranslation", "true"),
        ("ProtectManager", "true"),
        ("EnableHudLayoutAdjust", "true"),
        ("HandsFullInventoryGap", "14"),
        ("EnableNativeKeycapTypography", "true"),
        ("EnablePlayerNameCompat", "true"),
        ("EnableEastAsianAndEmojiFallback", "true"),
        ("AutoDownload", "true"),
        ("PreferLocalSTKaiti", "true"),
        ("LicensedFontUrl", ""),
        ("LicensedFontSHA256", "")
    };

    public static void Initialize(ConfigFile config, string pluginRoot)
    {
        _config = config;
        _pluginRoot = pluginRoot;
        _advancedEntriesBound = false;
        _advancedLethalConfigRegistered = false;
        _pendingLethalConfigRefresh = false;
        ExpandDebugSectionOnNextLoad = false;

        var availableFonts = DiscoverFontFiles(pluginRoot);
        availableFonts.Insert(0, "AutoKai");
        availableFonts.Insert(0, "SystemDefault");

        bool prevSaveOnSet = config.SaveOnConfigSet;
        bool migratedCustomDebug = false;
        config.SaveOnConfigSet = false;
        try
        {
            migratedCustomDebug = MigrateLegacyOrphanedEntries(config, out _);

            // [01 基础 / General]
            Variant = config.Bind(
                SectionGeneral,
                "ChineseVariant",
                ChineseVariant.Simplified,
                "简繁切换：Simplified=简体中文，Traditional=繁體中文（实时生效）。");

            FontName = config.Bind(
                SectionGeneral,
                "FontFileName",
                DefaultFontName,
                new ConfigDescription(
                    "主字体：默认随包离线精简楷体（5,037 常用简繁字）；可选 AutoKai（完整霞鹜文楷/本机华文楷体）、SystemDefault 或 config/LethalChinese/fonts/ 内的自定义字体（实时生效）。",
                    availableFonts.Count > 0 ? new AcceptableValueList<string>(availableFonts.ToArray()) : null));

            MoonStyle = config.Bind(
                SectionGeneral,
                "MoonNameStyle",
                MoonNameStyle.EnglishFirst,
                "星球名格式：EnglishFirst=英中双语（如 41 Experimentation (实验)），ChineseOnly=纯中文（实时生效）。");

            EnableChineseTerminalCommands = config.Bind(
                SectionGeneral,
                "EnableChineseTerminalCommands",
                true,
                "终端中文指令：支持用中文访问商店、购买（含数量）、切换星球、查图鉴与确认/取消，原版英文始终保留（实时生效）。");

            EnablePinyinInitialsCommands = config.Bind(
                SectionGeneral,
                "EnablePinyinInitialsCommands",
                true,
                "终端首字母缩写：支持 sd/cz 2/tt/qr 等拼音首字母输入，自动避让原版与模组英文指令（实时生效）。");

            EnableModpackCompat = config.Bind(
                SectionGeneral,
                "EnableModpackCompat",
                false,
                "通用整合包扩展词库：已精确识别的热门模组（卫斯理星球包/LGU/随机事件/应急骰子/TooManyEmotes 等）安装即自动生效、未装零开销；开启本项可额外加载无专属前置的通用整合包补充词库与多模组配置说明（实时生效）。");

            // [02 贴图 / Textures]
            EnableWeatheredTextures = config.Bind(
                SectionTextures,
                "EnableWeatheredTextures",
                true,
                "贴图汉化总开关：关闭后全部恢复游戏原版英文贴图（点 Apply 后联动子开关，重启生效）。");

            EnableCruiserTextures = config.Bind(
                SectionTextures,
                "EnableCruiserTextures",
                true,
                "大型载具贴图：公司巡航车 4K 车身涂装与 4 页维修手册（需总开关开启，重启生效）。");

            EnableItemPropTextures = config.Bind(
                SectionTextures,
                "EnableItemPropTextures",
                true,
                "物品与道具贴图：咖啡杯/药瓶/震爆弹/吹风机/停止与让行牌/电池/喷漆等手持道具（需总开关开启，重启生效）。");

            EnableShipAndSignTextures = config.Bind(
                SectionTextures,
                "EnableShipAndSignTextures",
                true,
                "飞船与场景贴图：海报/手册/消防出口/矿井门/电梯/钻机/电视微波炉与蜘蛛安全模式（需总开关开启，重启生效）。");

            EnableHudAndCutsceneTextures = config.Bind(
                SectionTextures,
                "EnableHudAndCutsceneTextures",
                true,
                "界面与过场贴图：HUD 罗盘/警报横幅/辐射警告/V81 开场过场/开屏警告/结算印章与工牌（需总开关开启，重启生效）。");

            // [03 自定义与调试 / Custom & Debug]
            EnableCustomLocales = config.Bind(
                SectionCustom,
                "EnableCustomLocales",
                true,
                "启用外置自定义词库（config/LethalChinese/custom/）与第三方插件扩展词库，支持热重载与行号诊断（实时生效）。");

            ReloadCustomLocalesKey = config.Bind(
                SectionCustom,
                "ReloadCustomLocalesKey",
                "",
                "词库热重载快捷键（如 F8/F9，留空关闭，打字或终端输入时自动忽略，实时生效）。");

            CollectMissing = config.Bind(
                SectionCustom,
                "CollectMissing",
                false,
                "漏翻采集：自动记录未汉化英文并生成 config/LethalChinese.missing-report.json，可配合下方「按模组导出漏翻模板」使用，关闭零开销（实时生效）。");

            EnableAdvancedDebugConfig = config.Bind(
                SectionCustom,
                "EnableAdvancedDebugConfig",
                false,
                "展开进阶调试区：开启并点 Apply 后显示 [04 进阶调试 / Debug]（性能采样/底层兼容/排版微调/AutoKai 字体源）；收起后恢复默认并保留你的自定义值待下次展开恢复（实时生效）。");

            if (migratedCustomDebug && !EnableAdvancedDebugConfig.Value)
            {
                _suppressDebugToggleCallback = true;
                try { EnableAdvancedDebugConfig.Value = true; }
                finally { _suppressDebugToggleCallback = false; }
            }

            if (EnableAdvancedDebugConfig.Value)
            {
                BindAdvancedDebugEntriesCore(config);
            }
            else
            {
                PruneDefaultDebugOrphans(config);
            }
        }
        finally
        {
            config.SaveOnConfigSet = prevSaveOnSet;
            config.Save();
        }

        // Core live SettingChanged listeners
        Variant.SettingChanged += (_, _) => OnLanguageChanged?.Invoke();
        MoonStyle.SettingChanged += (_, _) => OnLanguageChanged?.Invoke();
        FontName.SettingChanged += (_, _) => OnFontChanged?.Invoke();

        EnableModpackCompat.SettingChanged += (_, _) =>
        {
            if (Plugin.IsShuttingDown)
                return;
            Compat.ModCompatRegistry.DetectInstalledMods();
            Compat.InteractiveTerminalCompat.ClearCache();
            if (EnableModpackCompat.Value && Plugin.HarmonyInstance != null)
            {
                Compat.ModCompatHooks.EnsureModpackHooks(Plugin.HarmonyInstance);
                Compat.ChatImeCompat.EnsureLateCompatHooks(Plugin.HarmonyInstance);
                Compat.InteractiveTerminalCompat.EnsureInstalled(Plugin.HarmonyInstance);
            }
            Localization.LocalizationEngine.ReloadWithCustomAndRefresh();
        };

        EnableCustomLocales.SettingChanged += (_, _) =>
        {
            if (Plugin.IsShuttingDown)
                return;
            string? dir = EnableCustomLocales.Value
                ? Path.Combine(BepInEx.Paths.ConfigPath, "LethalChinese", "custom")
                : null;
            if (!string.IsNullOrEmpty(dir))
                Localization.CustomLocaleLoader.EnsureCustomFolderScaffold(dir!, pluginRoot);
            Localization.LocalizationEngine.SetCustomLocalesDir(dir);
            Localization.LocalizationEngine.SetPluginAddonDirs(EnableCustomLocales.Value
                ? Localization.CustomLocaleLoader.DiscoverPluginAddonDirs(BepInEx.Paths.PluginPath, pluginRoot)
                : null);
            Localization.LocalizationEngine.ReloadWithCustomAndRefresh(writeDiagnosticReport: true);
        };

        EnableAdvancedDebugConfig.SettingChanged += (_, _) => OnAdvancedDebugConfigToggled();

        Fonts.StartupFont.Initialize(pluginRoot, FontName.Value == "AutoKai");
        TryRegisterLethalConfig(availableFonts, pluginRoot);
    }

    private static void BindAdvancedDebugEntriesCore(ConfigFile config)
    {
        if (_advancedEntriesBound)
            return;

        PerformanceLogDirectory = config.Bind(
            SectionDebug,
            "PerformanceLogDirectory",
            "",
            "性能采样 CSV 输出目录，留空禁用（重启生效）。");

        EnableModCompat = config.Bind(
            SectionDebug,
            "EnableModCompat",
            true,
            "基础第三方模组兼容层（TerminalFormatter/LethalSponge/LobbyImprovements 等，重启生效）。");

        EnableLethalConfigTranslation = config.Bind(
            SectionDebug,
            "EnableLethalConfigTranslation",
            true,
            "自动翻译 LethalConfig 界面中的常见英文条目（实时生效）。");

        ProtectManager = config.Bind(
            SectionDebug,
            "ProtectManager",
            true,
            "启动时保护共用 BepInEx 管理对象，防止进入菜单时汉化失效（重启生效）。");

        EnableHudLayoutAdjust = config.Bind(
            SectionDebug,
            "EnableHudLayoutAdjust",
            true,
            "自动上移「双手已满」与聊天输入提示，避免与物品栏重叠（实时生效）。");

        HandsFullInventoryGap = config.Bind(
            SectionDebug,
            "HandsFullInventoryGap",
            14f,
            new ConfigDescription(
                "「双手已满」与底部物品栏顶部的间距（0~60 像素，需 EnableHudLayoutAdjust 开启，实时生效）。",
                new AcceptableValueRange<float>(0f, 60f)));

        EnableNativeKeycapTypography = config.Bind(
            SectionDebug,
            "EnableNativeKeycapTypography",
            true,
            "交互提示中的 [E]/[G]/[TAB] 键帽保留游戏原生像素字体样式（实时生效）。");

        EnablePlayerNameCompat = config.Bind(
            SectionDebug,
            "EnablePlayerNameCompat",
            true,
            "头顶名牌、船员列表、观战与结算中的玩家昵称防裁切与字体材质治理（实时生效）。");

        EnableEastAsianAndEmojiFallback = config.Bind(
            SectionDebug,
            "EnableEastAsianAndEmojiFallback",
            true,
            "追加日韩、生僻字与系统符号/Emoji 回退字体，减少昵称与聊天方框（实时生效）。");

        AutoFontDownload = config.Bind(
            SectionDebug,
            "AutoDownload",
            true,
            "AutoKai 缺少本机华文楷体时自动下载并校验 SHA-256 霞鹜文楷缓存（重启生效）。");

        PreferLocalSTKaiti = config.Bind(
            SectionDebug,
            "PreferLocalSTKaiti",
            true,
            "AutoKai 优先检测本机已安装的华文楷体（重启生效）。");

        LicensedFontUrl = config.Bind(
            SectionDebug,
            "LicensedFontUrl",
            "",
            "AutoKai 自定义授权 HTTPS 字体直链，需配合 LicensedFontSHA256（重启生效）。");

        LicensedFontSHA256 = config.Bind(
            SectionDebug,
            "LicensedFontSHA256",
            "",
            "AutoKai 自定义授权字体 64 位 SHA-256 校验值，支持 TTF/OTF/TTC（重启生效）。");

        EnableLethalConfigTranslation.SettingChanged += OnLethalConfigTranslationChanged;
        EnableEastAsianAndEmojiFallback.SettingChanged += OnDebugFontSettingChanged;
        EnableHudLayoutAdjust.SettingChanged += OnDebugHudSettingChanged;
        HandsFullInventoryGap.SettingChanged += OnDebugHudSettingChanged;
        EnableNativeKeycapTypography.SettingChanged += OnDebugKeycapOrNameSettingChanged;
        EnablePlayerNameCompat.SettingChanged += OnDebugKeycapOrNameSettingChanged;

        _advancedEntriesBound = true;
    }

    private static void UnbindAdvancedDebugEntries(ConfigFile config)
    {
        if (!_advancedEntriesBound)
            return;

        bool fontChanged = EnableEastAsianAndEmojiFallback != null && !EnableEastAsianAndEmojiFallback.Value;
        bool hudChanged = (EnableHudLayoutAdjust != null && !EnableHudLayoutAdjust.Value) ||
                          (HandsFullInventoryGap != null && Math.Abs(HandsFullInventoryGap.Value - 14f) > 0.01f);
        bool keycapOrNameChanged = (EnableNativeKeycapTypography != null && !EnableNativeKeycapTypography.Value) ||
                                   (EnablePlayerNameCompat != null && !EnablePlayerNameCompat.Value);
        bool lcTransChanged = EnableLethalConfigTranslation != null && !EnableLethalConfigTranslation.Value;

        if (EnableLethalConfigTranslation != null)
            EnableLethalConfigTranslation.SettingChanged -= OnLethalConfigTranslationChanged;
        if (EnableEastAsianAndEmojiFallback != null)
            EnableEastAsianAndEmojiFallback.SettingChanged -= OnDebugFontSettingChanged;
        if (EnableHudLayoutAdjust != null)
            EnableHudLayoutAdjust.SettingChanged -= OnDebugHudSettingChanged;
        if (HandsFullInventoryGap != null)
            HandsFullInventoryGap.SettingChanged -= OnDebugHudSettingChanged;
        if (EnableNativeKeycapTypography != null)
            EnableNativeKeycapTypography.SettingChanged -= OnDebugKeycapOrNameSettingChanged;
        if (EnablePlayerNameCompat != null)
            EnablePlayerNameCompat.SettingChanged -= OnDebugKeycapOrNameSettingChanged;

        (ConfigEntryBase? Entry, string DefaultVal)[] entries =
        {
            (PerformanceLogDirectory, ""),
            (EnableModCompat, "true"),
            (EnableLethalConfigTranslation, "true"),
            (ProtectManager, "true"),
            (EnableHudLayoutAdjust, "true"),
            (HandsFullInventoryGap, "14"),
            (EnableNativeKeycapTypography, "true"),
            (EnablePlayerNameCompat, "true"),
            (EnableEastAsianAndEmojiFallback, "true"),
            (AutoFontDownload, "true"),
            (PreferLocalSTKaiti, "true"),
            (LicensedFontUrl, ""),
            (LicensedFontSHA256, "")
        };

        var orphans = GetOrphanedEntries(config);
        bool prevSave = config.SaveOnConfigSet;
        config.SaveOnConfigSet = false;
        try
        {
            for (int i = 0; i < entries.Length; i++)
            {
                var (e, defVal) = entries[i];
                if (e == null)
                    continue;
                string serialized = e.GetSerializedValue() ?? string.Empty;
                config.Remove(e.Definition);
                // Preserve non-default user tweaks in OrphanedEntries so collapsing never silently wipes them!
                if (orphans != null && !IsDefaultRawValue(serialized, defVal))
                    orphans[e.Definition] = serialized;
            }
            PruneDefaultDebugOrphans(config, removeAllDebugOrphans: false);
        }
        finally
        {
            config.SaveOnConfigSet = prevSave;
            config.Save();
        }

        PerformanceLogDirectory = null;
        EnableModCompat = null;
        EnableLethalConfigTranslation = null;
        ProtectManager = null;
        EnableHudLayoutAdjust = null;
        HandsFullInventoryGap = null;
        EnableNativeKeycapTypography = null;
        EnablePlayerNameCompat = null;
        EnableEastAsianAndEmojiFallback = null;
        AutoFontDownload = null;
        PreferLocalSTKaiti = null;
        LicensedFontUrl = null;
        LicensedFontSHA256 = null;
        _advancedEntriesBound = false;

        if (fontChanged)
            OnFontChanged?.Invoke();
        if (hudChanged)
            OnHudLayoutChanged?.Invoke();
        if (keycapOrNameChanged && !Plugin.IsShuttingDown)
        {
            Fonts.KeycapTypographyService.ResetCache();
            UI.PlayerNameCompatService.ResetSceneCache();
            Localization.LocalizationEngine.RefreshAllSceneTexts();
        }
        if (lcTransChanged && !Plugin.IsShuttingDown)
        {
            if (Plugin.HarmonyInstance != null)
                Compat.ModCompatHooks.EnsureLethalConfigHooks(Plugin.HarmonyInstance);
            Localization.LocalizationEngine.ReloadWithCustomAndRefresh();
        }
    }

    private static void OnLethalConfigTranslationChanged(object? sender, EventArgs e)
    {
        if (Plugin.IsShuttingDown)
            return;
        if (IsLethalConfigTranslationEnabled && Plugin.HarmonyInstance != null)
            Compat.ModCompatHooks.EnsureLethalConfigHooks(Plugin.HarmonyInstance);
        Localization.LocalizationEngine.ReloadWithCustomAndRefresh();
    }

    private static void OnDebugFontSettingChanged(object? sender, EventArgs e) => OnFontChanged?.Invoke();
    private static void OnDebugHudSettingChanged(object? sender, EventArgs e) => OnHudLayoutChanged?.Invoke();
    private static void OnDebugKeycapOrNameSettingChanged(object? sender, EventArgs e)
    {
        if (Plugin.IsShuttingDown)
            return;
        Fonts.KeycapTypographyService.ResetCache();
        UI.PlayerNameCompatService.ResetSceneCache();
        Localization.LocalizationEngine.RefreshAllSceneTexts();
    }

    private static void OnAdvancedDebugConfigToggled()
    {
        if (_suppressDebugToggleCallback || Plugin.IsShuttingDown || _config == null)
            return;

        if (EnableAdvancedDebugConfig.Value)
        {
            bool prevSave = _config.SaveOnConfigSet;
            _config.SaveOnConfigSet = false;
            try { BindAdvancedDebugEntriesCore(_config); }
            finally
            {
                _config.SaveOnConfigSet = prevSave;
                _config.Save();
            }

            // Re-apply any non-default live-effect debug values restored from OrphanedEntries!
            bool fontRestored = EnableEastAsianAndEmojiFallback != null && !EnableEastAsianAndEmojiFallback.Value;
            bool hudRestored = (EnableHudLayoutAdjust != null && !EnableHudLayoutAdjust.Value) ||
                               (HandsFullInventoryGap != null && Math.Abs(HandsFullInventoryGap.Value - 14f) > 0.01f);
            bool keycapOrNameRestored = (EnableNativeKeycapTypography != null && !EnableNativeKeycapTypography.Value) ||
                                        (EnablePlayerNameCompat != null && !EnablePlayerNameCompat.Value);
            bool lcTransRestored = EnableLethalConfigTranslation != null && !EnableLethalConfigTranslation.Value;

            RegisterAdvancedLethalConfigItems();
            ExpandDebugSectionOnNextLoad = true;
            _pendingLethalConfigRefresh = true;

            if (fontRestored)
                OnFontChanged?.Invoke();
            if (hudRestored)
                OnHudLayoutChanged?.Invoke();
            if (keycapOrNameRestored)
            {
                Fonts.KeycapTypographyService.ResetCache();
                UI.PlayerNameCompatService.ResetSceneCache();
                Localization.LocalizationEngine.RefreshAllSceneTexts();
            }
            if (lcTransRestored)
                Localization.LocalizationEngine.ReloadWithCustomAndRefresh();

            UI.CustomReloadToast.Show("已展开 [04 进阶调试 / Debug] 专项调试区", isWarning: false);
        }
        else
        {
            RemoveAdvancedLethalConfigItems();
            UnbindAdvancedDebugEntries(_config);
            ExpandDebugSectionOnNextLoad = false;
            _pendingLethalConfigRefresh = true;
            UI.CustomReloadToast.Show("已收起 [04 进阶调试 / Debug]（临时恢复默认，重新展开可找回你的自定义值）", isWarning: false, durationSeconds: 5f);
        }
    }

    /// <summary>
    /// Refreshes an active LethalConfig panel 1 frame after toggling EnableAdvancedDebugConfig,
    /// avoiding mutations during ConfigMenu.OnApplyButtonClicked's component update loop.
    /// </summary>
    internal static void TickDeferredUiRefresh()
    {
        if (!_pendingLethalConfigRefresh || Plugin.IsShuttingDown)
            return;

        _pendingLethalConfigRefresh = false;
        TryRefreshOpenLethalConfigList();
    }

    private static Dictionary<ConfigDefinition, string>? GetOrphanedEntries(ConfigFile config)
    {
        try
        {
            var prop = typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Instance | BindingFlags.NonPublic);
            return prop?.GetValue(config) as Dictionary<ConfigDefinition, string>;
        }
        catch
        {
            return null;
        }
    }

    private static bool MigrateLegacyOrphanedEntries(ConfigFile config, out bool touched)
    {
        touched = false;
        bool hasCustomDebugOverride = false;
        var orphans = GetOrphanedEntries(config);
        if (orphans == null || orphans.Count == 0)
            return false;

        for (int i = 0; i < LegacyMigrationMap.Length; i++)
        {
            var m = LegacyMigrationMap[i];
            var oldDef = new ConfigDefinition(m.OldSection, m.OldKey);
            if (!orphans.TryGetValue(oldDef, out string rawVal))
                continue;

            orphans.Remove(oldDef);
            touched = true;

            var newDef = new ConfigDefinition(m.NewSection, m.NewKey);
            if (!m.IsDebug)
            {
                if (!orphans.ContainsKey(newDef))
                    orphans[newDef] = rawVal;
            }
            else if (!IsDefaultRawValue(rawVal, m.DefaultValue))
            {
                hasCustomDebugOverride = true;
                if (!orphans.ContainsKey(newDef))
                    orphans[newDef] = rawVal;
            }
        }

        return hasCustomDebugOverride;
    }

    private static bool PruneDefaultDebugOrphans(ConfigFile config, bool removeAllDebugOrphans = false)
    {
        var orphans = GetOrphanedEntries(config);
        if (orphans == null || orphans.Count == 0)
            return false;

        bool changed = false;
        for (int i = 0; i < DebugKeyDefaults.Length; i++)
        {
            var (key, defVal) = DebugKeyDefaults[i];
            var def = new ConfigDefinition(SectionDebug, key);
            if (!orphans.TryGetValue(def, out string rawVal))
                continue;

            if (removeAllDebugOrphans || IsDefaultRawValue(rawVal, defVal))
            {
                orphans.Remove(def);
                changed = true;
            }
        }

        return changed;
    }

    private static bool IsDefaultRawValue(string? raw, string defaultValue)
    {
        string trimmed = raw?.Trim() ?? string.Empty;
        if (string.Equals(trimmed, defaultValue, StringComparison.OrdinalIgnoreCase))
            return true;

        if (float.TryParse(defaultValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float defNum) &&
            float.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out float curNum))
        {
            return Math.Abs(curNum - defNum) < 0.001f;
        }

        return false;
    }

    public static void TriggerInteractiveCustomReload(string? pluginRoot = null)
    {
        string root = string.IsNullOrEmpty(pluginRoot) ? _pluginRoot : pluginRoot!;
        if (!EnableCustomLocales.Value)
        {
            UI.CustomReloadToast.Show(
                "自定义词库开关未开启！请先开启 [03 自定义与调试] 中的「启用自定义与扩展词库」",
                isWarning: true,
                durationSeconds: 5.5f);
            return;
        }

        string dir = Path.Combine(BepInEx.Paths.ConfigPath, "LethalChinese", "custom");
        Localization.CustomLocaleLoader.EnsureCustomFolderScaffold(dir, root);

        Localization.LocalizationEngine.SetCustomLocalesDir(dir);
        Localization.LocalizationEngine.SetPluginAddonDirs(
            Localization.CustomLocaleLoader.DiscoverPluginAddonDirs(BepInEx.Paths.PluginPath, root));
        Localization.LocalizationEngine.ReloadWithCustomAndRefresh(writeDiagnosticReport: true);

        var s = Localization.LocalizationEngine.LastCustomSummary;
        Plugin.Log.LogInfo(
            $"[Locale] Hot-reloaded locales (customFiles={s.LoadedFiles}, skipped={s.SkippedFiles}, errors={s.ErrorFiles}, errorIssues={s.ErrorIssueCount}, entries={s.TotalEntries}).");

        if (s.ErrorFiles > 0 || s.ErrorIssueCount > 0)
        {
            string firstDetail = string.Empty;
            for (int i = 0; i < s.Issues.Count; i++)
            {
                if (s.Issues[i].IsError)
                {
                    var iss = s.Issues[i];
                    firstDetail = $"\n首条：{Path.GetFileName(iss.File)}:第 {iss.Line} 行 {iss.Message}";
                    break;
                }
            }
            UI.CustomReloadToast.Show(
                $"词库已重载，但发现 {Math.Max(s.ErrorFiles, 1)} 个文件含语法/正则错误（详见 custom/{Localization.CustomLocaleLoader.DiagnosticReportFileName}）{firstDetail}",
                isWarning: true,
                durationSeconds: 7f);
        }
        else if (s.LoadedFiles > 0)
        {
            string skipHint = s.SkippedFiles > 0 ? $"，按条件跳过 {s.SkippedFiles} 个" : "";
            UI.CustomReloadToast.Show(
                $"词库已重载：已加载 {s.LoadedFiles} 个自定义/扩展模块（+{s.TotalEntries} 条{skipHint}）",
                isWarning: false);
        }
        else
        {
            UI.CustomReloadToast.Show(
                $"词库已重载（当前无自定义模块，内置 {Localization.LocalizationEngine.ExactCount} 条）",
                isWarning: false);
        }
    }

    public static void OpenCustomLocalesFolder(string? pluginRoot = null)
    {
        string dir = Path.Combine(BepInEx.Paths.ConfigPath, "LethalChinese", "custom");
        try
        {
            string root = string.IsNullOrEmpty(pluginRoot) ? _pluginRoot : pluginRoot!;
            Localization.CustomLocaleLoader.EnsureCustomFolderScaffold(dir, root);
            Process.Start(new ProcessStartInfo
            {
                FileName = dir,
                UseShellExecute = true
            });
            UI.CustomReloadToast.Show("已打开自定义词库目录（示例模板与无源码 AI 指南已同步就绪）", isWarning: false);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Config] Failed to open custom folder: {ex.Message}");
            try { UnityEngine.GUIUtility.systemCopyBuffer = dir; } catch { }
            UI.CustomReloadToast.Show($"无法自动打开目录，已复制完整路径到剪贴板：{dir}", isWarning: true, durationSeconds: 6f);
        }
    }

    public static List<string> DiscoverFontFiles(string pluginRoot)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".ttf", ".otf", ".ttc" };

        void ScanDir(string? dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;
            try
            {
                foreach (var path in Directory.GetFiles(dir))
                {
                    if (!extensions.Contains(Path.GetExtension(path)))
                        continue;
                    string fn = Path.GetFileName(path);
                    if (seen.Add(fn))
                        result.Add(fn);
                }
            }
            catch { }
        }

        ScanDir(Path.Combine(BepInEx.Paths.ConfigPath, "LethalChinese", "fonts"));
        ScanDir(Path.Combine(pluginRoot, "assets", "fonts"));
        string? parent = Directory.GetParent(pluginRoot)?.FullName;
        if (!string.IsNullOrEmpty(parent))
            ScanDir(Path.Combine(parent!, "assets", "fonts"));

        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    private static MethodInfo? GetLethalConfigAddMethod(out bool takesAssembly)
    {
        takesAssembly = false;
        var managerType = FindType("LethalConfig.LethalConfigManager");
        var baseItemType = FindType("LethalConfig.ConfigItems.BaseConfigItem");
        if (managerType == null || baseItemType == null)
            return null;

        var m2 = managerType.GetMethod(
            "AddConfigItem",
            BindingFlags.Public | BindingFlags.Static,
            null,
            new[] { baseItemType, typeof(Assembly) },
            null);
        if (m2 != null)
        {
            takesAssembly = true;
            return m2;
        }

        return managerType.GetMethod(
            "AddConfigItem",
            BindingFlags.Public | BindingFlags.Static,
            null,
            new[] { baseItemType },
            null);
    }

    private static void InvokeAddConfigItem(MethodInfo addConfigItem, bool takesAssembly, object item)
    {
        if (takesAssembly)
            addConfigItem.Invoke(null, new[] { item, typeof(Plugin).Assembly });
        else
            addConfigItem.Invoke(null, new[] { item });
    }

    private static void TryRegisterLethalConfig(List<string> availableFonts, string pluginRoot)
    {
        try
        {
            var addConfigItem = GetLethalConfigAddMethod(out bool takesAssembly);
            if (addConfigItem == null)
                return;

            _lethalConfigAvailable = true;

            // [01 基础 / General]
            TryAddEnumDropdown(addConfigItem, takesAssembly, Variant, requiresRestart: false);
            TryAddTextDropdown(addConfigItem, takesAssembly, FontName, availableFonts, requiresRestart: false);
            TryAddEnumDropdown(addConfigItem, takesAssembly, MoonStyle, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableChineseTerminalCommands, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnablePinyinInitialsCommands, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableModpackCompat, requiresRestart: false);

            // [02 贴图 / Textures] — sub-toggles dim when master switch is off
            object? textureMasterGate = CreateCanModifyDelegate(
                () => EnableWeatheredTextures?.Value == true,
                Localization.ChineseVariantConverter.ApplyVariant("请先开启贴图汉化总开关（EnableWeatheredTextures）并点击 Apply"));
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableWeatheredTextures, requiresRestart: true);
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableCruiserTextures, requiresRestart: true, textureMasterGate);
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableItemPropTextures, requiresRestart: true, textureMasterGate);
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableShipAndSignTextures, requiresRestart: true, textureMasterGate);
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableHudAndCutsceneTextures, requiresRestart: true, textureMasterGate);

            // [03 自定义与调试 / Custom & Debug]
            // Pass Simplified literals so LethalConfigLoadConfigsPostfix can convert to Traditional dynamically
            // while preserving Simplified originals in OriginalTextMap for clean TW -> CN live switching.
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableCustomLocales, requiresRestart: false);
            TryAddTextInputField(addConfigItem, takesAssembly, ReloadCustomLocalesKey, requiresRestart: false);
            TryAddGenericButton(addConfigItem, takesAssembly,
                SectionCustom,
                "Open Custom Folder",
                "打开自定义汉化目录（BepInEx/config/LethalChinese/custom/），内含示例模板与无源码 AI 指南 _AI_LOCALIZATION_GUIDE.md。",
                "打开自定义词库目录",
                () => OpenCustomLocalesFolder(pluginRoot));
            TryAddGenericButton(addConfigItem, takesAssembly,
                SectionCustom,
                "Reload Custom Locales",
                "立即重载外置自定义与扩展词库、刷新当前界面与终端指令并输出行号诊断报告。",
                "重载自定义词库",
                () => TriggerInteractiveCustomReload(pluginRoot));
            TryAddBoolCheckbox(addConfigItem, takesAssembly, CollectMissing, requiresRestart: false);
            TryAddGenericButton(addConfigItem, takesAssembly,
                SectionCustom,
                "Export Missing Drafts",
                "将本局捕获到的未汉化词条按模组导出至 custom/_drafts/<ModID>.json（填完移到 custom/ 目录重载即生效）。",
                "按模组导出漏翻模板",
                () =>
                {
                    string dir = Path.Combine(BepInEx.Paths.ConfigPath, "LethalChinese", "custom");
                    Localization.CustomLocaleLoader.EnsureCustomFolderScaffold(dir, _pluginRoot);
                    var (files, count, _) = MissingText.ExportDraftsByMod(dir);
                    if (files == 0)
                        UI.CustomReloadToast.Show("暂未捕获到漏翻词条（请先开启上方 CollectMissing 并浏览英文界面）", isWarning: true);
                    else
                        UI.CustomReloadToast.Show($"已按模组导出 {files} 份草稿（共 {count} 条）至 custom/_drafts/", isWarning: false, durationSeconds: 5.5f);
                });
            TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableAdvancedDebugConfig, requiresRestart: false);

            // Prevent LethalConfig auto-generation from injecting duplicate or ungrouped entries
            ConfigureLethalConfigModMetadata();

            if (_advancedEntriesBound)
                RegisterAdvancedLethalConfigItems();

            Plugin.Log.LogInfo("[Config] Registered streamlined settings with LethalConfig.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Config] LethalConfig integration skipped: {ex.Message}");
        }
    }

    private static void ConfigureLethalConfigModMetadata()
    {
        try
        {
            object? mod = GetOurLethalConfigMod();
            if (mod == null)
                return;

            var modInfo = mod.GetType().GetField("ModInfo", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(mod);
            if (modInfo != null)
            {
                var descProp = modInfo.GetType().GetProperty("Description", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                descProp?.SetValue(modInfo, Localization.ChineseVariantConverter.ApplyVariant(
                    "LethalChinese — 轻量化 V81 简繁中文汉化、终端中文/首字母指令、分大类贴图开关与模块化自定义词库。"));
            }

            var skipList = mod.GetType().GetField("EntriesToSkipAutoGen", BindingFlags.Public | BindingFlags.Instance)?.GetValue(mod) as IList;
            var pathType = FindType("LethalConfig.AutoConfig.ConfigEntryPath");
            var pathCtor = pathType?.GetConstructor(new[] { typeof(string), typeof(string) });
            if (skipList != null && pathCtor != null)
                skipList.Add(pathCtor.Invoke(new object[] { "*", "*" }));
        }
        catch { }
    }

    private static void RegisterAdvancedLethalConfigItems()
    {
        if (!_lethalConfigAvailable || !_advancedEntriesBound || _advancedLethalConfigRegistered)
            return;

        try
        {
            var addConfigItem = GetLethalConfigAddMethod(out bool takesAssembly);
            if (addConfigItem == null)
                return;

            if (PerformanceLogDirectory != null)
                TryAddTextInputField(addConfigItem, takesAssembly, PerformanceLogDirectory, requiresRestart: true);
            if (EnableModCompat != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableModCompat, requiresRestart: true);
            if (EnableLethalConfigTranslation != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableLethalConfigTranslation, requiresRestart: false);
            if (ProtectManager != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, ProtectManager, requiresRestart: true);
            if (EnableHudLayoutAdjust != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableHudLayoutAdjust, requiresRestart: false);
            if (HandsFullInventoryGap != null)
                TryAddFloatSlider(addConfigItem, takesAssembly, HandsFullInventoryGap, requiresRestart: false);
            if (EnableNativeKeycapTypography != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableNativeKeycapTypography, requiresRestart: false);
            if (EnablePlayerNameCompat != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, EnablePlayerNameCompat, requiresRestart: false);
            if (EnableEastAsianAndEmojiFallback != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, EnableEastAsianAndEmojiFallback, requiresRestart: false);
            if (AutoFontDownload != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, AutoFontDownload, requiresRestart: true);
            if (PreferLocalSTKaiti != null)
                TryAddBoolCheckbox(addConfigItem, takesAssembly, PreferLocalSTKaiti, requiresRestart: true);
            if (LicensedFontUrl != null)
                TryAddTextInputField(addConfigItem, takesAssembly, LicensedFontUrl, requiresRestart: true);
            if (LicensedFontSHA256 != null)
                TryAddTextInputField(addConfigItem, takesAssembly, LicensedFontSHA256, requiresRestart: true);

            _advancedLethalConfigRegistered = true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Config] Registering debug LethalConfig items skipped: {ex.Message}");
        }
    }

    private static void RemoveAdvancedLethalConfigItems()
    {
        if (!_lethalConfigAvailable || !_advancedLethalConfigRegistered)
            return;

        try
        {
            object? mod = GetOurLethalConfigMod();
            var items = mod?.GetType().GetField("ConfigItems", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(mod) as IList;
            if (items != null)
            {
                PropertyInfo? sectionProp = null;
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    object? it = items[i];
                    if (it == null) continue;
                    sectionProp ??= it.GetType().GetProperty("Section", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    string? sec = sectionProp?.GetValue(it) as string;
                    if (string.Equals(sec, SectionDebug, StringComparison.Ordinal))
                        items.RemoveAt(i);
                }
            }
        }
        catch { }

        _advancedLethalConfigRegistered = false;
    }

    private static object? GetOurLethalConfigMod()
    {
        var managerType = FindType("LethalConfig.LethalConfigManager");
        var modsProp = managerType?.GetProperty("Mods", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (modsProp?.GetValue(null) is not IDictionary mods)
            return null;

        return mods.Contains(PluginInfo.Guid) ? mods[PluginInfo.Guid] : null;
    }

    private static void TryRefreshOpenLethalConfigList()
    {
        try
        {
            object? ourMod = GetOurLethalConfigMod();
            var listType = FindType("LethalConfig.MonoBehaviours.ConfigList");
            if (ourMod == null || listType == null)
                return;

            var activeList = UnityEngine.Object.FindObjectOfType(listType);
            if (activeList == null)
                return;

            var loadMethod = listType.GetMethod("LoadConfigsForMod", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            loadMethod?.Invoke(activeList, new[] { ourMod });
        }
        catch { }
    }

    private static object? CreateCanModifyDelegate(Func<bool> predicate, string disabledReason)
    {
        try
        {
            var baseOptsType = FindType("LethalConfig.ConfigItems.Options.BaseOptions");
            var delType = baseOptsType?.GetNestedType("CanModifyDelegate", BindingFlags.Public | BindingFlags.NonPublic);
            var resType = FindType("LethalConfig.ConfigItems.Options.CanModifyResult");
            if (delType == null || resType == null)
                return null;

            var trueMethod = resType.GetMethod("True", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            var falseMethod = resType.GetMethod("False", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
            if (trueMethod == null || falseMethod == null)
                return null;

            var predInvoke = typeof(Func<bool>).GetMethod(nameof(Func<bool>.Invoke))!;
            var cond = Expression.Call(Expression.Constant(predicate), predInvoke);
            var body = Expression.Condition(
                cond,
                Expression.Call(trueMethod),
                Expression.Call(falseMethod, Expression.Constant(disabledReason)));

            return Expression.Lambda(delType, body).Compile();
        }
        catch
        {
            return null;
        }
    }

    private static void TryAddBoolCheckbox(
        MethodInfo addConfigItem,
        bool takesAssembly,
        ConfigEntry<bool> entry,
        bool requiresRestart,
        object? canModifyDelegate = null)
    {
        var itemType = FindType("LethalConfig.ConfigItems.BoolCheckBoxConfigItem");
        if (itemType == null) return;

        if (canModifyDelegate != null)
        {
            var optsType = FindType("LethalConfig.ConfigItems.Options.BoolCheckBoxOptions");
            var optsCtor = optsType != null ? itemType.GetConstructor(new[] { typeof(ConfigEntry<bool>), optsType }) : null;
            if (optsType != null && optsCtor != null)
            {
                var opts = Activator.CreateInstance(optsType);
                optsType.GetProperty("RequiresRestart")?.SetValue(opts, requiresRestart);
                optsType.GetProperty("CanModifyCallback")?.SetValue(opts, canModifyDelegate);
                InvokeAddConfigItem(addConfigItem, takesAssembly, optsCtor.Invoke(new object[] { entry, opts! }));
                return;
            }
        }

        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<bool>), typeof(bool) });
        if (ctor == null) return;
        InvokeAddConfigItem(addConfigItem, takesAssembly, ctor.Invoke(new object[] { entry, requiresRestart }));
    }

    private static void TryAddEnumDropdown<TEnum>(MethodInfo addConfigItem, bool takesAssembly, ConfigEntry<TEnum> entry, bool requiresRestart)
        where TEnum : Enum
    {
        var genericType = FindType("LethalConfig.ConfigItems.EnumDropDownConfigItem`1");
        if (genericType == null) return;
        var itemType = genericType.MakeGenericType(typeof(TEnum));
        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<TEnum>), typeof(bool) });
        if (ctor == null) return;
        InvokeAddConfigItem(addConfigItem, takesAssembly, ctor.Invoke(new object[] { entry, requiresRestart }));
    }

    private static void TryAddTextDropdown(MethodInfo addConfigItem, bool takesAssembly, ConfigEntry<string> entry, List<string> values, bool requiresRestart)
    {
        var itemType = FindType("LethalConfig.ConfigItems.TextDropDownConfigItem");
        if (itemType == null || values.Count == 0) return;
        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<string>), typeof(bool) });
        if (ctor == null) return;
        InvokeAddConfigItem(addConfigItem, takesAssembly, ctor.Invoke(new object[] { entry, requiresRestart }));
    }

    private static void TryAddTextInputField(MethodInfo addConfigItem, bool takesAssembly, ConfigEntry<string> entry, bool requiresRestart)
    {
        var itemType = FindType("LethalConfig.ConfigItems.TextInputFieldConfigItem");
        if (itemType == null) return;
        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<string>), typeof(bool) });
        if (ctor == null) return;
        InvokeAddConfigItem(addConfigItem, takesAssembly, ctor.Invoke(new object[] { entry, requiresRestart }));
    }

    private static void TryAddFloatSlider(MethodInfo addConfigItem, bool takesAssembly, ConfigEntry<float> entry, bool requiresRestart)
    {
        var itemType = FindType("LethalConfig.ConfigItems.FloatSliderConfigItem");
        if (itemType == null) return;
        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<float>), typeof(bool) });
        if (ctor == null) return;
        InvokeAddConfigItem(addConfigItem, takesAssembly, ctor.Invoke(new object[] { entry, requiresRestart }));
    }

    private static void TryAddGenericButton(
        MethodInfo addConfigItem,
        bool takesAssembly,
        string section,
        string name,
        string description,
        string buttonText,
        Action onClick)
    {
        try
        {
            var itemType = FindType("LethalConfig.ConfigItems.GenericButtonConfigItem");
            if (itemType == null) return;
            var optsType = FindType("LethalConfig.ConfigItems.Options.GenericButtonOptions");
            var handlerType = optsType?.GetNestedType("GenericButtonHandler", BindingFlags.Public | BindingFlags.NonPublic)
                ?? itemType.GetNestedType("GenericButtonHandler", BindingFlags.Public | BindingFlags.NonPublic);
            if (handlerType == null) return;
            var del = Delegate.CreateDelegate(handlerType, onClick.Target, onClick.Method);
            var ctor = itemType.GetConstructor(new[] { typeof(string), typeof(string), typeof(string), typeof(string), handlerType });
            if (ctor == null) return;
            InvokeAddConfigItem(addConfigItem, takesAssembly, ctor.Invoke(new object[] { section, name, description, buttonText, del }));
        }
        catch { }
    }

    private static readonly Dictionary<string, Type?> TypeLookupCache = new(StringComparer.Ordinal);
    private static int _typeCacheAssemblyCount = -1;

    internal static Type? FindType(string fullName)
    {
        if (string.IsNullOrEmpty(fullName))
            return null;

        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        if (assemblies.Length != _typeCacheAssemblyCount)
        {
            if (TypeLookupCache.Count > 0)
            {
                List<string>? misses = null;
                foreach (var kv in TypeLookupCache)
                {
                    if (kv.Value == null)
                    {
                        misses ??= new List<string>();
                        misses.Add(kv.Key);
                    }
                }
                if (misses != null)
                {
                    for (int i = 0; i < misses.Count; i++)
                        TypeLookupCache.Remove(misses[i]);
                }
            }
            _typeCacheAssemblyCount = assemblies.Length;
        }

        if (TypeLookupCache.TryGetValue(fullName, out var cached))
            return cached;

        for (int i = 0; i < assemblies.Length; i++)
        {
            var t = assemblies[i].GetType(fullName, throwOnError: false);
            if (t != null)
            {
                TypeLookupCache[fullName] = t;
                return t;
            }
        }

        TypeLookupCache[fullName] = null;
        return null;
    }

    internal static void ClearTypeCache()
    {
        TypeLookupCache.Clear();
        _typeCacheAssemblyCount = -1;
    }
}
