using System;
using System.Collections.Generic;
using LethalChinese.Config;

namespace LethalChinese.Localization;

/// <summary>
/// Tracks which modular third-party mod localization packs, JSON/CFG scopes, external
/// addon/custom requirements, and dynamic translators should be active in the current session.
/// By default (EnableModpackCompat = false), only vanilla + common base-mod files load;
/// inactive modpack/per-mod files are never even opened from disk.
/// </summary>
internal static class ModLocaleRegistry
{
    public const string PackModpackCommon = "modpack-common";
    public const string PackLgu = "lgu";
    public const string PackBcm = "bcm";
    public const string PackEmergencyDice = "emergency-dice";
    public const string PackLethalConfig = "lethal-config";
    public const string PackLethalConfigModpack = "lethal-config-modpack";
    public const string PackTooManyEmotes = "toomanyemotes";
    public const string PackHuntdown = "huntdown";
    public const string PackAssignments = "assignments";
    public const string PackLocker = "locker";
    public const string PackFootball = "football";
    public const string PackWeatherMod = "weather-mod";
    public const string PackWesley = "wesley";
    public const string PackLll = "lll";

    internal sealed class ModPackDescriptor
    {
        public readonly string PackId;
        public readonly string[] RelativeFileNames;
        public readonly bool RequiresModpackCompat;
        public readonly bool RequiresLethalConfig;
        public readonly string[] PluginGuids;
        public readonly string[] AssemblyHints;

        public ModPackDescriptor(
            string packId,
            string[] relativeFileNames,
            bool requiresModpackCompat,
            string[] pluginGuids,
            string[] assemblyHints,
            bool requiresLethalConfig = false)
        {
            PackId = packId;
            RelativeFileNames = relativeFileNames;
            RequiresModpackCompat = requiresModpackCompat;
            RequiresLethalConfig = requiresLethalConfig;
            PluginGuids = pluginGuids;
            AssemblyHints = assemblyHints;
        }
    }

