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

    private static string? _loadedVariant;
    internal static bool CountCache = false;
    internal static long Hits, Misses;
    private const int MaxResultCache = 8000;
    private const int MaxMultilineCacheLength = 4096;
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(25);

    private static Dictionary<string, string> _exactMap = new(StringComparer.Ordinal);
    private static Dictionary<string, string> _actions = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, string> _ciMap = new(StringComparer.OrdinalIgnoreCase);
    private static List<(Regex Pattern, string Replacement)> _regexRules = new();
    private static List<(Regex Pattern, string Replacement)> _multilineRegexRules = new();
    private static readonly Dictionary<string, string> _resultCache = new(StringComparer.Ordinal);
    private static readonly HashSet<int> _disabledLineRegexes = new();
    private static readonly HashSet<int> _disabledMultilineRegexes = new();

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

    private static readonly Regex RichTagRegex = new(
        @"^(<[^>]+>)+|(<[^>]+>)+$",
        RegexOptions.Compiled);

    public static int ExactCount => _exactMap.Count;
    public static int RegexCount => _regexRules.Count;

    public static void Initialize(string pluginRoot)
    {
        _pluginRoot = pluginRoot;
        Reload();
        LethalChineseConfig.OnLanguageChanged += OnLanguageChanged;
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

    public static void Reload()
    {
        var exact = new Dictionary<string, string>(StringComparer.Ordinal);
        var actions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var ci = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var regexes = new List<(Regex, string)>();
        var multilineRegexes = new List<(Regex, string)>();

        string variantFolder = VariantFolder;
        string localeDir = Path.Combine(_pluginRoot, "assets", "locales", variantFolder);

        if (Directory.Exists(localeDir))
        {
            var jsonFiles = Directory.GetFiles(localeDir, "*.json");
            Array.Sort(jsonFiles, StringComparer.OrdinalIgnoreCase);
            foreach (var jf in jsonFiles)
            {
                // Short verbs like "Drive" and "Park" only make sense inside an input hint.
                if (Path.GetFileName(jf).Equals("control-actions.json", StringComparison.OrdinalIgnoreCase))
                    LoadSimpleJsonDictionary(jf, actions, null);
                else
                    LoadSimpleJsonDictionary(jf, exact, ci);
            }

            var cfgFiles = Directory.GetFiles(localeDir, "*.cfg");
            Array.Sort(cfgFiles, StringComparer.OrdinalIgnoreCase);
            foreach (var cfg in cfgFiles)
                LoadCfgFile(cfg, exact, ci, regexes, multilineRegexes);
        }

        _loadedVariant = variantFolder;
        _exactMap = exact;
        _ciMap = ci;
        _actions = actions;
        _regexRules = regexes;
        _multilineRegexRules = multilineRegexes;
        _resultCache.Clear();
        _disabledLineRegexes.Clear();
        _disabledMultilineRegexes.Clear();

        Plugin.Log.LogInfo($"[Locale] Loaded {variantFolder}: {exact.Count} exact entries, {regexes.Count} line regexes, {multilineRegexes.Count} multiline regexes, {actions.Count} control actions.");
    }

    internal static bool TryLookupAction(string action, out string value)
        => _actions.TryGetValue(action, out value!);

    public static bool TryLookupExact(string key, out string value)
    {
        if (_exactMap.TryGetValue(key, out value!) || _ciMap.TryGetValue(key, out value!))
            return true;
        value = string.Empty;
        return false;
    }

    public static bool TryTranslateFastExact(string key, out string translated)
    {
        if (!string.IsNullOrEmpty(key) &&
            (_exactMap.TryGetValue(key, out var raw) || _ciMap.TryGetValue(key, out raw)) &&
            !string.IsNullOrEmpty(raw))
        {
            translated = ChineseVariantConverter.ApplyVariant(raw);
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

        // 0. O(1) bounded result cache (eliminates repeated regex scans on untranslated/hot UI text)
        if (_resultCache.TryGetValue(raw, out var cached))
        {
            if (CountCache) System.Threading.Interlocked.Increment(ref Hits);
            return cached;
        }
        if (CountCache) System.Threading.Interlocked.Increment(ref Misses);

        string computed = TranslateUncached(raw);

        if (_resultCache.Count >= MaxResultCache)
            _resultCache.Clear();
        _resultCache[raw] = computed;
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

        if (_exactMap.TryGetValue(trimmed, out var hit) || _ciMap.TryGetValue(trimmed, out hit))
        {
            string cn = ChineseVariantConverter.ApplyVariant(hit);
            translated = PreserveOuterWhitespace(normalized, trimmed, cn);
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

        // 1. Direct exact lookup
        if (_exactMap.TryGetValue(normalized, out var direct))
            return ChineseVariantConverter.ApplyVariant(direct);

        // 2. Preserve leading/trailing whitespace
        string trimmed = normalized.Trim();
        if (trimmed.Length == 0)
            return raw;

        if (_exactMap.TryGetValue(trimmed, out var exactTrimmed) || _ciMap.TryGetValue(trimmed, out exactTrimmed))
            return PreserveOuterWhitespace(normalized, trimmed, ChineseVariantConverter.ApplyVariant(exactTrimmed));

        // 2b. Preserve common menu prefix "> " (e.g. "> Host", "> Join a crew", "> Settings")
        if (trimmed.StartsWith("> ", StringComparison.Ordinal) && trimmed.Length > 2)
        {
            string body = trimmed.Substring(2).Trim();
            string translatedBody = TranslateCore(body);
            if (!string.Equals(translatedBody, body, StringComparison.Ordinal))
                return PreserveOuterWhitespace(raw, trimmed, "> " + translatedBody);
        }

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
                    if (pattern.IsMatch(trimmed))
                    {
                        string replaced = pattern.Replace(trimmed, replacement);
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
            {
                if (_resultCache.Count >= MaxResultCache)
                    _resultCache.Clear();
                _resultCache[raw] = wholeTranslated;
            }
            return wholeTranslated;
        }

        // 2. Fallback: translate line by line while preserving line endings and indentation
        var lines = raw.Split('\n');
        bool changed = false;
        bool emoteStore = raw.Contains("[TooManyEmotes]") && (raw.Contains("\nStore\n") || raw.Contains("\nStore\r\n"));
        bool emoteReceipt = !emoteStore && raw.Contains("\n> [") && EmoteLabels.IsReceipt(raw);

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
        {
            if (_resultCache.Count >= MaxResultCache)
                _resultCache.Clear();
            _resultCache[raw] = result;
        }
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
            if (_ciMap.TryGetValue(w, out var cn))
                return "(" + ChineseVariantConverter.ApplyVariant(cn) + ")";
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

        if (_resultCache.Count >= MaxResultCache)
            _resultCache.Clear();
        _resultCache[clean] = computed;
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

        foreach (var val in _exactMap.Values)
        {
            if (val != null && val.Length <= 48)
            {
                CollectFrom(val);
                if (sb.Length >= maxChars)
                    return sb.ToString();
            }
        }

        // Pass 2: remaining dictionary entries (longer terminal descriptions / lore / mod UI)
        foreach (var val in _exactMap.Values)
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
        if (_exactMap.TryGetValue(trimmed, out var v) || _ciMap.TryGetValue(trimmed, out v))
            return ChineseVariantConverter.ApplyVariant(v);

        // Trailing colon fallback (e.g. "Server Tag:" -> lookup "Server Tag" + "：")
        if (trimmed.Length > 2 && trimmed[trimmed.Length - 1] == ':')
        {
            string withoutColon = trimmed.Substring(0, trimmed.Length - 1).TrimEnd();
            if (_exactMap.TryGetValue(withoutColon, out var vColon) || _ciMap.TryGetValue(withoutColon, out vColon))
                return ChineseVariantConverter.ApplyVariant(vColon) + "：";
        }

        // Dynamic domain translators (control tips, planet info, HUD, scanner, weight units, company rate)
        if (DynamicTranslator.TryTranslateDynamic(trimmed, out var dynamicResult))
            return dynamicResult;

        for (int i = 0; i < _regexRules.Count; i++)
        {
            if (_disabledLineRegexes.Contains(i))
                continue;

            var (pattern, replacement) = _regexRules[i];
            try
            {
                if (pattern.IsMatch(trimmed))
                {
                    string replaced = pattern.Replace(trimmed, replacement);
                    return ChineseVariantConverter.ApplyVariant(replaced);
                }
            }
            catch (RegexMatchTimeoutException)
            {
                _disabledLineRegexes.Add(i);
            }
        }

        // Dynamic "Key: Value" fallback (e.g. "Weather: Stormy", "POPULATION: Abandoned", "Orbiting: 41 Experimentation")
        int colonIdx = trimmed.IndexOf(':');
        if (colonIdx > 1 && colonIdx < trimmed.Length - 1)
        {
            string left = trimmed.Substring(0, colonIdx).Trim();
            string right = trimmed.Substring(colonIdx + 1).Trim();
            bool leftHit = _exactMap.TryGetValue(left, out var leftCn) || _ciMap.TryGetValue(left, out leftCn);
            if (leftHit && !string.IsNullOrEmpty(leftCn))
            {
                string rightTranslated = right;
                if (MoonLineRegex.IsMatch(right))
                    rightTranslated = FormatMoonName(right);
                else if (_exactMap.TryGetValue(right, out var rv) || _ciMap.TryGetValue(right, out rv))
                    rightTranslated = rv;

                return ChineseVariantConverter.ApplyVariant(leftCn + "：" + rightTranslated);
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
        Dictionary<string, string> ci,
        List<(Regex, string)> regexes,
        List<(Regex, string)> multilineRegexes)
    {
        foreach (var rawLine in File.ReadLines(path, Encoding.UTF8))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#' || line.StartsWith("//", StringComparison.Ordinal))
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
                    var rx = new Regex(pat, RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled, RegexTimeout);
                    multilineRegexes.Add((rx, val));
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
                    var rx = new Regex(pat, RegexOptions.IgnoreCase | RegexOptions.Compiled, RegexTimeout);
                    if (pat.IndexOf('\n') >= 0 || pat.IndexOf("\\n", StringComparison.Ordinal) >= 0)
                        multilineRegexes.Add((rx, val));
                    else
                        regexes.Add((rx, val));
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning($"[Locale] Invalid regex in {Path.GetFileName(path)}: {key} ({ex.Message})");
                }
            }
            else
            {
                exact[key] = val;
                ci[key] = val;
            }
        }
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
    /// Minimal zero-dependency parser for flat UTF-8 JSON string-to-string objects.
    /// </summary>
    private static void LoadSimpleJsonDictionary(
        string path,
        Dictionary<string, string> exact,
        Dictionary<string, string>? ci)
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
            if (i >= len || content[i] != '"')
                continue;

            string val = ReadJsonString(content, ref i);
            if (key.Length > 0)
            {
                if (key.IndexOf('\r') >= 0)
                    key = NormalizeLineEndings(key);
                exact[key] = val;
                if (ci != null) ci[key] = val;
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
