# Install

[Manual](index.md) · [Unity](unity.md) · [Lua](lua.md) · [Components](components.md) · [Doors and prefabs](doors.md) · [Server](server.md)

## What has to be there already

- SCP: Secret Laboratory dedicated server
- SCP:SL 15.0 (public beta) with LabAPI 2.0
- [MapEditorReborn](https://github.com/Michal78900/MapEditorReborn/releases) (MER) 2026.12.14.1 or newer, loaded as its own plugin. It replaced ProjectMER; for SCP:SL 14.2.9 use ZAMERT 3.0.0

ZAMERT's load priority is `Lowest`, so it attaches after MER.

Loop Speaker, interaction sounds and `AudioModules` need AudioPlayerApi, NVorbis and SharpCompress on the server. Without them those components log an error and the rest of the plugin still loads.

## Build

From this repo:

```text
dotnet build ZAMERT\ZAMERT.csproj -c Release
```

Output: `ZAMERT\bin\Release\`. ZAMERT 3 is a drop-in replacement: the DLL has the same name, and maps made for 2.1.0 load unchanged.

| File | Where it goes |
|---|---|
| `ZAMERT.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\plugins\global\` |
| Every DLL in the `dependencies` folder of the release zip: `0Harmony.dll`, `MoonSharp.Interpreter.dll`, `Newtonsoft.Json.dll`, `AudioPlayerApi.dll`, `NVorbis.dll`, `SharpCompress.dll`, `System.ValueTuple.dll` | `%AppData%\SCP Secret Laboratory\LabAPI\dependencies\global\` |

A port-specific folder (`plugins\7777\`) also works if that is how the server is split. One copy is enough.

Leave `ZAMERT\libs\MER.dll` where it is. That file is only a compile reference. The running server uses the MER plugin you installed yourself.

## First boot

Start the server once. LabAPI writes `LabAPI\configs\ZAMERT\ZAMERT.yml` (the exact filename follows your LabAPI version; it is the config for plugin `ZAMERT`).

The audio directory is created if it is missing:

`%AppData%\SCP Secret Laboratory\LabAPI\audio\`

Put clips there. Loop Speaker's `AudioName` is the file name inside that folder.

## Language

ZAMERT writes its messages in English. Set `language` in the `nextgen` section of the config to `tr`, `ru`, `zh` or `ko` for Turkish, Russian, Chinese or Korean. The Unity tools have their own choice in the toolbar of the studio.

## Check that it loaded

Remote Admin or the server console:

```text
zamert
```

The reply includes the version, the packages and schematics with logic that run, and, once a round has spawned schematics, how many live ZAMERT objects exist. All commands are listed in [Commands and config](commands.md).

```text
zamert prefabs
zamert prefabs door
```

Writes `ZAMERT-prefabs.txt` next to `ZAMERT.dll` and prints the first names. That list is the legal `PrefabName` / `api.spawn_prefab` set for this server build. Names change between game updates. Read the file from the server you actually run.

```text
zamert audio
```

Drops cached clips so the next playback reads the files again.

## Unity tools

The server DLL does not contain the editor scripts. Copy the repo's `Tools` folder (including `Nextgen`) into the map project:

```text
YourMapProject\Assets\ZAMERT\
```

Use Unity 2021.3.17f1. After the scripts compile, the menu bar has `SchematicManager` and `ZAMERT Nextgen`. If the menu is missing, the scripts are not under `Assets`, or the Console has compile errors from an editor mismatch.

Open **ZAMERT Nextgen > Settings** and check that the server folder is the `LabAPI/configs` folder of your server: F7 sends your work there.

Next: the [Quickstart](quickstart.md). For the classic components, [Unity](unity.md) has the compile order: MER has to export the schematic before ZAMERT can write its JSON.
