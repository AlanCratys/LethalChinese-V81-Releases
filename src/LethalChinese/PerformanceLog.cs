#nullable enable
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using LethalChinese.Localization;

namespace LethalChinese;

internal static class PerformanceLog
{
    private static readonly ConcurrentQueue<string> Rows = new();
    private static volatile bool running;
    private static Thread? writer;
    private static long last, interval, hits, misses;
    private static int frames;
    private static double peak;
    private static double Ms(long ticks) => 1000d*ticks/Stopwatch.Frequency;

    internal static void Start(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;
        try
        {
            var path = Path.Combine(directory,DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Process.GetCurrentProcess().Id);
            Directory.CreateDirectory(path);
            var file = Path.Combine(path,"timing.csv");
            File.WriteAllText(file,"local_end,event,ms,frames,peak_ms,hits,misses,hit_percent\n");
            running = LocalizationEngine.CountCache = true;
            writer = new Thread(() => Write(file)) { IsBackground=true, Name="LC timing log" };
            writer.Start();
            Plugin.Log.LogInfo("[Timing] "+file);
            foreach (var key in new[]{
                "RoundManager:FinishGeneratingLevel","RoundManager:BakeDunGenNavMesh",
                "RoundManager:GeneratedFloorPostProcessing","Unity.AI.Navigation.NavMeshSurface:BuildNavMesh",
                "LethalChinese.Textures.TextureEngine:Scan","LethalChinese.Textures.TextureEngine:ApplyToLoadedScene",
                "Scoops.service.TextureService:ResizeAllTextures","Scoops.service.SpongeService:DungeonLoaded",
                "CullFactory.Extenders.LevelGenerationExtender:OnDungeonGenerated",
                "CullFactory.Extenders.LevelGenerationExtender:OnLevelGenerated",
                "CullFactory.Extenders.SceneLoadingExtender:OnSceneLoaded",
                "CullFactory.Data.DungeonCullingInfo:CollectDungeonData"})
            {
                try
                {
                    var method = AccessTools.Method(key);
                    if (method == null || method.GetMethodBody()==null) { Row("missing."+key,0); continue; }
                    Plugin.HarmonyInstance.Patch(method,
                        prefix:new HarmonyMethod(typeof(PerformanceLog),nameof(Begin)){priority=Priority.First},
                        finalizer:new HarmonyMethod(typeof(PerformanceLog),nameof(End)){priority=Priority.Last});
                    Row("hook."+key,0);
                }
                catch(Exception ex) { Row("failed."+key+"."+ex.GetType().Name,0); }
            }
        }
        catch(Exception ex) { Stop(); Plugin.Log.LogWarning("[Timing] "+ex.Message); }
    }

    private static void Begin(out long __state) => __state=Stopwatch.GetTimestamp();
    private static void End(MethodBase __originalMethod,long __state)
    {
        if (running && __state!=0)
            Row(__originalMethod.DeclaringType?.FullName+"."+__originalMethod.Name,Ms(Stopwatch.GetTimestamp()-__state));
    }
    private static void Row(string name,double ms)
    {
        if (Rows.Count<4096) Rows.Enqueue(FormattableString.Invariant($"{DateTime.Now:yyyy-MM-ddTHH:mm:ss.fff},{name},{ms:F3},,,,,"));
    }

    internal static void Tick()
    {
        if (!running) return;
        long t=Stopwatch.GetTimestamp();
        if (last==0) { last=interval=t; return; }
        var delta=Ms(t-last);
        last=t;
        frames++;
        peak=Math.Max(peak,delta);
        if (delta>=50) Row("long_frame",delta);
        if (t-interval<Stopwatch.Frequency) return;
        long h=Interlocked.Read(ref LocalizationEngine.Hits), m=Interlocked.Read(ref LocalizationEngine.Misses);
        long dh=h-hits, dm=m-misses;
        Rows.Enqueue(FormattableString.Invariant($"{DateTime.Now:yyyy-MM-ddTHH:mm:ss.fff},unity,{Ms(t-interval):F3},{frames},{peak:F3},{dh},{dm},{100d*dh/Math.Max(1,dh+dm):F1}"));
        hits=h; misses=m; interval=t; frames=0; peak=0;
    }
    private static void Write(string file)
    {
        try
        {
            using var output = File.AppendText(file);
            while (running || !Rows.IsEmpty)
            {
                while (Rows.TryDequeue(out var row)) output.WriteLine(row);
                output.Flush();
                if (running) Thread.Sleep(500);
            }
        }
        catch { running=LocalizationEngine.CountCache=false; }
    }
    internal static void Stop()
    {
        running=LocalizationEngine.CountCache=false;
        writer?.Join(800);
    }
}
