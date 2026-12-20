using System;
using System.Text.RegularExpressions;

namespace LethalChinese.Localization;

// Names like "Mine", "All" and "Sign" must never become global UI replacements.
internal static class EmoteLabels
{
    private static readonly Regex Label = new(
        @"\A(?:<color=[^>\r\n]{1,32}>)?(?<name>[^<\[\r\n*]{1,100}?)(?:</color>)?(?: \*)?(?: \[[^\]\r\n]{1,32}\])?(?:\r?\n[^\r\n]*)?\z",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(50));

    // TooManyEmotes 2.3.15 displays the same English identifier that the terminal
    // accepts for purchases. Keep it visible, even when the localized name is known.
    private static readonly Regex Listing = new(
        @"\A\* (?<item>(?:<color=[^>\r\n]{1,32}>)?(?<name>[^<>\[\]\r\n]{1,100}?)(?:</color>)?)(?<gap> {3,})//   (?<price>\$\d+|\[Purchased\])\z",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(50));
    private static readonly Regex Receipt = new(
        @"\A> \[(?:<color=[^>\r\n]{1,32}>)?(?<name>[^<>\[\]\r\n]{1,100})(?:</color>)?\]\z",
        RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(50));

    internal static bool IsReceipt(string block) =>
        block.Contains("You have requested to order a new emote.") ||
        block.Contains("You have successfully purchased a new emote!") ||
        block.Contains("You have already purchased this emote!") ||
        block.Contains("You could not afford this emote!");

    internal static string StoreLine(string line, bool receipt)
    {
        if (line.Length > 320) return line;
        if (!receipt && line == "Store" &&
            LocalizationEngine.TryTranslateFastExact("EmoteStore/Store", out var heading)) return heading;
        if (!line.StartsWith(receipt ? "> [" : "* ", StringComparison.Ordinal)) return line;
        var match = (receipt ? Receipt : Listing).Match(line);
        if (!match.Success) return line;
        string name = match.Groups["name"].Value;
        string label = LocalizationEngine.TryTranslateFastExact("EmoteWheel/" + name, out var translated)
            ? "（" + translated + "）" : "";
        if (receipt) return line + label;
        var price = match.Groups["price"].Value;
        if (price == "[Purchased]" && LocalizationEngine.TryTranslateFastExact(price, out var purchased))
            price = purchased;
        var gap = match.Groups["gap"];
        return line.Substring(0, gap.Index) + label + new string(' ', Math.Max(3, gap.Length - label.Length * 2))
            + "//   " + price;
    }

    internal static string Translate(string text)
    {
        if (text.Length <= 256)
        {
            var match = Label.Match(text);
            if (match.Success)
            {
                var name = match.Groups["name"];
                if (LocalizationEngine.TryTranslateFastExact("EmoteWheel/" + name.Value, out var translated))
                    return text.Substring(0, name.Index) + translated + text.Substring(name.Index + name.Length);
            }
        }
        return LocalizationEngine.Translate(text);
    }
}
