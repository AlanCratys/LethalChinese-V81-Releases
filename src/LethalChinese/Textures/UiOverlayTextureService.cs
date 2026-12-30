using System;
using System.Collections.Generic;
using System.IO;
using LethalChinese.Config;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LethalChinese.Textures;

/// <summary>
/// Localizes UI Sprite overlays whose vanilla assets use Tight Sprite meshes or Animator-driven
/// sprite swaps:
/// - HUD AlertText banner ("ALERT!" -> "警报！", 512x124) in SampleSceneRelay / HUDManager.
/// - V81 ColdOpen2 cutscene overlays: 6-frame RedUIPanelGlitchOxygen1..6 ("WARNING / O2 CRITICAL"),
///   RefugeText ("THERE IS SUCH A PLACE"), and wakeText ("WAKE").
/// ColdOpen2 sprites are loaded lazily only while ColdOpen2 is active and freed immediately on unload.
/// </summary>
internal static class UiOverlayTextureService
{
    private readonly struct OverlaySpec
    {
        public readonly string FileName;
        public readonly int ExpectedWidth;
        public readonly int ExpectedHeight;
        public readonly FilterMode Filter;

        public OverlaySpec(string fileName, int expectedWidth, int expectedHeight, FilterMode filter)
        {
            FileName = fileName;
            ExpectedWidth = expectedWidth;
            ExpectedHeight = expectedHeight;
            Filter = filter;
        }
    }

    private sealed class TrackedOverlayDriver
    {
        public Image Image;
        public OverlaySpriteDriver Driver;

        public TrackedOverlayDriver(Image image, OverlaySpriteDriver driver)
        {
            Image = image;
            Driver = driver;
        }
    }

    private sealed class OverlaySpriteDriver : MonoBehaviour
    {
        private Image? _image;
        private Sprite? _lastNativeSprite;
        private bool _isColdOpen;

        public void Bind(Image image, bool isColdOpen)
        {
            _image = image;
            _isColdOpen = isColdOpen;
            _lastNativeSprite = null;
            ApplyNow();
        }

        private void OnEnable()
        {
            _lastNativeSprite = null;
            ApplyNow();
        }

        private void OnDisable()
        {
            _lastNativeSprite = null;
            if (_image != null)
                _image.overrideSprite = null;
        }

        private void LateUpdate() => ApplyNow();

        private void ApplyNow()
        {
            if (!_initialized || Plugin.IsShuttingDown || _image == null)
                return;

            var nativeSprite = _image.sprite;
            if (ReferenceEquals(nativeSprite, _lastNativeSprite))
                return;

            _lastNativeSprite = nativeSprite;
            if (nativeSprite != null && nativeSprite.texture != null &&
                TryGetLocalizedSprite(nativeSprite, _isColdOpen, out var localized))
            {
                _image.overrideSprite = localized;
            }
            else
            {
                _image.overrideSprite = null;
            }
        }
    }

    private static readonly Dictionary<string, OverlaySpec> HudSpecs = new(StringComparer.Ordinal)
    {
        ["AlertText"] = new OverlaySpec("AlertTextLocalized.png", 512, 124, FilterMode.Bilinear)
    };

    private static readonly Dictionary<string, OverlaySpec> ColdOpenSpecs = new(StringComparer.Ordinal)
    {
        ["RedUIPanelGlitchOxygen1"] = new OverlaySpec("RedUIPanelGlitchOxygen1Localized.png", 808, 336, FilterMode.Point),
        ["RedUIPanelGlitchOxygen2"] = new OverlaySpec("RedUIPanelGlitchOxygen2Localized.png", 808, 336, FilterMode.Point),
        ["RedUIPanelGlitchOxygen3"] = new OverlaySpec("RedUIPanelGlitchOxygen3Localized.png", 808, 336, FilterMode.Point),
        ["RedUIPanelGlitchOxygen4"] = new OverlaySpec("RedUIPanelGlitchOxygen4Localized.png", 808, 336, FilterMode.Point),
        ["RedUIPanelGlitchOxygen5"] = new OverlaySpec("RedUIPanelGlitchOxygen5Localized.png", 808, 336, FilterMode.Point),
        ["RedUIPanelGlitchOxygen6"] = new OverlaySpec("RedUIPanelGlitchOxygen6Localized.png", 808, 336, FilterMode.Point),
        ["RefugeText"] = new OverlaySpec("RefugeTextLocalized.png", 581, 91, FilterMode.Bilinear),
        ["wakeText"] = new OverlaySpec("WakeTextLocalized.png", 195, 110, FilterMode.Bilinear)
    };

