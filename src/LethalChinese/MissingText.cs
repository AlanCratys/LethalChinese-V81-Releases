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
    }

    private static readonly Regex PureKeycapRegex = new(@"^\[[A-Za-z0-9 _+\-/]{1,16}\]$", RegexOptions.Compiled);
    private static readonly Regex NumberedPlayerRegex = new(@"^Player #\d+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex VersionSuffixRegex = new(@"^(.+?)\s+v?\d+\.\d+(?:\.\d+)*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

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
        if (!LethalChineseConfig.CollectMissing.Value || failed || original != result ||
            string.IsNullOrWhiteSpace(original) || original.Length > 360 || Entries.Count >= MaxEntriesPerSession)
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
        bool isMod = source.StartsWith("mod:", StringComparison.Ordinal);
        Entries.Add(new MissingEntry
        {
            Lang = lang,
            Source = source,
            SourceType = isMod ? "mod" : "vanilla",
            ModId = isMod ? source.Substring(4) : "",
            Area = area,
            Text = plain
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

    private static string Sanitize(string raw)
    {
        string stripped = Regex.Replace(raw, @"<[^>]+>", "");
        stripped = stripped.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ');
        return stripped.Trim();
    }

    private static bool IsNoiseOrPrivate(string plain, Component? context)
    {
        if (plain.Length < 3 ||
            !Regex.IsMatch(plain, @"[A-Za-z]{3}") ||
            Regex.IsMatch(plain, @"[^ -\~\n]|@|://|\\|\d{6}|(?i:password|token|secret|api key)"))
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
