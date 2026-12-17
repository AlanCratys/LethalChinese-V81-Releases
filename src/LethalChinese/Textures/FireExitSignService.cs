using System;
using System.Collections.Generic;
using LethalChinese.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LethalChinese.Textures;

/// <summary>
/// Dual-track physically plausible HDRP/Lit fire exit sign replacement:
/// - Track A (Vanilla FireExitDoor): Validates which submesh is strictly a small text plaque
///   before hiding it (never hiding the door slab itself), computes outward player-facing placement
///   using EntranceTeleport.entrancePoint.forward + TransformVector (negative-scale safe), and
///   mounts the HDRP/Lit Chinese stencil at scene root with exact world scale (immune to 100x/mirrored
///   Blender parent distortion).
/// - Track B (Custom/Modded doors fallback): Uses active EntranceTeleport world bounds and
///   outward normal without any dark backing plate.
/// Strictly zero Unlit shaders and zero self-illumination.
/// </summary>
internal static class FireExitSignService
{
    private const string SignObjectName = "LethalChinese_FireExitSign";

    private sealed class TrackedVanillaDoor
    {
        public Renderer Renderer;
        public Material[] OriginalMaterials;
        public int HiddenSubmeshIndex;
        public GameObject Overlay;
        public bool MatchedTeleport;

        public TrackedVanillaDoor(Renderer renderer, Material[] originalMaterials, int hiddenSubmeshIndex, GameObject overlay, bool matchedTeleport)
        {
            Renderer = renderer;
            OriginalMaterials = originalMaterials;
            HiddenSubmeshIndex = hiddenSubmeshIndex;
            Overlay = overlay;
            MatchedTeleport = matchedTeleport;
        }
    }

    private sealed class TrackedFallback
    {
        public EntranceTeleport Door;
        public GameObject Overlay;

        public TrackedFallback(EntranceTeleport door, GameObject overlay)
        {
            Door = door;
            Overlay = overlay;
        }
    }

    private static readonly Dictionary<int, TrackedVanillaDoor> TrackedDoors = new();
    private static readonly List<TrackedFallback> TrackedFallbacks = new();
    private static Material? _litLabelMaterial;
    private static Material? _hiddenSubmeshMaterial;
    private static Texture2D? _transparentMaskTex;
    private static Shader? _hdrpLitShader;
    private static int _cachedTeleportsFrame = -1;
    private static EntranceTeleport[]? _cachedTeleports;

    public static void PruneDestroyed()
    {
        _cachedTeleports = null;
        _cachedTeleportsFrame = -1;
        for (int i = TrackedFallbacks.Count - 1; i >= 0; i--)
        {
            var fb = TrackedFallbacks[i];
            if (fb.Overlay == null || fb.Door == null || !fb.Door.gameObject.activeInHierarchy)
            {
                TextureEngine.SafeDestroy(fb.Overlay);
                TrackedFallbacks.RemoveAt(i);
            }
        }

        if (TrackedDoors.Count == 0)
            return;

        List<int>? dead = null;
        foreach (var kv in TrackedDoors)
        {
            if (kv.Value.Renderer == null || kv.Value.Overlay == null)
            {
                TextureEngine.SafeDestroy(kv.Value.Overlay);
                dead ??= new List<int>();
                dead.Add(kv.Key);
            }
        }

        if (dead != null)
        {
            for (int i = 0; i < dead.Count; i++)
                TrackedDoors.Remove(dead[i]);
        }
    }

    public static void Shutdown()
    {
        for (int i = 0; i < TrackedFallbacks.Count; i++)
            TextureEngine.SafeDestroy(TrackedFallbacks[i].Overlay);
        TrackedFallbacks.Clear();

        foreach (var entry in TrackedDoors.Values)
        {
            try
            {
                int idx = entry.HiddenSubmeshIndex;
                if (idx >= 0 && entry.Renderer != null && _hiddenSubmeshMaterial != null)
                {
                    var mats = entry.Renderer.sharedMaterials;
                    if (mats != null && mats.Length > idx && mats[idx] == _hiddenSubmeshMaterial && entry.OriginalMaterials.Length > idx)
                    {
                        mats[idx] = entry.OriginalMaterials[idx];
                        entry.Renderer.sharedMaterials = mats;
                    }
                }
            }
            catch { }

            TextureEngine.SafeDestroy(entry.Overlay);
        }

        TrackedDoors.Clear();
        TextureEngine.SafeDestroy(_litLabelMaterial);
        TextureEngine.SafeDestroy(_hiddenSubmeshMaterial);
        TextureEngine.SafeDestroy(_transparentMaskTex);
        _litLabelMaterial = null;
        _hiddenSubmeshMaterial = null;
        _transparentMaskTex = null;
        _hdrpLitShader = null;
        _cachedTeleports = null;
        _cachedTeleportsFrame = -1;
    }

