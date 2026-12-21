# Slime Rancher Ultrawide

BepInEx 5 plugin for Slime Rancher (1) on ultrawide (wider than 16:9) screens.

The 3D view is already Hor+, but the game's UI scales to screen width, so on ultrawide the HUD,
menus and loading screen get cut off at the top and bottom. This plugin:

- scales the UI by screen height instead, so nothing is cut off
- keeps HUD and menu elements inside a centered 16:9 area (full-screen backgrounds still fill the screen)

Nothing changes at 16:9 or narrower.

## Install

1. Install [BepInEx 5 x64](https://github.com/BepInEx/BepInEx/releases) into the Slime Rancher folder and run the game once.
2. Download `SlimeRancherUltrawide.dll` from Releases and copy it into `BepInEx\plugins`.

## Config

`BepInEx\config\brandon.slimerancher.ultrawide.cfg`

| Setting | Default | |
|---|---|---|
| `MatchHeightOnWideScreens` | true | Scale UI by height on wide screens |
| `KeepHUDIn16x9Area` | true | Keep HUD/menus in a centered 16:9 area |

## Build

Needs the .NET SDK. References come from NuGet (nuget.org and nuget.bepinex.dev), no game files needed.

```
dotnet build -c Release
```

Output: `bin/Release/net472/SlimeRancherUltrawide.dll`

## Releases

GitHub Actions builds every push. Push a `v*` tag (e.g. `v1.3.0`) to publish a release with the DLL attached.