    // Ordered to preserve exact override precedence across split modular files:
    // modpack-common -> individual feature mods (auto-loaded by exact GUID/Assembly!) -> major overhaul packs -> lethal-config packs.
    internal static readonly ModPackDescriptor[] KnownPacks =
    {
        new(
            PackModpackCommon,
            new[] { "modpack-common.json", "modpack-rules.cfg" },
            requiresModpackCompat: true,
            Array.Empty<string>(),
            Array.Empty<string>()),
        new(
            PackTooManyEmotes,
            new[] { "toomanyemotes.json", "toomanyemotes.cfg" },
            requiresModpackCompat: false,
            new[] { "FlipMods.TooManyEmotes" },
            new[] { "TooManyEmotes" }),
        new(
            PackHuntdown,
            new[] { "huntdown.json" },
            requiresModpackCompat: false,
            new[] { "doggosuki.Huntdown", "Huntdown", "HuntdownAddon" },
            new[] { "Huntdown", "HuntdownAddon" }),
        new(
            PackAssignments,
            new[] { "assignments.json" },
            requiresModpackCompat: false,
            new[] { "FluxTeam.EmployeeAssignmentsRevived", "EmployeeAssignments", "EmployeeAssignmentsRevived" },
            new[] { "EmployeeAssignmentsRevived", "EmployeeAssignments" }),
        new(
            PackLocker,
            new[] { "locker.json" },
            requiresModpackCompat: false,
            new[] { "zealsprince.Locker", "com.zealsprince.locker" },
            new[] { "Locker" }),
        new(
            PackFootball,
            new[] { "football.json" },
            requiresModpackCompat: false,
            new[] { "Kittenji.Football", "com.kittenji.football" },
            new[] { "FootballEntity", "Football" }),
        new(
            PackLgu,
            new[] { "lgu.json" },
            requiresModpackCompat: false,
            new[] { "com.malco.lethalcompany.moreshipupgrades" },
            new[] { "MoreShipUpgrades" }),
        new(
            PackBcm,
            new[] { "bcm.json" },
            requiresModpackCompat: false,
            new[]
            {
                "BrutalCompanyMinus",
                "SoftDiamond.BrutalCompanyMinusExtraReborn",
                "TheSoftDiamond.BrutalCompanyMinusExtraReborn",
                "DrinkableWater.BrutalCompanyMinus"
            },
            new[] { "BrutalCompanyMinus", "BrutalCompanyMinusExtraReborn", "BrutalCompanyMinusExtra" }),
        new(
            PackEmergencyDice,
            new[] { "emergency-dice.json" },
            requiresModpackCompat: false,
            new[] { "Theronguard.EmergencyDice", "slayer6409.EmergencyDice", "EmergencyDiceUpdated", "MysteryDice", "EmergencyDice" },
            new[] { "MysteryDice", "EmergencyDice", "EmergencyDiceUpdated" }),
        new(
            PackWesley,
            new[] { "wesley.json", "wesley.cfg" },
            requiresModpackCompat: false,
            new[]
            {
                "JacobG5.WesleyMoons",
                "JacobG5.WesleyMoonScripts",
                "MagicWesley.WesleysInteriorTools",
                "MW.MagicWesleyInteriors",
                "Yorimor.CustomStoryLogs",
                "JacobG5.JLL",
                "WesleyEnemyVariants"
            },
            new[]
            {
                "WesleyMoons",
                "WesleyMoonScripts",
                "WesleysInteriorTools",
                "WesleysInteriorShenanigans",
                "DilapidatedManor",
                "WesleysWeatherStuff",
                "Yorimor.CustomStoryLogs",
                "JLL",
                "WesleyEnemyVariants"
            }),
        new(
            PackLll,
            Array.Empty<string>(),
            requiresModpackCompat: false,
            new[] { "imabatby.lethallevelloader", "JacobG5.JLL" },
            new[] { "LethalLevelLoader", "JLL" }),
        new(
            PackLethalConfig,
            new[] { "lethal-config-common.json" },
            requiresModpackCompat: false,
            new[] { "ainavt.lc.lethalconfig" },
            new[] { "LethalConfig" },
            requiresLethalConfig: true),
        new(
            PackLethalConfigModpack,
            new[] { "lethal-config-extended.json" },
            requiresModpackCompat: true,
            Array.Empty<string>(),
            Array.Empty<string>(),
            requiresLethalConfig: true),
        new(
            PackWeatherMod,
            Array.Empty<string>(),
            requiresModpackCompat: false,
            new[] { "mrov.WeatherRegistry", "mrov.WeatherTweaks", "WeatherTweaks", "voxx.LethalElementsPlugin" },
            new[] { "WeatherRegistry", "WeatherTweaks", "LethalElementsPlugin" })
    };

    private static bool _configured;
    private static bool _allEnabled = true; // Default true for offline smoke tests / pre-detection fallback
    private static readonly HashSet<string> ActivePacks = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> LoadedGuids = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> LoadedAssemblies = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsModpackCompatEnabled =>
        LethalChineseConfig.EnableModpackCompat == null || LethalChineseConfig.EnableModpackCompat.Value;

    public static bool IsLethalConfigPackActive =>
        (_allEnabled || ActivePacks.Contains(PackLethalConfig)) &&
        LethalChineseConfig.IsLethalConfigTranslationEnabled;

    // Exact-GUID single-mod packs auto-activate whenever the target mod is installed (zero cost when absent).
    public static bool IsLguActive => _allEnabled || ActivePacks.Contains(PackLgu);
    public static bool IsBcmActive => _allEnabled || ActivePacks.Contains(PackBcm);
    public static bool IsEmergencyDiceActive => _allEnabled || ActivePacks.Contains(PackEmergencyDice);
    public static bool IsLethalConfigActive => IsLethalConfigPackActive;
    public static bool IsTooManyEmotesActive => _allEnabled || ActivePacks.Contains(PackTooManyEmotes);
    public static bool IsHuntdownOrAssignmentsActive =>
        _allEnabled || ActivePacks.Contains(PackHuntdown) || ActivePacks.Contains(PackAssignments);
    public static bool IsWeatherModActive => _allEnabled || ActivePacks.Contains(PackWeatherMod);
    public static bool IsWesleyActive => _allEnabled || ActivePacks.Contains(PackWesley);
    public static bool IsLllOrWesleyActive => _allEnabled || ActivePacks.Contains(PackLll) || ActivePacks.Contains(PackWesley);
    public static bool IsConfigured => _configured;