    /// <summary>
    /// Track A: Exact submesh-validated replacement on vanilla FireExitDoor/Cube.001 meshes.
    /// </summary>
    public static bool TryApplyToDoorRenderer(Renderer? renderer)
    {
        if (renderer == null || renderer is not MeshRenderer || !renderer.gameObject.activeInHierarchy)
            return false;

        int id = renderer.GetInstanceID();
        if (TrackedDoors.TryGetValue(id, out var existing))
        {
            if (existing.Renderer != null && existing.Overlay != null)
                return false;
            TrackedDoors.Remove(id);
        }

        if (!string.Equals(renderer.gameObject.name, "Cube.001", StringComparison.Ordinal))
            return false;

        var parent = renderer.transform.parent;
        if (parent == null || !parent.gameObject.name.StartsWith("FireExitDoor", StringComparison.OrdinalIgnoreCase))
            return false;

        var meshFilter = renderer.GetComponent<MeshFilter>();
        var mesh = meshFilter != null ? meshFilter.sharedMesh : null;
        var originalMaterials = renderer.sharedMaterials;
        if (mesh == null ||
            !string.Equals(mesh.name, "Cube.001", StringComparison.Ordinal) ||
            mesh.subMeshCount < 2 ||
            originalMaterials == null ||
            originalMaterials.Length != mesh.subMeshCount)
        {
            return false;
        }

        // Measure the whole door slab dimensions in world space first, and find the largest submesh (the door slab/frame)
        // so we NEVER accidentally replace the door slab itself with a transparent alpha-clipped mask.
        ComputeWholeDoorMetrics(renderer.transform, mesh.bounds, out float wholeWorldWidth, out float wholeWorldHeight);
        int largestSubIndex = FindLargestSubmeshIndex(mesh, renderer.transform);
        Material? slabMaterial = largestSubIndex >= 0 && largestSubIndex < originalMaterials.Length
            ? originalMaterials[largestSubIndex]
            : null;

        int signSubIndex = FindSignPlaqueSubmesh(
            mesh,
            renderer.transform,
            originalMaterials,
            largestSubIndex,
            slabMaterial,
            wholeWorldWidth,
            wholeWorldHeight,
            out Bounds signSubBounds,
            out float subW,
            out float subH);

        Bounds slabBounds = largestSubIndex >= 0 ? mesh.GetSubMesh(largestSubIndex).bounds : mesh.bounds;
        bool hasPushBar = FindPushBarSubmeshBounds(mesh, originalMaterials, largestSubIndex, signSubIndex, out Bounds pushBarBounds);

        // Compute world placement either from the validated sign plaque submesh or cleanly from the door slab bounds.
        bool placed = signSubIndex >= 0
            ? TryComputeWorldSignPlacement(
                renderer.transform,
                slabBounds,
                signSubBounds,
                hasPushBar,
                pushBarBounds,
                out Vector3 worldPos,
                out Quaternion worldRot,
                out float worldWidth,
                out float worldHeight,
                out bool matchedTeleport,
                out bool flippedFromBack)
            : TryComputeFallbackDoorFacePlacement(
                renderer.transform,
                slabBounds,
                out worldPos,
                out worldRot,
                out worldWidth,
                out worldHeight,
                out matchedTeleport,
                out flippedFromBack);

        if (!placed)
            return false;

        var labelMat = GetOrCreateLabelMaterial();
        if (labelMat == null)
            return false;

        // Only hide a submesh when it strictly passed plaque geometry + non-slab checks.
        int hiddenIdx = -1;
        Material? hiddenMat = null;
        if (signSubIndex >= 0)
        {
            hiddenMat = GetOrCreateHiddenSubmeshMaterial();
            if (hiddenMat != null)
                hiddenIdx = signSubIndex;
        }

        // Remove any Track B fallback sign attached nearby (even if parented to a sibling EntranceTeleport).
        RemoveNearbyFallbacks(worldPos, 2.5f);
        var doorRoot = ResolveFireExitRoot(renderer.transform);
        var oldFallback = doorRoot.Find(SignObjectName);
        if (oldFallback != null)
            TextureEngine.SafeDestroy(oldFallback.gameObject);

        GameObject? holder = null;
        try
        {
            if (hiddenIdx >= 0 && hiddenMat != null)
            {
                var replacedMaterials = (Material[])originalMaterials.Clone();
                replacedMaterials[hiddenIdx] = hiddenMat;
                renderer.sharedMaterials = replacedMaterials;
            }

            // Keep holder unparented in the same Scene with localScale = Vector3.one so Blender 100x / non-uniform /
            // negative parent scales on Cube.001 can NEVER squash, mirror, or shear the Chinese stencil quad.
            holder = new GameObject(SignObjectName)
            {
                layer = renderer.gameObject.layer
            };
            if (renderer.gameObject.scene.IsValid())
                SceneManager.MoveGameObjectToScene(holder, renderer.gameObject.scene);

            holder.transform.position = worldPos;
            holder.transform.rotation = worldRot;
            holder.transform.localScale = Vector3.one;

            var label = CreateLabelQuad("ChineseLabel", holder.transform, Vector3.zero, new Vector3(worldWidth, worldHeight, 1f), labelMat, renderer.gameObject.layer);
            if (label == null)
            {
                if (hiddenIdx >= 0)
                    renderer.sharedMaterials = originalMaterials;
                TextureEngine.SafeDestroy(holder);
                return false;
            }

            ConfigureLitLabelRenderer(label);
            TrackedDoors[id] = new TrackedVanillaDoor(renderer, originalMaterials, hiddenIdx, holder, matchedTeleport);
            string matSummary = FormatMaterialNames(originalMaterials);
            Plugin.Log.LogInfo(
                $"[Textures] Replaced vanilla fire exit sign on '{parent.name}' " +
                $"(signSub={signSubIndex}, hidden={hiddenIdx}, size={worldWidth:F2}x{worldHeight:F2}m, " +
                $"wholeH={wholeWorldHeight:F2}m, teleport={matchedTeleport}, backFlip={flippedFromBack}, mats=[{matSummary}]).");
            return true;
        }
        catch (Exception ex)
        {
            if (hiddenIdx >= 0)
                renderer.sharedMaterials = originalMaterials;
            TextureEngine.SafeDestroy(holder);
            Plugin.Log.LogWarning($"[Textures] Vanilla fire exit replacement failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Track B: Fallback for custom/modded fire exit doors via active EntranceTeleport.
    /// Attempts Track A on any sibling Cube.001 first.
    /// </summary>
    public static bool TryApplyToEntrance(EntranceTeleport? door)
    {
        if (door == null || door.entranceId == 0)
            return false;

        // If Track A scanned this vanilla door before its EntranceTeleport activated, re-orient it now with teleport data.
        if (RefreshUnmatchedTrackADoorsNear(door.transform.position, 2.5f))
            return true;

        // If Track A already replaced a vanilla FireExitDoor/Cube.001 within 2.5m, never attach a duplicate Track B sign.
        if (HasTrackADoorNear(door.transform.position, 2.5f))
            return false;

        Transform doorRoot = ResolveFireExitRoot(door.transform);

        // First try Track A on any vanilla Cube.001 inside this door hierarchy (or parent container).
        Transform searchRoot = doorRoot.parent != null &&
                               doorRoot.parent.name.IndexOf("FireExit", StringComparison.OrdinalIgnoreCase) >= 0
            ? doorRoot.parent
            : doorRoot;
        var meshRenderers = searchRoot.GetComponentsInChildren<MeshRenderer>(false);
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            var mr = meshRenderers[i];
            if (mr == null) continue;
            if (TrackedDoors.ContainsKey(mr.GetInstanceID()))
                return false; // Already handled by Track A.
            if (TryApplyToDoorRenderer(mr))
                return true;
        }

        if (doorRoot.Find(SignObjectName) != null || door.transform.Find(SignObjectName) != null)
            return false;

        var labelMat = GetOrCreateLabelMaterial();
        if (labelMat == null)
            return false;

        // If any TMP_Text sign exists on a custom door, translate it directly too.
        var tmps = doorRoot.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            var t = tmps[i];
            if (t != null && !string.IsNullOrEmpty(t.text) && t.text.IndexOf("EXIT", StringComparison.OrdinalIgnoreCase) >= 0)
                t.text = ChineseVariantConverter.ApplyVariant("消防出口");
        }

        bool hasBounds = TryGetDoorBounds(doorRoot, door, out Bounds doorBounds, out MeshRenderer? legacySign);
        Vector3 doorCenter = hasBounds ? doorBounds.center : door.transform.position;
        Vector3 outward = ComputeOutwardNormal(door, doorCenter);

        Vector3 signWorldPos;
        float signWidth = 0.76f;
        float signHeight = 0.19f;

        if (legacySign != null)
        {
            var sb = legacySign.bounds;
            signWorldPos = sb.center + outward * 0.015f;
            float horizSpan = Mathf.Max(sb.size.x, sb.size.z);
            signWidth = Mathf.Clamp(horizSpan, 0.56f, 0.96f);
            signHeight = Mathf.Clamp(signWidth * 0.25f, 0.15f, 0.26f);
            legacySign.enabled = false;
        }
        else if (hasBounds)
        {
            var ext = doorBounds.extents;
            float halfDepth = Mathf.Abs(ext.x * outward.x) + Mathf.Abs(ext.y * outward.y) + Mathf.Abs(ext.z * outward.z);
            halfDepth = Mathf.Clamp(halfDepth, 0.06f, 0.32f);
            float topY = Mathf.Clamp(doorBounds.max.y - 0.24f, doorCenter.y + 0.45f, doorCenter.y + 1.45f);
            signWorldPos = new Vector3(doorCenter.x, topY, doorCenter.z) + outward * (halfDepth + 0.03f);
        }
        else
        {
            signWorldPos = door.transform.position + Vector3.up * 1.18f + outward * 0.14f;
        }

        Quaternion signWorldRot = Quaternion.LookRotation(-outward, Vector3.up);

        var holder = new GameObject(SignObjectName)
        {
            layer = doorRoot.gameObject.layer
        };
        if (door.gameObject.scene.IsValid())
            SceneManager.MoveGameObjectToScene(holder, door.gameObject.scene);
        holder.transform.position = signWorldPos;
        holder.transform.rotation = signWorldRot;
        holder.transform.localScale = Vector3.one;

        var label = CreateLabelQuad("ChineseLabel", holder.transform, Vector3.zero, new Vector3(signWidth, signHeight, 1f), labelMat, holder.layer);
        if (label != null)
        {
            ConfigureLitLabelRenderer(label);
            TrackedFallbacks.Add(new TrackedFallback(door, holder));
            return true;
        }

        TextureEngine.SafeDestroy(holder);
        return false;
    }

    private static bool RefreshUnmatchedTrackADoorsNear(Vector3 pos, float maxDist)
    {
        float maxSq = maxDist * maxDist;
        List<int>? toRefresh = null;
        foreach (var kv in TrackedDoors)
        {
            var entry = kv.Value;
            if (entry.MatchedTeleport || entry.Renderer == null)
                continue;
            Vector3 refPos = entry.Overlay != null ? entry.Overlay.transform.position : entry.Renderer.bounds.center;
            if ((refPos - pos).sqrMagnitude <= maxSq)
            {
                toRefresh ??= new List<int>();
                toRefresh.Add(kv.Key);
            }
        }

        if (toRefresh == null)
            return false;

        bool refreshed = false;
        for (int i = 0; i < toRefresh.Count; i++)
        {
            int key = toRefresh[i];
            if (!TrackedDoors.TryGetValue(key, out var entry))
                continue;

            var renderer = entry.Renderer;
            try
            {
                int idx = entry.HiddenSubmeshIndex;
                if (idx >= 0 && renderer != null && _hiddenSubmeshMaterial != null)
                {
                    var mats = renderer.sharedMaterials;
                    if (mats != null && mats.Length > idx && mats[idx] == _hiddenSubmeshMaterial && entry.OriginalMaterials.Length > idx)
                    {
                        mats[idx] = entry.OriginalMaterials[idx];
                        renderer.sharedMaterials = mats;
                    }
                }
            }
            catch { }

            TextureEngine.SafeDestroy(entry.Overlay);
            TrackedDoors.Remove(key);

            if (renderer != null && TryApplyToDoorRenderer(renderer))
                refreshed = true;
        }

        return refreshed;
    }

    private static bool HasTrackADoorNear(Vector3 pos, float maxDist)
    {
        float maxSq = maxDist * maxDist;
        foreach (var entry in TrackedDoors.Values)
        {
            if (entry.Overlay == null) continue;
            if ((entry.Overlay.transform.position - pos).sqrMagnitude <= maxSq)
                return true;
        }
        return false;
    }

    private static void RemoveNearbyFallbacks(Vector3 pos, float maxDist)
    {
        float maxSq = maxDist * maxDist;
        for (int i = TrackedFallbacks.Count - 1; i >= 0; i--)
        {
            var fb = TrackedFallbacks[i];
            if (fb.Overlay == null)
            {
                TrackedFallbacks.RemoveAt(i);
                continue;
            }
            if ((fb.Overlay.transform.position - pos).sqrMagnitude <= maxSq)
            {
                TextureEngine.SafeDestroy(fb.Overlay);
                TrackedFallbacks.RemoveAt(i);
            }
        }
    }

    private static string FormatMaterialNames(Material[] mats)
    {
        var names = new string[mats.Length];
        for (int i = 0; i < mats.Length; i++)
            names[i] = mats[i] != null ? mats[i].name : "null";
        return string.Join(", ", names);
    }

    private static void ComputeWholeDoorMetrics(Transform meshTransform, Bounds wholeBounds, out float worldWidth, out float worldHeight)
    {
        Vector3 s = wholeBounds.size;
        Vector3 vx = meshTransform.TransformVector(Vector3.right * s.x);
        Vector3 vy = meshTransform.TransformVector(Vector3.up * s.y);
        Vector3 vz = meshTransform.TransformVector(Vector3.forward * s.z);
        float lx = vx.magnitude;
        float ly = vy.magnitude;
        float lz = vz.magnitude;

        // Tallest world-vertical axis is height; wider of the remaining two is width.
        float upX = Mathf.Abs(Vector3.Dot(vx.normalized, Vector3.up));
        float upY = Mathf.Abs(Vector3.Dot(vy.normalized, Vector3.up));
        float upZ = Mathf.Abs(Vector3.Dot(vz.normalized, Vector3.up));

        if (upX >= upY && upX >= upZ)
        {
            worldHeight = lx;
            worldWidth = Mathf.Max(ly, lz);
        }
        else if (upY >= upX && upY >= upZ)
        {
            worldHeight = ly;
            worldWidth = Mathf.Max(lx, lz);
        }
        else
        {
            worldHeight = lz;
            worldWidth = Mathf.Max(lx, ly);
        }
    }

    private static int FindLargestSubmeshIndex(Mesh mesh, Transform meshTransform)
    {
        int best = -1;
        float bestArea = -1f;
        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            var b = mesh.GetSubMesh(i).bounds;
            if (b.size.sqrMagnitude < 1e-6f) continue;
            MeasureBoundsAxes(meshTransform, b, out float w, out float h, out _);
            float area = w * h;
            if (area > bestArea)
            {
                bestArea = area;
                best = i;
            }
        }
        return best;
    }

