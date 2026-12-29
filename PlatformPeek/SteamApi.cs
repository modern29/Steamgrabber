using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine.Networking;

namespace PlatformPeek;

internal sealed class SteamProfile
{
    public string PersonaName, AvatarUrl, Country, ProfileUrl;
    public long CreatedUtc;
    public int Visibility;      // 1 private, 3 public
    public bool Fetched;
}

internal static class SteamApi
{
    private static readonly Dictionary<string, SteamProfile> Cache = new();
    public static SteamProfile Get(string id) =>
        Cache.TryGetValue(id, out var p) ? p : null;

    public static bool NeedsFetch(string id) => !Cache.ContainsKey(id);

    public static void Fetch(string apiKey, string steamId64)
    {
        if (Cache.ContainsKey(steamId64)) return;
        Cache[steamId64] = new SteamProfile();   // placeholder = "in flight"

        Plugin.Panel.StartCoroutine(FetchRoutine(apiKey, steamId64));
    }

    private static IEnumerator FetchRoutine(string apiKey, string steamId64)
    {
        var url = "https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v2/" +
                  $"?key={UnityWebRequest.EscapeURL(apiKey)}&steamids={steamId64}";
        var req = UnityWebRequest.Get(url);
        yield return req.SendWebRequest();

        try
        {
            if (req.result != UnityWebRequest.Result.Success)
                Cache.Remove(steamId64);
            else
            {
                var json = req.downloadHandler.text;
                if (!json.Contains(steamId64))
                    Cache.Remove(steamId64);
                else
                {
                    var p = new SteamProfile { Fetched = true };
                    p.PersonaName = Grab(json, "personaname");
                    p.AvatarUrl   = Grab(json, "avatarfull");
                    p.ProfileUrl  = Grab(json, "profileurl");
                    p.Country     = Grab(json, "loccountrycode");
                    if (long.TryParse(Grab(json, "timecreated"), out var t)) p.CreatedUtc = t;
                    if (int.TryParse(Grab(json, "communityvisibilitystate"), out var v)) p.Visibility = v;

                    Cache[steamId64] = p;
                }
            }
        }
        catch { Cache.Remove(steamId64); }
        finally { req.Dispose(); }
    }

    private static string Grab(string json, string key)
    {
        var m = Regex.Match(json, $"\"{key}\"\\s*:\\s*\"?([^\",}}]+)\"?");
        return m.Success ? m.Groups[1].Value.Trim('"') : null;
    }
}
