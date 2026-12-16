using System;
using System.Collections.Generic;
using LethalChinese.Config;
using LethalChinese.Fonts;
using TMPro;
using UnityEngine;

namespace LethalChinese.UI;

/// <summary>
/// Dynamically positions "HANDS FULL" (holdingTwoHandedItem) and chat typingIndicator
/// cleanly above the active inventory slot frames so taller CJK glyphs never overlap
/// the bottom hotbar (works with both vanilla 4-slot bar and modded hotbar layouts).
/// </summary>
internal static class HudLayoutService
{
    private static readonly Dictionary<int, Vector2> OriginalAnchoredPositions = new();
    private static readonly Vector3[] CornerBuffer = new Vector3[4];
    private static int _lastAppliedHudId;
    private static int _lastObservedSlotCount = -1;
    private static bool _subscribed;

    public static void Initialize()
    {
        if (_subscribed)
            return;

        _subscribed = true;
        LethalChineseConfig.OnHudLayoutChanged += OnConfigChanged;
    }

    public static void ResetForHud(HUDManager? hud)
    {
        OriginalAnchoredPositions.Clear();
        _lastAppliedHudId = 0;
        _lastObservedSlotCount = -1;
        Apply(hud, force: true);
    }

    public static void RefreshIfSlotsChanged(HUDManager? hud)
    {
        if (hud == null)
            return;

        int hudId = hud.GetInstanceID();
        int activeSlots = CountActiveSlotFrames(hud);
        if (hudId == _lastAppliedHudId && activeSlots == _lastObservedSlotCount)
            return;

        Apply(hud, force: true);
    }

    private static void OnConfigChanged()
    {
        if (Plugin.IsShuttingDown)
            return;

        Apply(HUDManager.Instance, force: true);
    }

    public static void Apply(HUDManager? hud, bool force = false)
    {
        if (hud == null)
            return;

        int hudId = hud.GetInstanceID();
        int activeSlots = CountActiveSlotFrames(hud);
        if (!force && hudId == _lastAppliedHudId && activeSlots == _lastObservedSlotCount)
            return;

        _lastAppliedHudId = hudId;
        _lastObservedSlotCount = activeSlots;

        bool enabled = LethalChineseConfig.EnableHudLayoutAdjust?.Value != false;
        float gap = Mathf.Clamp(LethalChineseConfig.HandsFullInventoryGap?.Value ?? 14f, 0f, 60f);

        var handsFull = hud.holdingTwoHandedItem;
        if (handsFull != null)
        {
            var rt = handsFull.rectTransform;
            CaptureOriginalPosition(rt);

            if (!enabled)
            {
                RestoreOriginalPosition(rt);
            }
            else
            {
                FontEngine.EnsureFontAssetHasChineseFallback(handsFull.font);
                handsFull.enableWordWrapping = false;
                handsFull.overflowMode = TextOverflowModes.Overflow;
                LiftRectAboveInventory(rt, hud, gap);
            }
        }

        var typing = hud.typingIndicator;
        if (typing != null)
        {
            var rt = typing.rectTransform;
            CaptureOriginalPosition(rt);

            if (!enabled)
            {
                RestoreOriginalPosition(rt);
            }
            else
            {
                FontEngine.EnsureFontAssetHasChineseFallback(typing.font);
                typing.overflowMode = TextOverflowModes.Overflow;
                LiftRectAboveInventory(rt, hud, gap);
            }
        }
    }

    private static int CountActiveSlotFrames(HUDManager hud)
    {
        var frames = hud.itemSlotIconFrames;
        if (frames == null)
            return 0;

        int count = 0;
        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] != null && frames[i].gameObject.activeInHierarchy)
                count++;
        }
        return count;
    }

    private static void CaptureOriginalPosition(RectTransform rt)
    {
        int id = rt.GetInstanceID();
        if (!OriginalAnchoredPositions.ContainsKey(id))
            OriginalAnchoredPositions[id] = rt.anchoredPosition;
    }

    private static void RestoreOriginalPosition(RectTransform rt)
    {
        if (OriginalAnchoredPositions.TryGetValue(rt.GetInstanceID(), out var orig))
            rt.anchoredPosition = orig;
    }

    private static void LiftRectAboveInventory(RectTransform target, HUDManager hud, float gapPixels)
    {
        if (target.parent is not RectTransform parentRect)
            return;

        if (!TryGetInventoryTopInParentSpace(hud, parentRect, out float inventoryTopY))
            return;

        // Compute target's current bottom edge in parent local space using its original anchor baseline
        RestoreOriginalPosition(target);
        target.GetWorldCorners(CornerBuffer);

        float minLocalY = float.MaxValue;
        for (int i = 0; i < 4; i++)
        {
            float ly = parentRect.InverseTransformPoint(CornerBuffer[i]).y;
            if (ly < minLocalY)
                minLocalY = ly;
        }

        float desiredBottomY = inventoryTopY + gapPixels;
        if (minLocalY < desiredBottomY)
        {
            float deltaY = desiredBottomY - minLocalY;
            var pos = target.anchoredPosition;
            target.anchoredPosition = new Vector2(pos.x, pos.y + deltaY);
        }
    }

    private static bool TryGetInventoryTopInParentSpace(HUDManager hud, RectTransform targetParent, out float maxTopY)
    {
        maxTopY = float.MinValue;
        bool found = false;

        var frames = hud.itemSlotIconFrames;
        if (frames != null)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                var img = frames[i];
                if (img == null || !img.gameObject.activeInHierarchy)
                    continue;

                var rect = img.rectTransform;
                if (rect == null)
                    continue;

                rect.GetWorldCorners(CornerBuffer);
                for (int c = 0; c < 4; c++)
                {
                    float ly = targetParent.InverseTransformPoint(CornerBuffer[c]).y;
                    if (ly > maxTopY)
                    {
                        maxTopY = ly;
                        found = true;
                    }
                }
            }
        }

        return found;
    }
}
