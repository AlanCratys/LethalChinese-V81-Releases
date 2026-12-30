using System;
using System.Collections.Generic;
using System.IO;
using LethalChinese.Config;
using LethalChinese.Fonts;
using LethalChinese.Localization;
using LethalChinese.Textures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LethalChinese.UI;

/// <summary>
/// Lightweight end-game report, fired screen, and challenge leaderboard localization
/// (localized sprites + dynamic stats/penalties/notes/badges).
/// </summary>
internal static class EndGameUiService
{
    private const string AllPlayersDeadFile = "EndgameAllPlayersDeadOverlay.png";
    private const string StatsBoxesFile = "EndgameStatsBoxesLocalized.png";
    private const string DeceasedBadgeFile = "EndgameStatsDeceased.png";
    private const string MissingBadgeFile = "EndgameStatsMissing.png";

    private static readonly Dictionary<string, Sprite?> SpriteCache = new(StringComparer.OrdinalIgnoreCase);

    public static void ApplyEndGameStats(HUDManager? hud)
    {
        if (hud?.statsUIElements == null)
            return;

        var elements = hud.statsUIElements;

        // 0. Ensure multiplayer player names render cleanly without clipping or tofu boxes
        PlayerNameCompatService.ApplyToEndGameNames(elements);

        // 1. Player notes & penalties
        if (elements.playerNotesText != null)
        {
            for (int i = 0; i < elements.playerNotesText.Length; i++)
                TranslateTmp(elements.playerNotesText[i]);
        }

        TranslateTmp(elements.penaltyAddition);
        TranslateTmp(elements.penaltyTotal);

        // 2. End-game header & static labels on the same canvas
        var root = elements.gradeLetter?.canvas?.transform ?? elements.quotaNumerator?.canvas?.transform;
        if (root != null)
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null || string.IsNullOrWhiteSpace(t.text))
                    continue;

                string trimmed = t.text.Trim();
                if (trimmed.Equals("PERFORMANCE REPORT", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("(Dead)", StringComparison.Ordinal) ||
                    trimmed.Equals("Deceased", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("Fines", StringComparison.OrdinalIgnoreCase))
                {
                    TranslateTmp(t);
                }
            }
        }

        // 3. Localized UI sprites (if HUD/cutscene textures are enabled)
        if (!LethalChineseConfig.IsHudAndCutsceneTexturesEnabled)
            return;

