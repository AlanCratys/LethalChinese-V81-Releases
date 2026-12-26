using System.Diagnostics;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using LethalChinese.Compat;
using LethalChinese.Config;
using LethalChinese.Fonts;
using LethalChinese.Localization;
using LethalChinese.Patches;
using LethalChinese.Textures;
using LethalChinese.UI;

namespace LethalChinese;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
public sealed class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log { get; private set; } = null!;
    internal static Harmony HarmonyInstance { get; private set; } = null!;
    internal static bool IsShuttingDown { get; private set; }

    private void Awake()
    {
        var sw = Stopwatch.StartNew();
        Log = Logger;
        IsShuttingDown = false;

        string pluginRoot = Path.GetDirectoryName(Info.Location) ?? Paths.PluginPath;
        HarmonyInstance = new Harmony(PluginInfo.Guid);

        LethalChineseConfig.Initialize(Config, pluginRoot);
        // The game can remove visible loader objects before the first menu.
        // Mirror the loader's protection for this session without rewriting BepInEx.cfg.
        if (LethalChineseConfig.ProtectManager.Value &&
            (gameObject.hideFlags & UnityEngine.HideFlags.HideAndDontSave) != UnityEngine.HideFlags.HideAndDontSave)
        {
            gameObject.hideFlags |= UnityEngine.HideFlags.HideAndDontSave;
            Log.LogInfo("[Startup] Protected the shared BepInEx manager for this session.");
        }

        ModCompatRegistry.DetectInstalledMods();
        string? customLocalesDir = LethalChineseConfig.EnableCustomLocales.Value
            ? Path.Combine(Paths.ConfigPath, "LethalChinese", "custom")
            : null;
        LocalizationEngine.Initialize(pluginRoot, customLocalesDir);
        FontEngine.Initialize(pluginRoot);
        HudLayoutService.Initialize();
        CorePatches.Install(HarmonyInstance);
        ModCompatHooks.InstallStartupHooks(HarmonyInstance);
        if (LethalChineseConfig.EnableWeatheredTextures.Value &&
            Directory.Exists(Path.Combine(pluginRoot, "assets", "textures")))
        {
            TextureEngine.Initialize(pluginRoot);
            RadiationWarningService.Initialize(pluginRoot);
            UiOverlayTextureService.Initialize(pluginRoot);
            StartupSplashService.Initialize(this, pluginRoot);
        }

        sw.Stop();
        Log.LogInfo(
            $"{PluginInfo.Name} v{PluginInfo.Version} initialized in {sw.ElapsedMilliseconds} ms " +
            $"(exact={LocalizationEngine.ExactCount}, regex={LocalizationEngine.RegexCount}, " +
            $"variant={LethalChineseConfig.Variant.Value}, font={LethalChineseConfig.FontName.Value}).");
    }

    private void Start()
    {
        // Re-probe plugins loaded alphabetically after ALAN_TEAM.LethalChinese so on-demand mod packs & late compat hooks activate!
        ModCompatRegistry.RefreshInstalledModsIfChanged();
        ModCompatHooks.InstallLobbyPasswordHooks(HarmonyInstance);
        ModCompatHooks.EnsureLateStartupHooks(HarmonyInstance);
        ChatImeCompat.EnsureLateCompatHooks(HarmonyInstance);
        PerformanceLog.Start(Config.Bind("Diagnostics", "PerformanceLogDirectory", "",
            "Local CSV output folder. Empty disables diagnostics. Restart after changing.\n[中文] （本地性能诊断，修改后重启生效，默认留空禁用）帧耗时 CSV 日志输出目录；填入有效文件夹路径后启用本地性能采样，留空则不采集。").Value);
    }

    private void Update()
    {
        StartupFont.Tick();
        MissingText.Flush();
        PerformanceLog.Tick();
        TextureEngine.Tick();
        FontEngine.TickPrewarm();
    }

    private void OnDestroy()
    {
        IsShuttingDown = true;
        CorePatches.Shutdown();
        FontEngine.ShutdownPrewarm();
        MissingText.Flush(force: true);
        PerformanceLog.Stop();
        ChatImeCompat.Shutdown();
        UiProtectionRegistry.Clear();
        InteractiveTerminalCompat.ClearCache();
        LethalChineseConfig.ClearTypeCache();
        KeycapTypographyService.ResetCache();
        PlayerNameCompatService.ResetSceneCache();
        TextureEngine.Shutdown();
        RadiationWarningService.Shutdown();
        UiOverlayTextureService.Shutdown();
        StartupSplashService.Shutdown();
        EndGameUiService.Shutdown();
    }
}
