# BTR Driver

Take the wheel of the BTR. Get in as a passenger, press one key, and drive it anywhere on the map while you aim and fire its machine gun.

A client mod for SPT 5.0.1. It needs no other mods.

## What it does

- Drive the BTR freely, off its route, with an outside camera.
- Aim the machine gun with the mouse. The bullets go where the crosshair points.
- Kills with the gun count as yours while you are driving.
- The BTR stays where you park it.

## Installation

1. Close the game and the SPT server.
2. Download the zip.
3. Extract it into your SPT folder, the one with `EscapeFromTarkov.exe`. The mod ends up in `BepInEx/plugins/VTTodorov-BtrDriver`.
4. Start SPT.

To remove the mod, delete the `BepInEx/plugins/VTTodorov-BtrDriver` folder.

## How to use it

1. Play a map that has the BTR: Woods, Streets of Tarkov, or sometimes Lighthouse. It arrives a few minutes into the raid.
2. Get in while it waits at a stop.
3. Press **F11** to take the driver's seat.

| Key | Action |
| --- | --- |
| W A S D | Drive |
| Space | Brake |
| Mouse | Look and aim |
| Left mouse button | Fire |
| F11 | Take or leave the driver's seat |

To get out, stop, press F11 to go back to your seat, and use the game's own exit option.

## Settings

The key and the mouse sensitivity can be changed in the Configuration Manager in the game, or in `BepInEx/config/com.vttodorov.btrdriver.cfg`.

## Good to know

- Once you have driven the BTR, it does not go back to its route in that raid. It stays where you leave it.
- The turret turns slowly, so it can look like it points somewhere else than where the bullets go.
- The gun needs the BTR's gunner. It does not fire if the gunner is missing.

## Building from source

You need the .NET 10 SDK and an SPT 5.0.1 installation that has been started at least once, because the first start creates `BepInEx/interop`.

```
dotnet build -c Release -p:SPTPath="C:\SPT"
```

This writes the zip to `release/`. Add `-p:Install=true` to also copy the mod into that SPT installation.

## License

[MIT](LICENSE)
