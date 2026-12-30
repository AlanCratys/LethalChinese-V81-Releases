using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using LethalChinese.Config;
using UnityEngine;

namespace LethalChinese;

internal static class MissingText
{
    private const int MaxEntriesPerSession = 1500;
    private const int MaxFileBytes = 2 * 1024 * 1024;
    private const string ReportFileName = "LethalChinese.missing-report.json";
    private const string CustomTemplateFileName = "LethalChinese.custom-template.json";
    private const string SchemaVersion = "lethalchinese-missing-v1";

    private sealed class MissingEntry
    {
        public string Lang = "";
        public string Source = "";
        public string SourceType = "";
        public string ModId = "";
        public string Area = "";
        public string Text = "";
        public bool IsLethalConfig;
    }

    private static readonly Regex PureKeycapRegex = new(@"^\[[A-Za-z0-9 _+\-/]{1,16}\]$", RegexOptions.None);
    private static readonly Regex NumberedPlayerRegex = new(@"^Player #\d+$", RegexOptions.IgnoreCase);
    private static readonly Regex VersionSuffixRegex = new(@"^(.+?)\s+v?\d+\.\d+(?:\.\d+)*$", RegexOptions.IgnoreCase);

    private static readonly HashSet<string> KnownPlaceholders = new(StringComparer.OrdinalIgnoreCase)
    {
        "[POPOVER PLACEHOLDER]",
        "Blep2",
        "Crazydude12",
        "Very cool config description",
        "My Hex Color Config",
        "Placeholder",
        "Sample Text",
        "New Text"
    };

    private static readonly HashSet<string> SeenKeys = new(StringComparer.Ordinal);
    private static readonly List<MissingEntry> Entries = new();
    private static Dictionary<Assembly, string>? _assemblyToPluginGuid;
    private static HashSet<string>? _installedModIdentifiers;
    private static bool dirty;
    private static float nextFlush;
    private static bool failed;

    public static void Observe(
        string area,
        string original,
        string result,
        Component? context = null,
        string? explicitSource = null,
        bool inspectStack = false)
    {
        if (!LethalChineseConfig.IsCollectMissingEnabled || failed || original != result ||
            string.IsNullOrWhiteSpace(original) || original.Length > 1200 || Entries.Count >= MaxEntriesPerSession)
            return;

        if (context != null && !IsContextActive(context))
            return;

        string plain = Sanitize(original);
        if (IsNoiseOrPrivate(plain, context))
            return;

        string lang = LethalChineseConfig.IsTraditional ? "zh-TW" : "zh-CN";
        string dedupeKey = lang + "\t" + area + "\t" + plain;
        if (!SeenKeys.Add(dedupeKey))
            return;

        string source = DetectSource(context, explicitSource, inspectStack);
        bool isModCfg = source.StartsWith("modcfg:", StringComparison.Ordinal);
        bool isMod = isModCfg || source.StartsWith("mod:", StringComparison.Ordinal);
        string modId = isModCfg ? source.Substring(7) : (isMod ? source.Substring(4) : "");
        Entries.Add(new MissingEntry
        {
            Lang = lang,
            Source = isModCfg ? "mod:" + modId : source,
            SourceType = isMod ? "mod" : "vanilla",
            ModId = modId,
            Area = area,
            Text = plain,
            IsLethalConfig = isModCfg || string.Equals(area, "LethalConfig", StringComparison.Ordinal)
        });
        dirty = true;
    }

