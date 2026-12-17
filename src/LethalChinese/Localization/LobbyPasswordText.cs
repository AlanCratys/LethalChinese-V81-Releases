using System;
using LethalChinese.Config;

namespace LethalChinese.Localization;

internal static class LobbyPasswordText
{
    internal const string Error = "You have entered an incorrect password.";

    internal static string Notification(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.EndsWith(Error, StringComparison.Ordinal))
            return text;
        bool tw = LethalChineseConfig.IsTraditional;
        return text.Substring(0, text.Length - Error.Length)
            .Replace("Password Protection:", tw ? "密碼保護：" : "密码保护：")
            + (tw ? "房間密碼錯誤，請重新輸入。" : "房间密码错误，请重新输入。");
    }

    internal static string Hint(bool joining) => LethalChineseConfig.IsTraditional
        ? (joining ? "請輸入房間密碼" : "留空則不設密碼")
        : (joining ? "请输入房间密码" : "留空则不设密码");
}
