using System.Collections.Generic;
using LethalChinese.Config;
using LethalChinese.Fonts;
using TMPro;
using UnityEngine;

namespace LethalChinese.Textures;

/// <summary>
/// Replaces the arachnophobia-mode 3D "SPIDER" mesh with a crisp bold Chinese "蜘蛛" TextMeshPro mesh.
/// </summary>
internal static class SpiderSafeModeService
{
    private const string Label = "蜘蛛";
    private const float FontSize = 7.2f;
    private static readonly HashSet<int> AppliedIds = new();

    public static void Apply(SandSpiderAI? spider)
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.IsShipAndSignTexturesEnabled || spider == null || spider.spiderSafeModeMesh == null)
            return;

        int id = spider.GetInstanceID();
        if (AppliedIds.Contains(id))
            return;

        var chineseFont = FontEngine.PrimaryChineseFont;
        if (chineseFont == null)
            return;

        var originalRenderer = spider.spiderSafeModeMesh;
        var go = new GameObject("LethalChinese_SpiderText");
        go.transform.SetParent(originalRenderer.transform, false);
        go.transform.localPosition = new Vector3(-0.034f, 0.227f, 0.04f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one;

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.font = chineseFont;
        tmp.text = Label;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.fontStyle = FontStyles.Bold;
        tmp.fontSize = FontSize;
        tmp.color = new Color(0.906f, 0.085f, 0.096f, 1f);
        tmp.outlineColor = Color.black;
        tmp.outlineWidth = 0.18f;
        tmp.rectTransform.sizeDelta = new Vector2(2.1f, 5.4f);
        tmp.ForceMeshUpdate();

        var newRenderer = go.GetComponent<MeshRenderer>();
        if (newRenderer == null)
        {
            Object.Destroy(go);
            return;
        }

        bool safeModeOn = IngamePlayerSettings.Instance?.unsavedSettings?.spiderSafeMode == true;
        newRenderer.enabled = safeModeOn;
        originalRenderer.enabled = false;
        spider.spiderSafeModeMesh = newRenderer;
        AppliedIds.Add(id);
    }

    public static void Reset() => AppliedIds.Clear();
}
