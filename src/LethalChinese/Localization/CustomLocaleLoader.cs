using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LethalChinese.Localization;

internal enum CustomPackSource
{
    PluginAddon = 0,
    UserCustom = 1
}

internal enum CustomFileStatus
{
    Loaded = 0,
    Skipped = 1,
    Error = 2
}

internal sealed class CustomLocaleIssue
{
    public string File = string.Empty;
    public int Line;
    public int Column;
    public bool IsError;
    public string Message = string.Empty;
}

internal sealed class CustomLocaleFileResult
{
    public CustomPackSource Source;
    public string DisplayPath = string.Empty;
    public string FullPath = string.Empty;
    public string PackName = string.Empty;
    public int Priority;
    public CustomFileStatus Status;
    public string SkipReason = string.Empty;
    public int EntryCount;
    public int EmptyValueCount;
    public bool IsTraditionalOverride;
    public bool HasPartialErrors;
}

internal sealed class CustomLocaleLoadSummary
{
    public int LoadedFiles;
    public int SkippedFiles;
    public int ErrorFiles;
    public int ErrorIssueCount;
    public int TotalEntries;
    public int EmptyEntries;
    public int PluginAddonFiles;
    public int UserCustomFiles;
    public readonly List<CustomLocaleFileResult> Files = new();
    public readonly List<CustomLocaleIssue> Issues = new();
}

/// <summary>
/// Modular external locale loader supporting:
///   1. Third-party Thunderstore plugin addon packs (BepInEx/plugins/**/LethalChinese/locales/)
///   2. User custom folders with up to 2 levels of subfolders (BepInEx/config/LethalChinese/custom/)
///   3. Both flat JSON, grouped JSON, modular _meta JSON (entries/actions/regex/multilineRegex), and enhanced CFG
///   4. Declarative Mod GUID gating (requires / requiresAny), priority ordering, and exact Line:Col syntax diagnostics
///   5. Non-destructive beginner folder scaffolding and diagnostic report generation.
/// </summary>
internal static class CustomLocaleLoader
{
    public const string DiagnosticReportFileName = "_加载诊断报告.txt";
    public const string DraftsFolderName = "_drafts";

    private sealed class ParsedCustomPack
    {
        public CustomPackSource Source;
        public string FullPath = string.Empty;
        public string DisplayPath = string.Empty;
        public bool IsTraditionalOverride;
        public string Name = string.Empty;
        public bool Enabled = true;
        public int Priority;
        public bool RequiresModpackCompat;
        public bool RequiresLethalConfig;
        public readonly List<string> RequiresAll = new();
        public readonly List<string> RequiresAny = new();
        public readonly Dictionary<string, string> Exact = new(StringComparer.Ordinal);
        public readonly Dictionary<string, string> Actions = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, string> Moons = new(StringComparer.OrdinalIgnoreCase);
        public readonly List<(string Pattern, string Replacement)> LineRegexes = new();
        public readonly List<(string Pattern, Regex Regex, string Replacement)> MultilineRegexes = new();
        public int EmptyValueCount;
        public bool HasFatalError;
        public readonly List<CustomLocaleIssue> Issues = new();

        public bool HasAnyErrorIssue()
        {
            for (int i = 0; i < Issues.Count; i++)
                if (Issues[i].IsError) return true;
            return false;
        }
    }

    private sealed class DiscoveredFile
    {
        public CustomPackSource Source;
        public string FullPath = string.Empty;
        public string DisplayPath = string.Empty;
        public bool IsTraditionalOverride;
    }

