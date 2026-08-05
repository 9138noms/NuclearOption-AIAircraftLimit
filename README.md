# Nuclear Option — AI Aircraft Limit

BepInEx plugin that raises the cap on how many AI aircraft a faction can have in the air
at once. Vanilla's mission editor limits the slider well below what the game can
actually handle, so larger air battles are simply not settable.

## What it does

- **Raises the mission editor slider maximum** (default 128, configurable). This is the
  main use: set the limit you want per faction when building a mission.
- **Optional global override** — force every faction to a given limit regardless of what
  the mission specifies. Off by default.

The plugin only touches `FactionHQ.AIAircraftLimit` and the editor's slider; it does not
alter aircraft behaviour, spawning logic, or anything else.

## Requirements

- Nuclear Option (Steam)
- [BepInEx 5.x](https://github.com/BepInEx/BepInEx/releases)

## Installation

1. Install BepInEx 5 into the game folder and run the game once.
2. Drop `AIAircraftLimit.dll` into `BepInEx/plugins/`.
3. Launch the game.

## Configuration

`BepInEx/config/com.noms.aiaircraftlimit.cfg`

| Key | Default | Meaning |
|---|---|---|
| `SliderMax` | `128` | Maximum value of the mission editor's AI aircraft slider. Editor UI only. |
| `OverrideLimit` | `0` | If greater than 0, forces this limit on every faction and ignores the mission setting. `0` keeps the mission's own value. |

Raising the limit costs CPU. How far you can push it depends on your machine and the
mission; increase it gradually rather than jumping straight to the maximum.

## Building

Requires the .NET SDK (targeting `net472`), the game, and BepInEx 5 installed into the
game folder. The project references the game's own assemblies, which are not
redistributed here.

```
dotnet build -c Release
```

If the game is not at the default Steam path:

```
dotnet build -c Release -p:NuclearOptionDir="D:\Games\Nuclear Option"
```

## Source

The entire plugin is `Plugin.cs` in this repository — no obfuscation, no network access,
no file writes outside BepInEx's own config and log.
