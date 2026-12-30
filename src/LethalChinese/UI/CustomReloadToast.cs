using LethalChinese.Fonts;
using LethalChinese.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LethalChinese.UI;

/// <summary>
/// Lightweight, non-blocking top-center TMP toast banner used to report hot-reload
/// and missing-draft export feedback on both the main menu and in-game HUD.
/// </summary>
internal static class CustomReloadToast
{
    private static GameObject? _root;
    private static CanvasGroup? _group;
    private static Image? _accentBar;
    private static TextMeshProUGUI? _label;
    private static float _hideAt;
    private static float _fadeStartAt;

    public static void Show(string message, bool isWarning = false, float durationSeconds = 4.5f)
    {
        if (Plugin.IsShuttingDown || string.IsNullOrEmpty(message))
            return;

        try
        {
            EnsureCreated();
            if (_root == null || _group == null || _label == null || _accentBar == null)
                return;

            var font = FontEngine.PrimaryChineseFont;
            if (font != null)
                _label.font = font;

            _label.text = ChineseVariantConverter.ApplyVariant(message);
            _accentBar.color = isWarning
                ? new Color(0.95f, 0.56f, 0.14f, 1f)
                : new Color(0.24f, 0.78f, 0.48f, 1f);

            _root.SetActive(true);
            _group.alpha = 1f;
            float now = Time.unscaledTime;
            _fadeStartAt = now + Mathf.Max(1.5f, durationSeconds - 0.6f);
            _hideAt = now + Mathf.Max(2.1f, durationSeconds);
        }
        catch
        {
            // Never disrupt gameplay or menu UI if Canvas creation is unavailable.
        }
    }

    public static void Tick()
    {
        if (_root == null || !_root.activeSelf || _group == null)
            return;

        float now = Time.unscaledTime;
        if (now >= _hideAt)
        {
            _group.alpha = 0f;
            _root.SetActive(false);
            return;
        }

        if (now >= _fadeStartAt)
        {
            float span = Mathf.Max(0.05f, _hideAt - _fadeStartAt);
            _group.alpha = Mathf.Clamp01((_hideAt - now) / span);
        }
    }

    public static void Shutdown()
    {
        if (_root != null)
        {
            Object.Destroy(_root);
            _root = null;
        }
        _group = null;
        _accentBar = null;
        _label = null;
    }

    private static void EnsureCreated()
    {
        if (_root != null)
            return;

        _root = new GameObject("LethalChinese_ToastCanvas");
        Object.DontDestroyOnLoad(_root);

        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _group = _root.AddComponent<CanvasGroup>();
        _group.interactable = false;
        _group.blocksRaycasts = false;

        var panelObj = new GameObject("ToastPanel");
        panelObj.transform.SetParent(_root.transform, false);
        var panelRt = panelObj.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 1f);
        panelRt.anchorMax = new Vector2(0.5f, 1f);
        panelRt.pivot = new Vector2(0.5f, 1f);
        panelRt.anchoredPosition = new Vector2(0f, -24f);
        panelRt.sizeDelta = new Vector2(860f, 88f);

        var bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.08f, 0.10f, 0.90f);
        bg.raycastTarget = false;

        var barObj = new GameObject("AccentBar");
        barObj.transform.SetParent(panelObj.transform, false);
        var barRt = barObj.AddComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0f, 0f);
        barRt.anchorMax = new Vector2(0f, 1f);
        barRt.pivot = new Vector2(0f, 0.5f);
        barRt.anchoredPosition = Vector2.zero;
        barRt.sizeDelta = new Vector2(6f, 0f);
        _accentBar = barObj.AddComponent<Image>();
        _accentBar.raycastTarget = false;

        var textObj = new GameObject("ToastText");
        textObj.transform.SetParent(panelObj.transform, false);
        var textRt = textObj.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(20f, 6f);
        textRt.offsetMax = new Vector2(-16f, -6f);

        _label = textObj.AddComponent<TextMeshProUGUI>();
        _label.fontSize = 21f;
        _label.color = new Color(0.96f, 0.97f, 0.98f, 1f);
        _label.alignment = TextAlignmentOptions.MidlineLeft;
        _label.enableWordWrapping = true;
        _label.overflowMode = TextOverflowModes.Ellipsis;
        _label.raycastTarget = false;
    }
}
