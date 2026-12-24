using System;
using System.Collections.Generic;

namespace LethalChinese.Localization;

/// <summary>
/// Tracks which modular third-party mod localization packs and dynamic translators
/// should be active in the current session.
/// When a player does not install LGU / BCM / Emergency Dice, their dedicated packs
/// and dynamic rules incur zero memory and zero hot-path overhead.
/// </summary>
internal static class ModLocaleRegistry
{
    public const string PackLgu = "lgu";
    public const string PackBcm = "bcm";
    public const string PackEmergencyDice = "emergency-dice";

    internal sealed class ModPackDescriptor
    {
        public readonly string PackId;
        public readonly string RelativeFileName;
        public readonly string[] PluginGuids;
        public readonly string[] AssemblyHints;

        public ModPackDescriptor(string packId, string relativeFileName, string[] pluginGuids, string[] assemblyHints)
        {
            PackId = packId;
            RelativeFileName = relativeFileName;
            PluginGuids = pluginGuids;
            AssemblyHints = assemblyHints;
        }
    }

    internal static readonly ModPackDescriptor[] KnownPacks =
    {
        new(
            PackLgu,
            "lgu.json",
            new[] { "com.malco.lethalcompany.moreshipupgrades", "WhiteSpike.InteractiveTerminalAPI" },
            new[] { "MoreShipUpgrades", "InteractiveTerminalAPI" }),
        new(
            PackBcm,
            "bcm.json",
            new[] { "BrutalCompanyMinus", "SoftDiamond.BrutalCompanyMinusExtraReborn", "DrinkableWater.BrutalCompanyMinus" },
            new[] { "BrutalCompanyMinus" }),
        new(
            PackEmergencyDice,
            "emergency-dice.json",
            new[] { "Theronguard.EmergencyDice", "slayer6409.EmergencyDice", "EmergencyDiceUpdated", "MysteryDice", "EmergencyDice" },
            new[] { "MysteryDice" })
    };

    private static bool _configured;
    private static bool _allEnabled = true; // Default true for offline smoke tests / pre-detection fallback
    private static readonly HashSet<string> ActivePacks = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsLguActive => _allEnabled || ActivePacks.Contains(PackLgu);
    public static bool IsBcmActive => _allEnabled || ActivePacks.Contains(PackBcm);
    public static bool IsEmergencyDiceActive => _allEnabled || ActivePacks.Contains(PackEmergencyDice);
    public static bool IsConfigured => _configured;

    public static bool IsPackActive(string packId)
        => _allEnabled || ActivePacks.Contains(packId);

    /// <summary>
    /// Configures active packs from the host runtime's loaded plugin GUIDs and assembly names.
    /// Returns true if the active pack set changed compared to the previous configuration.
    /// </summary>
    public static bool ConfigureFromLoadedPlugins(IEnumerable<string> loadedGuids, IEnumerable<string> loadedAssemblies)
    {
        var guidSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in loadedGuids)
            if (!string.IsNullOrEmpty(g)) guidSet.Add(g);

        var asmSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in loadedAssemblies)
            if (!string.IsNullOrEmpty(a)) asmSet.Add(a);

        var nextPacks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < KnownPacks.Length; i++)
        {
            var pack = KnownPacks[i];
            bool hit = false;
            for (int j = 0; j < pack.PluginGuids.Length && !hit; j++)
            {
                if (guidSet.Contains(pack.PluginGuids[j]))
                    hit = true;
            }
            for (int j = 0; j < pack.AssemblyHints.Length && !hit; j++)
            {
                if (asmSet.Contains(pack.AssemblyHints[j]))
                    hit = true;
            }
            if (hit)
                nextPacks.Add(pack.PackId);
        }

        bool changed = !_configured || _allEnabled || !ActivePacks.SetEquals(nextPacks);
        ActivePacks.Clear();
        foreach (var p in nextPacks)
            ActivePacks.Add(p);

        _allEnabled = false;
        _configured = true;
        return changed;
    }

    /// <summary>
    /// Explicitly activates a specific subset of packs (for unit tests and diagnostics).
    /// </summary>
    public static void SetActivePacksForTesting(params string[] packIds)
    {
        ActivePacks.Clear();
        for (int i = 0; i < packIds.Length; i++)
            if (!string.IsNullOrEmpty(packIds[i])) ActivePacks.Add(packIds[i]);
        _allEnabled = false;
        _configured = true;
    }

    /// <summary>
    /// Enables all packs (default offline test behavior).
    /// </summary>
    public static void EnableAllPacks()
    {
        ActivePacks.Clear();
        _allEnabled = true;
        _configured = false;
    }

    public static string DescribeActivePacks()
    {
        if (_allEnabled)
            return "all";
        if (ActivePacks.Count == 0)
            return "none";
        var arr = new List<string>(ActivePacks);
        arr.Sort(StringComparer.OrdinalIgnoreCase);
        return string.Join(",", arr);
    }
}
