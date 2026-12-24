using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GameNetcodeStuff;
using LethalChinese.Config;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LethalChinese.Textures;

/// <summary>
/// Physically plausible HDRP/Lit weathered texture replacement engine.
/// Uses cloned material isolation (never mutates shared vanilla material assets),
/// DXT5 runtime texture compression with non-readable GPU upload, and incremental
/// frame-budgeted scene scanning (0.5 ms/frame) to eliminate landing frame hitches.
/// </summary>
internal static class TextureEngine
{
    private sealed class MaterialCloneState
    {
        public WeakReference<Material> Original;
        public Material Cloned;
        public Texture2D LocalizedTexture;
        public string PropertyName;

        public MaterialCloneState(Material original, Material cloned, Texture2D localizedTexture, string propertyName)
        {
            Original = new WeakReference<Material>(original);
            Cloned = cloned;
            LocalizedTexture = localizedTexture;
            PropertyName = propertyName;
        }

        public bool MatchesOriginal(Material mat) =>
            Original.TryGetTarget(out var target) && target != null && ReferenceEquals(target, mat);

        public bool HasLiveOriginal() =>
            Original.TryGetTarget(out var target) && target != null;
    }

    private sealed class RendererState
    {
        public Renderer Renderer;
        public Material[] OriginalMaterials;
        public Material[] AppliedMaterials;
        public int[] LocalizedOriginalIds;

        public RendererState(Renderer renderer, Material[] originalMaterials, Material[] appliedMaterials, int[] localizedOriginalIds)
        {
            Renderer = renderer;
            OriginalMaterials = originalMaterials;
            AppliedMaterials = appliedMaterials;
            LocalizedOriginalIds = localizedOriginalIds;
        }

        public bool MatchesCurrentMaterials(List<Material> current)
        {
            if (current.Count != AppliedMaterials.Length)
                return false;
            for (int i = 0; i < AppliedMaterials.Length; i++)
            {
                if (!ReferenceEquals(current[i], AppliedMaterials[i]))
                    return false;
            }
            return true;
        }
    }

    private static string _texturesDir = string.Empty;
    public static string TexturesDir => _texturesDir;

    private static readonly Dictionary<string, Texture2D> LoadedTextures = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> FailedTextures = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<int, MaterialCloneState> MaterialClones = new();
    private static readonly Dictionary<int, RendererState> RendererStates = new();
    private static readonly HashSet<int> UnchangedMaterialIdsThisFrame = new();
    private static readonly HashSet<int> ActiveMaterialIdsScratch = new();
    private static readonly List<Renderer> HierarchyRenderersScratch = new();
    private static readonly List<Material> SharedMaterialsScratch = new();