    public static void Flush(bool force = false)
    {
        if (!dirty || failed || (!force && Time.unscaledTime < nextFlush))
            return;

        nextFlush = Time.unscaledTime + 5f;
        try
        {
            string json = BuildReportJson();
            if (Encoding.UTF8.GetByteCount(json) > MaxFileBytes)
            {
                failed = true;
                dirty = false;
                return;
            }

            string path = Path.Combine(Paths.ConfigPath, ReportFileName);
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            if (File.Exists(path))
                File.Delete(path);
            File.Move(tempPath, path);

            // 0.2.0: Also emit a flat drop-in JSON template ready for BepInEx/config/LethalChinese/custom/
            if (Entries.Count > 0)
            {
                string tplPath = Path.Combine(Paths.ConfigPath, CustomTemplateFileName);
                string tplTmp = tplPath + ".tmp";
                File.WriteAllText(tplTmp, BuildCustomTemplateJson(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                if (File.Exists(tplPath))
                    File.Delete(tplPath);
                File.Move(tplTmp, tplPath);
            }
            dirty = false;
        }
        catch (Exception ex)
        {
            failed = true;
            dirty = false;
            Plugin.Log.LogWarning("[MissingText] " + ex.GetType().Name);
        }
    }

    /// <summary>
    /// Flushes collected untranslated entries and exports ready-to-edit per-mod modular JSON drafts
    /// into custom/_drafts/&lt;ModId&gt;.json (preserving any values already translated by the user).
    /// </summary>
    public static (int FilesWritten, int TotalEntries, string DraftsDir) ExportDraftsByMod(string customDir)
    {
        Flush(force: true);
        string draftsDir = Path.Combine(customDir, Localization.CustomLocaleLoader.DraftsFolderName);
        Directory.CreateDirectory(draftsDir);

        var groups = new SortedDictionary<string, SortedSet<string>>(StringComparer.OrdinalIgnoreCase);
        var groupAllLethalConfig = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < Entries.Count; i++)
        {
            var e = Entries[i];
            string groupKey = e.SourceType == "vanilla" || string.IsNullOrEmpty(e.ModId)
                ? "vanilla"
                : e.ModId;
            if (!groups.TryGetValue(groupKey, out var set))
            {
                set = new SortedSet<string>(StringComparer.Ordinal);
                groups[groupKey] = set;
                groupAllLethalConfig[groupKey] = e.IsLethalConfig;
            }
            else if (!e.IsLethalConfig)
            {
                groupAllLethalConfig[groupKey] = false;
            }
            set.Add(e.Text);
        }

        int filesWritten = 0;
        int totalEntries = 0;

        foreach (var kv in groups)
        {
            string modId = kv.Key;
            bool isVanilla = string.Equals(modId, "vanilla", StringComparison.OrdinalIgnoreCase);
            bool onlyLethalConfig = !isVanilla && groupAllLethalConfig.TryGetValue(modId, out bool lc) && lc;
            string safeFile = SanitizeFileName(modId) + ".json";
            string outPath = Path.Combine(draftsDir, safeFile);

            // Preserve any existing filled values if the user already started translating this draft
            var existingFilled = ReadExistingFilledEntries(outPath);

            var sb = new StringBuilder(Math.Max(512, kv.Value.Count * 48));
            sb.Append("{\n");
            sb.Append("  \"_meta\": {\n");
            sb.Append("    \"name\": \"").Append(EscapeJson(isVanilla ? "原版未汉化草稿" : $"{modId} 汉化草稿")).Append("\",\n");
            sb.Append("    \"enabled\": true,\n");
            sb.Append("    \"priority\": 100,\n");
            if (!isVanilla)
                sb.Append("    \"requires\": [\"").Append(EscapeJson(modId)).Append("\"],\n");
            if (onlyLethalConfig)
                sb.Append("    \"requiresLethalConfig\": true,\n");
            sb.Append("    \"note\": \"填完下方中文译文后，把本文件移到上一级 custom/ 目录并在 LethalConfig 的 [03 自定义与调试] 点击「重载自定义词库 (Reload Custom Locales)」即可生效（留空的条目会自动忽略）。\"\n");
            sb.Append("  },\n");
            sb.Append("  \"entries\": {");

            int idx = 0;
            foreach (string key in kv.Value)
            {
                if (idx++ > 0) sb.Append(',');
                existingFilled.TryGetValue(key, out string? existingVal);
                sb.Append("\n    \"").Append(EscapeJson(key)).Append("\": \"")
                  .Append(EscapeJson(existingVal ?? string.Empty)).Append('"');
            }
            if (idx > 0) sb.Append("\n  ");
            sb.Append("}\n}\n");

            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            filesWritten++;
            totalEntries += kv.Value.Count;
        }

        return (filesWritten, totalEntries, draftsDir);
    }

    private static Dictionary<string, string> ReadExistingFilledEntries(string path)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(path))
            return result;

