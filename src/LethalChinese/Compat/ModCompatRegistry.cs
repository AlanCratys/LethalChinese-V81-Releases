using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using LethalChinese.Localization;

namespace LethalChinese.Compat;

/// <summary>
/// Probes BepInEx Chainloader and loaded AppDomain assemblies to activate only the
/// modular locale packs and scoped blocks for mods actually installed.
/// </summary>
internal static class ModCompatRegistry
{
    private static int _lastPluginInfoCount = -1;
    private static int _lastAssemblyCount = -1;

    /// <summary>
    /// Probes BepInEx Chainloader and loaded AppDomain assemblies to activate only the
    /// modular locale packs and dynamic translators for mods actually installed.
    /// Returns true if the active pack set changed.
    /// </summary>
    public static bool DetectInstalledMods()
    {
        var guids = new List<string>(64);
        int pluginCount = 0;
        try
        {
            if (Chainloader.PluginInfos != null)
            {
                pluginCount = Chainloader.PluginInfos.Count;
                foreach (var kv in Chainloader.PluginInfos)
                {
                    if (!string.IsNullOrEmpty(kv.Key))
                        guids.Add(kv.Key);
                    var metaGuid = kv.Value?.Metadata?.GUID;
                    if (!string.IsNullOrEmpty(metaGuid))
                        guids.Add(metaGuid!);
                }
            }
        }
        catch { }

        var asmNames = new List<string>(128);
        int asmCount = 0;
        try
        {
            var loaded = AppDomain.CurrentDomain.GetAssemblies();
            asmCount = loaded.Length;
            for (int i = 0; i < loaded.Length; i++)
            {
                var n = loaded[i]?.GetName().Name;
                if (!string.IsNullOrEmpty(n))
                    asmNames.Add(n!);
            }
        }
        catch { }

        _lastPluginInfoCount = pluginCount;
        _lastAssemblyCount = asmCount;
        return ModLocaleRegistry.ConfigureFromLoadedPlugins(guids, asmNames);
    }

    /// <summary>
    /// Cheap idempotent re-probe for plugins whose BepInEx Awake() runs alphabetically AFTER
    /// ALAN_TEAM.LethalChinese. Only triggers LocalizationEngine.Reload() if active packs changed.
    /// </summary>
    public static void RefreshInstalledModsIfChanged()
    {
        int curPlugins = 0;
        int curAsms = 0;
        try { curPlugins = Chainloader.PluginInfos?.Count ?? 0; } catch { }
        try { curAsms = AppDomain.CurrentDomain.GetAssemblies().Length; } catch { }

        if (curPlugins == _lastPluginInfoCount && curAsms == _lastAssemblyCount)
            return;

        if (DetectInstalledMods())
        {
            Plugin.Log.LogInfo($"[ModCompat] Late-loaded mod packs activated: {ModLocaleRegistry.DescribeActivePacks()}. Reloading locales.");
            LocalizationEngine.Reload();
            LocalizationEngine.RefreshAllSceneTexts();
        }
    }
}
