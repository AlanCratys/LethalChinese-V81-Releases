using System;
using System.Collections;
using System.IO;
using LethalChinese.Config;
using UnityEngine;
using UnityEngine.Rendering;

namespace LethalChinese.Textures;

/// <summary>
/// Replaces Unity's startup flashing-lights warning texture (flashingLightsWarning) in memory
/// with the localized 800x600 PNG and expands its Tight Sprite mesh to a full rectangle.
/// </summary>
internal static class StartupSplashService
{
    private const string TargetTextureName = "flashingLightsWarning";
    private const string LocalizedFileName = "StartupFlashingLightsWarningLocalized.png";
    private const int ExpectedWidth = 800;
    private const int ExpectedHeight = 600;
    private const int MaxAttempts = 24;

    private static readonly WaitForSecondsRealtime RetryDelay = new(0.05f);
    private static readonly ushort[] FullRectTriangles = { 0, 1, 2, 2, 3, 0 };

    private static MonoBehaviour? _host;
    private static Coroutine? _retryCoroutine;
    private static byte[]? _pngBytes;
    private static bool _applied;

    public static void Initialize(MonoBehaviour host, string pluginRoot)
    {
        Shutdown();
        if (!LethalChineseConfig.IsHudAndCutsceneTexturesEnabled)
            return;

        string path = Path.Combine(pluginRoot, "assets", "textures", LocalizedFileName);
        if (!File.Exists(path))
            return;

        try
        {
            _pngBytes = File.ReadAllBytes(path);
            if (_pngBytes.Length == 0 || _pngBytes.Length > 2 * 1024 * 1024)
            {
                _pngBytes = null;
                return;
            }

            _host = host;
            if (!TryApply())
                _retryCoroutine = host.StartCoroutine(RetryLoop());
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[StartupSplash] Init skipped: {ex.Message}");
            _pngBytes = null;
        }
    }

    public static void Shutdown()
    {
        if (_retryCoroutine != null && _host != null)
        {
            try { _host.StopCoroutine(_retryCoroutine); } catch { }
        }
        _retryCoroutine = null;
        _host = null;
        _pngBytes = null;
        _applied = false;
    }

    private static IEnumerator RetryLoop()
    {
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            yield return RetryDelay;
            if (TryApply())
            {
                _retryCoroutine = null;
                yield break;
            }

            if (attempt >= 2 && SplashScreen.isFinished)
                break;
        }

        _retryCoroutine = null;
        _pngBytes = null;
    }

    private static bool TryApply()
    {
        if (_applied || _pngBytes == null)
            return _applied;

        var textures = Resources.FindObjectsOfTypeAll<Texture2D>();
        for (int i = 0; i < textures.Length; i++)
        {
            var tex = textures[i];
            if (tex == null || !string.Equals(NormalizeName(tex.name), TargetTextureName, StringComparison.Ordinal))
                continue;

            try
            {
                if (!ImageConversion.LoadImage(tex, _pngBytes, markNonReadable: true) ||
                    tex.width != ExpectedWidth || tex.height != ExpectedHeight)
                    return false;

                ExpandReferencingSprites(tex);
                tex.name = TargetTextureName;
                _pngBytes = null;
                _applied = true;
                Plugin.Log.LogInfo("[StartupSplash] Localized flashing-lights warning splash texture.");
                return true;
            }
            catch
            {
                return false;
            }
        }

        return false;
    }

    private static void ExpandReferencingSprites(Texture2D texture)
    {
        int texId = texture.GetInstanceID();
        var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int i = 0; i < sprites.Length; i++)
        {
            var sp = sprites[i];
            if (sp == null)
                continue;

            try
            {
                if (sp.texture == null || sp.texture.GetInstanceID() != texId)
                    continue;

                var rect = sp.rect;
                if (rect.width <= 0f || rect.height <= 0f)
                    continue;

                var verts = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0f, rect.height),
                    new Vector2(rect.width, rect.height),
                    new Vector2(rect.width, 0f)
                };
                sp.OverrideGeometry(verts, FullRectTriangles);
            }
            catch { }
        }
    }

    private static string NormalizeName(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return string.Empty;

        const string suffix = " (Instance)";
        return name!.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
            ? name.Substring(0, name.Length - suffix.Length)
            : name;
    }
}