    private static int FindSignPlaqueSubmesh(
        Mesh mesh,
        Transform meshTransform,
        Material[] mats,
        int largestSubIndex,
        Material? slabMaterial,
        float wholeWorldWidth,
        float wholeWorldHeight,
        out Bounds signBounds,
        out float signWidth,
        out float signHeight)
    {
        signBounds = default;
        signWidth = 0f;
        signHeight = 0f;

        float wholeArea = Mathf.Max(0.25f, wholeWorldWidth * wholeWorldHeight);
        int bestIdx = -1;
        float bestScore = -1f;

        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            if (i == largestSubIndex)
                continue;
            var mat = mats[i];
            if (mat == null || (slabMaterial != null && ReferenceEquals(mat, slabMaterial)))
                continue;

            var b = mesh.GetSubMesh(i).bounds;
            if (b.size.sqrMagnitude < 1e-6f)
                continue;

            MeasureBoundsAxes(meshTransform, b, out float w, out float h, out float thickness);

            // Strict plaque geometry guard: must be a flat horizontal rectangle much smaller than the door slab.
            // This makes it impossible to ever hide a ~2.2m door panel or metal panic bar.
            if (w < 0.25f || w > 1.35f || h < 0.06f || h > 0.42f)
                continue;
            if (wholeWorldHeight > 0.8f && h >= wholeWorldHeight * 0.30f)
                continue;
            if ((w * h) >= wholeArea * 0.25f)
                continue;
            if (thickness > 0.08f)
                continue;

            float aspect = w / Mathf.Max(0.01f, h);
            if (aspect < 1.6f || aspect > 8.5f)
                continue;

            // Prefer submesh whose material name hints text/sign/label, otherwise flattest plaque in upper half.
            float score = 1f - Mathf.Abs(aspect - 4.0f) * 0.1f;
            if (mat.name.IndexOf("Text", StringComparison.OrdinalIgnoreCase) >= 0 ||
                mat.name.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                mat.name.IndexOf("Exit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                mat.name.IndexOf("Label", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                score += 10f;
            }
            if (i == 2)
                score += 0.5f;

            if (score > bestScore)
            {
                bestScore = score;
                bestIdx = i;
                signBounds = b;
                signWidth = w;
                signHeight = h;
            }
        }

        return bestIdx;
    }

