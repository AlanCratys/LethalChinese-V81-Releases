using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using GameNetcodeStuff;
using HarmonyLib;
using LethalChinese.Config;
using LethalChinese.Fonts;
using LethalChinese.Localization;
using LethalChinese.Patches;
using LethalChinese.Textures;
using LethalChinese.UI;
using TMPro;
using UnityEngine;

namespace LethalChinese.Compat;

/// <summary>
/// Pure-reflection compatibility hooks for popular community mods.
/// Split into startup hooks (Main Menu / Pause Menu / LethalConfig / InputUtils / LobbyImprovements / MoreCompany)
/// and in-game hooks (GeneralImprovements / OpenBodyCams / ShowLootOnPlanet / ShipLootCruiser / UISellTracker / ShotgunAmmoIndicator).
/// NEVER touches TerminalFormatter or TerminalUtils here (handled separately in TerminalFormatterCompat at Terminal.Start).
/// </summary>
internal static class ModCompatHooks
{
    private static bool _startupInstalled;
    private static bool _lethalConfigHooksInstalled;
    private static bool _lethalConfigFoldInstalled;
    private static bool _modpackStartupInstalled;
    private static bool _inGameInstalled;
    private static bool _modpackInGameInstalled;
    private static bool _fontUpdateFontHookInstalled;
    private static bool _lobbyPasswordHooksInstalled;
    private static FieldInfo? _lobbyKickReasonField;
    private static bool _lobbyKickFieldChecked;
    private static bool _inputUtilsLookedUp;
    private static FieldInfo? _inputUtilsLocaleEntriesField;
    private static IDictionary<string, string>? _installedInputUtilsLocale;
    private static bool _brutalUiFieldsChecked;
    private static FieldInfo? _brutalPanelTextField;
    private static FieldInfo? _brutalLetterField;
    private static bool _giTextCanvasChecked;
    private static PropertyInfo? _giTextCanvasProp;
    private static bool _obcTextRendererChecked;
    private static FieldInfo? _obcTextRendererField;
    private static bool _showLootFieldChecked;
    private static FieldInfo? _showLootTextMeshField;
    private static bool _shipLootCruiserFieldChecked;
    private static FieldInfo? _shipLootCruiserTextMeshField;
    private static bool _uiSellTrackerFieldsChecked;
    private static FieldInfo? _uiSellTrackerTextField;
    private static FieldInfo? _uiSellOvertimeTextField;
    private static bool _coronerDataFieldChecked;
    private static FieldInfo? _coronerLanguageDataField;
    private static string _currentLethalConfigModGuid = string.Empty;

    private static readonly Regex ShotgunAmmoRegex = new(
        @"^Fire\s*\(([^)]+)\)\s*\((ON|OFF)\)\s*:\s*(.+)$",
        RegexOptions.IgnoreCase);

    private static readonly Dictionary<string, string> InputUtilsLocaleOverrides = new(StringComparer.Ordinal)
    {
        ["Context.Global"] = "全局范围",
        ["Context.Local"] = "本地模式",
        ["OverridePriority.PreferGlobal"] = "优先使用全局绑定",
        ["OverridePriority.PreferLocal"] = "优先使用本地绑定",
        ["OverridePriority.GlobalOnly"] = "仅使用全局绑定",
        ["OverridePriority.LocalOnly"] = "仅使用本地绑定",
        ["RebindButton.ResetToDefault.PopOver"] = "恢复默认绑定",
        ["RebindButton.RemoveBind.PopOver"] = "移除绑定",
        ["RebindButton.NotSupportedDeviceBind.PopOver"] = "此设备不支持该绑定",
        ["LegacyControls.Button.Label"] = "显示旧版按键（{0} 项）"
    };

    public static void InstallStartupHooks(Harmony harmony)
    {
        if (_startupInstalled || !LethalChineseConfig.IsModCompatEnabled)
            return;

        _startupInstalled = true;
        int count = 0;

        // 1. LobbyImprovements — Pause Menu "Players: X/Y" header & Host UI tip
        if (TryPatch(harmony, "LobbyImprovements.LANDiscovery.LANLobbyManager_InGame", "UpdatePlayerListHeader",
                postfix: nameof(LobbyImprovementsPlayerHeaderPostfix)))
            count++;

        if (TryPatch(harmony, "LobbyImprovements.HostingUI", "MM_ConfirmHostButton",
                postfix: nameof(LobbyImprovementsConfirmHostPostfix)))
            count++;

        // 2. MoreCompany — Crew count UI
        if (TryPatch(harmony, "MoreCompany.MenuManagerHost", "CreateCrewCountInput",
                postfix: nameof(MoreCompanyCrewCountPostfix)))
            count++;

        // 3. LethalConfig — Default-collapsed sections + info box, tooltips, mod info, dialogs
        count += InstallLethalConfigFoldHooks(harmony);
        if (LethalChineseConfig.IsLethalConfigTranslationEnabled)
            count += InstallLethalConfigHooks(harmony);

        // 4. Coroner — auto-select Coroner's built-in zh-cn strings & supplement 25 missing upstream zh-cn death tags
        if (TryPatch(harmony, "Coroner.PluginConfig", "GetSelectedLanguage",
                postfix: nameof(CoronerSelectedLanguagePostfix)))
            count++;
        if (TryPatch(harmony, "Coroner.LanguageHandler", "LoadLanguageData",
                postfix: nameof(CoronerLanguageLoadPostfix)))
            count++;
        TrySupplementAlreadyLoadedCoroner();

        // 5. Auto-detect compatibility for community mods checking the legacy LCChineseProject GUID
        // (EnhancedSpectator, InfectionBar) so their built-in Chinese UI activates automatically.
        if (TryPatch(harmony, "EnhancedSpectator.Config.LCChineseProjectDetection", "IsInstalled",
                postfix: nameof(AlwaysTruePostfix)))
            count++;
        if (TryPatch(harmony, "EnhancedSpectator.Config.LCChineseProjectDetection", "ContainsPluginGuid",
                postfix: nameof(AlwaysTruePostfix)))
            count++;
        if (TryPatch(harmony, "IndependentCadaverInfectionBar.ChineseProjectIdentity", "IsInstalled",
                postfix: nameof(AlwaysTruePostfix)))
            count++;
        if (TryPatch(harmony, "IndependentCadaverInfectionBar.ChineseProjectIdentity", "IsKnownPluginGuid",
                postfix: nameof(IsKnownChinesePluginGuidPostfix)))
            count++;

        // 6. InputUtils locale overrides (best-effort at startup; re-applied in LoadKeybindsUI)
        ApplyInputUtilsLocaleOverrides();

        // 7. Extended modpack startup hooks (gated by EnableModpackCompat)
        count += InstallModpackStartupHooks(harmony);

        if (count > 0)
            Plugin.Log.LogInfo($"[ModCompat] Installed {count} startup 3rd-party mod hook(s).");
    }

