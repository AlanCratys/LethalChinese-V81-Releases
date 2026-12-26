using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

    public static ConfigEntry<ChineseVariant> Variant { get; private set; } = null!;
    public static ConfigEntry<bool> CollectMissing { get; private set; } = null!;
    public static ConfigEntry<string> FontName { get; private set; } = null!;
    public static ConfigEntry<MoonNameStyle> MoonStyle { get; private set; } = null!;
    public static ConfigEntry<bool> EnableWeatheredTextures { get; private set; } = null!;
    public static ConfigEntry<bool> ProtectManager { get; private set; } = null!;
    public static ConfigEntry<bool> EnableModCompat { get; private set; } = null!;
    public static ConfigEntry<bool> EnableModpackCompat { get; private set; } = null!;
    public static ConfigEntry<bool> EnableLethalConfigTranslation { get; private set; } = null!;
    public static ConfigEntry<bool> EnableCustomLocales { get; private set; } = null!;
    public static ConfigEntry<bool> EnableEastAsianAndEmojiFallback { get; private set; } = null!;
    public static ConfigEntry<bool> EnablePlayerNameCompat { get; private set; } = null!;
    public static ConfigEntry<bool> EnableHudLayoutAdjust { get; private set; } = null!;
    public static ConfigEntry<float> HandsFullInventoryGap { get; private set; } = null!;
    public static ConfigEntry<bool> EnableNativeKeycapTypography { get; private set; } = null!;

    public static event Action? OnLanguageChanged;
    public static event Action? OnFontChanged;
    public static event Action? OnHudLayoutChanged;

    public static bool IsTraditional => Variant != null && Variant.Value == ChineseVariant.Traditional;

    public static void Initialize(ConfigFile config, string pluginRoot)
    {
        var availableFonts = DiscoverFontFiles(pluginRoot);
        availableFonts.Insert(0, "AutoKai");
        availableFonts.Insert(0, "SystemDefault");
        CollectMissing = config.Bind("Diagnostics", "CollectMissing", false,
            "（仅客户端诊断，默认 false）开启后在日志之外单独生成未汉化补充报告 BepInEx/config/LethalChinese.missing-report.json，按原版（vanilla）与模组（mod:<插件ID>）分类并附带可直接填写的翻译模板，方便提交到 GitHub Issue 协助补充汉化（自动过滤玩家昵称、聊天、敏感词与预制体占位符）；关闭后零开销不生成。");
        Variant = config.Bind(
            "01 外观与语言 / Appearance",
            "ChineseVariant",
            ChineseVariant.Simplified,
            "（仅客户端，实时生效，默认 Simplified）中文简繁切换：Simplified=简体中文，Traditional=繁體中文。");

        FontName = config.Bind(
            "01 外观与语言 / Appearance",
            "FontFileName",
            DefaultFontName,
            new ConfigDescription(
                "（仅客户端，默认 WenKaiV81-Regular.ttf）新配置使用随包精简离线楷体（覆盖简繁常用字与全部译文），无需下载。AutoKai 启动时优先使用本机华文楷体，缺失时使用授权源或完整版霞鹜文楷；SystemDefault 使用系统默认字体；也可选择 assets/fonts/ 中放入的 .ttf/.otf/.ttc 字体。切换普通字体实时生效，切回 AutoKai 后重启生效。",
                availableFonts.Count > 0 ? new AcceptableValueList<string>(availableFonts.ToArray()) : null));

        MoonStyle = config.Bind(
            "01 外观与语言 / Appearance",
            "MoonNameStyle",
            MoonNameStyle.EnglishFirst,
            "（仅客户端，实时生效，默认 EnglishFirst）星球名称显示格式：EnglishFirst=英文优先如 41 Experimentation (实验)，ChineseOnly=纯中文如 41 实验。");

        EnableWeatheredTextures = config.Bind(
            "02 贴图与视觉 / Visuals",
            "EnableWeatheredTextures",
            true,
            "（仅客户端，修改后重启生效，默认 true）开启后启用写实工业做旧中文标牌贴图（基于 HDRP/Lit 材质，正确接收光照与阴影，无自发光）；关闭后保持游戏原版英文贴图。");

        ProtectManager = config.Bind(
            "03 第三方模组兼容 / ModCompat",
            "ProtectManager",
            true,
            "启动时保护共用的 BepInEx 管理对象，防止进入菜单时汉化失效。关闭后沿用全局设置，重启生效。\nProtect the shared BepInEx manager during startup. Disable to follow BepInEx.cfg. Restart required.");

        EnableModCompat = config.Bind(
            "03 第三方模组兼容 / ModCompat",
            "EnableModCompat",
            true,
            "（仅客户端，修改后重启生效，默认 true）开启后启用基础第三方模组兼容层（TerminalFormatter、LethalSponge、LobbyImprovements 等 PURE 基准挂钩）；关闭后停用额外兼容挂钩。");

        EnableModpackCompat = config.Bind(
            "03 第三方模组兼容 / ModCompat",
            "EnableModpackCompat",
            false,
            "（仅客户端，默认 false，词库与界面实时生效；部分整合包挂钩需重启）关闭时仅加载原版与 PURE 基础基准内容，未启用词库区块直接跳过不占内存与性能；开启后加载已适配的整合包与扩展玩法模组内容（含 LITE_V81、后期飞船升级、随机事件、应急骰子、动作商店、猎杀/员工任务、怪物扩展、多天气与自动生成配置说明等）。");

        EnableLethalConfigTranslation = config.Bind(
            "03 第三方模组兼容 / ModCompat",
            "EnableLethalConfigTranslation",
            true,
            "（仅客户端，实时生效，默认 true）开启后自动翻译 LethalConfig 模组配置界面中的常见英文条目（无需安装 GameTranslator）；关闭后保留英文原样。");

        EnableCustomLocales = config.Bind(
            "03 第三方模组兼容 / ModCompat",
            "EnableCustomLocales",
            true,
            "（仅客户端，默认 true）开启后自动加载 BepInEx/config/LethalChinese/custom/ 目录下的玩家/整合包自定义 JSON/CFG 汉化补丁（繁体专用覆盖可放 custom/zh-TW/），支持在配置面板内一键热重载。");

        EnableEastAsianAndEmojiFallback = config.Bind(
            "04 字体与名称兼容 / Fonts & Names",
            "EnableEastAsianAndEmojiFallback",
            true,
            "（仅客户端，实时生效，默认 true）开启后追加日文、韩文、CJK 扩展生僻字与系统符号/Emoji 回退字体，减少联机昵称与聊天方框乱码；关闭后仅使用主字体与游戏默认回退。");

        EnablePlayerNameCompat = config.Bind(
            "04 字体与名称兼容 / Fonts & Names",
            "EnablePlayerNameCompat",
            true,
            "（仅客户端，默认 true）开启后对头顶名牌、暂停菜单船员列表、观战、结算与房间列表中的玩家昵称应用防裁切与字体材质治理；关闭后恢复原版昵称渲染。");

        EnableHudLayoutAdjust = config.Bind(
            "05 界面排版优化 / HUD Layout",
            "EnableHudLayoutAdjust",
            true,
            "（仅客户端，实时生效，默认 true）开启后自动将「双手已满」与聊天输入提示上移到物品栏上方，避免中文字形与底部快捷栏重叠；关闭后恢复原版位置。");

        HandsFullInventoryGap = config.Bind(
            "05 界面排版优化 / HUD Layout",
            "HandsFullInventoryGap",
            14f,
            new ConfigDescription(
                "（仅客户端，实时生效，范围 0~60 像素，默认 14）「双手已满」提示与底部物品栏顶部的垂直间距（需 EnableHudLayoutAdjust 开启）。",
                new AcceptableValueRange<float>(0f, 60f)));

        EnableNativeKeycapTypography = config.Bind(
            "05 界面排版优化 / HUD Layout",
            "EnableNativeKeycapTypography",
            true,
            "（仅客户端，默认 true）开启后让交互提示中的 [E]/[G]/[TAB] 等键帽保持游戏原生像素字体与紧凑间距，避免被中文字体拉宽变形；关闭后与正文统一使用中文字体。");

        Variant.SettingChanged += (_, _) => OnLanguageChanged?.Invoke();
        MoonStyle.SettingChanged += (_, _) => OnLanguageChanged?.Invoke();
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
        EnableLethalConfigTranslation.SettingChanged += (_, _) =>
        {
            if (Plugin.IsShuttingDown)
                return;
            if (EnableLethalConfigTranslation.Value && Plugin.HarmonyInstance != null)
                Compat.ModCompatHooks.EnsureLethalConfigHooks(Plugin.HarmonyInstance);
            Localization.LocalizationEngine.ReloadWithCustomAndRefresh();
        };
        EnableCustomLocales.SettingChanged += (_, _) =>
        {
            if (Plugin.IsShuttingDown)
                return;
            string? dir = EnableCustomLocales.Value
                ? Path.Combine(BepInEx.Paths.ConfigPath, "LethalChinese", "custom")
                : null;
            Localization.LocalizationEngine.SetCustomLocalesDir(dir);
            Localization.LocalizationEngine.ReloadWithCustomAndRefresh();
        };
        FontName.SettingChanged += (_, _) => OnFontChanged?.Invoke();
        EnableEastAsianAndEmojiFallback.SettingChanged += (_, _) => OnFontChanged?.Invoke();
        EnableHudLayoutAdjust.SettingChanged += (_, _) => OnHudLayoutChanged?.Invoke();
        HandsFullInventoryGap.SettingChanged += (_, _) => OnHudLayoutChanged?.Invoke();

        Fonts.StartupFont.Initialize(config, pluginRoot, FontName.Value == "AutoKai");
        TryRegisterLethalConfig(availableFonts);
    }

    public static List<string> DiscoverFontFiles(string pluginRoot)
    {
        var result = new List<string>();
        var fontsDir = Path.Combine(pluginRoot, "assets", "fonts");
        if (!Directory.Exists(fontsDir))
            return result;

        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".ttf", ".otf", ".ttc" };
        foreach (var path in Directory.GetFiles(fontsDir))
        {
            if (extensions.Contains(Path.GetExtension(path)))
                result.Add(Path.GetFileName(path));
        }

        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    private static void TryRegisterLethalConfig(List<string> availableFonts)
    {
        try
        {
            var managerType = FindType("LethalConfig.LethalConfigManager");
            if (managerType == null)
                return;

            var addConfigItem = managerType.GetMethod(
                "AddConfigItem",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { FindType("LethalConfig.ConfigItems.BaseConfigItem")! },
                null);

            if (addConfigItem == null)
                return;

            var setDesc = managerType.GetMethod("SetModDescription", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
            setDesc?.Invoke(null, new object[] { "LethalChinese — 轻量化独立中文汉化、简繁切换、精选字体与主流模组兼容。" });

            TryAddEnumDropdown(addConfigItem, Variant, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, Fonts.StartupFont.Download, requiresRestart: true);
            TryAddBoolCheckbox(addConfigItem, CollectMissing, requiresRestart: false);
            TryAddTextDropdown(addConfigItem, FontName, availableFonts, requiresRestart: false);
            TryAddEnumDropdown(addConfigItem, MoonStyle, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, EnableWeatheredTextures, requiresRestart: true);
            TryAddBoolCheckbox(addConfigItem, ProtectManager, requiresRestart: true);
            TryAddBoolCheckbox(addConfigItem, EnableModCompat, requiresRestart: true);
            TryAddBoolCheckbox(addConfigItem, EnableModpackCompat, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, EnableLethalConfigTranslation, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, EnableCustomLocales, requiresRestart: false);
            TryAddGenericButton(addConfigItem,
                "03 第三方模组兼容 / ModCompat",
                "Reload Custom Locales",
                "立即重载外置自定义词库并刷新当前界面文本（目录：BepInEx/config/LethalChinese/custom/）。",
                "重载词库",
                () =>
                {
                    string? dir = EnableCustomLocales.Value
                        ? Path.Combine(BepInEx.Paths.ConfigPath, "LethalChinese", "custom")
                        : null;
                    Localization.LocalizationEngine.SetCustomLocalesDir(dir);
                    int loaded = Localization.LocalizationEngine.ReloadWithCustomAndRefresh();
                    Plugin.Log.LogInfo($"[Locale] Hot-reloaded locales via LethalConfig button (custom entries={loaded}).");
                });
            TryAddBoolCheckbox(addConfigItem, EnableEastAsianAndEmojiFallback, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, EnablePlayerNameCompat, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, EnableHudLayoutAdjust, requiresRestart: false);
            TryAddFloatSlider(addConfigItem, HandsFullInventoryGap, requiresRestart: false);
            TryAddBoolCheckbox(addConfigItem, EnableNativeKeycapTypography, requiresRestart: false);

            Plugin.Log.LogInfo("[Config] Registered live settings with LethalConfig.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Config] LethalConfig integration skipped: {ex.Message}");
        }
    }

    private static void TryAddBoolCheckbox(MethodInfo addConfigItem, ConfigEntry<bool> entry, bool requiresRestart)
    {
        var itemType = FindType("LethalConfig.ConfigItems.BoolCheckBoxConfigItem");
        if (itemType == null) return;
        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<bool>), typeof(bool) });
        if (ctor == null) return;
        var item = ctor.Invoke(new object[] { entry, requiresRestart });
        addConfigItem.Invoke(null, new[] { item });
    }

    private static void TryAddEnumDropdown<TEnum>(MethodInfo addConfigItem, ConfigEntry<TEnum> entry, bool requiresRestart)
        where TEnum : Enum
    {
        var genericType = FindType("LethalConfig.ConfigItems.EnumDropDownConfigItem`1");
        if (genericType == null) return;
        var itemType = genericType.MakeGenericType(typeof(TEnum));
        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<TEnum>), typeof(bool) });
        if (ctor == null) return;
        var item = ctor.Invoke(new object[] { entry, requiresRestart });
        addConfigItem.Invoke(null, new[] { item });
    }

    private static void TryAddTextDropdown(MethodInfo addConfigItem, ConfigEntry<string> entry, List<string> values, bool requiresRestart)
    {
        var itemType = FindType("LethalConfig.ConfigItems.TextDropDownConfigItem");
        if (itemType == null || values.Count == 0) return;

        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<string>), typeof(bool) });
        if (ctor == null) return;

        var item = ctor.Invoke(new object[] { entry, requiresRestart });
        addConfigItem.Invoke(null, new[] { item });
    }

    private static void TryAddFloatSlider(MethodInfo addConfigItem, ConfigEntry<float> entry, bool requiresRestart)
    {
        var itemType = FindType("LethalConfig.ConfigItems.FloatSliderConfigItem");
        if (itemType == null) return;

        var ctor = itemType.GetConstructor(new[] { typeof(ConfigEntry<float>), typeof(bool) });
        if (ctor == null) return;

        var item = ctor.Invoke(new object[] { entry, requiresRestart });
        addConfigItem.Invoke(null, new[] { item });
    }

    private static void TryAddGenericButton(
        MethodInfo addConfigItem,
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
            var handlerType = itemType.GetNestedType("GenericButtonHandler", BindingFlags.Public | BindingFlags.NonPublic);
            if (handlerType == null) return;
            var del = Delegate.CreateDelegate(handlerType, onClick.Target, onClick.Method);
            var ctor = itemType.GetConstructor(new[] { typeof(string), typeof(string), typeof(string), typeof(string), handlerType });
            if (ctor == null) return;
            var item = ctor.Invoke(new object[] { section, name, description, buttonText, del });
            addConfigItem.Invoke(null, new object[] { item });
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
            // Keep confirmed positive hits; only invalidate negative misses when new assemblies load.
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