    private static void MeasureBoundsAxes(Transform meshTransform, Bounds b, out float worldWidth, out float worldHeight, out float worldThickness)
    {
        Vector3 s = b.size;
        int normalAxis = 0;
        if (s.y < s[normalAxis]) normalAxis = 1;
        if (s.z < s[normalAxis]) normalAxis = 2;

        int axisA = (normalAxis + 1) % 3;
        int axisB = (normalAxis + 2) % 3;
        Vector3 vecN = meshTransform.TransformVector(AxisVector(normalAxis) * s[normalAxis]);
        Vector3 vecA = meshTransform.TransformVector(AxisVector(axisA) * s[axisA]);
        Vector3 vecB = meshTransform.TransformVector(AxisVector(axisB) * s[axisB]);

        worldThickness = vecN.magnitude;
        float upA = vecA.sqrMagnitude > 1e-6f ? Mathf.Abs(Vector3.Dot(vecA.normalized, Vector3.up)) : 0f;
        float upB = vecB.sqrMagnitude > 1e-6f ? Mathf.Abs(Vector3.Dot(vecB.normalized, Vector3.up)) : 0f;
        if (upA >= upB)
        {
            worldHeight = vecA.magnitude;
            worldWidth = vecB.magnitude;
        }
        else
        {
            worldHeight = vecB.magnitude;
            worldWidth = vecA.magnitude;
        }
    }

