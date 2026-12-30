using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using LethalChinese.Config;
using TMPro;
using UnityEngine;

namespace LethalChinese.Localization;

internal static class LocalizationEngine
{
    private static string _pluginRoot = string.Empty;
    private static string _customLocalesDir = string.Empty;
    private static IReadOnlyList<string> _pluginAddonDirs = Array.Empty<string>();
    private static CustomLocaleLoadSummary _lastCustomSummary = new();

    private static string? _loadedVariant;
    internal static bool CountCache = false;
    internal static long Hits, Misses;
    private const int ResultCacheGenCapacity = 4096;
    private const int MaxMultilineCacheLength = 4096;
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(25);

    // 0.2.0 Single-map exact lookup: _ciMap holds all keys case-insensitively (halving RAM),
    // while _caseOverrides holds ONLY genuine case-sensitive value conflicts (e.g. "QUIT" vs "Quit").
    private static Dictionary<string, string> _ciMap = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, string> _caseOverrides = new(StringComparer.Ordinal);
    private static Dictionary<string, string> _actions = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, string> _customMoons = new(StringComparer.OrdinalIgnoreCase);
    private static RegexRouter _customRegexRouter = new();
    private static List<(Regex Pattern, string Replacement)> _customMultilineRegexRules = new();
    private static RegexRouter _regexRouter = new();
    private static List<(Regex Pattern, string Replacement)> _multilineRegexRules = new();
    private static readonly TwoGenCache<string, string> _resultCache = new(ResultCacheGenCapacity, StringComparer.Ordinal);
    private static readonly HashSet<int> _disabledCustomMultilineRegexes = new();
    private static readonly HashSet<int> _disabledMultilineRegexes = new();
    private static readonly ConditionalWeakTable<TMP_Text, OriginalTextRecord> OriginalTextMap = new();
    private static readonly ConditionalWeakTable<object, OriginalTextRecord> OriginalDropdownOptionMap = new();
    private static int _customEntryCount;
    private static int _reloadVersion;

    private sealed class OriginalTextRecord
    {
        public string Original = string.Empty;
        public string LastTranslated = string.Empty;
    }

    public static int ReloadVersion => _reloadVersion;
    public static event Action? OnReloaded;
    internal static Func<TMP_Text, bool>? IsTextProtectedCallback { get; set; }
    internal static Func<TMP_Text, string, string?>? RefreshTmpTextCallback { get; set; }

