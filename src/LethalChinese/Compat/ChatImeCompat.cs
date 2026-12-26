using System;
using System.Reflection;
using HarmonyLib;
using LethalChinese.Config;
using LethalChinese.Fonts;
using LethalChinese.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LethalChinese.Compat;

/// <summary>
/// Lightweight Chinese IME composition guard for in-game chat and terminal input.
/// Prevents pressing Enter to confirm an IME candidate from prematurely submitting chat or terminal commands.
/// </summary>
internal static class ChatImeCompat
{
    private static Keyboard? _keyboard;
    private static bool _eventComposing;
    private static int _lastComposingFrame = -100;

    private static bool _fontUpdateGuardInstalled;

    public static void Install(Harmony harmony)
    {
        TryPatch(harmony, typeof(HUDManager).GetMethod("EnableChat_performed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), postfix: nameof(EnableChatPostfix));
        TryPatch(harmony, typeof(HUDManager).GetMethod("SubmitChat_performed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(SubmitChatPrefix));
        TryPatch(harmony, typeof(Terminal).GetMethod("OnSubmit", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(TerminalSubmitPrefix));
        TryPatch(harmony, typeof(TMP_InputField).GetMethod("KeyPressed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), prefix: nameof(TmpInputKeyPressedPrefix));
        EnsureLateCompatHooks(harmony);
    }

    /// <summary>
    /// Safe idempotent hook for late-loaded chat submit replacement mods (e.g. rectorado-FontUpdate,
    /// which short-circuits HUDManager.SubmitChat_performed and routes Enter through chatTextField.onSubmit).
    /// </summary>
    public static void EnsureLateCompatHooks(Harmony harmony)
    {
        if (_fontUpdateGuardInstalled || !LethalChineseConfig.EnableModCompat.Value || !LethalChineseConfig.EnableModpackCompat.Value)
            return;

        try
        {
            MethodInfo? target = null;
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (!string.Equals(assemblies[i].GetName().Name, "FontUpdate", StringComparison.OrdinalIgnoreCase))
                    continue;

                var patchType = assemblies[i].GetType("HUDManagerPatch", throwOnError: false);
                target = patchType?.GetMethod(
                    "OnSubmitChat",
                    BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(string) },
                    null);
                if (target != null)
                    break;
            }

            if (target == null)
                return;

            var pre = new HarmonyMethod(typeof(ChatImeCompat), nameof(FontUpdateOnSubmitChatPrefix))
            {
                priority = Priority.First
            };
            harmony.Patch(target, prefix: pre);
            _fontUpdateGuardInstalled = true;
            Plugin.Log.LogInfo("[ChatIME] Installed rectorado-FontUpdate OnSubmitChat IME guard.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[ChatIME] Skipped FontUpdate OnSubmitChat guard: {ex.Message}");
        }
    }

    private static bool FontUpdateOnSubmitChatPrefix()
    {
        if (Plugin.IsShuttingDown || !LethalChineseConfig.EnableModpackCompat.Value)
            return true;

        return !IsImeComposingOrJustCommitted();
    }

    public static void Shutdown()
    {
        if (_keyboard != null)
        {
            _keyboard.onIMECompositionChange -= OnImeCompositionChanged;
            _keyboard = null;
        }
        _eventComposing = false;
    }

    private static void TryPatch(Harmony harmony, MethodBase? method, string? prefix = null, string? postfix = null)
    {
        if (method == null) return;
        try
        {
            var pre = prefix != null ? new HarmonyMethod(typeof(ChatImeCompat), prefix) : null;
            var post = postfix != null ? new HarmonyMethod(typeof(ChatImeCompat), postfix) : null;
            harmony.Patch(method, prefix: pre, postfix: post);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"[ChatIME] Skipped {method.DeclaringType?.Name}.{method.Name}: {ex.Message}");
        }
    }

    private static void EnsureKeyboardSubscribed()
    {
        var kb = Keyboard.current;
        if (ReferenceEquals(kb, _keyboard))
            return;

        if (_keyboard != null)
            _keyboard.onIMECompositionChange -= OnImeCompositionChanged;

        _keyboard = kb;
        _eventComposing = false;
        if (_keyboard != null)
            _keyboard.onIMECompositionChange += OnImeCompositionChanged;
    }

    private static void OnImeCompositionChanged(IMECompositionString composition)
    {
        _eventComposing = composition.Count > 0;
        if (_eventComposing)
            _lastComposingFrame = Time.frameCount;
    }

    private static bool IsImeComposingOrJustCommitted()
    {
        EnsureKeyboardSubscribed();

        var input = EventSystem.current?.currentInputModule?.input;
        string comp = input != null ? input.compositionString : string.Empty;
        if (_eventComposing || !string.IsNullOrEmpty(comp))
        {
            _lastComposingFrame = Time.frameCount;
            return true;
        }

        // 2-frame grace window so the Enter key that confirms an IME candidate doesn't immediately submit
        return Time.frameCount - _lastComposingFrame <= 2;
    }

    private static void EnableChatPostfix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null || __instance.chatTextField == null)
            return;

        EnsureKeyboardSubscribed();
        PlayerNameCompatService.ApplyToChatUi(__instance);
        HudLayoutService.RefreshIfSlotsChanged(__instance);
    }

    private static bool SubmitChatPrefix(HUDManager __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null)
            return true;

        return !IsImeComposingOrJustCommitted();
    }

    private static bool TerminalSubmitPrefix(Terminal __instance)
    {
        if (Plugin.IsShuttingDown || __instance == null || !__instance.terminalInUse)
            return true;

        return !IsImeComposingOrJustCommitted();
    }

    private static readonly Type? EditStateType = typeof(TMP_InputField).GetNestedType("EditState", BindingFlags.NonPublic | BindingFlags.Public);
    private static readonly object? EditStateContinue = EditStateType != null ? Enum.ToObject(EditStateType, 0) : null;

    private static bool TmpInputKeyPressedPrefix(TMP_InputField __instance, Event evt, ref object? __result)
    {
        if (Plugin.IsShuttingDown || __instance == null || evt == null || !__instance.isFocused)
            return true;

        if ((evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) && IsImeComposingOrJustCommitted())
        {
            if (EditStateContinue != null)
                __result = EditStateContinue;
            return false;
        }

        return true;
    }
}
