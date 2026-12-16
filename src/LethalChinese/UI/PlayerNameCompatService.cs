using System.Collections.Generic;
using GameNetcodeStuff;
using LethalChinese.Config;
using LethalChinese.Fonts;
using TMPro;
using UnityEngine;

namespace LethalChinese.UI;

/// <summary>
/// Ensures multiplayer player names (Chinese, Japanese, Korean, rare CJK, symbols/Emoji)
/// render cleanly without clipping, tofu boxes, or unreadable pixel-font outlines across
/// overhead billboards, pause-menu player lists, spectate UI, end-game stats, leaderboards,
/// and Steam lobby entries — without ever mutating or translating the player's actual name.
/// </summary>
internal static class PlayerNameCompatService
{
    private static readonly HashSet<int> ConfiguredTextIds = new();

    public static void ResetSceneCache()
    {
        ConfiguredTextIds.Clear();
    }

    public static void ApplyToNameText(TMP_Text? tmp, bool forceSingleLineOverflow = true)
    {
        if (tmp == null || LethalChineseConfig.EnablePlayerNameCompat?.Value == false)
            return;

        FontEngine.EnsureFontAssetHasChineseFallback(tmp.font);

        int id = tmp.GetInstanceID();
        if (!ConfiguredTextIds.Add(id))
            return;

        if (forceSingleLineOverflow)
        {
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.characterSpacing = 0f;
        }

        FontEngine.RepairSubMeshMaterials(tmp);
    }

    public static void ApplyToPlayerBillboard(PlayerControllerB? player)
    {
        if (player == null || player.usernameBillboardText == null)
            return;

        ApplyToNameText(player.usernameBillboardText, forceSingleLineOverflow: true);
    }

    public static void ApplyToQuickMenuPlayerList(QuickMenuManager? menu)
    {
        if (menu?.playerListSlots == null)
            return;

        for (int i = 0; i < menu.playerListSlots.Length; i++)
        {
            var slot = menu.playerListSlots[i];
            if (slot != null && slot.usernameHeader != null)
                ApplyToNameText(slot.usernameHeader, forceSingleLineOverflow: true);
        }
    }

    public static void ApplyToSpectateUi(HUDManager? hud)
    {
        if (hud == null)
            return;

        ApplyToNameText(hud.spectatingPlayerText, forceSingleLineOverflow: true);

        if (hud.SpectateBoxesContainer != null)
        {
            var texts = hud.SpectateBoxesContainer.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                ApplyToNameText(texts[i], forceSingleLineOverflow: true);
        }
    }

    public static void ApplyToEndGameNames(EndOfGameStatUIElements? elements)
    {
        if (elements?.playerNamesText == null)
            return;

        for (int i = 0; i < elements.playerNamesText.Length; i++)
            ApplyToNameText(elements.playerNamesText[i], forceSingleLineOverflow: true);
    }

    public static void ApplyToChallengeLeaderboardSlot(ChallengeLeaderboardSlot? slot)
    {
        if (slot != null && slot.userNameText != null)
            ApplyToNameText(slot.userNameText, forceSingleLineOverflow: true);
    }

    public static void ApplyToLobbySlot(LobbySlot? slot)
    {
        if (slot == null)
            return;

        ApplyToNameText(slot.LobbyName, forceSingleLineOverflow: true);
        if (slot.playerCount != null)
            FontEngine.EnsureFontAssetHasChineseFallback(slot.playerCount.font);
    }

    public static void ApplyToChatUi(HUDManager? hud)
    {
        if (hud == null)
            return;

        if (hud.chatText != null)
        {
            FontEngine.EnsureFontAssetHasChineseFallback(hud.chatText.font);
            FontEngine.RepairSubMeshMaterials(hud.chatText);
        }

        if (hud.chatTextField != null)
        {
            if (hud.chatTextField.textComponent != null)
                FontEngine.EnsureFontAssetHasChineseFallback(hud.chatTextField.textComponent.font);
            if (hud.chatTextField.placeholder is TMP_Text ph)
                FontEngine.EnsureFontAssetHasChineseFallback(ph.font);
        }
    }
}
