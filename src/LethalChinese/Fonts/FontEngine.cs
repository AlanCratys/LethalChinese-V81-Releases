using System;
using System.Collections.Generic;
using System.IO;
using LethalChinese.Config;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LethalChinese.Fonts;

internal static class FontEngine
{
    private static string _pluginRoot = string.Empty;
    private static TMP_FontAsset? _primaryFallback;
    private static TMP_FontAsset? _systemFallback;
    private static readonly List<TMP_FontAsset> _supplementalFallbacks = new();
    private static bool _supplementalLoaded, _activeSupplemental;
    public static TMP_FontAsset? PrimaryChineseFont => _primaryFallback ?? _systemFallback;
    private static readonly HashSet<int> PatchedFontAssetIds = new();
    private static readonly HashSet<int> NormalizedMaterialIds = new();
    private static readonly HashSet<int> ClampedOutlineMaterialIds = new();
    private static readonly List<Font> RetainedSourceFonts = new();
    private static readonly Dictionary<string, TMP_FontAsset> FontCache = new(StringComparer.OrdinalIgnoreCase);

    private const string FastPrewarmChars =
        " 0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
        ".,:;!?()[]{}-_+=/\\%$\"'<>~@#*&" +
        "，。！？：；、（）【】《》“”‘’—…" +
        "确定取消返回继续开始游戏设置选项联机单人主菜单退出保存" +
        "物品废料价值重量天数配额船员飞船终端商店星球天气生命体力" +
        "简体中文繁體中文";

    public static void Initialize(string pluginRoot)
    {
        _pluginRoot = pluginRoot;
        _systemFallback = LoadSystemFallback();
        EnsureSupplementalFallbacksLoaded();
        ReloadPrimaryFont();

        LethalChineseConfig.OnFontChanged += ReloadPrimaryFont;
    }

    public static void ReloadPrimaryFont()
    {
        EnsureSupplementalFallbacksLoaded();

        var requested = LethalChineseConfig.FontName?.Value ?? LethalChineseConfig.DefaultFontName;
        var fontPath = requested == "AutoKai" ? StartupFont.Selected : Path.Combine(_pluginRoot, "assets", "fonts", requested);

        TMP_FontAsset? loaded = null;
        if (requested == "SystemDefault" || fontPath == null) loaded = _systemFallback;
        else if (File.Exists(fontPath))
        {
            loaded = LoadOrGetFontAsset(fontPath, samplingPointSize: 90, atlasSize: 4096, prewarmCore: true);
        }

        if (loaded == null)
        {
            Plugin.Log.LogWarning($"[Fonts] Requested font '{requested}' unavailable; falling back to system Chinese font.");
            loaded = _systemFallback;
        }

        if (loaded == null)
        {
            Plugin.Log.LogWarning("[Fonts] No Chinese font asset available.");
            return;
        }

        bool supplemental = LethalChineseConfig.EnableEastAsianAndEmojiFallback.Value;
        if (_primaryFallback != null && ReferenceEquals(_primaryFallback,loaded) && supplemental == _activeSupplemental)
            return;
        _activeSupplemental = supplemental;
        _primaryFallback = loaded;
        RegisterGlobalFallbacks();
        InjectIntoAllLoadedFonts(forceRebuild: true);
        RefreshActiveTexts();

        int suppCount = LethalChineseConfig.EnableEastAsianAndEmojiFallback?.Value == true ? _supplementalFallbacks.Count : 0;
        Plugin.Log.LogInfo(
            $"[Fonts] Active Chinese font: {Path.GetFileName(fontPath) ?? "SystemDefault"} " +
            $"(dynamic atlas, supplemental East Asian/Symbol/Emoji fallbacks={suppCount}).");
    }

    private static bool IsOurFallbackFont(TMP_FontAsset fontAsset)
    {
        if (ReferenceEquals(fontAsset, _primaryFallback) || ReferenceEquals(fontAsset, _systemFallback))
            return true;

        for (int i = 0; i < _supplementalFallbacks.Count; i++)
        {
            if (ReferenceEquals(fontAsset, _supplementalFallbacks[i]))
                return true;
        }

        return fontAsset.name != null && fontAsset.name.StartsWith("LethalChinese_", StringComparison.Ordinal);
    }

    public static void EnsureFontAssetHasChineseFallback(TMP_FontAsset? fontAsset)
    {
        if (fontAsset == null || _primaryFallback == null)
            return;

        if (IsOurFallbackFont(fontAsset))
            return;

        int id = fontAsset.GetInstanceID();
        if (PatchedFontAssetIds.Contains(id))
        {
            NormalizeHostFontMaterial(fontAsset);
            return;
        }

        DisableUnreadableDynamicAtlasPopulation(fontAsset);

        fontAsset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
        RemoveOurFallbacks(fontAsset.fallbackFontAssetTable);

        if (_primaryFallback != null)
            fontAsset.fallbackFontAssetTable.Add(_primaryFallback);

        if (_systemFallback != null && !ReferenceEquals(_systemFallback, _primaryFallback))
            fontAsset.fallbackFontAssetTable.Add(_systemFallback);

        if (LethalChineseConfig.EnableEastAsianAndEmojiFallback?.Value != false)
        {
            for (int i = 0; i < _supplementalFallbacks.Count; i++)
            {
                var supp = _supplementalFallbacks[i];
                if (supp != null && !ReferenceEquals(supp, _primaryFallback) && !ReferenceEquals(supp, _systemFallback))
                    fontAsset.fallbackFontAssetTable.Add(supp);
            }
        }

        PatchedFontAssetIds.Add(id);
        NormalizeHostFontMaterial(fontAsset);
    }

