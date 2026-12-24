using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace LethalChinese.Localization;

/// <summary>
/// Fast-gate bucketed regex dispatcher for line-level dynamic rules.
/// Extracts required literal anchor tokens from each regex at load time so non-matching
/// strings skip 90%+ of regex evaluations, and performs single-pass Match + Result instead
/// of double-pass IsMatch + Replace.
/// </summary>
internal sealed class RegexRouter
{
    private sealed class RuleEntry
    {
        public readonly int Id;
        public readonly Regex Pattern;
        public readonly string Replacement;
        public readonly string? RequiredLiteral;
        public readonly char? RequiredFirstChar;
        public bool Disabled;

        public RuleEntry(int id, Regex pattern, string replacement, string? requiredLiteral, char? requiredFirstChar)
        {
            Id = id;
            Pattern = pattern;
            Replacement = replacement;
            RequiredLiteral = requiredLiteral;
            RequiredFirstChar = requiredFirstChar;
        }
    }

    private readonly List<RuleEntry> _allRules = new();
    private readonly Dictionary<char, List<RuleEntry>> _anchoredByFirstChar = new();
    private readonly List<RuleEntry> _unanchored = new();
    private int _indexedCount;

    public int TotalRules => _allRules.Count;
    public int IndexedRules => _indexedCount;
    public int GenericRules => _allRules.Count - _indexedCount;

    public void Add(string patternText, string replacement, TimeSpan timeout)
    {
        // Avoid RegexOptions.Compiled on startup to save 40-120 ms of IL emit and permanent dynamic assemblies.
        var rx = new Regex(patternText, RegexOptions.IgnoreCase, timeout);
        ExtractHints(patternText, out char? firstChar, out string? requiredLiteral);

        var entry = new RuleEntry(_allRules.Count, rx, replacement, requiredLiteral, firstChar);
        _allRules.Add(entry);

        if (firstChar.HasValue)
        {
            char key = char.ToLowerInvariant(firstChar.Value);
            if (!_anchoredByFirstChar.TryGetValue(key, out var bucket))
            {
                bucket = new List<RuleEntry>(4);
                _anchoredByFirstChar[key] = bucket;
            }
            bucket.Add(entry);
            _indexedCount++;
        }
        else
        {
            _unanchored.Add(entry);
            if (!string.IsNullOrEmpty(requiredLiteral))
                _indexedCount++;
        }
    }

    public bool TryTranslate(string input, out string translated)
    {
        translated = input;
        if (string.IsNullOrEmpty(input) || _allRules.Count == 0)
            return false;

        char firstLower = char.ToLowerInvariant(input[0]);
        if (_anchoredByFirstChar.TryGetValue(firstLower, out var firstBucket))
        {
            if (TryRunBucket(firstBucket, input, out translated))
                return true;
        }

        if (_unanchored.Count > 0 && TryRunBucket(_unanchored, input, out translated))
            return true;

        return false;
    }

