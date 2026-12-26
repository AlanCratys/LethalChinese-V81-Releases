using System;
using System.Collections.Generic;
using LethalChinese.Config;

namespace LethalChinese.Localization;

/// <summary>
/// Tracks which modular third-party mod localization packs, JSON/CFG scopes, and dynamic
/// translators should be active in the current session.
/// By default (EnableModpackCompat = false), only vanilla + PURE baseline scopes load;
/// inactive modpack/per-mod scopes are skipped at byte level with zero dictionary allocation
/// and zero runtime hot-path overhead.
/// </summary>
internal static class ModLocaleRegistry
{
    public const string PackLgu = "lgu";
    public const string PackBcm = "bcm";
    public const string PackEmergencyDice = "emergency-dice";
    public const string PackLethalConfig = "lethal-config";
    public const string PackTooManyEmotes = "toomanyemotes";
    public const string PackHuntdown = "huntdown";
    public const string PackAssignments = "assignments";
    public const string PackLocker = "locker";
    public const string PackFootball = "football";
    public const string PackWeatherMod = "weather-mod";

    internal sealed class ModPackDescriptor
    {
        public readonly string PackId;
        public readonly string? RelativeFileName;
        public readonly bool RequiresModpackCompat;
        public readonly string[] PluginGuids;
        public readonly string[] AssemblyHints;

        public ModPackDescriptor(
            string packId,
            string? relativeFileName,
            bool requiresModpackCompat,
            string[] pluginGuids,
            string[] assemblyHints)
        {
            PackId = packId;
            RelativeFileName = relativeFileName;
            RequiresModpackCompat = requiresModpackCompat;
            PluginGuids = pluginGuids;
            AssemblyHints = assemblyHints;
        }
    }

    internal static readonly ModPackDescriptor[] KnownPacks =
    {
        new(
            PackLgu,
            "lgu.json",
            requiresModpackCompat: true,
            new[] { "com.malco.lethalcompany.moreshipupgrades" },
            new[] { "MoreShipUpgrades" }),
        new(
            PackBcm,
            "bcm.json",
            requiresModpackCompat: true,
            new[] { "BrutalCompanyMinus", "SoftDiamond.BrutalCompanyMinusExtraReborn", "DrinkableWater.BrutalCompanyMinus" },
            new[] { "BrutalCompanyMinus" }),
        new(
            PackEmergencyDice,
            "emergency-dice.json",
            requiresModpackCompat: true,
            new[] { "Theronguard.EmergencyDice", "slayer6409.EmergencyDice", "EmergencyDiceUpdated", "MysteryDice", "EmergencyDice" },
            new[] { "MysteryDice" }),
        new(
            PackLethalConfig,
            "lethal-config.json",
            requiresModpackCompat: false,
            new[] { "ainavt.lc.lethalconfig" },
            new[] { "LethalConfig" }),
        new(
            PackTooManyEmotes,
            null,
            requiresModpackCompat: true,
            new[] { "FlipMods.TooManyEmotes" },
            new[] { "TooManyEmotes" }),
        new(
            PackHuntdown,
            null,
            requiresModpackCompat: true,
            new[] { "doggosuki.Huntdown", "Huntdown", "HuntdownAddon" },
            new[] { "Huntdown", "HuntdownAddon" }),
        new(
            PackAssignments,
            null,
            requiresModpackCompat: true,
            new[] { "FluxTeam.EmployeeAssignmentsRevived", "EmployeeAssignments", "EmployeeAssignmentsRevived" },
            new[] { "EmployeeAssignmentsRevived", "EmployeeAssignments" }),
        new(
            PackLocker,
            null,
            requiresModpackCompat: true,
            new[] { "zealsprince.Locker", "com.zealsprince.locker" },
            new[] { "Locker" }),
        new(
            PackFootball,
            null,
            requiresModpackCompat: true,
            new[] { "Kittenji.Football", "com.kittenji.football" },
            new[] { "FootballEntity", "Football" }),
        new(
            PackWeatherMod,
            null,
            requiresModpackCompat: true,
            new[] { "mrov.WeatherRegistry", "mrov.WeatherTweaks", "WeatherTweaks", "voxx.LethalElementsPlugin" },
            new[] { "WeatherRegistry", "WeatherTweaks", "LethalElementsPlugin" })
    };

    private static bool _configured;
    private static bool _allEnabled = true; // Default true for offline smoke tests / pre-detection fallback
    private static readonly HashSet<string> ActivePacks = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsModpackCompatEnabled =>
        LethalChineseConfig.EnableModpackCompat == null || LethalChineseConfig.EnableModpackCompat.Value;