        try
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            foreach (Match m in Regex.Matches(text, "\"((?:[^\"\\\\]|\\\\.)+)\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)+)\""))
            {
                string k = Regex.Unescape(m.Groups[1].Value);
                string v = Regex.Unescape(m.Groups[2].Value);
                if (k is "name" or "note" or "description" or "author" or "version" or "_comment" or "_note")
                    continue;
                if (!string.IsNullOrEmpty(v))
                    result[k] = v;
            }
        }
        catch { }

        return result;
    }

    private static string SanitizeFileName(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        char[] invalid = Path.GetInvalidFileNameChars();
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            sb.Append(Array.IndexOf(invalid, c) >= 0 || c == ' ' ? '_' : c);
        }
        string s = sb.ToString().Trim('_', '.');
        return string.IsNullOrEmpty(s) ? "unknown_mod" : s;
    }

    private static bool IsContextActive(Component context)
    {
        try
        {
            return context != null && context.gameObject != null && context.gameObject.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Strips ONLY outer TMP rich-text tags (matching LocalizationEngine.TrySplitOuterTags) while
    /// preserving inline tags like &lt;color=yellow&gt;...&lt;/color&gt; so exported draft keys match at runtime.
    /// </summary>
    private static string Sanitize(string raw)
    {
        string normalized = raw.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ').Trim();
        int start = 0;
        while (start < normalized.Length && normalized[start] == '<')
        {
            int end = normalized.IndexOf('>', start);
            if (end < 0) break;
            start = end + 1;
        }
        int stop = normalized.Length;
        while (stop > start && normalized[stop - 1] == '>')
        {
            int open = normalized.LastIndexOf('<', stop - 1);
            if (open < start) break;
            stop = open;
        }
        if (start > 0 || stop < normalized.Length)
        {
            string inner = normalized.Substring(start, stop - start).Trim();
            if (inner.Length > 0)
                return inner;
        }
        return normalized;
    }

    private static bool IsNoiseOrPrivate(string plain, Component? context)
    {
        if (plain.Length < 3 ||
            !Regex.IsMatch(plain, @"[A-Za-z]{3}") ||
            Regex.IsMatch(plain, @"[^ -\~\n’‘“”—–…°×•·±©™€£]|@|://|\\|\d{6}|(?i:password|token|secret|api key)"))
            return true;

        if (KnownPlaceholders.Contains(plain) ||
            PureKeycapRegex.IsMatch(plain) ||
            NumberedPlayerRegex.IsMatch(plain))
            return true;

        EnsurePluginMaps();
        if (_installedModIdentifiers != null)
        {
            if (_installedModIdentifiers.Contains(plain))
                return true;

            var verMatch = VersionSuffixRegex.Match(plain);
            if (verMatch.Success && _installedModIdentifiers.Contains(verMatch.Groups[1].Value.Trim()))
                return true;
        }

        if (context != null && IsInsideLethalConfigModList(context))
            return true;

        return false;
    }

    private static bool IsInsideLethalConfigModList(Component context)
    {
        try
        {
            Transform? cur = context.transform;
            int depth = 0;
            while (cur != null && depth < 8)
            {
                string n = cur.name;
                if (n.IndexOf("ModListItem", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("ModList", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                cur = cur.parent;
                depth++;
            }
        }
        catch
        {
            // Ignore hierarchy errors.
        }
        return false;
    }

    private static string DetectSource(Component? context, string? explicitSource, bool inspectStack)
    {
        if (!string.IsNullOrEmpty(explicitSource))
            return explicitSource!;

        if (context != null)
        {
            string? hierarchyMod = DetectModFromHierarchy(context);
            if (hierarchyMod != null)
                return hierarchyMod;
        }

        if (inspectStack)
        {
            string? stackMod = DetectModFromStack();
            if (stackMod != null)
                return stackMod;
        }

        return "vanilla";
    }

    private static string? DetectModFromHierarchy(Component context)
    {
        try
        {
            Transform? current = context.transform;
            int depth = 0;
            while (current != null && depth < 12)
            {
                var behaviours = current.GetComponents<MonoBehaviour>();
                for (int i = 0; i < behaviours.Length; i++)
                {
                    var mb = behaviours[i];
                    if (mb == null) continue;
                    string? modSource = TryResolveModSource(mb.GetType().Assembly);
                    if (modSource != null)
                        return modSource;
                }
                current = current.parent;
                depth++;
            }
        }
        catch
        {
            // Ignore destroyed/invalid Unity objects during scene teardown.
        }
        return null;
    }

    private static string? DetectModFromStack()
    {
        try
        {
            var stack = new StackTrace(2, fNeedFileInfo: false);
            int count = stack.FrameCount;
            for (int i = 0; i < count; i++)
            {
                var declaringType = stack.GetFrame(i)?.GetMethod()?.DeclaringType;
                if (declaringType == null) continue;
                string? modSource = TryResolveModSource(declaringType.Assembly);
                if (modSource != null)
                    return modSource;
            }
        }
        catch
        {
            // Ignore stack inspection failures.
        }
        return null;
    }

    private static string? TryResolveModSource(Assembly asm)
    {
        string? asmName = asm.GetName().Name;
        if (IsVanillaOrFrameworkAssembly(asmName))
            return null;

        EnsurePluginMaps();
        if (_assemblyToPluginGuid != null && _assemblyToPluginGuid.TryGetValue(asm, out string? guid) && !string.IsNullOrEmpty(guid))
            return "mod:" + guid;

        return "mod:" + asmName;
    }

    private static void EnsurePluginMaps()
    {
        if (_assemblyToPluginGuid != null)
            return;

        _assemblyToPluginGuid = new Dictionary<Assembly, string>();
        _installedModIdentifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (var kv in Chainloader.PluginInfos)
            {
                var meta = kv.Value?.Metadata;
                if (meta != null)
                {
                    if (!string.IsNullOrWhiteSpace(meta.GUID))
                        _installedModIdentifiers.Add(meta.GUID.Trim());
                    if (!string.IsNullOrWhiteSpace(meta.Name))
                        _installedModIdentifiers.Add(meta.Name.Trim());
                }

                var instance = kv.Value?.Instance;
                if (instance == null || meta == null || string.IsNullOrEmpty(meta.GUID))
                    continue;

                var asm = instance.GetType().Assembly;
                if (!_assemblyToPluginGuid.ContainsKey(asm))
                    _assemblyToPluginGuid[asm] = meta.GUID;

                string? asmName = asm.GetName().Name;
                if (!string.IsNullOrWhiteSpace(asmName))
                    _installedModIdentifiers.Add(asmName!);
            }

            // Also include loaded non-vanilla assemblies (e.g. BepInEx preloader patchers listed in LethalConfig)
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string? asmName = asm.GetName().Name;
                if (!IsVanillaOrFrameworkAssembly(asmName) && !string.IsNullOrWhiteSpace(asmName))
                    _installedModIdentifiers.Add(asmName!);
            }
        }
        catch
        {
            // Ignore if Chainloader is unavailable (e.g., offline harness).
        }
    }

    private static bool IsVanillaOrFrameworkAssembly(string? asmName)
    {
        if (string.IsNullOrEmpty(asmName))
            return true;

        if (asmName == "Assembly-CSharp" ||
            asmName == "Assembly-CSharp-firstpass" ||
            asmName == "mscorlib" ||
            asmName == "netstandard" ||
            asmName == "System" ||
            asmName == "0Harmony" ||
            asmName == "Harmony" ||
            asmName == "BepInEx" ||
            asmName == "ALAN_TEAM.LethalChinese" ||
            asmName == "LethalChinese" ||
            asmName == "DunGen" ||
            asmName == "DissonanceVoip" ||
            asmName == "Facepunch.Steamworks" ||
            asmName == "Newtonsoft.Json" ||
            asmName == "Anonymously Hosted DynamicMethods Assembly")
            return true;

        return asmName.StartsWith("UnityEngine", StringComparison.Ordinal) ||
               asmName.StartsWith("Unity.", StringComparison.Ordinal) ||
               asmName.StartsWith("UnityEditor", StringComparison.Ordinal) ||
               asmName.StartsWith("System.", StringComparison.Ordinal) ||
               asmName.StartsWith("Mono.", StringComparison.Ordinal) ||
               asmName.StartsWith("MonoMod", StringComparison.Ordinal) ||
               asmName.StartsWith("BepInEx.", StringComparison.Ordinal);
    }

    private static string BuildReportJson()
    {
        var vanillaKeys = new SortedSet<string>(StringComparer.Ordinal);
        var modGroups = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        int vanillaCount = 0;
        int modCount = 0;

        for (int i = 0; i < Entries.Count; i++)
        {
            var e = Entries[i];
            if (e.SourceType == "vanilla")
            {
                vanillaCount++;
                vanillaKeys.Add(e.Text);
            }
            else
            {
                modCount++;
                string key = string.IsNullOrEmpty(e.ModId) ? e.Source : e.ModId;
                if (!modGroups.TryGetValue(key, out var set))
                {
                    set = new SortedSet<string>(StringComparer.Ordinal);
                    modGroups[key] = set;
                }
                set.Add(e.Text);
            }
        }

        var sb = new StringBuilder(4096);
        sb.Append("{\n");
        sb.Append("  \"schema\": \"").Append(SchemaVersion).Append("\",\n");
        sb.Append("  \"pluginVersion\": \"").Append(EscapeJson(PluginInfo.Version)).Append("\",\n");
        sb.Append("  \"variant\": \"").Append(LethalChineseConfig.IsTraditional ? "zh-TW" : "zh-CN").Append("\",\n");
        sb.Append("  \"generatedAtUtc\": \"").Append(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")).Append("\",\n");
        sb.Append("  \"note\": \"Dedicated LethalChinese untranslated-text report. Attach this file to a GitHub Issue (or fill empty values) to contribute translations. Player names, chat and config values are excluded.\",\n");
        sb.Append("  \"counts\": {\n");
        sb.Append("    \"total\": ").Append(Entries.Count).Append(",\n");
        sb.Append("    \"vanilla\": ").Append(vanillaCount).Append(",\n");
        sb.Append("    \"mod\": ").Append(modCount).Append("\n");
        sb.Append("  },\n");

        // Vanilla translation template block
        sb.Append("  \"vanilla\": {");
        int vIdx = 0;
        foreach (string k in vanillaKeys)
        {
            if (vIdx++ > 0) sb.Append(',');
            sb.Append("\n    \"").Append(EscapeJson(k)).Append("\": \"\"");
        }
        if (vIdx > 0) sb.Append("\n  ");
        sb.Append("},\n");

        // Mod translation template blocks grouped by mod ID
        sb.Append("  \"mods\": {");
        int mIdx = 0;
        foreach (var kv in modGroups)
        {
            if (mIdx++ > 0) sb.Append(',');
            sb.Append("\n    \"").Append(EscapeJson(kv.Key)).Append("\": {");
            int kIdx = 0;
            foreach (string k in kv.Value)
            {
                if (kIdx++ > 0) sb.Append(',');
                sb.Append("\n      \"").Append(EscapeJson(k)).Append("\": \"\"");
            }
            if (kIdx > 0) sb.Append("\n    ");
            sb.Append("}");
        }
        if (mIdx > 0) sb.Append("\n  ");
        sb.Append("},\n");

        // Detailed entries with area & source metadata
        sb.Append("  \"entries\": [");
        for (int i = 0; i < Entries.Count; i++)
        {
            var e = Entries[i];
            if (i > 0) sb.Append(',');
            sb.Append("\n    { ");
            sb.Append("\"lang\": \"").Append(EscapeJson(e.Lang)).Append("\", ");
            sb.Append("\"sourceType\": \"").Append(EscapeJson(e.SourceType)).Append("\", ");
            sb.Append("\"source\": \"").Append(EscapeJson(e.Source)).Append("\", ");
            if (!string.IsNullOrEmpty(e.ModId))
                sb.Append("\"modId\": \"").Append(EscapeJson(e.ModId)).Append("\", ");
            sb.Append("\"area\": \"").Append(EscapeJson(e.Area)).Append("\", ");
            sb.Append("\"text\": \"").Append(EscapeJson(e.Text)).Append("\"");
            sb.Append(" }");
        }
        if (Entries.Count > 0) sb.Append("\n  ");
        sb.Append("]\n");
        sb.Append("}\n");
        return sb.ToString();
    }

    private static string BuildCustomTemplateJson()
    {
        var flatKeys = new SortedSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < Entries.Count; i++)
            flatKeys.Add(Entries[i].Text);

        var sb = new StringBuilder(Math.Max(256, flatKeys.Count * 36));
        sb.Append('{');
        int idx = 0;
        foreach (string k in flatKeys)
        {
            if (idx++ > 0) sb.Append(',');
            sb.Append("\n  \"").Append(EscapeJson(k)).Append("\": \"\"");
        }
        if (idx > 0) sb.Append('\n');
        sb.Append("}\n");
        return sb.ToString();
    }

    private static string EscapeJson(string s)
    {
        if (string.IsNullOrEmpty(s))
            return "";

        var sb = new StringBuilder(s.Length + 8);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20)
                        sb.Append("\\u").Append(((int)c).ToString("x4"));
                    else
                        sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }
}
