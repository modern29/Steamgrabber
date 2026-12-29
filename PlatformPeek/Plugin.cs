using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using InnerNet;
using Reactor;
using UnityEngine;

namespace PlatformPeek;

[BepInPlugin(PluginGuid, "PlatformPeek", "1.0.0")]
[BepInProcess("Among Us.exe")]
[BepInDependency(ReactorPlugin.Id, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("FusionCore", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    internal const string PluginGuid = "modern29.platformpeek";
    internal static Plugin Instance { get; private set; }
    internal static Harmony Harmony { get; private set; }

    internal static ConfigEntry<string> ApiKey;
    internal static ConfigEntry<bool> PostToChat, ShowSelf;
    internal static ConfigEntry<bool> ShowButton;
    internal static ConfigEntry<float> ButtonX, ButtonY, ButtonSize;
    internal static PanelBehaviour Panel { get; private set; }

    internal static readonly Dictionary<int, string> IdsByClient = new();

    public override void Load()
    {
        Instance = this;
        ApiKey    = Config.Bind("Steam",  "WebApiKey", "",
            "Optional Steam Web API key for persona/avatar/creation info. https://steamcommunity.com/dev/apikey");
        PostToChat = Config.Bind("Display", "PostToChat", true, "Announce resolved profiles in lobby chat.");
        ShowSelf   = Config.Bind("Display", "ShowSelf",   true, "Include your own row in the panel.");
        ShowButton = Config.Bind("Button", "Enabled", true, "Show the on-screen toggle button.");
        ButtonX    = Config.Bind("Button", "X", 20f, "Button X position.");
        ButtonY    = Config.Bind("Button", "Y", 120f, "Button Y position.");
        ButtonSize = Config.Bind("Button", "Size", 56f, "Button size in pixels.");

        Harmony = new Harmony(PluginGuid);
        Harmony.PatchAll();

        Panel = AddComponent<PanelBehaviour>();
        Log.LogInfo("PlatformPeek loaded.");
    }

    internal static void OnClientJoined(ClientData data)
    {
        try
        {
            if (data?.PlatformData == null) return;

            if (!SteamIds.TryGet(data.PlatformData, out var id))
            {
                Instance.Log.LogInfo($"[{data.PlayerName}] platform={SteamIds.PlatformLabel(data.PlatformData)} " +
                                     "— no SteamID64.");
                return;
            }

            IdsByClient[data.Id] = id;
            var url = SteamIds.ProfileUrl(id);
            Instance.Log.LogInfo($"[{data.PlayerName}] steam={id} {url}");

            if (!string.IsNullOrWhiteSpace(ApiKey.Value) && SteamApi.NeedsFetch(id))
                SteamApi.Fetch(ApiKey.Value, id);

            if (PostToChat.Value && HudManager.InstanceExists)
                PostLine($"{data.PlayerName} → {url}");
        }
        catch (Exception e) { Instance.Log.LogWarning(e); }
    }

    private static void PostLine(string msg)
    {
        try
        {
            var self = PlayerControl.LocalPlayer;
            if (self == null) return;
            HudManager.Instance.Chat.AddChat(self, msg);
        }
        catch { }
    }

    internal static void SaveButtonPos(float x, float y)
    {
        ButtonX.Value = x;
        ButtonY.Value = y;
        Instance.Config.Save();
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
internal static class JoinPatch
{
    public static void Postfix(ClientData data) => Plugin.OnClientJoined(data);
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerLeft))]
internal static class LeavePatch
{
    public static void Postfix(ClientData data)
    {
        if (data != null) Plugin.IdsByClient.Remove(data.Id);
    }
}
