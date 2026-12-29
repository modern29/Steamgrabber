using System;
using InnerNet;
using UnityEngine;

namespace PlatformPeek;

public class PanelBehaviour : MonoBehaviour
{
    private bool _open, _dragging;
    private Vector2 _scroll, _dragStart, _btnStart;
    private Rect _btnRect;
    private Rect _win = new(40, 110, 620, 420);
    private bool _init;

    private static float Size => Mathf.Max(40f, Plugin.ButtonSize.Value);

    public void Awake() => Rebuild();

    public void Rebuild()
    {
        _btnRect = new Rect(Plugin.ButtonX.Value, Plugin.ButtonY.Value, Size, Size);
        _init = true;
    }

    public void Update()
    {
        SteamApi.Update();
        if (Input.GetKeyDown(KeyCode.F8)) Toggle();
    }

    public void OnGUI()
    {
        if (!_init) Rebuild();
        if (AmongUsClient.Instance == null) return;

        if (_open) _win = GUILayout.Window(0x9E3779, _win, (GUI.WindowFunction)Draw, "PlatformPeek — tap button to close");

        if (Plugin.ShowButton.Value) DrawToggle();
    }

    private void DrawToggle()
    {
        var e = Event.current;
        var pos = e.mousePosition;

        switch (e.type)
        {
            case EventType.MouseDown when _btnRect.Contains(pos):
                _dragging = true;
                _dragStart = pos;
                _btnStart = _btnRect.position;
                e.Use();
                break;

            case EventType.MouseDrag when _dragging:
                var moved = _btnStart + (pos - _dragStart);
                moved.x = Mathf.Clamp(moved.x, 0, Screen.width - Size);
                moved.y = Mathf.Clamp(moved.y, 0, Screen.height - Size);
                _btnRect.position = moved;
                e.Use();
                break;

            case EventType.MouseUp when _dragging:
                _dragging = false;
                if ((pos - _dragStart).magnitude < 14f) Toggle();
                else Plugin.SaveButtonPos(_btnRect.x, _btnRect.y);
                e.Use();
                break;
        }

        var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(Size * 0.42f) };
        if (GUI.Button(_btnRect, _open ? "×" : "PP", style)) { }
    }

    private void Toggle()
    {
        _open = !_open;
        if (_open && _win.x + _win.width > Screen.width) _win.x = Mathf.Max(0, Screen.width - _win.width);
        if (_open && _win.y + _win.height > Screen.height) _win.y = Mathf.Max(0, Screen.height - _win.height);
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
            GUILayout.Label($"<b>{cd.PlayerName}</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label($"Platform: {SteamIds.PlatformLabel(cd.PlatformData)}   ClientID: {cd.Id}");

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
                        GUILayout.Label("Account created: " +
                            DateTimeOffset.FromUnixTimeSeconds(p.CreatedUtc).UtcDateTime.ToString("yyyy-MM-dd"));
                    GUILayout.Label($"Visibility: {(p.Visibility == 3 ? "public" : "private/limited")}");
                }
                else if (!string.IsNullOrWhiteSpace(Plugin.ApiKey.Value)) GUILayout.Label("fetching…");

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Copy URL")) GUIUtility.systemCopyBuffer = SteamIds.ProfileUrl(sid);
                if (GUILayout.Button("Open in browser")) Application.OpenURL(SteamIds.ProfileUrl(sid));
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label("No SteamID64 in platform data.");

            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
        GUI.DragWindow();
    }
}
