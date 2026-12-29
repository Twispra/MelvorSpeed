# Development

Build against your local Windows installation of Melvor Idle 2 and [Melvor Mod Loader](https://github.com/falorfrozen-cmd/MelvorModLoader). The repository does not include either dependency. The test project also needs Godot 4.8 .NET and its matching SDK packages.

From the repository root in PowerShell with the .NET 10 SDK installed, set the two paths to match your environment.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Melvor Idle 2'
$godot = 'D:\Godot\Godot_v4.8-stable_mono_win64_console.exe'
dotnet build .\Source\MelvorSpeed.csproj -c Release "-p:GameDir=$game"
$env:TEST_MOD_PATH = (Resolve-Path .\Source\bin\Release\net10.0\MelvorSpeed.dll).Path
dotnet build .\Tests\Harness.csproj "-p:RootDir=$game"
& $godot --headless --path .\Tests --fixed-fps 60 --quit-after 2400
```

Look for `HARNESS PASS` in the output. The harness creates in-memory characters, disables save timers and loads a copy of the DLL inside the test project's `.godot` folder. It exercises the loader, user controls, combat settings, character preferences, native offline worker and the stop button. Short offline cases can run the simulation loop. Long cases check target durations.

## Checking the four speeds

1. Set online to 10×, offline to 50×, online combat to 5× and offline combat to 2×. Enable both acceleration switches. Check that changing tabs leaves all four values intact.
2. Restore following on offline combat. It should now use 5×. Restore following on online combat as well. Online combat should use 10× and offline combat should switch to 50×.
3. Turn either acceleration switch off. Offline combat should run at 1× without losing its configured speed. Press F9 to reset all four speeds and their links. Confirm that all three switch states remain unchanged.
4. Switch characters and check that the panel opens on the online tab with the new character's own preferences. When loading preferences from 1.1.0, the three newly configurable speeds should follow the existing base speed by default.

## Installing a development build

With the game closed, copy just `MelvorSpeed.dll` into `mods\MelvorSpeed\` to install a development build. Keep build products, the game's assemblies, mod loader, character settings and logs out of source control.
