# Development

Build against your local Windows installation of Melvor Idle 2 and [Melvor Mod Loader](https://github.com/falorfrozen-cmd/MelvorModLoader). The repository does not include either dependency. The test project also needs Godot 4.8 .NET and its matching SDK packages.

From the repository root in PowerShell with the .NET 10 SDK installed, set the two paths to match your environment.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Melvor Idle 2'
$godot = 'D:\Godot\Godot_v4.8-stable_mono_win64_console.exe'
dotnet build .\Source\MelvorSpeed.csproj -c Release "-p:GameDir=$game"
$env:TEST_MOD_PATH = (Resolve-Path .\Source\bin\Release\net10.0\MelvorSpeed.dll).Path
dotnet build .\Tests\Harness.csproj "-p:RootDir=$game"
& $godot --headless --path .\Tests --fixed-fps 60 --quit-after 1600
```

Look for `HARNESS PASS` in the output. The harness creates in-memory characters, disables save timers and loads a copy of the DLL inside the test project's `.godot` folder. It exercises the loader, user controls, combat gate, local preference files, native offline worker and the stop button. Only the short offline case runs the actual simulation loop. The long cases check target durations.

With the game closed, copy just `MelvorSpeed.dll` into `mods\MelvorSpeed\` to install a development build. Keep build products, the game's assemblies, mod loader, character settings and logs out of source control.