    private static readonly Dictionary<string, Texture2D> HudTextures = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Sprite> HudSprites = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Texture2D> ColdOpenTextures = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Sprite> ColdOpenSprites = new(StringComparer.Ordinal);
    private static readonly List<TrackedOverlayDriver> HudDrivers = new();
    private static readonly List<TrackedOverlayDriver> ColdOpenDrivers = new();

    private const string CompassAssetFile = "CompassUILocalized.png";
    private static Texture2D? _compassTexture;
    private static RawImage? _compassRawImage;
    private static Texture? _compassOriginalTexture;

    private static string _texturesDir = string.Empty;
    private static bool _initialized;

    public static void Initialize(string pluginRoot)
    {
        Shutdown();
        if (!LethalChineseConfig.IsHudAndCutsceneTexturesEnabled)
            return;

        string dir = Path.Combine(pluginRoot, "assets", "textures");
        if (!Directory.Exists(dir))
            return;

        _texturesDir = dir;
        _initialized = true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    public static void ResetForHud(HUDManager? hud)
    {
        DetachDrivers(HudDrivers);
        RestoreCompassTexture();
        if (!_initialized || Plugin.IsShuttingDown || hud == null || !LethalChineseConfig.IsHudAndCutsceneTexturesEnabled)
            return;

        ApplyCompassTexture(hud.compassImage);

        Transform searchRoot = hud.HUDContainer != null
            ? hud.HUDContainer.transform.root
            : hud.globalNotificationAnimator != null
                ? hud.globalNotificationAnimator.transform.root
                : hud.transform.root;

        var images = searchRoot.GetComponentsInChildren<Image>(true);
        int attached = 0;
        for (int i = 0; i < images.Length; i++)
        {
            var img = images[i];
            if (img == null || img.sprite == null || img.sprite.texture == null)
                continue;

            string texName = CleanName(img.sprite.texture.name);
            if (!HudSpecs.ContainsKey(texName))
                continue;

            AttachDriver(img, isColdOpen: false, HudDrivers);
            attached++;
        }

        if (attached > 0)
            Plugin.Log.LogInfo($"[Textures] Bound localized HUD alert overlay on {attached} image(s).");
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!_initialized || Plugin.IsShuttingDown || !scene.IsValid() || !scene.isLoaded ||
            !LethalChineseConfig.IsHudAndCutsceneTexturesEnabled)
            return;

        if (!string.Equals(scene.name, "ColdOpen2", StringComparison.OrdinalIgnoreCase))
            return;

        AttachColdOpen2Scene(scene);
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        if (!string.Equals(scene.name, "ColdOpen2", StringComparison.OrdinalIgnoreCase))
            return;

        DetachDrivers(ColdOpenDrivers);
        DestroyAssetCache(ColdOpenSprites, ColdOpenTextures);
    }

    internal static void AttachColdOpen2Scene(Scene scene)
    {
        DetachDrivers(ColdOpenDrivers);
        if (!_initialized || Plugin.IsShuttingDown || !scene.IsValid() || !scene.isLoaded)
            return;

        var roots = scene.GetRootGameObjects();
        int attached = 0;
        for (int r = 0; r < roots.Length; r++)
        {
            var root = roots[r];
            if (root == null) continue;
            var images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (img == null) continue;
                AttachDriver(img, isColdOpen: true, ColdOpenDrivers);
                attached++;
            }
        }