    private static bool TryRunBucket(List<RuleEntry> bucket, string input, out string translated)
    {
        for (int i = 0; i < bucket.Count; i++)
        {
            var rule = bucket[i];
            if (rule.Disabled)
                continue;

            if (rule.RequiredLiteral != null &&
                input.IndexOf(rule.RequiredLiteral, StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            try
            {
                var match = rule.Pattern.Match(input);
                if (match.Success)
                {
                    // Match full-line or substring replacement identically to Regex.Replace while avoiding double scan.
                    if (match.Index == 0 && match.Length == input.Length)
                    {
                        translated = match.Result(rule.Replacement);
                    }
                    else
                    {
                        translated = rule.Pattern.Replace(input, rule.Replacement);
                    }
                    return true;
                }
            }
            catch (RegexMatchTimeoutException)
            {
                rule.Disabled = true;
            }
        }

        translated = input;
        return false;
    }

    /// <summary>
    /// Conservatively extracts a guaranteed first literal char (when pattern is ^-anchored
    /// without top-level alternation) and a guaranteed literal substring (when unambiguous).
    /// Conservative guarantees zero false negatives.
    /// </summary>
    internal static void ExtractHints(string pattern, out char? anchoredFirstChar, out string? requiredLiteral)
    {
        anchoredFirstChar = null;
        requiredLiteral = null;

        if (string.IsNullOrEmpty(pattern))
            return;

        // If the pattern has a top-level '|' outside parentheses/brackets, don't assume a single literal.
        if (HasTopLevelAlternation(pattern))
            return;

        // 1. Anchored leading literal character: ^ followed by non-quantified literal char
        if (pattern[0] == '^' && pattern.Length >= 2)
        {
            int pos = 1;
            if (TryReadGuaranteedLiteralChar(pattern, ref pos, out char c) &&
                !IsOptionalQuantifierAt(pattern, pos))
            {
                anchoredFirstChar = c;
            }
        }

        // 2. Longest guaranteed literal run at depth 0 (not followed by ?, *, or {0,...)
        string? best = null;
        var current = new StringBuilder();
        int parenDepth = 0;
        bool inCharClass = false;

        for (int i = 0; i < pattern.Length; i++)
        {
            char ch = pattern[i];
            if (inCharClass)
            {
                if (ch == '\\' && i + 1 < pattern.Length) { i++; continue; }
                if (ch == ']') inCharClass = false;
                continue;
            }

            if (ch == '[')
            {
                FlushBest(ref best, current);
                inCharClass = true;
                continue;
            }

            if (ch == '(')
            {
                FlushBest(ref best, current);
                parenDepth++;
                continue;
            }

            if (ch == ')')
            {
                FlushBest(ref best, current);
                if (parenDepth > 0) parenDepth--;
                continue;
            }

            if (parenDepth > 0)
            {
                if (ch == '\\' && i + 1 < pattern.Length) i++;
                continue;
            }

            if (ch == '^' || ch == '$')
            {
                FlushBest(ref best, current);
                continue;
            }

            if (ch == '.' || ch == '+' || ch == '*' || ch == '?' || ch == '{' || ch == '}')
            {
                FlushBest(ref best, current);
                continue;
            }

            int nextPos = i;
            if (TryReadGuaranteedLiteralChar(pattern, ref nextPos, out char lit))
            {
                if (IsOptionalQuantifierAt(pattern, nextPos))
                {
                    FlushBest(ref best, current);
                }
                else
                {
                    current.Append(lit);
                }
                i = nextPos - 1;
            }
            else
            {
                FlushBest(ref best, current);
                if (ch == '\\' && i + 1 < pattern.Length)
                    i++;
            }
        }

        FlushBest(ref best, current);
        if (best != null && best.Length >= 2)
            requiredLiteral = best;
    }

    private static void FlushBest(ref string? best, StringBuilder current)
    {
        if (current.Length >= 2)
        {
            string s = current.ToString();
            if (best == null || s.Length > best.Length)
                best = s;
        }
        current.Clear();
    }

    private static bool HasTopLevelAlternation(string pattern)
    {
        int parenDepth = 0;
        bool inCharClass = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\') { i++; continue; }
            if (inCharClass)
            {
                if (c == ']') inCharClass = false;
                continue;
            }
            if (c == '[') inCharClass = true;
            else if (c == '(') parenDepth++;
            else if (c == ')' && parenDepth > 0) parenDepth--;
            else if (c == '|' && parenDepth == 0) return true;
        }
        return false;
    }

    private static bool TryReadGuaranteedLiteralChar(string pattern, ref int pos, out char c)
    {
        c = '\0';
        if (pos >= pattern.Length) return false;

        char ch = pattern[pos];
        if (ch == '\\')
        {
            if (pos + 1 >= pattern.Length) return false;
            char esc = pattern[pos + 1];
            // Only escaped punctuation/symbols are guaranteed literal characters; \d \s \w \b \p etc. are classes/anchors.
            if (esc is '[' or ']' or '(' or ')' or '{' or '}' or '.' or '+' or '*' or '?' or '^' or '$' or '|' or '\\' or '/' or ':' or '-' or ' ')
            {
                c = esc;
                pos += 2;
                return true;
            }
            return false;
        }

        if (ch is '^' or '$' or '.' or '*' or '+' or '?' or '(' or ')' or '[' or ']' or '{' or '}' or '|')
            return false;

        c = ch;
        pos += 1;
        return true;
    }

    private static bool IsOptionalQuantifierAt(string pattern, int pos)
    {
        if (pos >= pattern.Length) return false;
        char q = pattern[pos];
        if (q is '?' or '*') return true;
        if (q == '{' && pos + 1 < pattern.Length && pattern[pos + 1] == '0') return true;
        return false;
    }
}
