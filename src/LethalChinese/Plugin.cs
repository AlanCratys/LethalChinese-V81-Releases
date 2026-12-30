using System;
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
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace LethalChinese;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
public sealed class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log { get; private set; } = null!;
    internal static Harmony HarmonyInstance { get; private set; } = null!;
    internal static bool IsShuttingDown { get; private set; }
    private string _pluginRoot = string.Empty;
    private string _cachedReloadKeyText = string.Empty;
    private Key _cachedReloadKey = Key.None;

    private void Awake()
    {
        var sw = Stopwatch.StartNew();
        Log = Logger;
        IsShuttingDown = false;

        string pluginRoot = Path.GetDirectoryName(Info.Location) ?? Paths.PluginPath;
        _pluginRoot = pluginRoot;
        HarmonyInstance = new Harmony(PluginInfo.Guid);

        LethalChineseConfig.Initialize(Config, pluginRoot);
        // The game can remove visible loader objects before the first menu.
        // Mirror the loader's protection for this session without rewriting BepInEx.cfg.
        if (LethalChineseConfig.IsProtectManagerEnabled &&
            (gameObject.hideFlags & UnityEngine.HideFlags.HideAndDontSave) != UnityEngine.HideFlags.HideAndDontSave)
        {
            gameObject.hideFlags |= UnityEngine.HideFlags.HideAndDontSave;
            Log.LogInfo("[Startup] Protected the shared BepInEx manager for this session.");
        }

        ModCompatRegistry.DetectInstalledMods();
        string? customLocalesDir = LethalChineseConfig.EnableCustomLocales.Value
            ? Path.Combine(Paths.ConfigPath, "LethalChinese", "custom")
            : null;
        if (!string.IsNullOrEmpty(customLocalesDir))
            CustomLocaleLoader.EnsureCustomFolderScaffold(customLocalesDir!, pluginRoot);

        var addonDirs = LethalChineseConfig.EnableCustomLocales.Value
            ? CustomLocaleLoader.DiscoverPluginAddonDirs(Paths.PluginPath, pluginRoot)
            : null;
        LocalizationEngine.Initialize(pluginRoot, customLocalesDir, addonDirs);
        FontEngine.Initialize(pluginRoot);
        HudLayoutService.Initialize();
        CorePatches.Install(HarmonyInstance);
        ModCompatHooks.InstallStartupHooks(HarmonyInstance);
        if (LethalChineseConfig.IsAnyTextureEnabled &&
            Directory.Exists(Path.Combine(pluginRoot, "assets", "textures")))
        {
            TextureEngine.Initialize(pluginRoot);
            if (LethalChineseConfig.IsHudAndCutsceneTexturesEnabled)
            {
                RadiationWarningService.Initialize(pluginRoot);
                UiOverlayTextureService.Initialize(pluginRoot);
                StartupSplashService.Initialize(this, pluginRoot);
            }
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
        PerformanceLog.Start(LethalChineseConfig.PerformanceLogDirectoryValue);
    }

    private void Update()
    {
        StartupFont.Tick();
        MissingText.Flush();
        PerformanceLog.Tick();
        TextureEngine.Tick();
        FontEngine.TickPrewarm();
        CustomReloadToast.Tick();
        LethalChineseConfig.TickDeferredUiRefresh();
        PollReloadHotkey();
    }

    private void PollReloadHotkey()
    {
        var entry = LethalChineseConfig.ReloadCustomLocalesKey;
        if (entry == null)
            return;

        string raw = entry.Value?.Trim() ?? string.Empty;
        if (!string.Equals(raw, _cachedReloadKeyText, StringComparison.Ordinal))
        {
            bool wasInitialized = _cachedReloadKeyText.Length > 0 || _cachedReloadKey != Key.None;
            _cachedReloadKeyText = raw;
            if (string.IsNullOrEmpty(raw))
            {
                _cachedReloadKey = Key.None;
            }
            else if (IsValidKeyName(raw, out var parsed))
            {
                _cachedReloadKey = parsed;
            }
            else
            {
                _cachedReloadKey = Key.None;
                Log.LogWarning($"[Config] Invalid ReloadCustomLocalesKey '{raw}'. Use a Unity InputSystem Key name like F8 or F9.");
                if (wasInitialized || UnityEngine.Time.unscaledTime > 2f)
                    CustomReloadToast.Show($"热重载快捷键无效：「{raw}」，请填写如 F8 / F9 等有效键名", isWarning: true, durationSeconds: 5.5f);
            }
        }

        if (_cachedReloadKey == Key.None)
            return;

        // Ignore reload hotkey while the player is typing into chat, terminal, or any TMP_InputField!
        if (IsUserTypingInInput())
            return;

        var kb = Keyboard.current;
        if (kb == null)
            return;

        try
        {
            KeyControl? ctrl = kb[_cachedReloadKey];
            if (ctrl != null && ctrl.wasPressedThisFrame)
                LethalChineseConfig.TriggerInteractiveCustomReload(_pluginRoot);
        }
        catch (Exception ex)
        {
            Log.LogWarning($"[Config] Reload hotkey '{_cachedReloadKey}' unavailable ({ex.Message}); disabled until changed.");
            _cachedReloadKey = Key.None;
        }
    }

    private static bool IsValidKeyName(string raw, out Key parsed)
    {
        parsed = Key.None;
        if (string.IsNullOrEmpty(raw))
            return false;

        // Reject raw integer strings like "999" or "1" (Enum.TryParse accepts numbers and maps 1 -> Space / 999 -> invalid Key!)
        char first = raw[0];
        if (first == '-' || first == '+' || (first >= '0' && first <= '9'))
            return false;

        return Enum.TryParse<Key>(raw, ignoreCase: true, out parsed) &&
               parsed != Key.None &&
               Enum.IsDefined(typeof(Key), parsed);
    }

    private static bool IsUserTypingInInput()
    {
        try
        {
            if (HUDManager.Instance?.chatTextField != null && HUDManager.Instance.chatTextField.isFocused)
                return true;
            var localPlayer = GameNetworkManager.Instance?.localPlayerController;
            if (localPlayer != null && localPlayer.inTerminalMenu)
                return true;
            var sel = EventSystem.current?.currentSelectedGameObject;
            if (sel != null)
            {
                var tmpInput = sel.GetComponent<TMP_InputField>();
                if (tmpInput != null && tmpInput.isFocused)
                    return true;
                var uguiInput = sel.GetComponent<UnityEngine.UI.InputField>();
                if (uguiInput != null && uguiInput.isFocused)
                    return true;
            }
        }
        catch { }
        return false;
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
        CustomReloadToast.Shutdown();
    }
}
