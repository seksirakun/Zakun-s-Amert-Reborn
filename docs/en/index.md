# ZAMERT manual

Version 4.1.0. For map makers and server owners.

**Start here:** [Install](install.md) · [Quickstart: your first mod](quickstart.md) · [Visual guide with pictures](wiki.md)

**ZAMERT Nextgen:** [Mods](mods.md) · [Cookbook](cookbook.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [Panels and SCP:SL 15.0](game15.md) · [All blocks](blocks.md) · [Commands and config](commands.md) · [For developers](developers.md)

**Classic components:** [Unity](unity.md) · [Lua](lua.md) · [Components](components.md) · [Doors and prefabs](doors.md) · [Server config](server.md)

[Türkçe](../tr/index.md) · [English](index.md) · [Русский](../ru/index.md) · [中文](../zh/index.md) · [한국어](../ko/index.md)

ZAMERT adds logic to SCP: SL maps. In Unity you build it from blocks such as *when this happens, do that*, on objects of a MER schematic or for the whole server. Custom items and roles, commands, menus, HUD text, zones, NPCs, lobbies and game modes are made the same way.

A map and its logic can be shared as a [mod](mods.md): one file that a server owner copies into a folder.

![Compile path](../assets/pipeline.svg)

## Blocks or classic?

Start with **the [Studio](studio.md)**: *When a player uses this > open the door, show a hint*. It covers what the classic components and Lua do, and much more. The classic components and Lua keep working exactly as before; old maps need no change.

The classic ways to write logic:

- **Lua Module** on an empty or on a mesh. Real Lua: `if`, `for`, `while`, `api.wait`.
- **Function Executor** on the schematic root. A node list (`If`, `While`, `Wait`, `SendMessage`, …) saved as `{Name}-Functions.json`. Old maps use this. It still runs.

Interactable Object, Health Object and the other original components still compile to the same files they always did.