        ApplyStateBadges(elements);
        ApplyAllPlayersDeadOverlay(elements);
        ApplyStatsBoxesSprite(elements);
    }

    public static void ApplyPlayersFiredScreen(HUDManager? hud)
    {
        if (hud == null)
            return;

        TranslateTmp(hud.EndOfRunStatsText);

        if (hud.playersFiredAnimator != null)
            LocalizationEngine.TranslateTree(hud.playersFiredAnimator.transform);
    }

    public static void ApplyChallengeResults(HUDManager? hud)
    {
        var collected = hud?.statsUIElements?.challengeCollectedText;
        if (collected == null)
            return;

        TranslateTmp(collected);

        var root = collected.canvas != null ? collected.canvas.transform : collected.transform.parent;
        if (root == null)
            return;

        var texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null || string.IsNullOrWhiteSpace(t.text))
                continue;

            string trimmed = t.text.Trim();
            if (trimmed.Equals("CHALLENGE RESULTS:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("Your rank:", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("(See how you compare", StringComparison.OrdinalIgnoreCase))
            {
                TranslateTmp(t);
            }
        }
    }

    public static void ApplyChallengeSlot(ChallengeLeaderboardSlot? slot)
    {
        PlayerNameCompatService.ApplyToChallengeLeaderboardSlot(slot);

        var text = slot?.scrapCollectedText;
        if (text == null || string.IsNullOrWhiteSpace(text.text))
            return;

        TranslateTmp(text);
    }

    private static void ApplyStateBadges(EndOfGameStatUIElements elements)
    {
        if (elements.playerStates == null)
            return;

        // Also update elements.deceasedIcon / elements.missingIcon to our localized sprites
        // so 3rd-party endscreen mods (e.g. AdvancedFeatures) that classify players via
        // `playerStates[i].sprite == statsUIElements.deceasedIcon` still recognize dead/missing players.
        var localizedDeceased = elements.deceasedIcon != null ? LoadSprite(DeceasedBadgeFile, elements.deceasedIcon) : null;
        var localizedMissing = elements.missingIcon != null ? LoadSprite(MissingBadgeFile, elements.missingIcon) : null;

        for (int i = 0; i < elements.playerStates.Length; i++)
        {
            var img = elements.playerStates[i];
            if (img == null || !img.enabled || img.sprite == null)
                continue;

            if (localizedDeceased != null && ReferenceEquals(img.sprite, elements.deceasedIcon))
                img.sprite = localizedDeceased;
            else if (localizedMissing != null && ReferenceEquals(img.sprite, elements.missingIcon))
                img.sprite = localizedMissing;
        }

        if (localizedDeceased != null)
            elements.deceasedIcon = localizedDeceased;
        if (localizedMissing != null)
            elements.missingIcon = localizedMissing;
    }

    private static void ApplyAllPlayersDeadOverlay(EndOfGameStatUIElements elements)
    {
        var overlay = elements.allPlayersDeadOverlay;
        if (overlay == null || !overlay.enabled)
            return;

        var sp = LoadSprite(AllPlayersDeadFile, overlay.sprite);
        if (sp != null)
        {
            overlay.sprite = sp;
            overlay.color = Color.white;
        }
    }

    private static void ApplyStatsBoxesSprite(EndOfGameStatUIElements elements)
    {
        var root = elements.gradeLetter?.canvas?.transform ?? elements.quotaNumerator?.canvas?.transform;
        if (root == null)
            return;

        var images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            var img = images[i];
            if (img == null || ReferenceEquals(img, elements.allPlayersDeadOverlay) || img.sprite == null)
                continue;

            if (img.sprite.name.IndexOf("endgameStatsBoxes", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var sp = LoadSprite(StatsBoxesFile, img.sprite);
                if (sp != null)
                {
                    img.sprite = sp;
                    img.color = Color.white;
                }
                return;
            }
        }
    }

    private static Sprite? LoadSprite(string fileName, Sprite? template)
    {
        if (SpriteCache.TryGetValue(fileName, out var cached))
            return cached;

        string dir = TextureEngine.TexturesDir;
        if (string.IsNullOrEmpty(dir))
            return null;

        string path = Path.Combine(dir, fileName);
        if (!File.Exists(path))
        {
            SpriteCache[fileName] = null;
            return null;
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: false);
            if (!tex.LoadImage(bytes, markNonReadable: true))
            {
                UnityEngine.Object.Destroy(tex);
                SpriteCache[fileName] = null;
                return null;
            }

            tex.name = "LethalChinese_" + Path.GetFileNameWithoutExtension(fileName);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;

            float ppu = template != null && template.pixelsPerUnit > 0f ? template.pixelsPerUnit : 100f;
            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                ppu);
            sprite.name = tex.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;

            SpriteCache[fileName] = sprite;
            return sprite;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[EndGameUi] Failed to load sprite '{fileName}': {ex.Message}");
            SpriteCache[fileName] = null;
            return null;
        }
    }

    private static void TranslateTmp(TMP_Text? tmp)
    {
        if (tmp == null || string.IsNullOrEmpty(tmp.text) || !LocalizationEngine.ContainsAsciiLetter(tmp.text))
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);
        string tr = LocalizationEngine.Translate(tmp.text);
        if (!string.Equals(tr, tmp.text, StringComparison.Ordinal))
            tmp.text = tr;
    }

    public static void Shutdown()
    {
        foreach (var sp in SpriteCache.Values)
        {
            if (sp != null)
            {
                if (sp.texture != null) UnityEngine.Object.Destroy(sp.texture);
                UnityEngine.Object.Destroy(sp);
            }
        }
        SpriteCache.Clear();
    }
}