    /// <summary>
    /// Discovers third-party plugin addon locale directories under BepInEx/plugins/
    /// matching &lt;PluginFolder&gt;/LethalChinese/locales or &lt;PluginFolder&gt;/LethalChinese/custom
    /// (excluding ALAN_TEAM.LethalChinese's own plugin directory).
    /// </summary>
    public static List<string> DiscoverPluginAddonDirs(string? pluginsRoot, string? ownPluginRoot)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(pluginsRoot) || !Directory.Exists(pluginsRoot))
            return result;

        string ownNorm = NormalizeDirPath(ownPluginRoot);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (string topDir in Directory.GetDirectories(pluginsRoot))
            {
                if (IsSameOrSubPath(topDir, ownNorm))
                    continue;

                TryAddAddonCandidate(Path.Combine(topDir, "LethalChinese", "locales"), ownNorm, seen, result);
                TryAddAddonCandidate(Path.Combine(topDir, "LethalChinese", "custom"), ownNorm, seen, result);

                // Also support packages unpacked with an extra folder level under plugins/<Team-Pkg>/<Sub>/LethalChinese/locales
                string topName = Path.GetFileName(topDir);
                if (topName.StartsWith(".", StringComparison.Ordinal) || topName.StartsWith("_", StringComparison.Ordinal))
                    continue;

                foreach (string subDir in Directory.GetDirectories(topDir))
                {
                    if (IsSameOrSubPath(subDir, ownNorm))
                        continue;
                    string subName = Path.GetFileName(subDir);
                    if (subName.Equals("LethalChinese", StringComparison.OrdinalIgnoreCase) ||
                        subName.Equals("assets", StringComparison.OrdinalIgnoreCase))
                        continue;

                    TryAddAddonCandidate(Path.Combine(subDir, "LethalChinese", "locales"), ownNorm, seen, result);
                    TryAddAddonCandidate(Path.Combine(subDir, "LethalChinese", "custom"), ownNorm, seen, result);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Locale] Addon discovery error: {ex.Message}");
        }

        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    private static void TryAddAddonCandidate(string dir, string ownNorm, HashSet<string> seen, List<string> result)
    {
        if (!Directory.Exists(dir) || IsSameOrSubPath(dir, ownNorm))
            return;
        string norm = NormalizeDirPath(dir);
        if (seen.Add(norm))
            result.Add(dir);
    }

    private static string NormalizeDirPath(string? p)
    {
        if (string.IsNullOrEmpty(p))
            return string.Empty;
        try
        {
            return Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return p!.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
    }

    private static bool IsSameOrSubPath(string candidate, string parentNorm)
    {
        if (string.IsNullOrEmpty(parentNorm))
            return false;
        string candNorm = NormalizeDirPath(candidate);
        if (string.Equals(candNorm, parentNorm, StringComparison.OrdinalIgnoreCase))
            return true;
        return candNorm.StartsWith(parentNorm + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Creates BepInEx/config/LethalChinese/custom/ plus zh-TW/, _drafts/, and beginner example
    /// files on first launch without ever overwriting user-modified files.
    /// </summary>
    public static void EnsureCustomFolderScaffold(string customDir, string? pluginRoot = null)
    {
        if (string.IsNullOrEmpty(customDir))
            return;

        try
        {
            Directory.CreateDirectory(customDir);
            Directory.CreateDirectory(Path.Combine(customDir, "zh-TW"));
            Directory.CreateDirectory(Path.Combine(customDir, DraftsFolderName));

            string? bundledGuidePath = ResolveBundledGuidePath(pluginRoot);
            string localGuideCopy = Path.Combine(customDir, "_AI_LOCALIZATION_GUIDE.md");
            if (!string.IsNullOrEmpty(bundledGuidePath))
            {
                try
                {
                    bool shouldCopy = !File.Exists(localGuideCopy) ||
                                      new FileInfo(bundledGuidePath!).Length != new FileInfo(localGuideCopy).Length ||
                                      File.GetLastWriteTimeUtc(bundledGuidePath!) > File.GetLastWriteTimeUtc(localGuideCopy);
                    if (shouldCopy)
                        File.Copy(bundledGuidePath!, localGuideCopy, overwrite: true);
                }
                catch { }
            }

            string guideHint = File.Exists(localGuideCopy)
                ? localGuideCopy
                : (bundledGuidePath ?? "BepInEx/plugins/ALAN_TEAM-LethalChinese/AI_LOCALIZATION_GUIDE.md");

            WriteIfMissing(Path.Combine(customDir, "_快速上手说明.txt"),
$@"============================================================
  LethalChinese 自定义与模块化汉化 · 快速上手说明
============================================================

【1. 最简单用法（1 分钟上手）】
  把任意 .json 文件放进本目录即可生效（支持按模组新建子文件夹，如 custom/我的模组/ui.json）。
  参考文件：
    - _示例_新手简单版.json.example   （纯英文原文 -> 中文译文）
    - _示例_模块化完整版.json.example （按目标 Mod GUID 按需加载 + 精确/按键/星球/正则合一）
    - _示例_动态正则.cfg.example      （.cfg 写法，适合带数字变量的动态句子）

  避坑提醒：
    1) 以 ""_"" 开头的文件/文件夹，或以 .example / .disabled 结尾的文件不会被加载；
    2) 用 Windows 记事本保存时请选「UTF-8」并注意文件名不要多出隐藏后缀 .json.txt；
    3) JSON 字符串里如果原文含双引号 ""，必须写成 \""。

【2. 简繁自动处理】
  只需写简体中文即可；切换到繁体中文时插件会自动转换。
  如需为繁体中文定制特定译名，把覆盖文件放到本目录下的 zh-TW/ 子目录（或各模块子目录的 zh-TW/）。

【3. 不重启热重载】
  - 已安装 LethalConfig：在 LethalChinese 设置页展开默认折叠的「03 自定义与调试 / Custom & Debug」，
    点击「重载自定义词库 (Reload Custom Locales)」即可即时生效，屏幕顶部会弹出结果。
  - 未安装 LethalConfig：可在配置项 ReloadCustomLocalesKey 绑定快捷键（如 F8）。
  - 每次重载会自动刷新本目录的「{DiagnosticReportFileName}」，JSON 漏逗号或正则写错都会标出精确行号。

【4. 自动抓取游戏内未汉化文本】
  1) 在「03 自定义与调试 / Custom & Debug」中开启「收集未汉化词条 (CollectMissing)」，进游戏触发英文界面；
  2) 点击同分区的「按模组导出漏翻模板 (Export Missing Drafts)」按钮，自动按 Mod 导出到 _drafts/<ModID>.json；
  3) 填好中文后，把该文件移出 _drafts/ 放到本目录（custom/）再点击重载即可！

【5. 让 AI 帮你写汉化（无需源码）】
  完整无源码 AI 协作守则与即贴即用提示词模板已同步存放在：
  {guideHint}
  把该守则连同目标模组的 .cfg 或 _drafts/<ModID>.json 发给任意 AI，即可直接生成合规汉化包。
