using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using LethalChinese.Config;
using LethalChinese.Fonts;
using LethalChinese.Localization;

namespace LethalChinese.Compat;

/// <summary>
/// Hooks Terminal.ParsePlayerSentence (Prefix + Finalizer) to translate Chinese and Pinyin-initials
/// player commands into standard English commands right before vanilla/mod terminal parsing runs.
/// Never mutates TerminalNodesList, Item.itemName, SelectableLevel.PlanetName, or network state.
/// </summary>
internal static class TerminalChineseCommandCompat
{
    private readonly struct RewriteState
    {
        public readonly bool Rewrote;
        public readonly string OriginalText;
        public readonly int OriginalTextAdded;
        public readonly string RewrittenText;

        public RewriteState(string originalText, int originalTextAdded, string rewrittenText)
        {
            Rewrote = true;
            OriginalText = originalText;
            OriginalTextAdded = originalTextAdded;
            RewrittenText = rewrittenText;
        }
    }

    private static readonly Regex MoonNumberPrefixRegex = new(@"^\s*(-?\d+(?:-\d+)?)[\s\-]+(.+)$", RegexOptions.None);
    private static readonly Regex ParenChineseRegex = new(@"[(（]([^()（）]+)[)）]\s*$", RegexOptions.None);

    private static int _cachedTerminalId;
    private static int _cachedLocaleHash;
    private static bool _reloadSubscribed;
    private static HashSet<string> _cachedKeywords = new(StringComparer.OrdinalIgnoreCase);
    private static List<DynamicTerminalEntry> _cachedItems = new();
    private static List<DynamicTerminalEntry> _cachedMoons = new();
    private static List<DynamicTerminalEntry> _cachedCreatures = new();