    public static bool IsLethalConfigPackActive =>
        (_allEnabled || ActivePacks.Contains(PackLethalConfig)) &&
        (LethalChineseConfig.EnableLethalConfigTranslation == null || LethalChineseConfig.EnableLethalConfigTranslation.Value);

    public static bool IsLguActive => IsModpackCompatEnabled && (_allEnabled || ActivePacks.Contains(PackLgu));
    public static bool IsBcmActive => IsModpackCompatEnabled && (_allEnabled || ActivePacks.Contains(PackBcm));
    public static bool IsEmergencyDiceActive => IsModpackCompatEnabled && (_allEnabled || ActivePacks.Contains(PackEmergencyDice));
    public static bool IsLethalConfigActive => IsLethalConfigPackActive;
    public static bool IsTooManyEmotesActive => IsModpackCompatEnabled && (_allEnabled || ActivePacks.Contains(PackTooManyEmotes));
    public static bool IsHuntdownOrAssignmentsActive =>
        IsModpackCompatEnabled && (_allEnabled || ActivePacks.Contains(PackHuntdown) || ActivePacks.Contains(PackAssignments));
    public static bool IsWeatherModActive => IsModpackCompatEnabled && (_allEnabled || ActivePacks.Contains(PackWeatherMod));
    public static bool IsConfigured => _configured;

    public static bool IsPackActive(string packId)
    {
        if (string.Equals(packId, PackLethalConfig, StringComparison.OrdinalIgnoreCase))
            return IsLethalConfigPackActive;
        return IsModpackCompatEnabled && (_allEnabled || ActivePacks.Contains(packId));
    }

    /// <summary>
    /// Evaluates whether a scoped block inside a locale JSON or CFG file should be loaded.
    /// Supported scopes:
    ///   - "" / "pure"           : always active (vanilla + PURE baseline)
    ///   - "pure-config"         : active when LethalConfig translation is active
    ///   - "modpack"             : active when EnableModpackCompat is enabled
    ///   - "modpack-config"      : active when EnableModpackCompat and LethalConfig translation are active
    ///   - "mod:&lt;packId&gt;"        : active when EnableModpackCompat is enabled and the target mod is detected
    ///   - "mod-config:&lt;packId&gt;" : active when EnableModpackCompat, LethalConfig, and the target mod are active
    /// </summary>
    public static bool IsScopeActive(string? scope)
    {
        if (string.IsNullOrEmpty(scope) || string.Equals(scope, "pure", StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(scope, "pure-config", StringComparison.OrdinalIgnoreCase))
            return IsLethalConfigPackActive;

        if (string.Equals(scope, "modpack", StringComparison.OrdinalIgnoreCase))
            return IsModpackCompatEnabled;

        if (string.Equals(scope, "modpack-config", StringComparison.OrdinalIgnoreCase))
            return IsModpackCompatEnabled && IsLethalConfigPackActive;

        if (scope!.StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsModpackCompatEnabled)
                return false;
            string packId = scope.Substring(4).Trim();
            return _allEnabled || ActivePacks.Contains(packId);
        }

        if (scope.StartsWith("mod-config:", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsModpackCompatEnabled || !IsLethalConfigPackActive)
                return false;
            string packId = scope.Substring(11).Trim();
            return _allEnabled || ActivePacks.Contains(packId);
        }

        return IsModpackCompatEnabled;
    }

    /// <summary>
    /// Configures active packs from the host runtime's loaded plugin GUIDs and assembly names.
    /// Returns true if the effective active pack set changed compared to the previous configuration.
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

        bool changed = !_configured || _allEnabled || !EffectivePacksEqual(ActivePacks, nextPacks);
        ActivePacks.Clear();
        foreach (var p in nextPacks)
            ActivePacks.Add(p);

        _allEnabled = false;
        _configured = true;
        return changed;
    }

    private static bool EffectivePacksEqual(HashSet<string> prev, HashSet<string> next)
    {
        if (IsModpackCompatEnabled)
            return prev.SetEquals(next);
        return prev.Contains(PackLethalConfig) == next.Contains(PackLethalConfig);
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
            return IsModpackCompatEnabled ? "all" : (IsLethalConfigPackActive ? "lethal-config" : "none");

        var arr = new List<string>(ActivePacks.Count);
        foreach (var p in ActivePacks)
        {
            if (string.Equals(p, PackLethalConfig, StringComparison.OrdinalIgnoreCase))
            {
                if (IsLethalConfigPackActive)
                    arr.Add(p);
            }
            else if (IsModpackCompatEnabled)
            {
                arr.Add(p);
            }
        }

        if (arr.Count == 0)
            return "none";
        arr.Sort(StringComparer.OrdinalIgnoreCase);
        return string.Join(",", arr);
    }
}