");

            WriteIfMissing(Path.Combine(customDir, "_示例_新手简单版.json.example"),
@"{
  ""_comment"": ""复制本文件并去掉末尾 .example（改为 .json）即可生效；可自由删掉本行说明。"",
  ""Laser Rifle"": ""激光步枪"",
  ""Battery Critical!"": ""电量严重不足！"",
  ""Press [E] to activate"": ""按 [E] 启动""
}
");

            WriteIfMissing(Path.Combine(customDir, "_示例_模块化完整版.json.example"),
@"{
  ""_meta"": {
    ""name"": ""示例模组汉化包"",
    ""author"": ""你的名字"",
    ""version"": ""1.0.0"",
    ""enabled"": true,
    ""priority"": 100,
    ""requiresAny"": [""com.author.examplemod"", ""ExampleModAssembly""],
    ""requiresModpackCompat"": false,
    ""requiresLethalConfig"": false
  },
  ""entries"": {
    ""Laser Rifle"": ""激光步枪"",
    ""Settings"": {
      ""Max Charge"": ""最大电量"",
      ""Recharge Speed"": ""充能速度""
    }
  },
  ""moons"": {
    ""Cyberia"": ""赛博星""
  },
  ""actions"": {
    ""Fire Laser"": ""发射激光""
  },
  ""regex"": {
    ""^Charge:\\s*(\\d+)%$"": ""电量：$1%""
  },
  ""multilineRegex"": {
    ""^System Status:\\n(.+)$"": ""系统状态：\n$1""
  }
}
");

            WriteIfMissing(Path.Combine(customDir, "_示例_动态正则.cfg.example"),
@"# @name: 示例动态规则包
# @author: 你的名字
# @enabled: true
# @priority: 100
# @requires-any: com.author.examplemod, ExampleModAssembly
# 复制本文件并去掉 .example 后缀即可生效

# 1. 固定词条（原文=译文）
Laser Rifle=激光步枪

# 2. 单行正则（r:^正则$=译文，$1/$2 为捕获组）
r:^Charge:\s*(\d+)%$=电量：$1%

# 3. 多行正则（sr:^第一行\n第二行$=译文，\n 表示换行）
sr:^Warning:\n(.+) detected!$=警告：\n检测到 $1！

# 4. 带按键动作短语（如 Fire Laser : [LMB]）
# @section: actions
Fire Laser=发射激光

# 5. 自定义模组星球名称（支持英中双语切换与终端中文/首字母路由）
# @section: moons
Cyberia=赛博星
");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Locale] Failed to scaffold custom folder '{customDir}': {ex.Message}");
        }
    }

    internal static string? ResolveBundledGuidePath(string? pluginRoot)
    {
        if (string.IsNullOrEmpty(pluginRoot))
            return null;

        try
        {
            string direct = Path.Combine(pluginRoot!, "AI_LOCALIZATION_GUIDE.md");
            if (File.Exists(direct))
                return direct;

            string? parent = Directory.GetParent(pluginRoot!)?.FullName;
            if (!string.IsNullOrEmpty(parent))
            {
                string parentGuide = Path.Combine(parent!, "AI_LOCALIZATION_GUIDE.md");
                if (File.Exists(parentGuide))
                    return parentGuide;
            }
        }
        catch { }

        return null;
    }

    private static void WriteIfMissing(string path, string content)
    {
        if (!File.Exists(path))
            File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>
    /// Loads all external locale packs (third-party plugin addons + user custom folder),
    /// applies priority ordering and Mod GUID gating, merges them into the staging tables,
    /// and returns detailed diagnostics.
    /// </summary>
    public static CustomLocaleLoadSummary LoadExternalPacks(
        IReadOnlyList<string>? pluginAddonDirs,
        string? userCustomDir,
        bool traditional,
        Dictionary<string, string> exact,
        Dictionary<string, string> actions,
        Dictionary<string, string> customMoons,
        List<(string Pattern, string Replacement)> customLineRegexes,
        List<(Regex Pattern, string Replacement)> customMultilineRegexes,
        TimeSpan regexTimeout,
        Func<string, bool> isKnownSlowRegex,
        Action<List<(string Pattern, string Replacement)>, string, string, bool> upsertLineRegex,
        Action<List<(Regex Pattern, string Replacement)>, string, Regex, string, bool> upsertMultilineRegex,
        bool writeReport = false)
    {
        var summary = new CustomLocaleLoadSummary();
        var discovered = new List<DiscoveredFile>();

        if (pluginAddonDirs != null)
        {
            for (int i = 0; i < pluginAddonDirs.Count; i++)
            {
                string dir = pluginAddonDirs[i];
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    CollectFiles(dir, CustomPackSource.PluginAddon, traditional, discovered);
            }
        }

        if (!string.IsNullOrEmpty(userCustomDir) && Directory.Exists(userCustomDir))
            CollectFiles(userCustomDir!, CustomPackSource.UserCustom, traditional, discovered);

        if (discovered.Count == 0)
        {
            if (writeReport && !string.IsNullOrEmpty(userCustomDir))
                WriteDiagnosticReport(userCustomDir!, traditional, summary);
            return summary;
        }

        var parsedMain = new List<ParsedCustomPack>();
        var parsedTw = new List<ParsedCustomPack>();

        for (int i = 0; i < discovered.Count; i++)
        {
            var df = discovered[i];
            var pack = ParseFile(df, regexTimeout, isKnownSlowRegex);
            if (df.IsTraditionalOverride)
                parsedTw.Add(pack);
            else
                parsedMain.Add(pack);
        }

        // Stable sort: PluginAddon (default priority 0) before UserCustom (default priority 100),
        // then explicit _meta.priority ascending, then DisplayPath ascending.
        Comparison<ParsedCustomPack> cmp = (a, b) =>
        {
            int p = a.Priority.CompareTo(b.Priority);
            if (p != 0) return p;
            int s = a.Source.CompareTo(b.Source);
            if (s != 0) return s;
            return StringComparer.OrdinalIgnoreCase.Compare(a.DisplayPath, b.DisplayPath);
        };
        parsedMain.Sort(cmp);
        parsedTw.Sort(cmp);

        ApplyPackList(parsedMain, convertToTraditional: traditional, exact, actions, customMoons, customLineRegexes, customMultilineRegexes,
            upsertLineRegex, upsertMultilineRegex, summary);
        if (traditional)
        {
            ApplyPackList(parsedTw, convertToTraditional: false, exact, actions, customMoons, customLineRegexes, customMultilineRegexes,
                upsertLineRegex, upsertMultilineRegex, summary);
        }

        if ((writeReport || summary.ErrorFiles > 0 || summary.LoadedFiles > 0 || summary.SkippedFiles > 0) &&
            !string.IsNullOrEmpty(userCustomDir) && Directory.Exists(userCustomDir))
        {
            WriteDiagnosticReport(userCustomDir!, traditional, summary);
        }

        return summary;
    }

    private static void ApplyPackList(
        List<ParsedCustomPack> packs,
        bool convertToTraditional,
        Dictionary<string, string> exact,
        Dictionary<string, string> actions,
        Dictionary<string, string> customMoons,
        List<(string Pattern, string Replacement)> lineRegexes,
        List<(Regex Pattern, string Replacement)> multilineRegexes,
        Action<List<(string Pattern, string Replacement)>, string, string, bool> upsertLineRegex,
        Action<List<(Regex Pattern, string Replacement)>, string, Regex, string, bool> upsertMultilineRegex,
        CustomLocaleLoadSummary summary)
    {
        for (int i = 0; i < packs.Count; i++)
        {
            var pack = packs[i];
            int packErrors = 0;
            for (int j = 0; j < pack.Issues.Count; j++)
            {
                if (pack.Issues[j].IsError)
                    packErrors++;
            }

            var res = new CustomLocaleFileResult
            {
                Source = pack.Source,
                DisplayPath = pack.DisplayPath,
                FullPath = pack.FullPath,
                PackName = string.IsNullOrEmpty(pack.Name) ? Path.GetFileName(pack.FullPath) : pack.Name,
                Priority = pack.Priority,
                EmptyValueCount = pack.EmptyValueCount,
                IsTraditionalOverride = pack.IsTraditionalOverride
            };

            if (pack.HasFatalError)
            {
                for (int j = 0; j < pack.Issues.Count; j++)
                    summary.Issues.Add(pack.Issues[j]);
                summary.ErrorIssueCount += packErrors;
                res.Status = CustomFileStatus.Error;
                res.SkipReason = pack.Issues.Count > 0 ? pack.Issues[0].Message : "语法解析失败";
                summary.ErrorFiles++;
                summary.Files.Add(res);
                continue;
            }

            if (!pack.Enabled)
            {
                res.Status = CustomFileStatus.Skipped;
                res.SkipReason = "已在元数据中设为 enabled=false";
                summary.SkippedFiles++;
                summary.Files.Add(res);
                continue;
            }

            if (!ModLocaleRegistry.AreRequirementsMet(
                pack.RequiresAll,
                pack.RequiresAny,
                pack.RequiresModpackCompat,
                pack.RequiresLethalConfig,
                out string? skipReason))
            {
                res.Status = CustomFileStatus.Skipped;
                res.SkipReason = skipReason ?? "未满足前置模组条件";
                summary.SkippedFiles++;
                summary.Files.Add(res);
                continue;
            }

            // Record non-fatal warnings/errors ONLY for active packs so disabled/skipped packs never pollute Toast alerts.
            for (int j = 0; j < pack.Issues.Count; j++)
                summary.Issues.Add(pack.Issues[j]);
            summary.ErrorIssueCount += packErrors;

            int added = 0;
            foreach (var kv in pack.Exact)
            {
                if (string.IsNullOrEmpty(kv.Value)) continue;
                string v = convertToTraditional ? ChineseVariantConverter.ToTraditional(kv.Value) : kv.Value;
                exact[kv.Key] = v;
                added++;
            }

            foreach (var kv in pack.Actions)
            {
                if (string.IsNullOrEmpty(kv.Value)) continue;
                string v = convertToTraditional ? ChineseVariantConverter.ToTraditional(kv.Value) : kv.Value;
                actions[kv.Key] = v;
                added++;
            }

            foreach (var kv in pack.Moons)
            {
                if (string.IsNullOrEmpty(kv.Value)) continue;
                string v = convertToTraditional ? ChineseVariantConverter.ToTraditional(kv.Value) : kv.Value;
                customMoons[kv.Key] = v;
                added++;
            }

            for (int r = 0; r < pack.LineRegexes.Count; r++)
            {
                var (pat, rep) = pack.LineRegexes[r];
                string v = convertToTraditional ? ChineseVariantConverter.ToTraditional(rep) : rep;
                upsertLineRegex(lineRegexes, pat, v, true);
                added++;
            }

            for (int r = 0; r < pack.MultilineRegexes.Count; r++)
            {
                var (pat, rx, rep) = pack.MultilineRegexes[r];
                string v = convertToTraditional ? ChineseVariantConverter.ToTraditional(rep) : rep;
                upsertMultilineRegex(multilineRegexes, pat, rx, v, true);
                added++;
            }

            res.Status = CustomFileStatus.Loaded;
            res.EntryCount = added;
            res.HasPartialErrors = packErrors > 0;
            if (packErrors > 0)
                summary.ErrorFiles++;
            summary.LoadedFiles++;
            summary.TotalEntries += added;
            summary.EmptyEntries += pack.EmptyValueCount;
            if (pack.Source == CustomPackSource.PluginAddon)
                summary.PluginAddonFiles++;
            else
                summary.UserCustomFiles++;
            summary.Files.Add(res);
        }
    }

    private static void CollectFiles(string rootDir, CustomPackSource source, bool includeTw, List<DiscoveredFile> output)
    {
        string rootLabel = source == CustomPackSource.PluginAddon
            ? BuildAddonLabel(rootDir)
            : "custom";

        CollectRecursive(rootDir, rootDir, rootLabel, source, depth: 0, inTwFolder: false, includeTw, output);
    }

    private static string BuildAddonLabel(string rootDir)
    {
        try
        {
            var cur = new DirectoryInfo(rootDir);
            var p1 = cur.Parent; // LethalChinese
            var p2 = p1?.Parent; // <AddonPluginFolder>
            if (p2 != null)
                return $"addon:{p2.Name}";
        }
        catch { }
        return "addon";
    }

    private static void CollectRecursive(
        string rootDir,
        string currentDir,
        string rootLabel,
        CustomPackSource source,
        int depth,
        bool inTwFolder,
        bool includeTw,
        List<DiscoveredFile> output)
    {
        if (depth > 2)
            return;

        string[] files;
        try { files = Directory.GetFiles(currentDir); }
        catch { return; }

        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < files.Length; i++)
        {
            string f = files[i];
            string name = Path.GetFileName(f);
            if (ShouldIgnoreFileName(name))
                continue;

            string ext = Path.GetExtension(name);
            if (!ext.Equals(".json", StringComparison.OrdinalIgnoreCase) &&
                !ext.Equals(".cfg", StringComparison.OrdinalIgnoreCase))
                continue;

            string rel = f.Substring(rootDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Replace('\\', '/');
            output.Add(new DiscoveredFile
            {
                Source = source,
                FullPath = f,
                DisplayPath = rootLabel + "/" + rel,
                IsTraditionalOverride = inTwFolder
            });
        }

        string[] subDirs;
        try { subDirs = Directory.GetDirectories(currentDir); }
        catch { return; }

        Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < subDirs.Length; i++)
        {
            string sub = subDirs[i];
            string dirName = Path.GetFileName(sub);
            if (string.IsNullOrEmpty(dirName) ||
                dirName.StartsWith("_", StringComparison.Ordinal) ||
                dirName.StartsWith(".", StringComparison.Ordinal))
                continue;

            bool isTwDir = dirName.Equals("zh-TW", StringComparison.OrdinalIgnoreCase);
            if (isTwDir)
            {
                // zh-TW/ override folder does not consume the 2-level module subfolder depth budget.
                if (includeTw && !inTwFolder)
                    CollectRecursive(rootDir, sub, rootLabel, source, depth, inTwFolder: true, includeTw, output);
                continue;
            }

            if (depth >= 2)
                continue;

            CollectRecursive(rootDir, sub, rootLabel, source, depth + 1, inTwFolder, includeTw, output);
        }
    }

    private static bool ShouldIgnoreFileName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return true;
        if (name.StartsWith("_", StringComparison.Ordinal) || name.StartsWith(".", StringComparison.Ordinal))
            return true;
        return name.EndsWith(".example", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) ||
               name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase);
    }

    private static ParsedCustomPack ParseFile(DiscoveredFile df, TimeSpan regexTimeout, Func<string, bool> isKnownSlowRegex)
    {
        var pack = new ParsedCustomPack
        {
            Source = df.Source,
            FullPath = df.FullPath,
            DisplayPath = df.DisplayPath,
            IsTraditionalOverride = df.IsTraditionalOverride,
            Priority = df.Source == CustomPackSource.UserCustom ? 100 : 0
        };

        try
        {
            string ext = Path.GetExtension(df.FullPath);
            if (ext.Equals(".json", StringComparison.OrdinalIgnoreCase))
                ParseCustomJson(pack, regexTimeout, isKnownSlowRegex);
            else
                ParseCustomCfg(pack, regexTimeout, isKnownSlowRegex);
        }
        catch (Exception ex)
        {
            pack.HasFatalError = true;
            pack.Issues.Add(new CustomLocaleIssue
            {
                File = df.DisplayPath,
                Line = 1,
                Column = 1,
                IsError = true,
                Message = $"读取失败：{ex.Message}"
            });
        }

        return pack;
    }

    private static void ParseCustomCfg(ParsedCustomPack pack, TimeSpan regexTimeout, Func<string, bool> isKnownSlowRegex)
    {
        bool scopeActive = true;
        int sectionMode = 0; // 0 = entries, 1 = actions, 2 = moons
        int lineNum = 0;

        foreach (string rawLine in File.ReadLines(pack.FullPath, Encoding.UTF8))
        {
            lineNum++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal))
                continue;

            if (line[0] == '#')
            {
                ParseCfgDirective(line, lineNum, pack, ref scopeActive, ref sectionMode);
                continue;
            }

            if (!scopeActive)
                continue;

            int eq = FindUnescapedEquals(line);
            if (eq <= 0)
            {
                pack.Issues.Add(new CustomLocaleIssue
                {
                    File = pack.DisplayPath,
                    Line = lineNum,
                    Column = 1,
                    IsError = false,
                    Message = "CFG 行格式无效（应为 原文=译文），已忽略此行。"
                });
                continue;
            }

            string key = UnescapeCfg(line.Substring(0, eq));
            string val = eq < line.Length - 1 ? UnescapeCfg(line.Substring(eq + 1)) : string.Empty;
            if (string.IsNullOrEmpty(val))
            {
                pack.EmptyValueCount++;
                continue;
            }

            if (sectionMode == 1)
            {
                pack.Actions[key] = val;
            }
            else if (sectionMode == 2)
            {
                pack.Moons[key] = val;
            }
            else if (key.StartsWith("sr:", StringComparison.Ordinal) && key.Length > 3)
            {
                AddValidatedRegex(pack, StripOuterQuotes(key.Substring(3)), val, isMultiline: true, lineNum, 1, regexTimeout, isKnownSlowRegex);
            }
            else if (key.StartsWith("r:", StringComparison.Ordinal) && key.Length > 2)
            {
                string pat = StripOuterQuotes(key.Substring(2));
                bool multi = pat.IndexOf('\n') >= 0 || pat.IndexOf("\\n", StringComparison.Ordinal) >= 0;
                AddValidatedRegex(pack, pat, val, isMultiline: multi, lineNum, 1, regexTimeout, isKnownSlowRegex);
            }
            else
            {
                pack.Exact[key] = val;
            }
        }
    }

    private static void ParseCfgDirective(string line, int lineNum, ParsedCustomPack pack, ref bool scopeActive, ref int sectionMode)
    {
        if (TryDirective(line, "# @name:", out string v))
            pack.Name = v;
        else if (TryDirective(line, "# @enabled:", out v))
            pack.Enabled = !v.Equals("false", StringComparison.OrdinalIgnoreCase) && v != "0";
        else if (TryDirective(line, "# @priority:", out v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int prio))
            pack.Priority = prio;
        else if (TryDirective(line, "# @requires-modpack:", out v))
            pack.RequiresModpackCompat = v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1";
        else if (TryDirective(line, "# @requires-lethalconfig:", out v))
            pack.RequiresLethalConfig = v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1";
        else if (TryDirective(line, "# @requires-all:", out v))
        {
            foreach (string part in v.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                pack.RequiresAll.Add(part.Trim());
        }
        else if (TryDirective(line, "# @requires-any:", out v))
        {
            foreach (string part in v.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                pack.RequiresAny.Add(part.Trim());
        }
        else if (TryDirective(line, "# @requires:", out v))
        {
            var parts = v.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
                pack.RequiresAll.Add(parts[0].Trim());
            else
            {
                foreach (string part in parts)
                    pack.RequiresAny.Add(part.Trim());
            }
        }
        else if (TryDirective(line, "# @section:", out v))
        {
            if (v.Equals("actions", StringComparison.OrdinalIgnoreCase))
                sectionMode = 1;
            else if (v.Equals("moons", StringComparison.OrdinalIgnoreCase))
                sectionMode = 2;
            else
                sectionMode = 0;
        }
        else if (TryDirective(line, "# @scope:", out v))
        {
            scopeActive = ModLocaleRegistry.IsScopeActive(v);
        }
        else if (TryDirective(line, "# @author:", out _) ||
                 TryDirective(line, "# @version:", out _) ||
                 TryDirective(line, "# @description:", out _) ||
                 TryDirective(line, "# @note:", out _))
        {
            // Recognized metadata comments
        }
        else if (line.StartsWith("# @", StringComparison.Ordinal))
        {
            pack.Issues.Add(new CustomLocaleIssue
            {
                File = pack.DisplayPath,
                Line = lineNum,
                Column = 1,
                IsError = false,
                Message = $"未识别的 CFG 指令头，已忽略：{line}"
            });
        }
    }

    private static bool TryDirective(string line, string prefix, out string value)
    {
        if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            value = line.Substring(prefix.Length).Trim();
            return true;
        }
        value = string.Empty;
        return false;
    }

    private static void AddValidatedRegex(
        ParsedCustomPack pack,
        string pat,
        string val,
        bool isMultiline,
        int line,
        int col,
        TimeSpan regexTimeout,
        Func<string, bool> isKnownSlowRegex)
    {
        if (string.IsNullOrEmpty(pat))
            return;

        if (isKnownSlowRegex(pat))
        {
            pack.Issues.Add(new CustomLocaleIssue
            {
                File = pack.DisplayPath,
                Line = line,
                Column = col,
                IsError = false,
                Message = $"跳过高回溯风险正则：{pat}"
            });
            return;
        }

        try
        {
            var opts = isMultiline ? (RegexOptions.IgnoreCase | RegexOptions.Singleline) : RegexOptions.IgnoreCase;
            var rx = new Regex(pat, opts, regexTimeout);
            if (isMultiline)
                pack.MultilineRegexes.Add((pat, rx, val));
            else
                pack.LineRegexes.Add((pat, val));
        }
        catch (Exception ex)
        {
            pack.Issues.Add(new CustomLocaleIssue
            {
                File = pack.DisplayPath,
                Line = line,
                Column = col,
                IsError = true,
                Message = $"正则语法错误「{pat}」：{ex.Message}"
            });
        }
    }

    // -----------------------------------------------------------------------
    // Strict zero-dependency JSON parser with exact Line:Col diagnostics
    // -----------------------------------------------------------------------
    private struct JsonReader
    {
        public readonly string Text;
        public int Pos;
        public int Line;
        public int Col;

        public JsonReader(string text)
        {
            Text = text;
            Pos = 0;
            Line = 1;
            Col = 1;
            // Strip optional UTF-8 BOM
            if (text.Length > 0 && text[0] == '\uFEFF')
                Pos = 1;
        }

        public bool Eof => Pos >= Text.Length;
        public char Peek => Pos < Text.Length ? Text[Pos] : '\0';

        public char Next()
        {
            char c = Text[Pos++];
            if (c == '\n')
            {
                Line++;
                Col = 1;
            }
            else if (c != '\r')
            {
                Col++;
            }
            return c;
        }

        public void SkipWs()
        {
            while (Pos < Text.Length)
            {
                char c = Text[Pos];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                    Next();
                else
                    break;
            }
        }
    }

    private sealed class JsonSyntaxException : Exception
    {
        public readonly int Line;
        public readonly int Column;
        public JsonSyntaxException(int line, int col, string message) : base(message)
        {
            Line = line;
            Column = col;
        }
    }

    private static void ParseCustomJson(ParsedCustomPack pack, TimeSpan regexTimeout, Func<string, bool> isKnownSlowRegex)
    {
        string text = File.ReadAllText(pack.FullPath, Encoding.UTF8);
        var r = new JsonReader(text);
        bool isControlActionsFile = Path.GetFileName(pack.FullPath)
            .Equals("control-actions.json", StringComparison.OrdinalIgnoreCase);

        try
        {
            r.SkipWs();
            if (r.Eof || r.Peek != '{')
                throw new JsonSyntaxException(r.Line, r.Col, "JSON 根节点必须是对象 `{ ... }`");

            object? rootObj = ReadJsonValue(ref r, depth: 0);
            r.SkipWs();
            if (!r.Eof)
                throw new JsonSyntaxException(r.Line, r.Col, $"JSON 结尾后存在多余字符 '{r.Peek}'");

            if (rootObj is not List<(string Key, object? Val, int Line, int Col)> rootEntries)
                throw new JsonSyntaxException(1, 1, "JSON 根节点必须是对象 `{ ... }`");

            // Pass 1: parse _meta first if present
            for (int i = 0; i < rootEntries.Count; i++)
            {
                if (rootEntries[i].Key == "_meta" && rootEntries[i].Val is List<(string, object?, int, int)> metaProps)
                    ApplyMetaObject(metaProps, pack);
            }

            // Pass 2: load entries, actions, regex, multilineRegex, flat keys, and human-readable nested groups
            for (int i = 0; i < rootEntries.Count; i++)
            {
                var (key, val, line, col) = rootEntries[i];
                if (key == "_meta" || key == "_comment" || key == "_note")
                    continue;

                if (val is string sVal)
                {
                    if (string.IsNullOrEmpty(sVal))
                    {
                        pack.EmptyValueCount++;
                        continue;
                    }
                    string normKey = NormalizeNewlines(key);
                    if (isControlActionsFile)
                        pack.Actions[normKey] = sVal;
                    else
                        pack.Exact[normKey] = sVal;
                }
                else if (val is List<(string, object?, int, int)> childObj)
                {
                    if (key == "entries")
                    {
                        LoadNestedEntriesObject(childObj, pack, isControlActionsFile ? pack.Actions : pack.Exact, depth: 0);
                    }
                    else if (key == "actions")
                    {
                        LoadNestedEntriesObject(childObj, pack, pack.Actions, depth: 0);
                    }
                    else if (key == "moons")
                    {
                        LoadNestedEntriesObject(childObj, pack, pack.Moons, depth: 0);
                    }
                    else if (key == "regex")
                    {
                        LoadRegexObject(childObj, pack, isMultiline: false, regexTimeout, isKnownSlowRegex);
                    }
                    else if (key == "multilineRegex")
                    {
                        LoadRegexObject(childObj, pack, isMultiline: true, regexTimeout, isKnownSlowRegex);
                    }
                    else if (key.StartsWith("@requires:", StringComparison.OrdinalIgnoreCase) ||
                             key.StartsWith("@scope:", StringComparison.OrdinalIgnoreCase))
                    {
                        if (ModLocaleRegistry.IsScopeActive(key))
                            LoadNestedEntriesObject(childObj, pack, isControlActionsFile ? pack.Actions : pack.Exact, depth: 0);
                    }
                    else
                    {
                        // Any other top-level object is treated as a friendly human grouping section
                        // (e.g. { "UI": { ... }, "Items": { ... } }) rather than silently skipped!
                        LoadNestedEntriesObject(childObj, pack, isControlActionsFile ? pack.Actions : pack.Exact, depth: 0);
                    }
                }
                else
                {
                    pack.Issues.Add(new CustomLocaleIssue
                    {
                        File = pack.DisplayPath,
                        Line = line,
                        Column = col,
                        IsError = false,
                        Message = $"跳过非字符串/对象字段「{key}」"
                    });
                }
            }
        }
        catch (JsonSyntaxException jex)
        {
            pack.HasFatalError = true;
            pack.Issues.Add(new CustomLocaleIssue
            {
                File = pack.DisplayPath,
                Line = jex.Line,
                Column = jex.Column,
                IsError = true,
                Message = $"JSON 语法错误：{jex.Message}"
            });
        }
    }

    private static void ApplyMetaObject(List<(string Key, object? Val, int Line, int Col)> props, ParsedCustomPack pack)
    {
        for (int i = 0; i < props.Count; i++)
        {
            var (k, v, _, _) = props[i];
            switch (k.ToLowerInvariant())
            {
                case "name":
                    if (v is string s) pack.Name = s.Trim();
                    break;
                case "enabled":
                    if (v is bool b) pack.Enabled = b;
                    break;
                case "priority":
                    if (v is double d) pack.Priority = (int)d;
                    break;
                case "requiresmodpackcompat":
                    if (v is bool rm) pack.RequiresModpackCompat = rm;
                    break;
                case "requireslethalconfig":
                    if (v is bool rl) pack.RequiresLethalConfig = rl;
                    break;
                case "requires":
                    AddStringOrList(v, pack.RequiresAll);
                    break;
                case "requiresany":
                    AddStringOrList(v, pack.RequiresAny);
                    break;
            }
        }
    }

    private static void AddStringOrList(object? v, List<string> target)
    {
        if (v is string s && !string.IsNullOrWhiteSpace(s))
        {
            target.Add(s.Trim());
        }
        else if (v is List<object?> arr)
        {
            for (int i = 0; i < arr.Count; i++)
            {
                if (arr[i] is string item && !string.IsNullOrWhiteSpace(item))
                    target.Add(item.Trim());
            }
        }
    }

    private static void LoadNestedEntriesObject(
        List<(string Key, object? Val, int Line, int Col)> props,
        ParsedCustomPack pack,
        Dictionary<string, string> target,
        int depth)
    {
        if (depth > 4)
            return;

        for (int i = 0; i < props.Count; i++)
        {
            var (k, v, line, col) = props[i];
            if (k == "_comment" || k == "_note")
                continue;

            if (v is string s)
            {
                if (string.IsNullOrEmpty(s))
                {
                    pack.EmptyValueCount++;
                    continue;
                }
                target[NormalizeNewlines(k)] = s;
            }
            else if (v is List<(string, object?, int, int)> nested)
            {
                if (k.StartsWith("@requires:", StringComparison.OrdinalIgnoreCase) ||
                    k.StartsWith("@scope:", StringComparison.OrdinalIgnoreCase))
                {
                    if (ModLocaleRegistry.IsScopeActive(k))
                        LoadNestedEntriesObject(nested, pack, target, depth + 1);
                }
                else
                {
                    LoadNestedEntriesObject(nested, pack, target, depth + 1);
                }
            }
            else
            {
                pack.Issues.Add(new CustomLocaleIssue
                {
                    File = pack.DisplayPath,
                    Line = line,
                    Column = col,
                    IsError = false,
                    Message = $"跳过无效译文值「{k}」（应为字符串）"
                });
            }
        }
    }

    private static void LoadRegexObject(
        List<(string Key, object? Val, int Line, int Col)> props,
        ParsedCustomPack pack,
        bool isMultiline,
        TimeSpan regexTimeout,
        Func<string, bool> isKnownSlowRegex)
    {
        for (int i = 0; i < props.Count; i++)
        {
            var (k, v, line, col) = props[i];
            if (k == "_comment" || k == "_note")
                continue;
            if (v is not string s)
            {
                pack.Issues.Add(new CustomLocaleIssue
                {
                    File = pack.DisplayPath,
                    Line = line,
                    Column = col,
                    IsError = false,
                    Message = $"跳过非字符串正则替换「{k}」"
                });
                continue;
            }
            if (string.IsNullOrEmpty(s))
            {
                pack.EmptyValueCount++;
                continue;
            }
            bool effectiveMultiline = isMultiline;
            if (!isMultiline && (k.IndexOf('\n') >= 0 || k.IndexOf("\\n", StringComparison.Ordinal) >= 0))
            {
                effectiveMultiline = true;
                pack.Issues.Add(new CustomLocaleIssue
                {
                    File = pack.DisplayPath,
                    Line = line,
                    Column = col,
                    IsError = false,
                    Message = $"单行 regex 包含换行符，已自动提升为 multilineRegex（建议改放 multilineRegex 块）：{k}"
                });
            }
            AddValidatedRegex(pack, k, s, effectiveMultiline, line, col, regexTimeout, isKnownSlowRegex);
        }
    }

    private static object? ReadJsonValue(ref JsonReader r, int depth)
    {
        if (depth > 16)
            throw new JsonSyntaxException(r.Line, r.Col, "JSON 嵌套层级过深（超过 16 层）");

        r.SkipWs();
        if (r.Eof)
            throw new JsonSyntaxException(r.Line, r.Col, "文件意外结束，缺少值");

        char c = r.Peek;
        return c switch
        {
            '{' => ReadJsonObject(ref r, depth + 1),
            '[' => ReadJsonArray(ref r, depth + 1),
            '"' => ReadJsonStringStrict(ref r),
            't' => ReadLiteral(ref r, "true", true),
            'f' => ReadLiteral(ref r, "false", false),
            'n' => ReadLiteral(ref r, "null", null),
            '-' or >= '0' and <= '9' => ReadJsonNumber(ref r),
            '/' => throw new JsonSyntaxException(r.Line, r.Col, "标准 JSON 不支持 `//` 或 `/*` 注释，请改用 `\"_comment\": \"...\"`"),
            _ => throw new JsonSyntaxException(r.Line, r.Col, $"遇到意外字符 '{c}'（请检查是否漏了引号或逗号）")
        };
    }

    private static List<(string Key, object? Val, int Line, int Col)> ReadJsonObject(ref JsonReader r, int depth)
    {
        var list = new List<(string, object?, int, int)>();
        r.Next(); // '{'
        r.SkipWs();
        if (r.Peek == '}')
        {
            r.Next();
            return list;
        }

        while (true)
        {
            r.SkipWs();
            if (r.Eof)
                throw new JsonSyntaxException(r.Line, r.Col, "对象缺少闭合的 `}`");
            if (r.Peek == '}')
                throw new JsonSyntaxException(r.Line, r.Col, "最后一个条目后面多写了尾随逗号 `,`");
            if (r.Peek != '"')
                throw new JsonSyntaxException(r.Line, r.Col, $"对象的键名必须用双引号包围，当前字符为 '{r.Peek}'");

            int kLine = r.Line;
            int kCol = r.Col;
            string key = ReadJsonStringStrict(ref r);
            r.SkipWs();
            if (r.Eof || r.Peek != ':')
                throw new JsonSyntaxException(r.Line, r.Col, $"键名 \"{key}\" 后面缺少冒号 `:`");
            r.Next(); // ':'

            object? val = ReadJsonValue(ref r, depth);
            list.Add((key, val, kLine, kCol));

            r.SkipWs();
            if (r.Eof)
                throw new JsonSyntaxException(r.Line, r.Col, "对象缺少闭合的 `}`");
            if (r.Peek == ',')
            {
                r.Next();
                continue;
            }
            if (r.Peek == '}')
            {
                r.Next();
                return list;
            }
            throw new JsonSyntaxException(r.Line, r.Col, $"条目后缺少逗号 `,` 或闭合 `}}`，当前字符为 '{r.Peek}'");
        }
    }

    private static List<object?> ReadJsonArray(ref JsonReader r, int depth)
    {
        var list = new List<object?>();
        r.Next(); // '['
        r.SkipWs();
        if (r.Peek == ']')
        {
            r.Next();
            return list;
        }

        while (true)
        {
            r.SkipWs();
            if (r.Eof)
                throw new JsonSyntaxException(r.Line, r.Col, "数组缺少闭合的 `]`");
            if (r.Peek == ']')
                throw new JsonSyntaxException(r.Line, r.Col, "数组末尾多写了尾随逗号 `,`");

            list.Add(ReadJsonValue(ref r, depth));
            r.SkipWs();
            if (r.Eof)
                throw new JsonSyntaxException(r.Line, r.Col, "数组缺少闭合的 `]`");
            if (r.Peek == ',')
            {
                r.Next();
                continue;
            }
            if (r.Peek == ']')
            {
                r.Next();
                return list;
            }
            throw new JsonSyntaxException(r.Line, r.Col, $"数组元素后缺少逗号 `,` 或闭合 `]`，当前字符为 '{r.Peek}'");
        }
    }

    private static string ReadJsonStringStrict(ref JsonReader r)
    {
        int startLine = r.Line;
        int startCol = r.Col;
        r.Next(); // '"'
        var sb = new StringBuilder();
        while (!r.Eof)
        {
            char c = r.Next();
            if (c == '"')
                return sb.ToString();
            if (c == '\n' || c == '\r')
                throw new JsonSyntaxException(r.Line, r.Col, "字符串内不能直接换行，请写成 `\\n`（或检查是否漏了闭合引号）");
            if (c < 0x20)
                throw new JsonSyntaxException(r.Line, r.Col, $"字符串内包含未转义控制字符 0x{(int)c:X2}");
            if (c == '\\')
            {
                if (r.Eof)
                    throw new JsonSyntaxException(r.Line, r.Col, "转义符 `\\` 后文件意外结束");
                char esc = r.Next();
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (r.Pos + 4 > r.Text.Length)
                            throw new JsonSyntaxException(r.Line, r.Col, "不完整的 `\\uXXXX` 转义");
                        string hex = r.Text.Substring(r.Pos, 4);
                        if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                            throw new JsonSyntaxException(r.Line, r.Col, $"无效的 `\\u{hex}` 十六进制转义");
                        for (int k = 0; k < 4; k++) r.Next();
                        sb.Append((char)code);
                        break;
                    default:
                        throw new JsonSyntaxException(r.Line, r.Col, $"无效的 JSON 转义序列 `\\{esc}`（反斜杠本身请写成 `\\\\`）");
                }
            }
            else
            {
                sb.Append(c);
            }
        }
        throw new JsonSyntaxException(startLine, startCol, "字符串缺少闭合双引号 `\"`");
    }

    private static object? ReadLiteral(ref JsonReader r, string literal, object? result)
    {
        int line = r.Line, col = r.Col;
        for (int i = 0; i < literal.Length; i++)
        {
            if (r.Eof || r.Next() != literal[i])
                throw new JsonSyntaxException(line, col, $"无法识别的字面量，预期为 `{literal}`");
        }
        return result;
    }

    private static double ReadJsonNumber(ref JsonReader r)
    {
        int start = r.Pos;
        int line = r.Line, col = r.Col;
        if (r.Peek == '-') r.Next();
        while (!r.Eof && ((r.Peek >= '0' && r.Peek <= '9') || r.Peek == '.' || r.Peek == 'e' || r.Peek == 'E' || r.Peek == '+' || r.Peek == '-'))
            r.Next();
        string raw = r.Text.Substring(start, r.Pos - start);
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
            throw new JsonSyntaxException(line, col, $"无效的数字 `{raw}`");
        return d;
    }

    private static void WriteDiagnosticReport(string customDir, bool traditional, CustomLocaleLoadSummary summary)
    {
        try
        {
            var sb = new StringBuilder(1024);
            sb.AppendLine("============================================================");
            sb.AppendLine("  LethalChinese 自定义与扩展词库 · 加载诊断报告");
            sb.AppendLine("============================================================");
            sb.AppendLine($"时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"当前语言：{(traditional ? "繁體中文 (zh-TW)" : "简体中文 (zh-CN)")}");
            sb.AppendLine($"汇总：已加载 {summary.LoadedFiles} 个文件（+{summary.TotalEntries} 条；第三方插件扩展 {summary.PluginAddonFiles} 个 / 玩家自定义 {summary.UserCustomFiles} 个），按条件跳过 {summary.SkippedFiles} 个，语法错误 {summary.ErrorFiles} 个，留空未填条目 {summary.EmptyEntries} 条。");
            sb.AppendLine();

            if (summary.Issues.Count > 0)
            {
                sb.AppendLine("【错误与警告明细】");
                for (int i = 0; i < summary.Issues.Count; i++)
                {
                    var iss = summary.Issues[i];
                    string tag = iss.IsError ? "ERROR" : "WARN";
                    sb.AppendLine($"  [{tag}] {iss.File}:第 {iss.Line} 行 第 {iss.Column} 列 -> {iss.Message}");
                }
                sb.AppendLine();
            }

            if (summary.Files.Count == 0)
            {
                sb.AppendLine("【文件清单】当前未检测到活跃的自定义或第三方扩展词库文件。");
                sb.AppendLine("提示：把 .json 或 .cfg 放入本目录（去掉 .example 后缀）后点击「重载词库」即可生效。");
            }
            else
            {
                sb.AppendLine("【文件清单】");
                for (int i = 0; i < summary.Files.Count; i++)
                {
                    var f = summary.Files[i];
                    string state = f.Status switch
                    {
                        CustomFileStatus.Loaded => $"已加载 (+{f.EntryCount} 条{(f.EmptyValueCount > 0 ? $"，跳过 {f.EmptyValueCount} 条空值" : "")}{(f.HasPartialErrors ? "，但含部分正则错误" : "")})",
                        CustomFileStatus.Skipped => $"已跳过 ({f.SkipReason})",
                        _ => $"加载失败 ({f.SkipReason})"
                    };
                    string twTag = f.IsTraditionalOverride ? " [繁中专覆]" : "";
                    sb.AppendLine($"  - [{f.Priority}] {f.DisplayPath}{twTag} | {f.PackName} -> {state}");
                }
            }

            string path = Path.Combine(customDir, DiagnosticReportFileName);
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        catch
        {
            // Never break locale loading if diagnostic file write fails (e.g. read-only folder).
        }
    }

    private static string NormalizeNewlines(string s)
        => s.IndexOf('\r') >= 0 ? s.Replace("\r\n", "\n").Replace('\r', '\n') : s;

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

    private static string UnescapeCfg(string s)
        => s.Replace("\\=", "=").Replace("\\n", "\n").Replace("\\r", "\r");
}
