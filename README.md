# BossNotifier: unofficial SPT 5.0 port

> ✅ **There is an official SPT 5.0 version now:** [BossNotifier 2.0.0](https://github.com/Mattexe21/BossNotifier/releases/tag/v2.0.0) by Mattexe, released on 26 December 2026. Please use that one. This port stays here for anyone who still needs it.

An unofficial port of **[BossNotifier](https://github.com/Mattexe21/BossNotifier)** by **Mattexe**. All credit for the idea and design goes to them. They did not make or check this port, so please don't ask them for support. If they release their own 5.0 version, use that instead.

> **SPT 5.0.0** (EFT 1.3.5.1.48982). Back up your profile (`SPT_Runtime\user\profiles`) before installing.

## What it does

Tells you which bosses are in the raid and draws a marker over them. Press O to list the bosses and P to show or hide markers.

The original page also credits Mattdokn, who made the first version of the mod.

## Different from the original

- No Fika (co-op) support and no `custom_bosses.json`.
- Markers are screen text instead of 3D text.
- Added markers on dead bosses, hiding markers in scopes, and bosses new in 5.0.

## Install

Close the game, then extract the zip from Releases into your SPT folder (the one with `EscapeFromTarkov.exe`). To remove it, delete the same files.

## Testing and help

I play with this version in my own game, on the full SPT 5.0.0 release.

The code was written by Claude, Anthropic's AI model, at my direction. Report bugs under Issues with your `BepInEx\LogOutput.log`, and check it for your Windows username first.

## Build

Needs the .NET 10 SDK and an SPT 5.0 install that has been started once.

```
dotnet build -c Release -p:SPTPath="C:\SPT"
```

## License

MIT, the same as the original. See `LICENSE.txt`.
