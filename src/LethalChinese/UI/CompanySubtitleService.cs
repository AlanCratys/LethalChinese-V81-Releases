using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using LethalChinese.Fonts;
using LethalChinese.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LethalChinese.UI;

/// <summary>
/// Lightweight timed Chinese subtitles for the ship intro speaker, 0-days-left alert,
/// fired voiceline, TV tip channel, and Company desk microphone lines.
/// Automatically disables itself if an external Subtitles mod is installed.
/// </summary>
internal static class CompanySubtitleService
{
    private readonly struct Cue
    {
        public readonly float Start;
        public readonly float End;
        public readonly string Text;

        public Cue(float start, float end, string text)
        {
            Start = start;
            End = end;
            Text = text;
        }
    }

    private sealed class ActivePlayback
    {
        public AudioSource Source;
        public AudioClip Clip;
        public Cue[] Cues;
        public float Elapsed;
        public int Priority;

        public ActivePlayback(AudioSource source, AudioClip clip, Cue[] cues, int priority)
        {
            Source = source;
            Clip = clip;
            Cues = cues;
            Priority = priority;
        }
    }

    private sealed class SubtitleDriver : MonoBehaviour
    {
        private void Update() => Tick(Time.unscaledDeltaTime);
    }

    private static readonly Dictionary<string, Cue[]> Tracks = CreateTracks();
    private static readonly HashSet<int> CompanySpeakerIds = new();
    private static readonly HashSet<int> TvSourceIds = new();
    private static readonly List<ActivePlayback> Playbacks = new(4);

    private static bool _externalSubtitleModDetected;
    private static GameObject? _root;
    private static TextMeshProUGUI? _text;
    private static string _lastShown = string.Empty;

    public static void ResetForHud(HUDManager? hud)
    {
        DestroyUi();
        Playbacks.Clear();
        _externalSubtitleModDetected = DetectExternalSubtitlePlugin();

        if (_externalSubtitleModDetected || hud == null || hud.HUDContainer == null)
            return;

        CreateUi(hud);
    }

    public static void RegisterCompanyDesk(DepositItemsDesk? desk)
    {
        if (desk?.speakerAudio != null)
            CompanySpeakerIds.Add(desk.speakerAudio.GetInstanceID());
    }

    public static void RegisterTv(TVScript? tv)
    {
        if (tv?.tvSFX != null)
            TvSourceIds.Add(tv.tvSFX.GetInstanceID());
    }

    public static void UnregisterTv(TVScript? tv)
    {
        if (tv?.tvSFX == null) return;
        TvSourceIds.Remove(tv.tvSFX.GetInstanceID());
        StopForSource(tv.tvSFX);
    }

    public static void OnTvPowerChanged(TVScript? tv, bool on)
    {
        if (!on && tv?.tvSFX != null)
            StopForSource(tv.tvSFX);
    }

    public static void OnShipSpeakerDisabled(StartOfRound? round)
    {
        if (round?.speakerAudioSource != null)
            StopForSource(round.speakerAudioSource);
    }

    public static void OnAudioSourcePlay(AudioSource? source)
    {
        if (Plugin.IsShuttingDown || _externalSubtitleModDetected || source == null || source.clip == null)
            return;

        if (TvSourceIds.Contains(source.GetInstanceID()))
            TryStart(source, source.clip, priority: 1);
    }

    public static void OnAudioSourcePlayOneShot(AudioSource? source, AudioClip? clip)
    {
        if (Plugin.IsShuttingDown || _externalSubtitleModDetected || source == null || clip == null)
            return;

        int id = source.GetInstanceID();
        if (TvSourceIds.Contains(id))
            return;

        if (StartOfRound.Instance != null && ReferenceEquals(source, StartOfRound.Instance.speakerAudioSource))
            TryStart(source, clip, priority: 3);
        else if (CompanySpeakerIds.Contains(id))
            TryStart(source, clip, priority: 2);
    }

    public static void Shutdown()
    {
        DestroyUi();
        CompanySpeakerIds.Clear();
        TvSourceIds.Clear();
        Playbacks.Clear();
    }

    private static void TryStart(AudioSource source, AudioClip clip, int priority)
    {
        if (!Tracks.TryGetValue(clip.name, out var cues))
            return;

        StopForSource(source);
        Playbacks.Add(new ActivePlayback(source, clip, cues, priority));
    }

