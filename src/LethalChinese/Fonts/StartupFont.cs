using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;

namespace LethalChinese.Fonts;

internal static class StartupFont
{
    const string WenKai = "https://raw.githubusercontent.com/lxgw/LxgwWenKai/v1.521/fonts/TTF/LXGWWenKai-Regular.ttf";
    const string Digest = "B64B7ADD297672BF04C54CE229678DDF09B4F9671CB1ECE1F24C868F4226EDD0";
    const int MaxBytes = 48 * 1024 * 1024;
    static Task<string>? pending;
    internal static string? Selected { get; private set; }
    internal static ConfigEntry<bool> Download = null!;

    internal static void Initialize(ConfigFile config, string root, bool automatic)
    {
        Download = config.Bind("Fonts", "AutoDownload", true, "（仅客户端，修改后重启生效，默认 true）AutoKai 缺少本机华文楷体时，开启后后台下载并校验 SHA-256 字体缓存；关闭后不联网，仅使用已有缓存或系统回退字体。");
        var url = config.Bind("Fonts", "LicensedFontUrl", "", "（仅客户端，修改后重启生效，默认留空）可选的已授权 HTTPS 字体直链，需同时填写 LicensedFontSHA256；留空时默认使用开源霞鹜文楷。").Value.Trim();
        var hash = config.Bind("Fonts", "LicensedFontSHA256", "", "（仅客户端，修改后重启生效，默认留空）授权字体文件的 64 位十六进制 SHA-256 校验值，仅支持 TTF、OTF、TTC。").Value.Trim().ToUpperInvariant();
        bool preferLocal = config.Bind("Fonts", "PreferLocalSTKaiti", true, "（仅客户端，修改后重启生效，默认 true）开启后 AutoKai 优先检测本机已安装的华文楷体；关闭后跳过本机华文楷体，直接使用缓存或配置的下载源。").Value;
        if (!automatic) return;
        if (preferLocal && FindLocal(root) is string local)
        {
            Selected = local;
            Plugin.Log.LogInfo("[Fonts] AutoKai selected local STKaiti");
            return;
        }
        if (url.Length == 0 && hash.Length == 0) { url = WenKai; hash = Digest; }
        if (!Uri.TryCreate(url, UriKind.Absolute, out var source) || source.Scheme != "https" ||
            hash.Length != 64 || !Array.TrueForAll(hash.ToCharArray(), Uri.IsHexDigit))
        {
            Plugin.Log.LogWarning("[Fonts] Invalid font URL or SHA-256");
            return;
        }
        var cache = Path.Combine(Paths.ConfigPath, "LethalChinese.fonts");
        bool download = Download.Value;
        pending = Task.Run(() => Fetch(source, hash, cache, download));
    }

    static string? FindLocal(string root)
    {
        foreach (string folder in new[] { Path.Combine(root, "assets", "fonts"), Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts") })
        foreach (string file in new[] { "华文楷体.ttf", "STKAITI.TTF" })
        {
            var path = Path.Combine(folder, file);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    internal static void Tick()
    {
        if (pending == null || !pending.IsCompleted) return;
        var completed = pending;
        pending = null;
        if (!completed.IsCompletedSuccessfully)
        {
            var cause = completed.Exception?.GetBaseException();
            Plugin.Log.LogWarning($"[Fonts] AutoKai unavailable, using system fallback. {cause?.GetType().Name} ({cause?.HResult})");
            return;
        }
        if (completed.Result.Length == 0) return;
        Selected = completed.Result;
        Plugin.Log.LogInfo("[Fonts] AutoKai verified cached font");
        if (Config.LethalChineseConfig.FontName.Value == "AutoKai") FontEngine.ReloadPrimaryFont();
    }

    static bool Valid(string path, string hash)
    {
        if (!File.Exists(path) || new FileInfo(path).Length is < 12 or > MaxBytes) return false;
        using var input = File.OpenRead(path);
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "") == hash;
    }

    internal static async Task<string> Fetch(Uri source, string hash, string cache, bool download)
    {
        foreach (var suffix in new[] { ".ttf", ".otf", ".ttc" })
        {
            var existing = Path.Combine(cache, hash + suffix);
            if (Valid(existing, hash)) return existing;
        }
        if (!download) return "";
        Directory.CreateDirectory(cache);
        string temp = Path.Combine(cache, Path.GetRandomFileName());
        try
        {
            using var timer = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            // Unity Mono may ignore the process proxy when fetching from GitHub.
            var proxy = Environment.GetEnvironmentVariable("HTTPS_PROXY") ?? Environment.GetEnvironmentVariable("ALL_PROXY");
            var bypass = Environment.GetEnvironmentVariable("NO_PROXY") ?? "";
            if (source.AbsoluteUri == WenKai && Uri.TryCreate(proxy, UriKind.Absolute, out var address) &&
                address.Scheme == "http" && !Array.Exists(bypass.Split(','), rule =>
                    rule.Trim() == "*" || ("." + source.Host).EndsWith("." + rule.Trim().TrimStart('.'), StringComparison.OrdinalIgnoreCase)))
                handler.Proxy = new WebProxy(address);
            using var http = new HttpClient(handler);
            using var response = await http.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, timer.Token);
            response.EnsureSuccessStatusCode();
            using var input = await response.Content.ReadAsStreamAsync();
            var buffer = new byte[65536];
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                int n;
                while ((n = await input.ReadAsync(buffer, 0, buffer.Length, timer.Token)) > 0)
                {
                    if (output.Length + n > MaxBytes) throw new InvalidDataException();
                    output.Write(buffer, 0, n);
                }
            }
            if (!Valid(temp, hash)) throw new InvalidDataException();
            using (var header = File.OpenRead(temp)) header.Read(buffer, 0, 4);
            string extension = BitConverter.ToString(buffer, 0, 4) switch
            {
                "00-01-00-00" => ".ttf", "4F-54-54-4F" => ".otf", "74-74-63-66" => ".ttc",
                _ => throw new InvalidDataException()
            };
            var target = Path.Combine(cache, hash + extension);
            if (File.Exists(target) && !Valid(target, hash)) File.Delete(target);
            try { File.Move(temp, target); }
            catch (IOException) when (Valid(target, hash)) { }
            return target;
        }
        finally { File.Delete(temp); }
    }
}
