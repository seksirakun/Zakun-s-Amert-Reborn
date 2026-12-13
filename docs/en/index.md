# ZAMERT manual

Version 3.0.0. For map makers and server owners.

**Start here:** [Install](install.md) · [Quickstart: your first mod](quickstart.md) · [Visual guide with pictures](wiki.md)

**ZAMERT Nextgen** (blocks, no code): [Mods](mods.md) · [Cookbook](cookbook.md) · [Studio](studio.md) · [Values](values.md) · [Definitions](definitions.md) · [Packages](packages.md) · [All blocks](blocks.md) · [Commands and config](commands.md) · [For developers](developers.md)

**Classic components:** [Unity](unity.md) · [Lua](lua.md) · [Components](components.md) · [Doors and prefabs](doors.md) · [Server config](server.md)

[Türkçe](../tr/index.md) · [English](index.md) · [Русский](../ru/index.md) · [中文](../zh/index.md) · [한국어](../ko/index.md)

ZAMERT lets you change the game without writing a plugin. In Unity you place blocks that say *when this happens, do that*: on objects of a ProjectMER schematic, or for the whole server. Custom items and roles, commands, menus, HUD texts, zones, characters that find their way, lobbies and game modes are all made this way.

A finished idea is shared as a [mod](mods.md): one file that a server owner drops into a folder. Its map appears by itself and its logic runs.

![Compile path](../assets/pipeline.svg)

## Blocks or classic?

Start with **the [Studio](studio.md)**: *When a player uses this > open the door, show a hint*. It covers what the classic components and Lua do, and much more. The classic components and Lua keep working exactly as before; old maps need no change.

The classic ways to write logic:

- **Lua Module** on an empty or on a mesh. Real Lua: `if`, `for`, `while`, `api.wait`.
- **Function Executor** on the schematic root. A node list (`If`, `While`, `Wait`, `SendMessage`, …) saved as `{Name}-Functions.json`. Old maps use this. It still runs.

Interactable Object, Health Object and the other original components still compile to the same files they always did.
