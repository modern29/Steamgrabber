using System.Text.RegularExpressions;
using InnerNet;
using Il2CppInterop.Runtime;

namespace PlatformPeek;

internal static class SteamIds
{
    // Field names Innersloth has used / could use for a raw platform ID.
    private static readonly string[] Candidates =
    {
        "SteamId", "SteamID", "SteamId64", "SteamID64", "SteamIdString", "XboxPlatformId"
    };

    private static readonly Regex Steam64 = new(@"^7656119\d{10}$", RegexOptions.Compiled);

    public static bool LooksLikeSteamId64(string s) =>
        !string.IsNullOrEmpty(s) && Steam64.IsMatch(s);

    /// <summary>Best-effort read of a SteamID64 from platform data. Never throws.</summary>
    public static bool TryGet(PlatformSpecificData data, out string steamId64)
    {
        steamId64 = null;
        if (data == null) return false;

        foreach (var name in Candidates)
        {
            var raw = ReadField(data, name);
            if (LooksLikeSteamId64(raw)) { steamId64 = raw; return true; }
        }

        // Legacy fallback: pre-EOS clients put the SteamID64 straight into Puid.
        try
        {
            if (data.Platform == Platforms.Steam && LooksLikeSteamId64(data.Puid))
            {
                steamId64 = data.Puid;
                return true;
            }
        }
        catch { }

        return false;
    }

    private static string ReadField(PlatformSpecificData data, string fieldName)
    {
        try
        {
            var field = data.GetIl2CppType().GetField(fieldName);
            return field?.GetValue(data)?.ToString();
        }
        catch { return null; }
    }

    public static string ProfileUrl(string steamId64) =>
        $"https://steamcommunity.com/profiles/{steamId64}";

    public static string PlatformLabel(PlatformSpecificData data)
    {
        try { return data?.Platform.ToString() ?? "Unknown"; }
        catch { return "Unknown"; }
    }
}
