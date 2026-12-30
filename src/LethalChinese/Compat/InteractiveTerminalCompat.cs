using System;
using System.Reflection;
using HarmonyLib;
using LethalChinese.Config;
using LethalChinese.Fonts;
using LethalChinese.Localization;

namespace LethalChinese.Compat;

/// <summary>
/// Pure-reflection deferred compatibility layer for WhiteSpike-Interactive_Terminal_API
/// (used by Lategame Upgrades store, contracts, credit conversion, and trading screens).
/// Patches InteractiveTerminalManager.Update (concrete Unity MonoBehaviour entry point)
/// after Terminal.Start. Uses SetTextWithoutNotify + Terminal.modifyingText guard so
/// vanilla Terminal.TextChanged() never rolls back shorter CJK text to longer English text.
/// Steady-state cost is O(1) string comparison with zero reflection and zero allocations.
/// </summary>
internal static class InteractiveTerminalCompat
{
    private static bool _attempted;
    private static bool _loggedSuccess;
    private static bool _loggedError;
    private static FieldInfo? _terminalRefField;
    private static FieldInfo? _mainAppField;
    private static readonly FieldInfo? TerminalModifyingTextField =
        typeof(Terminal).GetField("modifyingText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private static string? _lastRaw;
    private static string? _lastTranslated;
    private static bool _lastTraditional;
    private static MoonNameStyle _lastMoonStyle;
    private static int _lastReloadVersion = -1;
    private static bool _reloadSubscribed;

    public static void EnsureInstalled(Harmony harmony)
    {
        if (_attempted || !LethalChineseConfig.IsModCompatEnabled)
            return;

        _attempted = true;

        try
        {
            var mgrType = LethalChineseConfig.FindType("InteractiveTerminalAPI.UI.InteractiveTerminalManager");
            if (mgrType == null)
                return;

            _terminalRefField = mgrType.GetField("terminalReference", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            _mainAppField = mgrType.GetField("mainApplication", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var updateMethod = mgrType.GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (_terminalRefField == null || updateMethod == null)
                return;

            var postfix = new HarmonyMethod(typeof(InteractiveTerminalCompat), nameof(ManagerUpdatePostfix));
            harmony.Patch(updateMethod, postfix: postfix);
            if (!_reloadSubscribed)
            {
                _reloadSubscribed = true;
                LocalizationEngine.OnReloaded += ClearCache;
            }
            Plugin.Log.LogInfo("[InteractiveTerminalCompat] Installed safely on InteractiveTerminalManager.Update.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[InteractiveTerminalCompat] Skipped InteractiveTerminalAPI hook: {ex.Message}");
        }
    }

    public static void ClearCache()
    {
        _lastRaw = null;
        _lastTranslated = null;
        _lastReloadVersion = -1;
    }

    private static void ManagerUpdatePostfix(object? __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null || _terminalRefField == null)
            return;

        try
        {
            if (_mainAppField != null && _mainAppField.GetValue(__instance) == null)
                return;

            if (_terminalRefField.GetValue(__instance) is not Terminal terminal || terminal == null || terminal.screenText == null)
                return;

            string raw = terminal.screenText.text;
            if (string.IsNullOrEmpty(raw))
                return;

            bool tw = LethalChineseConfig.IsTraditional;
            var moonStyle = LethalChineseConfig.MoonStyle != null ? LethalChineseConfig.MoonStyle.Value : MoonNameStyle.EnglishFirst;
            int reloadVer = LocalizationEngine.ReloadVersion;

            // Idempotency guard: if screen already holds our latest translated output for the current
            // language/moon style/reload version, skip immediately so translated CJK text is NEVER re-fed into Rewrite().
            if (_lastTranslated != null && string.Equals(raw, _lastTranslated, StringComparison.Ordinal))
            {
                if (tw == _lastTraditional && moonStyle == _lastMoonStyle && reloadVer == _lastReloadVersion)
                    return;

                // User switched language/moon style or hot-reloaded locales while screen stayed on _lastTranslated:
                // re-translate from the preserved original English _lastRaw if available.
                if (!string.IsNullOrEmpty(_lastRaw))
                    raw = _lastRaw!;
                else
                    return;
            }

            string translated;
            if (string.Equals(raw, _lastRaw, StringComparison.Ordinal) &&
                tw == _lastTraditional &&
                moonStyle == _lastMoonStyle &&
                reloadVer == _lastReloadVersion &&
                _lastTranslated != null)
            {
                translated = _lastTranslated;
            }
            else
            {
                if (terminal.screenText.textComponent != null)
                    FontEngine.EnsureFontAssetHasChineseFallback(terminal.screenText.textComponent.font);

                translated = InteractiveTerminalTranslator.Rewrite(raw);
                _lastRaw = raw;
                _lastTranslated = translated;
                _lastTraditional = tw;
                _lastMoonStyle = moonStyle;
                _lastReloadVersion = reloadVer;
            }

            if (!string.Equals(translated, terminal.screenText.text, StringComparison.Ordinal))
            {
                ApplyScreenTextSafely(terminal, translated);
                if (!_loggedSuccess)
                {
                    _loggedSuccess = true;
                    Plugin.Log.LogInfo("[InteractiveTerminalCompat] Rewrote interactive terminal screen successfully.");
                }
            }
        }
        catch (Exception ex)
        {
            if (!_loggedError)
            {
                _loggedError = true;
                Plugin.Log.LogWarning($"[InteractiveTerminalCompat] Rewrite error: {ex}");
            }
        }
    }

    private static void ApplyScreenTextSafely(Terminal terminal, string translated)
    {
        bool prevModifying = false;
        bool hasModifying = false;
        if (TerminalModifyingTextField != null)
        {
            try
            {
                prevModifying = (bool)TerminalModifyingTextField.GetValue(terminal);
                TerminalModifyingTextField.SetValue(terminal, true);
                hasModifying = true;
            }
            catch { }
        }

        try
        {
            terminal.currentText = translated;
            terminal.textAdded = 0;
            terminal.screenText.SetTextWithoutNotify(translated);
            if (terminal.screenText.textComponent != null)
                terminal.screenText.textComponent.text = translated;
            terminal.currentText = terminal.screenText.text;
            terminal.textAdded = 0;
        }
        finally
        {
            if (hasModifying && TerminalModifyingTextField != null)
            {
                try { TerminalModifyingTextField.SetValue(terminal, prevModifying); } catch { }
            }
        }
    }
}
