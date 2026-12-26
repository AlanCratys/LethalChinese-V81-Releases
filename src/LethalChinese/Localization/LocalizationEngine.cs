using System;
using System.Collections.Generic;
using System.IO;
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
    private static RegexRouter _regexRouter = new();
    private static List<(Regex Pattern, string Replacement)> _multilineRegexRules = new();
    private static readonly TwoGenCache<string, string> _resultCache = new(ResultCacheGenCapacity, StringComparer.Ordinal);
    private static readonly HashSet<int> _disabledMultilineRegexes = new();
    private static int _customEntryCount;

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

    private static readonly Regex MoonLineRegex = new(
        @"^(\s*\*?\s*)(\d+[\s\-]+)?(Gordion|Experimentation|Assurance|Vow|Offense|March|Adamance|Rend|Dine|Titan|Artifice|Embrion|Liquidation)\b(.*)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static int ExactCount => _ciMap.Count + _caseOverrides.Count;
    public static int CaseOverrideCount => _caseOverrides.Count;
    public static int RegexCount => _regexRouter.TotalRules;
    public static int IndexedRegexCount => _regexRouter.IndexedRules;
    public static int CustomEntryCount => _customEntryCount;
    public static string CustomLocalesDir => _customLocalesDir;

    public static void Initialize(string pluginRoot, string? customLocalesDir = null)
    {
        _pluginRoot = pluginRoot;
        _customLocalesDir = customLocalesDir ?? string.Empty;
        Reload();
        LethalChineseConfig.OnLanguageChanged += OnLanguageChanged;
    }

    public static void SetCustomLocalesDir(string? customLocalesDir)
    {
        _customLocalesDir = customLocalesDir ?? string.Empty;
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
    /// zh-TW delta overlays when Traditional + optional user custom overlays), then clears caches.
    /// </summary>
    public static void Reload()
    {
        var exactStaging = new Dictionary<string, string>(8192, StringComparer.Ordinal);
        var actions = new Dictionary<string, string>(256, StringComparer.OrdinalIgnoreCase);
        var lineRegexes = new List<(string Pattern, string Replacement)>(128);
        var multilineRegexes = new List<(Regex, string)>(32);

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
                if (string.IsNullOrEmpty(pack.RelativeFileName))
                    continue;
                if (!ModLocaleRegistry.IsPackActive(pack.PackId))
                    continue;

                string packPath = Path.Combine(modsDir, pack.RelativeFileName!);
                if (File.Exists(packPath))
                {
                    LoadSimpleJsonDictionary(packPath, exactStaging, honorScopes: true);
                    loadedModPacks++;
                }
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

        // 4. Optional user / modpack external custom locale overrides (BepInEx/config/LethalChinese/custom/)
        int customLoaded = 0;
        if (!string.IsNullOrEmpty(_customLocalesDir) && Directory.Exists(_customLocalesDir))
        {
            customLoaded += LoadCustomDirectory(_customLocalesDir, exactStaging, actions, lineRegexes, multilineRegexes, traditional);
            if (traditional)
            {
                string customTwDir = Path.Combine(_customLocalesDir, "zh-TW");
                if (Directory.Exists(customTwDir))
                    customLoaded += LoadCustomDirectory(customTwDir, exactStaging, actions, lineRegexes, multilineRegexes, convertToTraditional: false);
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

        // 6. Build fast-gate bucketed regex router (no startup Compiled IL overhead)
        var router = new RegexRouter();
        for (int i = 0; i < lineRegexes.Count; i++)
            router.Add(lineRegexes[i].Pattern, lineRegexes[i].Replacement, RegexTimeout);

        _loadedVariant = VariantFolder;
        _ciMap = ciMap;
        _caseOverrides = caseOverrides;
        _actions = actions;
        _regexRouter = router;
        _multilineRegexRules = multilineRegexes;
        _customEntryCount = customLoaded;
        _resultCache.Clear();
        _disabledMultilineRegexes.Clear();

        Plugin.Log.LogInfo(
            $"[Locale] Loaded {_loadedVariant}: {ExactCount} exact ({caseOverrides.Count} case-specific), " +
            $"{router.TotalRules} line regex ({router.IndexedRules} indexed), {multilineRegexes.Count} multiline regex, " +
            $"{actions.Count} actions, modpack={(ModLocaleRegistry.IsModpackCompatEnabled ? "on" : "off")}, " +
            $"packs={ModLocaleRegistry.DescribeActivePacks()} ({loadedModPacks}), custom={customLoaded}.");
    }

    /// <summary>
    /// Reloads locale files (including user custom overlays) and refreshes all active scene UI texts.
    /// </summary>
    public static int ReloadWithCustomAndRefresh()
    {
        Reload();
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

    private static int LoadCustomDirectory(
        string dir,
        Dictionary<string, string> exact,
        Dictionary<string, string> actions,
        List<(string Pattern, string Replacement)> lineRegexes,
        List<(Regex, string)> multilineRegexes,
        bool convertToTraditional)
    {
        int count = 0;
        var tempExact = new Dictionary<string, string>(StringComparer.Ordinal);
        var tempActions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var jsonFiles = Directory.GetFiles(dir, "*.json");
            Array.Sort(jsonFiles, StringComparer.OrdinalIgnoreCase);
            foreach (var jf in jsonFiles)
            {
                if (Path.GetFileName(jf).Equals("control-actions.json", StringComparison.OrdinalIgnoreCase))
                    LoadSimpleJsonDictionary(jf, tempActions);
                else
                    LoadSimpleJsonDictionary(jf, tempExact);
            }

            if (convertToTraditional)
            {
                ConvertDictionaryValuesToTraditional(tempExact);
                ConvertDictionaryValuesToTraditional(tempActions);
            }

            foreach (var kv in tempExact)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    exact[kv.Key] = kv.Value;
                    count++;
                }
            }
            foreach (var kv in tempActions)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    actions[kv.Key] = kv.Value;
                    count++;
                }
            }

            var cfgFiles = Directory.GetFiles(dir, "*.cfg");
            Array.Sort(cfgFiles, StringComparer.OrdinalIgnoreCase);
            foreach (var cfg in cfgFiles)
            {
                var tempLineRx = new List<(string Pattern, string Replacement)>();
                var tempMultiRx = new List<(Regex Pattern, string Replacement)>();
                var tempCfgExact = new Dictionary<string, string>(StringComparer.Ordinal);
                LoadCfgFile(cfg, tempCfgExact, tempLineRx, tempMultiRx, overrideRegexByPattern: true, honorScopes: false);

                if (convertToTraditional)
                {
                    ConvertDictionaryValuesToTraditional(tempCfgExact);
                    for (int i = 0; i < tempLineRx.Count; i++)
                        tempLineRx[i] = (tempLineRx[i].Pattern, ChineseVariantConverter.ToTraditional(tempLineRx[i].Replacement));
                    for (int i = 0; i < tempMultiRx.Count; i++)
                        tempMultiRx[i] = (tempMultiRx[i].Pattern, ChineseVariantConverter.ToTraditional(tempMultiRx[i].Replacement));
                }

                foreach (var kv in tempCfgExact)
                {
                    if (!string.IsNullOrEmpty(kv.Value))
                    {
                        exact[kv.Key] = kv.Value;
                        count++;
                    }
                }
                for (int i = 0; i < tempLineRx.Count; i++)
                {
                    UpsertLineRegex(lineRegexes, tempLineRx[i].Pattern, tempLineRx[i].Replacement, overrideExisting: true);
                    count++;
                }
                for (int i = 0; i < tempMultiRx.Count; i++)
                {
                    UpsertMultilineRegex(multilineRegexes, tempMultiRx[i].Pattern.ToString(), tempMultiRx[i].Pattern, tempMultiRx[i].Replacement, overrideExisting: true);
                    count++;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Locale] Custom locale load error in '{dir}': {ex.Message}");
        }

        return count;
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

        // 4. Multi-line translation (specialized dynamic blocks first, then sr: multiline regexes, then line-by-line)
        if (trimmed.IndexOf('\n') >= 0)
        {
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
                        return PreserveOuterWhitespace(raw, trimmed, ChineseVariantConverter.ApplyVariant(replaced));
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

        if (!MoonChineseNames.TryGetValue(englishName, out var cn))
            return rawMoon;

        cn = ChineseVariantConverter.ApplyVariant(cn);

        // Idempotency guard: never append "(中文)" again if already formatted (e.g. "* Experimentation (实验)")
        string trimmedTail = tail.TrimStart();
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
            // Translate trailing weather tag e.g. "(Rainy)" -> "(雨天)"
            tail = TranslateWeatherInParentheses(tail);
        }

        return formattedName + tail;
    }

    public static string TranslateWeatherInParentheses(string text)
    {
        if (string.IsNullOrEmpty(text) || !ContainsAsciiLetter(text))
            return text;

        return Regex.Replace(text, @"\((Rainy|Stormy|Foggy|Flooded|Eclipsed|Mild|Clear|DustClouds|Dust Clouds)\)", m =>
        {
            string w = m.Groups[1].Value;
            if (TryLookupExact(w, out var cn))
                return "(" + cn + ")";
            return m.Value;
        }, RegexOptions.IgnoreCase);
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

        // Dynamic domain translators (on-demand gated for optional big mods)
        if (DynamicTranslator.TryTranslateDynamic(trimmed, out var dynamicResult))
            return dynamicResult;

        if (ModLocaleRegistry.IsLguActive && LategameUpgradesTranslator.TryTranslateDynamicLine(trimmed, out var lguResult))
            return lguResult;

        if (ModLocaleRegistry.IsBcmActive && BrutalCompanyTranslator.TryTranslateDynamicLine(trimmed, out var brutalResult))
            return brutalResult;

        if (ModLocaleRegistry.IsEmergencyDiceActive && EmergencyDiceTranslator.TryTranslateDynamicLine(trimmed, out var edResult))
            return edResult;

        // Fast-gate bucketed line regex router
        if (_regexRouter.TryTranslate(trimmed, out var regexResult))
            return ChineseVariantConverter.ApplyVariant(regexResult);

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

            var lobbySlot = t.GetComponentInParent<LobbySlot>();
            if (lobbySlot != null &&
                (ReferenceEquals(t, lobbySlot.LobbyName) || ReferenceEquals(t, lobbySlot.playerCount)))
                continue;

            if (!string.IsNullOrEmpty(t.text) && ContainsAsciiLetter(t.text))
            {
                var updated = Translate(t.text);
                if (!string.Equals(updated, t.text, StringComparison.Ordinal))
                    t.text = updated;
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
                if (opt == null || string.IsNullOrEmpty(opt.text) || !ContainsAsciiLetter(opt.text))
                    continue;

                string tr = Translate(opt.text);
                if (!string.Equals(tr, opt.text, StringComparison.Ordinal))
                {
                    opt.text = tr;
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
                if (honorScopes && line.StartsWith("# @scope:", StringComparison.OrdinalIgnoreCase))
                {
                    string scope = line.Substring("# @scope:".Length).Trim();
                    scopeActive = ModLocaleRegistry.IsScopeActive(scope);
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
        bool onlyExistingKeys = false)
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
                if (!honorScopes || ModLocaleRegistry.IsScopeActive(key))
                    ReadFlatJsonObject(content, ref i, target, onlyExistingKeys);
                else
                    SkipJsonObject(content, ref i);
                continue;
            }

            if (content[i] != '"')
                continue;

            string val = ReadJsonString(content, ref i);
            if (key.Length > 0)
            {
                if (key.IndexOf('\r') >= 0)
                    key = NormalizeLineEndings(key);
                if (!onlyExistingKeys || target.ContainsKey(key))
                    target[key] = val;
            }
        }
    }

    private static void ReadFlatJsonObject(
        string content,
        ref int i,
        Dictionary<string, string> target,
        bool onlyExistingKeys)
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
                SkipJsonObject(content, ref i);
                continue;
            }

            if (content[i] != '"')
                continue;

            string val = ReadJsonString(content, ref i);
            if (key.Length > 0)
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