    public static bool IsPackActive(string packId)
    {
        if (string.Equals(packId, PackLethalConfig, StringComparison.OrdinalIgnoreCase))
            return IsLethalConfigPackActive;
        if (string.Equals(packId, PackLethalConfigModpack, StringComparison.OrdinalIgnoreCase))
            return IsModpackCompatEnabled && IsLethalConfigPackActive;
        if (string.Equals(packId, PackModpackCommon, StringComparison.OrdinalIgnoreCase))
            return IsModpackCompatEnabled;
        return _allEnabled || ActivePacks.Contains(packId);
    }

    /// <summary>
    /// Checks whether a third-party mod (by BepInEx plugin GUID, assembly name, or known pack ID)
    /// is loaded in the current runtime.
    /// </summary>
    public static bool IsModLoaded(string guidOrAssemblyOrPack)
    {
        if (string.IsNullOrWhiteSpace(guidOrAssemblyOrPack))
            return true;

        string id = guidOrAssemblyOrPack.Trim();
        if (_allEnabled && !_configured)
            return true;

        return LoadedGuids.Contains(id) ||
               LoadedAssemblies.Contains(id) ||
               ActivePacks.Contains(id);
    }

    /// <summary>
    /// Evaluates declarative requirements for an external custom or plugin addon locale pack.
    /// </summary>
    public static bool AreRequirementsMet(
        IReadOnlyList<string>? requiresAll,
        IReadOnlyList<string>? requiresAny,
        bool requiresModpackCompat,
        bool requiresLethalConfig,
        out string? skipReason)
    {
        if (requiresModpackCompat && !IsModpackCompatEnabled)
        {
            skipReason = "EnableModpackCompat 未开启";
            return false;
        }

        if (requiresLethalConfig && !IsLethalConfigPackActive)
        {
            skipReason = "未安装 LethalConfig 或未启用配置界面汉化";
            return false;
        }

        if (requiresAll != null && requiresAll.Count > 0)
        {
            for (int i = 0; i < requiresAll.Count; i++)
            {
                string req = requiresAll[i];
                if (!string.IsNullOrWhiteSpace(req) && !IsModLoaded(req))
                {
                    skipReason = $"未检测到目标模组：{req.Trim()}";
                    return false;
                }
            }
        }

        if (requiresAny != null && requiresAny.Count > 0)
        {
            bool anyFound = false;
            for (int i = 0; i < requiresAny.Count; i++)
            {
                string req = requiresAny[i];
                if (!string.IsNullOrWhiteSpace(req) && IsModLoaded(req))
                {
                    anyFound = true;
                    break;
                }
            }

            if (!anyFound)
            {
                skipReason = $"未检测到任一目标模组：{string.Join(", ", requiresAny)}";
                return false;
            }
        }

        skipReason = null;
        return true;
    }

