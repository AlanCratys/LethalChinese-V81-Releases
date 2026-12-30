// Test-only stand-ins. No scene objects, rendering, Harmony or BepInEx are exercised.
namespace LethalChinese.Config
{
    enum MoonNameStyle { Both, ChineseOnly }
    class Setting { public MoonNameStyle Value { get; set; } }
    class BoolSetting { public bool Value { get; set; } = true; }

    static class LethalChineseConfig
    {
        public static Setting MoonStyle = new();
        public static BoolSetting EnableModpackCompat = new() { Value = true };
        public static BoolSetting EnableLethalConfigTranslation = new();
        public static bool IsLethalConfigTranslationEnabled => EnableLethalConfigTranslation.Value;
        public static bool IsTraditional;
        public static event Action? OnLanguageChanged;
        public static void Change() => OnLanguageChanged?.Invoke();
    }
}

class Plugin
{
    public static Plugin Log = new();
    public int Loads { get; private set; }
    public int Warnings { get; private set; }
    public bool ThrowOnWarning { get; set; } = true;
    public void LogInfo(string text)
    {
        if (text.StartsWith("[Locale] Loaded ")) Loads++;
        Console.WriteLine(text);
    }
    public void LogWarning(string text)
    {
        Warnings++;
        if (ThrowOnWarning) throw new Exception(text);
        Console.WriteLine("[WARN] " + text);
    }
}

class LobbySlot { public object LobbyName = new(), playerCount = new(); }
namespace Fonts
{
    class FontEngine { public static void EnsureFontAssetHasChineseFallback(object font) { } }
}
namespace UnityEngine
{
    class Resources { public static T[] FindObjectsOfTypeAll<T>() => []; }
    class Transform { public T[] GetComponentsInChildren<T>(bool inactive) => []; }
    class Obj { public Obj scene => this; public bool IsValid() => true; }
}
namespace TMPro
{
    class TMP_Text
    {
        public string text = "";
        public object font = new();
        public UnityEngine.Obj gameObject = new();
        public T? GetComponentInParent<T>() where T : class => null;
    }
    class TMP_InputField { public object placeholder = new(); }
    class TMP_Dropdown : TMP_Text
    {
        public List<TMP_Text> options = new();
        public void RefreshShownValue() { }
    }
}
