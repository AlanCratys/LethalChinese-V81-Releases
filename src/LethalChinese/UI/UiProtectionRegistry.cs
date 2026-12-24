using System.Runtime.CompilerServices;
using UnityEngine;

namespace LethalChinese.UI;

/// <summary>
/// GC-safe, InstanceID-reuse-immune component role and classification registry.
/// Tracks protected UI elements (player names, physical keycaps, editable inputs)
/// and caches per-component classification flags keyed by live object reference + parent ID.
/// </summary>
internal static class UiProtectionRegistry
{
    public const byte FlagAlwaysSkip = 1;
    public const byte FlagLethalConfig = 2;
    public const byte FlagPlanetDisplay = 4;
    public const byte FlagControlTip = 8;
    public const byte FlagPhysicalKey = 16;
    public const byte FlagEmoteWheel = 32;
    public const byte FlagEmergencyDiceUi = 64;

    private sealed class Entry
    {
        public bool ExplicitlyProtected;
        public bool IsPhysicalKey;
        public bool HasCachedFlags;
        public int CachedParentId;
        public byte CachedFlags;
    }

    private static ConditionalWeakTable<Component, Entry> _entries = new();

    private static Entry CreateEntry(Component _) => new();

    public static void MarkProtected(Component? component)
    {
        if (component == null) return;
        var e = _entries.GetValue(component, CreateEntry);
        e.ExplicitlyProtected = true;
        e.CachedFlags |= FlagAlwaysSkip;
    }

    public static void MarkPhysicalKey(Component? component)
    {
        if (component == null) return;
        var e = _entries.GetValue(component, CreateEntry);
        e.ExplicitlyProtected = true;
        e.IsPhysicalKey = true;
        e.CachedFlags |= FlagAlwaysSkip | FlagPhysicalKey;
    }

    public static bool IsProtected(Component? component)
    {
        return component != null &&
               _entries.TryGetValue(component, out var e) &&
               e.ExplicitlyProtected;
    }

    public static bool IsPhysicalKey(Component? component)
    {
        return component != null &&
               _entries.TryGetValue(component, out var e) &&
               e.IsPhysicalKey;
    }

    public static bool TryGetCachedFlags(Component component, out byte flags)
    {
        if (_entries.TryGetValue(component, out var e) && e.HasCachedFlags)
        {
            int currentParentId = GetParentId(component);
            if (e.CachedParentId == currentParentId)
            {
                flags = e.CachedFlags;
                return true;
            }
        }

        flags = 0;
        return false;
    }

    public static void SetCachedFlags(Component component, byte flags)
    {
        var e = _entries.GetValue(component, CreateEntry);
        e.CachedParentId = GetParentId(component);
        e.CachedFlags = e.ExplicitlyProtected ? (byte)(flags | FlagAlwaysSkip) : flags;
        if (e.IsPhysicalKey)
            e.CachedFlags |= FlagPhysicalKey;
        e.HasCachedFlags = true;
    }

    public static void Clear()
    {
        _entries = new ConditionalWeakTable<Component, Entry>();
    }

    private static int GetParentId(Component component)
    {
        var p = component.transform != null ? component.transform.parent : null;
        return p != null ? p.GetInstanceID() : 0;
    }
}