    private static readonly Dictionary<string, string> MoonChineseNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Gordion"] = "公司大楼",
        ["The Company building"] = "公司大楼",
        ["Experimentation"] = "实验",
        ["Assurance"] = "保障",
        ["Vow"] = "誓言",
        ["Offense"] = "进攻",
        ["March"] = "三月",
        ["Adamance"] = "坚毅",
        ["Rend"] = "撕裂",
        ["Dine"] = "饕餮",
        ["Titan"] = "泰坦",
        ["Artifice"] = "巧匠",
        ["Embrion"] = "胚胎",
        ["Liquidation"] = "清算"
    };

    private static readonly Dictionary<string, string> WesleyMoonChineseNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Galetry"] = "伽莱特里",
        ["Alcatras"] = "阿尔卡特拉斯",
        ["Asteroid-13"] = "13号小行星",
        ["Asteroid13"] = "13号小行星",
        ["Hyve"] = "蜂巢星",
        ["Duckstroid-14"] = "鸭子小行星14",
        ["Duckstroid14"] = "鸭子小行星14",
        ["Atlantica"] = "亚特兰蒂卡",
        ["Berunah"] = "贝鲁纳",
        ["Calist"] = "卡利斯特",
        ["Carnate"] = "卡纳特",
        ["Centrus"] = "森特鲁斯",
        ["Centus"] = "森特鲁斯",
        ["Chasm"] = "深渊裂谷",
        ["Core"] = "熔核",
        ["Cosmocos"] = "科斯莫科斯",
        ["Crowd"] = "拥挤星",
        ["Cubatres"] = "立方三号",
        ["Demetrica"] = "德米特里卡",
        ["Descent"] = "降落星",
        ["Desolation"] = "荒芜之地",
        ["Dormant"] = "休眠星",
        ["Dreck"] = "德雷克",
        ["Dune"] = "沙丘",
        ["Empra"] = "恩普拉",
        ["End"] = "终焉",
        ["Etern"] = "伊特恩",
        ["Extort"] = "勒索星",
        ["Faith"] = "信仰",
        ["Filitrios"] = "菲利特里奥斯",
        ["Fission-C"] = "裂变C",
        ["FissionC"] = "裂变C",
        ["Glace"] = "格拉斯",
        ["Glimmer"] = "微光",
        ["Gloom"] = "幽暗",
        ["Gratar"] = "格拉塔",
        ["Heap"] = "废堆",
        ["Hyx"] = "海克斯",
        ["Infernis"] = "炼狱",
        ["Junic"] = "朱尼克",
        ["Lecaro"] = "莱卡罗",
        ["Motra"] = "莫特拉",
        ["Narcotic"] = "迷醉",
        ["Oldred"] = "老红星",
        ["Polarus"] = "极地星",
        ["Acidir"] = "阿西迪尔",
        ["Release"] = "释放",
        ["Repress"] = "压抑",
        ["Researcher_6_x1753B"] = "研究员6号",
        ["Researcher6x1753B"] = "研究员6号",
        ["Roart"] = "罗亚特",
        ["Selector"] = "筛选者",
        ["Spine"] = "脊骨",
        ["Thalasso"] = "塔拉索",
        ["Trite"] = "特莱特",
        ["Utril"] = "乌特里尔",
        ["Vindict"] = "温迪克特",
        ["Xenphir"] = "泽菲尔"
    };

    private static readonly HashSet<string> AmbiguousWordMoonNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "End", "Core", "Faith", "Dune", "Heap", "Spine", "Crowd", "Gloom", "Chasm", "Release", "Descent", "Selector", "Dormant", "Extort", "Repress", "Glimmer"
    };

    private static readonly Regex MoonLineRegex = new(
        @"^(\s*\*?\s*)(-?\d+(?:-\d+)?[\s\-]+)?([A-Za-z][A-Za-z0-9_\-]*)(.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static bool TryLookupMoonChineseName(string englishMoonName, out string chineseName)
        => TryLookupMoonChineseName(englishMoonName, out chineseName, out _);

    internal static bool TryLookupMoonChineseName(string englishMoonName, out string chineseName, out bool alreadyVariantMaterialized)
    {
        alreadyVariantMaterialized = false;
        if (string.IsNullOrWhiteSpace(englishMoonName))
        {
            chineseName = string.Empty;
            return false;
        }

        string key = englishMoonName.Trim();
        if (_customMoons.TryGetValue(key, out chineseName!))
        {
            alreadyVariantMaterialized = true;
            return true;
        }

        if (MoonChineseNames.TryGetValue(key, out chineseName!))
            return true;

        if (ModLocaleRegistry.IsWesleyActive && WesleyMoonChineseNames.TryGetValue(key, out chineseName!))
            return true;

        chineseName = string.Empty;
        return false;
    }

    public static int ExactCount => _ciMap.Count + _caseOverrides.Count;
    public static int CaseOverrideCount => _caseOverrides.Count;
    public static int RegexCount => _regexRouter.TotalRules + _customRegexRouter.TotalRules;
    public static int IndexedRegexCount => _regexRouter.IndexedRules + _customRegexRouter.IndexedRules;
    public static int CustomEntryCount => _customEntryCount;
    public static string CustomLocalesDir => _customLocalesDir;
    public static CustomLocaleLoadSummary LastCustomSummary => _lastCustomSummary;

    internal static bool TryTranslateCustomRegex(string input, out string translated)
        => _customRegexRouter.TryTranslate(input, out translated);

    internal static void RememberOriginalText(TMP_Text? text, string original, string translated)
    {
        if (text == null || string.IsNullOrEmpty(original) || string.Equals(original, translated, StringComparison.Ordinal))
            return;

        if (OriginalTextMap.TryGetValue(text, out var rec))
        {
            rec.Original = original;
            rec.LastTranslated = translated;
        }
        else
        {
            OriginalTextMap.Add(text, new OriginalTextRecord { Original = original, LastTranslated = translated });
        }
    }

    internal static void UpdateLastTranslated(TMP_Text? text, string finalTranslated)
    {
        if (text == null || string.IsNullOrEmpty(finalTranslated))
            return;

        if (OriginalTextMap.TryGetValue(text, out var rec))
            rec.LastTranslated = finalTranslated;
    }

    public static void Initialize(string pluginRoot, string? customLocalesDir = null, IReadOnlyList<string>? pluginAddonDirs = null)
    {
        _pluginRoot = pluginRoot;
        _customLocalesDir = customLocalesDir ?? string.Empty;
        _pluginAddonDirs = pluginAddonDirs ?? Array.Empty<string>();
        Reload();
        LethalChineseConfig.OnLanguageChanged += OnLanguageChanged;
    }

    public static void SetCustomLocalesDir(string? customLocalesDir)
    {
        _customLocalesDir = customLocalesDir ?? string.Empty;
    }

    public static void SetPluginAddonDirs(IReadOnlyList<string>? pluginAddonDirs)
    {
        _pluginAddonDirs = pluginAddonDirs ?? Array.Empty<string>();
    }

    private static void OnLanguageChanged()
    {
        // Moon-name style shares this event but does not change the locale files.
        if (_loadedVariant != VariantFolder)
            Reload();
        else
            _resultCache.Clear();
        RefreshAllSceneTexts();
    }

    private static string VariantFolder => LethalChineseConfig.IsTraditional ? "zh-TW" : "zh-CN";

    /// <summary>
    /// Reloads all locale dictionaries (single master zh-CN + optional on-demand mods/ packs +
    /// zh-TW delta overlays when Traditional + optional plugin addon &amp; user custom overlays), then clears caches.
    /// </summary>
    public static void Reload(bool writeDiagnosticReport = false)
    {
        var exactStaging = new Dictionary<string, string>(8192, StringComparer.Ordinal);
        var actions = new Dictionary<string, string>(256, StringComparer.OrdinalIgnoreCase);
        var customMoons = new Dictionary<string, string>(16, StringComparer.OrdinalIgnoreCase);
        var lineRegexes = new List<(string Pattern, string Replacement)>(128);
        var multilineRegexes = new List<(Regex, string)>(32);
        var customLineRegexes = new List<(string Pattern, string Replacement)>(16);
        var customMultilineRegexes = new List<(Regex, string)>(8);

        bool traditional = LethalChineseConfig.IsTraditional;
        string localesRoot = Path.Combine(_pluginRoot, "assets", "locales");
        string masterDir = Path.Combine(localesRoot, "zh-CN");
        string twDir = Path.Combine(localesRoot, "zh-TW");

        // 1. Load master zh-CN base files
        LoadDirectoryInto(masterDir, exactStaging, actions, lineRegexes, multilineRegexes);

        // 2. Load on-demand modular third-party mod packs from zh-CN/mods/
        string modsDir = Path.Combine(masterDir, "mods");
        int loadedModPacks = 0;
        if (Directory.Exists(modsDir))
        {
            for (int i = 0; i < ModLocaleRegistry.KnownPacks.Length; i++)
            {
                var pack = ModLocaleRegistry.KnownPacks[i];
                if (pack.RelativeFileNames == null || pack.RelativeFileNames.Length == 0)
                    continue;
                if (!ModLocaleRegistry.IsPackActive(pack.PackId))
                    continue;

                bool loadedAnyFile = false;
                for (int f = 0; f < pack.RelativeFileNames.Length; f++)
                {
                    string packPath = Path.Combine(modsDir, pack.RelativeFileNames[f]);
                    if (!File.Exists(packPath))
                        continue;

                    if (packPath.EndsWith(".cfg", StringComparison.OrdinalIgnoreCase))
                        LoadCfgFile(packPath, exactStaging, lineRegexes, multilineRegexes, overrideRegexByPattern: false, honorScopes: false);
                    else
                        LoadSimpleJsonDictionary(packPath, exactStaging, honorScopes: false, actionsTarget: actions);

                    loadedAnyFile = true;
                }

                if (loadedAnyFile)
                    loadedModPacks++;
            }
        }

        // 3. In Traditional Chinese mode: convert master entries once at load time (zero hot-path cost)
        //    then apply curated zh-TW delta overrides ONLY for keys/rules currently loaded so
        //    unloaded modpack packs never leak back into Traditional Chinese mode.
        if (traditional)
        {
            ConvertDictionaryValuesToTraditional(exactStaging);
            ConvertDictionaryValuesToTraditional(actions);

            for (int i = 0; i < lineRegexes.Count; i++)
            {
                var (pat, rep) = lineRegexes[i];
                lineRegexes[i] = (pat, ChineseVariantConverter.ToTraditional(rep));
            }
            for (int i = 0; i < multilineRegexes.Count; i++)
            {
                var (rx, rep) = multilineRegexes[i];
                multilineRegexes[i] = (rx, ChineseVariantConverter.ToTraditional(rep));
            }

            if (Directory.Exists(twDir))
            {
                // Delta overlays in zh-TW/ (overrides.json, control-actions.json, regex-overrides.cfg)
                LoadDirectoryInto(twDir, exactStaging, actions, lineRegexes, multilineRegexes,
                    overrideRegexByPattern: true, onlyExistingKeys: true);
            }
        }

        // 4. Optional plugin addon packs (BepInEx/plugins/**/LethalChinese/locales/) &
        //    user custom overrides (BepInEx/config/LethalChinese/custom/)
        var customSummary = CustomLocaleLoader.LoadExternalPacks(
            _pluginAddonDirs,
            _customLocalesDir,
            traditional,
            exactStaging,
            actions,
            customMoons,
            customLineRegexes,
            customMultilineRegexes,
            RegexTimeout,
            IsKnownSlowRegexPattern,
            UpsertLineRegex,
            UpsertMultilineRegex,
            writeReport: writeDiagnosticReport);
        _lastCustomSummary = customSummary;
        int customLoaded = customSummary.TotalEntries;

        if (customSummary.ErrorFiles > 0 || customSummary.ErrorIssueCount > 0)
        {
            for (int i = 0; i < customSummary.Issues.Count; i++)
            {
                var iss = customSummary.Issues[i];
                if (iss.IsError)
                    Plugin.Log.LogWarning($"[Locale] Custom error {iss.File}:{iss.Line}:{iss.Column} - {iss.Message}");
            }
        }

        // 5. Compact into single case-insensitive primary map + tiny case-conflict override map
        var ciMap = new Dictionary<string, string>(exactStaging.Count, StringComparer.OrdinalIgnoreCase);
        var caseOverrides = new Dictionary<string, string>(8, StringComparer.Ordinal);
        var firstKeyByCi = new Dictionary<string, string>(exactStaging.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var kv in exactStaging)
        {
            if (!ciMap.TryGetValue(kv.Key, out var existingVal))
            {
                ciMap[kv.Key] = kv.Value;
                firstKeyByCi[kv.Key] = kv.Key;
            }
            else if (!string.Equals(existingVal, kv.Value, StringComparison.Ordinal))
            {
                // Real case-sensitive difference (e.g. "QUIT" vs "Quit"): preserve BOTH exact spellings in tiny override map.
                caseOverrides[firstKeyByCi[kv.Key]] = existingVal;
                caseOverrides[kv.Key] = kv.Value;
            }
        }

        // 6. Build fast-gate bucketed regex routers (custom regexes run with higher priority than built-in rules)
        var customRouter = new RegexRouter();
        for (int i = 0; i < customLineRegexes.Count; i++)
            customRouter.Add(customLineRegexes[i].Pattern, customLineRegexes[i].Replacement, RegexTimeout);

        var router = new RegexRouter();
        for (int i = 0; i < lineRegexes.Count; i++)
            router.Add(lineRegexes[i].Pattern, lineRegexes[i].Replacement, RegexTimeout);

        _loadedVariant = VariantFolder;
        _ciMap = ciMap;
        _caseOverrides = caseOverrides;
        _actions = actions;
        _customMoons = customMoons;
        _customRegexRouter = customRouter;
        _customMultilineRegexRules = customMultilineRegexes;
        _regexRouter = router;
        _multilineRegexRules = multilineRegexes;
        _customEntryCount = customLoaded;
        _reloadVersion++;
        _resultCache.Clear();
        _disabledCustomMultilineRegexes.Clear();
        _disabledMultilineRegexes.Clear();

        try { OnReloaded?.Invoke(); } catch { }

        Plugin.Log.LogInfo(
            $"[Locale] Loaded {_loadedVariant}: {ExactCount} exact ({caseOverrides.Count} case-specific), " +
            $"{RegexCount} line regex ({IndexedRegexCount} indexed), {multilineRegexes.Count + customMultilineRegexes.Count} multiline regex, " +
            $"{actions.Count} actions, modpack={(ModLocaleRegistry.IsModpackCompatEnabled ? "on" : "off")}, " +
            $"packs={ModLocaleRegistry.DescribeActivePacks()} ({loadedModPacks}), custom={customLoaded}.");
    }

    /// <summary>
    /// Reloads locale files (including user custom overlays &amp; plugin addons) and refreshes all active scene UI texts.
    /// </summary>
    public static int ReloadWithCustomAndRefresh(bool writeDiagnosticReport = false)
    {
        Reload(writeDiagnosticReport);
        RefreshAllSceneTexts();
        return _customEntryCount;
    }

    private static void LoadDirectoryInto(
        string dir,
        Dictionary<string, string> exact,
        Dictionary<string, string> actions,
        List<(string Pattern, string Replacement)> lineRegexes,
        List<(Regex, string)> multilineRegexes,
        bool overrideRegexByPattern = false,
        bool onlyExistingKeys = false)
    {
        if (!Directory.Exists(dir))
            return;

        var jsonFiles = Directory.GetFiles(dir, "*.json");
        Array.Sort(jsonFiles, StringComparer.OrdinalIgnoreCase);
        foreach (var jf in jsonFiles)
        {
            if (Path.GetFileName(jf).Equals("control-actions.json", StringComparison.OrdinalIgnoreCase))
                LoadSimpleJsonDictionary(jf, actions, honorScopes: !onlyExistingKeys, onlyExistingKeys: onlyExistingKeys);
            else
                LoadSimpleJsonDictionary(jf, exact, honorScopes: !onlyExistingKeys, onlyExistingKeys: onlyExistingKeys);
        }

        var cfgFiles = Directory.GetFiles(dir, "*.cfg");
        Array.Sort(cfgFiles, StringComparer.OrdinalIgnoreCase);
        foreach (var cfg in cfgFiles)
            LoadCfgFile(cfg, exact, lineRegexes, multilineRegexes, overrideRegexByPattern,
                honorScopes: !onlyExistingKeys, onlyExistingKeys: onlyExistingKeys);
    }

    private static void ConvertDictionaryValuesToTraditional(Dictionary<string, string> dict)
    {
        if (dict.Count == 0)
            return;

        var keys = new List<string>(dict.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            string k = keys[i];
            dict[k] = ChineseVariantConverter.ToTraditional(dict[k]);
        }
    }

    internal static bool TryLookupAction(string action, out string value)
        => _actions.TryGetValue(action, out value!);

    public static bool TryLookupExact(string key, out string value)
    {
        if (_caseOverrides.Count > 0 && _caseOverrides.TryGetValue(key, out value!))
            return true;
        if (_ciMap.TryGetValue(key, out value!))
            return true;
        value = string.Empty;
        return false;
    }

    public static bool TryTranslateFastExact(string key, out string translated)
    {
        if (!string.IsNullOrEmpty(key) &&
            TryLookupExact(key, out var raw) &&
            !string.IsNullOrEmpty(raw))
        {
            // Entries are already materialized in the active variant at Reload() time — zero hot-path conversion cost.
            translated = raw;
            return !string.Equals(translated, key, StringComparison.Ordinal);
        }

        translated = key;
        return false;
    }

    public static bool ContainsAsciiLetter(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        for (int i = 0; i < text!.Length; i++)
        {
            char c = text[i];
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                return true;
        }
        return false;
    }

    public static string Translate(string? input)
    {
        if (string.IsNullOrEmpty(input) || !ContainsAsciiLetter(input))
            return input ?? string.Empty;

        string raw = input!;

        // 0. O(1) two-generation cache (hot entries never evicted by cliff clears)
        if (_resultCache.TryGetValue(raw, out var cached))
        {
            if (CountCache) System.Threading.Interlocked.Increment(ref Hits);
            return cached;
        }
        if (CountCache) System.Threading.Interlocked.Increment(ref Misses);

        string computed = TranslateUncached(raw);
        _resultCache.Set(raw, computed);
        return computed;
    }

    public static bool TryTranslateWholeBlock(string raw, out string translated)
    {
        translated = raw;
        if (string.IsNullOrEmpty(raw) || !ContainsAsciiLetter(raw))
            return false;

        string normalized = NormalizeLineEndings(raw);
        string trimmed = normalized.Trim();
        if (trimmed.Length == 0)
            return false;

        if (TryLookupExact(trimmed, out var hit))
        {
            translated = PreserveOuterWhitespace(normalized, trimmed, hit);
            return !string.Equals(translated, raw, StringComparison.Ordinal);
        }

        return false;
    }

    private static string NormalizeLineEndings(string s)
    {
        if (s.IndexOf('\r') < 0)
            return s;
        return s.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    private static string TranslateUncached(string raw)
    {
        // Normalize CRLF / lone CR -> LF for consistent multiline dictionary lookups
        string normalized = NormalizeLineEndings(raw);

        // 1. Direct exact lookup (already materialized in active variant)
        if (TryLookupExact(normalized, out var direct))
            return direct;

        // 2. Preserve leading/trailing whitespace
        string trimmed = normalized.Trim();
        if (trimmed.Length == 0)
            return raw;

        if (TryLookupExact(trimmed, out var exactTrimmed))
            return PreserveOuterWhitespace(normalized, trimmed, exactTrimmed);

        // 2b. Preserve common menu prefix "> " (e.g. "> Host", "> Join a crew", "> Settings")
        if (trimmed.StartsWith("> ", StringComparison.Ordinal) && trimmed.Length > 2)
        {
            string body = trimmed.Substring(2).Trim();
            string translatedBody = TranslateCore(body);
            if (!string.Equals(translatedBody, body, StringComparison.Ordinal))
                return PreserveOuterWhitespace(raw, trimmed, "> " + translatedBody);
        }

        // 2c. On-demand BrutalCompanyMinus / BrutalCompanyMinusExtraReborn <br>-delimited event panel blocks
        if (ModLocaleRegistry.IsBcmActive && BrutalCompanyTranslator.TryTranslateBrutalBlock(normalized, out var brutalBlock))
            return brutalBlock;

        // 3. Preserve outer TMP rich-text tags — including leading-only tags like `<color="green">Target on ship`
        if (trimmed.Length > 3 && trimmed[0] == '<')
        {
            if (TrySplitOuterTags(trimmed, out var openTags, out var inner, out var closeTags))
            {
                string translatedInner = TranslateCore(inner);
                if (!string.Equals(translatedInner, inner, StringComparison.Ordinal))
                    return PreserveOuterWhitespace(raw, trimmed, openTags + translatedInner + closeTags);
            }
        }

        // 4. Multi-line translation (custom multiline regexes first, then specialized dynamic blocks, then built-in sr:, then line-by-line)
        if (trimmed.IndexOf('\n') >= 0)
        {
            for (int i = 0; i < _customMultilineRegexRules.Count; i++)
            {
                if (_disabledCustomMultilineRegexes.Contains(i))
                    continue;

                var (pattern, replacement) = _customMultilineRegexRules[i];
                try
                {
                    var m = pattern.Match(trimmed);
                    if (m.Success)
                    {
                        string replaced = m.Index == 0 && m.Length == trimmed.Length
                            ? m.Result(replacement)
                            : pattern.Replace(trimmed, replacement);
                        return PreserveOuterWhitespace(raw, trimmed, replaced);
                    }
                }
                catch (RegexMatchTimeoutException)
                {
                    _disabledCustomMultilineRegexes.Add(i);
                }
            }

            if (DynamicTranslator.TryTranslateAirFilterWarning(trimmed, out var airFilterTranslated))
                return PreserveOuterWhitespace(raw, trimmed, airFilterTranslated);

            if (DynamicTranslator.IsPlanetInfoBlock(trimmed))
                return PreserveOuterWhitespace(raw, trimmed, DynamicTranslator.TranslatePlanetInfo(trimmed));

            if (DynamicTranslator.TryTranslatePlayerNotes(trimmed, out var notesTranslated))
                return PreserveOuterWhitespace(raw, trimmed, notesTranslated);

            for (int i = 0; i < _multilineRegexRules.Count; i++)
            {
                if (_disabledMultilineRegexes.Contains(i))
                    continue;

                var (pattern, replacement) = _multilineRegexRules[i];
                try
                {
                    var m = pattern.Match(trimmed);
                    if (m.Success)
                    {
                        string replaced = m.Index == 0 && m.Length == trimmed.Length
                            ? m.Result(replacement)
                            : pattern.Replace(trimmed, replacement);
                        return PreserveOuterWhitespace(raw, trimmed, replaced);
                    }
                }
                catch (RegexMatchTimeoutException)
                {
                    _disabledMultilineRegexes.Add(i);
                }
            }

            return TranslateMultiline(raw);
        }

        string core = TranslateCore(trimmed);
        return string.Equals(core, trimmed, StringComparison.Ordinal)
            ? raw
            : PreserveOuterWhitespace(raw, trimmed, core);
    }

    public static string TranslateMultiline(string raw)
    {
        if (string.IsNullOrEmpty(raw) || !ContainsAsciiLetter(raw))
            return raw;

        bool canCacheBlock = raw.Length <= MaxMultilineCacheLength;
        if (canCacheBlock && _resultCache.TryGetValue(raw, out var cachedBlock))
        {
            if (CountCache) System.Threading.Interlocked.Increment(ref Hits);
            return cachedBlock;
        }

        // 1. Check whole-block exact match first (crucial for Sigurd logs, Bestiary entries, and multi-paragraph terminal nodes)
        if (TryTranslateWholeBlock(raw, out var wholeTranslated))
        {
            if (canCacheBlock)
                _resultCache.Set(raw, wholeTranslated);
            return wholeTranslated;
        }

        // 2. Fallback: translate line by line while preserving line endings and indentation
        var lines = raw.Split('\n');
        bool changed = false;
        bool tmeActive = ModLocaleRegistry.IsTooManyEmotesActive;
        bool emoteStore = tmeActive && raw.Contains("[TooManyEmotes]") && (raw.Contains("\nStore\n") || raw.Contains("\nStore\r\n"));
        bool emoteReceipt = tmeActive && !emoteStore && raw.Contains("\n> [") && EmoteLabels.IsReceipt(raw);

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            bool hasCr = line.EndsWith("\r", StringComparison.Ordinal);
            string clean = hasCr ? line.Substring(0, line.Length - 1) : line;

            if (!ContainsAsciiLetter(clean))
                continue;

            // Never put a store-specific translation into the shared single-line cache.
            string translated = emoteStore || emoteReceipt ? EmoteLabels.StoreLine(clean, emoteReceipt) : clean;
            if (translated == clean) translated = TranslateSingleLine(clean);
            if (!string.Equals(translated, clean, StringComparison.Ordinal))
            {
                lines[i] = hasCr ? translated + "\r" : translated;
                changed = true;
            }
        }

        string result = changed ? string.Join("\n", lines) : raw;
        if (canCacheBlock)
            _resultCache.Set(raw, result);
        return result;
    }

    public static string FormatMoonName(string rawMoon)
    {
        if (string.IsNullOrEmpty(rawMoon))
            return rawMoon;

        var match = MoonLineRegex.Match(rawMoon);
        if (!match.Success)
            return rawMoon;

        string prefix = match.Groups[1].Value;
        string number = match.Groups[2].Value;
        string englishName = match.Groups[3].Value;
        string tail = match.Groups[4].Value;

        if (!TryLookupMoonChineseName(englishName, out var cn, out bool alreadyVariantMaterialized))
            return rawMoon;

        string trimmedTail = tail.TrimStart();

        // Guard common English nouns used as Wesley moon names (e.g. "End", "Core", "Faith", "Release"):
        // only treat them as moon headers when accompanied by a moon number prefix, bullet "* ",
        // or standalone/parenthesized weather/status suffix — never hijack prose like "End of run" or "Release button".
        if (AmbiguousWordMoonNames.Contains(englishName) &&
            string.IsNullOrEmpty(number) &&
            prefix.IndexOf('*') < 0 &&
            trimmedTail.Length > 0 &&
            trimmedTail[0] != '(' && trimmedTail[0] != '（' && trimmedTail[0] != '[')
        {
            return rawMoon;
        }

        // Also avoid hijacking normal prose starting with any moon name when followed by plain English words
        if (trimmedTail.Length > 0 &&
            trimmedTail[0] != '(' && trimmedTail[0] != '（' && trimmedTail[0] != '[' &&
            trimmedTail[0] != '/' && trimmedTail[0] != '-' && trimmedTail[0] != ':' &&
            trimmedTail[0] != '<' && !char.IsDigit(trimmedTail[0]) &&
            string.IsNullOrEmpty(number) && prefix.IndexOf('*') < 0)
        {
            return rawMoon;
        }

        if (!alreadyVariantMaterialized)
            cn = ChineseVariantConverter.ApplyVariant(cn);

        // Idempotency guard: never append "(中文)" again if already formatted (e.g. "* Experimentation (实验)")
        if (trimmedTail.StartsWith($"({cn})", StringComparison.Ordinal) ||
            trimmedTail.StartsWith($"（{cn}）", StringComparison.Ordinal) ||
            trimmedTail.StartsWith($"[{cn}]", StringComparison.Ordinal))
        {
            if (!string.IsNullOrEmpty(tail))
                tail = TranslateWeatherInParentheses(tail);
            return $"{prefix}{number}{englishName}{tail}";
        }

        string formattedName = LethalChineseConfig.MoonStyle?.Value == MoonNameStyle.ChineseOnly
            ? $"{prefix}{number}{cn}"
            : $"{prefix}{number}{englishName} ({cn})";

        if (!string.IsNullOrEmpty(tail))
        {
            // Translate trailing weather/status tag e.g. "(Rainy)" -> "(雨天)", "(Forsaken)" -> "(遗弃之地)", "(Locked)" -> "(已锁定)"
            tail = TranslateWeatherInParentheses(tail);
        }

        return formattedName + tail;
    }

    public static string TranslateWeatherInParentheses(string text)
    {
        if (string.IsNullOrEmpty(text) || !ContainsAsciiLetter(text))
            return text;

        return Regex.Replace(text, @"\(([^()]{2,48})\)", m =>
        {
            string inner = m.Groups[1].Value.Trim();
            if (DynamicTranslator.TryTranslateWeatherWord(inner, out var wCn))
                return "(" + wCn + ")";

            if (ModLocaleRegistry.IsModpackCompatEnabled || ModLocaleRegistry.IsWeatherModActive || ModLocaleRegistry.IsLllOrWesleyActive)
            {
                string expr = DynamicTranslator.TranslateWeatherExpression(inner);
                if (!string.Equals(expr, inner, StringComparison.Ordinal))
                    return "(" + expr + ")";

                if (TryLookupExact(inner, out var exactCn) && !string.Equals(exactCn, inner, StringComparison.Ordinal))
                    return "(" + exactCn + ")";
            }

            if (TryLookupExact(inner, out var vanillaCn) &&
                (inner.Equals("Rainy", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("Stormy", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("Foggy", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("Flooded", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("Eclipsed", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("Mild", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("Clear", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("DustClouds", StringComparison.OrdinalIgnoreCase) ||
                 inner.Equals("Dust Clouds", StringComparison.OrdinalIgnoreCase)))
                return "(" + vanillaCn + ")";

            return m.Value;
        });
    }

    private static string TranslateSingleLine(string clean)
    {
        string trimmed = clean.Trim();
        if (trimmed.Length == 0)
            return clean;

        if (_resultCache.TryGetValue(clean, out var cachedLine))
        {
            if (CountCache) System.Threading.Interlocked.Increment(ref Hits);
            return cachedLine;
        }
        if (CountCache) System.Threading.Interlocked.Increment(ref Misses);

        string computed;
        // Moon line check
        string moonFormatted = FormatMoonName(clean);
        if (!string.Equals(moonFormatted, clean, StringComparison.Ordinal))
        {
            computed = moonFormatted;
        }
        else
        {
            string translated = TranslateCore(trimmed);
            computed = string.Equals(translated, trimmed, StringComparison.Ordinal)
                ? clean
                : PreserveOuterWhitespace(clean, trimmed, translated);
        }

        _resultCache.Set(clean, computed);
        return computed;
    }

    internal static string BuildPriorityPrewarmChars(int maxChars = 1600)
    {
        if (maxChars <= 0)
            return string.Empty;

        var seen = new HashSet<char>();
        var sb = new StringBuilder(Math.Min(maxChars, 1600));

        void CollectFrom(string? text)
        {
            if (string.IsNullOrEmpty(text) || sb.Length >= maxChars)
                return;

            for (int i = 0; i < text!.Length && sb.Length < maxChars; i++)
            {
                char c = text[i];
                if (c >= '\u2000' && seen.Add(c))
                    sb.Append(c);
            }
        }

        // Pass 1: highest priority short UI / HUD / Terminal / Store / Moon / Control-tip strings
        foreach (var val in _actions.Values)
        {
            CollectFrom(val);
            if (sb.Length >= maxChars)
                return sb.ToString();
        }

        foreach (var val in _ciMap.Values)
        {
            if (val != null && val.Length <= 48)
            {
                CollectFrom(val);
                if (sb.Length >= maxChars)
                    return sb.ToString();
            }
        }

        // Pass 2: remaining dictionary entries (longer terminal descriptions / lore / mod UI)
        foreach (var val in _ciMap.Values)
        {
            if (val != null && val.Length > 48)
            {
                CollectFrom(val);
                if (sb.Length >= maxChars)
                    return sb.ToString();
            }
        }

        return sb.ToString();
    }

    private static string TranslateCore(string trimmed)
    {
        if (TryLookupExact(trimmed, out var v))
            return v;

        // Trailing colon fallback (e.g. "Server Tag:" -> lookup "Server Tag" + "：")
        if (trimmed.Length > 2 && trimmed[trimmed.Length - 1] == ':')
        {
            string withoutColon = trimmed.Substring(0, trimmed.Length - 1).TrimEnd();
            if (TryLookupExact(withoutColon, out var vColon))
                return vColon + "：";
        }

        // Custom/addon regex rules always take precedence over built-in dynamic/cfg rules
        if (_customRegexRouter.TryTranslate(trimmed, out var customRegexResult))
            return customRegexResult;

        // Dynamic domain translators (on-demand gated for optional big mods)
        if (DynamicTranslator.TryTranslateDynamic(trimmed, out var dynamicResult))
            return dynamicResult;

        if (ModLocaleRegistry.IsLguActive && LategameUpgradesTranslator.TryTranslateDynamicLine(trimmed, out var lguResult))
            return lguResult;

        if (ModLocaleRegistry.IsBcmActive && BrutalCompanyTranslator.TryTranslateDynamicLine(trimmed, out var brutalResult))
            return brutalResult;

        if (ModLocaleRegistry.IsEmergencyDiceActive && EmergencyDiceTranslator.TryTranslateDynamicLine(trimmed, out var edResult))
            return edResult;

        // Fast-gate bucketed line regex router (values already materialized in active variant at Reload() time)
        if (_regexRouter.TryTranslate(trimmed, out var regexResult))
            return regexResult;

        // Dynamic "Key: Value" fallback (e.g. "Weather: Stormy", "POPULATION: Abandoned", "Orbiting: 41 Experimentation")
        int colonIdx = trimmed.IndexOf(':');
        if (colonIdx > 1 && colonIdx < trimmed.Length - 1)
        {
            string left = trimmed.Substring(0, colonIdx).Trim();
            string right = trimmed.Substring(colonIdx + 1).Trim();
            if (!left.Equals("None", StringComparison.OrdinalIgnoreCase) &&
                TryLookupExact(left, out var leftCn) && !string.IsNullOrEmpty(leftCn))
            {
                string rightTranslated = right;
                if (MoonLineRegex.IsMatch(right))
                    rightTranslated = FormatMoonName(right);
                else if (TryLookupExact(right, out var rv))
                    rightTranslated = rv;

                return leftCn + "：" + rightTranslated;
            }
        }

        return trimmed;
    }

    private static bool TrySplitOuterTags(string input, out string openTags, out string inner, out string closeTags)
    {
        openTags = string.Empty;
        closeTags = string.Empty;
        inner = input;

        int start = 0;
        while (start < input.Length && input[start] == '<')
        {
            int end = input.IndexOf('>', start);
            if (end < 0) break;
            start = end + 1;
        }

        int stop = input.Length;
        while (stop > start && input[stop - 1] == '>')
        {
            int open = input.LastIndexOf('<', stop - 1);
            if (open < start) break;
            stop = open;
        }

        if (start == 0 && stop == input.Length)
            return false;

        openTags = input.Substring(0, start);
        inner = input.Substring(start, stop - start);
        closeTags = input.Substring(stop);
        string innerTrimmed = inner.Trim();
        return innerTrimmed.Length > 0 && ContainsAsciiLetter(innerTrimmed);
    }

    internal static bool IsEditableInputText(TMP_Text text)
    {
        var inputField = text.GetComponentInParent<TMP_InputField>();
        if (inputField == null)
            return false;

        // Allow translating input placeholders (e.g. "Name your file...", "File name..."),
        // while strictly protecting user-typed textComponent content.
        return !ReferenceEquals(inputField.placeholder, text);
    }

    private static string PreserveOuterWhitespace(string raw, string trimmed, string replacement)
    {
        int start = raw.IndexOf(trimmed, StringComparison.Ordinal);
        if (start < 0)
            return replacement;

        int end = start + trimmed.Length;
        return raw.Substring(0, start) + replacement + raw.Substring(end);
    }

    public static void RefreshAllSceneTexts()
    {
        var texts = Resources.FindObjectsOfTypeAll<TMP_Text>();
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null || !t.gameObject.scene.IsValid())
                continue;

            Fonts.FontEngine.EnsureFontAssetHasChineseFallback(t.font);

            if (IsEditableInputText(t))
                continue;

            if (IsTextProtectedCallback != null && IsTextProtectedCallback(t))
                continue;

            var lobbySlot = t.GetComponentInParent<LobbySlot>();
            if (lobbySlot != null &&
                (ReferenceEquals(t, lobbySlot.LobbyName) || ReferenceEquals(t, lobbySlot.playerCount)))
                continue;

            string current = t.text;
            if (string.IsNullOrEmpty(current) || current.Trim().Length <= 1)
                continue;

            // Re-translate already-translated components ONLY when current text still equals our last written translation
            // (so pooled/reused TMP_Texts showing dynamic values like "$130" or "100%" are never clobbered back to stale text).
            if (OriginalTextMap.TryGetValue(t, out var rec) &&
                !string.IsNullOrEmpty(rec.Original) &&
                string.Equals(current, rec.LastTranslated, StringComparison.Ordinal))
            {
                if (RefreshTmpTextCallback != null)
                {
                    string? finalWritten = RefreshTmpTextCallback(t, rec.Original);
                    if (!string.IsNullOrEmpty(finalWritten))
                        rec.LastTranslated = finalWritten!;
                }
                else
                {
                    string updatedFromOrig = Translate(rec.Original);
                    if (!string.Equals(updatedFromOrig, current, StringComparison.Ordinal))
                    {
                        t.text = updatedFromOrig;
                        rec.LastTranslated = updatedFromOrig;
                    }
                }
                continue;
            }

            if (ContainsAsciiLetter(current))
            {
                if (RefreshTmpTextCallback != null)
                {
                    string? finalWritten = RefreshTmpTextCallback(t, current);
                    if (!string.IsNullOrEmpty(finalWritten) && !string.Equals(finalWritten, current, StringComparison.Ordinal))
                        RememberOriginalText(t, current, finalWritten!);
                }
                else
                {
                    var updated = Translate(current);
                    if (!string.Equals(updated, current, StringComparison.Ordinal))
                    {
                        RememberOriginalText(t, current, updated);
                        t.text = updated;
                    }
                }
            }
        }
        TranslateDropdowns();
    }

    public static void TranslateDropdowns(Transform? root = null)
    {
        var tmpDropdowns = root != null
            ? root.GetComponentsInChildren<TMP_Dropdown>(true)
            : Resources.FindObjectsOfTypeAll<TMP_Dropdown>();

        for (int i = 0; i < tmpDropdowns.Length; i++)
        {
            var dd = tmpDropdowns[i];
            if (dd == null || !dd.gameObject.scene.IsValid() || dd.options == null)
                continue;

            bool changed = false;
            for (int j = 0; j < dd.options.Count; j++)
            {
                var opt = dd.options[j];
                if (opt == null || string.IsNullOrEmpty(opt.text))
                    continue;

                string sourceText = opt.text;
                if (OriginalDropdownOptionMap.TryGetValue(opt, out var rec) &&
                    !string.IsNullOrEmpty(rec.Original) &&
                    string.Equals(opt.text, rec.LastTranslated, StringComparison.Ordinal))
                {
                    sourceText = rec.Original;
                }
                else if (!ContainsAsciiLetter(sourceText))
                {
                    continue;
                }

                string tr = Translate(sourceText);
                if (!string.Equals(tr, opt.text, StringComparison.Ordinal))
                {
                    opt.text = tr;
                    if (rec != null)
                        rec.LastTranslated = tr;
                    else
                        OriginalDropdownOptionMap.Add(opt, new OriginalTextRecord { Original = sourceText, LastTranslated = tr });
                    changed = true;
                }
            }

            if (changed)
                dd.RefreshShownValue();
        }
    }

    public static void TranslateTree(Transform? root)
    {
        if (root == null)
            return;

        var texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null || IsEditableInputText(t))
                continue;

            var lobbySlot = t.GetComponentInParent<LobbySlot>();
            if (lobbySlot != null &&
                (ReferenceEquals(t, lobbySlot.LobbyName) || ReferenceEquals(t, lobbySlot.playerCount)))
                continue;

            Fonts.FontEngine.EnsureFontAssetHasChineseFallback(t.font);

            if (!string.IsNullOrEmpty(t.text) && ContainsAsciiLetter(t.text))
            {
                string tr = Translate(t.text);
                if (!string.Equals(tr, t.text, StringComparison.Ordinal))
                    t.text = tr;
            }
        }

        TranslateDropdowns(root);
    }

    private static void LoadCfgFile(
        string path,
        Dictionary<string, string> exact,
        List<(string Pattern, string Replacement)> lineRegexes,
        List<(Regex, string)> multilineRegexes,
        bool overrideRegexByPattern,
        bool honorScopes = true,
        bool onlyExistingKeys = false)
    {
        bool scopeActive = true;
        foreach (var rawLine in File.ReadLines(path, Encoding.UTF8))
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
                continue;

            if (line[0] == '#')
            {
                if (honorScopes)
                {
                    if (line.StartsWith("# @scope:", StringComparison.OrdinalIgnoreCase))
                    {
                        string scope = line.Substring("# @scope:".Length).Trim();
                        scopeActive = ModLocaleRegistry.IsScopeActive(scope);
                    }
                    else if (line.StartsWith("# @requires:", StringComparison.OrdinalIgnoreCase))
                    {
                        string req = line.Substring("# @requires:".Length).Trim();
                        scopeActive = ModLocaleRegistry.IsScopeActive("@requires:" + req);
                    }
                }
                continue;
            }

            if (!scopeActive || line.StartsWith("//", StringComparison.Ordinal))
                continue;

            int eq = FindUnescapedEquals(line);
            if (eq <= 0 || eq >= line.Length - 1)
                continue;

            string key = Unescape(line.Substring(0, eq));
            string val = Unescape(line.Substring(eq + 1));

            if (key.StartsWith("sr:", StringComparison.Ordinal) && key.Length > 3)
            {
                try
                {
                    string pat = StripOuterQuotes(key.Substring(3));
                    if (IsKnownSlowRegexPattern(pat))
                        continue;
                    if (onlyExistingKeys && !HasMultilineRegex(multilineRegexes, pat))
                        continue;
                    var rx = new Regex(pat, RegexOptions.IgnoreCase | RegexOptions.Singleline, RegexTimeout);
                    UpsertMultilineRegex(multilineRegexes, pat, rx, val, overrideRegexByPattern);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning($"[Locale] Invalid sr: regex in {Path.GetFileName(path)}: {key} ({ex.Message})");
                }
            }
            else if (key.StartsWith("r:", StringComparison.Ordinal) && key.Length > 2)
            {
                try
                {
                    string pat = StripOuterQuotes(key.Substring(2));
                    if (IsKnownSlowRegexPattern(pat))
                        continue;
                    if (pat.IndexOf('\n') >= 0 || pat.IndexOf("\\n", StringComparison.Ordinal) >= 0)
                    {
                        if (onlyExistingKeys && !HasMultilineRegex(multilineRegexes, pat))
                            continue;
                        var rx = new Regex(pat, RegexOptions.IgnoreCase, RegexTimeout);
                        UpsertMultilineRegex(multilineRegexes, pat, rx, val, overrideRegexByPattern);
                    }
                    else
                    {
                        if (onlyExistingKeys && !HasLineRegex(lineRegexes, pat))
                            continue;
                        UpsertLineRegex(lineRegexes, pat, val, overrideRegexByPattern);
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning($"[Locale] Invalid regex in {Path.GetFileName(path)}: {key} ({ex.Message})");
                }
            }
            else
            {
                if (onlyExistingKeys && !exact.ContainsKey(key))
                    continue;
                exact[key] = val;
            }
        }
    }

    private static bool HasLineRegex(List<(string Pattern, string Replacement)> list, string pat)
    {
        for (int i = 0; i < list.Count; i++)
            if (string.Equals(list[i].Pattern, pat, StringComparison.Ordinal))
                return true;
        return false;
    }

    private static bool HasMultilineRegex(List<(Regex Pattern, string Replacement)> list, string pat)
    {
        for (int i = 0; i < list.Count; i++)
            if (string.Equals(list[i].Pattern.ToString(), pat, StringComparison.Ordinal))
                return true;
        return false;
    }

    private static void UpsertLineRegex(List<(string Pattern, string Replacement)> list, string pat, string val, bool overrideExisting)
    {
        if (overrideExisting)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Pattern, pat, StringComparison.Ordinal))
                {
                    list[i] = (pat, val);
                    return;
                }
            }
        }
        list.Add((pat, val));
    }

    private static void UpsertMultilineRegex(List<(Regex Pattern, string Replacement)> list, string pat, Regex rx, string val, bool overrideExisting)
    {
        if (overrideExisting)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Pattern.ToString(), pat, StringComparison.Ordinal))
                {
                    list[i] = (rx, val);
                    return;
                }
            }
        }
        list.Add((rx, val));
    }

    private static int FindUnescapedEquals(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '=' && (i == 0 || s[i - 1] != '\\'))
                return i;
        }
        return -1;
    }

    private static string StripOuterQuotes(string s)
    {
        if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
            return s.Substring(1, s.Length - 2);
        return s;
    }

    private static bool IsKnownSlowRegexPattern(string pattern)
    {
        if (string.Equals(pattern, "^(.+):All$", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(pattern, "^(.+):None$", StringComparison.OrdinalIgnoreCase))
            return true;

        int wildCount = 0;
        int idx = 0;
        while ((idx = pattern.IndexOf("(.+)", idx, StringComparison.Ordinal)) >= 0)
        {
            wildCount++;
            idx += 4;
            if (wildCount > 2)
                return true;
        }
        return false;
    }

    private static string Unescape(string s)
    {
        return s.Replace("\\=", "=").Replace("\\n", "\n").Replace("\\r", "\r");
    }

    /// <summary>
    /// Minimal zero-dependency streaming parser supporting both flat UTF-8 JSON objects
    /// ({ "src": "dst" }) and scoped two-level objects ({ "scope": { "src": "dst" } }).
    /// Inactive scopes are skipped at raw char index with zero string allocations.
    /// </summary>
    private static void LoadSimpleJsonDictionary(
        string path,
        Dictionary<string, string> target,
        bool honorScopes = true,
        bool onlyExistingKeys = false,
        Dictionary<string, string>? actionsTarget = null)
    {
        string content = File.ReadAllText(path, Encoding.UTF8);
        int i = 0;
        int len = content.Length;

        while (i < len)
        {
            if (content[i] != '"')
            {
                i++;
                continue;
            }

            string key = ReadJsonString(content, ref i);
            SkipWhitespace(content, ref i);
            if (i >= len || content[i] != ':')
                continue;

            i++; // skip ':'
            SkipWhitespace(content, ref i);
            if (i >= len)
                break;

            if (content[i] == '{')
            {
                if (string.Equals(key, "_meta", StringComparison.Ordinal))
                    SkipJsonObject(content, ref i);
                else if (actionsTarget != null && string.Equals(key, "actions", StringComparison.Ordinal))
                    ReadNestedJsonObject(content, ref i, actionsTarget, onlyExistingKeys, depth: 0);
                else if (string.Equals(key, "entries", StringComparison.Ordinal) || !honorScopes || ModLocaleRegistry.IsScopeActive(key))
                    ReadNestedJsonObject(content, ref i, target, onlyExistingKeys, depth: 0);
                else
                    SkipJsonObject(content, ref i);
                continue;
            }

            if (content[i] != '"')
                continue;

            string val = ReadJsonString(content, ref i);
            if (key.Length > 0 && !string.Equals(key, "_comment", StringComparison.Ordinal) && !string.Equals(key, "_note", StringComparison.Ordinal))
            {
                if (key.IndexOf('\r') >= 0)
                    key = NormalizeLineEndings(key);
                if (!onlyExistingKeys || target.ContainsKey(key))
                    target[key] = val;
            }
        }
    }

    private static void ReadNestedJsonObject(
        string content,
        ref int i,
        Dictionary<string, string> target,
        bool onlyExistingKeys,
        int depth)
    {
        int len = content.Length;
        if (i >= len || content[i] != '{')
            return;
        i++; // skip '{'

        while (i < len)
        {
            char c = content[i];
            if (c == '}')
            {
                i++;
                return;
            }
            if (c != '"')
            {
                i++;
                continue;
            }

            string key = ReadJsonString(content, ref i);
            SkipWhitespace(content, ref i);
            if (i >= len || content[i] != ':')
                continue;

            i++; // skip ':'
            SkipWhitespace(content, ref i);
            if (i >= len)
                return;

            if (content[i] == '{')
            {
                if (depth < 3 && !string.Equals(key, "_meta", StringComparison.Ordinal))
                    ReadNestedJsonObject(content, ref i, target, onlyExistingKeys, depth + 1);
                else
                    SkipJsonObject(content, ref i);
                continue;
            }

            if (content[i] != '"')
                continue;

            string val = ReadJsonString(content, ref i);
            if (key.Length > 0 && !string.Equals(key, "_comment", StringComparison.Ordinal) && !string.Equals(key, "_note", StringComparison.Ordinal))
            {
                if (key.IndexOf('\r') >= 0)
                    key = NormalizeLineEndings(key);
                if (!onlyExistingKeys || target.ContainsKey(key))
                    target[key] = val;
            }
        }
    }

    private static void SkipJsonObject(string content, ref int i)
    {
        int len = content.Length;
        if (i >= len || content[i] != '{')
            return;

        int depth = 0;
        bool inString = false;
        while (i < len)
        {
            char c = content[i++];
            if (inString)
            {
                if (c == '\\')
                {
                    if (i < len) i++;
                }
                else if (c == '"')
                {
                    inString = false;
                }
            }
            else if (c == '"')
            {
                inString = true;
            }
            else if (c == '{')
            {
                depth++;
            }
            else if (c == '}')
            {
                depth--;
                if (depth <= 0)
                    return;
            }
        }
    }

    private static void SkipWhitespace(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i]))
            i++;
    }

    private static string ReadJsonString(string s, ref int i)
    {
        var sb = new StringBuilder();
        i++; // skip opening quote
        while (i < s.Length)
        {
            char c = s[i++];
            if (c == '"')
                break;

            if (c == '\\' && i < s.Length)
            {
                char esc = s[i++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u' when i + 4 <= s.Length:
                        if (int.TryParse(s.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
                            sb.Append((char)code);
                        i += 4;
                        break;
                    default:
                        sb.Append(esc);
                        break;
                }
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }
}