    private static readonly Dictionary<string, string> TextureMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["StopSignTex"] = "StopSign.png",
        ["StopSignMat"] = "StopSign.png",
        ["YieldSignTex"] = "YieldSign.png",
        ["YieldSignMat"] = "YieldSign.png",
        ["YellowMineDoorTex"] = "YellowMineDoor.png",
        ["powerBoxTextures"] = "PowerBox.png",
        ["Manual1"] = "ClipboardManualPage1.png",
        ["Manual2"] = "ClipboardManualPage2.png",
        ["Manual3"] = "ClipboardManualPage3.png",
        ["Manual4"] = "ClipboardManualPage4.png",
        ["StickyNoteMaterial"] = "StickyNoteLocalized.png",
        ["StickyNoteTex"] = "StickyNoteLocalized.png",
        ["StickyNote"] = "StickyNoteLocalized.png",
        ["posters"] = "ShipPostersLocalized.png",
        ["ShipPosters"] = "ShipPostersLocalized.png",
        ["ShipPostersTex"] = "ShipPostersLocalized.png",
        ["TipsPoster2"] = "ShipTipsPosterLocalized.png",
        ["TipsPoster"] = "ShipTipsPosterLocalized.png",
        ["ShipTipsPoster"] = "ShipTipsPosterLocalized.png",
        ["WelcomeMatTex"] = "WelcomeMatTexLocalized.png",
        ["WelcomeMat"] = "WelcomeMatTexLocalized.png",
        ["ToiletPaperTex"] = "ToiletPaperTexLocalized.png",
        ["CashRegisterTex"] = "CashRegisterTexLocalized.png",
        ["FlashbangBottleTexture"] = "FlashbangBottleTextureLocalized.png",
        ["AirhornTex"] = "AirhornTexLocalized.png",
        ["TetraChemicalTex"] = "TetraChemicalTexLocalized.png",
        ["SprayCanTex"] = "SprayCanTexLocalized.png",
        ["SodaCanTex1"] = "SodaCanTex1Localized.png",
        ["ToothpasteTex"] = "ToothpasteTexLocalized.png",
        ["WeedKillerBottleTex"] = "WeedKillerBottleTexLocalized.png",
        ["WhoopieCushionTex"] = "WhoopieCushionTexLocalized.png",
        ["ChemicalBottle1"] = "ChemicalBottle1Localized.png",
        ["PlayerLevelStickers"] = "PlayerLevelStickersLocalized.png",
        ["PlayerLevelStickers 1"] = "PlayerVipEmployeeStickerLocalized.png"
    };

    private static MethodInfo? _hdValidateMaterial;
    private static MethodInfo? _hdSetSurfaceType;
    private static MethodInfo? _hdSetAlphaClipping;
    private static MethodInfo? _hdSetAlphaCutoff;
    private static MethodInfo? _hdSetEmissiveColor;
    private static bool _hdApiChecked;
    private static bool _initialized;

    // Frame-budgeted scanner state
    private static SceneTextureScanner? _activeScanner;
    internal static bool IsScanActive => _activeScanner != null;
    private static bool _rescanAllQueued;
    private static int _scanDeferUntilFrame = -1;
    private static int _lastPumpFrame = -1;
    private static int _lastPruneFrame = -1;
    private static bool _cleanupPendingBeforeScan;
    private static int _scanReplacedCount;
    private static int _scanFireExitCount;

    // Deferred fire-exit door queue (avoids heavy work inside EntranceTeleport.Awake and Track-B -> Track-A churn)
    private static readonly Queue<EntranceTeleport> DeferredFireExitDoors = new();
    private static readonly HashSet<int> QueuedFireExitDoorIds = new();
    private static int _deferredDoorMinFrame = -1;
    private const int MaxDeferredDoorsPerFrame = 2;

    // 0.2.0 per-frame texture decode/DXT5 upload quota during budgeted scans (prevents multi-texture decode hitches on ship load)
    private static readonly Queue<Renderer> DeferredDecodeRenderers = new();
    private static readonly HashSet<int> QueuedDecodeRendererIds = new();
    private static int _decodeQuotaFrame = -1;
    private static int _newDecodesThisFrame;
    private const int MaxNewTextureDecodesPerScanFrame = 1;

    public static void Initialize(string pluginRoot)
    {
        if (!LethalChineseConfig.EnableWeatheredTextures.Value)
            return;

        _texturesDir = Path.Combine(pluginRoot, "assets", "textures");
        _initialized = true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    public static void Shutdown()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        CancelActiveScan();
        _rescanAllQueued = false;
        DeferredFireExitDoors.Clear();
        QueuedFireExitDoorIds.Clear();
        _deferredDoorMinFrame = -1;
        DeferredDecodeRenderers.Clear();
        QueuedDecodeRendererIds.Clear();

        foreach (var state in RendererStates.Values)
        {
            try
            {
                if (state.Renderer != null)
                {
                    var mats = state.Renderer.sharedMaterials;
                    bool restored = false;
                    int limit = Math.Min(mats.Length, state.OriginalMaterials.Length);
                    for (int i = 0; i < limit; i++)
                    {
                        var orig = state.OriginalMaterials[i];
                        if (orig != null &&
                            MaterialClones.TryGetValue(orig.GetInstanceID(), out var clone) &&
                            ReferenceEquals(mats[i], clone.Cloned))
                        {
                            mats[i] = orig;
                            restored = true;
                        }
                    }
                    if (restored)
                        state.Renderer.sharedMaterials = mats;
                }
            }
            catch { }
        }

        RendererStates.Clear();
        FireExitSignService.Shutdown();

        foreach (var clone in MaterialClones.Values)
            SafeDestroy(clone.Cloned);
        MaterialClones.Clear();

        foreach (var tex in LoadedTextures.Values)
            SafeDestroy(tex);
        LoadedTextures.Clear();
        FailedTextures.Clear();
        UnchangedMaterialIdsThisFrame.Clear();
        ActiveMaterialIdsScratch.Clear();
        HierarchyRenderersScratch.Clear();
        SharedMaterialsScratch.Clear();
        _initialized = false;
    }

    private static bool CanRun() =>
        _initialized &&
        !string.IsNullOrEmpty(_texturesDir) &&
        !Plugin.IsShuttingDown &&
        LethalChineseConfig.EnableWeatheredTextures.Value;

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!CanRun() || !scene.IsValid() || !scene.isLoaded)
            return;

        // If a full-scene scan is already running/queued, let it cover everything; otherwise scan the newly loaded scene incrementally.
        if (_activeScanner != null)
        {
            _rescanAllQueued = true;
            return;
        }

        StartBudgetedScan(specificScene: scene);
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        bool hadScan = _activeScanner != null || _rescanAllQueued;
        CancelActiveScan();
        DeferredFireExitDoors.Clear();
        QueuedFireExitDoorIds.Clear();
        _deferredDoorMinFrame = -1;
        DeferredDecodeRenderers.Clear();
        QueuedDecodeRendererIds.Clear();
        PruneDestroyedStates();
        if (hadScan && CanRun())
            StartBudgetedScan(specificScene: null);
    }

    /// <summary>
    /// Schedules an incremental, frame-budgeted scan across all loaded scenes.
    /// Deliberately defers the first slice to the next frame so FinishGeneratingLevel pays 0 ms.
    /// </summary>
    public static void ApplyToLoadedScene()
    {
        if (!CanRun())
            return;

        StartBudgetedScan(specificScene: null);
    }

    /// <summary>
    /// Called once per frame from Plugin.Update() to advance any pending budgeted scene scan.
    /// </summary>
    public static void Tick()
    {
        if (_activeScanner == null && DeferredFireExitDoors.Count == 0 && DeferredDecodeRenderers.Count == 0)
            return;

        if (!CanRun())
        {
            CancelActiveScan();
            _rescanAllQueued = false;
            DeferredFireExitDoors.Clear();
            QueuedFireExitDoorIds.Clear();
            _deferredDoorMinFrame = -1;
            DeferredDecodeRenderers.Clear();
            QueuedDecodeRendererIds.Clear();
            return;
        }

        int frame = Time.frameCount;
        if (DeferredDecodeRenderers.Count > 0)
        {
            while (DeferredDecodeRenderers.Count > 0 && HasDecodeQuota(frame))
            {
                var r = DeferredDecodeRenderers.Dequeue();
                if (r == null) continue;
                QueuedDecodeRendererIds.Remove(r.GetInstanceID());
                if (!r.gameObject.activeInHierarchy) continue;
                ApplyToRenderer(r, cacheUnchanged: true, enforceDecodeQuota: true);
            }
            if (DeferredDecodeRenderers.Count == 0)
                QueuedDecodeRendererIds.Clear();
        }
        if (DeferredFireExitDoors.Count > 0 && frame >= _deferredDoorMinFrame)
        {
            int processed = 0;
            while (DeferredFireExitDoors.Count > 0 && processed < MaxDeferredDoorsPerFrame)
            {
                var door = DeferredFireExitDoors.Dequeue();
                if (door == null || !door.gameObject.activeInHierarchy)
                    continue;
                QueuedFireExitDoorIds.Remove(door.GetInstanceID());
                ApplyToFireExitDoor(door);
                processed++;
            }
            if (DeferredFireExitDoors.Count == 0)
                QueuedFireExitDoorIds.Clear();
        }

        if (_activeScanner == null)
            return;

        if (frame <= _scanDeferUntilFrame || frame == _lastPumpFrame)
            return;

        _lastPumpFrame = frame;
        var scanner = _activeScanner;
        try
        {
            if (_cleanupPendingBeforeScan)
            {
                PruneDestroyedStates();
                _cleanupPendingBeforeScan = false;
                return;
            }

            if (!scanner.Pump() && ReferenceEquals(scanner, _activeScanner))
            {
                string label = scanner.ScopeLabel;
                int matCount = _scanReplacedCount;
                int doorCount = _scanFireExitCount;
                CancelActiveScan();

                if (matCount > 0 || doorCount > 0)
                    Plugin.Log.LogInfo($"[Textures] Budgeted scan finished ({label}): {matCount} material(s), {doorCount} fire exit sign(s).");

                if (_rescanAllQueued)
                {
                    _rescanAllQueued = false;
                    StartBudgetedScan(specificScene: null);
                }
            }
        }
        catch (Exception ex)
        {
            if (ReferenceEquals(scanner, _activeScanner))
                CancelActiveScan();
            Plugin.Log.LogWarning($"[Textures] Budgeted scene scan failed: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            // Never cache negative material checks across frames — another mod may swap a texture mid-scan.
            UnchangedMaterialIdsThisFrame.Clear();
        }
    }

    public static void ApplyToGrabbable(GrabbableObject? obj)
    {
        if (!CanRun() || obj == null)
            return;

        PruneStatesOncePerFrame();
        ApplyToHierarchy(obj.transform, checkFireExitDoors: false);
    }

    public static void ApplyToHierarchy(Transform? root, bool checkFireExitDoors = true)
    {
        if (!CanRun() || root == null)
            return;

        PruneStatesOncePerFrame();
        HierarchyRenderersScratch.Clear();
        root.GetComponentsInChildren(true, HierarchyRenderersScratch);
        try
        {
            for (int i = 0; i < HierarchyRenderersScratch.Count; i++)
            {
                var r = HierarchyRenderersScratch[i];
                if (r == null) continue;
                ApplyToRenderer(r, cacheUnchanged: false);
                if (checkFireExitDoors)
                    FireExitSignService.TryApplyToDoorRenderer(r);
            }
        }
        finally
        {
            HierarchyRenderersScratch.Clear();
        }
    }

    public static void ApplyToPlayerBadges(PlayerControllerB? player)
    {
        if (!CanRun() || player == null)
            return;

        PruneStatesOncePerFrame();
        if (player.playerBadgeMesh != null)
            ApplyToRenderer(player.playerBadgeMesh.GetComponent<Renderer>(), cacheUnchanged: false);
        if (player.playerBetaBadgeMesh != null)
            ApplyToRenderer(player.playerBetaBadgeMesh, cacheUnchanged: false);
    }

    public static void EnqueueFireExitDoor(EntranceTeleport? door)
    {
        if (!CanRun() || door == null || door.entranceId == 0)
            return;

        if (QueuedFireExitDoorIds.Add(door.GetInstanceID()))
        {
            DeferredFireExitDoors.Enqueue(door);
            _deferredDoorMinFrame = Math.Max(_deferredDoorMinFrame, Time.frameCount + 1);
        }
    }

    public static void ApplyToFireExitDoor(EntranceTeleport? door)
    {
        if (!CanRun() || door == null)
            return;

        if (FireExitSignService.TryApplyToEntrance(door))
            Plugin.Log.LogInfo($"[Textures] Attached weathered fire exit sign to '{door.name}' (id={door.entranceId}, outside={door.isEntranceToBuilding}).");
    }

    /// <summary>
    /// Re-verifies known renderers & cloned materials after third-party texture resizers (e.g. LethalSponge).
    /// </summary>
    public static void ReapplyKnownMaterials()
    {
        if (!CanRun())
            return;

        UnchangedMaterialIdsThisFrame.Clear();
        PruneDestroyedStates();

        int restored = 0;
        foreach (var state in RendererStates.Values)
        {
            if (state.Renderer == null)
                continue;

            var mats = state.Renderer.sharedMaterials;
            if (mats == null || mats.Length == 0)
                continue;

            bool changed = false;
            int limit = Math.Min(mats.Length, state.OriginalMaterials.Length);
            for (int i = 0; i < limit; i++)
            {
                var orig = state.OriginalMaterials[i];
                if (orig == null) continue;
                if (!MaterialClones.TryGetValue(orig.GetInstanceID(), out var clone) || clone.Cloned == null)
                    continue;

                // Ensure the clone itself still points to our localized texture.
                if (clone.LocalizedTexture != null &&
                    clone.Cloned.HasProperty(clone.PropertyName) &&
                    !ReferenceEquals(clone.Cloned.GetTexture(clone.PropertyName), clone.LocalizedTexture))
                {
                    clone.Cloned.SetTexture(clone.PropertyName, clone.LocalizedTexture);
                    restored++;
                }

                if (!ReferenceEquals(mats[i], clone.Cloned))
                {
                    mats[i] = clone.Cloned;
                    changed = true;
                    restored++;
                }
            }

            if (changed)
                state.Renderer.sharedMaterials = mats;
        }

        if (restored > 0)
            Plugin.Log.LogInfo($"[Textures] Re-verified {restored} cloned localized material binding(s) after texture resize.");
    }

    private static void StartBudgetedScan(Scene? specificScene)
    {
        // Debounce duplicate AllLoadedScenes requests during moon landing (4 hooks fire within <1s).
        if (specificScene == null && _activeScanner != null && _activeScanner.IsAllLoadedScenes)
        {
            if (Time.frameCount <= _scanDeferUntilFrame)
                return;
            _rescanAllQueued = true;
            return;
        }

        CancelActiveScan();
        _activeScanner = new SceneTextureScanner(OnScanRenderer, OnScanActiveDoor, specificScene);
        _cleanupPendingBeforeScan = true;
        _scanReplacedCount = 0;
        _scanFireExitCount = 0;
        // Defer first slice to the next frame so caller (e.g. FinishGeneratingLevel) incurs 0 ms.
        _scanDeferUntilFrame = Time.frameCount;
    }

    private static void CancelActiveScan()
    {
        var s = _activeScanner;
        _activeScanner = null;
        _cleanupPendingBeforeScan = false;
        _scanReplacedCount = 0;
        _scanFireExitCount = 0;
        s?.Dispose();
        UnchangedMaterialIdsThisFrame.Clear();
    }

    private static void OnScanRenderer(Renderer renderer)
    {
        _scanReplacedCount += ApplyToRenderer(renderer, cacheUnchanged: true, enforceDecodeQuota: true);
        if (FireExitSignService.TryApplyToDoorRenderer(renderer))
            _scanFireExitCount++;
    }

    private static bool HasDecodeQuota(int frame)
    {
        if (_decodeQuotaFrame != frame)
        {
            _decodeQuotaFrame = frame;
            _newDecodesThisFrame = 0;
        }
        return _newDecodesThisFrame < MaxNewTextureDecodesPerScanFrame;
    }

    private static void ConsumeDecodeQuota(int frame)
    {
        if (_decodeQuotaFrame != frame)
        {
            _decodeQuotaFrame = frame;
            _newDecodesThisFrame = 0;
        }
        _newDecodesThisFrame++;
    }

    private static void OnScanActiveDoor(EntranceTeleport door)
    {
        if (FireExitSignService.TryApplyToEntrance(door))
            _scanFireExitCount++;
    }

    private static int ApplyToRenderer(Renderer? renderer, bool cacheUnchanged, bool enforceDecodeQuota = false)
    {
        if (renderer == null)
            return 0;

        SharedMaterialsScratch.Clear();
        renderer.GetSharedMaterials(SharedMaterialsScratch);
        if (SharedMaterialsScratch.Count == 0)
            return 0;

        int rendererId = renderer.GetInstanceID();
        if (RendererStates.TryGetValue(rendererId, out var existing))
        {
            if (existing.Renderer != null &&
                ReferenceEquals(existing.Renderer, renderer) &&
                existing.MatchesCurrentMaterials(SharedMaterialsScratch))
            {
                SharedMaterialsScratch.Clear();
                return 0;
            }
            RendererStates.Remove(rendererId);
        }

        Material[]? originalMaterials = null;
        Material[]? replacedMaterials = null;
        List<int>? localizedOrigIds = null;
        int replacedSlots = 0;
        bool deferredDueToQuota = false;

        for (int i = 0; i < SharedMaterialsScratch.Count; i++)
        {
            var original = SharedMaterialsScratch[i];
            if (original == null) continue;

            var clone = GetOrCreateClonedMaterial(original, cacheUnchanged, enforceDecodeQuota, out bool hitQuota);
            if (hitQuota)
            {
                deferredDueToQuota = true;
                continue;
            }
            if (clone == null || ReferenceEquals(clone, original))
                continue;

            if (originalMaterials == null)
            {
                originalMaterials = SharedMaterialsScratch.ToArray();
                replacedMaterials = (Material[])originalMaterials.Clone();
                localizedOrigIds = new List<int>(2);
            }

            replacedMaterials![i] = clone;
            int origId = original.GetInstanceID();
            if (!localizedOrigIds!.Contains(origId))
                localizedOrigIds.Add(origId);
            replacedSlots++;
        }

        SharedMaterialsScratch.Clear();
        if (deferredDueToQuota && QueuedDecodeRendererIds.Add(rendererId))
            DeferredDecodeRenderers.Enqueue(renderer);

        if (replacedSlots == 0 || replacedMaterials == null || originalMaterials == null)
            return 0;

        renderer.sharedMaterials = replacedMaterials;
        RendererStates[rendererId] = new RendererState(renderer, originalMaterials, replacedMaterials, localizedOrigIds!.ToArray());
        return replacedSlots;
    }

    private static Material? GetOrCreateClonedMaterial(Material original, bool cacheUnchanged, bool enforceDecodeQuota, out bool hitQuota)
    {
        hitQuota = false;
        int matId = original.GetInstanceID();
        if (cacheUnchanged && UnchangedMaterialIdsThisFrame.Contains(matId))
            return original;

        if (MaterialClones.TryGetValue(matId, out var existing))
        {
            if (existing.MatchesOriginal(original) && existing.Cloned != null)
                return existing.Cloned;

            SafeDestroy(existing.Cloned);
            MaterialClones.Remove(matId);
        }

        if (!TryMatchMaterialTexture(original, out string pngFile, out string targetProperty, out Texture? originalTex))
        {
            if (cacheUnchanged)
                UnchangedMaterialIdsThisFrame.Add(matId);
            return original;
        }

        bool isUncached = !LoadedTextures.ContainsKey(pngFile) && !FailedTextures.Contains(pngFile);
        if (enforceDecodeQuota && isUncached)
        {
            int frame = Time.frameCount;
            if (!HasDecodeQuota(frame))
            {
                hitQuota = true;
                return original;
            }
            ConsumeDecodeQuota(frame);
        }

        var localizedTex = LoadTextureAsset(pngFile, originalTex);
        if (localizedTex == null)
            return original;

        var cloned = new Material(original)
        {
            name = CleanAssetName(original.name) + " (LethalChinese)",
            hideFlags = HideFlags.HideAndDontSave
        };

        if (cloned.HasProperty(targetProperty))
            cloned.SetTexture(targetProperty, localizedTex);
        else
            cloned.mainTexture = localizedTex;

        // Clear any English emissive mask and enforce physically plausible matte HDRP roughness + zero glow.
        if (cloned.HasProperty("_EmissiveColorMap") && cloned.GetTexture("_EmissiveColorMap") != null)
            cloned.SetTexture("_EmissiveColorMap", null);
        if (cloned.HasProperty("_Smoothness"))
            cloned.SetFloat("_Smoothness", Mathf.Min(cloned.GetFloat("_Smoothness"), 0.25f));
        if (cloned.HasProperty("_EmissiveColor"))
            cloned.SetColor("_EmissiveColor", Color.black);
        if (cloned.HasProperty("_EmissiveIntensity"))
            cloned.SetFloat("_EmissiveIntensity", 0f);

        UnchangedMaterialIdsThisFrame.Remove(matId);
        MaterialClones[matId] = new MaterialCloneState(original, cloned, localizedTex, targetProperty);
        return cloned;
    }

    private static bool TryMatchMaterialTexture(Material mat, out string pngFile, out string targetProperty, out Texture? originalTex)
    {
        pngFile = string.Empty;
        targetProperty = mat.HasProperty("_BaseColorMap") ? "_BaseColorMap" : "_MainTex";
        originalTex = null;

        // Priority 1: Underlying _BaseColorMap / _MainTex texture name (immune to material renaming/cloning).
        if (mat.HasProperty("_BaseColorMap"))
        {
            var baseTex = mat.GetTexture("_BaseColorMap");
            if (baseTex != null && TextureMap.TryGetValue(CleanAssetName(baseTex.name), out var hit))
            {
                pngFile = hit;
                targetProperty = "_BaseColorMap";
                originalTex = baseTex;
                return true;
            }
            originalTex = baseTex;
        }

        if (mat.HasProperty("_MainTex"))
        {
            var mainTex = mat.GetTexture("_MainTex");
            if (mainTex != null && TextureMap.TryGetValue(CleanAssetName(mainTex.name), out var hit))
            {
                pngFile = hit;
                targetProperty = mat.HasProperty("_BaseColorMap") ? "_BaseColorMap" : "_MainTex";
                originalTex = mainTex;
                return true;
            }
            originalTex ??= mainTex;
        }

        // Priority 2: Emissive texture name (for lit posters/panels whose English text was in emissive slot).
        if (mat.HasProperty("_EmissiveColorMap"))
        {
            var emTex = mat.GetTexture("_EmissiveColorMap");
            if (emTex != null && TextureMap.TryGetValue(CleanAssetName(emTex.name), out var hit))
            {
                pngFile = hit;
                originalTex ??= emTex;
                return true;
            }
        }

        // Priority 3: Material name fallback (e.g. Manual1..Manual4, StickyNoteMaterial).
        if (!string.IsNullOrEmpty(mat.name) && TextureMap.TryGetValue(CleanAssetName(mat.name), out var matHit))
        {
            pngFile = matHit;
            return true;
        }

        return false;
    }

    private static string CleanAssetName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        string s = name!.Trim();
        const string instSuffix = " (Instance)";
        if (s.EndsWith(instSuffix, StringComparison.OrdinalIgnoreCase))
            s = s.Substring(0, s.Length - instSuffix.Length);

        const string lcSuffix = " (LethalChinese)";
        if (s.EndsWith(lcSuffix, StringComparison.OrdinalIgnoreCase))
            s = s.Substring(0, s.Length - lcSuffix.Length);

        return s.Trim();
    }

    internal static Texture2D? LoadTextureAsset(string fileName, Texture? referenceTexture = null, bool allowCompression = true)
    {
        if (LoadedTextures.TryGetValue(fileName, out var cached) && cached != null)
            return cached;

        if (FailedTextures.Contains(fileName))
            return null;

        if (string.IsNullOrEmpty(_texturesDir))
            return null;

        string path = Path.Combine(_texturesDir, fileName);
        if (!File.Exists(path) && fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            string jpgPath = Path.ChangeExtension(path, ".jpg");
            if (File.Exists(jpgPath))
                path = jpgPath;
        }
        if (!File.Exists(path))
        {
            FailedTextures.Add(fileName);
            return null;
        }

        Texture2D? tex = null;
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            tex = allowCompression
                ? (DecodeTexture(bytes, useDxt5: true) ?? DecodeTexture(bytes, useDxt5: false))
                : DecodeTexture(bytes, useDxt5: false);
            if (tex == null)
            {
                FailedTextures.Add(fileName);
                Plugin.Log.LogWarning($"[Textures] Failed to decode '{fileName}'.");
                return null;
            }

            tex.name = "LethalChinese_" + Path.GetFileNameWithoutExtension(fileName);
            if (referenceTexture != null)
            {
                tex.wrapMode = referenceTexture.wrapMode;
                tex.filterMode = referenceTexture.filterMode;
                tex.anisoLevel = referenceTexture.anisoLevel;
                tex.mipMapBias = referenceTexture.mipMapBias;
            }
            else
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                tex.anisoLevel = 4;
            }
            tex.hideFlags = HideFlags.HideAndDontSave;

            LoadedTextures[fileName] = tex;
            return tex;
        }
        catch (Exception ex)
        {
            SafeDestroy(tex);
            FailedTextures.Add(fileName);
            Plugin.Log.LogWarning($"[Textures] Failed to load '{fileName}': {ex.Message}");
            return null;
        }
    }

    private static Texture2D? DecodeTexture(byte[] bytes, bool useDxt5)
    {
        Texture2D? tex = null;
        try
        {
            var fmt = useDxt5 && SystemInfo.SupportsTextureFormat(TextureFormat.DXT5)
                ? TextureFormat.DXT5
                : TextureFormat.RGBA32;
            int initSize = fmt == TextureFormat.DXT5 ? 4 : 2;
            tex = new Texture2D(initSize, initSize, fmt, mipChain: true, linear: false);
            if (tex.LoadImage(bytes, markNonReadable: true))
                return tex;

            SafeDestroy(tex);
            return null;
        }
        catch
        {
            SafeDestroy(tex);
            return null;
        }
    }

    internal static void ConfigureHdrpAlphaClipMaterial(Material mat, float cutoff)
    {
        EnsureHdrpApi();
        try
        {
            _hdSetSurfaceType?.Invoke(null, new object[] { mat, false });
            _hdSetAlphaClipping?.Invoke(null, new object[] { mat, true });
            _hdSetAlphaCutoff?.Invoke(null, new object[] { mat, cutoff });
            _hdSetEmissiveColor?.Invoke(null, new object[] { mat, Color.black });
            _hdValidateMaterial?.Invoke(null, new object[] { mat });
        }
        catch { }
    }

    internal static void ValidateHdrpMaterial(Material mat)
    {
        EnsureHdrpApi();
        try
        {
            _hdValidateMaterial?.Invoke(null, new object[] { mat });
        }
        catch { }
    }

    private static void EnsureHdrpApi()
    {
        if (_hdApiChecked)
            return;
        _hdApiChecked = true;
        try
        {
            var hdMat = LethalChineseConfig.FindType("UnityEngine.Rendering.HighDefinition.HDMaterial");
            if (hdMat == null) return;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            _hdValidateMaterial = hdMat.GetMethod("ValidateMaterial", flags, null, new[] { typeof(Material) }, null);
            _hdSetSurfaceType = hdMat.GetMethod("SetSurfaceType", flags, null, new[] { typeof(Material), typeof(bool) }, null);
            _hdSetAlphaClipping = hdMat.GetMethod("SetAlphaClipping", flags, null, new[] { typeof(Material), typeof(bool) }, null);
            _hdSetAlphaCutoff = hdMat.GetMethod("SetAlphaCutoff", flags, null, new[] { typeof(Material), typeof(float) }, null);
            _hdSetEmissiveColor = hdMat.GetMethod("SetEmissiveColor", flags, null, new[] { typeof(Material), typeof(Color) }, null);
        }
        catch { }
    }

    internal static void SafeDestroy(UnityEngine.Object? obj)
    {
        if (obj == null) return;
        if (Application.isPlaying)
            UnityEngine.Object.Destroy(obj);
        else
            UnityEngine.Object.DestroyImmediate(obj);
    }

    private static void PruneStatesOncePerFrame()
    {
        int frame = Time.frameCount;
        if (_lastPruneFrame == frame)
            return;
        _lastPruneFrame = frame;
        PruneDestroyedStates();
    }

    private static void PruneDestroyedStates()
    {
        FireExitSignService.PruneDestroyed();

        if (RendererStates.Count > 0)
        {
            List<int>? deadRenderers = null;
            foreach (var kv in RendererStates)
            {
                if (kv.Value.Renderer == null)
                {
                    deadRenderers ??= new List<int>();
                    deadRenderers.Add(kv.Key);
                }
            }
            if (deadRenderers != null)
            {
                for (int i = 0; i < deadRenderers.Count; i++)
                    RendererStates.Remove(deadRenderers[i]);
            }
        }

        if (MaterialClones.Count == 0)
            return;

        ActiveMaterialIdsScratch.Clear();
        foreach (var rs in RendererStates.Values)
        {
            if (rs.Renderer == null) continue;
            var ids = rs.LocalizedOriginalIds;
            for (int i = 0; i < ids.Length; i++)
                ActiveMaterialIdsScratch.Add(ids[i]);
        }

        List<int>? staleClones = null;
        foreach (var kv in MaterialClones)
        {
            if (kv.Value.Cloned != null &&
                kv.Value.HasLiveOriginal() &&
                ActiveMaterialIdsScratch.Contains(kv.Key))
            {
                continue;
            }

            staleClones ??= new List<int>();
            staleClones.Add(kv.Key);
            SafeDestroy(kv.Value.Cloned);
        }

        if (staleClones != null)
        {
            for (int i = 0; i < staleClones.Count; i++)
                MaterialClones.Remove(staleClones[i]);
        }
        ActiveMaterialIdsScratch.Clear();
    }
}