    /// <summary>
    /// Prevents Unity from trying to dynamically write Chinese glyphs into non-readable built-in atlases
    /// such as Lethal Company's [b] font ([b Atlas]), which otherwise spams warnings and corrupts glyph lookup.
    /// </summary>
    private static void DisableUnreadableDynamicAtlasPopulation(TMP_FontAsset fontAsset)
    {
        if (fontAsset.atlasPopulationMode != AtlasPopulationMode.Dynamic)
            return;

        var atlasTex = fontAsset.atlasTexture;
        if (atlasTex == null || atlasTex.isReadable)
            return;

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
        Plugin.Log.LogInfo($"[Fonts] Switched unreadable dynamic font '{fontAsset.name}' to Static atlas mode.");
    }

    private static void NormalizeHostFontMaterial(TMP_FontAsset fontAsset)
    {
        var mat = fontAsset.material;
        if (mat == null || !NormalizedMaterialIds.Add(mat.GetInstanceID()))
            return;

        NormalizeFallbackMaterial(mat);
    }

    /// <summary>
    /// Safely clamps thick pixel-font outlines on preset materials (e.g. cursorTip) OUTSIDE Canvas rebuild loops.
    /// Never subscribes OnPreRenderText or mutates TMP_SubMeshUI.color during CanvasUpdateRegistry.PerformUpdate().
    /// </summary>
    public static void RepairSubMeshMaterials(TMP_Text? text)
    {
        if (text == null)
            return;

        try
        {
            ClampPresetOutlineMaterial(text.fontSharedMaterial);
        }
        catch { }
    }