    internal static void EnsureLethalConfigHooks(Harmony harmony)
    {
        if (!LethalChineseConfig.IsModCompatEnabled || !LethalChineseConfig.IsLethalConfigTranslationEnabled)
            return;

        int added = InstallLethalConfigHooks(harmony);
        if (added > 0)
            Plugin.Log.LogInfo($"[ModCompat] Installed {added} LethalConfig hook(s).");
    }

    private static int InstallLethalConfigFoldHooks(Harmony harmony)
    {
        if (_lethalConfigFoldInstalled)
            return 0;

        int count = 0;
        if (TryPatch(harmony, "LethalConfig.MonoBehaviours.ConfigList", "LoadConfigsForMod",
                postfix: nameof(LethalConfigLoadConfigsPostfix)))
            count++;
        if (TryPatch(harmony, "LethalConfig.MonoBehaviours.SectionHeader", "ToggleSection",
                postfix: nameof(LethalConfigSectionTogglePostfix)))
            count++;

        if (count > 0)
            _lethalConfigFoldInstalled = true;
        return count;
    }

    private static int InstallLethalConfigHooks(Harmony harmony)
    {
        if (_lethalConfigHooksInstalled || !LethalChineseConfig.IsModCompatEnabled || !LethalChineseConfig.IsLethalConfigTranslationEnabled)
            return 0;

        int count = 0;
        if (TryPatch(harmony, "LethalConfig.Mods.ModInfo", "ToString", postfix: nameof(LethalConfigModInfoPostfix)))
            count++;
        if (TryPatch(harmony, "LethalConfig.MonoBehaviours.ConfigInfoBox", "SetConfigInfo", prefix: nameof(LethalConfigInfoPrefix)))
            count++;
        if (TryPatch(harmony, "LethalConfig.MonoBehaviours.Tooltip", "SetText", prefix: nameof(LethalConfigTooltipPrefix)))
            count++;
        if (TryPatch(harmony, "LethalConfig.MonoBehaviours.ConfigMenu", "Open", postfix: nameof(LethalConfigOpenComponentPostfix)))
            count++;
        if (TryPatch(harmony, "LethalConfig.MonoBehaviours.ConfigMenuNotification", "SetNotificationContent", prefix: nameof(LethalConfigNotificationPrefix)))
            count++;
        if (TryPatch(harmony, "LethalConfig.MonoBehaviours.ColorPicker.ConfigMenuColorPicker", "Open", postfix: nameof(LethalConfigOpenComponentPostfix)))
            count++;

        if (count > 0)
            _lethalConfigHooksInstalled = true;
        return count;
    }

