using System;
using System.Collections.Generic;
using System.Reflection;
using GameNetcodeStuff;
using HarmonyLib;
using LethalChinese.Compat;
using LethalChinese.Config;
using LethalChinese.Fonts;
using LethalChinese.Localization;
using LethalChinese.Textures;
using LethalChinese.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LethalChinese.Patches;

internal static class CorePatches
{
    private static bool _inTranslation;
    private static readonly HashSet<int> LocalizedCatalogueNodeIds = new();
    private static readonly Dictionary<int, (TerminalNode Node, string OriginalName)> OriginalCatalogueNodes = new();
    private static readonly HashSet<int> FittedMeteorTextIds = new();
    private static readonly Dictionary<int, string> ScannerLastTextById = new();
    private static readonly Dictionary<int, TMP_Text[]> ScannerTextsByElementId = new();
    private const byte FlagAlwaysSkip = UiProtectionRegistry.FlagAlwaysSkip;
    private const byte FlagLethalConfig = UiProtectionRegistry.FlagLethalConfig;
    private const byte FlagPlanetDisplay = UiProtectionRegistry.FlagPlanetDisplay;
    private const byte FlagControlTip = UiProtectionRegistry.FlagControlTip;
    private const int MaxGlobalTmpSetterLength = 2048;
    private const int MaxBrutalPanelLength = 4096;
    private static int _lastHoverTipId;
    private static string? _lastHoverTipText;
    private static readonly FieldInfo? TerminalModifyingTextField =
        typeof(Terminal).GetField("modifyingText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private static int _lastProcessedTerminalNodeId;
    private static string? _lastProcessedTerminalOutput;

    public static void Install(Harmony harmony)
    {
        // 1. Global TextMeshPro & UGUI text interceptors
        PatchMethod(harmony, typeof(TMP_Text).GetProperty(nameof(TMP_Text.text))?.GetSetMethod(), prefix: nameof(TmpTextSetPrefix));
        PatchMethod(harmony, typeof(TMP_Text).GetMethod(nameof(TMP_Text.SetText), new[] { typeof(string), typeof(bool) }), prefix: nameof(TmpSetTextPrefix));
        PatchMethod(harmony, typeof(TextMeshProUGUI).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TmpOnEnablePostfix));
        PatchMethod(harmony, typeof(TextMeshPro).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TmpOnEnablePostfix));
        PatchMethod(harmony, typeof(Text).GetProperty(nameof(Text.text))?.GetSetMethod(), prefix: nameof(UguiTextSetPrefix));
        PatchMethod(harmony, typeof(TextMesh).GetProperty(nameof(TextMesh.text))?.GetSetMethod(), prefix: nameof(TextMeshSetPrefix));
        PatchMethod(harmony, typeof(TMP_FontAsset).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TmpFontAssetAwakePostfix));
        PatchMethod(harmony, typeof(TMP_SelectionCaret).GetMethod(nameof(TMP_SelectionCaret.Cull), BindingFlags.Instance | BindingFlags.Public), prefix: nameof(TmpSelectionCaretCullPrefix));
        PatchMethod(harmony, typeof(CanvasUpdateRegistry).GetMethod(nameof(CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild), BindingFlags.Static | BindingFlags.Public), prefix: nameof(RegisterCanvasGraphicRebuildPrefix));
        PatchMethod(harmony, typeof(CanvasUpdateRegistry).GetMethod(nameof(CanvasUpdateRegistry.TryRegisterCanvasElementForGraphicRebuild), BindingFlags.Static | BindingFlags.Public), prefix: nameof(TryRegisterCanvasGraphicRebuildPrefix));

        // 2. Targeted Interaction & HUD hooks (catches what TMP_Text.set_text misses or mutates)
        PatchMethod(harmony, typeof(PlayerControllerB).GetMethod("SetHoverTipAndCurrentInteractTrigger", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(HoverTipPostfix));
        PatchMethod(harmony, typeof(PlayerControllerB).GetMethod("ConnectClientToPlayerObject", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(PlayerBillboardPostfix));
        PatchMethod(harmony, typeof(PlayerControllerB).GetMethod("ShowNameBillboard", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(PlayerBillboardPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("ChangeControlTip", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(ChangeControlTipPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("ChangeControlTipMultiple", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(ChangeControlTipMultiplePostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("DisplayTip", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(DisplayTipPrefix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("DisplayStatusEffect", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(DisplayStatusEffectPrefix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("DisplayGlobalNotification", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(DisplayGlobalNotificationPrefix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("ReadDialogue", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(ReadDialoguePrefix), postfix: nameof(ReadDialoguePostfix));
        PatchMethod(harmony, typeof(LobbySlot).GetMethod("SetModdedIcon", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(LobbySlotSetModdedIconPrefix), postfix: nameof(LobbySlotSetModdedIconPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("AddChatMessage", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(AddChatMessagePrefix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("UpdateScanNodes", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(UpdateScanNodesPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("DisplayDaysLeft", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(DisplayDaysLeftPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("DisplayCreditsEarning", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(DisplayCreditsEarningPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("DisplayNewScrapFound", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(DisplayNewScrapFoundPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("DisplayNewDeadline", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(DisplayNewDeadlinePostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("ApplyPenalty", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(ApplyPenaltyPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("SetShipLeaveEarlyVotesText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(SetShipLeaveEarlyVotesPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("UpdateBoxesSpectateUI", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(UpdateBoxesSpectateUiPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("SetSpectatingTextToPlayer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(UpdateBoxesSpectateUiPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("FillEndGameStats", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(FillEndGameStatsPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("FillChallengeResultsStats", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(FillChallengeResultsStatsPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("ShowPlayersFiredScreen", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(ShowPlayersFiredScreenPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("MeteorShowerWarningHUD", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(MeteorShowerWarningPostfix));
        PatchMethod(harmony, typeof(HUDManager).GetMethod("RadiationWarningHUD", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(RadiationWarningPostfix));
        PatchMethod(harmony, typeof(ChallengeLeaderboardSlot).GetMethod("SetSlotValues", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(ChallengeSlotSetValuesPostfix));
        PatchMethod(harmony, typeof(ShipBuildModeManager).GetMethod("CreateGhostObjectAndHighlight", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(BuildModeHighlightPostfix));
        PatchMethod(harmony, typeof(StunGrenadeItem).GetMethod("SetControlTipForGrenade", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(StunGrenadeControlTipPostfix));

        // 3. Ship Map Screen, Door Monitors & Cruiser Interact Triggers
        PatchMethod(harmony, typeof(StartOfRound).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(StartOfRoundStartPostfix));
        PatchMethod(harmony, typeof(StartOfRound).GetMethod("SetMapScreenInfoToCurrentLevel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(MapScreenPostfix));
        PatchMethod(harmony, typeof(StartOfRound).GetMethod("ChangePlanet", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(MapScreenPostfix));
        PatchMethod(harmony, typeof(HangarShipDoor).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(HangarShipDoorStartPostfix));
        PatchMethod(harmony, typeof(VehicleController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(VehicleStartPostfix));
        PatchMethod(harmony, typeof(VehicleController).GetMethod("DestroyCar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(VehicleDestroyCarPostfix));

        // 4. Menu Panels, Dropdowns, Settings & Popups
        PatchMethod(harmony, typeof(MenuManager).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(MenuManagerEnablePanelPostfix));
        PatchMethod(harmony, typeof(MenuManager).GetMethod("EnableUIPanel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(MenuManagerEnablePanelPostfix));
        PatchMethod(harmony, typeof(MenuManager).GetMethod("EnableLeaderboardDisplay", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(MenuManagerEnablePanelPostfix));
        PatchMethod(harmony, typeof(MenuManager).GetMethod("SetLeaderboardFilter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(MenuManagerEnablePanelPostfix));
        PatchMethod(harmony, typeof(MenuManager).GetMethod("DisplayMenuNotification", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(DisplayMenuNotificationPrefix));
        PatchMethod(harmony, typeof(PreInitSceneScript).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(PreInitScenePostfix));
        PatchMethod(harmony, typeof(PreInitSceneScript).GetMethod("SetLaunchPanelsEnabled", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(PreInitScenePostfix));
        PatchMethod(harmony, typeof(SaveFileUISlot).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(SaveFileSlotOnEnablePostfix));
        PatchMethod(harmony, typeof(DeleteFileButton).GetMethod("SetFileToDelete", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(DeleteFileButtonPostfix));
        PatchMethod(harmony, typeof(QuickMenuManager).GetMethod("OpenQuickMenu", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(QuickMenuOpenPostfix));
        PatchMethod(harmony, typeof(QuickMenuManager).GetMethod("EnableUIPanel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(QuickMenuEnablePanelPostfix));
        PatchMethod(harmony, typeof(QuickMenuManager).GetMethod("AddUserToPlayerList", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(QuickMenuAddUserPostfix));
        PatchMethod(harmony, typeof(QuickMenuManager).GetMethod("LeaveGame", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(QuickMenuLeaveGamePostfix));
        PatchMethod(harmony, typeof(QuickMenuManager).GetMethod("KickUserFromServer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(QuickMenuKickPostfix));
        PatchMethod(harmony, typeof(IngamePlayerSettings).GetMethod("SetSettingsOptionsText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(SetSettingsOptionsTextPrefix));

        // 5. Terminal (TerminalFormatter MUST be deferred to Terminal.Start — never Plugin.Awake!)
        PatchMethod(harmony, typeof(Terminal).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TerminalStartPostfix));
        PatchMethod(harmony, typeof(Terminal).GetMethod("BeginUsingTerminal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TerminalBeginUsingPostfix));
        PatchMethod(harmony, typeof(Terminal).GetMethod("TextPostProcess", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(TerminalTextPostProcessPrefix), postfix: nameof(TerminalTextPostProcessPostfix));
        PatchMethod(harmony, typeof(Terminal).GetMethod("LoadNewNode", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TerminalLoadNewNodePostfix));
        PatchMethod(harmony, typeof(Terminal).GetMethod("PlayBroadcastCodeEffect", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TerminalPlayBroadcastPostfix));

        // 6. Dungeon generation weathered signs (sync + async/Loadstone + client RPC + late doors/unlockables/decorations/suits/badges), Spider safe mode, Clipboard/StickyNote items
        PatchMethod(harmony, typeof(RoundManager).GetMethod("FinishGeneratingLevel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(FinishGeneratingLevelPostfix));
        PatchMethod(harmony, typeof(RoundManager).GetMethod("FinishGeneratingNewLevelClientRpc", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(FinishGeneratingLevelPostfix));
        PatchMethod(harmony, typeof(RoundManager).GetMethod("Generator_OnGenerationStatusChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(DungeonGenerationStatusPostfix));
        PatchMethod(harmony, typeof(EntranceTeleport).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(EntranceTeleportAwakePostfix));
        PatchMethod(harmony, typeof(StartOfRound).GetMethod("SpawnUnlockable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(SpawnUnlockablePostfix));
        PatchMethod(harmony, typeof(AutoParentToShip).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(AutoParentToShipAwakePostfix));
        PatchMethod(harmony, typeof(PlayerControllerB).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(PlayerControllerStartPostfix));
        PatchMethod(harmony, typeof(UnlockableSuit).GetMethod("SwitchSuitForPlayer", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(SwitchSuitForPlayerPostfix));
        PatchMethod(harmony, typeof(SandSpiderAI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(SandSpiderStartPostfix));
        PatchMethod(harmony, typeof(GrabbableObject).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(GrabbableStartPostfix));

        // 7. Vanilla Keybind Remapping Panel (translates action names while protecting physical keycaps)
        PatchMethod(harmony, typeof(KepRemapPanel).GetMethod("LoadKeybindsUI", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(LoadKeybindsUiPostfix));

        // 8. Company Audio Subtitles (ship speaker, TV, company desk mic)
        PatchMethod(harmony, typeof(HUDManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(HudStartPostfix));
        PatchMethod(harmony, typeof(DepositItemsDesk).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(DepositDeskStartPostfix));
        PatchMethod(harmony, typeof(TVScript).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TvOnEnablePostfix));
        PatchMethod(harmony, typeof(TVScript).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(TvOnDisablePrefix));
        PatchMethod(harmony, typeof(TVScript).GetMethod("TurnTVOnOff", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(TvPowerChangedPostfix));
        PatchMethod(harmony, typeof(AudioSource).GetMethod(nameof(AudioSource.Play), Type.EmptyTypes), prefix: nameof(AudioSourcePlayPrefix));
        PatchMethod(harmony, typeof(AudioSource).GetMethod(nameof(AudioSource.PlayOneShot), new[] { typeof(AudioClip), typeof(float) }), prefix: nameof(AudioSourcePlayOneShotPrefix));
        PatchMethod(harmony, typeof(StartOfRound).GetMethod("DisableShipSpeakerLocalClient", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(DisableShipSpeakerPrefix));

        // 9. Chinese Chat & Terminal IME composition fix + Chinese/Pinyin terminal commands
        ChatImeCompat.Install(harmony);
        TerminalChineseCommandCompat.Install(harmony);

        LocalizationEngine.IsTextProtectedCallback = IsTextProtectedForRefresh;
        LocalizationEngine.RefreshTmpTextCallback = RefreshTmpTextForEngine;
        LocalizationEngine.OnReloaded -= OnLocalesReloaded;
        LocalizationEngine.OnReloaded += OnLocalesReloaded;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Plugin.Log.LogInfo("[Patches] Core Harmony hooks installed.");
    }

    public static void Shutdown()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        LocalizationEngine.OnReloaded -= OnLocalesReloaded;
        LocalizationEngine.IsTextProtectedCallback = null;
        LocalizationEngine.RefreshTmpTextCallback = null;
        TerminalChineseCommandCompat.ClearCache();
        LocalizedCatalogueNodeIds.Clear();
        OriginalCatalogueNodes.Clear();
        FittedMeteorTextIds.Clear();
        ScannerLastTextById.Clear();
        ScannerTextsByElementId.Clear();
    }

    private static bool IsTextProtectedForRefresh(TMP_Text text)
    {
        if (UiProtectionRegistry.IsProtected(text))
            return true;
        byte flags = GetTmpClassFlags(text);
        if ((flags & FlagAlwaysSkip) != 0)
            return true;
        if ((flags & FlagLethalConfig) != 0 && !LethalChineseConfig.IsLethalConfigTranslationEnabled)
            return true;
        return false;
    }

    private static string? RefreshTmpTextForEngine(TMP_Text text, string sourceText)
    {
        if (Plugin.IsShuttingDown || _inTranslation || text == null || string.IsNullOrEmpty(sourceText))
            return null;

        byte flags = GetTmpClassFlags(text);
        if ((flags & FlagAlwaysSkip) != 0)
            return null;
        if ((flags & FlagLethalConfig) != 0 && !LethalChineseConfig.IsLethalConfigTranslationEnabled)
            return null;

        _inTranslation = true;
        try
        {
            string translated = TranslateTmpByFlags(sourceText, flags);
            if (!string.Equals(translated, text.text, StringComparison.Ordinal))
                text.text = translated;
            if ((flags & FlagControlTip) != 0)
                KeycapTypographyService.ApplyToTipText(text);
            return text.text;
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void OnLocalesReloaded()
    {
        _lastHoverTipId = 0;
        _lastHoverTipText = null;
        _lastProcessedTerminalNodeId = 0;
        _lastProcessedTerminalOutput = null;
        ScannerLastTextById.Clear();

        // Restore original Bestiary / Sigurd node titles so they cleanly re-localize on next Terminal open!
        LocalizedCatalogueNodeIds.Clear();
        foreach (var kv in OriginalCatalogueNodes)
        {
            var (node, orig) = kv.Value;
            if (node != null && !string.IsNullOrEmpty(orig))
                node.creatureName = orig;
        }
    }

    private static void PatchMethod(Harmony harmony, MethodBase? target, string? prefix = null, string? postfix = null)
    {
        if (target == null)
            return;

        try
        {
            var pre = prefix != null ? new HarmonyMethod(typeof(CorePatches), prefix) : null;
            var post = postfix != null ? new HarmonyMethod(typeof(CorePatches), postfix) : null;
            harmony.Patch(target, prefix: pre, postfix: post);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Patches] Failed to patch {target.DeclaringType?.Name}.{target.Name}: {ex.Message}");
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Plugin.IsShuttingDown)
            return;

        ModCompatRegistry.RefreshInstalledModsIfChanged();
        TerminalChineseCommandCompat.ClearCache();
        UiProtectionRegistry.Clear();
        LocalizedCatalogueNodeIds.Clear();
        FittedMeteorTextIds.Clear();
        ScannerTextsByElementId.Clear();
        ScannerLastTextById.Clear();
        _lastHoverTipId = 0;
        _lastHoverTipText = null;
        _lastProcessedTerminalNodeId = 0;
        _lastProcessedTerminalOutput = null;
        PlayerNameCompatService.ResetSceneCache();
        KeycapTypographyService.ResetCache();
        LocalizationEngine.RefreshAllSceneTexts();
    }

    private static void TmpFontAssetAwakePostfix(TMP_FontAsset __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            FontEngine.EnsureFontAssetHasChineseFallback(__instance);
    }

    /// <summary>
    /// Guards against the Unity 2022 / TMP 3.0.6 bug where TMP_SelectionCaret.Cull(clipRect, true)
    /// calls CanvasUpdateRegistry.RegisterCanvasElementForGraphicRebuild(this) while already inside
    /// a CanvasUpdateRegistry graphic rebuild loop, logging an error when Terminal/InputFields open.
    /// </summary>
    private static bool TmpSelectionCaretCullPrefix(TMP_SelectionCaret __instance, bool validRect)
    {
        if (!validRect || __instance == null)
            return true;

        if (CanvasUpdateRegistry.IsRebuildingGraphics())
        {
            var cr = __instance.canvasRenderer;
            if (cr != null)
                cr.cull = false;
            return false;
        }

        return true;
    }

    private static bool RegisterCanvasGraphicRebuildPrefix(ICanvasElement element)
    {
        if (element is TMP_SelectionCaret && CanvasUpdateRegistry.IsRebuildingGraphics())
            return false;
        return true;
    }

    private static bool TryRegisterCanvasGraphicRebuildPrefix(ICanvasElement element, ref bool __result)
    {
        if (element is TMP_SelectionCaret && CanvasUpdateRegistry.IsRebuildingGraphics())
        {
            __result = false;
            return false;
        }
        return true;
    }

    private static byte GetTmpClassFlags(TMP_Text text)
    {
        if (UiProtectionRegistry.TryGetCachedFlags(text, out byte cached))
            return cached;

        byte flags = 0;

        bool alwaysSkip =
            UiProtectionRegistry.IsProtected(text) ||
            LocalizationEngine.IsEditableInputText(text) ||
            (GameNetworkManager.Instance?.localPlayerController != null &&
             ReferenceEquals(text, GameNetworkManager.Instance.localPlayerController.cursorTip)) ||
            (HUDManager.Instance != null && ReferenceEquals(text, HUDManager.Instance.chatText)) ||
            IsProtectedPlayerName(text);

        if (!alwaysSkip)
        {
            var lobbySlot = text.GetComponentInParent<LobbySlot>();
            if (lobbySlot != null &&
                (ReferenceEquals(text, lobbySlot.LobbyName) || ReferenceEquals(text, lobbySlot.playerCount)))
            {
                alwaysSkip = true;
            }
        }

        if (!alwaysSkip)
        {
            var settingsOpt = text.GetComponentInParent<SettingsOption>(true);
            if (settingsOpt != null && ReferenceEquals(settingsOpt.currentlyUsedKeyText, text))
            {
                UiProtectionRegistry.MarkPhysicalKey(text);
                alwaysSkip = true;
            }
        }

        if (alwaysSkip)
            flags |= FlagAlwaysSkip;

        if (IsLethalConfigElement(text))
            flags |= FlagLethalConfig;

        bool isPlanetDisplay =
            (StartOfRound.Instance != null && ReferenceEquals(text, StartOfRound.Instance.screenLevelDescription)) ||
            (HUDManager.Instance != null &&
             (ReferenceEquals(text, HUDManager.Instance.planetInfoSummaryText) ||
              ReferenceEquals(text, HUDManager.Instance.planetInfoHeaderText)));

        if (isPlanetDisplay)
            flags |= FlagPlanetDisplay;

        if (HUDManager.Instance?.controlTipLines != null)
        {
            var tipLines = HUDManager.Instance.controlTipLines;
            for (int i = 0; i < tipLines.Length; i++)
            {
                if (ReferenceEquals(text, tipLines[i]))
                {
                    flags |= FlagControlTip;
                    break;
                }
            }
        }

        if (!alwaysSkip && IsEmoteLabel(text.transform))
            flags |= UiProtectionRegistry.FlagEmoteWheel;
        if (!alwaysSkip && ModLocaleRegistry.IsEmergencyDiceActive && IsEmergencyDiceUi(text.transform))
            flags |= UiProtectionRegistry.FlagEmergencyDiceUi;
        UiProtectionRegistry.SetCachedFlags(text, flags);
        return flags;
    }

    private static bool IsEmergencyDiceUi(Transform element)
    {
        for (var p = element; p != null; p = p.parent)
        {
            string n = p.name;
            if (n.StartsWith("DebugMenu", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("NewSelectMenu", StringComparison.OrdinalIgnoreCase) ||
                n.StartsWith("Choose Effect", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static bool IsEmoteLabel(Transform element)
    {
        switch (element.name)
        {
            case "EmoteLabel":
            case "CurrentEmoteText":
            case "EmoteInfo":
                return true;
            case "Name":
            case "Text":
            case "Label":
                for (var parent = element.parent; parent != null; parent = parent.parent)
                {
                    if (parent.name is "EmoteLoadouts" or "RadialElements" or "ShiftWheel")
                        return true;
                }
                break;
        }
        return false;
    }

    private static bool ShouldSkipTmpText(TMP_Text text, string? value, out byte classFlags)
    {
        classFlags = 0;
        if (string.IsNullOrEmpty(value) || !LocalizationEngine.ContainsAsciiLetter(value))
            return true;

        int maxLen = MaxGlobalTmpSetterLength;
        if (value!.Length > maxLen)
        {
            // Allow BrutalCompanyMinus / BrutalCompanyMinusExtraReborn <br>-delimited EventGUI panels (FixedString4096Bytes).
            bool isBrutalPanel = ModLocaleRegistry.IsBcmActive &&
                                 (string.Equals(text.name, "EventText", StringComparison.Ordinal) ||
                                  BrutalCompanyTranslator.LooksLikeBrutalPanel(value));
            if (!isBrutalPanel || value.Length > MaxBrutalPanelLength)
                return true;
        }

        // Protect single-letter grades (A/B/C/D/S/F)
        if (value.Trim().Length == 1)
            return true;

        if (UiProtectionRegistry.IsProtected(text))
        {
            classFlags = FlagAlwaysSkip;
            return true;
        }

        classFlags = GetTmpClassFlags(text);
        if ((classFlags & FlagAlwaysSkip) != 0)
            return true;

        if ((classFlags & FlagLethalConfig) != 0 && !LethalChineseConfig.IsLethalConfigTranslationEnabled)
            return true;

        return false;
    }

    private static bool IsProtectedPlayerName(TMP_Text text)
    {
        string n = text.name;
        if (string.Equals(n, "PlayerName", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(n, "UsernameText", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(n, "PlayerUsername", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(n, "PlayerNameText", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(n, "UsernameBillboard", StringComparison.OrdinalIgnoreCase))
            return true;

        var pcb = text.GetComponentInParent<PlayerControllerB>(true);
        if (pcb != null && ReferenceEquals(pcb.usernameBillboardText, text))
            return true;

        // Protect ONLY the actual usernameHeader inside QuickMenuManager.playerListSlots,
        // NOT sibling UI labels like "Voice Volume" or "Kick" buttons.
        var p = text.transform.parent;
        if (p != null && p.name.StartsWith("PlayerListSlot", StringComparison.OrdinalIgnoreCase))
        {
            var qm = text.GetComponentInParent<QuickMenuManager>(true);
            if (qm?.playerListSlots != null)
            {
                for (int i = 0; i < qm.playerListSlots.Length; i++)
                {
                    var slot = qm.playerListSlots[i];
                    if (slot != null && ReferenceEquals(slot.usernameHeader, text))
                        return true;
                }
            }
        }

        return false;
    }

    private static void ObserveLabel(TMP_Text text, byte flags, string original, string result, bool inspectStack)
    {
        if (!LethalChineseConfig.IsCollectMissingEnabled || original != result) return;
        if ((flags & FlagLethalConfig) != 0) return; // Config values may contain user data. Collect descriptions at the info box instead.

        string area;
        if ((flags & FlagControlTip) != 0) area = "Controls";
        else if ((flags & FlagPlanetDisplay) != 0) area = "PlanetInfo";
        else if (text.GetComponentInParent<SettingsOption>(true) != null) area = "Settings";
        else if (text.GetComponentInParent<Terminal>(true) != null) area = "Terminal";
        else if (text.GetComponentInParent<HUDManager>(true) != null) area = "HUD";
        else if (text.GetComponentInParent<MenuManager>(true) != null || text.GetComponentInParent<QuickMenuManager>(true) != null) area = "Menu";
        else area = "UI";

        MissingText.Observe(area, original, result, context: text, inspectStack: inspectStack);
    }

    private static void TmpOnEnablePostfix(TMP_Text __instance)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null)
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(__instance.font);

        string current = __instance.text;
        if (ShouldSkipTmpText(__instance, current, out byte flags))
            return;

        _inTranslation = true;
        try
        {
            string translated = TranslateTmpByFlags(current, flags);
            ObserveLabel(__instance, flags, current, translated, inspectStack: false);
            if (!string.Equals(translated, current, StringComparison.Ordinal))
            {
                LocalizationEngine.RememberOriginalText(__instance, current, translated);
                __instance.text = translated;
            }
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static string TranslateTmpByFlags(string raw, byte flags)
    {
        if ((flags & FlagPlanetDisplay) != 0)
            return DynamicTranslator.TranslatePlanetInfo(raw);
        if ((flags & FlagControlTip) != 0)
            return DynamicTranslator.TranslateControlTip(raw);
        if ((flags & UiProtectionRegistry.FlagEmoteWheel) != 0)
            return EmoteLabels.Translate(raw);
        if ((flags & UiProtectionRegistry.FlagEmergencyDiceUi) != 0 &&
            ModLocaleRegistry.IsEmergencyDiceActive &&
            EmergencyDiceTranslator.TryTranslateTip(raw, out var edUi))
            return edUi;

        string tr = LocalizationEngine.Translate(raw);
        if ((flags & FlagLethalConfig) != 0 &&
            string.Equals(tr, raw, StringComparison.Ordinal) &&
            ModLocaleRegistry.IsEmergencyDiceActive &&
            EmergencyDiceTranslator.TryTranslateConfigLabel(raw, out var edCfg))
            return edCfg;
        return tr;
    }

    private static void TmpTextSetPrefix(TMP_Text __instance, ref string value)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null)
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(__instance.font);

        if (ShouldSkipTmpText(__instance, value, out byte classFlags))
            return;

        string original = value;
        _inTranslation = true;
        try
        {
            value = TranslateTmpByFlags(value, classFlags);
            ObserveLabel(__instance, classFlags, original, value, inspectStack: true);
            if (!string.Equals(value, original, StringComparison.Ordinal))
                LocalizationEngine.RememberOriginalText(__instance, original, value);
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void TmpSetTextPrefix(TMP_Text __instance, ref string sourceText)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null)
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(__instance.font);

        if (ShouldSkipTmpText(__instance, sourceText, out byte classFlags))
            return;

        string original = sourceText;
        _inTranslation = true;
        try
        {
            sourceText = TranslateTmpByFlags(sourceText, classFlags);
            ObserveLabel(__instance, classFlags, original, sourceText, inspectStack: true);
            if (!string.Equals(sourceText, original, StringComparison.Ordinal))
                LocalizationEngine.RememberOriginalText(__instance, original, sourceText);
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void UguiTextSetPrefix(Text __instance, ref string value)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null)
            return;

        if (string.IsNullOrEmpty(value) || !LocalizationEngine.ContainsAsciiLetter(value))
            return;

        if (__instance.GetComponentInParent<InputField>() != null)
            return;

        _inTranslation = true;
        try
        {
            value = IsEmoteLabel(__instance.transform) ? EmoteLabels.Translate(value) : LocalizationEngine.Translate(value);
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void TextMeshSetPrefix(TextMesh __instance, ref string value)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null)
            return;

        if (string.IsNullOrEmpty(value) || !LocalizationEngine.ContainsAsciiLetter(value))
            return;

        _inTranslation = true;
        try
        {
            value = LocalizationEngine.Translate(value);
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void HoverTipPostfix(PlayerControllerB __instance)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null || __instance.cursorTip == null)
            return;

        string current = __instance.cursorTip.text;
        if (string.IsNullOrEmpty(current))
        {
            _lastHoverTipText = null;
            return;
        }

        int tipId = __instance.cursorTip.GetInstanceID();
        if (tipId == _lastHoverTipId && string.Equals(current, _lastHoverTipText, StringComparison.Ordinal))
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(__instance.cursorTip.font);

        _inTranslation = true;
        try
        {
            if (LocalizationEngine.ContainsAsciiLetter(current))
            {
                string translated = DynamicTranslator.TranslateControlTip(current);
                if (!string.Equals(translated, current, StringComparison.Ordinal))
                    __instance.cursorTip.text = translated;
                else
                    MissingText.Observe("HoverTip", current, translated, context: __instance.cursorTip, inspectStack: false);
            }
            KeycapTypographyService.ApplyToTipText(__instance.cursorTip);
            LocalizationEngine.UpdateLastTranslated(__instance.cursorTip, __instance.cursorTip.text);
            FontEngine.RepairSubMeshMaterials(__instance.cursorTip);
            _lastHoverTipId = tipId;
            _lastHoverTipText = __instance.cursorTip.text;
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void PlayerBillboardPostfix(PlayerControllerB __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            PlayerNameCompatService.ApplyToPlayerBillboard(__instance);
    }

    private static void ChangeControlTipPostfix(HUDManager __instance, int toolTipNumber)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null)
            return;

        HudLayoutService.RefreshIfSlotsChanged(__instance);

        var lines = __instance.controlTipLines;
        if (lines == null || toolTipNumber < 0 || toolTipNumber >= lines.Length)
            return;

        var tip = lines[toolTipNumber];
        if (tip == null || string.IsNullOrEmpty(tip.text))
            return;

        _inTranslation = true;
        try
        {
            FontEngine.EnsureFontAssetHasChineseFallback(tip.font);
            if (LocalizationEngine.ContainsAsciiLetter(tip.text))
            {
                string orig = tip.text;
                string tr = DynamicTranslator.TranslateControlTip(orig);
                if (!string.Equals(tr, orig, StringComparison.Ordinal))
                {
                    tip.text = tr;
                    LocalizationEngine.RememberOriginalText(tip, orig, tr);
                }
            }
            KeycapTypographyService.ApplyToTipText(tip);
            LocalizationEngine.UpdateLastTranslated(tip, tip.text);
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void ChangeControlTipMultiplePostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null)
            return;

        HudLayoutService.RefreshIfSlotsChanged(__instance);

        var lines = __instance.controlTipLines;
        if (lines == null)
            return;

        _inTranslation = true;
        try
        {
            for (int i = 0; i < lines.Length; i++)
            {
                var tip = lines[i];
                if (tip == null || string.IsNullOrEmpty(tip.text))
                    continue;

                FontEngine.EnsureFontAssetHasChineseFallback(tip.font);
                if (LocalizationEngine.ContainsAsciiLetter(tip.text))
                {
                    string orig = tip.text;
                    string tr = DynamicTranslator.TranslateControlTip(orig);
                    if (!string.Equals(tr, orig, StringComparison.Ordinal))
                    {
                        tip.text = tr;
                        LocalizationEngine.RememberOriginalText(tip, orig, tr);
                    }
                }
                KeycapTypographyService.ApplyToTipText(tip);
                LocalizationEngine.UpdateLastTranslated(tip, tip.text);
            }
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void DisplayTipPrefix(ref string headerText, ref string bodyText)
    {
        if (Plugin.IsShuttingDown)
            return;

        bool edActive = ModLocaleRegistry.IsEmergencyDiceActive;
        if (!string.IsNullOrEmpty(headerText))
        {
            string origHeader = headerText;
            headerText = edActive && EmergencyDiceTranslator.TryTranslateTip(headerText, out var edH)
                ? edH
                : LocalizationEngine.Translate(headerText);
            MissingText.Observe("Tip", origHeader, headerText, inspectStack: true);
        }
        if (!string.IsNullOrEmpty(bodyText))
        {
            string origBody = bodyText;
            bodyText = edActive && EmergencyDiceTranslator.TryTranslateTip(bodyText, out var edB)
                ? edB
                : LocalizationEngine.Translate(bodyText);
            MissingText.Observe("Tip", origBody, bodyText, inspectStack: true);
        }
    }

    private static void DisplayStatusEffectPrefix(ref string statusEffect)
    {
        if (!Plugin.IsShuttingDown && !string.IsNullOrEmpty(statusEffect))
        {
            string orig = statusEffect;
            statusEffect = LocalizationEngine.Translate(statusEffect);
            MissingText.Observe("StatusEffect", orig, statusEffect, inspectStack: true);
        }
    }

    private static void DisplayGlobalNotificationPrefix(ref string displayText)
    {
        if (!Plugin.IsShuttingDown && !string.IsNullOrEmpty(displayText))
        {
            string orig = displayText;
            displayText = LocalizationEngine.Translate(displayText);
            MissingText.Observe("Notification", orig, displayText, inspectStack: true);
        }
    }

    private static void ReadDialoguePrefix(DialogueSegment[]? dialogueArray)
    {
        if (Plugin.IsShuttingDown || dialogueArray == null)
            return;

        for (int i = 0; i < dialogueArray.Length; i++)
        {
            var seg = dialogueArray[i];
            if (seg == null) continue;
            if (!string.IsNullOrEmpty(seg.speakerText))
                seg.speakerText = LocalizationEngine.Translate(seg.speakerText);
            if (!string.IsNullOrEmpty(seg.bodyText))
                seg.bodyText = LocalizationEngine.Translate(seg.bodyText);
        }
    }

    private static void ReadDialoguePostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        // Prevent narrow single-line dialogue header bar (e.g. "PILOT COMPUTER" -> "导航电脑")
        // from truncating taller Chinese glyphs to blank.
        var header = __instance.dialogeBoxHeaderText;
        if (header != null)
        {
            FontEngine.EnsureFontAssetHasChineseFallback(header.font);
            header.enableWordWrapping = false;
            header.overflowMode = TextOverflowModes.Overflow;
            if (header.fontSize > 24f)
                header.fontSize = 24f;
            FontEngine.RepairSubMeshMaterials(header);
        }

        var body = __instance.dialogeBoxText;
        if (body != null)
        {
            FontEngine.EnsureFontAssetHasChineseFallback(body.font);
            body.enableWordWrapping = true;
            body.overflowMode = TextOverflowModes.Overflow;
            FontEngine.RepairSubMeshMaterials(body);
        }
    }

    /// <summary>
    /// Guards against the Lethal Company v81 vanilla bug where Challenge Moon lobbies
    /// use LobbySlotPrefabChallenge with unassigned modStateUnknownIcon/modStateTrueIcon,
    /// throwing NullReferenceException and aborting the Steam lobby list coroutine.
    /// </summary>
    private static bool LobbySlotSetModdedIconPrefix(LobbySlot __instance, ModdedState moddedState)
    {
        if (__instance == null)
            return false;

        int raw = (int)moddedState;
        if (raw == 0 && __instance.modStateUnknownIcon == null)
            return false;

        if (raw == 2 && __instance.modStateTrueIcon == null)
            return false;

        return true;
    }

    private static void LobbySlotSetModdedIconPostfix(LobbySlot __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            PlayerNameCompatService.ApplyToLobbySlot(__instance);
    }

    private static void AddChatMessagePrefix(ref string chatMessage, string nameOfUserWhoTyped)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(chatMessage))
            return;

        // Translate system messages only; never alter player-typed chat
        if (string.IsNullOrEmpty(nameOfUserWhoTyped))
        {
            ModCompatHooks.CorrectLobbyImprovementsKickMessage(ref chatMessage);
            chatMessage = DynamicTranslator.TranslateSystemChat(chatMessage);
        }
    }

    private static void MapScreenPostfix(StartOfRound __instance)
    {
        if (Plugin.IsShuttingDown || _inTranslation || __instance == null || __instance.screenLevelDescription == null)
            return;

        var desc = __instance.screenLevelDescription;
        FontEngine.EnsureFontAssetHasChineseFallback(desc.font);
        desc.richText = true;
        desc.enableWordWrapping = true;
        desc.overflowMode = TextOverflowModes.Overflow;
        desc.characterSpacing = 0f;
        desc.wordSpacing = 0f;
        desc.lineSpacing = 0f;
        desc.paragraphSpacing = 0f;
        if (desc.fontSize > 26f)
            desc.fontSize = 26f;

        string current = desc.text;
        if (string.IsNullOrEmpty(current) || !LocalizationEngine.ContainsAsciiLetter(current))
            return;

        _inTranslation = true;
        try
        {
            string translated = DynamicTranslator.TranslatePlanetInfo(current);
            if (!string.Equals(translated, current, StringComparison.Ordinal))
                desc.text = translated;
            FontEngine.RepairSubMeshMaterials(desc);
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void HangarShipDoorStartPostfix(HangarShipDoor __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        if (__instance.hydraulicsDisplay != null)
            LocalizationEngine.TranslateTree(__instance.hydraulicsDisplay.transform);
    }

    private static void VehicleStartPostfix(VehicleController __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        if (LethalChineseConfig.IsCruiserTexturesEnabled)
            TextureEngine.ApplyToHierarchy(__instance.transform, checkFireExitDoors: false);

        // Never mutate InteractTrigger.hoverTip / disabledHoverTip / holdTip here:
        // vanilla uses "[LMB]" as a runtime interact-key placeholder replaced by
        // PlayerControllerB.SetHoverTipAndCurrentInteractTrigger (e.g. "[E]"),
        // after which HoverTipPostfix translates cursorTip.text in the display layer.
    }

    private static void VehicleDestroyCarPostfix(VehicleController __instance)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsCruiserTexturesEnabled || __instance == null)
            return;

        TextureEngine.ApplyToHierarchy(__instance.transform, checkFireExitDoors: false);
    }

    private static void StartOfRoundStartPostfix()
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsAnyTextureEnabled)
            return;

        TextureEngine.ApplyToLoadedScene();
    }

    private static void MenuManagerEnablePanelPostfix(MenuManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        LocalizationEngine.TranslateDropdowns(__instance.transform);
        FitLoadingBoxText(__instance.transform);
    }

    private static void PreInitScenePostfix(PreInitSceneScript __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        LocalizationEngine.TranslateTree(__instance.transform.root);
        // PreInitSceneScript lives on InitSceneScript, sibling to Canvas — normalize hover labels across the active scene.
        var roots = __instance.gameObject.scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
            NormalizeLaunchModeHoverLabels(roots[i].transform);
    }

    private static void NormalizeLaunchModeHoverLabels(Transform root)
    {
        // Keep hovered highlight texts ("  Online" / "  LAN") aligned with unhovered "> 在线" / "> 局域网"
        // so hover states never jump to longer "在线模式" / "局域网模式" and collide with "(推荐)".
        var texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null || string.IsNullOrEmpty(t.text))
                continue;
            string parentName = t.transform.parent != null ? t.transform.parent.name : string.Empty;
            if (string.Equals(parentName, "OnlineButton", StringComparison.OrdinalIgnoreCase) &&
                (t.text.Contains("在线模式") || t.text.Contains("線上模式")))
            {
                string fixedLabel = ChineseVariantConverter.ApplyVariant("  在线");
                LocalizationEngine.RememberOriginalText(t, "  Online", fixedLabel);
                t.text = fixedLabel;
            }
            else if (string.Equals(parentName, "LANButton", StringComparison.OrdinalIgnoreCase) &&
                     (t.text.Contains("局域网模式") || t.text.Contains("區域網路模式")))
            {
                string fixedLabel = ChineseVariantConverter.ApplyVariant("  局域网");
                LocalizationEngine.RememberOriginalText(t, "  LAN", fixedLabel);
                t.text = fixedLabel;
            }
        }
    }

    private static void FitLoadingBoxText(Transform root)
    {
        // LoadingTextContainer is 128.9x36.2; enable auto-sizing on LoadingText so multi-character Chinese
        // loading/connecting messages stay neatly inside the box frame.
        var loading = root.Find("MenuContainer/LoadingScreen/LoadingTextContainer/LoadingText")
                      ?? root.Find("LoadingScreen/LoadingTextContainer/LoadingText");
        var tmp = loading != null ? loading.GetComponent<TMP_Text>() : null;
        if (tmp == null)
            return;

        if (!tmp.enableAutoSizing)
        {
            float maxSz = tmp.fontSize > 8f ? tmp.fontSize : 19f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 10f;
            tmp.fontSizeMax = maxSz;
        }
    }

    private static void SaveFileSlotOnEnablePostfix(SaveFileUISlot __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            LocalizationEngine.TranslateTree(__instance.transform);
    }

    private static void DeleteFileButtonPostfix(DeleteFileButton __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null && __instance.deleteFileText != null)
            TranslateHudTmp(__instance.deleteFileText);
    }

    private static void QuickMenuOpenPostfix(QuickMenuManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        ApplyQuickMenuLobbyHeader(__instance);
        PlayerNameCompatService.ApplyToQuickMenuPlayerList(__instance);
        LocalizationEngine.TranslateDropdowns(__instance.transform);
    }

    private static void QuickMenuEnablePanelPostfix(QuickMenuManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        ApplyQuickMenuLobbyHeader(__instance);
        PlayerNameCompatService.ApplyToQuickMenuPlayerList(__instance);
        LocalizationEngine.TranslateDropdowns(__instance.transform);
    }

    private static void QuickMenuAddUserPostfix(QuickMenuManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            PlayerNameCompatService.ApplyToQuickMenuPlayerList(__instance);
    }

    private static void QuickMenuLeaveGamePostfix(QuickMenuManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance?.leaveGameConfirmPanel != null)
            LocalizationEngine.TranslateTree(__instance.leaveGameConfirmPanel.transform);
    }

    private static void QuickMenuKickPostfix(QuickMenuManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance?.ConfirmKickUserPanel != null)
            LocalizationEngine.TranslateTree(__instance.ConfirmKickUserPanel.transform);
    }

    internal static void ApplyQuickMenuLobbyHeader(QuickMenuManager? menu)
    {
        var header = menu?.playerListPanel?.transform.Find("Image/Header")?.GetComponent<TMP_Text>();
        if (header == null || string.IsNullOrEmpty(header.text))
            return;

        if (DynamicTranslator.TryTranslateLobbyHeader(header.text, out var translated) &&
            !string.Equals(translated, header.text, StringComparison.Ordinal))
        {
            FontEngine.EnsureFontAssetHasChineseFallback(header.font);
            header.text = translated;
        }
    }

    private static void DisplayMenuNotificationPrefix(ref string notificationText, ref string buttonText)
    {
        if (Plugin.IsShuttingDown)
            return;

        if (!string.IsNullOrEmpty(notificationText))
            notificationText = LocalizationEngine.Translate(notificationText);
        if (!string.IsNullOrEmpty(buttonText))
            buttonText = LocalizationEngine.Translate(buttonText);
    }

    private static void TerminalStartPostfix()
    {
        if (Plugin.IsShuttingDown)
            return;

        ModCompatRegistry.RefreshInstalledModsIfChanged();
        TerminalFormatterCompat.EnsureInstalled(Plugin.HarmonyInstance);
        InteractiveTerminalCompat.EnsureInstalled(Plugin.HarmonyInstance);
        ModCompatHooks.InstallInGameHooks(Plugin.HarmonyInstance);
    }

    private static void TerminalTextPostProcessPrefix(ref string modifiedDisplayText)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(modifiedDisplayText))
            return;

        // Translate raw TerminalNode templates BEFORE vanilla replaces [totalCost], [playerCredits],
        // [variableAmount], [currentDay], [companyBuyingPercent], [unlockedStoryLogs], etc.
        if (LocalizationEngine.TryTranslateWholeBlock(modifiedDisplayText, out var translated))
            modifiedDisplayText = translated;
    }

    private static void TerminalTextPostProcessPostfix(TerminalNode? node, ref string __result)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(__result))
            return;

        __result = DynamicTranslator.TranslateTerminalPostProcessResidue(__result);
        __result = LocalizationEngine.TranslateMultiline(__result);
        _lastProcessedTerminalNodeId = node != null ? node.GetInstanceID() : 0;
        _lastProcessedTerminalOutput = __result;
    }

    private static void TerminalLoadNewNodePostfix(Terminal __instance)
    {
        if (Plugin.IsShuttingDown || __instance?.screenText?.textComponent == null)
            return;

        if (!__instance.screenText.richText)
            __instance.screenText.richText = true;
        if (!__instance.screenText.textComponent.richText)
            __instance.screenText.textComponent.richText = true;
        FontEngine.EnsureFontAssetHasChineseFallback(__instance.screenText.textComponent.font);

        string original = __instance.screenText.text ?? string.Empty;
        if (string.IsNullOrEmpty(original) || __instance.textAdded != 0)
            return;

        // Never re-run line-by-line translation on screens already formatted by TerminalFormatterCompat
        // (prevents double "(实验) (实验)" and preserves CJK column alignment).
        if (TerminalFormatterCompat.WasRecentlyFormatted(original))
            return;

        int nodeId = __instance.currentNode != null ? __instance.currentNode.GetInstanceID() : 0;
        if (nodeId != 0 && nodeId == _lastProcessedTerminalNodeId &&
            !string.IsNullOrEmpty(_lastProcessedTerminalOutput) &&
            (string.Equals(original, _lastProcessedTerminalOutput, StringComparison.Ordinal) ||
             original.EndsWith(_lastProcessedTerminalOutput, StringComparison.Ordinal)))
        {
            _lastProcessedTerminalNodeId = 0;
            _lastProcessedTerminalOutput = null;
            return;
        }

        if (!LocalizationEngine.ContainsAsciiLetter(original))
            return;

        string translated = LocalizationEngine.TranslateMultiline(original);
        if (string.Equals(translated, original, StringComparison.Ordinal))
            return;

        bool prevModifying = false;
        bool hasModifying = false;
        try
        {
            if (TerminalModifyingTextField != null)
            {
                prevModifying = (bool)TerminalModifyingTextField.GetValue(__instance);
                TerminalModifyingTextField.SetValue(__instance, true);
                hasModifying = true;
            }
        }
        catch { }

        try
        {
            __instance.currentText = translated;
            __instance.textAdded = 0;
            __instance.screenText.text = translated;
            __instance.currentText = __instance.screenText.text;
            __instance.textAdded = 0;
        }
        finally
        {
            if (hasModifying && TerminalModifyingTextField != null)
            {
                try { TerminalModifyingTextField.SetValue(__instance, prevModifying); } catch { }
            }
        }
    }

    private static void TerminalPlayBroadcastPostfix(Terminal __instance)
    {
        if (!Plugin.IsShuttingDown && __instance?.codeBroadcastAnimator != null)
            LocalizationEngine.TranslateTree(__instance.codeBroadcastAnimator.transform);
    }

    private static void FinishGeneratingLevelPostfix()
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsAnyTextureEnabled)
            return;

        TextureEngine.ApplyToLoadedScene();
    }

    private static void DungeonGenerationStatusPostfix(object? status)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsAnyTextureEnabled || status == null)
            return;

        if (string.Equals(status.ToString(), "Complete", StringComparison.OrdinalIgnoreCase))
            TextureEngine.ApplyToLoadedScene();
    }

    private static void EntranceTeleportAwakePostfix(EntranceTeleport __instance)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsShipAndSignTexturesEnabled || __instance == null)
            return;

        TextureEngine.EnqueueFireExitDoor(__instance);
    }

    private static void SpawnUnlockablePostfix(StartOfRound __instance, int unlockableIndex)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsAnyTextureEnabled || __instance?.SpawnedShipUnlockables == null)
            return;

        if (__instance.SpawnedShipUnlockables.TryGetValue(unlockableIndex, out var go) && go != null)
            TextureEngine.ApplyToHierarchy(go.transform, checkFireExitDoors: false);
    }

    private static void AutoParentToShipAwakePostfix(AutoParentToShip __instance)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsAnyTextureEnabled || __instance == null)
            return;

        TextureEngine.ApplyToHierarchy(__instance.transform, checkFireExitDoors: false);
    }

    private static void PlayerControllerStartPostfix(PlayerControllerB __instance)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsHudAndCutsceneTexturesEnabled || __instance == null)
            return;

        TextureEngine.ApplyToPlayerBadges(__instance);
    }

    private static void SwitchSuitForPlayerPostfix(PlayerControllerB player)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsHudAndCutsceneTexturesEnabled || player == null)
            return;

        TextureEngine.ApplyToPlayerBadges(player);
    }

    private static void SandSpiderStartPostfix(SandSpiderAI __instance)
    {
        if (!Plugin.IsShuttingDown && LethalChineseConfig.IsShipAndSignTexturesEnabled)
            SpiderSafeModeService.Apply(__instance);
    }

    private static void GrabbableStartPostfix(GrabbableObject __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        if (LethalChineseConfig.IsAnyTextureEnabled)
            TextureEngine.ApplyToGrabbable(__instance);
        // Never mutate itemProperties.toolTips here: vanilla HUDManager.ChangeControlTipMultiple
        // replaces the "[RMB]" placeholder in toolTips with "[LMB]" (or "[R-Trigger]" on controller)
        // at display time, after which our Postfix translates the final control tip cleanly.
    }

    private static void TerminalBeginUsingPostfix(Terminal __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        TerminalChineseCommandCompat.EnsureTerminalInputFont(__instance);
        LocalizeCatalogueNodes(__instance.enemyFiles);
        LocalizeCatalogueNodes(__instance.logEntryFiles);
    }

    private static void LocalizeCatalogueNodes(IList<TerminalNode>? nodes)
    {
        if (nodes == null)
            return;

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (node == null)
                continue;
            int id = node.GetInstanceID();
            if (!LocalizedCatalogueNodeIds.Add(id))
                continue;

            string orig = node.creatureName;
            if (string.IsNullOrEmpty(orig) || orig.IndexOf("<color=", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            string cleanOrig = orig.Trim();
            OriginalCatalogueNodes[id] = (node, orig);
            if (LocalizationEngine.TryTranslateFastExact(cleanOrig, out var cn))
                node.creatureName = $"{cleanOrig} <color=#808080>({cn})</color>";
        }
    }

    private static void SetSettingsOptionsTextPrefix(SettingsOptionType optionType, ref string setToText)
    {
        if (Plugin.IsShuttingDown || optionType != SettingsOptionType.MicDevice || string.IsNullOrEmpty(setToText))
            return;

        if (string.Equals(setToText, "No device found \n (click to refresh)", StringComparison.Ordinal))
        {
            setToText = ChineseVariantConverter.ApplyVariant("未找到设备\n（点击刷新）");
            return;
        }

        const string prefix = "Current input device: \n ";
        if (setToText.StartsWith(prefix, StringComparison.Ordinal))
            setToText = ChineseVariantConverter.ApplyVariant("当前输入设备：\n") + setToText.Substring(prefix.Length);
    }

    private static void UpdateScanNodesPostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        TranslateHudTmp(__instance.totalValueText);

        // Translate active scan popup boxes without ever mutating ScanNodeProperties
        var elements = __instance.scanElements;
        if (elements == null || elements.Length == 0)
            return;

        if (ScannerLastTextById.Count > 512)
            ScannerLastTextById.Clear();

        for (int i = 0; i < elements.Length; i++)
        {
            var el = elements[i];
            if (el == null || !el.gameObject.activeInHierarchy)
                continue;

            int elId = el.GetInstanceID();
            if (!ScannerTextsByElementId.TryGetValue(elId, out var texts))
            {
                texts = el.GetComponentsInChildren<TMP_Text>(true);
                ScannerTextsByElementId[elId] = texts;
            }

            for (int j = 0; j < texts.Length; j++)
            {
                var tmp = texts[j];
                if (tmp == null || !tmp.gameObject.activeInHierarchy) continue;
                string cur = tmp.text;
                if (string.IsNullOrEmpty(cur)) continue;

                int id = tmp.GetInstanceID();
                if (ScannerLastTextById.TryGetValue(id, out var last) && string.Equals(last, cur, StringComparison.Ordinal))
                    continue;

                if (LocalizationEngine.ContainsAsciiLetter(cur))
                {
                    FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);
                    string tr = LocalizationEngine.Translate(cur);
                    if (!string.Equals(tr, cur, StringComparison.Ordinal))
                    {
                        _inTranslation = true;
                        try { tmp.text = tr; }
                        finally { _inTranslation = false; }
                        cur = tr;
                    }
                    else
                    {
                        MissingText.Observe("ScanNode", cur, tr, context: tmp, inspectStack: false);
                    }
                }

                ScannerLastTextById[id] = cur;
            }
        }
    }

    private static void DisplayCreditsEarningPostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        TranslateHudTmp(__instance.moneyRewardsTotalText);
        TranslateHudTmp(__instance.moneyRewardsListText);
        if (__instance.moneyRewardsAnimator != null)
            LocalizationEngine.TranslateTree(__instance.moneyRewardsAnimator.transform);
    }

    private static void DisplayNewScrapFoundPostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance?.ScrapItemBoxes == null)
            return;

        for (int i = 0; i < __instance.ScrapItemBoxes.Length; i++)
        {
            var box = __instance.ScrapItemBoxes[i];
            if (box == null) continue;
            TranslateHudTmp(box.headerText);
            TranslateHudTmp(box.valueText);
        }
    }

    private static void DisplayNewDeadlinePostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            TranslateHudTmp(__instance.reachedProfitQuotaAnimator?.GetComponentInChildren<TMP_Text>(true));
    }

    private static void ApplyPenaltyPostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance?.statsUIElements == null)
            return;

        TranslateHudTmp(__instance.statsUIElements.penaltyAddition);
        TranslateHudTmp(__instance.statsUIElements.penaltyTotal);
    }

    private static void DisplayDaysLeftPostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            TranslateHudTmp(__instance.profitQuotaDaysLeftText);
    }

    private static void SetShipLeaveEarlyVotesPostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            TranslateHudTmp(__instance.holdButtonToEndGameEarlyVotesText);
    }

    private static void UpdateBoxesSpectateUiPostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
        {
            TranslateHudTmp(__instance.spectatingPlayerText);
            PlayerNameCompatService.ApplyToSpectateUi(__instance);
        }
    }

    private static void FillEndGameStatsPostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            EndGameUiService.ApplyEndGameStats(__instance);
    }

    private static void FillChallengeResultsStatsPostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            EndGameUiService.ApplyChallengeResults(__instance);
    }

    private static void ShowPlayersFiredScreenPostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            EndGameUiService.ApplyPlayersFiredScreen(__instance);
    }

    private static void MeteorShowerWarningPostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        var children = __instance.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != null && string.Equals(children[i].name, "MeteorShowerWarning", StringComparison.OrdinalIgnoreCase))
            {
                LocalizationEngine.TranslateTree(children[i]);
                FitMeteorWarningTypography(children[i]);
                return;
            }
        }
    }

    private static void FitMeteorWarningTypography(Transform root)
    {
        var texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null || string.IsNullOrEmpty(t.text))
                continue;

            FontEngine.EnsureFontAssetHasChineseFallback(t.font);
            if (!FittedMeteorTextIds.Add(t.GetInstanceID()))
                continue;

            t.enableWordWrapping = true;
            t.overflowMode = TextOverflowModes.Overflow;
            t.enableAutoSizing = true;
            t.fontSizeMin = 12f;
            t.fontSizeMax = Mathf.Clamp(t.fontSize > 0f ? t.fontSize * 0.78f : 24f, 16f, 34f);
            t.lineSpacing = -4f;
            FontEngine.RepairSubMeshMaterials(t);
        }
    }

    private static void RadiationWarningPostfix(HUDManager __instance)
    {
        if (!Plugin.IsShuttingDown && __instance != null)
            RadiationWarningService.OnRadiationWarning(__instance);
    }

    private static void ChallengeSlotSetValuesPostfix(ChallengeLeaderboardSlot __instance)
    {
        if (!Plugin.IsShuttingDown)
            EndGameUiService.ApplyChallengeSlot(__instance);
    }

    private static void BuildModeHighlightPostfix(ShipBuildModeManager __instance)
    {
        if (Plugin.IsShuttingDown || HUDManager.Instance?.buildModeControlTip == null)
            return;

        var tip = HUDManager.Instance.buildModeControlTip;
        if (!string.IsNullOrEmpty(tip.text))
        {
            FontEngine.EnsureFontAssetHasChineseFallback(tip.font);
            _inTranslation = true;
            try
            {
                if (LocalizationEngine.ContainsAsciiLetter(tip.text))
                {
                    string orig = tip.text;
                    string tr = DynamicTranslator.TranslateControlTip(orig);
                    if (!string.Equals(tr, orig, StringComparison.Ordinal))
                    {
                        tip.text = tr;
                        LocalizationEngine.RememberOriginalText(tip, orig, tr);
                    }
                }
                KeycapTypographyService.ApplyToTipText(tip);
                LocalizationEngine.UpdateLastTranslated(tip, tip.text);
            }
            finally
            {
                _inTranslation = false;
            }
        }
    }

    private static void StunGrenadeControlTipPostfix(StunGrenadeItem __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null || HUDManager.Instance?.controlTipLines == null)
            return;

        bool isHomemade = __instance.itemProperties?.itemName?.IndexOf("Homemade", StringComparison.OrdinalIgnoreCase) >= 0;
        var lines = HUDManager.Instance.controlTipLines;
        for (int i = 0; i < lines.Length; i++)
        {
            var tmp = lines[i];
            if (tmp == null || string.IsNullOrEmpty(tmp.text))
                continue;

            if (DynamicTranslator.TryTranslateGrenadeTip(tmp.text, __instance.pinPulled, isHomemade, out var tr))
            {
                FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);
                _inTranslation = true;
                try
                {
                    tmp.text = tr;
                    KeycapTypographyService.ApplyToTipText(tmp);
                }
                finally
                {
                    _inTranslation = false;
                }
            }
        }
    }

    private static void TranslateHudTmp(TMP_Text? tmp)
    {
        if (tmp == null || _inTranslation)
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);

        string cur = tmp.text;
        if (string.IsNullOrEmpty(cur) || !LocalizationEngine.ContainsAsciiLetter(cur))
            return;

        _inTranslation = true;
        try
        {
            string tr = LocalizationEngine.Translate(cur);
            if (!string.Equals(tr, cur, StringComparison.Ordinal))
                tmp.text = tr;
            else
                MissingText.Observe("HUD", cur, tr, context: tmp, inspectStack: false);
        }
        finally
        {
            _inTranslation = false;
        }
    }

    private static void LoadKeybindsUiPostfix(KepRemapPanel __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return;

        ModCompatHooks.ApplyInputUtilsLocaleOverrides();

        if (__instance.keySlots == null)
            return;

        for (int i = 0; i < __instance.keySlots.Count; i++)
        {
            var slot = __instance.keySlots[i];
            if (slot == null) continue;

            var label = slot.GetComponentInChildren<TextMeshProUGUI>();
            if (label == null || string.IsNullOrEmpty(label.text)) continue;

            var opt = label.GetComponentInParent<SettingsOption>(true);
            if (opt != null && ReferenceEquals(opt.currentlyUsedKeyText, label))
            {
                UiProtectionRegistry.MarkPhysicalKey(label);
                continue;
            }

            if (DynamicTranslator.TryTranslateKeybindLabel(label.text, out var cn))
            {
                FontEngine.EnsureFontAssetHasChineseFallback(label.font);
                label.text = cn;
            }
        }
    }

    private static void HudStartPostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown)
            return;

        ScannerLastTextById.Clear();
        ScannerTextsByElementId.Clear();
        UiProtectionRegistry.Clear();
        _lastHoverTipId = 0;
        _lastHoverTipText = null;
        FittedMeteorTextIds.Clear();
        PlayerNameCompatService.ResetSceneCache();
        CompanySubtitleService.ResetForHud(__instance);
        RadiationWarningService.ResetForHud(__instance);
        UiOverlayTextureService.ResetForHud(__instance);
        HudLayoutService.ResetForHud(__instance);
        PlayerNameCompatService.ApplyToChatUi(__instance);

        // Localize fixed serialized relay HUD labels (SYSTEMS ONLINE, HAZARD LEVEL:, etc.)
        if (__instance != null)
        {
            var texts = __instance.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null || string.IsNullOrWhiteSpace(t.text) || t.text.Length > 96)
                    continue;

                string trimmed = t.text.Trim();
                if (trimmed.Equals("SYSTEMS ONLINE", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("HAZARD LEVEL:", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("[LIFE SUPPORT: OFFLINE]", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("TO MEET PROFIT QUOTA", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("PERFORMANCE REPORT", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("EMPLOYEE RANK", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("Fines", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("ENTERING THE ATMOSPHERE...", StringComparison.OrdinalIgnoreCase))
                {
                    TranslateHudTmp(t);
                }
            }
        }
    }

    private static void DepositDeskStartPostfix(DepositItemsDesk __instance)
    {
        if (!Plugin.IsShuttingDown)
            CompanySubtitleService.RegisterCompanyDesk(__instance);
    }

    private static void TvOnEnablePostfix(TVScript __instance)
    {
        if (!Plugin.IsShuttingDown)
            CompanySubtitleService.RegisterTv(__instance);
    }

    private static void TvOnDisablePrefix(TVScript __instance)
    {
        if (!Plugin.IsShuttingDown)
            CompanySubtitleService.UnregisterTv(__instance);
    }

    private static void TvPowerChangedPostfix(TVScript __instance, bool on)
    {
        if (!Plugin.IsShuttingDown)
            CompanySubtitleService.OnTvPowerChanged(__instance, on);
    }

    private static void AudioSourcePlayPrefix(AudioSource __instance)
    {
        if (!Plugin.IsShuttingDown)
            CompanySubtitleService.OnAudioSourcePlay(__instance);
    }

    private static void AudioSourcePlayOneShotPrefix(AudioSource __instance, AudioClip clip)
    {
        if (!Plugin.IsShuttingDown)
            CompanySubtitleService.OnAudioSourcePlayOneShot(__instance, clip);
    }

    private static void DisableShipSpeakerPrefix(StartOfRound __instance)
    {
        if (!Plugin.IsShuttingDown)
            CompanySubtitleService.OnShipSpeakerDisabled(__instance);
    }

    private static bool IsLethalConfigElement(TMP_Text text)
    {
        var t = text.transform;
        for (int depth = 0; depth < 6 && t != null; depth++, t = t.parent)
        {
            if (t.name.IndexOf("LethalConfig", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }
}
