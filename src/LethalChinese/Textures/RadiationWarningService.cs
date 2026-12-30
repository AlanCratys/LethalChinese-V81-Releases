using System;
using System.Collections.Generic;
using System.IO;
using LethalChinese.Config;
using UnityEngine;
using UnityEngine.UI;

namespace LethalChinese.Textures;

/// <summary>
/// Localizes the 4 apparatus radiation warning animation frames (808x336) using a tiny
/// LateUpdate driver attached strictly to the radiation Panel GameObject (inactive 99.9% of gameplay),
/// avoiding any global Image.mainTexture Harmony hook overhead.
/// </summary>
internal static class RadiationWarningService
{
    private const string WarningRootPathSuffix = "IngamePlayerHUD/SpecialHUDGraphics/RadiationIncrease";
    private const int NativeWidth = 808;
    private const int NativeHeight = 336;

    private static readonly Dictionary<string, string> FrameFiles = new(StringComparer.Ordinal)
    {
        ["RedUIPanelGlitchBWarningRadiation"] = "RedUIPanelGlitchBWarningRadiation [FFCC97E055-2C688E6DC8].png",
        ["RedUIPanelGlitchBWarningRadiationB"] = "RedUIPanelGlitchBWarningRadiationB [7D4ED37952-95F686DE01].png",
        ["RedUIPanelGlitchBWarningRadiationC"] = "RedUIPanelGlitchBWarningRadiationC [7FBAA1AA30-9E2C036778].png",
        ["RedUIPanelGlitchBWarningRadiationD"] = "RedUIPanelGlitchBWarningRadiationD [4877939F7B-47E20481B0].png"
    };

    private static readonly Dictionary<string, Texture2D> LocalizedTextures = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Sprite> LocalizedSprites = new(StringComparer.Ordinal);
    private static readonly Dictionary<Texture, Sprite?> NativeSpriteCache = new();
    private static Image? _panelImage;
    private static RadiationSpriteDriver? _driver;
    private static bool _ready;

    private sealed class RadiationSpriteDriver : MonoBehaviour
    {
        private Image? _image;
        private Sprite? _lastNativeSprite;

        public void Bind(Image image)
        {
            _image = image;
            _lastNativeSprite = null;
        }

        private void OnDisable()
        {
            _lastNativeSprite = null;
            if (_image != null)
                _image.overrideSprite = null;
        }

        private void LateUpdate()
        {
            if (!_ready || _image == null)
                return;

            var nativeSprite = _image.sprite;
            if (ReferenceEquals(nativeSprite, _lastNativeSprite))
                return;

            _lastNativeSprite = nativeSprite;
            if (nativeSprite != null && nativeSprite.texture != null &&
                TryGetLocalizedSprite(nativeSprite.texture, out var localized))
            {
                _image.overrideSprite = localized;
            }
            else
            {
                _image.overrideSprite = null;
            }
        }
    }

    public static void Initialize(string pluginRoot)
    {
        Shutdown();
        if (!LethalChineseConfig.IsHudAndCutsceneTexturesEnabled)
            return;
        string texturesDir = Path.Combine(pluginRoot, "assets", "textures");
        if (!Directory.Exists(texturesDir))
            return;

        foreach (var kv in FrameFiles)
        {
            var tex = LoadFrameTexture(Path.Combine(texturesDir, kv.Value));
            if (tex != null)
            {
                LocalizedTextures[kv.Key] = tex;
                var sprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, NativeWidth, NativeHeight),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sprite.name = "LethalChinese_Sprite_" + kv.Key;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                LocalizedSprites[kv.Key] = sprite;
            }
        }

        _ready = LocalizedSprites.Count == FrameFiles.Count;
    }

    public static void ResetForHud(HUDManager? hud)
    {
        DetachPanel();
        AttachPanel(hud);
    }

    public static void OnRadiationWarning(HUDManager? hud) => AttachPanel(hud);

    private static bool TryGetLocalizedSprite(Texture nativeTex, out Sprite? localized)
    {
        if (!NativeSpriteCache.TryGetValue(nativeTex, out localized))
        {
            if (NativeSpriteCache.Count >= 8)
                NativeSpriteCache.Clear();

            if (nativeTex.width == NativeWidth && nativeTex.height == NativeHeight)
                LocalizedSprites.TryGetValue(nativeTex.name, out localized);

            NativeSpriteCache[nativeTex] = localized;
        }

        return localized != null;
    }

    public static void Shutdown()
    {
        DetachPanel();
        _ready = false;

        foreach (var sprite in LocalizedSprites.Values)
        {
            if (sprite != null)
                UnityEngine.Object.Destroy(sprite);
        }
        LocalizedSprites.Clear();

        foreach (var tex in LocalizedTextures.Values)
        {
            if (tex != null)
                UnityEngine.Object.Destroy(tex);
        }
        LocalizedTextures.Clear();
    }

    private static void DetachPanel()
    {
        if (_panelImage != null)
            _panelImage.overrideSprite = null;
        if (_driver != null)
            UnityEngine.Object.Destroy(_driver);

        _panelImage = null;
        _driver = null;
        NativeSpriteCache.Clear();
    }

    private static void AttachPanel(HUDManager? hud)
    {
        if (!_ready || hud?.radiationGraphicAnimator == null)
            return;

        var root = hud.radiationGraphicAnimator.transform;
        if (!HasExpectedRootPath(root))
            return;

        var panel = root.Find("Panel")?.GetComponent<Image>();
        if (panel == null || ReferenceEquals(panel, _panelImage))
            return;

        DetachPanel();
        _panelImage = panel;
        _driver = panel.gameObject.GetComponent<RadiationSpriteDriver>() ??
                  panel.gameObject.AddComponent<RadiationSpriteDriver>();
        _driver.Bind(panel);
    }

    private static bool HasExpectedRootPath(Transform root)
    {
        string path = root.name;
        for (var cur = root.parent; cur != null; cur = cur.parent)
            path = cur.name + "/" + path;
        return path.EndsWith(WarningRootPathSuffix, StringComparison.Ordinal);
    }

    private static Texture2D? LoadFrameTexture(string path)
    {
        if (!File.Exists(path))
            return null;

        try
        {
            byte[] data = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: false);
            if (!tex.LoadImage(data, markNonReadable: true) || tex.width != NativeWidth || tex.height != NativeHeight)
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }

            tex.name = "LethalChinese_" + Path.GetFileNameWithoutExtension(path);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
        catch
        {
            return null;
        }
    }
}