    /// <summary>
    /// Evaluates whether a scoped block inside a locale JSON or CFG file should be loaded.
    /// Supported scopes:
    ///   - "" / "pure"                     : always active (vanilla + common base mods)
    ///   - "pure-config"                   : active when LethalConfig translation is active
    ///   - "modpack"                       : active when EnableModpackCompat is enabled
    ///   - "modpack-config"                : active when EnableModpackCompat and LethalConfig translation are active
    ///   - "mod:&lt;packIdOrGuid&gt;"           : active when the target mod is detected (auto-activates regardless of EnableModpackCompat)
    ///   - "mod-config:&lt;packIdOrGuid&gt;"    : active when LethalConfig translation and target mod are active
    ///   - "@requires:&lt;guid1,guid2&gt;"        : active when ANY listed GUID/assembly is detected (ignores EnableModpackCompat)
    ///   - "@scope:&lt;scopeName&gt;"             : alias evaluating &lt;scopeName&gt;
    /// </summary>
    public static bool IsScopeActive(string? scope)
    {
        if (string.IsNullOrEmpty(scope) || string.Equals(scope, "pure", StringComparison.OrdinalIgnoreCase))
            return true;

        string s = scope!.Trim();
        if (s.StartsWith("@scope:", StringComparison.OrdinalIgnoreCase))
            s = s.Substring(7).Trim();

        if (s.StartsWith("@requires:", StringComparison.OrdinalIgnoreCase))
        {
            string raw = s.Substring(10);
            var parts = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return true;
            for (int i = 0; i < parts.Length; i++)
            {
                if (IsModLoaded(parts[i]))
                    return true;
            }
            return false;
        }

        if (string.Equals(s, "pure", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s, "base", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s, "common", StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(s, "pure-config", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s, "common-config", StringComparison.OrdinalIgnoreCase))
            return IsLethalConfigPackActive;

        if (string.Equals(s, "modpack", StringComparison.OrdinalIgnoreCase))
            return IsModpackCompatEnabled;

        if (string.Equals(s, "modpack-config", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s, "extended-config", StringComparison.OrdinalIgnoreCase))
            return IsModpackCompatEnabled && IsLethalConfigPackActive;

        if (s.StartsWith("mod:", StringComparison.OrdinalIgnoreCase))
        {
            string id = s.Substring(4).Trim();
            return _allEnabled || ActivePacks.Contains(id) || IsModLoaded(id);
        }

        if (s.StartsWith("mod-config:", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsLethalConfigPackActive)
                return false;
            string id = s.Substring(11).Trim();
            return _allEnabled || ActivePacks.Contains(id) || IsModLoaded(id);
        }

        // Plain human-readable JSON category groups (e.g. "EmoteWheel", "Gameplay_And_HUD",
        // "Section_Headers") are organizational headings, NOT modpack-gated scopes.
        return true;
    }

    /// <summary>
    /// Configures active packs and loaded plugin/assembly sets from the host runtime.
    /// Returns true if the effective active pack or loaded plugin set changed.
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
            if (pack.PluginGuids.Length == 0 && pack.AssemblyHints.Length == 0)
                continue;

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

        bool changed = !_configured || _allEnabled ||
                       !EffectivePacksEqual(ActivePacks, nextPacks) ||
                       !LoadedGuids.SetEquals(guidSet) ||
                       !LoadedAssemblies.SetEquals(asmSet);

        ActivePacks.Clear();
        foreach (var p in nextPacks)
            ActivePacks.Add(p);

        LoadedGuids.Clear();
        foreach (var g in guidSet)
            LoadedGuids.Add(g);

        LoadedAssemblies.Clear();
        foreach (var a in asmSet)
            LoadedAssemblies.Add(a);

        _allEnabled = false;
        _configured = true;
        return changed;
    }

    private static bool EffectivePacksEqual(HashSet<string> prev, HashSet<string> next)
    {
        return prev.SetEquals(next);
    }

    /// <summary>
    /// Explicitly activates a specific subset of packs (for unit tests and diagnostics).
    /// </summary>
    public static void SetActivePacksForTesting(params string[] packIds)
    {
        ActivePacks.Clear();
        LoadedGuids.Clear();
        LoadedAssemblies.Clear();
        for (int i = 0; i < packIds.Length; i++)
        {
            if (!string.IsNullOrEmpty(packIds[i]))
                ActivePacks.Add(packIds[i]);
        }
        _allEnabled = false;
        _configured = true;
    }

    /// <summary>
    /// Enables all packs (default offline test behavior).
    /// </summary>
    public static void EnableAllPacks()
    {
        ActivePacks.Clear();
        LoadedGuids.Clear();
        LoadedAssemblies.Clear();
        _allEnabled = true;
        _configured = false;
    }

    public static string DescribeActivePacks()
    {
        if (_allEnabled)
            return IsModpackCompatEnabled ? "all" : "all-exact";

        var arr = new List<string>(ActivePacks.Count);
        foreach (var p in ActivePacks)
        {
            if (string.Equals(p, PackLethalConfig, StringComparison.OrdinalIgnoreCase))
            {
                if (IsLethalConfigPackActive)
                    arr.Add(p);
            }
            else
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