    private static void StopForSource(AudioSource source)
    {
        for (int i = Playbacks.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(Playbacks[i].Source, source))
                Playbacks.RemoveAt(i);
        }
    }

    private static void Tick(float dt)
    {
        if (_root == null || _text == null)
            return;

        string bestLine = string.Empty;
        int bestPriority = -1;

        for (int i = Playbacks.Count - 1; i >= 0; i--)
        {
            var pb = Playbacks[i];
            pb.Elapsed += dt;

            float maxDuration = pb.Clip != null ? pb.Clip.length + 0.5f : 40f;
            if (pb.Source == null || !pb.Source.isActiveAndEnabled || pb.Elapsed > maxDuration)
            {
                Playbacks.RemoveAt(i);
                continue;
            }

            if (pb.Priority >= bestPriority)
            {
                for (int c = 0; c < pb.Cues.Length; c++)
                {
                    var cue = pb.Cues[c];
                    if (pb.Elapsed >= cue.Start && pb.Elapsed <= cue.End)
                    {
                        bestLine = cue.Text;
                        bestPriority = pb.Priority;
                        break;
                    }
                }
            }
        }

        if (string.IsNullOrEmpty(bestLine))
        {
            if (_root.activeSelf)
                _root.SetActive(false);
            _lastShown = string.Empty;
        }
        else
        {
            string localized = ChineseVariantConverter.ApplyVariant(bestLine);
            if (!string.Equals(localized, _lastShown, StringComparison.Ordinal))
            {
                _text.text = localized;
                _lastShown = localized;
            }
            if (!_root.activeSelf)
                _root.SetActive(true);
        }
    }

    private static void CreateUi(HUDManager hud)
    {
        var go = new GameObject("LethalChinese_CompanySubtitles", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ContentSizeFitter), typeof(HorizontalLayoutGroup));
        go.transform.SetParent(hud.HUDContainer.transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 118f);

        var bg = go.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.78f);
        bg.raycastTarget = false;

        var layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 8, 8);
        layout.childAlignment = TextAnchor.MiddleCenter;

        var fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);

        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        if (FontEngine.PrimaryChineseFont != null)
            tmp.font = FontEngine.PrimaryChineseFont;
        tmp.fontSize = 22f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;

        go.AddComponent<SubtitleDriver>();
        go.SetActive(false);

        _root = go;
        _text = tmp;
        _lastShown = string.Empty;
    }

    private static void DestroyUi()
    {
        if (_root != null)
            UnityEngine.Object.Destroy(_root);
        _root = null;
        _text = null;
        _lastShown = string.Empty;
    }

    private static bool DetectExternalSubtitlePlugin()
    {
        foreach (var kvp in Chainloader.PluginInfos)
        {
            if (kvp.Key.IndexOf("Subtitle", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    private static Dictionary<string, Cue[]> CreateTracks()
    {
        return new Dictionary<string, Cue[]>(StringComparer.Ordinal)
        {
            ["IntroCompanySpeech"] = new[]
            {
                new Cue(0f, 5f, "[公司提示音]"),
                new Cue(7.31f, 10.05f, "欢迎来到上班第一天！"),
                new Cue(10.14f, 12.35f, "这是配发给你们的自动驾驶飞船"),
                new Cue(12.44f, 15.20f, "合同期间，你们将在这里用餐和休息"),
                new Cue(15.28f, 19.75f, "[高速播放的模糊语音]"),
                new Cue(19.94f, 21.60f, "请把这里当作自己的家"),
                new Cue(21.69f, 23.70f, "要完成入职流程"),
                new Cue(23.77f, 25.60f, "请查看操作手册"),
                new Cue(25.65f, 28.20f, "并登录飞船上的电脑终端"),
                new Cue(28.29f, 31.00f, "我们相信，你会成为公司的宝贵资产"),
                new Cue(31.035f, 32.75f, "宝贵……公司的宝贵资产……"),
                new Cue(32.83f, 35.10f, "资产……宝贵……宝贵……公司的宝贵资产……"),
                new Cue(35.235f, 37.129f, "宝贵……资……资产……")
            },
            ["0DaysLeftAlert"] = new[]
            {
                new Cue(0f, 4.8f, "[公司提示音]"),
                new Cue(4.969f, 7.10f, "请立即前往公司大楼"),
                new Cue(7.189f, 9.60f, "出售废料和其他物品"),
                new Cue(9.758f, 13.00f, "距离完成利润指标的期限只剩零天"),
                new Cue(13.085f, 14.80f, "你可以通过终端"),
                new Cue(14.874f, 17.061f, "让自动驾驶系统前往公司大楼")
            },
            ["FiredVoiceline"] = new[]
            {
                new Cue(0.15f, 2.18f, "由于你们未能完成利润指标"),
                new Cue(2.20f, 4.30f, "工作表现被评定为低于标准"),
                new Cue(5.47f, 7.52f, "欢迎进入公司的惩戒流程")
            },
            ["SnareFleaTipChannel"] = new[]
            {
                new Cue(0.33f, 2.75f, "如果某个实体接触了船员"),
                new Cue(2.83f, 5.20f, "请不要立即采取自卫措施"),
                new Cue(5.30f, 7.40f, "请先询问该船员以下问题："),
                new Cue(7.495f, 9.32f, "“这个实体有攻击性吗？”"),
                new Cue(9.41f, 10.58f, "“你受伤了吗？”"),
                new Cue(10.635f, 11.67f, "“你需要帮助吗？”"),
                new Cue(11.73f, 13.84f, "如果这些问题的答案都是“是”"),
                new Cue(13.92f, 15.82f, "再开始采取自卫措施"),
                new Cue(15.90f, 17.12f, "如果船员感到紧张"),
                new Cue(17.19f, 19.54f, "可以问一句：“今天过得怎么样？”"),
                new Cue(19.62f, 22.147f, "感谢配合，祝你旅途愉快！")
            },
            ["Mic1"] = new[] { new Cue(0f, 10f, "你们的工作让公司十分满意") },
            ["Mic2"] = new[] { new Cue(0f, 10f, "我们重视你们的投入") },
            ["Mic4"] = new[] { new Cue(0f, 10f, "你们的辛勤工作对公司极具价值") },
            ["Mic9"] = new[] { new Cue(0f, 10f, "你们诚实的工作对公司极具价值") },
            ["Mic10"] = new[] { new Cue(0f, 10f, "你们是真正的专业人士") },
            ["Mic3"] = new[] { new Cue(0f, 10f, "我们需要你们…… [信号故障]") },
            ["Mic6"] = new[] { new Cue(0f, 10f, "[失真的喊声]") },
            ["Mic7"] = new[] { new Cue(0f, 10f, "公司必须保持满意……公司必…… [信号中断]") },
            ["Mic8"] = new[] { new Cue(0f, 10f, "这面墙无法困住…… [信号故障]") },
            ["Mic11"] = new[] { new Cue(0f, 10f, "让我们的投资者满意") }
        };
    }
}