    internal static void EnsureLateStartupHooks(Harmony harmony)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsModCompatEnabled)
            return;

        EnsureFontUpdateCompat(harmony);
        EnsureModpackHooks(harmony);
    }

    internal static void EnsureModpackHooks(Harmony harmony)
    {
        if (!LethalChineseConfig.IsModCompatEnabled)
            return;

        int added = InstallModpackStartupHooks(harmony);
        if (_inGameInstalled)
            added += InstallModpackInGameHooks(harmony);
        if (added > 0)
            Plugin.Log.LogInfo($"[ModCompat] Installed {added} community mod hook(s).");
    }

    private static int InstallModpackStartupHooks(Harmony harmony)
    {
        if (_modpackStartupInstalled || !LethalChineseConfig.IsModCompatEnabled)
            return 0;

        _modpackStartupInstalled = true;
        int count = 0;

        // LCBetterSaves (exact-type hook: 0 hooks if absent)
        if (TryPatch(harmony, "LCBetterSaves.Plugin", "InitializeBetterSaves", postfix: nameof(BetterSavesInitPostfix)))
            count++;

        // QuickSell
        if (TryPatch(harmony, "QuickSell.QuickSell", "FancyChatDisplay", prefix: nameof(QuickSellFancyChatPrefix)))
            count++;

        // TooManyEmotes — "[E] Sync emote" late-update compat
        if (LethalChineseConfig.FindType("TooManyEmotes.Patches.SyncWithEmoteControllerManager") != null)
        {
            try
            {
                var lateUpdate = typeof(PlayerControllerB).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (lateUpdate != null)
                {
                    var pre = new HarmonyMethod(typeof(ModCompatHooks), nameof(TooManyEmotesLateUpdatePrefix)) { priority = Priority.First };
                    var post = new HarmonyMethod(typeof(ModCompatHooks), nameof(TooManyEmotesLateUpdatePostfix)) { priority = Priority.Last };
                    harmony.Patch(lateUpdate, prefix: pre, postfix: post);
                    count++;
                }
            }
            catch { }
        }

        // Guard 4902-Cruiser_Additions.hold_item against IndexOutOfRangeException when currentItemSlot == 50 (ItemOnlySlot)
        if (TryPatch(harmony, "kirby.cruiser_additions", "hold_item",
                prefix: nameof(CruiserAdditionsHoldItemPrefix)))
            count++;

        // rectorado-FontUpdate font material / own-font guard (idempotent; also re-checked in Plugin.Start)
        if (EnsureFontUpdateCompat(harmony))
            count++;

        return count;
    }

    internal static bool EnsureFontUpdateCompat(Harmony harmony)
    {
        if (_fontUpdateFontHookInstalled || !LethalChineseConfig.IsModCompatEnabled)
            return false;

        try
        {
            MethodInfo? target = null;
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (!string.Equals(assemblies[i].GetName().Name, "FontUpdate", StringComparison.OrdinalIgnoreCase))
                    continue;

                var loaderType = assemblies[i].GetType("FontUpdate.FontLoader", throwOnError: false);
                target = loaderType?.GetMethod(
                    "PatchFontAwake",
                    BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(TMP_FontAsset) },
                    null);
                if (target != null)
                    break;
            }

            if (target == null)
                return false;

            var pre = new HarmonyMethod(typeof(ModCompatHooks), nameof(FontUpdatePatchFontAwakePrefix))
            {
                priority = Priority.First
            };
            var post = new HarmonyMethod(typeof(ModCompatHooks), nameof(FontUpdatePatchFontAwakePostfix))
            {
                priority = Priority.Last
            };
            harmony.Patch(target, prefix: pre, postfix: post);
            _fontUpdateFontHookInstalled = true;
            Plugin.Log.LogInfo("[ModCompat] Installed rectorado-FontUpdate TMP_FontAsset material guard.");
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[ModCompat] Skipped FontUpdate font guard: {ex.Message}");
            return false;
        }
    }

    private static bool FontUpdatePatchFontAwakePrefix(TMP_FontAsset? __0)
    {
        if (Plugin.IsShuttingDown)
            return true;

        if (__0 == null || __0.material == null || FontEngine.IsOurFallbackFont(__0))
            return false;

        return true;
    }

    private static void FontUpdatePatchFontAwakePostfix(TMP_FontAsset? __0)
    {
        if (!Plugin.IsShuttingDown && __0 != null)
            FontEngine.RestoreHostFontMaterialAfterThirdParty(__0);
    }

    public static void InstallInGameHooks(Harmony harmony)
    {
        if (_inGameInstalled || !LethalChineseConfig.IsModCompatEnabled)
            return;

        _inGameInstalled = true;
        int count = 0;

        // 1. GeneralImprovements — translate & attach CJK font BEFORE RenderTexture bake
        if (TryPatch(harmony, "GeneralImprovements.Utilities.MonitorsHelper", "UpdateGenericTextList",
                prefix: nameof(GeneralImprovementsUpdateListPrefix)))
            count++;

        if (TryPatch(harmony, "GeneralImprovements.Assets.Monitors", "RefreshMonitorAfterTextChange",
                prefix: nameof(GeneralImprovementsRefreshMonitorPrefix)))
            count++;

        // 2. OpenBodyCams — "Target on ship" overlay
        if (TryPatch(harmony, "OpenBodyCams.Overlay.OverlayManager", "UpdateText",
                postfix: nameof(OpenBodyCamsUpdateTextPostfix)))
            count++;

        // 3. ShowLootOnPlanet
        if (TryPatch(harmony, "ShowLootOnPlanet.Patches.ScanPatch", "OnScan",
                postfix: nameof(ShowLootOnPlanetPostfix)))
            count++;

        // 4. ShotgunAmmoIndicator
        if (TryPatch(harmony, "ShotgunAmmoIndicator.AmmoIndicator+AmmoPatch", "CustomPatch",
                postfix: nameof(ShotgunAmmoIndicatorPostfix)))
            count++;

        // 5. LethalSponge — restore localized textures if ResizeAllTextures runs after TextureEngine
        if (TryPatch(harmony, "Scoops.service.TextureService", "ResizeAllTextures",
                postfix: nameof(LethalSpongeResizeTexturesPostfix)))
            count++;

        // 6. Extended modpack in-game hooks (gated by EnableModpackCompat)
        count += InstallModpackInGameHooks(harmony);

        if (count > 0)
            Plugin.Log.LogInfo($"[ModCompat] Installed {count} in-game 3rd-party mod hook(s).");
    }

    private static int InstallModpackInGameHooks(Harmony harmony)
    {
        if (_modpackInGameInstalled || !LethalChineseConfig.IsModCompatEnabled)
            return 0;

        _modpackInGameInstalled = true;
        int count = 0;

        // ShipLootCruiser
        if (TryPatch(harmony, "ShipLootCruiser.Patches.HudManagerPatcher", "PingScan_performedPrePatch",
                postfix: nameof(ShipLootCruiserPostfix)))
            count++;

        // UISellTracker
        if (TryPatch(harmony, "UISellTracker.Patches", "PostAddObjectToDeskClientRpc",
                postfix: nameof(UISellTrackerPostfix)))
            count++;
        if (TryPatch(harmony, "UISellTracker.Patches", "PostSellItemsClientRpc",
                postfix: nameof(UISellTrackerPostfix)))
            count++;

        // BrutalCompanyMinus / BrutalCompanyMinusExtraReborn — EventGUI CJK font fallback & keycap protection
        if (TryPatch(harmony, "BrutalCompanyMinus.UI", "Start",
                postfix: nameof(BrutalCompanyUiStartPostfix)))
        {
            count++;
            // Defensive fallback in case BrutalCompanyMinus.UI already ran Start() before Terminal.Start()
            try
            {
                var uiType = LethalChineseConfig.FindType("BrutalCompanyMinus.UI");
                var existing = uiType?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
                if (existing != null)
                    BrutalCompanyUiStartPostfix(existing);
            }
            catch { }
        }

        return count;
    }

    public static void ApplyInputUtilsLocaleOverrides()
    {
        try
        {
            if (!_inputUtilsLookedUp)
            {
                _inputUtilsLookedUp = true;
                var localeMgr = LethalChineseConfig.FindType("LethalCompanyInputUtils.Localization.LocaleManager");
                _inputUtilsLocaleEntriesField = localeMgr?.GetField("LocaleEntries", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            }

            if (_inputUtilsLocaleEntriesField?.GetValue(null) is not IDictionary<string, string> entries)
                return;

            if (ReferenceEquals(entries, _installedInputUtilsLocale))
                return;

            foreach (var kv in InputUtilsLocaleOverrides)
                entries[kv.Key] = ChineseVariantConverter.ApplyVariant(kv.Value);

            _installedInputUtilsLocale = entries;
        }
        catch { }
    }

    /// <summary>
    /// Fixes an upstream LobbyImprovements bug where kicks emit " was banned for " in chat
    /// even when kickReason starts with "Kicked From Lobby:".
    /// </summary>
    public static void CorrectLobbyImprovementsKickMessage(ref string message)
    {
        if (string.IsNullOrEmpty(message) ||
            message.IndexOf(" was banned for ", StringComparison.OrdinalIgnoreCase) < 0)
            return;

        if (!_lobbyKickFieldChecked)
        {
            _lobbyKickFieldChecked = true;
            var t = LethalChineseConfig.FindType("LobbyImprovements.General_Patches");
            _lobbyKickReasonField = t?.GetField("kickReason", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        }

        string? reason = _lobbyKickReasonField?.GetValue(null) as string;
        if (string.IsNullOrEmpty(reason) ||
            !reason!.StartsWith("<size=12><color=red>Kicked From Lobby:<color=white>\n", StringComparison.Ordinal))
            return;

        int idx = message.IndexOf(" was banned for ", StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
            message = message.Substring(0, idx) + " was kicked for " + message.Substring(idx + " was banned for ".Length);
    }

    private static bool TryPatch(Harmony harmony, string typeName, string methodName, string? prefix = null, string? postfix = null)
    {
        try
        {
            var type = LethalChineseConfig.FindType(typeName);
            if (type == null)
                return false;

            var method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            if (method == null)
                return false;

            var pre = prefix != null ? new HarmonyMethod(typeof(ModCompatHooks), prefix) : null;
            var post = postfix != null ? new HarmonyMethod(typeof(ModCompatHooks), postfix) : null;
            harmony.Patch(method, prefix: pre, postfix: post);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[ModCompat] Skipped {typeName}.{methodName}: {ex.Message}");
            return false;
        }
    }

    // ---------------------------------------------------------------- Startup Mod Hooks

    private static bool _coronerSupplementLogged;

    private static readonly Dictionary<string, string[]> CoronerMissingZhEntries = new(StringComparer.Ordinal)
    {
        ["DeathBurning"] = new[] { "被活活烧死。", "被烤得外焦里嫩。", "化作了一捧灰烬。" },
        ["DeathEnemyCadaverBloom"] = new[] { "被尸花撕碎。", "成了尸花的养料。" },
        ["DeathEnemyCadaverGrowth"] = new[] { "被尸孢寄生并绽放成尸花。", "吸入了过量尸孢孢子。" },
        ["DeathEnemyFeiopar"] = new[] { "被费欧帕撕咬致死。" },
        ["DeathEnemyForestGiantDeath"] = new[] { "被倒下的森林巨人压死。", "站得离垂死的森林巨人太近了。", "被森林巨人临死前的躯体压扁。" },
        ["DeathEnemyForestGiantEaten"] = new[] { "被森林巨人一口吞下。", "成了森林巨人的点心。" },
        ["DeathEnemyGiantSapsucker"] = new[] { "被巨型吸汁啄木鸟啄死。", "被一只脾气暴躁的大鸟干掉了。", "惨死在千百次猛啄之下。" },
        ["DeathEnemyLassoMan"] = new[] { "被套索人用套索勒死。" },
        ["DeathEnemyManeater"] = new[] { "被食人虫撕咬致死。", "没把孩子哄好。", "当了个不称职的奶爸。", "把食人虫宝宝摔地上了。" },
        ["DeathFan"] = new[] { "被工业风扇绞碎。", "成了风扇的头号粉丝。" },
        ["DeathInertia"] = new[] { "因惯性猛烈撞击身亡。" },
        ["DeathOtherMeteor"] = new[] { "被陨石直接砸中。", "体验了一把恐龙的结局。", "被天降巨石砸中头部。" },
        ["DeathPitFacilityCatwalkJump"] = new[] { "试图跳过设施内的断桥却失足坠落。", "来了场信仰之跃，但失败了。", "挑战那个经典跳跃失败。" },
        ["DeathPitFacilityPit"] = new[] { "坠入设施深渊。", "翻越护栏后失足坠落。" },
        ["DeathPitGeneric"] = new[] { "坠入深渊。" },
        ["DeathPitMineCave"] = new[] { "坠入矿洞深渊。", "在洞穴探险时一脚踩空摔进深坑。" },
        ["DeathPitMineElevator"] = new[] { "坠入矿井电梯井道。" },
        ["DeathPitMinePit"] = new[] { "在矿井中翻越护栏失足坠落。" },
        ["DeathPlayerElectricChair"] = new[] { "被电椅电击身亡。", "坐上了电椅并伏法。", "为自己的罪行付出了代价。" },
        ["DeathPlayerMurderShovel"] = new[] { "被同事用铲子打死。", "惨遭同事谋杀。", "被同事亲手送进了坟墓。", "死于职场内部矛盾。" },
        ["DeathPlayerMurderStopSign"] = new[] { "被同事用停车牌拍死。", "惨遭同事谋杀。", "被同事强行叫停了生命。", "被八边形路牌教做人。" },
        ["DeathPlayerVomiting"] = new[] { "呕吐致死。", "吐得连胆汁都没了。" },
        ["DeathScratching"] = new[] { "被抓伤流血致死。" },
        ["DeathSnipping"] = new[] { "被巨剪拦腰剪断。" },
        ["DeathStabbing"] = new[] { "被利刃刺穿身亡。" }
    };

    private static void CoronerSelectedLanguagePostfix(ref string __result)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(__result))
            return;

        if (string.Equals(__result, "en", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(__result, "en-us", StringComparison.OrdinalIgnoreCase))
        {
            __result = "zh-cn";
        }
    }

    private static void CoronerLanguageLoadPostfix(object? __instance, string? languageCode)
    {
        if (Plugin.IsShuttingDown || __instance == null || string.IsNullOrEmpty(languageCode))
            return;

        if (!languageCode!.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
            return;

        SupplementCoronerLanguageHandler(__instance);
    }

    private static void TrySupplementAlreadyLoadedCoroner()
    {
        try
        {
            var pluginType = LethalChineseConfig.FindType("Coroner.Plugin");
            if (pluginType == null)
                return;

            var instProp = pluginType.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            var inst = instProp?.GetValue(null);
            if (inst == null)
                return;

            var handlerField = pluginType.GetField("LanguageHandler", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var handler = handlerField?.GetValue(inst);
            if (handler != null)
                SupplementCoronerLanguageHandler(handler);
        }
        catch { }
    }

    private static void SupplementCoronerLanguageHandler(object handler)
    {
        try
        {
            if (!_coronerDataFieldChecked)
            {
                _coronerDataFieldChecked = true;
                _coronerLanguageDataField = handler.GetType().GetField("languageData", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            }
            if (_coronerLanguageDataField?.GetValue(handler) is not Dictionary<string, List<string>> data)
                return;

            int added = 0;
            foreach (var kv in CoronerMissingZhEntries)
            {
                if (data.TryGetValue(kv.Key, out var existing) && existing != null && existing.Count > 0)
                    continue;

                var localized = new List<string>(kv.Value.Length);
                for (int i = 0; i < kv.Value.Length; i++)
                    localized.Add(ChineseVariantConverter.ApplyVariant(kv.Value[i]));

                data[kv.Key] = localized;
                added++;
            }

            if (added > 0 && !_coronerSupplementLogged)
            {
                _coronerSupplementLogged = true;
                Plugin.Log.LogInfo($"[ModCompat] Supplemented {added} missing Coroner zh-cn death cause tag(s).");
            }
        }
        catch { }
    }

    private static void LobbyImprovementsPlayerHeaderPostfix(QuickMenuManager? __0)
    {
        if (!Plugin.IsShuttingDown && __0 != null)
            CorePatches.ApplyQuickMenuLobbyHeader(__0);
    }

    private static void LobbyImprovementsConfirmHostPostfix(object[] __args)
    {
        if (Plugin.IsShuttingDown || __args == null || __args.Length == 0 || __args[0] is not MenuManager mm)
            return;

        TranslateTmpComponent(mm.tipTextHostSettings);
    }

    // Start runs after BepInEx has loaded optional plugins, including late-loaded HostingUI.
    internal static void InstallLobbyPasswordHooks(Harmony harmony)
    {
        if (_lobbyPasswordHooksInstalled || Plugin.IsShuttingDown || !LethalChineseConfig.IsModCompatEnabled) return;
        _lobbyPasswordHooksInstalled = true;
        TryPatch(harmony, "LobbyImprovements.HostingUI", "MenuManager_Awake",
            postfix: nameof(LobbyHostPasswordPostfix));
        TryPatch(harmony, "LobbyImprovements.HostingUI", "MM_DisplayMenuNotification",
            postfix: nameof(LobbyJoinPasswordPostfix));
    }

    private static void LobbyHostPasswordPostfix(MenuManager __0)
    {
        if (Plugin.IsShuttingDown || !__0 || !__0.HostSettingsScreen) return;
        SetPasswordHint(__0.HostSettingsScreen.transform, "LIPanel_Host/ServerPasswordField", false);
    }

    // LobbyImprovements 1.1.5 checks the English suffix to create its retry controls.
    // Localize only after that check, never through the global translation table.
    private static void LobbyJoinPasswordPostfix(MenuManager __0)
    {
        if (Plugin.IsShuttingDown || !__0 || !__0.menuNotificationText || !__0.menuNotification) return;
        var label = __0.menuNotificationText;
        string original = label.text;
        string translated = LobbyPasswordText.Notification(original);
        if (translated == original) return;
        label.text = translated;
        SetPasswordHint(__0.menuNotification.transform, "Panel/ServerPasswordField", true);
    }

    private static void SetPasswordHint(Transform root, string path, bool joining)
    {
        var hint = root.Find(path + "/Text Area/Placeholder")?.GetComponent<TMP_Text>();
        if (hint != null) hint.text = LobbyPasswordText.Hint(joining);
    }

    private static void MoreCompanyCrewCountPostfix()
    {
        if (Plugin.IsShuttingDown)
            return;

        var root = GameObject.Find("MC_CrewCount");
        if (root != null)
            LocalizationEngine.TranslateTree(root.transform);
    }

    private static void LethalConfigLoadConfigsPostfix(object? __instance, object? __0)
    {
        if (Plugin.IsShuttingDown)
            return;

        // Always reset current mod attribution before any early return so MissingText never sticks to a prior mod!
        _currentLethalConfigModGuid = string.Empty;
        if (__instance == null || __0 == null)
            return;

        try
        {
            // Determine currently selected Mod GUID first (used for MissingText draft splitting, TW label sync, and folding)
            bool isOurs = false;
            var modInfo = __0.GetType().GetField("ModInfo", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(__0);
            if (modInfo != null)
            {
                string? guid = modInfo.GetType().GetProperty("Guid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(modInfo) as string;
                _currentLethalConfigModGuid = guid ?? string.Empty;
                isOurs = string.Equals(guid, PluginInfo.Guid, StringComparison.OrdinalIgnoreCase);
            }

            // Ensure Traditional Chinese variant also applies to our section headers and action buttons even when
            // AddSectionButtons is disabled (skip editable input fields and remember Simplified originals for TW -> CN!).
            if (isOurs && LethalChineseConfig.IsTraditional && __instance is Component lcComp && lcComp != null)
            {
                var tmps = lcComp.GetComponentsInChildren<TMP_Text>(true);
                for (int k = 0; k < tmps.Length; k++)
                {
                    var tx = tmps[k];
                    if (tx == null || string.IsNullOrEmpty(tx.text) || LocalizationEngine.IsEditableInputText(tx))
                        continue;
                    string orig = tx.text;
                    string tw = ChineseVariantConverter.ToTraditional(orig);
                    if (!string.Equals(tw, orig, StringComparison.Ordinal))
                    {
                        LocalizationEngine.RememberOriginalText(tx, orig, tw);
                        tx.text = tw;
                    }
                }
            }

            // Fix LethalConfig's 12px-tall TMP_Dropdown captionText/itemText dropping CJK glyphs (chars=0)
            // under Ellipsis overflow, and translate dropdown options cleanly for both CN and TW modes.
            if (LethalChineseConfig.IsLethalConfigTranslationEnabled && __instance is Component lcDropComp && lcDropComp != null)
                FixLethalConfigDropdowns(lcDropComp.transform);

            var listType = __instance.GetType();
            var sectionButtons = listType.GetField("sectionButtons", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IList;
            if (sectionButtons == null || sectionButtons.Count == 0)
                return;

            bool translateButtons = LethalChineseConfig.IsLethalConfigTranslationEnabled;
            string showLabel = translateButtons ? ChineseVariantConverter.ApplyVariant("展开") : "Show";
            string hideLabel = translateButtons ? ChineseVariantConverter.ApplyVariant("收起") : "Hide";

            // Respect active search queries (do not re-collapse filtered results)
            var searchField = listType.GetField("searchInputField", BindingFlags.Public | BindingFlags.Instance)?.GetValue(__instance) as TMP_InputField;
            bool hasSearchQuery = searchField != null && !string.IsNullOrWhiteSpace(searchField.text);

            // Only fold our sections if LethalConfig has AddSectionButtons enabled so users can expand them
            bool canFold = isOurs && !hasSearchQuery && IsLethalConfigSectionButtonsEnabled();
            bool expandDebugOnce = canFold && LethalChineseConfig.ExpandDebugSectionOnNextLoad;
            if (expandDebugOnce)
                LethalChineseConfig.ExpandDebugSectionOnNextLoad = false;

            var disabledSections = listType.GetField("disabledSections", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IList;

            for (int i = 0; i < sectionButtons.Count; i++)
            {
                object? sb = sectionButtons[i];
                if (sb == null) continue;
                var sbType = sb.GetType();
                string? secName = sbType.GetField("sectionName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(sb) as string;
                var btnText = sbType.GetField("buttonText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(sb) as TMP_Text;
                var transforms = sbType.GetField("transformsInSection", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(sb) as IList;

                bool forceExpandDebug = expandDebugOnce &&
                                        string.Equals(secName, LethalChineseConfig.SectionDebug, StringComparison.Ordinal);
                bool shouldCollapse = false;
                if (canFold && !string.IsNullOrEmpty(secName))
                {
                    bool keepExpanded = string.Equals(secName, LethalChineseConfig.SectionGeneral, StringComparison.Ordinal) ||
                                        forceExpandDebug;
                    shouldCollapse = !keepExpanded;
                }

                if (forceExpandDebug)
                {
                    // Explicitly open [04 Debug] even if user enabled LethalConfig's SectionsDefaultClosed=true
                    if (transforms != null)
                    {
                        for (int t = 0; t < transforms.Count; t++)
                        {
                            if (transforms[t] is Transform tr && tr != null)
                                tr.gameObject.SetActive(true);
                        }
                    }

                    if (disabledSections != null && disabledSections.Contains(secName))
                        disabledSections.Remove(secName);

                    if (btnText != null)
                    {
                        FontEngine.EnsureFontAssetHasChineseFallback(btnText.font);
                        btnText.text = hideLabel;
                    }
                }
                else if (shouldCollapse)
                {
                    if (transforms != null)
                    {
                        for (int t = 0; t < transforms.Count; t++)
                        {
                            if (transforms[t] is Transform tr && tr != null)
                                tr.gameObject.SetActive(false);
                        }
                    }

                    if (disabledSections != null && !disabledSections.Contains(secName))
                        disabledSections.Add(secName);

                    if (btnText != null)
                    {
                        FontEngine.EnsureFontAssetHasChineseFallback(btnText.font);
                        btnText.text = showLabel;
                    }
                }
                else if (translateButtons && btnText != null)
                {
                    FontEngine.EnsureFontAssetHasChineseFallback(btnText.font);
                    string cur = btnText.text ?? string.Empty;
                    if (cur.Equals("Hide", StringComparison.OrdinalIgnoreCase) || cur == "隐藏" || cur == "隱藏")
                        btnText.text = hideLabel;
                    else if (cur.Equals("Show", StringComparison.OrdinalIgnoreCase) || cur == "显示" || cur == "顯示")
                        btnText.text = showLabel;
                }
            }
        }
        catch { }
    }

    private static void FixLethalConfigDropdowns(Transform root)
    {
        var dropdowns = root.GetComponentsInChildren<TMP_Dropdown>(true);
        for (int i = 0; i < dropdowns.Length; i++)
        {
            var dd = dropdowns[i];
            if (dd == null)
                continue;
            ExpandDropdownLabelMargins(dd.captionText);
            ExpandDropdownLabelMargins(dd.itemText);
        }

        LocalizationEngine.TranslateDropdowns(root);

        for (int i = 0; i < dropdowns.Length; i++)
        {
            var dd = dropdowns[i];
            if (dd?.captionText != null)
            {
                dd.RefreshShownValue();
                dd.captionText.ForceMeshUpdate(true, true);
            }
        }
    }

    private static void ExpandDropdownLabelMargins(TMP_Text? label)
    {
        if (label == null)
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(label.font);
        label.enableWordWrapping = false;
        // LethalConfig's TMP_Dropdown caption/item rects are 12px tall at 12pt with Ellipsis overflow,
        // which causes TMP to drop all CJK fallback glyphs (chars=0) when CJK lineHeight > 12px.
        // Expanding negative top/bottom layout margin preserves horizontal Ellipsis truncation while
        // giving CJK glyphs enough vertical layout room inside the dropdown box.
        var m = label.margin;
        if (m.y > -4f || m.w > -4f)
            label.margin = new Vector4(m.x, Math.Min(m.y, -4f), m.z, Math.Min(m.w, -4f));
    }

    private static void LethalConfigSectionTogglePostfix(object? __instance)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsLethalConfigTranslationEnabled || __instance == null)
            return;

        try
        {
            var btnText = __instance.GetType().GetField("buttonTextMesh", BindingFlags.Public | BindingFlags.Instance)?.GetValue(__instance) as TMP_Text;
            if (btnText == null)
                return;

            FontEngine.EnsureFontAssetHasChineseFallback(btnText.font);
            string cur = btnText.text ?? string.Empty;
            if (cur.Equals("Hide", StringComparison.OrdinalIgnoreCase) || cur == "隐藏" || cur == "隱藏")
                btnText.text = ChineseVariantConverter.ApplyVariant("收起");
            else if (cur.Equals("Show", StringComparison.OrdinalIgnoreCase) || cur == "显示" || cur == "顯示")
                btnText.text = ChineseVariantConverter.ApplyVariant("展开");
        }
        catch { }
    }

    private static bool IsLethalConfigSectionButtonsEnabled()
    {
        try
        {
            var cfgType = LethalChineseConfig.FindType("LethalConfig.Configs");
            var prop = cfgType?.GetProperty("AddSectionButtons", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            object? entry = prop?.GetValue(null);
            if (entry == null)
                return true;
            object? val = entry.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry);
            return val is not bool b || b;
        }
        catch
        {
            return true;
        }
    }

    private static void LethalConfigModInfoPostfix(ref string __result)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsLethalConfigTranslationEnabled || string.IsNullOrEmpty(__result))
            return;

        __result = __result.Replace(
            "\n*This mod entry was automatically generated as it does not use LethalConfig directly.",
            ChineseVariantConverter.ApplyVariant("\n此模组的配置由 LethalConfig 自动生成。"));
    }

    private static void LethalConfigInfoPrefix(ref string __0)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsLethalConfigTranslationEnabled || string.IsNullOrEmpty(__0))
            return;

        string targetSource = !string.IsNullOrEmpty(_currentLethalConfigModGuid)
            ? "modcfg:" + _currentLethalConfigModGuid
            : "mod:LethalConfig";

        Action<string>? observer = LethalChineseConfig.IsCollectMissingEnabled
            ? text => MissingText.Observe("LethalConfig", text, text, explicitSource: targetSource)
            : null;

        __0 = LethalConfigTextFormatter.FormatConfigInfo(__0, observer);
    }

    private static void LethalConfigTooltipPrefix(ref string __0)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsLethalConfigTranslationEnabled || string.IsNullOrEmpty(__0))
            return;

        const string prefix = "<b>Modifying this entry is currently disabled:</b>";
        if (__0.StartsWith(prefix, StringComparison.Ordinal))
        {
            string rest = __0.Substring(prefix.Length).Replace("<b>No reason provided.</b>", "<b>未提供原因。</b>");
            if (LocalizationEngine.ContainsAsciiLetter(rest))
                rest = LocalizationEngine.Translate(rest);
            __0 = ChineseVariantConverter.ApplyVariant("<b>当前无法修改此项：</b>" + rest);
            return;
        }

        if (string.Equals(__0, "Reset to default", StringComparison.OrdinalIgnoreCase))
            __0 = ChineseVariantConverter.ApplyVariant("恢复默认值");
    }

    private static void LethalConfigOpenComponentPostfix(object? __instance)
    {
        if (!Plugin.IsShuttingDown && LethalChineseConfig.IsLethalConfigTranslationEnabled && __instance is Component comp && comp != null)
            LocalizationEngine.TranslateTree(comp.transform);
    }

    private static void LethalConfigNotificationPrefix(ref string text, ref string button)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsLethalConfigTranslationEnabled)
            return;

        if (!string.IsNullOrEmpty(text))
            text = LocalizationEngine.Translate(text);
        if (!string.IsNullOrEmpty(button))
            button = LocalizationEngine.Translate(button);
    }

    private static void BetterSavesInitPostfix()
    {
        if (Plugin.IsShuttingDown)
            return;

        var panel = GameObject.Find("Canvas/MenuContainer/LobbyHostSettings/FilesPanel");
        if (panel != null)
            LocalizationEngine.TranslateTree(panel.transform);
    }

    private static void QuickSellFancyChatPrefix(ref string message, ref string title)
    {
        if (Plugin.IsShuttingDown)
            return;

        if (!string.IsNullOrEmpty(title))
            title = LocalizationEngine.Translate(title);
        if (!string.IsNullOrEmpty(message))
            message = LocalizationEngine.Translate(message);
    }

    private static void TooManyEmotesLateUpdatePrefix(PlayerControllerB __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null || __instance != GameNetworkManager.Instance?.localPlayerController)
            return;

        var tip = __instance.cursorTip;
        if (tip != null && !string.IsNullOrEmpty(tip.text) &&
            (tip.text.IndexOf("同步动作", StringComparison.Ordinal) >= 0 ||
             tip.text.IndexOf("同步動作", StringComparison.Ordinal) >= 0) &&
            tip.text.IndexOf("[E]", StringComparison.Ordinal) >= 0)
            tip.text = "[E] Sync emote";
    }

    private static void TooManyEmotesLateUpdatePostfix(PlayerControllerB __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null || __instance != GameNetworkManager.Instance?.localPlayerController)
            return;

        var tip = __instance.cursorTip;
        if (tip != null && string.Equals(tip.text, "[E] Sync emote", StringComparison.Ordinal))
        {
            FontEngine.EnsureFontAssetHasChineseFallback(tip.font);
            tip.text = ChineseVariantConverter.ApplyVariant("[E] 同步动作");
            KeycapTypographyService.ApplyToTipText(tip);
        }
    }

    // ---------------------------------------------------------------- In-Game Mod Hooks

    private static void GeneralImprovementsUpdateListPrefix(List<TextMeshProUGUI>? textList, ref string text)
    {
        if (Plugin.IsShuttingDown)
            return;

        if (textList != null)
        {
            for (int i = 0; i < textList.Count; i++)
            {
                if (textList[i] != null)
                    FontEngine.EnsureFontAssetHasChineseFallback(textList[i].font);
            }
        }

        if (!string.IsNullOrEmpty(text) && LocalizationEngine.ContainsAsciiLetter(text))
            text = LocalizationEngine.Translate(text);
    }

    private static void GeneralImprovementsRefreshMonitorPrefix(object? monitor)
    {
        if (Plugin.IsShuttingDown || monitor == null)
            return;

        try
        {
            if (!_giTextCanvasChecked)
            {
                _giTextCanvasChecked = true;
                _giTextCanvasProp = monitor.GetType().GetProperty("TextCanvas", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            }
            var tmp = _giTextCanvasProp?.GetValue(monitor) as TMP_Text;
            if (tmp == null)
                return;

            FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);
            if (!string.IsNullOrEmpty(tmp.text) && LocalizationEngine.ContainsAsciiLetter(tmp.text))
            {
                string tr = LocalizationEngine.Translate(tmp.text);
                if (!string.Equals(tr, tmp.text, StringComparison.Ordinal))
                    tmp.text = tr;
            }
        }
        catch { }
    }

    private static void OpenBodyCamsUpdateTextPostfix(object? __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        try
        {
            if (!_obcTextRendererChecked)
            {
                _obcTextRendererChecked = true;
                _obcTextRendererField = __instance.GetType().GetField("textRenderer", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            }
            var tmp = _obcTextRendererField?.GetValue(__instance) as TMP_Text;
            TranslateTmpComponent(tmp);
        }
        catch { }
    }

    private static void ShowLootOnPlanetPostfix()
    {
        if (Plugin.IsShuttingDown)
            return;

        try
        {
            if (!_showLootFieldChecked)
            {
                _showLootFieldChecked = true;
                var t = LethalChineseConfig.FindType("ShowLootOnPlanet.Patches.ScanPatch");
                _showLootTextMeshField = t?.GetField("textMesh", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            }
            TranslateTmpComponent(_showLootTextMeshField?.GetValue(null) as TMP_Text);
        }
        catch { }
    }

    private static void ShipLootCruiserPostfix()
    {
        if (Plugin.IsShuttingDown)
            return;

        try
        {
            if (!_shipLootCruiserFieldChecked)
            {
                _shipLootCruiserFieldChecked = true;
                var t = LethalChineseConfig.FindType("ShipLootCruiser.Patches.HudManagerPatcher");
                _shipLootCruiserTextMeshField = t?.GetField("_textMesh", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            }
            var tmp = _shipLootCruiserTextMeshField?.GetValue(null) as TMP_Text;
            if (tmp != null)
            {
                tmp.enableWordWrapping = false;
                tmp.overflowMode = TextOverflowModes.Overflow;
                TranslateTmpComponent(tmp);
            }
        }
        catch { }
    }

    private static void UISellTrackerPostfix()
    {
        if (Plugin.IsShuttingDown)
            return;

        try
        {
            if (!_uiSellTrackerFieldsChecked)
            {
                _uiSellTrackerFieldsChecked = true;
                var t = LethalChineseConfig.FindType("UISellTracker.Patches");
                if (t != null)
                {
                    _uiSellTrackerTextField = t.GetField("TrackerText", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    _uiSellOvertimeTextField = t.GetField("OvertimeText", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                }
            }
            TranslateTmpComponent(_uiSellTrackerTextField?.GetValue(null) as TMP_Text);
            TranslateTmpComponent(_uiSellOvertimeTextField?.GetValue(null) as TMP_Text);
        }
        catch { }
    }

    private static void ShotgunAmmoIndicatorPostfix()
    {
        if (Plugin.IsShuttingDown || HUDManager.Instance?.controlTipLines == null)
            return;

        var lines = HUDManager.Instance.controlTipLines;
        for (int i = 0; i < lines.Length; i++)
        {
            var tmp = lines[i];
            if (tmp == null || string.IsNullOrEmpty(tmp.text))
                continue;

            var m = ShotgunAmmoRegex.Match(tmp.text.Trim());
            if (m.Success)
            {
                string shells = m.Groups[1].Value;
                string safety = m.Groups[2].Value.Equals("ON", StringComparison.OrdinalIgnoreCase) ? "保险开" : "保险关";
                string key = m.Groups[3].Value;
                FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);
                tmp.text = ChineseVariantConverter.ApplyVariant($"开火 ({shells})({safety}) : {key}");
            }
        }
    }

    private static void AlwaysTruePostfix(ref bool __result)
    {
        if (!Plugin.IsShuttingDown)
            __result = true;
    }

    private static void IsKnownChinesePluginGuidPostfix(string? __0, ref bool __result)
    {
        if (!Plugin.IsShuttingDown && !__result &&
            string.Equals(__0, PluginInfo.Guid, StringComparison.OrdinalIgnoreCase))
        {
            __result = true;
        }
    }

    private static bool CruiserAdditionsHoldItemPrefix(PlayerControllerB? __0)
    {
        if (__0 == null || __0.ItemSlots == null)
            return false;

        return __0.currentItemSlot >= 0 && __0.currentItemSlot < __0.ItemSlots.Length;
    }

    private static void LethalSpongeResizeTexturesPostfix()
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsAnyTextureEnabled)
            return;

        TextureEngine.ReapplyKnownMaterials();
    }

    private static void BrutalCompanyUiStartPostfix(object? __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        try
        {
            if (!_brutalUiFieldsChecked)
            {
                _brutalUiFieldsChecked = true;
                var t = __instance.GetType();
                _brutalPanelTextField = t.GetField("panelText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _brutalLetterField = t.GetField("letter", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }

            if (_brutalLetterField?.GetValue(__instance) is TMP_Text letterTmp && letterTmp != null)
                UiProtectionRegistry.MarkPhysicalKey(letterTmp);

            if (_brutalPanelTextField?.GetValue(__instance) is TMP_Text panelTmp && panelTmp != null)
            {
                FontEngine.EnsureFontAssetHasChineseFallback(panelTmp.font);
                string cur = panelTmp.text;
                if (!string.IsNullOrEmpty(cur) && BrutalCompanyTranslator.TryTranslateBrutalBlock(cur, out var tr) &&
                    !string.Equals(tr, cur, StringComparison.Ordinal))
                {
                    panelTmp.text = tr;
                }
            }
        }
        catch { }
    }

    private static void TranslateTmpComponent(TMP_Text? tmp)
    {
        if (tmp == null)
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);
        if (!string.IsNullOrEmpty(tmp.text) && LocalizationEngine.ContainsAsciiLetter(tmp.text))
        {
            string tr = LocalizationEngine.Translate(tmp.text);
            if (!string.Equals(tr, tmp.text, StringComparison.Ordinal))
                tmp.text = tr;
        }
    }
}
