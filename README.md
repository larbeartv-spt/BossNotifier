# BossNotifier: unofficial SPT 5.0 port

An unofficial port of **[BossNotifier](https://github.com/Mattexe21/BossNotifier)** by **Mattexe**. All credit for the idea and design goes to them. They did not make or check this port, so please don't ask them for support. If they release their own 5.0 version, use that instead.

> Made for **SPT 5.0.0** (EFT 1.3.5.1.48982). Built and played on the 5.0 beta of 9 December 2026. The code of the full release was compared with that beta, which showed nothing that should break these mods, but they have not been played on the full release yet. Back up your profile first (`SPT_Runtime\user\profiles`). Not affiliated with SPT or Battlestate Games.

## What it does

Tells you which bosses are in the raid and draws a marker over them. Press O to list the bosses and P to show or hide markers.

The original page also credits Mattdokn, who made the first version of the mod.

## Different from the original

- No Fika (co-op) support and no `custom_bosses.json`.
- Markers are screen text instead of 3D text.
- Added markers on dead bosses, hiding markers in scopes, and bosses new in 5.0.

## Install

Close the game, then extract the zip from Releases into your SPT folder (the one with `EscapeFromTarkov.exe`). To remove it, delete the same files.

## Built with Claude

The code was written by Claude, Anthropic's AI model, at my direction. I play with this version in my own game, on the 5.0 beta. Please report bugs under Issues, with your `BepInEx\LogOutput.log`. Logs can contain your Windows username, so check before posting.

## Build

Needs the .NET 10 SDK and an SPT 5.0 install that has been started once.

```
dotnet build -c Release -p:SPTPath="C:\SPT"
```

## License

MIT, the same as the original. See `LICENSE.txt`.