    private static bool FindPushBarSubmeshBounds(Mesh mesh, Material[] mats, int largestSubIndex, int signSubIndex, out Bounds pushBarBounds)
    {
        pushBarBounds = default;
        int bestIdx = -1;
        float bestScore = -1f;
        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            if (i == largestSubIndex || i == signSubIndex)
                continue;
            var b = mesh.GetSubMesh(i).bounds;
            if (b.size.sqrMagnitude < 1e-6f)
                continue;
            float score = 1f;
            var mat = i < mats.Length ? mats[i] : null;
            if (mat != null && (
                mat.name.IndexOf("Steel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                mat.name.IndexOf("Metal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                mat.name.IndexOf("Chrome", StringComparison.OrdinalIgnoreCase) >= 0 ||
                mat.name.IndexOf("Bar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                mat.name.IndexOf("Handle", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                score += 10f;
            }
            if (score > bestScore)
            {
                bestScore = score;
                bestIdx = i;
                pushBarBounds = b;
            }
        }
        return bestIdx >= 0;
    }

    private static bool TryComputeWorldSignPlacement(
        Transform meshTransform,
        Bounds slabBounds,
        Bounds subBounds,
        bool hasPushBar,
        Bounds pushBarBounds,
        out Vector3 worldPos,
        out Quaternion worldRot,
        out float worldWidth,
        out float worldHeight,
        out bool matchedTeleport,
        out bool flippedFromBack)
    {
        worldPos = default;
        worldRot = Quaternion.identity;
        worldWidth = 0f;
        worldHeight = 0f;
        matchedTeleport = false;
        flippedFromBack = false;

        Vector3 s = subBounds.size;
        int normalAxis = 0;
        if (s.y < s[normalAxis]) normalAxis = 1;
        if (s.z < s[normalAxis]) normalAxis = 2;

        float outSign = subBounds.center[normalAxis] >= slabBounds.center[normalAxis] ? 1f : -1f;
        Vector3 localOut = AxisVector(normalAxis) * outSign;

        int axisA = (normalAxis + 1) % 3;
        int axisB = (normalAxis + 2) % 3;
        Vector3 vecA = meshTransform.TransformVector(AxisVector(axisA) * s[axisA]);
        Vector3 vecB = meshTransform.TransformVector(AxisVector(axisB) * s[axisB]);
        // Use TransformVector (NOT TransformDirection) so negative/mirrored scales flip the world normal accurately.
        Vector3 worldOut = meshTransform.TransformVector(localOut);

        if (worldOut.sqrMagnitude < 1e-6f || vecA.sqrMagnitude < 1e-6f || vecB.sqrMagnitude < 1e-6f)
            return false;

        worldOut.Normalize();

        Vector3 worldUpVec;
        Vector3 worldWidthVec;
        if (Mathf.Abs(Vector3.Dot(vecA.normalized, Vector3.up)) >= Mathf.Abs(Vector3.Dot(vecB.normalized, Vector3.up)))
        {
            worldUpVec = vecA;
            worldWidthVec = vecB;
        }
        else
        {
            worldUpVec = vecB;
            worldWidthVec = vecA;
        }

        Vector3 worldUpDir = worldUpVec.normalized;
        if (Vector3.Dot(worldUpDir, Vector3.up) < 0f)
            worldUpDir = -worldUpDir;

        Vector3 subCenterWorld = meshTransform.TransformPoint(subBounds.center);
        Vector3 slabCenterWorld = meshTransform.TransformPoint(slabBounds.center);

        // Cross-check player-facing outward direction using the nearest active fire exit EntranceTeleport.
        // Fall back to the push bar side when EntranceTeleport has not activated yet (the push bar always faces the player).
        var nearestDoor = FindNearestFireExitTeleport(slabCenterWorld, 3.5f);
        if (nearestDoor != null)
        {
            matchedTeleport = true;
            Vector3 desiredOut = ComputePreferredDoorOutward(nearestDoor, slabCenterWorld, worldOut);
            if (desiredOut.sqrMagnitude > 0.0025f && Vector3.Dot(worldOut, desiredOut) < 0f)
            {
                outSign = -outSign;
                worldOut = -worldOut;
            }
        }
        else if (hasPushBar)
        {
            Vector3 pushDir = meshTransform.TransformPoint(pushBarBounds.center) - slabCenterWorld;
            if (pushDir.sqrMagnitude > 1e-6f && Vector3.Dot(worldOut, pushDir) < 0f)
            {
                outSign = -outSign;
                worldOut = -worldOut;
            }
        }

        // Place the stencil directly on the player-facing surface of the pure red door slab (immune to push-bar skew
        // and never buried inside the back face on interior FireExitDoors).
        Vector3 localCenter = subBounds.center;
        localCenter[normalAxis] = slabBounds.center[normalAxis] + outSign * slabBounds.extents[normalAxis];
        flippedFromBack = Vector3.Dot(subCenterWorld - slabCenterWorld, worldOut) < -0.005f;
        Vector3 worldCenter = meshTransform.TransformPoint(localCenter);

        worldWidth = Mathf.Clamp(worldWidthVec.magnitude, 0.55f, 1.05f);
        worldHeight = Mathf.Clamp(worldUpVec.magnitude, 0.14f, 0.28f);

        // 14mm outward offset from the pure door slab face guarantees zero z-fighting and clean visibility.
        worldPos = worldCenter + worldOut * 0.014f;
        worldRot = Quaternion.LookRotation(-worldOut, worldUpDir);
        return true;
    }

    private static bool TryComputeFallbackDoorFacePlacement(
        Transform meshTransform,
        Bounds wholeBounds,
        out Vector3 worldPos,
        out Quaternion worldRot,
        out float worldWidth,
        out float worldHeight,
        out bool matchedTeleport,
        out bool flippedFromBack)
    {
        worldPos = default;
        worldRot = Quaternion.identity;
        worldWidth = 0.74f;
        worldHeight = 0.185f;
        matchedTeleport = false;
        flippedFromBack = false;

        Vector3 wholeCenterWorld = meshTransform.TransformPoint(wholeBounds.center);
        var nearestDoor = FindNearestFireExitTeleport(wholeCenterWorld, 3.5f);
        if (nearestDoor == null)
            return false;
        matchedTeleport = true;

        // Find thinnest axis of the whole door as normal axis.
        Vector3 s = wholeBounds.size;
        Vector3 vx = meshTransform.TransformVector(Vector3.right * s.x);
        Vector3 vy = meshTransform.TransformVector(Vector3.up * s.y);
        Vector3 vz = meshTransform.TransformVector(Vector3.forward * s.z);
        int normalAxis = 0;
        float minLen = vx.magnitude;
        if (vy.magnitude < minLen) { normalAxis = 1; minLen = vy.magnitude; }
        if (vz.magnitude < minLen) { normalAxis = 2; minLen = vz.magnitude; }

        Vector3 worldOut = meshTransform.TransformVector(AxisVector(normalAxis)).normalized;
        Vector3 desiredOut = ComputePreferredDoorOutward(nearestDoor, wholeCenterWorld, worldOut);
        if (desiredOut.sqrMagnitude > 0.0025f && Vector3.Dot(worldOut, desiredOut) < 0f)
            worldOut = -worldOut;

        // Place cleanly at upper third of door (~1.62m above bottom), slightly proud of door slab front (~0.08m from center).
        ComputeWholeDoorMetrics(meshTransform, wholeBounds, out _, out float wholeH);
        float verticalOffset = Mathf.Clamp(wholeH * 0.18f, 0.28f, 0.52f);
        if (worldOut.sqrMagnitude < 0.99f || Mathf.Abs(worldOut.y) > 0.85f) return false;
        float halfSlab = minLen * 0.5f;

        worldPos = wholeCenterWorld + Vector3.up * verticalOffset + worldOut * (halfSlab + 0.02f);
        worldRot = Quaternion.LookRotation(-worldOut, Vector3.up);
        return true;
    }

    private static Vector3 ComputePreferredDoorOutward(EntranceTeleport door, Vector3 doorCenter, Vector3 axisHint)
    {
        if (door.entrancePoint != null)
        {
            Vector3 epFwd = door.entrancePoint.forward;
            epFwd.y = 0f;
            if (epFwd.sqrMagnitude > 0.01f)
            {
                epFwd.Normalize();
                if (Mathf.Abs(Vector3.Dot(epFwd, axisHint)) >= 0.35f)
                    return epFwd;
            }

            Vector3 toSpawn = door.entrancePoint.position - doorCenter;
            toSpawn.y = 0f;
            if (toSpawn.sqrMagnitude > 0.04f)
            {
                toSpawn.Normalize();
                if (Mathf.Abs(Vector3.Dot(toSpawn, axisHint)) >= 0.35f)
                    return toSpawn;
            }

            if (epFwd.sqrMagnitude > 0.01f)
                return epFwd.normalized;
        }

        Vector3 fwd = door.transform.forward;
        fwd.y = 0f;
        return fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.zero;
    }

    private static EntranceTeleport? FindNearestFireExitTeleport(Vector3 worldPos, float maxDist)
    {
        float bestSq = maxDist * maxDist;
        EntranceTeleport? best = null;
        int frame = Time.frameCount;
        if (_cachedTeleportsFrame != frame || _cachedTeleports == null)
        {
            _cachedTeleports = UnityEngine.Object.FindObjectsByType<EntranceTeleport>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            _cachedTeleportsFrame = frame;
        }
        var all = _cachedTeleports;
        for (int i = 0; i < all.Length; i++)
        {
            var et = all[i];
            if (et == null || et.entranceId == 0 || !et.gameObject.activeInHierarchy)
                continue;
            float dSq = (et.transform.position - worldPos).sqrMagnitude;
            if (dSq < bestSq)
            {
                bestSq = dSq;
                best = et;
            }
        }
        return best;
    }

    private static Vector3 AxisVector(int axis) => axis switch
    {
        0 => Vector3.right,
        1 => Vector3.up,
        _ => Vector3.forward
    };

    private static Transform ResolveFireExitRoot(Transform doorTransform)
    {
        Transform best = doorTransform;
        Transform? cur = doorTransform;
        for (int depth = 0; depth < 3 && cur != null; depth++)
        {
            if (cur.name.IndexOf("FireExit", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                best = cur;
                if (cur.name.IndexOf("Container", StringComparison.OrdinalIgnoreCase) < 0)
                    break;
            }
            cur = cur.parent;
        }
        return best;
    }

    private static bool TryGetDoorBounds(Transform doorRoot, EntranceTeleport door, out Bounds combined, out MeshRenderer? legacySign)
    {
        combined = default;
        legacySign = null;
        bool hasAny = false;
        var renderers = doorRoot.GetComponentsInChildren<MeshRenderer>(false);
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null || !r.enabled) continue;
            if (r.name.IndexOf("LethalChinese", StringComparison.OrdinalIgnoreCase) >= 0) continue;

            var b = r.bounds;
            if (b.size.sqrMagnitude < 0.0001f) continue;

            if (legacySign == null &&
                (r.name.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 r.name.IndexOf("Label", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 r.name.IndexOf("ExitText", StringComparison.OrdinalIgnoreCase) >= 0) &&
                b.size.x < 1.3f && b.size.y < 0.7f && b.size.z < 1.3f)
            {
                legacySign = r;
                continue;
            }

            if (b.size.x > 4.5f || b.size.y > 4.8f || b.size.z > 4.5f)
                continue;

            if (!hasAny)
            {
                combined = b;
                hasAny = true;
            }
            else
            {
                combined.Encapsulate(b);
            }
        }

        if (!hasAny)
        {
            var col = door.GetComponent<Collider>();
            if (col != null && col.bounds.size.sqrMagnitude > 0.001f)
            {
                combined = col.bounds;
                hasAny = true;
            }
        }

        return hasAny;
    }

    private static Vector3 ComputeOutwardNormal(EntranceTeleport door, Vector3 doorCenter)
    {
        if (door.entrancePoint != null)
        {
            Vector3 toSpawn = door.entrancePoint.position - doorCenter;
            toSpawn.y = 0f;
            if (toSpawn.sqrMagnitude > 0.0025f)
                return toSpawn.normalized;

            Vector3 epFwd = door.entrancePoint.forward;
            epFwd.y = 0f;
            if (epFwd.sqrMagnitude > 0.0025f)
                return epFwd.normalized;
        }

        Vector3 fwd = door.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude > 0.0025f)
            return fwd.normalized;

        return Vector3.forward;
    }

    private static MeshRenderer? CreateLabelQuad(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material material, int layer)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.layer = layer;
        quad.transform.SetParent(parent, worldPositionStays: false);
        quad.transform.localPosition = localPos;
        quad.transform.localRotation = Quaternion.identity;
        quad.transform.localScale = localScale;

        var col = quad.GetComponent<Collider>();
        if (col != null)
            TextureEngine.SafeDestroy(col);

        var mr = quad.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.sharedMaterial = material;
        return mr;
    }

