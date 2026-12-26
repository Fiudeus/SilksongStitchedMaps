# SilksongStitchedMaps

This mod aims to show acquired Sea of Sorrow maps alongside Pharloom. The current development build initializes BepInEx and HarmonyX. It contains no gameplay patches yet.

## Build from source

Use the .NET 10 SDK, a local copy of Hollow Knight: Silksong (tested references from Windows version 1.1.33502), and the extracted [BepInExPack Silksong 1.0.3](https://github.com/silksong-modding/BepInExPack-Silksong/releases/tag/v1.0.3) with BepInEx 5.4.23.4 and HarmonyX 2.9.0. The pack can stay outside the game.

Set the two paths for your shell session. Run these PowerShell commands in the repository root with your own directories.

```powershell
$env:SilksongManaged = 'C:\Games\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed'
$env:BepInExCore = 'C:\Tools\BepInExPack\BepInEx\core'
dotnet build -c Release
```

The plugin is `bin/Release/netstandard2.1/SilksongStitchedMaps.dll`. The build does not install it or copy game and loader libraries. To check startup in a separate BepInEx profile, put only the plugin DLL in its `BepInEx/plugins` directory and look for `SilksongStitchedMaps 0.1.0 loaded` in the BepInEx log.
