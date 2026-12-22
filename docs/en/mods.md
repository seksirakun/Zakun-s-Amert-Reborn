# Mods

[Manual](index.md) · [Quickstart](quickstart.md) · [Mods](mods.md) · [Cookbook](cookbook.md) · [Studio](studio.md) · [Commands and config](commands.md)

A **mod** is a map and its logic packed into one file. Once a server owner copies it into the mods folder, its structures appear on the map every round and its scripts run.

Examples of what a mod can be:

- a **garden on the surface** where players recover health,
- a **robot** that walks around the facility, greets whoever presses **E** on it and follows them,
- **new weapons**, such as a pistol that heals, or a coin that does surprising things,
- a **lobby room** that replaces the "waiting for players" screen with your own place,
- a **game** in which you run while a giant Warden looks away, and freeze when it turns.
- a **side job** during a normal round: a ringing phone, a packet and a race against a bar on the screen.

All six ship with ZAMERT, in `Examples/Mods`. The [cookbook](cookbook.md) explains how each one is built.

## Installing a mod

1. Copy the `.zmod` file into `LabAPI/configs/ZAMERT/Mods/` on the server. A folder with a `mod.json` inside works too.
2. A running server loads it within a few seconds. Its maps and structures appear at the start of every round.

Removing the file removes the mod: its schematics, maps and sounds are taken away again. Replacing the file updates it.

ZAMERT never overwrites or deletes a file you made or changed yourself. If a mod brings a schematic with the same name as one of yours, yours stays and the mod says so.

### Commands

| Command | Does |
|---|---|
| `zamert mods` | Lists the mods, whether they run, and their problems. |
| `zamert mod info <id>` | What a mod contains and what it is allowed to do. |
| `zamert mod disable <id>` | Turns a mod off and removes its files. The choice is remembered. |
| `zamert mod enable <id>` | Turns it on again. |
| `zamert mod reload <id>` | Reads it from its file again. |

### What a mod may do

A mod can do anything its blocks can: give items, move players, show texts, send CASSIE announcements. Three things are special and can be switched off in the [config](commands.md#config): running server commands, kicking or banning players, and sending web requests. `zamert mod info` lists which of these a mod uses. Only install mods from people you trust.

A `.zmod` file is a zip. Only the folders a mod is made of are read from it (`packages`, `schematics`, `maps`, `audio`); anything else is ignored, and nothing in it can write outside those places.

## Making a mod in Unity

You need ZAMERT's tools in your MER map project (see [Install](install.md#unity-tools)).

1. Make the scene of your mod: your schematics, and server-wide packages if you want them.
2. Add **GameObject > ZAMERT Nextgen > Mod**. Fill in its name, id, version and description.
3. Say where the structures appear (see below).
4. Press **F7**.

F7 packs everything into one `.zmod` file, saves it in your export folder under `ZAMERT-Mods/`, and copies it to your server, which loads it at once. That file is what you share.

### Where structures appear

There are three ways; use whichever fits.

**1. A room guide (easiest).** You build right on the shape of the game's room.

1. On your server, type `zamert guide all` once. It writes the shape of every room.
2. In Unity, choose **ZAMERT Nextgen > Add a room guide…** and pick a room, for example `SzExterior` for the surface.
3. Build your schematic on top of it and **place the schematic object under the guide** in the Hierarchy.

In every round the schematic appears in that room, exactly where it stands in Unity. The guide itself is never exported.

**2. By numbers.** In the mod component, add an entry under **In rooms**: the schematic, the room and the position in the room. Stand at the spot in game and type `zamert where` to read the room name and the numbers.

**3. A MER map.** Make a map in game with MER as usual and type its name under **MER maps loaded every round**. The map file is taken from your server and packed into the mod.

Each entry can have a **chance**: a structure that appears in only some rounds.

> Players can only stand and move where the game can tell their position. Far above the facility, add a MER **Waypoint** block to your schematic, as the lobby example does.

### Sounds

Drag `.ogg` files into **Sounds** of the mod component. They are installed on the server with the mod, and blocks play them by their file name without `.ogg`.

## Inside a mod file

```
lobby.zmod
├─ mod.json
├─ schematics/ZamertLobby/ZamertLobby.json            (MER's compiled schematic)
├─ schematics/ZamertLobby/ZamertLobby-Nextgen.json    (its logic)
├─ packages/robot.json                                (server-wide logic)
├─ maps/mymap.yml                                     (MER maps)
└─ audio/beep.ogg
```

`mod.json`:

```json
{
  "Format": 1,
  "Id": "lobby",
  "Name": "Lobby Room",
  "Version": "1.0.0",
  "Author": "you",
  "Description": "A waiting room with a countdown.",
  "Spawns": [
    { "Schematic": "ZamertLobby", "Room": "SzExterior", "Position": { "X": 0, "Y": 100, "Z": 0 }, "Chance": 100 }
  ],
  "Maps": [ { "Name": "mymap", "Chance": 50 } ]
}
```

| Field | Means |
|---|---|
| `Id` | Names the mod on the server. Letters, digits, `-` and `_`. Never change it after sharing. |
| `Name`, `Version`, `Author`, `Description` | What server owners read. |
| `Spawns` | Schematics placed into rooms every round: `Room`, `Position` and `Rotation` measured from the room, optional `Scale` and `Chance`. |
| `Maps` | MER maps loaded every round, with a `Chance`. |

## When something does not work

- `zamert mods` names every mod and what went wrong with it.
- `zamert errors` shows the latest problems of running scripts, with the block they happened in.
- A mod that could not be read is listed with the reason; the server keeps running the others.
