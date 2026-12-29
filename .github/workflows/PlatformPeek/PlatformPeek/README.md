# PlatformPeek

Shows the SteamID64 + profile link of Steam players in your Among Us lobby.

## Install (works alongside Fusion)
1. Install Fusion + FusionCore as normal, and launch once so BepInEx generates its folders.
2. Drop `PlatformPeek.dll` into `<Fusion folder>/BepInEx/plugins/`.
3. Launch the game. Press **F8** in a lobby.

## Optional: persona/avatar info
Put a Steam Web API key in `BepInEx/config/PlatformPeek.cfg` under `WebApiKey`.
Without a key you still get the SteamID64 and a working profile URL.

## Notes
- SteamID64 is read from the platform blob by field-name probe, so it survives
  Innersloth renames. If a build sends no Steam ID at all, the row says so —
  that's a game limitation, not a bug.
- Profile info respects Steam privacy: private profiles return no persona.
- Client-side only; nothing is sent anywhere except steamcommunity.com.
