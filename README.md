# SilksongStitchedMaps

SilksongStitchedMaps adds the islands from *Sea of Sorrow* to the map of Pharloom in *Hollow Knight: Silksong*.

You can view all your unlocked areas on one map, whether you're on the mainland or exploring an island.

<details>
<summary>View in-game screenshots (map spoilers for Silksong and Sea of Sorrow)</summary>

[![The Undersea highlighted east of Pharloom Bay and Verdania on the world map](docs/screenshots/overview.png)](docs/screenshots/overview.png)

| Mainland and island markers | Compass in the Drowned Depths |
| :---: | :---: |
| [![Hornet at Pharloom Bay with custom markers in Verdania, on the islands and at Scourer’s Fort](docs/screenshots/markers.png)](docs/screenshots/markers.png) | [![The compass shows Hornet at the Drowned Depths dock below Scourer’s Fort](docs/screenshots/compass.png)](docs/screenshots/compass.png) |

</details>

## Features

- Nine areas of the Undersea appear east of Pharloom.
- The overview map shows the Undersea as a single region.
- You still find maps as you explore. Islands that share a map stay hidden until you visit them.
- Your compass, quill, and custom markers work on the combined map.
- The quick map still shows only your current area.

## Save compatibility

You can install the mod at any point in a playthrough. It uses the exploration progress in your save, so you don't need to revisit islands you've already mapped.

Removing the mod restores the original map interface. You keep your maps, exploration progress, and markers.

## Installation on Windows

1. Close the game.
2. If you haven't installed BepInEx yet, download [BepInExPack Silksong 1.0.3](https://github.com/silksong-modding/BepInExPack-Silksong/releases/tag/v1.0.3). Extract the archive to a separate folder, then copy the **contents** of the `BepInExPack` folder into the folder containing `Hollow Knight Silksong.exe`.
3. Download `SilksongStitchedMaps.dll` from the [releases page](https://github.com/Fiudeus/SilksongStitchedMaps/releases) or [build it from source](#build-from-source).
4. Place the DLL in `BepInEx\plugins` inside the game folder. Create the `plugins` folder if it doesn't exist.
5. Start the game and open the map in your inventory.

If you haven't unlocked any island maps yet, the map will look the same as before. To confirm that the mod loaded, look for `SilksongStitchedMaps 0.1.0 loaded` in `BepInEx\LogOutput.log`.

### Uninstall

Close the game and delete `BepInEx\plugins\SilksongStitchedMaps.dll`.

## Technical details

SilksongStitchedMaps is a BepInEx plugin that uses HarmonyX to patch the map interface. It was tested on Windows with *Hollow Knight: Silksong* `1.1.33502`, BepInEx `5.4.23.4`, and HarmonyX `2.9.0`.

### How the maps fit together

When you open the inventory map, the mod temporarily moves the game's original island maps into fixed positions alongside Pharloom. As you unlock more islands, the panning limits adjust while the islands you've already mapped stay in place.

The game still decides which rooms to show and which ones the quill adds when you rest at a bench. Closing the inventory map or switching to the quick map returns the islands to their original positions.

<details>
<summary>How to unlock each area (Sea of Sorrow spoilers)</summary>

Scourer’s Fort, Gamorga, and the Drowned Depths each appear when you obtain the map for that area.

The other six islands share a single map, listed in the game as *Island Maps*. It shows only the islands you've visited.

Aboard the galleon, the game still shows the ship's own map.

</details>

### How markers are saved

The mod shifts each island's markers by the same offset as the island itself. When you place a new marker, the mod subtracts that offset so the game saves the position in the island's local coordinates. This keeps the marker in the same spot even after you uninstall the mod.

Each island has its own limit of three markers per color. The mainland has a separate limit of nine per color.

## Build from source

You'll need the .NET 10 SDK, a local copy of the game, and BepInExPack installed as described above. Download the [source code](https://github.com/Fiudeus/SilksongStitchedMaps/archive/refs/heads/main.zip) and extract the archive.

Open PowerShell in the folder containing `SilksongStitchedMaps.csproj`. Replace the path on the first line with your game folder.

```powershell
$game = 'C:\Games\Hollow Knight Silksong'
$env:SilksongManaged = Join-Path $game 'Hollow Knight Silksong_Data\Managed'
$env:BepInExCore = Join-Path $game 'BepInEx\core'
dotnet build -c Release
```

The build produces `bin\Release\netstandard2.1\SilksongStitchedMaps.dll`. Copy the DLL to `BepInEx\plugins` in your game folder to install it.

To run the tests, enter `dotnet run --project tests -c Release` in the same PowerShell window. The tests check all 512 visibility combinations for the nine areas. They run without launching the game or reading your saves.
