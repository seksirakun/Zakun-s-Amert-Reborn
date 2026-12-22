# ZAMERT

A LabAPI plugin and Unity tools for SCP: Secret Laboratory that add game logic to MER schematics.

Version 4.1.0. Author seksirakun48. Existing schematic JSON keeps the same file names and the same field names, including the old spellings (`GroovieNoise`, `AnimatorAdress`, `warheadActionType`, `dropItems`).

## ZAMERT Nextgen

Nextgen is an editor window inside Unity where you build logic from blocks. The logic sits on objects of a schematic, or in a package that runs on the whole server. Press **F7** to send it to the server, which loads it without a restart.

There are blocks for custom items and roles, commands, settings menus and keys, HUD text, zones, NPCs, lobbies and SCP-914 recipes.

**SCP:SL 15.0.** Blocks for screen panels, tables, rankings and progress bars, screen fades, the landline phones and audio logs, SCP-953, outlines through walls, and the teleports of the map editor: [Panels and SCP:SL 15.0](docs/en/game15.md).

**Mods.** A scene can be exported as one `.zmod` file. Copy it into `LabAPI/configs/ZAMERT/Mods/` and its schematics and scripts load every round. `Examples/Mods` has six: a surface garden, a robot, two custom items, a lobby room, the running game Freeze! and Courier, a side job with ringing phones.

**Languages.** English, Türkçe, Русский, 简体中文 and 한국어, for the server (`language` in the config) and for the studio.

Visual guide with screenshots: [English](docs/en/wiki.md) · [Türkçe](docs/tr/wiki.md) · [Русский](docs/ru/wiki.md) · [中文](docs/zh/wiki.md) · [한국어](docs/ko/wiki.md)

[Quickstart](docs/en/quickstart.md) · [Mods](docs/en/mods.md) · [Studio](docs/en/studio.md) · Manual: [Türkçe](docs/tr/index.md) · [English](docs/en/index.md) · [Русский](docs/ru/index.md) · [中文](docs/zh/index.md) · [한국어](docs/ko/index.md)

![Unity compile, then the server reads the sibling json files](docs/assets/pipeline.svg)

## What sits in this folder

| Path | What it is |
|---|---|
| `ZAMERT/` | Plugin. `dotnet build ZAMERT/ZAMERT.csproj -c Release` > `ZAMERT/bin/Release/ZAMERT.dll` |
| `Tools/` | Unity scripts. Copy into the map project's `Assets/ZAMERT`. `Tools/Nextgen` is the studio. |
| `Examples/` | Ready mods: copy a folder into the server's `Mods` folder. |
| `Tests/` | Offline tests and tests inside a real server. See `Tests/README.md`. |
| `docs/` | Usage manual. |

The plugin loads when a MER schematic spawns. MER owns `{Name}.json`. ZAMERT owns the siblings: `{Name}-Nextgen.json` (studio logic), `{Name}-Objects.json`, `{Name}-MapDoors.json`, `{Name}-LuaModules.json`, and the rest. Server-wide packages are in `LabAPI/configs/ZAMERT/Packages/`.

## Server, short version

Needs SCP:SL 15.0 (public beta), LabAPI 2.0 and [MapEditorReborn](https://github.com/Michal78900/MapEditorReborn/releases) (MER) 2026.12.20.1 or newer, which replaced ProjectMER. For SCP:SL 14.2.9 use ZAMERT 3.0.0. ZAMERT loads at `LoadPriority.Lowest`, so MER is up first.

Copy `ZAMERT.dll` to:

`%AppData%\SCP Secret Laboratory\LabAPI\plugins\global\`

Put every DLL from the `dependencies` folder of the release zip in `%AppData%\SCP Secret Laboratory\LabAPI\dependencies\global\`. Do not replace the server's MER with the DLL under `ZAMERT/libs`.

Sounds use [AudioPlayerApi](https://github.com/Killers0992/AudioPlayerApi), which is in that folder together with NVorbis and SharpCompress. Clips go in `LabAPI\audio\`.

Remote Admin: `zamert help` lists everything, for example `zamert mods`, `zamert where` and `zamert errors`.

## Unity, short version

Editor 2021.3.17f1, the same editor MER's map project uses. Copy `Tools` to `Assets/ZAMERT`.

1. Compile the schematic with MER so the export folder exists. Default is `Desktop\MapEditorReborn_CompiledSchematics\{SchematicName}\`.
2. `SchematicManager > Compile All ZAMERT`.

That menu writes into the folder MER just created. It does not create the folder itself.

## Lua, one screen

Put **Lua Module** on an object. Give the object a collider if players will look at it. Pick a key (`E` is KeyCode 101). Players bind that key once in Server-Specific Settings; the row is named `ZAMERT - Interactable Object`.

```lua
function on_interact()
  if object.name == "RedButton" then
    api.give_item(player, "KeycardGuard")
    api.spawn_door("ez")
  end
end
```

`object` is the module that was hit. `player` is who pressed the key. `api.wait(1)` pauses a Lua Module script without freezing the server. Loops need that pause. The full list is in the manual.

![The script on a button, and which fields identify it](docs/assets/lua.svg)