    public static void Install(Harmony harmony)
    {
        try
        {
            var parseMethod = typeof(Terminal).GetMethod(
                "ParsePlayerSentence",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (parseMethod == null)
                return;

            var pre = new HarmonyMethod(typeof(TerminalChineseCommandCompat), nameof(ParsePlayerSentencePrefix))
            {
                priority = Priority.High
            };
            var fin = new HarmonyMethod(typeof(TerminalChineseCommandCompat), nameof(ParsePlayerSentenceFinalizer));
            harmony.Patch(parseMethod, prefix: pre, finalizer: fin);
            if (!_reloadSubscribed)
            {
                _reloadSubscribed = true;
                LocalizationEngine.OnReloaded += ClearCache;
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[TerminalCmd] Hook install skipped: {ex.Message}");
        }
    }

    public static void EnsureTerminalInputFont(Terminal? terminal)
    {
        if (terminal?.screenText?.textComponent != null)
            FontEngine.EnsureFontAssetHasChineseFallback(terminal.screenText.textComponent.font);
    }

    public static void ClearCache()
    {
        _cachedTerminalId = 0;
        _cachedLocaleHash = 0;
        _cachedKeywords.Clear();
        _cachedItems.Clear();
        _cachedMoons.Clear();
        _cachedCreatures.Clear();
    }

    private static void ParsePlayerSentencePrefix(Terminal __instance, out RewriteState __state)
    {
        __state = default;
        if (Plugin.IsShuttingDown || __instance == null || __instance.screenText == null)
            return;

        bool enableZh = LethalChineseConfig.IsChineseTerminalCommandsEnabled;
        bool enablePy = LethalChineseConfig.IsPinyinInitialsCommandsEnabled;
        if (!enableZh && !enablePy)
            return;

        int added = __instance.textAdded;
        string full = __instance.screenText.text;
        if (added <= 0 || string.IsNullOrEmpty(full) || added > full.Length)
            return;

        string rawInput = full.Substring(full.Length - added);
        if (!enablePy && !ChinesePinyinHelper.ContainsCjk(rawInput))
            return;

        var ctx = BuildContext(__instance);
        if (!TerminalChineseCommands.TryTranslate(rawInput, ctx, enableZh, enablePy, out string englishCmd))
            return;

        if (string.Equals(rawInput.Trim(), englishCmd, StringComparison.OrdinalIgnoreCase))
            return;

        string prefix = full.Substring(0, full.Length - added);
        string rewritten = prefix + englishCmd;
        __state = new RewriteState(full, added, rewritten);
        __instance.screenText.SetTextWithoutNotify(rewritten);
        __instance.textAdded = englishCmd.Length;
    }

    private static Exception? ParsePlayerSentenceFinalizer(Terminal __instance, RewriteState __state, Exception? __exception)
    {
        if (__state.Rewrote && __instance != null && __instance.screenText != null)
        {
            // Restore the player's original typed suffix only if ParsePlayerSentence itself didn't replace screenText.
            if (string.Equals(__instance.screenText.text, __state.RewrittenText, StringComparison.Ordinal))
            {
                __instance.screenText.SetTextWithoutNotify(__state.OriginalText);
                __instance.textAdded = __state.OriginalTextAdded;
            }
        }
        return __exception;
    }

    private static TerminalCommandContext BuildContext(Terminal terminal)
    {
        int tid = terminal.GetInstanceID();
        int locHash = unchecked(
            (LocalizationEngine.ReloadVersion * 7919) ^
            (LocalizationEngine.ExactCount * 397) ^
            (LethalChineseConfig.IsTraditional ? 1 : 0));
        if (tid != _cachedTerminalId || locHash != _cachedLocaleHash)
        {
            RebuildDynamicIndex(terminal);
            _cachedTerminalId = tid;
            _cachedLocaleHash = locHash;
        }

        return new TerminalCommandContext
        {
            IsOverrideOptions = terminal.currentNode != null && terminal.currentNode.overrideOptions,
            ExistingKeywords = _cachedKeywords,
            DynamicItems = _cachedItems,
            DynamicMoons = _cachedMoons,
            DynamicCreatures = _cachedCreatures
        };
    }

    private static void RebuildDynamicIndex(Terminal terminal)
    {
        var keywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<DynamicTerminalEntry>(64);
        var moons = new List<DynamicTerminalEntry>(24);
        var creatures = new List<DynamicTerminalEntry>(32);

        try
        {
            var allKw = terminal.terminalNodes?.allKeywords;
            if (allKw != null)
            {
                for (int i = 0; i < allKw.Length; i++)
                {
                    var w = allKw[i]?.word;
                    if (!string.IsNullOrWhiteSpace(w))
                        keywords.Add(w!.Trim());
                }
            }
        }
        catch { }

        try
        {
            if (terminal.buyableItemsList != null)
            {
                for (int i = 0; i < terminal.buyableItemsList.Length; i++)
                {
                    var item = terminal.buyableItemsList[i];
                    if (item == null || string.IsNullOrWhiteSpace(item.itemName))
                        continue;
                    AddDynamicEntry(items, item.itemName.Trim(), item.itemName.Trim());
                }
            }

            if (terminal.buyableVehicles != null)
            {
                for (int i = 0; i < terminal.buyableVehicles.Length; i++)
                {
                    var v = terminal.buyableVehicles[i];
                    if (v == null || string.IsNullOrWhiteSpace(v.vehicleDisplayName))
                        continue;
                    AddDynamicEntry(items, v.vehicleDisplayName.Trim(), v.vehicleDisplayName.Trim());
                }
            }

            var unlockables = StartOfRound.Instance?.unlockablesList?.unlockables;
            if (unlockables != null)
            {
                for (int i = 0; i < unlockables.Count; i++)
                {
                    var u = unlockables[i];
                    if (u == null || string.IsNullOrWhiteSpace(u.unlockableName))
                        continue;
                    AddDynamicEntry(items, u.unlockableName.Trim(), u.unlockableName.Trim());
                }
            }
        }
        catch { }

        try
        {
            var levels = StartOfRound.Instance?.levels;
            if (levels != null)
            {
                for (int i = 0; i < levels.Length; i++)
                {
                    var lvl = levels[i];
                    if (lvl == null || string.IsNullOrWhiteSpace(lvl.PlanetName))
                        continue;

                    string rawPlanet = lvl.PlanetName.Trim();
                    string numTag = string.Empty;
                    string engName = rawPlanet;
                    var m = MoonNumberPrefixRegex.Match(rawPlanet);
                    if (m.Success)
                    {
                        numTag = m.Groups[1].Value;
                        engName = m.Groups[2].Value.Trim();
                    }

                    string localized = LocalizationEngine.TryLookupMoonChineseName(engName, out var knownMoonCn)
                        ? knownMoonCn
                        : ExtractChineseName(engName);
                    if (string.IsNullOrEmpty(localized) && !string.Equals(rawPlanet, engName, StringComparison.Ordinal))
                    {
                        localized = ExtractChineseName(rawPlanet);
                        if (!string.IsNullOrEmpty(localized) && !string.IsNullOrEmpty(numTag) &&
                            localized.StartsWith(numTag, StringComparison.Ordinal))
                        {
                            localized = localized.Substring(numTag.Length).TrimStart(' ', '-', '—');
                        }
                    }
                    string initials = ChinesePinyinHelper.GetInitials(localized);
                    moons.Add(new DynamicTerminalEntry(engName.ToLowerInvariant(), localized, initials, numTag));
                }
            }
        }
        catch { }

        try
        {
            if (terminal.enemyFiles != null)
            {
                for (int i = 0; i < terminal.enemyFiles.Count; i++)
                {
                    var ef = terminal.enemyFiles[i];
                    if (ef == null || string.IsNullOrWhiteSpace(ef.creatureName))
                        continue;

                    string rawCreature = ef.creatureName.Trim();
                    string engCreature = rawCreature;
                    int colorIdx = rawCreature.IndexOf("<color=", StringComparison.OrdinalIgnoreCase);
                    if (colorIdx > 0)
                        engCreature = rawCreature.Substring(0, colorIdx).Trim();

                    if (!string.IsNullOrEmpty(engCreature))
                        AddDynamicEntry(creatures, engCreature, engCreature);
                }
            }
        }
        catch { }

        _cachedKeywords = keywords;
        _cachedItems = items;
        _cachedMoons = moons;
        _cachedCreatures = creatures;
    }

    private static void AddDynamicEntry(List<DynamicTerminalEntry> list, string englishCmd, string lookupName)
    {
        string localized = ExtractChineseName(lookupName);
        if (string.IsNullOrEmpty(localized) || !ChinesePinyinHelper.ContainsCjk(localized))
            return;

        string initials = ChinesePinyinHelper.GetInitials(localized);
        list.Add(new DynamicTerminalEntry(englishCmd.ToLowerInvariant(), localized, initials));
    }

    private static string ExtractChineseName(string englishName)
    {
        string tr = LocalizationEngine.Translate(englishName);
        if (string.Equals(tr, englishName, StringComparison.Ordinal))
            return string.Empty;

        // If moon/item localized text uses "English (中文)" format, extract the Chinese label inside parentheses
        var paren = ParenChineseRegex.Match(tr);
        if (paren.Success && ChinesePinyinHelper.ContainsCjk(paren.Groups[1].Value))
            return paren.Groups[1].Value.Trim();

        return tr.Trim();
    }
}
