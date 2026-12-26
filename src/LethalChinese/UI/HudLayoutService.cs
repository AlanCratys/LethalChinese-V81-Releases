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
        float handsFullWorldTop = float.MinValue;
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
                handsFullWorldTop = GetVisualWorldTop(handsFull);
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
                // Keep typingIndicator cleanly stacked above holdingTwoHandedItem even when they
                // belong to different parent RectTransforms/scales (compute via shared world space!).
                float extraBottomFloor = float.MinValue;
                if (handsFullWorldTop > float.MinValue && rt.parent is RectTransform typingParent)
                {
                    float hfTopInTypingParent = typingParent.InverseTransformPoint(new Vector3(0f, handsFullWorldTop, 0f)).y;
                    float visualPadding = Math.Max(10f, typing.fontSize * 0.45f);
                    extraBottomFloor = hfTopInTypingParent + visualPadding;
                }
                LiftRectAboveInventory(rt, hud, gap, extraBottomFloor);
            }
        }
    }

    private static bool IsReservedSideSlotFrame(UnityEngine.UI.Image? img)
    {
        return img != null &&
               img.name != null &&
               img.name.IndexOf("ReservedItemSlot", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static int CountActiveSlotFrames(HUDManager hud)
    {
        var frames = hud.itemSlotIconFrames;
        if (frames == null)
            return 0;

        int count = 0;
        for (int i = 0; i < frames.Length; i++)
        {
            var img = frames[i];
            if (img != null && img.gameObject.activeInHierarchy && !IsReservedSideSlotFrame(img))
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

    private static float GetVisualWorldTop(TMP_Text tmp)
    {
        var rt = tmp.rectTransform;
        rt.GetWorldCorners(CornerBuffer);
        float maxWorldY = float.MinValue;
        float minWorldY = float.MaxValue;
        for (int i = 0; i < 4; i++)
        {
            float y = CornerBuffer[i].y;
            if (y > maxWorldY) maxWorldY = y;
            if (y < minWorldY) minWorldY = y;
        }

        // TMP_Text with Overflow can render taller than its small RectTransform box (e.g. holdingTwoHandedItem);
        // derive the visual glyph top from preferredHeight in world units so stacked labels never touch.
        float rectH = maxWorldY - minWorldY;
        float prefH = tmp.preferredHeight > 0f ? tmp.preferredHeight : tmp.fontSize * 1.35f;
        float worldPrefH = Math.Abs(rt.TransformVector(new Vector3(0f, prefH, 0f)).y);
        if (worldPrefH > rectH)
        {
            float centerY = (minWorldY + maxWorldY) * 0.5f;
            float overflowTop = centerY + worldPrefH * 0.5f;
            if (overflowTop > maxWorldY)
                maxWorldY = overflowTop;
        }
        return maxWorldY;
    }

    private static void LiftRectAboveInventory(RectTransform target, HUDManager hud, float gapPixels, float minBottomFloor = float.MinValue)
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

        float desiredBottomY = Math.Max(inventoryTopY + gapPixels, minBottomFloor);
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
        var frames = hud.itemSlotIconFrames;
        if (frames == null || frames.Length == 0)
            return false;

        // Pass 1: find the bottom-most hotbar baseline & slot height while ignoring right-edge
        // ReservedItemSlotCore stacks (which also append into HUDManager.itemSlotIconFrames).
        float minBottomY = float.MaxValue;
        float maxSlotHeight = 0f;
        int validCount = 0;
        for (int i = 0; i < frames.Length; i++)
        {
            var img = frames[i];
            if (img == null || !img.gameObject.activeInHierarchy || IsReservedSideSlotFrame(img))
                continue;

            var rect = img.rectTransform;
            if (rect == null)
                continue;

            rect.GetWorldCorners(CornerBuffer);
            float fMinY = float.MaxValue;
            float fMaxY = float.MinValue;
            for (int c = 0; c < 4; c++)
            {
                float ly = targetParent.InverseTransformPoint(CornerBuffer[c]).y;
                if (ly < fMinY) fMinY = ly;
                if (ly > fMaxY) fMaxY = ly;
            }

            if (fMinY < minBottomY) minBottomY = fMinY;
            float h = fMaxY - fMinY;
            if (h > maxSlotHeight) maxSlotHeight = h;
            validCount++;
        }

        if (validCount == 0)
            return false;

        // Pass 2: measure only bottom-band hotbar slots (allows taller/2-row HotbarPlus & HotbarRD bars
        // while excluding any vertical side-column slot frames from launching HANDS FULL into mid-screen).
        float maxAllowedBottomY = minBottomY + Math.Max(maxSlotHeight * 1.5f, 96f);
        bool found = false;
        for (int i = 0; i < frames.Length; i++)
        {
            var img = frames[i];
            if (img == null || !img.gameObject.activeInHierarchy || IsReservedSideSlotFrame(img))
                continue;

            var rect = img.rectTransform;
            if (rect == null)
                continue;

            rect.GetWorldCorners(CornerBuffer);
            float fMinY = float.MaxValue;
            float fMaxY = float.MinValue;
            for (int c = 0; c < 4; c++)
            {
                float ly = targetParent.InverseTransformPoint(CornerBuffer[c]).y;
                if (ly < fMinY) fMinY = ly;
                if (ly > fMaxY) fMaxY = ly;
            }

            if (fMinY > maxAllowedBottomY)
                continue;

            if (fMaxY > maxTopY)
            {
                maxTopY = fMaxY;
                found = true;
            }
        }

        return found;
    }
}