        if (attached > 0)
            Plugin.Log.LogInfo($"[Textures] Bound ColdOpen2 cutscene overlay drivers on {attached} image(s).");
    }

    private static void AttachDriver(Image img, bool isColdOpen, List<TrackedOverlayDriver> list)
    {
        var driver = img.gameObject.GetComponent<OverlaySpriteDriver>() ??
                     img.gameObject.AddComponent<OverlaySpriteDriver>();
        driver.Bind(img, isColdOpen);
        list.Add(new TrackedOverlayDriver(img, driver));
    }

    private static bool TryGetLocalizedSprite(Sprite nativeSprite, bool isColdOpen, out Sprite? localized)
    {
        localized = null;
        var nativeTex = nativeSprite.texture;
        if (nativeTex == null)
            return false;

        string key = CleanName(nativeTex.name);
        var specs = isColdOpen ? ColdOpenSpecs : HudSpecs;
        if (!specs.TryGetValue(key, out var spec))
            return false;

        if (nativeTex.width != spec.ExpectedWidth || nativeTex.height != spec.ExpectedHeight)
            return false;

        var spriteCache = isColdOpen ? ColdOpenSprites : HudSprites;
        var texCache = isColdOpen ? ColdOpenTextures : HudTextures;
        if (spriteCache.TryGetValue(key, out localized) && localized != null)
            return true;

        string path = Path.Combine(_texturesDir, spec.FileName);
        if (!File.Exists(path))
            return false;

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: false);
            if (!tex.LoadImage(bytes, markNonReadable: true) ||
                tex.width != spec.ExpectedWidth ||
                tex.height != spec.ExpectedHeight)
            {
                TextureEngine.SafeDestroy(tex);
                return false;
            }

            tex.name = "LethalChinese_" + Path.GetFileNameWithoutExtension(spec.FileName);
            tex.filterMode = spec.Filter;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;

            float ppu = nativeSprite.pixelsPerUnit > 0f ? nativeSprite.pixelsPerUnit : 100f;
            Vector2 pivot = nativeSprite.rect.width > 0f && nativeSprite.rect.height > 0f
                ? new Vector2(nativeSprite.pivot.x / nativeSprite.rect.width, nativeSprite.pivot.y / nativeSprite.rect.height)
                : new Vector2(0.5f, 0.5f);

            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                pivot,
                ppu,
                0,
                SpriteMeshType.FullRect);
            sprite.name = "LethalChinese_Sprite_" + key;
            sprite.hideFlags = HideFlags.HideAndDontSave;

            texCache[key] = tex;
            spriteCache[key] = sprite;
            localized = sprite;
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Textures] Failed to load UI overlay '{spec.FileName}': {ex.Message}");
            return false;
        }
    }

    public static void Shutdown()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        DetachDrivers(HudDrivers);
        DetachDrivers(ColdOpenDrivers);
        RestoreCompassTexture();
        TextureEngine.SafeDestroy(_compassTexture);
        _compassTexture = null;
        DestroyAssetCache(HudSprites, HudTextures);
        DestroyAssetCache(ColdOpenSprites, ColdOpenTextures);
        _texturesDir = string.Empty;
        _initialized = false;
    }

    private static void ApplyCompassTexture(RawImage? compassImage)
    {
        if (compassImage == null || compassImage.texture == null)
            return;

        string texName = CleanName(compassImage.texture.name);
        if (!string.Equals(texName, "compassUI", StringComparison.OrdinalIgnoreCase))
            return;

        var localized = GetOrLoadCompassTexture();
        if (localized == null)
            return;

        _compassRawImage = compassImage;
        _compassOriginalTexture = compassImage.texture;
        compassImage.texture = localized;
        Plugin.Log.LogInfo($"[Textures] Bound localized HUD compass texture ({localized.width}x{localized.height}).");
    }

    private static void RestoreCompassTexture()
    {
        if (_compassRawImage != null && _compassOriginalTexture != null &&
            ReferenceEquals(_compassRawImage.texture, _compassTexture))
        {
            _compassRawImage.texture = _compassOriginalTexture;
        }
        _compassRawImage = null;
        _compassOriginalTexture = null;
    }

    private static Texture2D? GetOrLoadCompassTexture()
    {
        if (_compassTexture != null)
            return _compassTexture;

        if (string.IsNullOrEmpty(_texturesDir))
            return null;

        string path = Path.Combine(_texturesDir, CompassAssetFile);
        if (!File.Exists(path))
            return null;

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: false);
            if (!tex.LoadImage(bytes, markNonReadable: true))
            {
                TextureEngine.SafeDestroy(tex);
                return null;
            }

            tex.name = "LethalChinese_CompassUILocalized";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            tex.hideFlags = HideFlags.HideAndDontSave;
            _compassTexture = tex;
            return tex;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Textures] Failed to load HUD compass texture '{CompassAssetFile}': {ex.Message}");
            return null;
        }
    }

    private static void DetachDrivers(List<TrackedOverlayDriver> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var entry = list[i];
            if (entry.Image != null)
                entry.Image.overrideSprite = null;
            if (entry.Driver != null)
                TextureEngine.SafeDestroy(entry.Driver);
        }
        list.Clear();
    }

    private static void DestroyAssetCache(Dictionary<string, Sprite> sprites, Dictionary<string, Texture2D> textures)
    {
        foreach (var sp in sprites.Values)
            TextureEngine.SafeDestroy(sp);
        sprites.Clear();

        foreach (var tex in textures.Values)
            TextureEngine.SafeDestroy(tex);
        textures.Clear();
    }

    private static string CleanName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        string s = name!.Trim();
        const string instSuffix = " (Instance)";
        if (s.EndsWith(instSuffix, StringComparison.OrdinalIgnoreCase))
            s = s.Substring(0, s.Length - instSuffix.Length);
        return s.Trim();
    }
}