    private static void ClampPresetOutlineMaterial(Material? mat)
    {
        if (mat == null || !ClampedOutlineMaterialIds.Add(mat.GetInstanceID()))
            return;

        if (mat.HasProperty(ShaderUtilities.ID_FaceDilate))
        {
            float dilate = mat.GetFloat(ShaderUtilities.ID_FaceDilate);
            if (Mathf.Abs(dilate) > 0.001f)
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
        }

        if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
        {
            float ow = mat.GetFloat(ShaderUtilities.ID_OutlineWidth);
            if (ow > 0.10f)
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.10f);
        }
    }

    private static void NormalizeFallbackMaterial(Material? mat)
    {
        if (mat == null)
            return;

        if (mat.HasProperty(ShaderUtilities.ID_FaceColor))
            mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        if (mat.HasProperty(ShaderUtilities.ID_FaceDilate))
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
        if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
        if (mat.HasProperty(ShaderUtilities.ID_OutlineColor))
        {
            var oc = mat.GetColor(ShaderUtilities.ID_OutlineColor);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(oc.r, oc.g, oc.b, 0f));
        }
        if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            var uc = mat.GetColor(ShaderUtilities.ID_UnderlayColor);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(uc.r, uc.g, uc.b, 0f));
        }
        if (mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        if (mat.HasProperty(ShaderUtilities.ID_UnderlayDilate))
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);

        mat.DisableKeyword("UNDERLAY_ON");
        mat.DisableKeyword("UNDERLAY_INNER");
        mat.DisableKeyword("OUTLINE_ON");
    }

    private static void RegisterGlobalFallbacks()
    {
        var list = TMP_Settings.fallbackFontAssets;
        if (list == null)
            return;

        RemoveOurFallbacks(list);

        int insertAt = 0;
        if (_primaryFallback != null)
            list.Insert(insertAt++, _primaryFallback);

        if (_systemFallback != null && !ReferenceEquals(_systemFallback, _primaryFallback))
            list.Insert(insertAt++, _systemFallback);

        if (LethalChineseConfig.EnableEastAsianAndEmojiFallback?.Value != false)
        {
            for (int i = 0; i < _supplementalFallbacks.Count; i++)
            {
                var supp = _supplementalFallbacks[i];
                if (supp != null && !ReferenceEquals(supp, _primaryFallback) && !ReferenceEquals(supp, _systemFallback))
                    list.Insert(insertAt++, supp);
            }
        }
    }

    private static void InjectIntoAllLoadedFonts(bool forceRebuild)
    {
        if (forceRebuild)
            PatchedFontAssetIds.Clear();

        var allFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < allFonts.Length; i++)
            EnsureFontAssetHasChineseFallback(allFonts[i]);
    }

    private static void RefreshActiveTexts()
    {
        var texts = Resources.FindObjectsOfTypeAll<TMP_Text>();
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null || !t.gameObject.scene.IsValid())
                continue;

            EnsureFontAssetHasChineseFallback(t.font);
            t.SetAllDirty();
        }
    }

    private static void RemoveOurFallbacks(List<TMP_FontAsset> table)
    {
        for (int i = table.Count - 1; i >= 0; i--)
        {
            var f = table[i];
            if (f == null)
            {
                table.RemoveAt(i);
                continue;
            }

            if (f.name != null && f.name.StartsWith("LethalChinese_", StringComparison.Ordinal))
                table.RemoveAt(i);
        }
    }

    private static TMP_FontAsset? LoadSystemFallback()
    {
        string winFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        string[] candidates = { "msyh.ttc", "msyh.ttf", "simhei.ttf", "simsun.ttc", "msjh.ttc", "mingliu.ttc" };

        foreach (var candidate in candidates)
        {
            var fullPath = Path.Combine(winFonts, candidate);
            if (File.Exists(fullPath))
            {
                var asset = LoadOrGetFontAsset(fullPath, samplingPointSize: 90, atlasSize: 4096, prewarmCore: false);
                if (asset != null)
                    return asset;
            }
        }

        return null;
    }

    /// <summary>
    /// Lazily loads supplemental OS fonts for Japanese, Korean, CJK Extension B rare characters,
    /// and Unicode symbols/monochrome Emoji so multiplayer player names and chat never render tofu boxes.
    /// Zero upfront prewarm keeps startup fast (< 20 ms total).
    /// </summary>
    private static void EnsureSupplementalFallbacksLoaded()
    {
        if (_supplementalLoaded || LethalChineseConfig.EnableEastAsianAndEmojiFallback?.Value == false)
            return;

        _supplementalLoaded = true;
        string winFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (string.IsNullOrEmpty(winFonts) || !Directory.Exists(winFonts))
            return;

        // One font per script family in priority order: Japanese -> Korean -> Rare CJK Ext-B -> Symbols -> Emoji
        string[][] scriptFamilies =
        {
            new[] { "YuGothM.ttc", "meiryo.ttc", "msgothic.ttc" },
            new[] { "malgun.ttf" },
            new[] { "simsunb.ttf", "mingliub.ttc" },
            new[] { "seguisym.ttf" },
            new[] { "seguiemj.ttf" }
        };

        for (int f = 0; f < scriptFamilies.Length; f++)
        {
            var candidates = scriptFamilies[f];
            for (int c = 0; c < candidates.Length; c++)
            {
                string fullPath = Path.Combine(winFonts, candidates[c]);
                if (!File.Exists(fullPath))
                    continue;

                var asset = LoadOrGetFontAsset(fullPath, samplingPointSize: 64, atlasSize: 2048, prewarmCore: false);
                if (asset != null)
                {
                    _supplementalFallbacks.Add(asset);
                    break;
                }
            }
        }
    }

    private static TMP_FontAsset? LoadOrGetFontAsset(string filePath, int samplingPointSize = 90, int atlasSize = 4096, bool prewarmCore = true)
    {
        if (FontCache.TryGetValue(filePath, out var cached) && cached != null)
            return cached;

        try
        {
            var osFont = new Font(filePath);
            osFont.hideFlags = HideFlags.HideAndDontSave;

            var tmpFont = TMP_FontAsset.CreateFontAsset(
                osFont,
                samplingPointSize: samplingPointSize,
                atlasPadding: samplingPointSize >= 80 ? 9 : 6,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: atlasSize,
                atlasHeight: atlasSize,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            if (tmpFont == null)
            {
                UnityEngine.Object.Destroy(osFont);
                return null;
            }

            RetainedSourceFonts.Add(osFont);
            tmpFont.name = "LethalChinese_" + Path.GetFileNameWithoutExtension(filePath);
            tmpFont.hideFlags = HideFlags.HideAndDontSave;

            if (tmpFont.material != null)
            {
                tmpFont.material.hideFlags = HideFlags.HideAndDontSave;
                NormalizeFallbackMaterial(tmpFont.material);
            }

            if (prewarmCore)
                tmpFont.TryAddCharacters(FastPrewarmChars, out _);

            if (tmpFont.atlasTextures != null)
            {
                for (int i = 0; i < tmpFont.atlasTextures.Length; i++)
                {
                    if (tmpFont.atlasTextures[i] != null)
                    {
                        tmpFont.atlasTextures[i].hideFlags = HideFlags.HideAndDontSave;
                        tmpFont.atlasTextures[i].filterMode = FilterMode.Bilinear;
                        tmpFont.atlasTextures[i].anisoLevel = 4;
                    }
                }
            }

            FontCache[filePath] = tmpFont;
            return tmpFont;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[Fonts] Failed to load font '{filePath}': {ex.Message}");
            return null;
        }
    }
}
