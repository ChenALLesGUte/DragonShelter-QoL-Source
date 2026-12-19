# Dragon Shelter QoL Mods (source)

Author: **CiaoChen** (Nexus Mods)

Public source for several BepInEx 5.x plugins for **Dragon Shelter**.  
These are the same projects used to build the DLLs uploaded to Nexus Mods.

## Nexus Mods pages

| Mod | Page |
| --- | --- |
| Auto Water | https://www.nexusmods.com/dragonshelter/mods/5 |
| Fishing Bonus | https://www.nexusmods.com/dragonshelter/mods/6 |
| Season Immune Crops | https://www.nexusmods.com/dragonshelter/mods/7 |
| Dragon Needs V4 | https://www.nexusmods.com/dragonshelter/mods/8 |

## What is in this repo

- `QoLMods/` — Auto Water, Fishing Bonus, Season Immune Crops
- `DragonNeedsFix/` — Dragon Needs V4 (`DragonShelterDragonNeedsV4.dll`)

Source only. No game assemblies, no BepInEx binaries, and no built plugin DLLs are included.

## Requirements to build

1. Windows
2. .NET Framework 4.7.2 targeting pack / Visual Studio Build Tools (or VS with .NET desktop workload)
3. A local copy of **Dragon Shelter** with **BepInEx 5.x** installed
4. Adjust reference paths if your game folder name/location differs:
   - QoL mods: `QoLMods/Directory.Build.props` (`GameDir`)
   - Dragon Needs: `DragonNeedsFix/DragonNeedsFix.csproj` (`HintPath`s)

## Build

From a Developer Command Prompt / PowerShell with MSBuild on `PATH`:

```bat
msbuild QoLMods\AutoWater\DragonShelterAutoWater.csproj /p:Configuration=Release
msbuild QoLMods\FishingBonus\DragonShelterFishingBonus.csproj /p:Configuration=Release
msbuild QoLMods\SeasonImmuneCrops\DragonShelterSeasonImmuneCrops.csproj /p:Configuration=Release
msbuild DragonNeedsFix\DragonNeedsFix.csproj /p:Configuration=Release
```

Output DLLs are written under each project’s `bin\` folder.  
For Nexus uploads, each main file is a zip containing only:

`BepInEx/plugins/<PluginName>.dll`

## Note for Nexus Trust & Safety

Uploaded archives contain a single BepInEx plugin DLL under `BepInEx/plugins/`.  
They are not installers, nested archives, or unrelated executables. Please review and unquarantine the main files on the mod pages listed above.
