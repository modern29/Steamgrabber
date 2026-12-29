using System;
using InnerNet;
using UnityEngine;

namespace PlatformPeek;

public class PanelBehaviour : MonoBehaviour
{
    private bool _open;
    private Vector2 _scroll;
    private Rect _win = new(40, 40, 620, 420);

    public void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8)) _open = !_open;
    }

    public void OnGUI()
    {
        if (!_open || AmongUsClient.Instance == null) return;
        _win = GUILayout.Window(0x9E3779, _win, Draw, "PlatformPeek — F8 to close");
    }

    private void Draw(int id)
    {
        var clients = AmongUsClient.Instance.allClients;
        _scroll = GUILayout.BeginScrollView(_scroll);

        for (int i = 0; i < clients.Count; i++)
        {
            var cd = clients[i];
            if (cd == null) continue;
            if (!Plugin.ShowSelf.Value && cd.Id == AmongUsClient.Instance.ClientId) continue;

            GUILayout.BeginVertical("box");
            GUILayout.Label($"<b>{cd.PlayerName}</b>", Rich());

            var plat = SteamIds.PlatformLabel(cd.PlatformData);
            GUILayout.Label($"Platform: {plat}   ClientID: {cd.Id}");

            if (Plugin.IdsByClient.TryGetValue(cd.Id, out var sid))
            {
                GUILayout.Label($"SteamID64: {sid}");
                GUILayout.Label(SteamIds.ProfileUrl(sid));

                var p = SteamApi.Get(sid);
                if (p is { Fetched: true })
                {
                    GUILayout.Label($"Persona: {p.PersonaName ?? "?"}");
                    if (!string.IsNullOrEmpty(p.Country)) GUILayout.Label($"Country: {p.Country}");
                    if (p.CreatedUtc > 0)
                        GUILayout.Label($"Account created: " +
                            DateTimeOffset.FromUnixTimeSeconds(p.CreatedUtc).UtcDateTime.ToString("yyyy-MM-dd"));
                    GUILayout.Label($"Visibility: {(p.Visibility == 3 ? "public" : "private/limited")}");
                }
                else if (!string.IsNullOrWhiteSpace(Plugin.ApiKey.Value)) GUILayout.Label("fetching…");

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Copy URL"))
                    GUIUtility.systemCopyBuffer = SteamIds.ProfileUrl(sid);
                if (GUILayout.Button("Open in browser"))
                    Application.OpenURL(SteamIds.ProfileUrl(sid));
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("No SteamID64 in platform data.");
            }

            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
        GUI.DragWindow();
    }

    private static GUIStyle Rich()
    {
        var s = new GUIStyle(GUI.skin.label) { richText = true };
        return s;
    }
}