    private static Shader? GetHdrpLitShader()
    {
        if (_hdrpLitShader != null)
            return _hdrpLitShader;
        _hdrpLitShader = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
        return _hdrpLitShader;
    }

    public static Material? GetOrCreateLabelMaterial()
    {
        if (_litLabelMaterial != null)
            return _litLabelMaterial;

        // Decode FireExitLabel.png as lossless RGBA32 (256 KB) to keep alpha-cutout stencil edges crisp.
        var tex = TextureEngine.LoadTextureAsset("FireExitLabel.png", allowCompression: false);
        if (tex == null)
            return null;

        var shader = GetHdrpLitShader();
        if (shader == null)
            return null;

        var mat = new Material(shader)
        {
            name = "LethalChinese_FireExitLabel_HDRPLit",
            hideFlags = HideFlags.HideAndDontSave
        };

        if (mat.HasProperty("_BaseColorMap"))
            mat.SetTexture("_BaseColorMap", tex);
        else
            mat.mainTexture = tex;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.white);

        ConfigureAlphaClipHdrp(mat, cutoff: 0.35f, smoothness: 0.16f, metallic: 0.05f);
        TextureEngine.ConfigureHdrpAlphaClipMaterial(mat, 0.35f);
        _litLabelMaterial = mat;
        return _litLabelMaterial;
    }

    /// <summary>
    /// Creates an HDRP/Lit Alpha-Clipped invisible mask material to discard all fragments
    /// of original submesh 2 without using Unlit/Transparent shaders.
    /// </summary>
    private static Material? GetOrCreateHiddenSubmeshMaterial()
    {
        if (_hiddenSubmeshMaterial != null)
            return _hiddenSubmeshMaterial;

        var shader = GetHdrpLitShader();
        if (shader == null)
            return null;

        if (_transparentMaskTex == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false);
            var clearPixels = new Color32[16];
            tex.SetPixels32(clearPixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            tex.name = "LethalChinese_TransparentMask";
            tex.hideFlags = HideFlags.HideAndDontSave;
            _transparentMaskTex = tex;
        }

        var mat = new Material(shader)
        {
            name = "LethalChinese_FireExitHiddenMask_HDRPLit",
            hideFlags = HideFlags.HideAndDontSave
        };

        if (mat.HasProperty("_BaseColorMap"))
            mat.SetTexture("_BaseColorMap", _transparentMaskTex);
        else
            mat.mainTexture = _transparentMaskTex;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.clear);

        ConfigureAlphaClipHdrp(mat, cutoff: 0.99f, smoothness: 0f, metallic: 0f);
        TextureEngine.ConfigureHdrpAlphaClipMaterial(mat, 0.99f);
        _hiddenSubmeshMaterial = mat;
        return _hiddenSubmeshMaterial;
    }

    private static void ConfigureAlphaClipHdrp(Material mat, float cutoff, float smoothness, float metallic)
    {
        if (mat.HasProperty("_SurfaceType"))
            mat.SetFloat("_SurfaceType", 0f);
        if (mat.HasProperty("_AlphaCutoffEnable"))
            mat.SetFloat("_AlphaCutoffEnable", 1f);
        if (mat.HasProperty("_AlphaCutoff"))
            mat.SetFloat("_AlphaCutoff", cutoff);
        if (mat.HasProperty("_DoubleSidedEnable"))
            mat.SetFloat("_DoubleSidedEnable", 1f);
        if (mat.HasProperty("_DoubleSidedNormalMode"))
            mat.SetFloat("_DoubleSidedNormalMode", 1f);
        if (mat.HasProperty("_CullMode"))
            mat.SetFloat("_CullMode", 0f);
        if (mat.HasProperty("_CullModeForward"))
            mat.SetFloat("_CullModeForward", 0f);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_DOUBLESIDED_ON");
        mat.renderQueue = (int)RenderQueue.AlphaTest;

        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_EmissiveColor"))
            mat.SetColor("_EmissiveColor", Color.black);
        if (mat.HasProperty("_EmissiveIntensity"))
            mat.SetFloat("_EmissiveIntensity", 0f);
    }

    public static void ConfigureLitLabelRenderer(MeshRenderer renderer)
    {
        if (renderer == null) return;
        renderer.receiveShadows = true;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
    }
}
